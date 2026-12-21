from functools import lru_cache

from pydantic import field_validator
from pydantic_settings import BaseSettings, SettingsConfigDict
from sqlalchemy.engine import make_url


class Settings(BaseSettings):
    model_config = SettingsConfigDict(env_file=".env", extra="ignore")

    app_name: str = "Ludo"
    database_url: str = "postgresql+asyncpg://ludo:ludo@localhost:5432/ludo"
    secret_key: str = "change-me"
    token_days: int = 30
    cors_origins: str = "*"

    starting_coins: int = 5000
    turn_seconds: int = 15
    bot_delay_seconds: float = 0.9
    # Public quick-play tables start with bots if no one else joins in time.
    fill_bots_after_seconds: int = 20
    # A player who times out this many turns in a row is played by the computer.
    max_timeouts_before_auto: int = 3

    @field_validator("database_url")
    @classmethod
    def use_async_postgres_driver(cls, value: str) -> str:
        url = make_url(value)
        if url.drivername in {"postgres", "postgresql"}:
            return url.set(drivername="postgresql+asyncpg").render_as_string(
                hide_password=False
            )
        return value


@lru_cache
def get_settings() -> Settings:
    return Settings()
