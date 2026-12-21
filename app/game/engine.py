"""Ludo rules engine.

Pure Python, no I/O. The Android app ships a Kotlin port of this file
(android/engine/.../Rules.kt); keep the two in step when rules change.

Board model
-----------
* The main track has 52 squares, numbered clockwise starting at red's start
  square. Each colour starts 13 squares after the previous one.
* A token's ``progress`` is counted from its own start square:
    -1        in the base (yard)
    0..50     on the main track
    51..55    in the colour's home column
    56        finished (reached the centre)
"""
from __future__ import annotations

import random
from dataclasses import dataclass, field
from enum import Enum
from typing import Any

TRACK_LENGTH = 52
BASE = -1
LAST_TRACK_PROGRESS = 50
FINISH = 56
TURN_ORDER_HINT = "red -> green -> yellow -> blue (clockwise)"


class Color(str, Enum):
    RED = "red"
    GREEN = "green"
    YELLOW = "yellow"
    BLUE = "blue"


TURN_ORDER: list[Color] = [Color.RED, Color.GREEN, Color.YELLOW, Color.BLUE]
START_INDEX: dict[Color, int] = {Color.RED: 0, Color.GREEN: 13, Color.YELLOW: 26, Color.BLUE: 39}
# Start squares plus the four star squares (8 steps after each start).
SAFE_INDICES = frozenset({0, 8, 13, 21, 26, 34, 39, 47})

# Colours used for each table size, in turn order. Blue (bottom-left) is
# always included so the local player can sit there.
COLORS_FOR_PLAYERS: dict[int, list[Color]] = {
    2: [Color.GREEN, Color.BLUE],
    3: [Color.RED, Color.GREEN, Color.BLUE],
    4: [Color.RED, Color.GREEN, Color.YELLOW, Color.BLUE],
}


class Mode(str, Enum):
    CLASSIC = "classic"  # every token home
    QUICK = "quick"  # first token home wins
    MASTER = "master"  # must capture before entering the home column


class Phase(str, Enum):
    ROLL = "roll"
    MOVE = "move"
    FINISHED = "finished"


class RuleError(ValueError):
    pass


def absolute_index(color: Color, progress: int) -> int | None:
    """Square on the 52-square track, or None when not on the track."""
    if progress < 0 or progress > LAST_TRACK_PROGRESS:
        return None
    return (START_INDEX[color] + progress) % TRACK_LENGTH


def is_safe(abs_index: int) -> bool:
    return abs_index in SAFE_INDICES


@dataclass
class GameConfig:
    mode: Mode = Mode.CLASSIC
    tokens_per_player: int = 4

    def __post_init__(self) -> None:
        self.mode = Mode(self.mode)
        if self.tokens_per_player not in (2, 4):
            raise RuleError("tokens_per_player must be 2 or 4")


@dataclass
class Player:
    color: Color
    name: str
    tokens: list[int]
    user_id: int | None = None
    is_bot: bool = False
    bot_level: str = "med"
    rank: int | None = None
    captures: int = 0
    sixes_rolled: int = 0
    max_captures_in_turn: int = 0
    tokens_lost: int = 0
    rolled_triple_six: bool = False

    @property
    def finished(self) -> bool:
        return self.rank is not None

    def home_count(self) -> int:
        return sum(1 for p in self.tokens if p == FINISH)

    def total_progress(self) -> int:
        return sum(self.tokens)

    def to_dict(self) -> dict[str, Any]:
        return {
            "color": self.color.value,
            "name": self.name,
            "tokens": list(self.tokens),
            "user_id": self.user_id,
            "is_bot": self.is_bot,
            "rank": self.rank,
            "captures": self.captures,
            "home": self.home_count(),
        }


@dataclass
class GameState:
    config: GameConfig
    players: list[Player]
    current: int = 0
    phase: Phase = Phase.ROLL
    dice: int | None = None
    sixes_in_row: int = 0
    captures_this_turn: int = 0
    valid_moves: list[int] = field(default_factory=list)
    turn_number: int = 0
    log: list[dict[str, Any]] = field(default_factory=list)

    # ------------------------------------------------------------------ setup
    @classmethod
    def new(
        cls,
        names: list[str],
        config: GameConfig | None = None,
        *,
        user_ids: list[int | None] | None = None,
        bots: list[bool] | None = None,
        bot_level: str = "med",
        first: int | None = None,
        rng: random.Random | None = None,
    ) -> "GameState":
        n = len(names)
        if n not in COLORS_FOR_PLAYERS:
            raise RuleError("a game needs 2, 3 or 4 players")
        config = config or GameConfig()
        colors = COLORS_FOR_PLAYERS[n]
        user_ids = user_ids or [None] * n
        bots = bots or [False] * n
        players = [
            Player(
                color=colors[i],
                name=names[i],
                tokens=[BASE] * config.tokens_per_player,
                user_id=user_ids[i],
                is_bot=bots[i],
                bot_level=bot_level,
            )
            for i in range(n)
        ]
        rng = rng or random.Random()
        start = first if first is not None else rng.randrange(n)
        return cls(config=config, players=players, current=start)

    # ---------------------------------------------------------------- queries
    @property
    def current_player(self) -> Player:
        return self.players[self.current]

    @property
    def is_over(self) -> bool:
        return self.phase == Phase.FINISHED

    def can_move(self, player: Player, token: int, dice: int) -> bool:
        p = player.tokens[token]
        if p == FINISH:
            return False
        if p == BASE:
            return dice == 6
        target = p + dice
        if target > FINISH:
            return False
        if (
            self.config.mode == Mode.MASTER
            and player.captures == 0
            and target > LAST_TRACK_PROGRESS
        ):
            return False
        return True

    def compute_valid_moves(self, dice: int) -> list[int]:
        player = self.current_player
        return [i for i in range(len(player.tokens)) if self.can_move(player, i, dice)]

    def standings(self) -> list[int]:
        """Player indexes, best first (finished by rank, others by progress)."""
        finished = sorted((i for i, p in enumerate(self.players) if p.rank), key=lambda i: self.players[i].rank)
        rest = sorted(
            (i for i, p in enumerate(self.players) if not p.rank),
            key=lambda i: (-self.players[i].home_count(), -self.players[i].total_progress()),
        )
        return finished + rest

    # ---------------------------------------------------------------- actions
    def roll(self, value: int | None = None, rng: random.Random | None = None) -> list[dict[str, Any]]:
        if self.phase != Phase.ROLL:
            raise RuleError("not time to roll")
        value = value if value is not None else (rng or random).randint(1, 6)
        if not 1 <= value <= 6:
            raise RuleError("dice must be 1..6")
        player = self.current_player
        self.dice = value
        events: list[dict[str, Any]] = [{"kind": "roll", "seat": self.current, "value": value}]
        if value != 6:
            self.sixes_in_row = 0
        else:
            self.sixes_in_row += 1
            player.sixes_rolled += 1
            if self.sixes_in_row == 3:
                player.rolled_triple_six = True
                events.append({"kind": "three_sixes", "seat": self.current})
                self._next_player(events)
                return self._log(events)
        moves = self.compute_valid_moves(value)
        if not moves:
            events.append({"kind": "no_moves", "seat": self.current})
            self._next_player(events)
            return self._log(events)
        self.valid_moves = moves
        self.phase = Phase.MOVE
        return self._log(events)

    def move(self, token: int) -> list[dict[str, Any]]:
        if self.phase != Phase.MOVE or self.dice is None:
            raise RuleError("not time to move")
        if token not in self.valid_moves:
            raise RuleError("that token cannot move")
        seat = self.current
        player = self.current_player
        dice = self.dice
        before = player.tokens[token]
        after = 0 if before == BASE else before + dice
        player.tokens[token] = after

        captured: list[dict[str, int]] = []
        abs_idx = absolute_index(player.color, after)
        if abs_idx is not None and not is_safe(abs_idx):
            for j, other in enumerate(self.players):
                if j == seat:
                    continue
                for k, op in enumerate(other.tokens):
                    if absolute_index(other.color, op) == abs_idx:
                        other.tokens[k] = BASE
                        other.tokens_lost += 1
                        captured.append({"seat": j, "token": k})
        if captured:
            player.captures += len(captured)
            self.captures_this_turn += len(captured)
            player.max_captures_in_turn = max(player.max_captures_in_turn, self.captures_this_turn)

        reached_home = after == FINISH
        events: list[dict[str, Any]] = [
            {
                "kind": "move",
                "seat": seat,
                "token": token,
                "from": before,
                "to": after,
                "captured": captured,
                "reached_home": reached_home,
            }
        ]

        player_done = (
            player.home_count() == len(player.tokens)
            if self.config.mode != Mode.QUICK
            else player.home_count() >= 1
        )
        if player_done:
            self._finish_player(seat, events)
            if self.config.mode == Mode.QUICK:
                self._end_game(events)
                return self._log(events)
            if self._unfinished_count() <= 1:
                self._end_game(events)
                return self._log(events)
            self._next_player(events)
            return self._log(events)

        bonus = dice == 6 or bool(captured) or reached_home
        if bonus:
            self._same_player_again()
        else:
            self._next_player(events)
        return self._log(events)

    def auto_play(self, rng: random.Random | None = None) -> list[dict[str, Any]]:
        """One automatic step for the current player (used for bots and timeouts)."""
        from .bot import choose_move  # local import avoids a cycle

        if self.phase == Phase.ROLL:
            return self.roll(rng=rng)
        if self.phase == Phase.MOVE:
            level = self.current_player.bot_level if self.current_player.is_bot else "med"
            return self.move(choose_move(self, level, rng=rng))
        return []

    # --------------------------------------------------------------- internal
    def _unfinished_count(self) -> int:
        return sum(1 for p in self.players if not p.finished)

    def _finish_player(self, seat: int, events: list[dict[str, Any]]) -> None:
        rank = sum(1 for p in self.players if p.finished) + 1
        self.players[seat].rank = rank
        events.append({"kind": "player_finished", "seat": seat, "rank": rank})

    def _end_game(self, events: list[dict[str, Any]]) -> None:
        for idx in self.standings():
            if not self.players[idx].finished:
                self._finish_player(idx, events)
        self.phase = Phase.FINISHED
        self.valid_moves = []
        self.dice = None
        events.append({"kind": "game_over", "ranking": self.standings()})

    def _same_player_again(self) -> None:
        self.phase = Phase.ROLL
        self.valid_moves = []
        self.turn_number += 1

    def _next_player(self, events: list[dict[str, Any]]) -> None:
        n = len(self.players)
        nxt = self.current
        for _ in range(n):
            nxt = (nxt + 1) % n
            if not self.players[nxt].finished:
                break
        self.current = nxt
        self.phase = Phase.ROLL
        self.valid_moves = []
        self.sixes_in_row = 0
        self.captures_this_turn = 0
        self.turn_number += 1
        events.append({"kind": "turn", "seat": nxt})

    def _log(self, events: list[dict[str, Any]]) -> list[dict[str, Any]]:
        self.log.extend(events)
        if len(self.log) > 60:
            del self.log[: len(self.log) - 60]
        return events

    # ---------------------------------------------------------- serialisation
    def to_dict(self) -> dict[str, Any]:
        return {
            "mode": self.config.mode.value,
            "tokens_per_player": self.config.tokens_per_player,
            "players": [p.to_dict() for p in self.players],
            "current": self.current,
            "phase": self.phase.value,
            "dice": self.dice,
            "sixes_in_row": self.sixes_in_row,
            "valid_moves": list(self.valid_moves),
            "turn_number": self.turn_number,
        }
