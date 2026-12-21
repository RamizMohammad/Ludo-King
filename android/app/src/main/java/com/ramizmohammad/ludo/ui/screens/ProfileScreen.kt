package com.ramizmohammad.ludo.ui.screens

import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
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
import androidx.compose.material.icons.automirrored.filled.Login
import androidx.compose.material.icons.automirrored.filled.VolumeUp
import androidx.compose.material.icons.filled.Edit
import androidx.compose.material.icons.filled.EmojiEvents
import androidx.compose.material.icons.filled.Lock
import androidx.compose.material.icons.filled.Settings
import androidx.compose.material.icons.filled.Storefront
import androidx.compose.material.icons.filled.Vibration
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Switch
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.alpha
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.navigation.NavHostController
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.data.AchievementDto
import com.ramizmohammad.ludo.data.CredentialsBody
import com.ramizmohammad.ludo.data.MatchHistoryDto
import com.ramizmohammad.ludo.data.Prefs
import com.ramizmohammad.ludo.data.ProfileUpdateBody
import com.ramizmohammad.ludo.game.ordinal
import com.ramizmohammad.ludo.ui.components.Avatar
import com.ramizmohammad.ludo.ui.components.EmptyState
import com.ramizmohammad.ludo.ui.components.LudoCard
import com.ramizmohammad.ludo.ui.components.ProgressBar
import com.ramizmohammad.ludo.ui.components.SectionHeader
import com.ramizmohammad.ludo.ui.components.Tab
import com.ramizmohammad.ludo.ui.components.formatNumber
import com.ramizmohammad.ludo.ui.components.formatSigned
import com.ramizmohammad.ludo.ui.nav.Routes
import com.ramizmohammad.ludo.ui.nav.TabScaffold
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import com.ramizmohammad.ludo.ui.theme.avatarColor
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import java.time.Duration
import java.time.OffsetDateTime

class ProfileViewModel(private val graph: AppGraph) : ViewModel() {
    private val _matches = MutableStateFlow<List<MatchHistoryDto>>(emptyList())
    val matches = _matches.asStateFlow()
    private val _achievements = MutableStateFlow<List<AchievementDto>>(emptyList())
    val achievements = _achievements.asStateFlow()
    val messages = MutableSharedFlow<String>(extraBufferCapacity = 4)

    init {
        viewModelScope.launch { refresh() }
    }

    suspend fun refresh() {
        graph.repo.refreshUser()
        graph.repo.call { this.matches(20) }.onSuccess { _matches.value = it }
        graph.repo.call { this.achievements() }.onSuccess { _achievements.value = it }
    }

    fun update(name: String?, color: String?) = viewModelScope.launch {
        if (name != null) graph.session.setLocalName(name)
        graph.repo.call { updateMe(ProfileUpdateBody(name, color)) }
            .onSuccess { graph.repo.setUser(it); messages.tryEmit("Profile updated") }
            .onFailure { messages.tryEmit(it.message ?: "Couldn't update") }
    }

    fun register(username: String, password: String) = viewModelScope.launch {
        graph.repo.call { this.register(CredentialsBody(username, password)) }
            .onSuccess { graph.repo.setUser(it); messages.tryEmit("Saved. Sign in as ${it.username} on another phone.") }
            .onFailure { messages.tryEmit(it.message ?: "Couldn't save") }
    }

    fun login(username: String, password: String) = viewModelScope.launch {
        graph.repo.loginWithPassword(username, password)
            .onSuccess { messages.tryEmit("Signed in as ${it.displayName}"); refresh() }
            .onFailure { messages.tryEmit(it.message ?: "Couldn't sign in") }
    }
}

@Composable
fun ProfileScreen(graph: AppGraph, nav: NavHostController) {
    val vm: ProfileViewModel = viewModel { ProfileViewModel(graph) }
    val user by graph.repo.user.collectAsStateWithLifecycle()
    val prefs by graph.session.prefs.collectAsStateWithLifecycle(initialValue = Prefs())
    val matches by vm.matches.collectAsStateWithLifecycle()
    val achievements by vm.achievements.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    val scope = rememberCoroutineScope()
    var editOpen by remember { mutableStateOf(false) }
    var settingsOpen by remember { mutableStateOf(false) }
    LaunchedEffect(Unit) { vm.messages.collect { snackbar.showSnackbar(it) } }

    val u = user
    TabScaffold(Tab.PROFILE, nav, snackbar) {
        Column(
            Modifier
                .fillMaxSize()
                .statusBarsPadding()
                .verticalScroll(rememberScrollState())
                .padding(horizontal = 16.dp),
        ) {
            Row(Modifier.fillMaxWidth().padding(vertical = 12.dp), verticalAlignment = Alignment.CenterVertically) {
                Text("Player Profile", style = LudoText.HeadlineLg, color = Palette.DeepNavy, modifier = Modifier.weight(1f))
                IconButton(onClick = { nav.navigate(Routes.STORE) }) { Icon(Icons.Filled.Storefront, "Store", tint = Palette.DeepNavy) }
                IconButton(onClick = { settingsOpen = true }) { Icon(Icons.Filled.Settings, "Settings", tint = Palette.DeepNavy) }
            }

            Column(Modifier.fillMaxWidth(), horizontalAlignment = Alignment.CenterHorizontally) {
                Box {
                    Avatar(
                        u?.displayName ?: prefs.localName,
                        u?.avatarColor,
                        size = 104.dp,
                        ring = frameColor(u?.equipped?.get("frame")),
                    )
                    Box(
                        Modifier
                            .align(Alignment.BottomEnd)
                            .size(34.dp)
                            .clip(CircleShape)
                            .background(Palette.SunshineYellow)
                            .clickable { editOpen = true },
                        contentAlignment = Alignment.Center,
                    ) { Icon(Icons.Filled.Edit, "Edit", tint = Palette.OnSunshineYellow, modifier = Modifier.size(18.dp)) }
                }
                Spacer(Modifier.height(8.dp))
                Text(u?.displayName ?: prefs.localName, style = LudoText.HeadlineLg, color = Palette.DeepNavy)
                Text(
                    if (u != null) "${frameName(u.equipped["frame"])} • Level ${u.level}" else "Offline",
                    style = LudoText.LabelSm,
                    color = Palette.Outline,
                )
            }

            if (u != null) {
                Spacer(Modifier.height(16.dp))
                LudoCard(Modifier.fillMaxWidth()) {
                    Row {
                        Text("XP Progress", style = LudoText.TitleMd, color = Palette.DeepNavy, modifier = Modifier.weight(1f))
                        Text("${formatNumber(u.xpInLevel)} / ${formatNumber(u.xpForNext)}", style = LudoText.Mono, color = Palette.RoyalBlue)
                    }
                    Spacer(Modifier.height(8.dp))
                    ProgressBar(u.xpInLevel.toFloat() / u.xpForNext.coerceAtLeast(1), Modifier.fillMaxWidth(), height = 10.dp)
                }
            }

            Spacer(Modifier.height(12.dp))
            Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                val games = u?.games ?: prefs.offlineGames
                val wins = u?.wins ?: prefs.offlineWins
                val rate = u?.winRate ?: if (games > 0) 100.0 * wins / games else 0.0
                StatBox(formatNumber(games), "Games", Palette.RoyalBlue, Modifier.weight(1f))
                StatBox(formatNumber(wins), "Wins", Palette.EmeraldGreenDeep, Modifier.weight(1f))
                StatBox("%.1f%%".format(rate), "Win Rate", Palette.VibrantRedDeep, Modifier.weight(1f))
            }
            if (u != null && prefs.offlineGames > 0) {
                Text(
                    "Practice games against the computer: ${prefs.offlineGames} played, ${prefs.offlineWins} won.",
                    style = LudoText.LabelSm,
                    color = Palette.Outline,
                    modifier = Modifier.padding(top = 6.dp),
                )
            }

            SectionHeader(
                "Achievements",
                Modifier.padding(top = 12.dp),
                trailing = if (achievements.isNotEmpty()) "${achievements.count { it.earned }} / ${achievements.size}" else null,
            )
            if (achievements.isEmpty()) {
                EmptyState(if (u == null) "Go online to track achievements." else "Loading…")
            } else {
                achievements.chunked(3).forEach { row ->
                    Row(Modifier.padding(bottom = 8.dp), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        row.forEach { a -> AchievementTile(a, Modifier.weight(1f)) }
                        repeat(3 - row.size) { Spacer(Modifier.weight(1f)) }
                    }
                }
            }

            SectionHeader("Match History", Modifier.padding(top = 12.dp))
            if (matches.isEmpty()) EmptyState("Online matches you finish show up here.")
            matches.forEach { m -> HistoryRow(m) }
            Spacer(Modifier.height(24.dp))
        }
    }

    if (editOpen) {
        var name by remember { mutableStateOf(u?.displayName ?: prefs.localName) }
        var color by remember { mutableStateOf(u?.avatarColor ?: "blue") }
        AlertDialog(
            onDismissRequest = { editOpen = false },
            title = { Text("Edit Profile", style = LudoText.HeadlineMd) },
            text = {
                Column {
                    OutlinedTextField(name, { name = it.take(32) }, label = { Text("Display name") }, singleLine = true)
                    Spacer(Modifier.height(12.dp))
                    Text("Avatar colour", style = LudoText.LabelSm, color = Palette.Outline)
                    Row(horizontalArrangement = Arrangement.spacedBy(10.dp), modifier = Modifier.padding(top = 6.dp)) {
                        listOf("red", "green", "yellow", "blue").forEach { c ->
                            Box(
                                Modifier
                                    .size(40.dp)
                                    .clip(CircleShape)
                                    .background(avatarColor(c))
                                    .border(3.dp, if (c == color) Palette.DeepNavy else Color.Transparent, CircleShape)
                                    .clickable { color = c },
                            )
                        }
                    }
                }
            },
            confirmButton = {
                TextButton(enabled = name.isNotBlank(), onClick = {
                    vm.update(name.trim(), color)
                    editOpen = false
                }) { Text("Save") }
            },
            dismissButton = { TextButton(onClick = { editOpen = false }) { Text("Cancel") } },
        )
    }

    if (settingsOpen) {
        SettingsDialog(
            prefs = prefs,
            username = u?.username,
            online = u != null,
            onSound = { scope.launch { graph.session.setSound(it) } },
            onVibration = { scope.launch { graph.session.setVibration(it) } },
            onRegister = { a, b -> vm.register(a, b) },
            onLogin = { a, b -> vm.login(a, b) },
            onDismiss = { settingsOpen = false },
        )
    }
}

private fun frameName(id: String?) = when (id) {
    "frame_flame" -> "Flame Frame"
    "frame_grandmaster" -> "Grandmaster Frame"
    else -> "Player"
}

private fun frameColor(id: String?) = when (id) {
    "frame_flame" -> Palette.VibrantRed
    "frame_grandmaster" -> Palette.SunshineYellow
    else -> Palette.RoyalBlueTint
}

@Composable
private fun StatBox(value: String, label: String, color: Color, modifier: Modifier = Modifier) {
    LudoCard(modifier, padding = 12.dp) {
        Text(value, style = LudoText.HeadlineMd, color = color, modifier = Modifier.fillMaxWidth(), textAlign = TextAlign.Center)
        Text(label, style = LudoText.LabelSm, color = Palette.Outline, modifier = Modifier.fillMaxWidth(), textAlign = TextAlign.Center)
    }
}

@Composable
private fun AchievementTile(a: AchievementDto, modifier: Modifier = Modifier) {
    Column(
        modifier
            .clip(Radius.Lg)
            .background(if (a.earned) Palette.SunshineYellowTint else Palette.Surface)
            .padding(10.dp)
            .alpha(if (a.earned) 1f else 0.55f),
        horizontalAlignment = Alignment.CenterHorizontally,
    ) {
        Icon(
            if (a.earned) Icons.Filled.EmojiEvents else Icons.Filled.Lock,
            null,
            tint = if (a.earned) Palette.SunshineYellowDeep else Palette.Outline,
            modifier = Modifier.size(28.dp),
        )
        Text(a.name, style = LudoText.LabelSm, color = Palette.DeepNavy, textAlign = TextAlign.Center, maxLines = 1, overflow = TextOverflow.Ellipsis)
        Text(a.description, style = LudoText.LabelSm.copy(fontSize = LudoText.LabelSm.fontSize * 0.85f), color = Palette.Outline, textAlign = TextAlign.Center, maxLines = 2)
    }
}

private fun ago(iso: String?): String {
    if (iso == null) return ""
    return runCatching {
        val d = Duration.between(OffsetDateTime.parse(iso), OffsetDateTime.now())
        when {
            d.toMinutes() < 1 -> "just now"
            d.toMinutes() < 60 -> "${d.toMinutes()} mins ago"
            d.toHours() < 24 -> "${d.toHours()} hours ago"
            else -> "${d.toDays()} days ago"
        }
    }.getOrDefault("")
}

@Composable
private fun HistoryRow(m: MatchHistoryDto) {
    val win = m.rank == 1
    Row(
        Modifier
            .fillMaxWidth()
            .padding(vertical = 4.dp)
            .clip(Radius.Lg)
            .background(Color.White)
            .border(1.dp, Palette.OutlineVariant.copy(alpha = 0.6f), Radius.Lg)
            .padding(12.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Box(Modifier.width(4.dp).height(40.dp).clip(Radius.Full).background(if (win) Palette.EmeraldGreen else Palette.VibrantRed))
        Spacer(Modifier.width(12.dp))
        Column(Modifier.weight(1f)) {
            Text(
                "${if (win) "WIN" else "LOSS"} • ${ordinal(m.rank)}",
                style = LudoText.LabelSm,
                color = if (win) Palette.EmeraldGreenDeep else Palette.VibrantRedDeep,
            )
            Text(
                "${m.mode.replaceFirstChar { it.uppercase() }} ${m.players}P ${if (m.kind == "private") "Private" else "Online"}",
                style = LudoText.TitleMd,
                color = Palette.DeepNavy,
            )
            Text(ago(m.finishedAt), style = LudoText.LabelSm, color = Palette.Outline)
        }
        Text(formatSigned(m.coinsDelta), style = LudoText.Mono, color = if (m.coinsDelta >= 0) Palette.EmeraldGreenDeep else Palette.VibrantRedDeep)
    }
}

@Composable
private fun SettingsDialog(
    prefs: Prefs,
    username: String?,
    online: Boolean,
    onSound: (Boolean) -> Unit,
    onVibration: (Boolean) -> Unit,
    onRegister: (String, String) -> Unit,
    onLogin: (String, String) -> Unit,
    onDismiss: () -> Unit,
) {
    var user by remember { mutableStateOf("") }
    var pass by remember { mutableStateOf("") }
    var loginMode by remember { mutableStateOf(false) }
    AlertDialog(
        onDismissRequest = onDismiss,
        title = { Text("Settings", style = LudoText.HeadlineMd) },
        text = {
            Column(Modifier.verticalScroll(rememberScrollState())) {
                Row(verticalAlignment = Alignment.CenterVertically) {
                    Icon(Icons.AutoMirrored.Filled.VolumeUp, null, tint = Palette.RoyalBlue)
                    Spacer(Modifier.width(8.dp))
                    Text("Sounds", style = LudoText.TitleMd, modifier = Modifier.weight(1f))
                    Switch(prefs.sound, onSound)
                }
                Row(verticalAlignment = Alignment.CenterVertically) {
                    Icon(Icons.Filled.Vibration, null, tint = Palette.RoyalBlue)
                    Spacer(Modifier.width(8.dp))
                    Text("Vibration", style = LudoText.TitleMd, modifier = Modifier.weight(1f))
                    Switch(prefs.vibration, onVibration)
                }
                Spacer(Modifier.height(16.dp))
                Text("Account", style = LudoText.TitleMd, color = Palette.DeepNavy)
                when {
                    !online -> Text("Go online to save your account.", style = LudoText.LabelSm, color = Palette.Outline)
                    username != null && !loginMode -> {
                        Text("Signed in as $username", style = LudoText.Body, color = Palette.OnSurfaceVariant)
                        TextButton(onClick = { loginMode = true }) { Text("Use another account") }
                    }
                    else -> {
                        Text(
                            if (loginMode) "Sign in with your username to load your progress."
                            else "You're playing as a guest. Pick a username and password to keep your progress on another phone.",
                            style = LudoText.LabelSm,
                            color = Palette.Outline,
                        )
                        OutlinedTextField(user, { user = it.trim() }, label = { Text("Username") }, singleLine = true)
                        OutlinedTextField(
                            pass, { pass = it }, label = { Text("Password") }, singleLine = true,
                            visualTransformation = PasswordVisualTransformation(),
                            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password),
                        )
                        Row {
                            TextButton(
                                enabled = user.length >= 3 && pass.length >= 6,
                                onClick = { if (loginMode) onLogin(user, pass) else onRegister(user, pass); onDismiss() },
                            ) {
                                Icon(Icons.AutoMirrored.Filled.Login, null, modifier = Modifier.size(18.dp))
                                Spacer(Modifier.width(6.dp))
                                Text(if (loginMode) "Sign in" else "Save account")
                            }
                            TextButton(onClick = { loginMode = !loginMode }) {
                                Text(if (loginMode) "Create instead" else "I have an account")
                            }
                        }
                    }
                }
            }
        },
        confirmButton = { TextButton(onClick = onDismiss) { Text("Done") } },
    )
}
