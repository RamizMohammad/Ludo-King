package com.ramizmohammad.ludo.game

import com.ramizmohammad.ludo.data.GameDto
import com.ramizmohammad.ludo.data.GameSocket
import com.ramizmohammad.ludo.data.Repository
import com.ramizmohammad.ludo.data.RoomDto
import com.ramizmohammad.ludo.data.ServerMessage
import com.ramizmohammad.ludo.engine.Capture
import com.ramizmohammad.ludo.engine.GameEvent
import com.ramizmohammad.ludo.engine.LudoColor
import com.ramizmohammad.ludo.engine.Mode
import com.ramizmohammad.ludo.engine.Phase
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.launch
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.int
import kotlinx.serialization.json.intOrNull
import kotlinx.serialization.json.jsonArray
import kotlinx.serialization.json.jsonObject
import kotlinx.serialization.json.jsonPrimitive
import kotlinx.serialization.json.booleanOrNull
import kotlinx.serialization.json.contentOrNull

/** A match against other people, driven by the server over a WebSocket. */
class OnlineMatch(
    initialRoom: RoomDto,
    override val setup: MatchSetup,
    private val repo: Repository,
    private val scope: CoroutineScope,
) : MatchController {

    private val _room = MutableStateFlow(initialRoom)
    /** Lobby state (seats, host, status). */
    val room: StateFlow<RoomDto> = _room

    private val _state = MutableStateFlow<MatchUi?>(null)
    override val state: StateFlow<MatchUi?> = _state
    private val _reactions = MutableSharedFlow<Reaction>(extraBufferCapacity = 8)
    override val reactions: SharedFlow<Reaction> = _reactions
    private val _errors = MutableSharedFlow<String>(extraBufferCapacity = 8)
    override val errors: SharedFlow<String> = _errors
    private val _closed = MutableStateFlow<String?>(null)
    /** Set when the server ends our connection for good. */
    val closed: StateFlow<String?> = _closed
    override val canRestart = false

    val code: String get() = _room.value.code
    private val socket = GameSocket(repo, initialRoom.code, scope)
    private val log = ArrayDeque<String>()
    private var rollSeq = 0
    private var eventSeq = 0
    private var left = false

    val isHost: Boolean get() = repo.myId == _room.value.hostId

    init {
        scope.launch { socket.messages.collect { onMessage(it) } }
        scope.launch {
            socket.connected.collect { up -> _state.value = _state.value?.copy(connected = up) }
        }
        socket.open()
    }

    private fun onMessage(msg: ServerMessage) {
        when (msg.type) {
            "state" -> {
                msg.room?.let { _room.value = it }
                val game = msg.game ?: return
                val room = msg.room ?: _room.value
                val events = msg.events.mapNotNull { parseEvent(it) }
                val seats = seatsUi(game, room)
                if (events.any { it is GameEvent.Rolled }) rollSeq++
                if (events.isNotEmpty()) eventSeq++
                events.forEach { e -> describe(e, seats)?.let { addLog(it) } }
                val serverNow = msg.serverTimeMs ?: System.currentTimeMillis()
                val deadline = msg.deadlineMs?.let { it - serverNow + System.currentTimeMillis() }
                _state.value = buildUi(game, room, seats, events, deadline, msg)
            }
            "reaction" -> if (msg.seat != null && msg.emoji != null) _reactions.tryEmit(Reaction(msg.seat, msg.emoji))
            "error" -> msg.message?.let { _errors.tryEmit(it) }
            "closed" -> _closed.value = msg.message ?: "Disconnected"
        }
    }

    private fun mySeat(room: RoomDto): Int? = room.seats.indexOfFirst { it.userId == repo.myId && !it.left }.takeIf { it >= 0 }

    private fun seatsUi(game: GameDto, room: RoomDto): List<SeatUi> {
        val me = mySeat(room)
        return game.players.mapIndexed { i, p ->
            val seat = room.seats.getOrNull(i)
            SeatUi(
                seat = i,
                name = p.name,
                color = LudoColor.fromWire(p.color),
                tokens = p.tokens,
                rank = p.rank,
                home = p.home,
                isYou = i == me,
                isBot = p.isBot || seat?.auto == true,
                connected = seat?.connected ?: true,
                avatarColor = seat?.avatarColor,
            )
        }
    }

    private fun buildUi(
        game: GameDto,
        room: RoomDto,
        seats: List<SeatUi>,
        events: List<GameEvent>,
        deadline: Long?,
        msg: ServerMessage,
    ): MatchUi {
        val me = mySeat(room)
        val phase = Phase.fromWire(game.phase)
        val myTurn = me != null && game.current == me && phase != Phase.FINISHED
        val current = seats[game.current]
        val status = when {
            phase == Phase.FINISHED -> "Match complete"
            myTurn && phase == Phase.ROLL -> "Your turn! Tap the dice to roll"
            myTurn -> "Tap a glowing token to move ${game.dice}"
            else -> "${current.name} is playing…"
        }
        val myColor = me?.let { seats[it].color } ?: LudoColor.BLUE
        return MatchUi(
            kind = MatchKind.ONLINE,
            mode = Mode.fromWire(game.mode),
            tokensPerPlayer = game.tokensPerPlayer,
            seats = seats,
            current = game.current,
            phase = phase,
            dice = game.dice,
            validMoves = if (myTurn && phase == Phase.MOVE) game.validMoves else emptyList(),
            canRoll = myTurn && phase == Phase.ROLL,
            viewColor = myColor,
            deadlineMs = deadline,
            turnSeconds = 15,
            pot = room.pot,
            status = status,
            log = log.toList(),
            rollSeq = rollSeq,
            lastEvents = events,
            eventSeq = eventSeq,
            results = msg.results?.mapNotNull { r ->
                ResultUi(
                    name = r.name,
                    color = LudoColor.fromWire(r.color),
                    rank = r.rank ?: return@mapNotNull null,
                    coinsDelta = r.coinsDelta,
                    xpGained = r.xpGained,
                    isYou = r.userId != null && r.userId == repo.myId,
                    isBot = r.isBot,
                    captures = r.captures,
                )
            }?.sortedBy { it.rank },
            connected = socket.connected.value,
        )
    }

    private fun parseEvent(o: JsonObject): GameEvent? {
        fun int(key: String) = o[key]?.jsonPrimitive?.intOrNull
        val seat = int("seat")
        return when (o["kind"]?.jsonPrimitive?.contentOrNull) {
            "roll" -> GameEvent.Rolled(seat ?: return null, int("value") ?: return null)
            "three_sixes" -> GameEvent.ThreeSixes(seat ?: return null)
            "no_moves" -> GameEvent.NoMoves(seat ?: return null)
            "move" -> GameEvent.Moved(
                seat = seat ?: return null,
                token = int("token") ?: 0,
                from = int("from") ?: 0,
                to = int("to") ?: 0,
                captured = o["captured"]?.jsonArray?.map {
                    val c = it.jsonObject
                    Capture(c["seat"]!!.jsonPrimitive.int, c["token"]!!.jsonPrimitive.int)
                } ?: emptyList(),
                reachedHome = o["reached_home"]?.jsonPrimitive?.booleanOrNull ?: false,
            )
            "player_finished" -> GameEvent.PlayerFinished(seat ?: return null, int("rank") ?: return null)
            "turn" -> GameEvent.Turn(seat ?: return null)
            "game_over" -> GameEvent.GameOver
            else -> null
        }
    }

    private fun addLog(line: String) {
        log.addFirst(line)
        while (log.size > 40) log.removeLast()
    }

    fun start(fillBots: Boolean) = socket.start(fillBots)

    override fun roll() {
        if (_state.value?.canRoll == true) socket.roll()
    }

    override fun move(token: Int) {
        if (_state.value?.validMoves?.contains(token) == true) socket.move(token)
    }

    override fun react(emoji: String) = socket.reaction(emoji)

    override fun restart() = Unit

    override fun leave() {
        if (left) return
        left = true
        socket.close()
        scope.launch { repo.call { leaveRoom(code) } }
    }

    /** Close the socket without leaving the room (e.g. the match already ended). */
    fun disconnect() {
        left = true
        socket.close()
    }
}
