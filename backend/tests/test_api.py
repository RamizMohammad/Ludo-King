import os
import tempfile

_db = os.path.join(tempfile.mkdtemp(), "test.db")
os.environ["DATABASE_URL"] = f"sqlite+aiosqlite:///{_db}"
os.environ["TURN_SECONDS"] = "0"
os.environ["BOT_DELAY_SECONDS"] = "0.01"
os.environ["FILL_BOTS_AFTER_SECONDS"] = "60"

from fastapi.testclient import TestClient  # noqa: E402

from app.main import app  # noqa: E402


def login(client, device):
    r = client.post("/auth/guest", json={"device_id": device, "display_name": device[:6]})
    assert r.status_code == 200, r.text
    return {"Authorization": f"Bearer {r.json()['token']}"}, r.json()["user"]


def test_full_flow():
    with TestClient(app) as client:
        h1, u1 = login(client, "device-alpha-1")
        h2, u2 = login(client, "device-bravo-2")
        assert u1["coins"] == 5000

        # friends
        r = client.post("/friends/requests", json={"friend_code": u2["friend_code"]}, headers=h1)
        assert r.json()["status"] == "pending"
        assert client.post(f"/friends/{u1['id']}/accept", headers=h2).json()["status"] == "friends"
        assert client.get("/friends", headers=h1).json()["friends"][0]["user_id"] == u2["id"]

        # private room with an entry fee
        room = client.post("/rooms", json={"max_players": 4, "entry_coins": 100}, headers=h1).json()
        code = room["code"]
        assert client.get("/me", headers=h1).json()["coins"] == 4900
        assert client.post(f"/rooms/{code}/invite/{u2['id']}", headers=h1).status_code == 200
        assert client.get("/home", headers=h2).json()["invites"][0]["code"] == code
        assert client.post(f"/rooms/{code}/join", json={}, headers=h2).status_code == 200
        # bravo leaves again and gets the entry back
        client.post(f"/rooms/{code}/leave", headers=h2)
        assert client.get("/me", headers=h2).json()["coins"] == 5000

        token = h1["Authorization"].split()[1]
        with client.websocket_connect(f"/ws/rooms/{code}?token={token}") as ws:
            first = ws.receive_json()
            assert first["room"]["status"] == "lobby"
            ws.send_json({"type": "start", "fill_bots": True})
            results = None
            for _ in range(50000):
                msg = ws.receive_json()
                if msg["type"] == "state" and msg["results"]:
                    results = msg["results"]
                    break
            assert results is not None
            assert sorted(r["rank"] for r in results) == [1, 2, 3, 4]

        me = client.get("/me", headers=h1).json()
        assert me["games"] == 1
        mine = next(r for r in results if r["user_id"] == u1["id"])
        assert me["coins"] == 4900 + mine["coins_delta"] + 100
        assert len(client.get("/me/matches", headers=h1).json()) == 1
        board = client.get("/leaderboard?period=weekly", headers=h1).json()
        assert board["me"]["user_id"] == u1["id"]


def test_rewards_and_store():
    with TestClient(app) as client:
        h, u = login(client, "device-charlie-3")
        r = client.post("/rewards/daily/claim", headers=h)
        assert r.json()["amount"] == 100
        assert client.post("/rewards/daily/claim", headers=h).status_code == 409
        spin = client.post("/rewards/spin", headers=h).json()
        assert spin["amount"] in spin["prizes"]
        coins = client.get("/me", headers=h).json()["coins"]
        r = client.post("/store/items/frame_flame/buy", headers=h)
        assert r.status_code == 200 and r.json()["coins"] == coins - 1800
        r = client.post("/store/items/frame_flame/equip", headers=h)
        assert r.json()["equipped"]["frame"] == "frame_flame"
        assert client.post("/store/items/board_golden_palace/equip", headers=h).status_code == 403


def test_register_and_login():
    with TestClient(app) as client:
        h, _ = login(client, "device-delta-4")
        assert client.post("/auth/register", json={"username": "delta", "password": "secret1"}, headers=h).status_code == 200
        r = client.post("/auth/login", json={"username": "Delta", "password": "secret1"})
        assert r.status_code == 200
        assert client.post("/auth/login", json={"username": "delta", "password": "nope123"}).status_code == 401


def test_quick_match_pairs_players():
    with TestClient(app) as client:
        h1, _ = login(client, "device-echo-5")
        h2, _ = login(client, "device-fox-6")
        a = client.post("/matchmaking/quick", json={"max_players": 2}, headers=h1).json()
        assert a["status"] == "lobby"
        client.post("/matchmaking/quick", json={"max_players": 2}, headers=h2)
        assert client.get(f"/rooms/{a['code']}", headers=h1).json()["status"] == "playing"
