package com.ramizmohammad.ludo.ui.screens

import androidx.activity.compose.BackHandler
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.scaleIn
import androidx.compose.animation.scaleOut
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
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
import androidx.compose.foundation.layout.systemBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.HelpOutline
import androidx.compose.material.icons.automirrored.filled.Logout
import androidx.compose.material.icons.automirrored.filled.VolumeOff
import androidx.compose.material.icons.automirrored.filled.VolumeUp
import androidx.compose.material.icons.filled.AutoAwesome
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.History
import androidx.compose.material.icons.filled.Menu
import androidx.compose.material.icons.filled.MonetizationOn
import androidx.compose.material.icons.filled.Mood
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material.icons.filled.Refresh
import androidx.compose.material.icons.filled.Vibration
import androidx.compose.material.icons.filled.WifiOff
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.ModalBottomSheet
import androidx.compose.material3.SnackbarHost
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Switch
import androidx.compose.material3.SwitchDefaults
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableLongStateOf
import androidx.compose.runtime.mutableStateMapOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.shadow
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.hapticfeedback.HapticFeedbackType
import androidx.compose.ui.platform.LocalHapticFeedback
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.navigation.NavHostController
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.data.Prefs
import com.ramizmohammad.ludo.engine.Board
import com.ramizmohammad.ludo.engine.GameEvent
import com.ramizmohammad.ludo.engine.Mode
import com.ramizmohammad.ludo.game.DEFAULT_REACTIONS
import com.ramizmohammad.ludo.game.Feedback
import com.ramizmohammad.ludo.game.MatchKind
import com.ramizmohammad.ludo.game.MatchUi
import com.ramizmohammad.ludo.game.OnlineMatch
import com.ramizmohammad.ludo.game.Reaction
import com.ramizmohammad.ludo.game.SeatUi
import com.ramizmohammad.ludo.game.boardFrame
import com.ramizmohammad.ludo.game.diceSkin
import com.ramizmohammad.ludo.ui.board.LudoBoard
import com.ramizmohammad.ludo.ui.components.Avatar
import com.ramizmohammad.ludo.ui.components.Dice
import com.ramizmohammad.ludo.ui.components.GhostButton
import com.ramizmohammad.ludo.ui.components.ProgressBar
import com.ramizmohammad.ludo.ui.components.TactileButton
import com.ramizmohammad.ludo.ui.components.YellowButton
import com.ramizmohammad.ludo.ui.components.formatNumber
import com.ramizmohammad.ludo.ui.nav.Routes
import com.ramizmohammad.ludo.ui.nav.goHome
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import com.ramizmohammad.ludo.ui.theme.main
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch

@Composable
fun GameScreen(graph: AppGraph, nav: NavHostController) {
    val controller by graph.match.collectAsStateWithLifecycle()
    val match = controller
    if (match == null) {
        LaunchedEffect(Unit) { nav.goHome() }
        return
    }
    val ui by match.state.collectAsStateWithLifecycle()
    val prefs by graph.session.prefs.collectAsStateWithLifecycle(initialValue = Prefs())
    val user by graph.repo.user.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    val scope = rememberCoroutineScope()
    val haptics = LocalHapticFeedback.current
    val feedback = remember { Feedback() }
    DisposableEffect(Unit) { onDispose { feedback.release() } }

    var menuOpen by remember { mutableStateOf(false) }
    var logOpen by remember { mutableStateOf(false) }
    var reactionsOpen by remember { mutableStateOf(false) }
    var rulesOpen by remember { mutableStateOf(false) }
    var confirmExit by remember { mutableStateOf(false) }
    var sixBanner by remember { mutableStateOf(false) }
    val bubbles = remember { mutableStateMapOf<Int, Reaction>() }

    BackHandler { menuOpen = true }

    LaunchedEffect(match) { match.errors.collect { snackbar.showSnackbar(it) } }
    LaunchedEffect(match) {
        match.reactions.collect { r ->
            bubbles[r.seat] = r
            scope.launch {
                delay(2500)
                if (bubbles[r.seat]?.id == r.id) bubbles.remove(r.seat)
            }
        }
    }
    if (match is OnlineMatch) {
        val closed by match.closed.collectAsStateWithLifecycle()
        LaunchedEffect(closed) {
            val reason = closed ?: return@LaunchedEffect
            if (ui?.finished != true) {
                snackbar.showSnackbar(reason)
                graph.endMatch()
                nav.goHome()
            }
        }
    }

    val state = ui
    // Sounds, haptics and the "rolled a 6" banner react to new events.
    LaunchedEffect(state?.eventSeq) {
        val s = state ?: return@LaunchedEffect
        val me = s.seats.firstOrNull { it.isYou }?.seat
        for (e in s.lastEvents) {
            when (e) {
                is GameEvent.Rolled -> {
                    if (prefs.sound) feedback.dice()
                    if (e.value == 6 && (e.seat == me || s.kind == MatchKind.PASS_AND_PLAY)) {
                        sixBanner = true
                        scope.launch { delay(1300); sixBanner = false }
                    }
                }
                is GameEvent.Moved -> when {
                    e.captured.isNotEmpty() -> {
                        if (prefs.sound) feedback.capture()
                        if (prefs.vibration) haptics.performHapticFeedback(HapticFeedbackType.LongPress)
                    }
                    e.reachedHome -> if (prefs.sound) feedback.home()
                    else -> if (prefs.sound) feedback.step()
                }
                is GameEvent.Turn -> if (e.seat == me && prefs.vibration) haptics.performHapticFeedback(HapticFeedbackType.TextHandleMove)
                GameEvent.GameOver -> if (prefs.sound) feedback.win()
                else -> Unit
            }
        }
    }
    LaunchedEffect(state?.results) {
        if (state?.results != null) {
            delay(1500)
            nav.navigate(Routes.WINNER) { popUpTo(Routes.GAME) { inclusive = true } }
        }
    }

    val dice = diceSkin(user?.equipped?.get("dice"))
    val frame = boardFrame(user?.equipped?.get("board"))

    Box(Modifier.fillMaxSize()) {
        Box(
            Modifier
                .fillMaxSize()
                .background(Brush.verticalGradient(listOf(Palette.DeepNavy, Palette.RoyalBlueDeep, Palette.DeepNavy))),
        ) {
            if (state == null) {
                Text("Getting the board ready…", style = LudoText.TitleMd, color = Color.White, modifier = Modifier.align(Alignment.Center))
            } else {
                Column(
                    Modifier.fillMaxSize().systemBarsPadding().padding(8.dp),
                    verticalArrangement = Arrangement.SpaceBetween,
                ) {
                    // Top utility bar
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        RoundIcon(Icons.Filled.Menu, "Menu") { menuOpen = true }
                        Spacer(Modifier.width(4.dp))
                        RoundIcon(if (prefs.sound) Icons.AutoMirrored.Filled.VolumeUp else Icons.AutoMirrored.Filled.VolumeOff, "Sound") {
                            scope.launch { graph.session.setSound(!prefs.sound) }
                        }
                        Spacer(Modifier.weight(1f))
                        Row(
                            Modifier
                                .clip(Radius.Full)
                                .background(Palette.DeepNavy.copy(alpha = 0.7f))
                                .border(1.dp, Palette.SunshineYellow.copy(alpha = 0.5f), Radius.Full)
                                .padding(horizontal = 12.dp, vertical = 4.dp),
                            verticalAlignment = Alignment.CenterVertically,
                        ) {
                            if (state.pot > 0) {
                                Icon(Icons.Filled.MonetizationOn, null, tint = Palette.SunshineYellow, modifier = Modifier.size(18.dp))
                                Spacer(Modifier.width(6.dp))
                                Text("POT: ${formatNumber(state.pot)}", style = LudoText.Mono, color = Palette.SunshineYellow)
                            } else {
                                Text(modeLabel(state), style = LudoText.Mono, color = Palette.SunshineYellow)
                            }
                        }
                        Spacer(Modifier.weight(1f))
                        if (!state.connected) {
                            Icon(Icons.Filled.WifiOff, "Reconnecting", tint = Palette.VibrantRed, modifier = Modifier.padding(end = 6.dp))
                        }
                        Row(
                            Modifier
                                .clip(Radius.Full)
                                .background(Color.White.copy(alpha = 0.15f))
                                .clickable { logOpen = true }
                                .padding(horizontal = 10.dp, vertical = 8.dp),
                            verticalAlignment = Alignment.CenterVertically,
                        ) {
                            Icon(Icons.Filled.History, null, tint = Color.White, modifier = Modifier.size(18.dp))
                            Spacer(Modifier.width(4.dp))
                            Text("Log", style = LudoText.LabelSm, color = Color.White)
                        }
                    }

                    val turns = Board.turnsToBottomLeft(state.viewColor)
                    val byCorner = state.seats.associateBy { (Board.corner(it.color) + turns) % 4 }

                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        PlayerCard(byCorner[0], state, byCorner[0]?.let { bubbles[it.seat] }, false, Modifier.weight(1f))
                        PlayerCard(byCorner[1], state, byCorner[1]?.let { bubbles[it.seat] }, true, Modifier.weight(1f))
                    }

                    LudoBoard(state, onToken = { match.move(it) }, frame = frame)

                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        PlayerCard(byCorner[3], state, byCorner[3]?.let { bubbles[it.seat] }, false, Modifier.weight(1f))
                        PlayerCard(byCorner[2], state, byCorner[2]?.let { bubbles[it.seat] }, true, Modifier.weight(1f))
                    }

                    // Dice and chat
                    Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        Row(
                            Modifier
                                .weight(1f)
                                .clip(Radius.Md)
                                .background(Color.White.copy(alpha = 0.1f))
                                .border(1.dp, Color.White.copy(alpha = 0.2f), Radius.Md)
                                .padding(horizontal = 12.dp, vertical = 10.dp),
                            verticalAlignment = Alignment.CenterVertically,
                        ) {
                            Box(Modifier.size(10.dp).clip(CircleShape).background(state.currentSeat.color.main))
                            Spacer(Modifier.width(8.dp))
                            Text(state.status, style = LudoText.LabelSm, color = Color.White, maxLines = 2, overflow = TextOverflow.Ellipsis)
                        }
                        Dice(
                            value = state.dice,
                            rollSeq = state.rollSeq,
                            onClick = { match.roll() },
                            size = 68.dp,
                            enabled = state.canRoll,
                            glow = state.canRoll,
                            lip = dice.lip,
                            face = dice.face,
                            pipColor = dice.pips,
                        )
                        Box {
                            TactileButton(
                                "Chat",
                                onClick = { reactionsOpen = true },
                                icon = Icons.Filled.Mood,
                                color = Palette.SunshineYellow,
                                lip = Palette.SunshineYellowDeep,
                                contentColor = Palette.OnSunshineYellow,
                                height = 52.dp,
                                modifier = Modifier.width(96.dp),
                            )
                            DropdownMenu(expanded = reactionsOpen, onDismissRequest = { reactionsOpen = false }) {
                                DEFAULT_REACTIONS.chunked(5).forEach { row ->
                                    Row(Modifier.padding(horizontal = 8.dp)) {
                                        row.forEach { emoji ->
                                            Text(
                                                emoji,
                                                fontSize = 26.sp,
                                                modifier = Modifier
                                                    .clip(Radius.Default)
                                                    .clickable {
                                                        match.react(emoji)
                                                        reactionsOpen = false
                                                    }
                                                    .padding(8.dp),
                                            )
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                AnimatedVisibility(
                    visible = sixBanner,
                    enter = scaleIn() + fadeIn(),
                    exit = scaleOut() + fadeOut(),
                    modifier = Modifier.align(Alignment.Center),
                ) {
                    Column(
                        Modifier
                            .shadow(24.dp, Radius.Xl)
                            .clip(Radius.Xl)
                            .background(Color.White)
                            .padding(horizontal = 28.dp, vertical = 20.dp),
                        horizontalAlignment = Alignment.CenterHorizontally,
                    ) {
                        Icon(Icons.Filled.AutoAwesome, null, tint = Palette.SunshineYellowDeep, modifier = Modifier.size(32.dp))
                        Text("Rolled a 6!", style = LudoText.DisplayMobile, color = Palette.RoyalBlue)
                        Text("Bonus roll unlocked", style = LudoText.Body, color = Palette.OnSurfaceVariant)
                    }
                }
            }
            SnackbarHost(snackbar, Modifier.align(Alignment.BottomCenter).padding(bottom = 96.dp))
        }

        if (menuOpen) {
            GameMenu(
                subtitle = state?.let { modeLabel(it) + if (it.pot > 0) " • Pot ${formatNumber(it.pot)} Coins" else "" } ?: "",
                prefs = prefs,
                canRestart = match.canRestart,
                onSound = { scope.launch { graph.session.setSound(it) } },
                onVibration = { scope.launch { graph.session.setVibration(it) } },
                onResume = { menuOpen = false },
                onRestart = { menuOpen = false; match.restart() },
                onRules = { rulesOpen = true },
                onExit = { confirmExit = true },
            )
        }
    }
    if (rulesOpen) RulesDialog { rulesOpen = false }
    if (confirmExit) {
        AlertDialog(
            onDismissRequest = { confirmExit = false },
            title = { Text("Leave this match?", style = LudoText.HeadlineMd) },
            text = {
                Text(
                    if (match.setup.kind == MatchKind.ONLINE) "The computer will play your seat until the end. Entry coins aren't returned."
                    else "This match will end.",
                    style = LudoText.Body,
                )
            },
            confirmButton = {
                TextButton(onClick = {
                    confirmExit = false
                    menuOpen = false
                    graph.endMatch()
                    nav.goHome()
                }) { Text("Leave", color = Palette.VibrantRedDeep) }
            },
            dismissButton = { TextButton(onClick = { confirmExit = false }) { Text("Stay") } },
        )
    }
    if (logOpen && state != null) MoveLog(state.log) { logOpen = false }
}

private fun modeLabel(s: MatchUi): String {
    val mode = when (s.mode) {
        Mode.CLASSIC -> "Classic"
        Mode.QUICK -> "Quick"
        Mode.MASTER -> "Master"
    }
    return "$mode ${s.seats.size}P"
}

@Composable
private fun RoundIcon(icon: ImageVector, description: String, onClick: () -> Unit) {
    IconButton(
        onClick = onClick,
        modifier = Modifier
            .size(40.dp)
            .clip(CircleShape)
            .background(Color.White.copy(alpha = 0.15f))
            .border(1.dp, Color.White.copy(alpha = 0.2f), CircleShape),
    ) { Icon(icon, description, tint = Color.White) }
}

@Composable
private fun PlayerCard(seat: SeatUi?, match: MatchUi, bubble: Reaction?, alignEnd: Boolean, modifier: Modifier = Modifier) {
    if (seat == null) {
        Spacer(modifier.height(56.dp))
        return
    }
    val active = match.current == seat.seat && !match.finished
    var now by remember { mutableLongStateOf(System.currentTimeMillis()) }
    LaunchedEffect(active, match.deadlineMs) {
        while (active && match.deadlineMs != null) {
            now = System.currentTimeMillis()
            delay(200)
        }
    }
    Box(modifier) {
        Row(
            Modifier
                .fillMaxWidth()
                .shadow(if (active) 10.dp else 4.dp, Radius.Lg)
                .clip(Radius.Lg)
                .background(Color.White)
                .border(if (active) 2.dp else 0.dp, if (active) Palette.SunshineYellow else Color.Transparent, Radius.Lg)
                .padding(8.dp),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = if (alignEnd) Arrangement.End else Arrangement.Start,
        ) {
            val avatar = @Composable {
                Box {
                    Avatar(seat.name, null, size = 38.dp, color = seat.color.main)
                    if (!seat.connected) {
                        Box(Modifier.size(12.dp).align(Alignment.BottomEnd).clip(CircleShape).background(Palette.Outline))
                    } else if (active) {
                        Box(Modifier.size(12.dp).align(Alignment.BottomEnd).clip(CircleShape).background(Palette.EmeraldGreen))
                    }
                }
            }
            if (!alignEnd) {
                avatar()
                Spacer(Modifier.width(8.dp))
            }
            Column(Modifier.weight(1f), horizontalAlignment = if (alignEnd) Alignment.End else Alignment.Start) {
                Text(
                    if (seat.isYou) "${seat.name} (You)" else seat.name,
                    style = LudoText.LabelLg,
                    color = if (seat.isYou) seat.color.main else Palette.DeepNavy,
                    maxLines = 1,
                    overflow = TextOverflow.Ellipsis,
                )
                val deadline = match.deadlineMs
                if (active && deadline != null) {
                    val left = ((deadline - now) / 1000L).coerceAtLeast(0)
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        ProgressBar(
                            ((deadline - now).toFloat() / (match.turnSeconds * 1000f)),
                            Modifier.weight(1f),
                            color = seat.color.main,
                            height = 6.dp,
                        )
                        Spacer(Modifier.width(6.dp))
                        Text("${left}s", style = LudoText.LabelSm, color = Palette.VibrantRedDeep)
                    }
                } else {
                    Text(
                        when {
                            seat.rank != null -> "Finished ${com.ramizmohammad.ludo.game.ordinal(seat.rank)}"
                            seat.isBot && match.kind == MatchKind.ONLINE -> "${seat.home}/${seat.tokens.size} Home • Auto"
                            else -> "${seat.home}/${seat.tokens.size} Home"
                        },
                        style = LudoText.LabelSm,
                        color = Palette.OnSurfaceVariant,
                    )
                }
            }
            if (alignEnd) {
                Spacer(Modifier.width(8.dp))
                avatar()
            }
        }
        if (bubble != null) {
            Text(
                bubble.emoji,
                fontSize = 28.sp,
                modifier = Modifier
                    .align(if (alignEnd) Alignment.TopStart else Alignment.TopEnd)
                    .shadow(6.dp, CircleShape)
                    .clip(CircleShape)
                    .background(Color.White)
                    .padding(6.dp),
            )
        }
    }
}

@Composable
private fun GameMenu(
    subtitle: String,
    prefs: Prefs,
    canRestart: Boolean,
    onSound: (Boolean) -> Unit,
    onVibration: (Boolean) -> Unit,
    onResume: () -> Unit,
    onRestart: () -> Unit,
    onRules: () -> Unit,
    onExit: () -> Unit,
) {
    Box(
        Modifier
            .fillMaxSize()
            .background(Palette.DeepNavy.copy(alpha = 0.7f))
            .clickable(onClick = onResume),
        contentAlignment = Alignment.Center,
    ) {
        Column(
            Modifier
                .padding(24.dp)
                .fillMaxWidth()
                .clip(Radius.Xl)
                .background(Color.White)
                .clickable(remember { MutableInteractionSource() }, indication = null) {}
                .padding(20.dp),
        ) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Column(Modifier.weight(1f)) {
                    Text("Game Menu", style = LudoText.HeadlineLg, color = Palette.DeepNavy)
                    Text(subtitle, style = LudoText.LabelSm, color = Palette.Outline)
                }
                IconButton(onClick = onResume) { Icon(Icons.Filled.Close, "Close", tint = Palette.DeepNavy) }
            }
            Spacer(Modifier.height(12.dp))
            Text("SOUND SETTINGS", style = LudoText.LabelSm, color = Palette.Outline)
            ToggleRow(Icons.AutoMirrored.Filled.VolumeUp, "Dice & Token Sounds", prefs.sound, onSound)
            ToggleRow(Icons.Filled.Vibration, "Vibration", prefs.vibration, onVibration)
            Spacer(Modifier.height(12.dp))
            YellowButton("Resume Game", onResume, Modifier.fillMaxWidth(), icon = Icons.Filled.PlayArrow)
            if (canRestart) {
                Spacer(Modifier.height(8.dp))
                GhostButton("Restart Game", onRestart, Modifier.fillMaxWidth(), icon = Icons.Filled.Refresh)
            }
            Spacer(Modifier.height(8.dp))
            GhostButton("How to Play", onRules, Modifier.fillMaxWidth(), icon = Icons.AutoMirrored.Filled.HelpOutline)
            Spacer(Modifier.height(8.dp))
            TactileButton(
                "Exit Game", onExit, Modifier.fillMaxWidth(),
                color = Palette.VibrantRed, lip = Palette.VibrantRedDeep, icon = Icons.AutoMirrored.Filled.Logout,
            )
        }
    }
}

@Composable
private fun ToggleRow(icon: ImageVector, label: String, checked: Boolean, onChange: (Boolean) -> Unit) {
    Row(Modifier.fillMaxWidth().padding(vertical = 4.dp), verticalAlignment = Alignment.CenterVertically) {
        Icon(icon, null, tint = Palette.RoyalBlue)
        Spacer(Modifier.width(12.dp))
        Text(label, style = LudoText.TitleMd, color = Palette.DeepNavy, modifier = Modifier.weight(1f))
        Switch(
            checked = checked,
            onCheckedChange = onChange,
            colors = SwitchDefaults.colors(checkedTrackColor = Palette.EmeraldGreen),
        )
    }
}

@Composable
fun RulesDialog(onDismiss: () -> Unit) {
    AlertDialog(
        onDismissRequest = onDismiss,
        confirmButton = { TextButton(onClick = onDismiss) { Text("Got it") } },
        title = { Text("How to Play", style = LudoText.HeadlineMd) },
        text = {
            LazyColumn(Modifier.height(360.dp)) {
                items(RULES) { line ->
                    Text("• $line", style = LudoText.Body, color = Palette.DeepNavy, modifier = Modifier.padding(bottom = 8.dp))
                }
            }
        },
    )
}

private val RULES = listOf(
    "Roll a 6 to bring a token out of your base onto your start square.",
    "Move a token forward by the number you roll. Tap a glowing token to move it.",
    "Rolling a 6, capturing a token, or bringing a token home gives you another roll. Three 6s in a row ends your turn.",
    "Land on an opponent's token to send it back to its base. Tokens on stars and start squares are safe.",
    "Go all the way round, up your coloured home column, and into the centre. You need the exact number to finish.",
    "Classic: bring every token home. Quick: the first token home wins. Master: capture at least once before your tokens can enter the home column.",
    "Online, each turn has a timer. If it runs out the game plays for you.",
)

@OptIn(ExperimentalMaterial3Api::class)
@Composable
private fun MoveLog(lines: List<String>, onDismiss: () -> Unit) {
    ModalBottomSheet(onDismissRequest = onDismiss, containerColor = Color.White) {
        Text("Match Log", style = LudoText.HeadlineMd, color = Palette.DeepNavy, modifier = Modifier.padding(horizontal = 20.dp))
        LazyColumn(Modifier.fillMaxWidth().height(360.dp).padding(horizontal = 20.dp, vertical = 8.dp)) {
            if (lines.isEmpty()) item { Text("Nothing yet", style = LudoText.Body, color = Palette.Outline) }
            items(lines) { line ->
                Text(line, style = LudoText.Body, color = Palette.DeepNavy, modifier = Modifier.padding(vertical = 6.dp))
            }
        }
        Spacer(Modifier.height(24.dp))
        Text(
            "Newest first",
            style = LudoText.LabelSm,
            color = Palette.Outline,
            textAlign = TextAlign.Center,
            modifier = Modifier.fillMaxWidth().padding(bottom = 16.dp),
        )
    }
}
