"""Static game data: store items, achievements, levels, payouts, rewards."""
from __future__ import annotations

from dataclasses import dataclass

# ---------------------------------------------------------------- levels / xp


def xp_for_level(level: int) -> int:
    """XP needed to go from `level` to `level + 1`."""
    return 250 * level


def level_info(total_xp: int) -> dict[str, int]:
    level, remaining = 1, total_xp
    while remaining >= xp_for_level(level):
        remaining -= xp_for_level(level)
        level += 1
    return {"level": level, "xp_in_level": remaining, "xp_for_next": xp_for_level(level)}


# --------------------------------------------------------- payouts per match
PAYOUT_SHARES = {2: [1.0], 3: [0.9, 0.1], 4: [0.925, 0.075]}
POINTS = {2: [100, 0], 3: [100, 40, 0], 4: [100, 50, 20, 0]}
XP_BY_RANK = [240, 120, 80, 60]
XP_PER_CAPTURE = 20


def payouts(pot: int, players: int) -> list[int]:
    shares = PAYOUT_SHARES[players]
    out = [int(pot * s) for s in shares]
    out[0] += pot - sum(out)  # rounding goes to the winner
    return out + [0] * (players - len(out))


# ------------------------------------------------------------------- store
@dataclass(frozen=True)
class StoreItem:
    id: str
    slot: str  # dice | tokens | board | frame
    name: str
    description: str
    price: int


STORE_ITEMS: list[StoreItem] = [
    StoreItem("dice_classic", "dice", "Classic Dice", "Clean white dice", 0),
    StoreItem("dice_sapphire", "dice", "Royal Sapphire", "Glossy gem pips", 2500),
    StoreItem("dice_ember", "dice", "Ember", "Warm red with gold pips", 1500),
    StoreItem("tokens_classic", "tokens", "Classic Tokens", "The standard set", 0),
    StoreItem("tokens_neon_crown", "tokens", "Neon Crown", "4-colour metal set", 3000),
    StoreItem("board_classic", "board", "Classic Board", "Bright and simple", 0),
    StoreItem("board_golden_palace", "board", "Golden Palace", "Royal marble finish", 5000),
    StoreItem("board_night", "board", "Night Table", "Dark felt for late games", 3500),
    StoreItem("frame_none", "frame", "No Frame", "Plain avatar", 0),
    StoreItem("frame_flame", "frame", "Flame Frame", "Fiery avatar border", 1800),
    StoreItem("frame_grandmaster", "frame", "Grandmaster Frame", "Gold border for champions", 4000),
]
ITEMS_BY_ID = {i.id: i for i in STORE_ITEMS}
FREE_ITEMS = {i.id for i in STORE_ITEMS if i.price == 0}
EQUIP_FIELD = {
    "dice": "equipped_dice",
    "tokens": "equipped_tokens",
    "board": "equipped_board",
    "frame": "equipped_frame",
}

# ----------------------------------------------------------------- rewards
DAILY_REWARDS = [100, 200, 300, 400, 500, 750, 1000]  # day 1..7, then repeats day 7
SPIN_PRIZES = [(100, 30), (250, 30), (500, 20), (1000, 12), (2500, 6), (5000, 2)]  # (coins, weight)
QUEST_TARGET_WINS = 2
QUEST_REWARD = 300

# ------------------------------------------------------------ achievements
ACHIEVEMENTS: dict[str, tuple[str, str]] = {
    "first_win": ("First Win", "Win your first match"),
    "ten_games": ("Regular", "Play 10 matches"),
    "fifty_games": ("Veteran", "Play 50 matches"),
    "ten_wins": ("Champion", "Win 10 matches"),
    "streak_3": ("On Fire", "Win 3 matches in a row"),
    "streak_10": ("10 Win Streak", "Win 10 matches in a row"),
    "hat_trick": ("Hat-Trick", "Capture 3 tokens in one turn"),
    "hunter": ("Hunter", "Capture 50 tokens in total"),
    "triple_sixes": ("Triple Sixes", "Roll three sixes in a row"),
    "flawless": ("Flawless", "Win without losing a token"),
    "level_10": ("Level 10", "Reach level 10"),
    "collector": ("Collector", "Own 5 store items"),
}
