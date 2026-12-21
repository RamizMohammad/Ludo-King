package com.ramizmohammad.ludo.engine

import kotlin.random.Random

/*
 * Ludo rules. Kotlin port of backend/app/game/engine.py; keep both in step.
 *
 * Token progress, counted from the colour's own start square:
 *   -1      in the base (yard)
 *   0..50   on the 52-square main track
 *   51..55  in the colour's home column
 *   56      home (centre)
 */

const val TRACK_LENGTH = 52
const val BASE = -1
const val LAST_TRACK_PROGRESS = 50
const val FINISH = 56

enum class LudoColor(val wire: String, val startIndex: Int) {
    RED("red", 0),
    GREEN("green", 13),
    YELLOW("yellow", 26),
    BLUE("blue", 39);

    companion object {
        fun fromWire(value: String): LudoColor = entries.first { it.wire == value }
    }
}

enum class Mode(val wire: String) {
    CLASSIC("classic"), QUICK("quick"), MASTER("master");

    companion object {
        fun fromWire(value: String): Mode = entries.firstOrNull { it.wire == value } ?: CLASSIC
    }
}

enum class Phase(val wire: String) {
    ROLL("roll"), MOVE("move"), FINISHED("finished");

    companion object {
        fun fromWire(value: String): Phase = entries.firstOrNull { it.wire == value } ?: ROLL
    }
}

enum class BotLevel { EASY, MED, PRO }

/** Start squares plus the four stars. */
val SAFE_INDICES: Set<Int> = setOf(0, 8, 13, 21, 26, 34, 39, 47)

/** Colours used for each table size, in turn order (clockwise). Blue is always present. */
fun colorsForPlayers(count: Int): List<LudoColor> = when (count) {
    2 -> listOf(LudoColor.GREEN, LudoColor.BLUE)
    3 -> listOf(LudoColor.RED, LudoColor.GREEN, LudoColor.BLUE)
    4 -> listOf(LudoColor.RED, LudoColor.GREEN, LudoColor.YELLOW, LudoColor.BLUE)
    else -> throw RuleException("A game needs 2, 3 or 4 players")
}

fun absoluteIndex(color: LudoColor, progress: Int): Int? =
    if (progress < 0 || progress > LAST_TRACK_PROGRESS) null
    else (color.startIndex + progress) % TRACK_LENGTH

fun isSafe(absIndex: Int): Boolean = absIndex in SAFE_INDICES

class RuleException(message: String) : IllegalStateException(message)

data class GameConfig(
    val mode: Mode = Mode.CLASSIC,
    val tokensPerPlayer: Int = 4,
) {
    init {
        require(tokensPerPlayer == 2 || tokensPerPlayer == 4) { "tokensPerPlayer must be 2 or 4" }
    }
}

class Player(
    val color: LudoColor,
    val name: String,
    val tokens: IntArray,
    var isBot: Boolean = false,
    var botLevel: BotLevel = BotLevel.MED,
) {
    var rank: Int? = null
    var captures = 0
    var tokensLost = 0
    var maxCapturesInTurn = 0
    var rolledTripleSix = false

    val finished: Boolean get() = rank != null
    fun homeCount(): Int = tokens.count { it == FINISH }
    fun totalProgress(): Int = tokens.sum()
}

data class Capture(val seat: Int, val token: Int)

sealed interface GameEvent {
    data class Rolled(val seat: Int, val value: Int) : GameEvent
    data class ThreeSixes(val seat: Int) : GameEvent
    data class NoMoves(val seat: Int) : GameEvent
    data class Moved(
        val seat: Int,
        val token: Int,
        val from: Int,
        val to: Int,
        val captured: List<Capture>,
        val reachedHome: Boolean,
    ) : GameEvent
    data class PlayerFinished(val seat: Int, val rank: Int) : GameEvent
    data class Turn(val seat: Int) : GameEvent
    data object GameOver : GameEvent
}

class GameState(
    val config: GameConfig,
    val players: List<Player>,
    current: Int,
) {
    var current: Int = current
        internal set
    var phase: Phase = Phase.ROLL
        private set
    var dice: Int? = null
        private set
    var sixesInRow = 0
        private set
    var validMoves: List<Int> = emptyList()
        private set
    var turnNumber = 0
        private set
    private var capturesThisTurn = 0

    val currentPlayer: Player get() = players[current]
    val isOver: Boolean get() = phase == Phase.FINISHED

    companion object {
        fun new(
            names: List<String>,
            config: GameConfig = GameConfig(),
            bots: List<Boolean> = names.map { false },
            botLevel: BotLevel = BotLevel.MED,
            first: Int? = null,
            random: Random = Random.Default,
        ): GameState {
            val colors = colorsForPlayers(names.size)
            val players = names.mapIndexed { i, name ->
                Player(colors[i], name, IntArray(config.tokensPerPlayer) { BASE }, bots[i], botLevel)
            }
            return GameState(config, players, first ?: random.nextInt(names.size))
        }
    }

    fun canMove(player: Player, token: Int, dice: Int): Boolean {
        val p = player.tokens[token]
        if (p == FINISH) return false
        if (p == BASE) return dice == 6
        val target = p + dice
        if (target > FINISH) return false
        if (config.mode == Mode.MASTER && player.captures == 0 && target > LAST_TRACK_PROGRESS) return false
        return true
    }

    fun computeValidMoves(dice: Int): List<Int> =
        currentPlayer.tokens.indices.filter { canMove(currentPlayer, it, dice) }

    /** Player indexes, best first. */
    fun standings(): List<Int> {
        val finished = players.indices.filter { players[it].rank != null }.sortedBy { players[it].rank }
        val rest = players.indices.filter { players[it].rank == null }
            .sortedWith(compareBy({ -players[it].homeCount() }, { -players[it].totalProgress() }))
        return finished + rest
    }

    fun roll(value: Int? = null, random: Random = Random.Default): List<GameEvent> {
        if (phase != Phase.ROLL) throw RuleException("Not time to roll")
        val v = value ?: random.nextInt(1, 7)
        if (v !in 1..6) throw RuleException("Dice must be 1..6")
        val player = currentPlayer
        dice = v
        val events = mutableListOf<GameEvent>(GameEvent.Rolled(current, v))
        if (v != 6) {
            sixesInRow = 0
        } else {
            sixesInRow += 1
            if (sixesInRow == 3) {
                player.rolledTripleSix = true
                events += GameEvent.ThreeSixes(current)
                nextPlayer(events)
                return events
            }
        }
        val moves = computeValidMoves(v)
        if (moves.isEmpty()) {
            events += GameEvent.NoMoves(current)
            nextPlayer(events)
            return events
        }
        validMoves = moves
        phase = Phase.MOVE
        return events
    }

    fun move(token: Int): List<GameEvent> {
        val d = dice
        if (phase != Phase.MOVE || d == null) throw RuleException("Not time to move")
        if (token !in validMoves) throw RuleException("That token cannot move")
        val seat = current
        val player = currentPlayer
        val before = player.tokens[token]
        val after = if (before == BASE) 0 else before + d
        player.tokens[token] = after

        val captured = mutableListOf<Capture>()
        val abs = absoluteIndex(player.color, after)
        if (abs != null && !isSafe(abs)) {
            players.forEachIndexed { j, other ->
                if (j == seat) return@forEachIndexed
                other.tokens.forEachIndexed { k, op ->
                    if (absoluteIndex(other.color, op) == abs) {
                        other.tokens[k] = BASE
                        other.tokensLost += 1
                        captured += Capture(j, k)
                    }
                }
            }
        }
        if (captured.isNotEmpty()) {
            player.captures += captured.size
            capturesThisTurn += captured.size
            player.maxCapturesInTurn = maxOf(player.maxCapturesInTurn, capturesThisTurn)
        }
        val reachedHome = after == FINISH
        val events = mutableListOf<GameEvent>(GameEvent.Moved(seat, token, before, after, captured, reachedHome))

        val done = if (config.mode == Mode.QUICK) player.homeCount() >= 1 else player.homeCount() == player.tokens.size
        if (done) {
            finishPlayer(seat, events)
            if (config.mode == Mode.QUICK || unfinishedCount() <= 1) {
                endGame(events)
            } else {
                nextPlayer(events)
            }
            return events
        }

        if (d == 6 || captured.isNotEmpty() || reachedHome) {
            phase = Phase.ROLL
            validMoves = emptyList()
            turnNumber += 1
        } else {
            nextPlayer(events)
        }
        return events
    }

    /** One automatic step for the current player (bots and timeouts). */
    fun autoPlay(random: Random = Random.Default): List<GameEvent> = when (phase) {
        Phase.ROLL -> roll(random = random)
        Phase.MOVE -> {
            val level = if (currentPlayer.isBot) currentPlayer.botLevel else BotLevel.MED
            move(Bot.chooseMove(this, level, random))
        }
        Phase.FINISHED -> emptyList()
    }

    private fun unfinishedCount() = players.count { !it.finished }

    private fun finishPlayer(seat: Int, events: MutableList<GameEvent>) {
        val rank = players.count { it.finished } + 1
        players[seat].rank = rank
        events += GameEvent.PlayerFinished(seat, rank)
    }

    private fun endGame(events: MutableList<GameEvent>) {
        for (idx in standings()) {
            if (!players[idx].finished) finishPlayer(idx, events)
        }
        phase = Phase.FINISHED
        validMoves = emptyList()
        dice = null
        events += GameEvent.GameOver
    }

    private fun nextPlayer(events: MutableList<GameEvent>) {
        var next = current
        for (i in 1..players.size) {
            val candidate = (current + i) % players.size
            if (!players[candidate].finished) {
                next = candidate
                break
            }
        }
        current = next
        phase = Phase.ROLL
        validMoves = emptyList()
        sixesInRow = 0
        capturesThisTurn = 0
        turnNumber += 1
        events += GameEvent.Turn(next)
    }
}
