from fastapi import APIRouter, Depends, HTTPException
from sqlalchemy import select
from sqlalchemy.exc import IntegrityError
from sqlalchemy.ext.asyncio import AsyncSession

from ..catalog import FREE_ITEMS
from ..config import get_settings
from ..db import get_session
from ..deps import get_current_user
from ..models import OwnedItem, User
from ..schemas import AuthOut, Credentials, GuestLogin, UserOut
from ..security import create_token, hash_password, verify_password

router = APIRouter(prefix="/auth", tags=["auth"])


@router.post("/guest", response_model=AuthOut)
async def guest_login(body: GuestLogin, session: AsyncSession = Depends(get_session)) -> AuthOut:
    """Sign in with the app's install id. Creates the player on first launch."""
    user = (await session.execute(select(User).where(User.device_id == body.device_id))).scalar_one_or_none()
    if user is None:
        name = (body.display_name or "").strip() or f"Player{body.device_id[-4:].upper()}"
        user = User(device_id=body.device_id, display_name=name, coins=get_settings().starting_coins, achievements=[])
        user.items = [OwnedItem(item_id=i) for i in sorted(FREE_ITEMS)]
        session.add(user)
        await session.commit()
        await session.refresh(user)
    return AuthOut(token=create_token(user.id), user=UserOut.of(user))


@router.post("/register", response_model=UserOut)
async def register(
    body: Credentials,
    user: User = Depends(get_current_user),
    session: AsyncSession = Depends(get_session),
) -> UserOut:
    """Add a username and password to the current (guest) player so they can sign in on another phone."""
    if user.username:
        raise HTTPException(409, "This account already has a username")
    user.username = body.username.lower()
    user.password_hash = hash_password(body.password)
    try:
        await session.commit()
    except IntegrityError:
        await session.rollback()
        raise HTTPException(409, "That username is taken") from None
    return UserOut.of(user)


@router.post("/login", response_model=AuthOut)
async def login(body: Credentials, session: AsyncSession = Depends(get_session)) -> AuthOut:
    user = (await session.execute(select(User).where(User.username == body.username.lower()))).scalar_one_or_none()
    if user is None or not verify_password(body.password, user.password_hash):
        raise HTTPException(401, "Wrong username or password")
    return AuthOut(token=create_token(user.id), user=UserOut.of(user))
