package com.ramizmohammad.ludo.game

import com.ramizmohammad.ludo.engine.BotLevel
import com.ramizmohammad.ludo.engine.GameEvent
import com.ramizmohammad.ludo.engine.LudoColor
import com.ramizmohammad.ludo.engine.Mode
import com.ramizmohammad.ludo.engine.Phase
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow

enum class MatchKind { COMPUTER, PASS_AND_PLAY, ONLINE }

/** What the player picked on the setup screen. */
data class MatchSetup(
    val kind: MatchKind,
    val players: Int = 4,
    val mode: Mode = Mode.CLASSIC,
    val tokens: Int = 4,
    val botLevel: BotLevel = BotLevel.MED,
    val entryCoins: Int = 0,
    val privateRoom: Boolean = false,
)

data class SeatUi(
    val seat: Int,
    val name: String,
    val color: LudoColor,
    val tokens: List<Int>,
    val rank: Int?,
    val home: Int,
    val isYou: Boolean,
    val isBot: Boolean,
    val connected: Boolean = true,
    val avatarColor: String? = null,
)

data class ResultUi(
    val name: String,
    val color: LudoColor,
    val rank: Int,
    val coinsDelta: Int,
    val xpGained: Int,
    val isYou: Boolean,
    val isBot: Boolean,
    val captures: Int,
)

data class MatchUi(
    val kind: MatchKind,
    val mode: Mode,
    val tokensPerPlayer: Int,
    val seats: List<SeatUi>,
    val current: Int,
    val phase: Phase,
    val dice: Int?,
    /** Tokens the person holding the phone may tap right now. */
    val validMoves: List<Int>,
    val canRoll: Boolean,
    /** Colour drawn at the bottom-left of the board. */
    val viewColor: LudoColor,
    val deadlineMs: Long? = null,
    val turnSeconds: Int = 15,
    val pot: Int = 0,
    val status: String = "",
    val log: List<String> = emptyList(),
    val rollSeq: Int = 0,
    val lastEvents: List<GameEvent> = emptyList(),
    val eventSeq: Int = 0,
    val results: List<ResultUi>? = null,
    val connected: Boolean = true,
) {
    val currentSeat: SeatUi get() = seats[current]
    val finished: Boolean get() = phase == Phase.FINISHED
}

data class Reaction(val seat: Int, val emoji: String, val id: Long = System.nanoTime())

interface MatchController {
    val state: StateFlow<MatchUi?>
    val reactions: SharedFlow<Reaction>
    val errors: SharedFlow<String>
    val setup: MatchSetup
    val canRestart: Boolean
    fun roll()
    fun move(token: Int)
    fun react(emoji: String)
    fun restart()
    fun leave()
}

val DEFAULT_REACTIONS = listOf("👍", "😂", "😮", "😡", "🎉", "😢", "🔥", "👋", "🙏", "😎")

fun describe(event: GameEvent, seats: List<SeatUi>): String? {
    fun who(seat: Int) = seats.getOrNull(seat)?.let { if (it.isYou) "You" else it.name } ?: "Player"
    return when (event) {
        is GameEvent.Rolled -> "${who(event.seat)} rolled a ${event.value}"
        is GameEvent.ThreeSixes -> "${who(event.seat)} rolled three 6s. Turn over!"
        is GameEvent.NoMoves -> "${who(event.seat)} can't move"
        is GameEvent.Moved -> when {
            event.captured.isNotEmpty() -> "${who(event.seat)} captured ${event.captured.joinToString { who(it.seat) }}!"
            event.reachedHome -> "${who(event.seat)} brought a token home"
            event.from < 0 -> "${who(event.seat)} entered the board"
            else -> null
        }
        is GameEvent.PlayerFinished -> "${who(event.seat)} finished ${ordinal(event.rank)}"
        is GameEvent.Turn -> null
        GameEvent.GameOver -> "Match complete"
    }
}

fun ordinal(n: Int) = when (n) {
    1 -> "1st"
    2 -> "2nd"
    3 -> "3rd"
    else -> "${n}th"
}
