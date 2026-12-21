"""Live game rooms: lobby, seats, turn timer, bots and WebSocket fan-out.

Rooms live in memory in a single process. Run the API with one worker
(the Dockerfile does); see the README for scaling notes.
"""
from __future__ import annotations

import asyncio
import json
import logging
import random
import secrets
import string
import time
from dataclasses import dataclass, field
from typing import Any

from fastapi import HTTPException, WebSocket
from sqlalchemy.ext.asyncio import AsyncSession, async_sessionmaker

from ..catalog import POINTS, XP_BY_RANK, XP_PER_CAPTURE, level_info, payouts
from ..config import get_settings
from ..models import Match, MatchPlayer, User, utcnow
from ..schemas import RoomSettings
from .engine import GameConfig, GameState, Mode, Phase, RuleError

log = logging.getLogger("ludo.rooms")

BOT_NAMES = ["Maya", "Leo", "Zara", "Rohan", "Sofia", "Kai", "Ivy", "Omar", "Nina", "Arjun"]
REACTIONS = ["👍", "😂", "😮", "😡", "🎉", "😢", "🔥", "👋", "🙏", "😎"]
FINISHED_ROOM_TTL = 300
LOBBY_ROOM_TTL = 1800


def _new_code() -> str:
    return "LUDO-" + "".join(secrets.choice(string.digits) for _ in range(4))


@dataclass
class Seat:
    name: str
    avatar_color: str = "blue"
    user_id: int | None = None
    is_bot: bool = False
    socket: WebSocket | None = None
    paid: int = 0
    timeouts: int = 0
    auto: bool = False  # the computer plays this seat
    left: bool = False

    def to_dict(self) -> dict[str, Any]:
        return {
            "name": self.name,
            "avatar_color": self.avatar_color,
            "user_id": self.user_id,
            "is_bot": self.is_bot,
            "connected": self.is_bot or self.socket is not None,
            "auto": self.auto,
            "left": self.left,
        }


@dataclass
class Room:
    code: str
    kind: str  # "quick" or "private"
    host_id: int
    settings: RoomSettings
    seats: list[Seat] = field(default_factory=list)
    status: str = "lobby"  # lobby | playing | finished
    game: GameState | None = None
    deadline: float | None = None
    results: list[dict[str, Any]] | None = None
    version: int = 0
    created_at: float = field(default_factory=time.time)
    finished_at: float | None = None
    lock: asyncio.Lock = field(default_factory=asyncio.Lock)
    task: asyncio.Task | None = None
    last_events: list[dict[str, Any]] = field(default_factory=list)

    def seat_of(self, user_id: int) -> int | None:
        for i, s in enumerate(self.seats):
            if s.user_id == user_id and not s.left:
                return i
        return None

    @property
    def humans(self) -> list[Seat]:
        return [s for s in self.seats if not s.is_bot and not s.left]

    @property
    def pot(self) -> int:
        return self.settings.entry_coins * len(self.seats)

    def summary(self) -> dict[str, Any]:
        return {
            "code": self.code,
            "kind": self.kind,
            "host_id": self.host_id,
            "status": self.status,
            "settings": self.settings.model_dump(),
            "seats": [s.to_dict() for s in self.seats],
            "pot": self.pot,
        }

    def message(self) -> dict[str, Any]:
        return {
            "type": "state",
            "room": self.summary(),
            "game": self.game.to_dict() if self.game else None,
            "events": self.last_events,
            "deadline_ms": int(self.deadline * 1000) if self.deadline else None,
            "server_time_ms": int(time.time() * 1000),
            "results": self.results,
        }


class RoomManager:
    def __init__(self, sessionmaker: async_sessionmaker[AsyncSession]):
        self.sessionmaker = sessionmaker
        self.rooms: dict[str, Room] = {}
        self.user_room: dict[int, str] = {}
        self.invites: dict[int, list[dict[str, Any]]] = {}
        self.rng = random.Random()
        self.settings = get_settings()

    # ------------------------------------------------------------- lookups
    def get(self, code: str) -> Room:
        room = self.rooms.get(code.upper())
        if room is None:
            raise HTTPException(404, "Room not found")
        return room

    def room_of(self, user_id: int) -> Room | None:
        code = self.user_room.get(user_id)
        return self.rooms.get(code) if code else None

    def status_of(self, user_id: int) -> str | None:
        room = self.room_of(user_id)
        if room is None:
            return None
        return "in_match" if room.status == "playing" else "in_lobby"

    def connected_count(self) -> int:
        return sum(1 for r in self.rooms.values() for s in r.seats if s.socket is not None)

    # ------------------------------------------------------- lobby actions
    async def create(self, session: AsyncSession, user: User, settings: RoomSettings, kind: str) -> Room:
        self._cleanup()
        await self._leave_current(session, user)
        code = _new_code()
        while code in self.rooms:
            code = _new_code()
        room = Room(code=code, kind=kind, host_id=user.id, settings=settings)
        self.rooms[code] = room
        await self._seat_user(session, room, user)
        if kind == "quick":
            asyncio.create_task(self._fill_bots_later(room))
        return room

    async def join(self, session: AsyncSession, user: User, code: str) -> Room:
        room = self.get(code)
        async with room.lock:
            if room.seat_of(user.id) is not None:
                return room
            if room.status != "lobby":
                raise HTTPException(409, "This match has already started")
            if len(room.seats) >= room.settings.max_players:
                raise HTTPException(409, "This room is full")
            await self._leave_current(session, user)
            await self._seat_user(session, room, user)
            room.version += 1
            room.last_events = [{"kind": "joined", "name": user.display_name}]
            full = len(room.seats) == room.settings.max_players
        await self.broadcast(room)
        if full and room.kind == "quick":
            await self.start(room, None, fill_bots=False)
        return room

    async def quick_match(self, session: AsyncSession, user: User, settings: RoomSettings) -> Room:
        current = self.room_of(user.id)
        if current and current.status == "lobby" and current.kind == "quick" and current.settings == settings:
            return current
        for room in self.rooms.values():
            if (
                room.kind == "quick"
                and room.status == "lobby"
                and room.settings == settings
                and len(room.seats) < settings.max_players
            ):
                return await self.join(session, user, room.code)
        return await self.create(session, user, settings, "quick")

    async def leave(self, session: AsyncSession, user: User, code: str) -> None:
        room = self.get(code)
        await self._leave_room(session, room, user)

    async def invite(self, room: Room, sender: User, friend_id: int) -> None:
        inbox = self.invites.setdefault(friend_id, [])
        inbox[:] = [i for i in inbox if i["code"] != room.code][-9:]
        inbox.append(
            {
                "code": room.code,
                "from_id": sender.id,
                "from_name": sender.display_name,
                "mode": room.settings.mode,
                "entry_coins": room.settings.entry_coins,
                "sent_at_ms": int(time.time() * 1000),
            }
        )

    def pending_invites(self, user_id: int) -> list[dict[str, Any]]:
        inbox = self.invites.get(user_id, [])
        live = [i for i in inbox if i["code"] in self.rooms and self.rooms[i["code"]].status == "lobby"]
        self.invites[user_id] = live
        return live

    # ----------------------------------------------------------- game start
    async def start(self, room: Room, by_user_id: int | None, fill_bots: bool) -> None:
        async with room.lock:
            if room.status != "lobby":
                return
            if by_user_id is not None and by_user_id != room.host_id:
                raise RuleError("Only the host can start the match")
            if fill_bots:
                self._add_bots(room)
            if len(room.seats) < 2:
                raise RuleError("You need at least 2 players")
            config = GameConfig(mode=Mode(room.settings.mode), tokens_per_player=room.settings.tokens_per_player)
            room.game = GameState.new(
                [s.name for s in room.seats],
                config,
                user_ids=[s.user_id for s in room.seats],
                bots=[s.is_bot for s in room.seats],
                rng=self.rng,
            )
            room.status = "playing"
            room.version += 1
            room.last_events = [{"kind": "start", "seat": room.game.current}]
            self._schedule(room)
        await self.broadcast(room)

    async def _fill_bots_later(self, room: Room) -> None:
        await asyncio.sleep(self.settings.fill_bots_after_seconds)
        if room.status == "lobby" and room.humans and room.code in self.rooms:
            try:
                await self.start(room, None, fill_bots=True)
            except RuleError:
                pass

    def _add_bots(self, room: Room) -> None:
        taken = {s.name for s in room.seats}
        names = [n for n in BOT_NAMES if n not in taken]
        self.rng.shuffle(names)
        colors = ["red", "green", "yellow", "blue"]
        while len(room.seats) < room.settings.max_players:
            room.seats.append(Seat(name=names.pop(), avatar_color=self.rng.choice(colors), is_bot=True, paid=0))

    # ---------------------------------------------------------- websocket
    async def connect(self, room: Room, user_id: int, ws: WebSocket) -> int:
        seat_idx = room.seat_of(user_id)
        if seat_idx is None:
            raise HTTPException(403, "You are not in this room")
        old = room.seats[seat_idx].socket
        room.seats[seat_idx].socket = ws
        if old is not None and old is not ws:
            try:
                await old.close(code=4000)
            except Exception:  # noqa: BLE001
                pass
        await self.broadcast(room)
        return seat_idx

    async def disconnect(self, room: Room, user_id: int, ws: WebSocket) -> None:
        idx = room.seat_of(user_id)
        if idx is not None and room.seats[idx].socket is ws:
            room.seats[idx].socket = None
            await self.broadcast(room)

    async def handle(self, room: Room, user_id: int, msg: dict[str, Any]) -> None:
        kind = msg.get("type")
        if kind == "ping":
            return
        if kind == "reaction":
            emoji = msg.get("emoji")
            seat = room.seat_of(user_id)
            if emoji in REACTIONS and seat is not None:
                await self._send_all(room, {"type": "reaction", "seat": seat, "emoji": emoji})
            return
        if kind == "start":
            await self.start(room, user_id, fill_bots=bool(msg.get("fill_bots", True)))
            return
        if kind in ("roll", "move"):
            async with room.lock:
                game = room.game
                seat = room.seat_of(user_id)
                if room.status != "playing" or game is None or seat is None:
                    raise RuleError("The match is not running")
                if game.current != seat:
                    raise RuleError("It's not your turn")
                s = room.seats[seat]
                s.auto = False
                s.timeouts = 0
                if kind == "roll":
                    events = game.roll(rng=self.rng)
                else:
                    events = game.move(int(msg.get("token", -1)))
                await self._after_action(room, events)
            await self.broadcast(room)
            return
        raise RuleError("Unknown message")

    # --------------------------------------------------------- turn driver
    def _schedule(self, room: Room) -> None:
        """Arm the timer for whoever acts next. Caller holds room.lock."""
        game = room.game
        if room.status != "playing" or game is None or game.is_over:
            room.deadline = None
            return
        seat = room.seats[game.current]
        computer = seat.is_bot or seat.auto or seat.left
        delay = self.settings.bot_delay_seconds if computer else float(self.settings.turn_seconds)
        room.deadline = None if computer else time.time() + delay
        version = room.version
        current = asyncio.current_task()
        if room.task and not room.task.done() and room.task is not current:
            room.task.cancel()
        room.task = asyncio.create_task(self._drive(room, version, delay, timed_out=not computer))

    async def _drive(self, room: Room, version: int, delay: float, timed_out: bool) -> None:
        try:
            await asyncio.sleep(delay)
        except asyncio.CancelledError:
            return
        async with room.lock:
            if room.version != version or room.game is None or room.status != "playing":
                return
            seat = room.seats[room.game.current]
            if timed_out:
                seat.timeouts += 1
                if seat.timeouts >= self.settings.max_timeouts_before_auto:
                    seat.auto = True
            try:
                events = room.game.auto_play(rng=self.rng)
            except Exception:  # noqa: BLE001
                log.exception("auto play failed in %s", room.code)
                return
            await self._after_action(room, events)
        await self.broadcast(room)

    async def _after_action(self, room: Room, events: list[dict[str, Any]]) -> None:
        """Caller holds room.lock."""
        room.version += 1
        room.last_events = events
        if room.game and room.game.phase == Phase.FINISHED:
            room.status = "finished"
            room.deadline = None
            room.finished_at = time.time()
            try:
                room.results = await self._record_results(room)
            except Exception:  # noqa: BLE001
                log.exception("could not save results for %s", room.code)
                room.results = self._plain_results(room)
            for s in room.seats:
                if s.user_id is not None and self.user_room.get(s.user_id) == room.code:
                    del self.user_room[s.user_id]
        else:
            self._schedule(room)

    # -------------------------------------------------------------- results
    def _plain_results(self, room: Room) -> list[dict[str, Any]]:
        game = room.game
        assert game is not None
        return [
            {
                "seat": i,
                "name": p.name,
                "color": p.color.value,
                "user_id": p.user_id,
                "is_bot": p.is_bot,
                "rank": p.rank,
                "coins_delta": 0,
                "xp_gained": 0,
                "captures": p.captures,
            }
            for i, p in enumerate(game.players)
        ]

    async def _record_results(self, room: Room) -> list[dict[str, Any]]:
        game = room.game
        assert game is not None
        n = len(game.players)
        prizes = payouts(room.pot, n)
        results = self._plain_results(room)
        async with self.sessionmaker() as session:
            match = Match(
                room_code=room.code,
                mode=room.settings.mode,
                kind=room.kind,
                player_count=n,
                tokens_per_player=room.settings.tokens_per_player,
                entry_coins=room.settings.entry_coins,
                pot=room.pot,
                finished_at=utcnow(),
            )
            session.add(match)
            for seat, player, res in zip(room.seats, game.players, results):
                rank = player.rank or n
                prize = prizes[rank - 1]
                xp = XP_BY_RANK[rank - 1] + XP_PER_CAPTURE * player.captures
                points = POINTS[n][rank - 1]
                res["coins_delta"] = prize - seat.paid
                res["xp_gained"] = 0 if seat.is_bot else xp
                session.add(
                    MatchPlayer(
                        match=match,
                        user_id=seat.user_id,
                        name=player.name,
                        color=player.color.value,
                        is_bot=seat.is_bot,
                        rank=rank,
                        coins_delta=prize - seat.paid,
                        xp_gained=res["xp_gained"],
                        points=0 if seat.is_bot else points,
                        captures=player.captures,
                    )
                )
                if seat.user_id is None:
                    continue
                user = await session.get(User, seat.user_id)
                if user is None:
                    continue
                user.coins += prize
                user.xp += xp
                user.games += 1
                user.captures += player.captures
                if rank == 1:
                    user.wins += 1
                    user.current_streak += 1
                    user.best_streak = max(user.best_streak, user.current_streak)
                else:
                    user.current_streak = 0
                res["new_achievements"] = award_achievements(
                    user,
                    hat_trick=player.max_captures_in_turn >= 3,
                    triple_six=player.rolled_triple_six,
                    flawless=rank == 1 and player.tokens_lost == 0,
                )
            await session.commit()
        return results

    # ---------------------------------------------------------------- utils
    async def _seat_user(self, session: AsyncSession, room: Room, user: User) -> None:
        entry = room.settings.entry_coins
        if entry:
            if user.coins < entry:
                raise HTTPException(402, "Not enough coins for this table")
            user.coins -= entry
            await session.commit()
        room.seats.append(Seat(name=user.display_name, avatar_color=user.avatar_color, user_id=user.id, paid=entry))
        self.user_room[user.id] = room.code

    async def _leave_current(self, session: AsyncSession, user: User) -> None:
        current = self.room_of(user.id)
        if current is not None:
            await self._leave_room(session, current, user)

    async def _leave_room(self, session: AsyncSession, room: Room, user: User) -> None:
        async with room.lock:
            idx = room.seat_of(user.id)
            if idx is None:
                return
            seat = room.seats[idx]
            if room.status == "lobby":
                if seat.paid:
                    user.coins += seat.paid
                    await session.commit()
                room.seats.pop(idx)
                if room.host_id == user.id and room.humans:
                    room.host_id = room.humans[0].user_id or room.host_id
            else:
                seat.left = True
                seat.auto = True
            if self.user_room.get(user.id) == room.code:
                del self.user_room[user.id]
            room.version += 1
            room.last_events = [{"kind": "left", "name": user.display_name}]
            if room.status == "playing":
                self._schedule(room)
            empty = not room.humans
        if seat.socket is not None:
            try:
                await seat.socket.close(code=4001)
            except Exception:  # noqa: BLE001
                pass
            seat.socket = None
        if empty and room.status != "playing":
            self.rooms.pop(room.code, None)
        else:
            await self.broadcast(room)

    def _cleanup(self) -> None:
        now = time.time()
        for code, room in list(self.rooms.items()):
            stale_finished = room.status == "finished" and now - (room.finished_at or now) > FINISHED_ROOM_TTL
            stale_lobby = room.status == "lobby" and now - room.created_at > LOBBY_ROOM_TTL
            abandoned = room.status == "playing" and not any(s.socket for s in room.seats) and not room.humans
            if stale_finished or stale_lobby or abandoned:
                if room.task:
                    room.task.cancel()
                self.rooms.pop(code, None)

    async def broadcast(self, room: Room) -> None:
        await self._send_all(room, room.message())

    async def _send_all(self, room: Room, payload: dict[str, Any]) -> None:
        text = json.dumps(payload)
        for seat in room.seats:
            ws = seat.socket
            if ws is None:
                continue
            try:
                await ws.send_text(text)
            except Exception:  # noqa: BLE001
                seat.socket = None


def award_achievements(user: User, *, hat_trick: bool = False, triple_six: bool = False, flawless: bool = False) -> list[str]:
    have = set(user.achievements or [])
    earned = set()
    if user.wins >= 1:
        earned.add("first_win")
    if user.games >= 10:
        earned.add("ten_games")
    if user.games >= 50:
        earned.add("fifty_games")
    if user.wins >= 10:
        earned.add("ten_wins")
    if user.best_streak >= 3:
        earned.add("streak_3")
    if user.best_streak >= 10:
        earned.add("streak_10")
    if user.captures >= 50:
        earned.add("hunter")
    if hat_trick:
        earned.add("hat_trick")
    if triple_six:
        earned.add("triple_sixes")
    if flawless:
        earned.add("flawless")
    if level_info(user.xp)["level"] >= 10:
        earned.add("level_10")
    new = sorted(earned - have)
    if new:
        user.achievements = sorted(have | earned)
    return new
