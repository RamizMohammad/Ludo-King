from datetime import datetime, timedelta, timezone

from fastapi import APIRouter, Depends, HTTPException, Request
from sqlalchemy import desc, func, select
from sqlalchemy.ext.asyncio import AsyncSession

from ..catalog import ACHIEVEMENTS, DAILY_REWARDS, QUEST_REWARD, QUEST_TARGET_WINS
from ..db import get_session
from ..deps import get_current_user
from ..models import Match, MatchPlayer, User
from ..schemas import ProfileUpdate, PublicUser, UserOut

router = APIRouter(tags=["users"])


@router.get("/me", response_model=UserOut)
async def me(user: User = Depends(get_current_user)) -> UserOut:
    return UserOut.of(user)


@router.patch("/me", response_model=UserOut)
async def update_me(
    body: ProfileUpdate,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> UserOut:
    if body.display_name is not None:
        user.display_name = body.display_name.strip()
    if body.avatar_color is not None:
        user.avatar_color = body.avatar_color
    await session.commit()
    return UserOut.of(user)


@router.get("/users/{user_id}", response_model=PublicUser)
async def get_user(user_id: int, _: User = Depends(get_current_user), session: AsyncSession = Depends(get_session)):
    other = await session.get(User, user_id)
    if other is None:
        raise HTTPException(404, "Player not found")
    return PublicUser.of(other)


@router.get("/me/matches")
async def my_matches(
    limit: int = 20,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> list[dict]:
    rows = (
        await session.execute(
            select(MatchPlayer, Match)
            .join(Match, Match.id == MatchPlayer.match_id)
            .where(MatchPlayer.user_id == user.id)
            .order_by(desc(Match.finished_at))
            .limit(min(limit, 100))
        )
    ).all()
    return [
        {
            "match_id": m.id,
            "rank": mp.rank,
            "players": m.player_count,
            "mode": m.mode,
            "kind": m.kind,
            "coins_delta": mp.coins_delta,
            "xp_gained": mp.xp_gained,
            "finished_at": m.finished_at.isoformat() if m.finished_at else None,
        }
        for mp, m in rows
    ]


@router.get("/achievements")
async def achievements(user: User = Depends(get_current_user)) -> list[dict]:
    have = set(user.achievements or [])
    return [
        {"id": key, "name": name, "description": desc_, "earned": key in have}
        for key, (name, desc_) in ACHIEVEMENTS.items()
    ]


async def wins_today(session: AsyncSession, user_id: int) -> int:
    start = datetime.now(timezone.utc).replace(hour=0, minute=0, second=0, microsecond=0)
    return (
        await session.execute(
            select(func.count())
            .select_from(MatchPlayer)
            .join(Match, Match.id == MatchPlayer.match_id)
            .where(MatchPlayer.user_id == user_id, MatchPlayer.rank == 1, Match.finished_at >= start)
        )
    ).scalar_one()


def daily_status(user: User) -> dict:
    today = datetime.now(timezone.utc).date()
    claimed_today = user.last_daily_claim == today
    continues = user.last_daily_claim == today - timedelta(days=1)
    if claimed_today:
        day = user.daily_streak
    else:
        day = user.daily_streak + 1 if continues else 1
    amount = DAILY_REWARDS[min(day, len(DAILY_REWARDS)) - 1]
    return {
        "day": day,
        "amount": amount,
        "claimable": not claimed_today,
        "schedule": DAILY_REWARDS,
        "spin_available": user.last_spin != today,
    }


@router.get("/home")
async def home(
    request: Request,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> dict:
    from .leaderboard import weekly_rank

    rooms = request.app.state.rooms
    online_since = datetime.now(timezone.utc) - timedelta(minutes=5)
    online = (await session.execute(select(func.count()).select_from(User).where(User.last_seen_at >= online_since))).scalar_one()
    wins = await wins_today(session, user.id)
    today = datetime.now(timezone.utc).date()
    return {
        "user": UserOut.of(user).model_dump(),
        "online_count": max(online, rooms.connected_count()),
        "daily": daily_status(user),
        "quest": {
            "title": f"Win {QUEST_TARGET_WINS} matches today",
            "progress": min(wins, QUEST_TARGET_WINS),
            "target": QUEST_TARGET_WINS,
            "reward": QUEST_REWARD,
            "claimable": wins >= QUEST_TARGET_WINS and user.last_quest_claim != today,
            "claimed": user.last_quest_claim == today,
        },
        "weekly": await weekly_rank(session, user.id),
        "invites": rooms.pending_invites(user.id),
        "current_room": (lambda r: r.code if r else None)(rooms.room_of(user.id)),
    }
