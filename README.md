# Ludo backend

FastAPI server for the Android Ludo game: player accounts, live online matches over WebSockets, private rooms, friends, leaderboards, daily rewards and a coins-only cosmetic store. Postgres stores players and match history; live rooms are kept in memory.

## Run with Docker (VPS)

```bash
cd backend
cp .env.example .env          # set SECRET_KEY and DATABASE_URL
docker network create proxy_network  # once, if it does not already exist
docker compose up -d --build
curl http://127.0.0.1:8013/health
```

The API listens on port `8013` and joins the external `proxy_network` Docker network so your reverse proxy can reach it. `nginx.example.conf` shows a site block; the `/ws/` location needs the `Upgrade` headers or live matches won't connect.
Set `DATABASE_URL` to your PostgreSQL connection string (for example, `postgresql://user:password@host:5432/ludo`); the app uses the asyncpg driver for standard PostgreSQL URLs.

Tables are created on first start. API docs are at `/docs`.

## Run locally without Docker

```bash
cd backend
python -m venv .venv && . .venv/bin/activate
pip install -r requirements-dev.txt
# any Postgres works; or SQLite for a quick try:
export DATABASE_URL=sqlite+aiosqlite:///./ludo.db
uvicorn app.main:app --reload
```

Tests (rules engine + API, SQLite):

```bash
pip install -r requirements-dev.txt
pytest
```

## Layout

```
app/
  main.py            app, routers, startup
  config.py          settings from env / .env
  db.py, models.py   SQLAlchemy (users, friends, matches, owned items)
  security.py        JWT + password hashing
  catalog.py         store items, achievements, levels, payouts, rewards
  game/engine.py     Ludo rules (pure Python, mirrored in the app's engine module)
  game/bot.py        computer player (easy / med / pro)
  game/rooms.py      rooms, seats, turn timer, bots, results
  routers/           auth, users/home, friends, leaderboard, rooms + WebSocket, store, rewards
```

## Rules implemented

* 2, 3 or 4 players; 2 or 4 tokens each. Turn order is clockwise: red, green, yellow, blue.
* Roll a 6 to leave the base. A 6, a capture, or bringing a token home gives another roll. Three 6s in a row ends the turn.
* Landing on an opponent sends it back to its base, except on the 8 safe squares (the 4 start squares and the 4 stars).
* Exact roll needed to reach the centre.
* Modes: **classic** (all tokens home), **quick** (first token home wins, others ranked by progress), **master** (you must capture at least once before any token may enter your home column).
* The match runs until one player is left; everyone gets a finishing place.

## Accounts

* `POST /auth/guest {device_id, display_name}` signs in with the app's install id and creates the player on first launch (starts with `STARTING_COINS`).
* `POST /auth/register {username, password}` (signed in) adds a username so the account can be used on another phone; `POST /auth/login` signs in with it.
* Every other call needs `Authorization: Bearer <token>`.

## Main endpoints

| Method | Path | What it does |
|---|---|---|
| GET | `/home` | Home screen data: profile, online count, daily reward, daily quest, weekly rank, room invites |
| GET/PATCH | `/me` | Profile; change display name or avatar colour |
| GET | `/me/matches` | Match history |
| GET | `/achievements` | All achievements with earned flags |
| GET | `/leaderboard?scope=global\|friends&period=weekly\|monthly\|all` | Points table plus your own row |
| GET | `/friends` | Friends with live status, incoming and outgoing requests, your friend code |
| POST | `/friends/requests {friend_code}` | Add by friend code or username |
| POST | `/friends/{id}/accept`, DELETE `/friends/{id}` | Accept / remove |
| POST | `/rooms {max_players, mode, tokens_per_player, entry_coins}` | Create a private room, returns its code (`LUDO-1234`) |
| POST | `/rooms/{code}/join`, `/rooms/{code}/leave` | Join or leave (entry coins are held while seated and refunded if you leave before the start) |
| POST | `/rooms/{code}/invite/{friend_id}` | Invite a friend; it shows up in their `/home` invites |
| POST | `/matchmaking/quick {settings}` | Join an open public table with the same settings or open one; empty seats get computer players after `FILL_BOTS_AFTER_SECONDS` |
| GET | `/store/items`, POST `/store/items/{id}/buy`, `/store/items/{id}/equip` | Cosmetic items for coins |
| GET | `/rewards/daily`, POST `/rewards/daily/claim`, `/rewards/spin`, `/rewards/quest/claim` | Daily streak, free daily spin, daily quest |

There are no real-money purchases anywhere.

## Live match protocol

Connect to `ws(s)://<host>/ws/rooms/<CODE>?token=<token>` after creating or joining the room.

Client sends JSON:

```json
{"type": "start", "fill_bots": true}   // host, in the lobby
{"type": "roll"}
{"type": "move", "token": 2}
{"type": "reaction", "emoji": "🔥"}    // one of GET /reactions
{"type": "ping"}
```

Server sends:

* `{"type": "state", "room": {...}, "game": {...} | null, "events": [...], "deadline_ms": ..., "server_time_ms": ..., "results": [...] | null}` after every change. `game` has `players` (colour, name, token progress list, rank, home count), `current`, `phase` (`roll` / `move` / `finished`), `dice`, `valid_moves`. Token progress: `-1` base, `0..50` main track from the colour's own start square, `51..55` home column, `56` home.
* `{"type": "reaction", "seat": 1, "emoji": "😂"}`
* `{"type": "error", "message": "It's not your turn"}`

Each human turn has `TURN_SECONDS`; when time runs out the server plays that turn. After `MAX_TIMEOUTS_BEFORE_AUTO` timeouts in a row (or if the player leaves) the computer keeps playing for them until they act again.

When the match ends, `results` lists every seat with rank, coins won or lost, and XP. The pot is `entry_coins × seats`; the winner takes it all with 2 players, 90/10 with 3, and 92.5/7.5 with 4.

## Scaling note

Rooms live in the API process, so run one worker (the Dockerfile does). To run several instances later, move rooms to Redis and route each room's sockets to one instance.
