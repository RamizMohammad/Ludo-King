from datetime import timedelta

from fastapi import Depends, HTTPException, status
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer
from sqlalchemy.ext.asyncio import AsyncSession

from .db import get_session
from .models import User, utcnow
from .security import decode_token

bearer = HTTPBearer(auto_error=False)


async def get_current_user(
    creds: HTTPAuthorizationCredentials | None = Depends(bearer),
    session: AsyncSession = Depends(get_session),
) -> User:
    user_id = decode_token(creds.credentials) if creds else None
    user = await session.get(User, user_id) if user_id else None
    if user is None:
        raise HTTPException(status.HTTP_401_UNAUTHORIZED, "Sign in again")
    now = utcnow()
    last = user.last_seen_at
    if last.tzinfo is None:  # SQLite drops the timezone
        last = last.replace(tzinfo=now.tzinfo)
    if now - last > timedelta(seconds=60):
        user.last_seen_at = now
        await session.commit()
    return user
