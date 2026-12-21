"""Computer player. Levels: easy (random), med (greedy), pro (greedy + danger)."""
from __future__ import annotations

import random
from typing import TYPE_CHECKING

from .engine import BASE, FINISH, LAST_TRACK_PROGRESS, TRACK_LENGTH, absolute_index, is_safe

if TYPE_CHECKING:
    from .engine import GameState


def _threatened(state: "GameState", seat: int, abs_idx: int) -> bool:
    """True when an opponent token could land on abs_idx with one roll."""
    if is_safe(abs_idx):
        return False
    for j, other in enumerate(state.players):
        if j == seat or other.finished:
            continue
        for op in other.tokens:
            opp_abs = absolute_index(other.color, op)
            if opp_abs is None:
                continue
            distance = (abs_idx - opp_abs) % TRACK_LENGTH
            if 1 <= distance <= 6 and op + distance <= LAST_TRACK_PROGRESS:
                return True
    return False


def score_move(state: "GameState", token: int, level: str) -> float:
    seat = state.current
    player = state.players[seat]
    dice = state.dice or 0
    before = player.tokens[token]
    after = 0 if before == BASE else before + dice
    score = 0.0

    after_abs = absolute_index(player.color, after)
    if after_abs is not None and not is_safe(after_abs):
        for j, other in enumerate(state.players):
            if j == seat:
                continue
            for op in other.tokens:
                if absolute_index(other.color, op) == after_abs:
                    score += 100 + op  # prefer knocking out advanced tokens
    if after == FINISH:
        score += 80
    if before == BASE:
        score += 50
    if after_abs is not None and is_safe(after_abs):
        score += 25
    if before <= LAST_TRACK_PROGRESS < after:
        score += 30  # entering the home column = permanently safe
    score += after * 0.4

    if level == "pro":
        before_abs = absolute_index(player.color, before)
        if after_abs is not None and _threatened(state, seat, after_abs):
            score -= 60
        if before_abs is not None and _threatened(state, seat, before_abs):
            score += 35  # escape
    return score


def choose_move(state: "GameState", level: str = "med", rng: random.Random | None = None) -> int:
    moves = state.valid_moves
    if not moves:
        raise ValueError("no valid moves")
    rng = rng or random.Random()
    if level == "easy" or len(moves) == 1:
        return rng.choice(moves)
    scored = [(score_move(state, t, level), t) for t in moves]
    best = max(s for s, _ in scored)
    return rng.choice([t for s, t in scored if s == best])
