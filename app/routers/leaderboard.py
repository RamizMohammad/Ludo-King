from datetime import datetime, timedelta, timezone

from fastapi import APIRouter, Depends, Query
from sqlalchemy import case, func, or_, select
from sqlalchemy.ext.asyncio import AsyncSession

from ..catalog import level_info
from ..db import get_session
from ..deps import get_current_user
from ..models import Friendship, Match, MatchPlayer, User

router = APIRouter(prefix="/leaderboard", tags=["leaderboard"])


def period_start(period: str) -> datetime | None:
    now = datetime.now(timezone.utc)
    today = now.replace(hour=0, minute=0, second=0, microsecond=0)
    if period == "weekly":
        return today - timedelta(days=today.weekday())
    if period == "monthly":
        return today.replace(day=1)
    return None


async def friend_ids(session: AsyncSession, user_id: int) -> set[int]:
    rows = (
        await session.execute(
            select(Friendship.requester_id, Friendship.addressee_id).where(
                Friendship.accepted.is_(True),
                or_(Friendship.requester_id == user_id, Friendship.addressee_id == user_id),
            )
        )
    ).all()
    return {a if b == user_id else b for a, b in rows}


async def _standings(session: AsyncSession, period: str, only: set[int] | None):
    since = period_start(period)
    points = func.coalesce(func.sum(MatchPlayer.points), 0).label("points")
    wins = func.coalesce(func.sum(case((MatchPlayer.rank == 1, 1), else_=0)), 0).label("wins")
    games = func.count(MatchPlayer.id).label("games")
    q = (
        select(MatchPlayer.user_id, points, wins, games)
        .join(Match, Match.id == MatchPlayer.match_id)
        .where(MatchPlayer.user_id.is_not(None))
        .group_by(MatchPlayer.user_id)
        .order_by(points.desc(), wins.desc())
    )
    if since is not None:
        q = q.where(Match.finished_at >= since)
    if only is not None:
        q = q.where(MatchPlayer.user_id.in_(only))
    return (await session.execute(q)).all()


async def weekly_rank(session: AsyncSession, user_id: int) -> dict:
    rows = await _standings(session, "weekly", None)
    for i, row in enumerate(rows, start=1):
        if row.user_id == user_id:
            return {"rank": i, "points": int(row.points), "top_percent": max(1, round(100 * i / len(rows)))}
    return {"rank": None, "points": 0, "top_percent": None}


@router.get("")
async def leaderboard(
    scope: str = Query("global", pattern="^(global|friends)$"),
    period: str = Query("weekly", pattern="^(weekly|monthly|all)$"),
    limit: int = Query(50, ge=1, le=100),
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> dict:
    only = None
    if scope == "friends":
        only = await friend_ids(session, user.id) | {user.id}
    rows = await _standings(session, period, only)
    ids = [r.user_id for r in rows[:limit]]
    users = {u.id: u for u in (await session.execute(select(User).where(User.id.in_(ids + [user.id])))).scalars()}

    def entry(rank: int, row) -> dict:
        u = users.get(row.user_id)
        games = int(row.games)
        wins = int(row.wins)
        return {
            "rank": rank,
            "user_id": row.user_id,
            "name": u.display_name if u else "Player",
            "avatar_color": u.avatar_color if u else "blue",
            "level": level_info(u.xp)["level"] if u else 1,
            "points": int(row.points),
            "wins": wins,
            "win_rate": round(100 * wins / games, 1) if games else 0.0,
        }

    top = [entry(i, r) for i, r in enumerate(rows[:limit], start=1)]
    mine = next((entry(i, r) for i, r in enumerate(rows, start=1) if r.user_id == user.id), None)
    return {"scope": scope, "period": period, "entries": top, "me": mine}
