from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy.ext.asyncio import AsyncSession
from sqlalchemy import select

from ..catalog import EQUIP_FIELD, ITEMS_BY_ID, STORE_ITEMS
from ..db import get_session
from ..deps import get_current_user
from ..models import OwnedItem, User
from ..schemas import UserOut

router = APIRouter(prefix="/store", tags=["store"])


async def _owned(session: AsyncSession, user: User) -> set[str]:
    rows = (await session.execute(select(OwnedItem.item_id).where(OwnedItem.user_id == user.id))).scalars()
    return set(rows)


@router.get("/items")
async def items(user: User = Depends(get_current_user), session: AsyncSession = Depends(get_session)) -> list[dict]:
    """Cosmetic items bought with in-game coins. There are no real-money purchases."""
    owned = await _owned(session, user)
    equipped = UserOut.of(user).equipped
    return [
        {
            "id": i.id,
            "slot": i.slot,
            "name": i.name,
            "description": i.description,
            "price": i.price,
            "owned": i.id in owned or i.price == 0,
            "equipped": equipped.get(i.slot) == i.id,
        }
        for i in STORE_ITEMS
    ]


@router.post("/items/{item_id}/buy", response_model=UserOut)
async def buy(item_id: str, user: User = Depends(get_current_user), session: AsyncSession = Depends(get_session)) -> UserOut:
    item = ITEMS_BY_ID.get(item_id)
    if item is None:
        raise HTTPException(404, "Item not found")
    owned = await _owned(session, user)
    if item.id in owned or item.price == 0:
        raise HTTPException(409, "You already own this")
    if user.coins < item.price:
        raise HTTPException(402, "Not enough coins")
    user.coins -= item.price
    session.add(OwnedItem(user_id=user.id, item_id=item.id))
    paid_items = sum(1 for i in owned if i in ITEMS_BY_ID and ITEMS_BY_ID[i].price > 0) + 1
    if paid_items >= 5:
        user.achievements = sorted(set(user.achievements or []) | {"collector"})
    await session.commit()
    return UserOut.of(user)


@router.post("/items/{item_id}/equip", response_model=UserOut)
async def equip(item_id: str, user: User = Depends(get_current_user), session: AsyncSession = Depends(get_session)) -> UserOut:
    item = ITEMS_BY_ID.get(item_id)
    if item is None:
        raise HTTPException(404, "Item not found")
    if item.price and item.id not in await _owned(session, user):
        raise HTTPException(403, "Buy this item first")
    setattr(user, EQUIP_FIELD[item.slot], item.id)
    await session.commit()
    return UserOut.of(user)
