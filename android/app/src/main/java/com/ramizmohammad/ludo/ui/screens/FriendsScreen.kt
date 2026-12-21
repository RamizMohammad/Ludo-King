package com.ramizmohammad.ludo.ui.screens

import android.content.Intent
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.Logout
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.ContentCopy
import androidx.compose.material.icons.filled.PersonAdd
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material.icons.filled.Share
import androidx.compose.material.icons.filled.SmartToy
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Checkbox
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalClipboardManager
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.AnnotatedString
import androidx.compose.ui.text.input.KeyboardCapitalization
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.navigation.NavHostController
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.data.FriendDto
import com.ramizmohammad.ludo.data.FriendRequestBody
import com.ramizmohammad.ludo.data.FriendsDto
import com.ramizmohammad.ludo.data.RoomDto
import com.ramizmohammad.ludo.game.MatchKind
import com.ramizmohammad.ludo.game.MatchSetup
import com.ramizmohammad.ludo.game.OnlineMatch
import com.ramizmohammad.ludo.ui.components.Avatar
import com.ramizmohammad.ludo.ui.components.Badge
import com.ramizmohammad.ludo.ui.components.Chip
import com.ramizmohammad.ludo.ui.components.EmptyState
import com.ramizmohammad.ludo.ui.components.GhostButton
import com.ramizmohammad.ludo.ui.components.GreenButton
import com.ramizmohammad.ludo.ui.components.LudoCard
import com.ramizmohammad.ludo.ui.components.SectionHeader
import com.ramizmohammad.ludo.ui.components.Tab
import com.ramizmohammad.ludo.ui.components.TactileButton
import com.ramizmohammad.ludo.ui.components.YellowButton
import com.ramizmohammad.ludo.ui.components.formatNumber
import com.ramizmohammad.ludo.ui.nav.Routes
import com.ramizmohammad.ludo.ui.nav.TabScaffold
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch

class FriendsViewModel(private val graph: AppGraph) : ViewModel() {
    private val _friends = MutableStateFlow<FriendsDto?>(null)
    val friends = _friends.asStateFlow()
    val messages = MutableSharedFlow<String>(extraBufferCapacity = 4)

    init {
        viewModelScope.launch {
            while (true) {
                refresh()
                delay(10_000)
            }
        }
    }

    suspend fun refresh() {
        graph.repo.call { this.friends() }.onSuccess { _friends.value = it }
    }

    private fun act(block: suspend () -> Result<*>, ok: String? = null) = viewModelScope.launch {
        block().onSuccess { if (ok != null) messages.tryEmit(ok); refresh() }
            .onFailure { messages.tryEmit(it.message ?: "Something went wrong") }
    }

    fun add(code: String) = act({ graph.repo.call { addFriend(FriendRequestBody(code)) } }, "Friend request sent")
    fun accept(id: Int) = act({ graph.repo.call { acceptFriend(id) } }, "You're now friends")
    fun remove(id: Int) = act({ graph.repo.call { removeFriend(id) } })
    fun invite(code: String, friend: FriendDto) =
        act({ graph.repo.call { this.invite(code, friend.userId) } }, "Invite sent to ${friend.name}")

    fun createRoom(players: Int, entry: Int) = act({
        graph.createPrivateRoom(MatchSetup(MatchKind.ONLINE, players = players, entryCoins = entry, privateRoom = true))
    })

    fun join(code: String) = act({ graph.joinRoom(code) })

    fun leaveRoom() {
        graph.endMatch()
        viewModelScope.launch { delay(300); refresh() }
    }
}

@Composable
fun FriendsScreen(graph: AppGraph, nav: NavHostController) {
    val vm: FriendsViewModel = viewModel { FriendsViewModel(graph) }
    val data by vm.friends.collectAsStateWithLifecycle()
    val controller by graph.match.collectAsStateWithLifecycle()
    val online = controller as? OnlineMatch
    val snackbar = remember { SnackbarHostState() }
    val clipboard = LocalClipboardManager.current
    val context = LocalContext.current
    var addOpen by remember { mutableStateOf(false) }
    var joinCode by remember { mutableStateOf("") }
    var roomPlayers by remember { mutableStateOf(4) }
    var roomEntry by remember { mutableStateOf(0) }
    var fillBots by remember { mutableStateOf(true) }

    LaunchedEffect(Unit) { vm.messages.collect { snackbar.showSnackbar(it) } }

    fun shareCode(code: String) {
        val intent = Intent(Intent.ACTION_SEND).apply {
            type = "text/plain"
            putExtra(Intent.EXTRA_TEXT, "Join my Ludo room with code $code")
        }
        context.startActivity(Intent.createChooser(intent, "Share room code"))
    }

    TabScaffold(Tab.FRIENDS, nav, snackbar) {
        Column(
            Modifier
                .fillMaxSize()
                .statusBarsPadding()
                .verticalScroll(rememberScrollState())
                .padding(horizontal = 16.dp),
        ) {
            Row(Modifier.fillMaxWidth().padding(vertical = 12.dp), verticalAlignment = Alignment.CenterVertically) {
                Text("Friends & Rooms", style = LudoText.HeadlineLg, color = Palette.DeepNavy, modifier = Modifier.weight(1f))
                TactileButton(
                    "Add Friend",
                    onClick = { addOpen = true },
                    icon = Icons.Filled.PersonAdd,
                    height = 44.dp,
                    modifier = Modifier.width(150.dp),
                )
            }

            val room = online?.room?.collectAsStateWithLifecycle()?.value
            if (online != null && room != null && room.kind == "private" && room.status == "lobby") {
                RoomCard(
                    room = room,
                    isHost = online.isHost,
                    fillBots = fillBots,
                    onFillBots = { fillBots = it },
                    onCopy = { clipboard.setText(AnnotatedString(room.code)) },
                    onShare = { shareCode(room.code) },
                    onStart = { online.start(fillBots) },
                    onLeave = { vm.leaveRoom() },
                )
            } else {
                LudoCard(Modifier.fillMaxWidth()) {
                    Text("Private Room", style = LudoText.HeadlineMd, color = Palette.DeepNavy)
                    Text("Create a room and share its code with up to 3 friends.", style = LudoText.LabelSm, color = Palette.Outline)
                    Spacer(Modifier.height(12.dp))
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        listOf(2, 3, 4).forEach { n -> Chip("${n}P", roomPlayers == n, { roomPlayers = n }, Modifier.weight(1f)) }
                    }
                    Spacer(Modifier.height(8.dp))
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        listOf(0, 100, 500, 1000).forEach { e ->
                            Chip(if (e == 0) "Free" else formatNumber(e), roomEntry == e, { roomEntry = e }, Modifier.weight(1f))
                        }
                    }
                    Spacer(Modifier.height(12.dp))
                    YellowButton("Create Room", { vm.createRoom(roomPlayers, roomEntry) }, Modifier.fillMaxWidth(), icon = Icons.Filled.Add)
                    Spacer(Modifier.height(16.dp))
                    Text("Have a code?", style = LudoText.TitleMd, color = Palette.DeepNavy)
                    Spacer(Modifier.height(6.dp))
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        OutlinedTextField(
                            value = joinCode,
                            onValueChange = { joinCode = it.uppercase().take(12) },
                            placeholder = { Text("LUDO-0000") },
                            singleLine = true,
                            textStyle = LudoText.Mono,
                            keyboardOptions = KeyboardOptions(capitalization = KeyboardCapitalization.Characters),
                            modifier = Modifier.weight(1f),
                        )
                        Spacer(Modifier.width(8.dp))
                        GreenButton(
                            "Join",
                            { vm.join(if (joinCode.startsWith("LUDO-")) joinCode else "LUDO-$joinCode") },
                            Modifier.width(88.dp),
                            enabled = joinCode.length >= 4,
                            height = 52.dp,
                        )
                    }
                }
            }

            // Go to the board as soon as the host starts.
            LaunchedEffect(room?.status) {
                if (room?.status == "playing") nav.navigate(Routes.GAME)
            }

            val d = data
            if (d != null) {
                Spacer(Modifier.height(12.dp))
                LudoCard(Modifier.fillMaxWidth(), color = Palette.SurfaceLow) {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Column(Modifier.weight(1f)) {
                            Text("Your friend code", style = LudoText.LabelSm, color = Palette.Outline)
                            Text(d.friendCode, style = LudoText.Mono.copy(fontSize = LudoText.HeadlineMd.fontSize), color = Palette.DeepNavy)
                        }
                        IconButton(onClick = { clipboard.setText(AnnotatedString(d.friendCode)) }) {
                            Icon(Icons.Filled.ContentCopy, "Copy code", tint = Palette.RoyalBlue)
                        }
                    }
                }

                if (d.incoming.isNotEmpty()) {
                    SectionHeader("Requests", Modifier.padding(top = 12.dp))
                    d.incoming.forEach { f ->
                        FriendRow(f) {
                            GreenButton("Accept", { vm.accept(f.userId) }, Modifier.width(96.dp), height = 40.dp)
                            Spacer(Modifier.width(6.dp))
                            TextButton(onClick = { vm.remove(f.userId) }) { Text("Decline", color = Palette.Outline) }
                        }
                    }
                }

                val onlineCount = d.friends.count { it.status != "offline" }
                SectionHeader("Friends", Modifier.padding(top = 12.dp), trailing = "$onlineCount online")
                if (d.friends.isEmpty()) {
                    EmptyState("No friends yet. Share your friend code or add theirs.")
                }
                d.friends.forEach { f ->
                    FriendRow(f) {
                        when {
                            f.status == "in_your_room" -> Badge("Joined", Palette.EmeraldGreen)
                            f.status == "in_match" -> Badge("Busy", Palette.Outline)
                            room != null && room.kind == "private" && room.status == "lobby" ->
                                GreenButton("Invite", { vm.invite(room.code, f) }, Modifier.width(96.dp), height = 40.dp)
                            else -> Badge(statusLabel(f.status), if (f.status == "offline") Palette.OutlineVariant else Palette.EmeraldGreen)
                        }
                    }
                }
                if (d.outgoing.isNotEmpty()) {
                    SectionHeader("Sent requests", Modifier.padding(top = 12.dp))
                    d.outgoing.forEach { f -> FriendRow(f) { Badge("Pending", Palette.OutlineVariant, Palette.DeepNavy) } }
                }
            } else {
                Spacer(Modifier.height(12.dp))
                EmptyState("Connect to the internet to see friends and rooms.")
            }
            Spacer(Modifier.height(24.dp))
        }
    }

    if (addOpen) {
        var code by remember { mutableStateOf("") }
        AlertDialog(
            onDismissRequest = { addOpen = false },
            title = { Text("Add Friend", style = LudoText.HeadlineMd) },
            text = {
                OutlinedTextField(
                    value = code,
                    onValueChange = { code = it.trim() },
                    label = { Text("Friend code or username") },
                    singleLine = true,
                )
            },
            confirmButton = {
                TextButton(enabled = code.length >= 4, onClick = { vm.add(code); addOpen = false }) { Text("Send request") }
            },
            dismissButton = { TextButton(onClick = { addOpen = false }) { Text("Cancel") } },
        )
    }
}

private fun statusLabel(status: String) = when (status) {
    "online" -> "Online"
    "in_lobby" -> "In Lobby"
    "in_match" -> "In Match"
    else -> "Offline"
}

@Composable
private fun RoomCard(
    room: RoomDto,
    isHost: Boolean,
    fillBots: Boolean,
    onFillBots: (Boolean) -> Unit,
    onCopy: () -> Unit,
    onShare: () -> Unit,
    onStart: () -> Unit,
    onLeave: () -> Unit,
) {
    LudoCard(Modifier.fillMaxWidth().border(2.dp, Palette.RoyalBlue, Radius.Lg)) {
        Text("Private Room", style = LudoText.HeadlineMd, color = Palette.DeepNavy)
        Text(
            "Share code with up to ${room.settings.maxPlayers - 1} friends" +
                if (room.settings.entryCoins > 0) " • Entry ${formatNumber(room.settings.entryCoins)}" else "",
            style = LudoText.LabelSm,
            color = Palette.Outline,
        )
        Spacer(Modifier.height(12.dp))
        Row(
            Modifier
                .fillMaxWidth()
                .clip(Radius.Md)
                .background(Palette.SurfaceLow)
                .padding(horizontal = 16.dp, vertical = 10.dp),
            verticalAlignment = Alignment.CenterVertically,
        ) {
            Text(room.code, style = LudoText.Mono.copy(fontSize = LudoText.HeadlineLg.fontSize), color = Palette.RoyalBlue, modifier = Modifier.weight(1f))
            IconButton(onClick = onCopy) { Icon(Icons.Filled.ContentCopy, "Copy", tint = Palette.RoyalBlue) }
        }
        Spacer(Modifier.height(12.dp))
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            repeat(room.settings.maxPlayers) { i ->
                val seat = room.seats.getOrNull(i)
                Column(Modifier.weight(1f), horizontalAlignment = Alignment.CenterHorizontally) {
                    if (seat != null) {
                        Avatar(seat.name, seat.avatarColor, size = 48.dp)
                        Text(seat.name, style = LudoText.LabelSm, color = Palette.DeepNavy, maxLines = 1, overflow = TextOverflow.Ellipsis)
                        Text(
                            if (seat.connected) "Ready" else "Wait",
                            style = LudoText.LabelSm,
                            color = if (seat.connected) Palette.EmeraldGreenDeep else Palette.Outline,
                        )
                    } else {
                        Box(
                            Modifier.size(48.dp).clip(CircleShape).background(Palette.Surface),
                            contentAlignment = Alignment.Center,
                        ) { Icon(Icons.Filled.Add, null, tint = Palette.Outline) }
                        Text("Open", style = LudoText.LabelSm, color = Palette.Outline)
                    }
                }
            }
        }
        Spacer(Modifier.height(12.dp))
        if (isHost) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Checkbox(checked = fillBots, onCheckedChange = onFillBots)
                Icon(Icons.Filled.SmartToy, null, tint = Palette.Outline, modifier = Modifier.size(18.dp))
                Spacer(Modifier.width(6.dp))
                Text("Fill empty seats with computer players", style = LudoText.LabelSm, color = Palette.OnSurfaceVariant)
            }
        }
        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            GhostButton("Share Code", onShare, Modifier.weight(1f), icon = Icons.Filled.Share, height = 48.dp)
            if (isHost) {
                GreenButton(
                    "Start Room",
                    onStart,
                    Modifier.weight(1f),
                    icon = Icons.Filled.PlayArrow,
                    enabled = fillBots || room.seats.size >= 2,
                    height = 48.dp,
                )
            }
        }
        if (!isHost) {
            Text("Waiting for the host to start…", style = LudoText.LabelSm, color = Palette.Outline, modifier = Modifier.padding(top = 8.dp))
        }
        TextButton(onClick = onLeave) {
            Icon(Icons.AutoMirrored.Filled.Logout, null, tint = Palette.VibrantRedDeep, modifier = Modifier.size(18.dp))
            Spacer(Modifier.width(6.dp))
            Text("Leave Room", color = Palette.VibrantRedDeep)
        }
    }
}

@Composable
private fun FriendRow(f: FriendDto, trailing: @Composable () -> Unit) {
    Row(
        Modifier
            .fillMaxWidth()
            .padding(vertical = 4.dp)
            .clip(Radius.Lg)
            .background(Color.White)
            .border(1.dp, Palette.OutlineVariant.copy(alpha = 0.6f), Radius.Lg)
            .padding(10.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Box {
            Avatar(f.name, f.avatarColor, size = 44.dp)
            if (f.status != "offline") {
                Box(
                    Modifier
                        .size(12.dp)
                        .align(Alignment.BottomEnd)
                        .clip(CircleShape)
                        .background(if (f.status == "in_match") Palette.SunshineYellow else Palette.EmeraldGreen),
                )
            }
        }
        Spacer(Modifier.width(12.dp))
        Column(Modifier.weight(1f)) {
            Text(f.name, style = LudoText.TitleMd, color = Palette.DeepNavy, maxLines = 1, overflow = TextOverflow.Ellipsis)
            Text("${statusLabel(f.status)} • Lvl ${f.level}", style = LudoText.LabelSm, color = Palette.Outline)
        }
        trailing()
    }
}
