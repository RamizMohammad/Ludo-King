from __future__ import annotations

from typing import Literal

from pydantic import BaseModel, Field

from .catalog import level_info
from .models import User


class GuestLogin(BaseModel):
    device_id: str = Field(min_length=8, max_length=64)
    display_name: str | None = Field(default=None, max_length=32)


class Credentials(BaseModel):
    username: str = Field(min_length=3, max_length=32, pattern=r"^[A-Za-z0-9_.]+$")
    password: str = Field(min_length=6, max_length=128)


class ProfileUpdate(BaseModel):
    display_name: str | None = Field(default=None, min_length=1, max_length=32)
    avatar_color: str | None = Field(default=None, pattern=r"^(red|green|yellow|blue)$")


class UserOut(BaseModel):
    id: int
    username: str | None
    display_name: str
    avatar_color: str
    friend_code: str
    coins: int
    xp: int
    level: int
    xp_in_level: int
    xp_for_next: int
    games: int
    wins: int
    win_rate: float
    captures: int
    best_streak: int
    achievements: list[str]
    equipped: dict[str, str]

    @classmethod
    def of(cls, u: User) -> "UserOut":
        info = level_info(u.xp)
        return cls(
            id=u.id,
            username=u.username,
            display_name=u.display_name,
            avatar_color=u.avatar_color,
            friend_code=u.friend_code,
            coins=u.coins,
            xp=u.xp,
            level=info["level"],
            xp_in_level=info["xp_in_level"],
            xp_for_next=info["xp_for_next"],
            games=u.games,
            wins=u.wins,
            win_rate=round(100 * u.wins / u.games, 1) if u.games else 0.0,
            captures=u.captures,
            best_streak=u.best_streak,
            achievements=list(u.achievements or []),
            equipped={
                "dice": u.equipped_dice,
                "tokens": u.equipped_tokens,
                "board": u.equipped_board,
                "frame": u.equipped_frame,
            },
        )


class PublicUser(BaseModel):
    id: int
    display_name: str
    avatar_color: str
    level: int
    frame: str

    @classmethod
    def of(cls, u: User) -> "PublicUser":
        return cls(
            id=u.id,
            display_name=u.display_name,
            avatar_color=u.avatar_color,
            level=level_info(u.xp)["level"],
            frame=u.equipped_frame,
        )


class AuthOut(BaseModel):
    token: str
    user: UserOut


class RoomSettings(BaseModel):
    max_players: int = Field(default=4, ge=2, le=4)
    mode: str = Field(default="classic", pattern=r"^(classic|quick|master)$")
    tokens_per_player: Literal[2, 4] = 4
    entry_coins: int = Field(default=0, ge=0, le=100_000)


class FriendRequest(BaseModel):
    friend_code: str = Field(min_length=4, max_length=32)
