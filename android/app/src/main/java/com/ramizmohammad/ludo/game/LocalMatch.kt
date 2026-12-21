package com.ramizmohammad.ludo.game

import com.ramizmohammad.ludo.engine.Bot
import com.ramizmohammad.ludo.engine.GameConfig
import com.ramizmohammad.ludo.engine.GameEvent
import com.ramizmohammad.ludo.engine.GameState
import com.ramizmohammad.ludo.engine.LudoColor
import com.ramizmohammad.ludo.engine.Phase
import com.ramizmohammad.ludo.engine.RuleException
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.launch
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock

private val BOT_NAMES = listOf("Maya", "Leo", "Zara", "Rohan", "Sofia", "Kai", "Ivy", "Omar")

/**
 * A match played on this phone: against the computer or pass-and-play.
 * Runs the shared rules engine and paces the computer's turns so they can be followed.
 */
class LocalMatch(
    override val setup: MatchSetup,
    private val playerName: String,
    private val scope: CoroutineScope,
    private val onFinished: (won: Boolean) -> Unit = {},
) : MatchController {

    private val _state = MutableStateFlow<MatchUi?>(null)
    override val state: StateFlow<MatchUi?> = _state
    private val _reactions = MutableSharedFlow<Reaction>(extraBufferCapacity = 8)
    override val reactions: SharedFlow<Reaction> = _reactions
    private val _errors = MutableSharedFlow<String>(extraBufferCapacity = 4)
    override val errors: SharedFlow<String> = _errors
    override val canRestart = true

    private val mutex = Mutex()
    private var driver: Job? = null
    private lateinit var game: GameState
    private lateinit var names: List<String>
    private val log = ArrayDeque<String>()
    private var rollSeq = 0
    private var eventSeq = 0
    private var lastEvents: List<GameEvent> = emptyList()
    private val vsComputer = setup.kind == MatchKind.COMPUTER

    init {
        newGame()
    }

    private fun newGame() {
        val n = setup.players
        names = if (vsComputer) {
            // The person always plays blue, which is the last colour in turn order.
            BOT_NAMES.shuffled().take(n - 1) + playerName
        } else {
            List(n) { "Player ${it + 1}" }
        }
        game = GameState.new(
            names = names,
            config = GameConfig(setup.mode, setup.tokens),
            bots = List(n) { vsComputer && it < n - 1 },
            botLevel = setup.botLevel,
        )
        log.clear()
        lastEvents = emptyList()
        addLog("${names[game.current].let { if (isYou(game.current)) "You" else it }} go first")
        publish()
        driveComputer()
    }

    private fun isYou(seat: Int) = vsComputer && seat == game.players.size - 1

    private fun humanTurn(): Boolean = !game.isOver && !game.currentPlayer.isBot

    override fun roll() {
        scope.launch {
            mutex.withLock {
                if (!humanTurn() || game.phase != Phase.ROLL) return@withLock
                applyEvents(game.roll())
            }
            afterHumanRoll()
        }
    }

    private suspend fun afterHumanRoll() {
        val only = mutex.withLock {
            if (humanTurn() && game.phase == Phase.MOVE) {
                val moves = game.validMoves
                val sameSpot = moves.map { game.currentPlayer.tokens[it] }.distinct().size == 1
                if (moves.size == 1 || sameSpot) moves.first() else null
            } else null
        }
        if (only != null) {
            delay(650)
            move(only)
        } else driveComputer()
    }

    override fun move(token: Int) {
        scope.launch {
            val steps = mutex.withLock {
                if (!humanTurn() || game.phase != Phase.MOVE) return@withLock null
                try {
                    applyEvents(game.move(token))
                } catch (e: RuleException) {
                    _errors.tryEmit(e.message ?: "Can't move that token")
                    null
                }
            }
            if (steps != null) {
                delay(animationTime(steps))
                driveComputer()
            }
        }
    }

    override fun react(emoji: String) {
        val seat = if (vsComputer) game.players.size - 1 else game.current
        _reactions.tryEmit(Reaction(seat, emoji))
    }

    override fun restart() {
        driver?.cancel()
        scope.launch { mutex.withLock { newGame() } }
    }

    override fun leave() {
        driver?.cancel()
    }

    /** Plays the computer's turns, one step at a time, until it's a person's turn. */
    private fun driveComputer() {
        driver?.cancel()
        driver = scope.launch {
            while (true) {
                val botTurn = mutex.withLock { !game.isOver && game.currentPlayer.isBot }
                if (!botTurn) break
                delay(650)
                val moved = mutex.withLock {
                    if (game.phase == Phase.ROLL) {
                        applyEvents(game.roll())
                        null
                    } else {
                        applyEvents(game.move(Bot.chooseMove(game, game.currentPlayer.botLevel)))
                    }
                }
                if (moved != null) delay(animationTime(moved)) else delay(250)
            }
        }
    }

    private fun animationTime(steps: Int) = 150L + steps.coerceIn(1, 7) * 120L

    /** Applies events, publishes, and returns the number of squares moved (for pacing). */
    private fun applyEvents(events: List<GameEvent>): Int {
        lastEvents = events
        eventSeq++
        var steps = 0
        for (e in events) {
            if (e is GameEvent.Rolled) rollSeq++
            if (e is GameEvent.Moved) steps = if (e.from < 0) 1 else e.to - e.from
            describe(e, seatsUi())?.let { addLog(it) }
            if (e is GameEvent.GameOver) {
                val won = vsComputer && game.players.last().rank == 1
                onFinished(won)
            }
        }
        publish()
        return steps
    }

    private fun addLog(line: String) {
        log.addFirst(line)
        while (log.size > 40) log.removeLast()
    }

    private fun seatsUi(): List<SeatUi> = game.players.mapIndexed { i, p ->
        SeatUi(
            seat = i,
            name = if (isYou(i)) playerName else p.name,
            color = p.color,
            tokens = p.tokens.toList(),
            rank = p.rank,
            home = p.homeCount(),
            isYou = isYou(i),
            isBot = p.isBot,
        )
    }

    private fun publish() {
        val seats = seatsUi()
        val human = humanTurn()
        val cur = game.currentPlayer
        val status = when {
            game.isOver -> "Match complete"
            !human -> "${cur.name} is playing…"
            game.phase == Phase.ROLL && vsComputer -> "Your turn! Tap the dice to roll"
            game.phase == Phase.ROLL -> "${cur.name}'s turn: tap the dice"
            vsComputer -> "Tap a glowing token to move ${game.dice}"
            else -> "${cur.name}: tap a glowing token"
        }
        _state.value = MatchUi(
            kind = setup.kind,
            mode = setup.mode,
            tokensPerPlayer = setup.tokens,
            seats = seats,
            current = game.current,
            phase = game.phase,
            dice = game.dice,
            validMoves = if (human && game.phase == Phase.MOVE) game.validMoves else emptyList(),
            canRoll = human && game.phase == Phase.ROLL,
            viewColor = LudoColor.BLUE,
            status = status,
            log = log.toList(),
            rollSeq = rollSeq,
            lastEvents = lastEvents,
            eventSeq = eventSeq,
            results = if (game.isOver) results(seats) else null,
        )
    }

    private fun results(seats: List<SeatUi>): List<ResultUi> =
        game.standings().map { i ->
            val p = game.players[i]
            ResultUi(
                name = seats[i].name,
                color = p.color,
                rank = p.rank ?: game.players.size,
                coinsDelta = 0,
                xpGained = 0,
                isYou = seats[i].isYou,
                isBot = p.isBot,
                captures = p.captures,
            )
        }
}
