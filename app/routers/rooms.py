import json

from fastapi import APIRouter, Depends, HTTPException, Request, WebSocket, WebSocketDisconnect
from sqlalchemy.ext.asyncio import AsyncSession

from ..db import SessionLocal, get_session
from ..deps import get_current_user
from ..game.engine import RuleError
from ..game.rooms import REACTIONS, RoomManager
from ..models import User
from ..schemas import RoomSettings
from ..security import decode_token
from .leaderboard import friend_ids

router = APIRouter(tags=["rooms"])


def rooms_of(request: Request) -> RoomManager:
    return request.app.state.rooms


@router.get("/reactions")
async def reactions() -> list[str]:
    return REACTIONS


@router.post("/rooms")
async def create_room(
    body: RoomSettings,
    request: Request,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> dict:
    """Create a private room. Share its code with up to 3 friends."""
    room = await rooms_of(request).create(session, user, body, "private")
    return room.summary()


@router.post("/matchmaking/quick")
async def quick_match(
    body: RoomSettings,
    request: Request,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> dict:
    """Join an open public table with the same settings, or open a new one.
    Empty seats are filled with computer players after a short wait."""
    room = await rooms_of(request).quick_match(session, user, body)
    return room.summary()


@router.get("/rooms/{code}")
async def get_room(code: str, request: Request, _: User = Depends(get_current_user)) -> dict:
    return rooms_of(request).get(code).summary()


@router.post("/rooms/{code}/join")
async def join_room(
    code: str,
    request: Request,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> dict:
    room = await rooms_of(request).join(session, user, code)
    return room.summary()


@router.post("/rooms/{code}/leave")
async def leave_room(
    code: str,
    request: Request,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> dict:
    await rooms_of(request).leave(session, user, code)
    return {"status": "left"}


@router.post("/rooms/{code}/invite/{friend_id}")
async def invite(
    code: str,
    friend_id: int,
    request: Request,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> dict:
    manager = rooms_of(request)
    room = manager.get(code)
    if room.seat_of(user.id) is None:
        raise HTTPException(403, "Join the room first")
    if friend_id not in await friend_ids(session, user.id):
        raise HTTPException(403, "You can only invite friends")
    await manager.invite(room, user, friend_id)
    return {"status": "invited"}


@router.websocket("/ws/rooms/{code}")
async def room_socket(ws: WebSocket, code: str, token: str = "") -> None:
    """Live match channel. The app passes its sign-in token as ?token=..."""
    manager: RoomManager = ws.app.state.rooms
    user_id = decode_token(token)
    room = manager.rooms.get(code.upper())
    await ws.accept()
    if user_id is None:
        await ws.close(code=4401)
        return
    if room is None or room.seat_of(user_id) is None:
        await ws.close(code=4404)
        return
    async with SessionLocal() as session:
        if await session.get(User, user_id) is None:
            await ws.close(code=4401)
            return
    await manager.connect(room, user_id, ws)
    try:
        while True:
            raw = await ws.receive_text()
            try:
                msg = json.loads(raw)
                if not isinstance(msg, dict):
                    raise ValueError
                await manager.handle(room, user_id, msg)
            except (RuleError, ValueError, HTTPException) as exc:
                detail = getattr(exc, "detail", None) or str(exc) or "Bad message"
                await ws.send_text(json.dumps({"type": "error", "message": detail}))
    except WebSocketDisconnect:
        pass
    finally:
        await manager.disconnect(room, user_id, ws)
