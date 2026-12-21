package com.ramizmohammad.ludo.engine

import kotlin.random.Random

/** Computer player. EASY picks at random, MED is greedy, PRO also avoids danger. */
object Bot {
    private fun threatened(state: GameState, seat: Int, abs: Int): Boolean {
        if (isSafe(abs)) return false
        state.players.forEachIndexed { j, other ->
            if (j == seat || other.finished) return@forEachIndexed
            for (op in other.tokens) {
                val oppAbs = absoluteIndex(other.color, op) ?: continue
                val distance = Math.floorMod(abs - oppAbs, TRACK_LENGTH)
                if (distance in 1..6 && op + distance <= LAST_TRACK_PROGRESS) return true
            }
        }
        return false
    }

    fun scoreMove(state: GameState, token: Int, level: BotLevel): Double {
        val seat = state.current
        val player = state.players[seat]
        val dice = state.dice ?: 0
        val before = player.tokens[token]
        val after = if (before == BASE) 0 else before + dice
        var score = 0.0

        val afterAbs = absoluteIndex(player.color, after)
        if (afterAbs != null && !isSafe(afterAbs)) {
            state.players.forEachIndexed { j, other ->
                if (j == seat) return@forEachIndexed
                for (op in other.tokens) {
                    if (absoluteIndex(other.color, op) == afterAbs) score += 100 + op
                }
            }
        }
        if (after == FINISH) score += 80
        if (before == BASE) score += 50
        if (afterAbs != null && isSafe(afterAbs)) score += 25
        if (before <= LAST_TRACK_PROGRESS && after > LAST_TRACK_PROGRESS) score += 30
        score += after * 0.4

        if (level == BotLevel.PRO) {
            val beforeAbs = absoluteIndex(player.color, before)
            if (afterAbs != null && threatened(state, seat, afterAbs)) score -= 60
            if (beforeAbs != null && threatened(state, seat, beforeAbs)) score += 35
        }
        return score
    }

    fun chooseMove(state: GameState, level: BotLevel, random: Random = Random.Default): Int {
        val moves = state.validMoves
        require(moves.isNotEmpty()) { "no valid moves" }
        if (level == BotLevel.EASY || moves.size == 1) return moves.random(random)
        val scored = moves.map { scoreMove(state, it, level) to it }
        val best = scored.maxOf { it.first }
        return scored.filter { it.first == best }.map { it.second }.random(random)
    }
}
