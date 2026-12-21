package com.ramizmohammad.ludo.data

import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.launch
import kotlinx.serialization.json.buildJsonObject
import kotlinx.serialization.json.put
import okhttp3.Request
import okhttp3.Response
import okhttp3.WebSocket
import okhttp3.WebSocketListener

/** Live match connection. Reconnects on its own until [close] is called. */
class GameSocket(
    private val repo: Repository,
    private val code: String,
    private val scope: CoroutineScope,
) {
    private val _messages = MutableSharedFlow<ServerMessage>(extraBufferCapacity = 64)
    val messages: SharedFlow<ServerMessage> = _messages

    private val _connected = MutableStateFlow(false)
    val connected: StateFlow<Boolean> = _connected

    private var socket: WebSocket? = null
    private var closed = false
    private var retryJob: Job? = null
    private var attempts = 0

    fun open() {
        if (closed) return
        val request = Request.Builder().url(repo.socketUrl(code)).build()
        socket = repo.http.newWebSocket(request, object : WebSocketListener() {
            override fun onOpen(webSocket: WebSocket, response: Response) {
                attempts = 0
                _connected.value = true
            }

            override fun onMessage(webSocket: WebSocket, text: String) {
                runCatching { LudoJson.decodeFromString(ServerMessage.serializer(), text) }
                    .onSuccess { _messages.tryEmit(it) }
            }

            override fun onClosed(webSocket: WebSocket, code: Int, reason: String) {
                _connected.value = false
                // 4001 = left the room, 4404 = room gone, 4401 = signed out: don't retry.
                if (code in setOf(4001, 4401, 4404)) {
                    closed = true
                    _messages.tryEmit(ServerMessage(type = "closed", message = closeReason(code)))
                } else retry()
            }

            override fun onFailure(webSocket: WebSocket, t: Throwable, response: Response?) {
                _connected.value = false
                retry()
            }
        })
    }

    private fun closeReason(code: Int) = when (code) {
        4404 -> "This match is no longer available."
        4401 -> "Please sign in again."
        else -> "You left the room."
    }

    private fun retry() {
        if (closed || retryJob?.isActive == true) return
        retryJob = scope.launch {
            attempts++
            delay(minOf(8_000L, 500L * attempts * attempts))
            open()
        }
    }

    private fun send(type: String, extra: Map<String, Any> = emptyMap()) {
        val json = buildJsonObject {
            put("type", type)
            extra.forEach { (k, v) ->
                when (v) {
                    is Int -> put(k, v)
                    is Boolean -> put(k, v)
                    else -> put(k, v.toString())
                }
            }
        }
        socket?.send(json.toString())
    }

    fun roll() = send("roll")
    fun move(token: Int) = send("move", mapOf("token" to token))
    fun start(fillBots: Boolean) = send("start", mapOf("fill_bots" to fillBots))
    fun reaction(emoji: String) = send("reaction", mapOf("emoji" to emoji))

    fun close() {
        closed = true
        retryJob?.cancel()
        socket?.close(1000, "bye")
        socket = null
    }
}
