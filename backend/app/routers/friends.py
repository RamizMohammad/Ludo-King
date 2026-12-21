from datetime import datetime, timedelta, timezone

from fastapi import APIRouter, Depends, HTTPException, Request
from sqlalchemy import and_, or_, select
from sqlalchemy.ext.asyncio import AsyncSession

from ..catalog import level_info
from ..db import get_session
from ..deps import get_current_user
from ..models import Friendship, User
from ..schemas import FriendRequest

router = APIRouter(prefix="/friends", tags=["friends"])


def _online(user: User) -> bool:
    last = user.last_seen_at
    if last.tzinfo is None:
        last = last.replace(tzinfo=timezone.utc)
    return datetime.now(timezone.utc) - last < timedelta(minutes=5)


@router.get("")
async def list_friends(
    request: Request,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> dict:
    rooms = request.app.state.rooms
    links = (
        await session.execute(
            select(Friendship).where(or_(Friendship.requester_id == user.id, Friendship.addressee_id == user.id))
        )
    ).scalars().all()
    other_ids = {f.addressee_id if f.requester_id == user.id else f.requester_id for f in links}
    others = {u.id: u for u in (await session.execute(select(User).where(User.id.in_(other_ids)))).scalars()}
    my_room = rooms.room_of(user.id)

    friends, incoming, outgoing = [], [], []
    for f in links:
        oid = f.addressee_id if f.requester_id == user.id else f.requester_id
        other = others.get(oid)
        if other is None:
            continue
        status = rooms.status_of(oid) or ("online" if _online(other) else "offline")
        if my_room and rooms.room_of(oid) is my_room:
            status = "in_your_room"
        item = {
            "user_id": oid,
            "name": other.display_name,
            "avatar_color": other.avatar_color,
            "level": level_info(other.xp)["level"],
            "status": status,
        }
        if f.accepted:
            friends.append(item)
        elif f.requester_id == user.id:
            outgoing.append(item)
        else:
            incoming.append(item)
    order = {"in_your_room": 0, "online": 1, "in_lobby": 2, "in_match": 3, "offline": 4}
    friends.sort(key=lambda x: (order.get(x["status"], 9), x["name"].lower()))
    return {"friend_code": user.friend_code, "friends": friends, "incoming": incoming, "outgoing": outgoing}


@router.post("/requests")
async def send_request(
    body: FriendRequest,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> dict:
    code = body.friend_code.strip()
    other = (
        await session.execute(select(User).where(or_(User.friend_code == code.upper(), User.username == code.lower())))
    ).scalar_one_or_none()
    if other is None:
        raise HTTPException(404, "No player with that code")
    if other.id == user.id:
        raise HTTPException(400, "That's your own code")
    existing = (
        await session.execute(
            select(Friendship).where(
                or_(
                    and_(Friendship.requester_id == user.id, Friendship.addressee_id == other.id),
                    and_(Friendship.requester_id == other.id, Friendship.addressee_id == user.id),
                )
            )
        )
    ).scalar_one_or_none()
    if existing:
        if not existing.accepted and existing.requester_id == other.id:
            existing.accepted = True  # they already asked us: accept
            await session.commit()
            return {"status": "friends"}
        return {"status": "friends" if existing.accepted else "pending"}
    session.add(Friendship(requester_id=user.id, addressee_id=other.id))
    await session.commit()
    return {"status": "pending"}


@router.post("/{other_id}/accept")
async def accept(other_id: int, user: User = Depends(get_current_user), session: AsyncSession = Depends(get_session)) -> dict:
    link = (
        await session.execute(
            select(Friendship).where(Friendship.requester_id == other_id, Friendship.addressee_id == user.id)
        )
    ).scalar_one_or_none()
    if link is None:
        raise HTTPException(404, "No request from that player")
    link.accepted = True
    await session.commit()
    return {"status": "friends"}


@router.delete("/{other_id}")
async def remove(other_id: int, user: User = Depends(get_current_user), session: AsyncSession = Depends(get_session)) -> dict:
    links = (
        await session.execute(
            select(Friendship).where(
                or_(
                    and_(Friendship.requester_id == user.id, Friendship.addressee_id == other_id),
                    and_(Friendship.requester_id == other_id, Friendship.addressee_id == user.id),
                )
            )
        )
    ).scalars().all()
    for link in links:
        await session.delete(link)
    await session.commit()
    return {"status": "removed"}
