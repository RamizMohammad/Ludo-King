from functools import lru_cache

from pydantic_settings import BaseSettings, SettingsConfigDict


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


@lru_cache
def get_settings() -> Settings:
    return Settings()
