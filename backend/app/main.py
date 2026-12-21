import logging
from contextlib import asynccontextmanager

from fastapi import FastAPI
from fastapi.middleware.cors import CORSMiddleware

from .config import get_settings
from .db import SessionLocal, create_tables
from .game.rooms import RoomManager
from .routers import auth, friends, leaderboard, rewards, rooms, store, users

logging.basicConfig(level=logging.INFO)


@asynccontextmanager
async def lifespan(app: FastAPI):
    if settings.secret_key == "change-me":
        logging.getLogger("ludo").warning("SECRET_KEY is the default. Set a long random SECRET_KEY in .env before going live.")
    await create_tables()
    app.state.rooms = RoomManager(SessionLocal)
    yield


settings = get_settings()
app = FastAPI(title=f"{settings.app_name} API", version="0.1.0", lifespan=lifespan)
app.add_middleware(
    CORSMiddleware,
    allow_origins=[o.strip() for o in settings.cors_origins.split(",") if o.strip()],
    allow_methods=["*"],
    allow_headers=["*"],
)

for r in (auth, users, leaderboard, friends, rooms, store, rewards):
    app.include_router(r.router)


@app.get("/health")
async def health() -> dict:
    return {"status": "ok"}
