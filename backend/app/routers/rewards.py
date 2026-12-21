import random
from datetime import datetime, timedelta, timezone

from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy.ext.asyncio import AsyncSession

from ..catalog import DAILY_REWARDS, QUEST_REWARD, QUEST_TARGET_WINS, SPIN_PRIZES
from ..db import get_session
from ..deps import get_current_user
from ..models import User
from .users import daily_status, wins_today

router = APIRouter(prefix="/rewards", tags=["rewards"])
_rng = random.SystemRandom()


@router.get("/daily")
async def daily(user: User = Depends(get_current_user)) -> dict:
    return daily_status(user)


@router.post("/daily/claim")
async def claim_daily(user: User = Depends(get_current_user), session: AsyncSession = Depends(get_session)) -> dict:
    today = datetime.now(timezone.utc).date()
    if user.last_daily_claim == today:
        raise HTTPException(409, "Already claimed today")
    user.daily_streak = user.daily_streak + 1 if user.last_daily_claim == today - timedelta(days=1) else 1
    amount = DAILY_REWARDS[min(user.daily_streak, len(DAILY_REWARDS)) - 1]
    user.coins += amount
    user.last_daily_claim = today
    await session.commit()
    return {"amount": amount, "day": user.daily_streak, "coins": user.coins}


@router.post("/spin")
async def spin(user: User = Depends(get_current_user), session: AsyncSession = Depends(get_session)) -> dict:
    today = datetime.now(timezone.utc).date()
    if user.last_spin == today:
        raise HTTPException(409, "Your free spin is back tomorrow")
    prizes = [p for p, _ in SPIN_PRIZES]
    weights = [w for _, w in SPIN_PRIZES]
    index = _rng.choices(range(len(prizes)), weights=weights)[0]
    user.coins += prizes[index]
    user.last_spin = today
    await session.commit()
    return {"amount": prizes[index], "index": index, "prizes": prizes, "coins": user.coins}


@router.post("/quest/claim")
async def claim_quest(user: User = Depends(get_current_user), session: AsyncSession = Depends(get_session)) -> dict:
    today = datetime.now(timezone.utc).date()
    if user.last_quest_claim == today:
        raise HTTPException(409, "Already claimed today")
    if await wins_today(session, user.id) < QUEST_TARGET_WINS:
        raise HTTPException(409, "Quest not finished yet")
    user.coins += QUEST_REWARD
    user.last_quest_claim = today
    await session.commit()
    return {"amount": QUEST_REWARD, "coins": user.coins}
