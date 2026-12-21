import random

import pytest

from app.game.bot import choose_move
from app.game.engine import (
    BASE,
    FINISH,
    Color,
    GameConfig,
    GameState,
    Mode,
    Phase,
    RuleError,
    absolute_index,
)


def two_player(mode=Mode.CLASSIC, tokens=4):
    # 2 players -> green (seat 0) and blue (seat 1)
    return GameState.new(["G", "B"], GameConfig(mode=mode, tokens_per_player=tokens), first=0)


def test_colors_and_start_squares():
    g = two_player()
    assert [p.color for p in g.players] == [Color.GREEN, Color.BLUE]
    assert absolute_index(Color.RED, 0) == 0
    assert absolute_index(Color.BLUE, 0) == 39
    assert absolute_index(Color.BLUE, 13) == 0  # wraps around
    assert absolute_index(Color.RED, 51) is None


def test_need_six_to_leave_base():
    g = two_player()
    g.roll(3)
    assert g.current == 1  # no moves, turn passed
    g.roll(6)
    assert g.phase == Phase.MOVE and g.valid_moves == [0, 1, 2, 3]
    g.move(0)
    assert g.players[1].tokens[0] == 0
    assert g.current == 1 and g.phase == Phase.ROLL  # six = roll again


def test_three_sixes_end_turn():
    g = two_player()
    g.players[0].tokens = [10, BASE, BASE, BASE]
    g.roll(6); g.move(0)
    g.roll(6); g.move(0)
    g.roll(6)
    assert g.current == 1
    assert g.players[0].rolled_triple_six


def test_capture_sends_home_and_gives_bonus():
    g = two_player()
    green, blue = g.players
    # blue token on absolute 41 (progress 2); green needs progress 28 -> abs 41
    blue.tokens = [2, BASE, BASE, BASE]
    green.tokens = [25, BASE, BASE, BASE]
    g.roll(3)
    events = g.move(0)
    assert blue.tokens[0] == BASE
    assert events[0]["captured"] == [{"seat": 1, "token": 0}]
    assert g.current == 0 and g.phase == Phase.ROLL


def test_no_capture_on_safe_square():
    g = two_player()
    green, blue = g.players
    blue.tokens = [8, BASE, BASE, BASE]  # abs 47, a star
    green.tokens = [31, BASE, BASE, BASE]  # 31 + 3 = 34 -> abs 47
    g.roll(3)
    g.move(0)
    assert blue.tokens[0] == 8


def test_exact_roll_to_finish():
    g = two_player(tokens=2)
    green = g.players[0]
    green.tokens = [54, FINISH]
    g.roll(3)
    assert g.current == 1  # 54+3 > 56, no move
    g.current = 0
    g.roll(2)
    g.move(0)
    assert g.players[0].rank == 1
    assert g.is_over  # two players: the other one is ranked 2nd automatically
    assert g.players[1].rank == 2


def test_quick_mode_first_token_wins():
    g = GameState.new(["R", "G", "B"], GameConfig(mode=Mode.QUICK), first=0)
    g.players[0].tokens = [55, BASE, BASE, BASE]
    g.roll(1)
    g.move(0)
    assert g.is_over and g.players[0].rank == 1
    assert sorted(p.rank for p in g.players) == [1, 2, 3]


def test_master_mode_needs_capture_before_home_column():
    g = two_player(mode=Mode.MASTER)
    g.players[0].tokens = [48, BASE, BASE, BASE]
    g.roll(4)
    assert g.current == 1  # 52 > 50 and no capture yet
    g.current = 0
    g.players[0].captures = 1
    g.roll(4)
    assert g.valid_moves == [0]


def test_cannot_move_out_of_turn():
    g = two_player()
    with pytest.raises(RuleError):
        g.move(0)


def test_random_games_finish():
    for seed in range(30):
        rng = random.Random(seed)
        n = rng.choice([2, 3, 4])
        g = GameState.new([f"P{i}" for i in range(n)], bots=[True] * n, rng=rng)
        for p in g.players:
            p.bot_level = rng.choice(["easy", "med", "pro"])
        steps = 0
        while not g.is_over:
            g.auto_play(rng=rng)
            steps += 1
            assert steps < 20000
        assert sorted(p.rank for p in g.players) == list(range(1, n + 1))


def test_bot_prefers_capture():
    g = two_player()
    green, blue = g.players
    blue.tokens = [2, BASE, BASE, BASE]
    green.tokens = [25, 5, BASE, BASE]
    g.roll(3)
    assert choose_move(g, "med", rng=random.Random(1)) == 0
