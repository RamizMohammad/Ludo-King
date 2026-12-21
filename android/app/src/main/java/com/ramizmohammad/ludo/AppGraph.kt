package com.ramizmohammad.ludo

import android.content.Context
import com.ramizmohammad.ludo.data.Repository
import com.ramizmohammad.ludo.data.RoomDto
import com.ramizmohammad.ludo.data.RoomSettingsDto
import com.ramizmohammad.ludo.data.Session
import com.ramizmohammad.ludo.game.LocalMatch
import com.ramizmohammad.ludo.game.MatchController
import com.ramizmohammad.ludo.game.MatchKind
import com.ramizmohammad.ludo.game.MatchSetup
import com.ramizmohammad.ludo.game.OnlineMatch
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.launch

/** Hand-made dependency container, created once in [LudoApplication]. */
class AppGraph(context: Context) {
    val session = Session(context.applicationContext)
    val repo = Repository(session)
    val scope = CoroutineScope(SupervisorJob() + Dispatchers.Main.immediate)

    private val _match = MutableStateFlow<MatchController?>(null)
    /** The match being played or waited for, if any. */
    val match: StateFlow<MatchController?> = _match

    val online: OnlineMatch? get() = _match.value as? OnlineMatch

    suspend fun startLocal(setup: MatchSetup): MatchController {
        endMatch()
        val name = repo.user.value?.displayName ?: session.current().localName
        val match = LocalMatch(setup, name, scope) { won ->
            if (setup.kind == MatchKind.COMPUTER) scope.launch { session.recordOfflineGame(won) }
        }
        _match.value = match
        return match
    }

    private fun settingsOf(setup: MatchSetup) = RoomSettingsDto(
        maxPlayers = setup.players,
        mode = setup.mode.wire,
        tokensPerPlayer = setup.tokens,
        entryCoins = setup.entryCoins,
    )

    /** Quick play: join or open a public table. */
    suspend fun startQuickMatch(setup: MatchSetup): Result<OnlineMatch> =
        repo.call { quickMatch(settingsOf(setup)) }.map { attach(it, setup) }

    suspend fun createPrivateRoom(setup: MatchSetup): Result<OnlineMatch> =
        repo.call { createRoom(settingsOf(setup)) }.map { attach(it, setup) }

    suspend fun joinRoom(code: String): Result<OnlineMatch> =
        repo.call { this.joinRoom(code.trim().uppercase()) }.map { room ->
            val s = room.settings
            attach(
                room,
                MatchSetup(
                    kind = MatchKind.ONLINE,
                    players = s.maxPlayers,
                    mode = com.ramizmohammad.ludo.engine.Mode.fromWire(s.mode),
                    tokens = s.tokensPerPlayer,
                    entryCoins = s.entryCoins,
                    privateRoom = room.kind == "private",
                ),
            )
        }

    private fun attach(room: RoomDto, setup: MatchSetup): OnlineMatch {
        val current = online
        if (current != null && current.code == room.code) return current
        _match.value?.leave()
        val match = OnlineMatch(room, setup, repo, scope)
        _match.value = match
        // Entry coins are held by the server while seated.
        scope.launch { repo.refreshUser() }
        return match
    }

    /** Leave the current match or room (if any). */
    fun endMatch() {
        _match.value?.leave()
        _match.value = null
    }

    /** Forget a finished online match without telling the server we left. */
    fun clearFinished() {
        (online)?.disconnect()
        _match.value = null
        scope.launch { repo.refreshUser() }
    }
}
