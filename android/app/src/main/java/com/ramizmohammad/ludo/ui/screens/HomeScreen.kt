package com.ramizmohammad.ludo.ui.screens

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
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.filled.Bolt
import androidx.compose.material.icons.filled.CloudOff
import androidx.compose.material.icons.filled.Group
import androidx.compose.material.icons.filled.LocalFireDepartment
import androidx.compose.material.icons.filled.MilitaryTech
import androidx.compose.material.icons.filled.Notifications
import androidx.compose.material.icons.filled.PlayArrow
import androidx.compose.material.icons.filled.Public
import androidx.compose.material.icons.filled.Redeem
import androidx.compose.material.icons.filled.Settings
import androidx.compose.material.icons.filled.Smartphone
import androidx.compose.material.icons.filled.SmartToy
import androidx.compose.material.icons.filled.TaskAlt
import androidx.compose.material.icons.filled.VpnKey
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.navigation.NavHostController
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.data.HomeDto
import com.ramizmohammad.ludo.data.InviteDto
import com.ramizmohammad.ludo.engine.Mode
import com.ramizmohammad.ludo.game.MatchKind
import com.ramizmohammad.ludo.game.MatchSetup
import com.ramizmohammad.ludo.ui.components.Avatar
import com.ramizmohammad.ludo.ui.components.Badge
import com.ramizmohammad.ludo.ui.components.CoinPill
import com.ramizmohammad.ludo.ui.components.GreenButton
import com.ramizmohammad.ludo.ui.components.IconTile
import com.ramizmohammad.ludo.ui.components.LudoCard
import com.ramizmohammad.ludo.ui.components.ProgressBar
import com.ramizmohammad.ludo.ui.components.SectionHeader
import com.ramizmohammad.ludo.ui.components.Tab
import com.ramizmohammad.ludo.ui.components.YellowButton
import com.ramizmohammad.ludo.ui.components.formatNumber
import com.ramizmohammad.ludo.ui.nav.Routes
import com.ramizmohammad.ludo.ui.nav.TabScaffold
import com.ramizmohammad.ludo.ui.nav.openTab
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch

class HomeViewModel(private val graph: AppGraph) : ViewModel() {
    private val _home = MutableStateFlow<HomeDto?>(null)
    val home = _home.asStateFlow()
    val messages = MutableSharedFlow<String>(extraBufferCapacity = 4)

    init {
        viewModelScope.launch {
            while (true) {
                refresh()
                delay(20_000) // picks up room invites from friends
            }
        }
    }

    suspend fun refresh() {
        if (graph.repo.user.value == null) graph.repo.signIn()
        graph.repo.call { this.home() }.onSuccess {
            _home.value = it
            graph.repo.setUser(it.user)
        }
    }

    fun claimDaily() = viewModelScope.launch {
        graph.repo.call { this.claimDaily() }
            .onSuccess { messages.tryEmit("+${it.amount} coins! Day ${it.day} reward claimed"); graph.repo.setCoins(it.coins); refresh() }
            .onFailure { messages.tryEmit(it.message ?: "Couldn't claim") }
    }

    fun claimQuest() = viewModelScope.launch {
        graph.repo.call { this.claimQuest() }
            .onSuccess { messages.tryEmit("+${it.amount} coins for finishing the quest"); graph.repo.setCoins(it.coins); refresh() }
            .onFailure { messages.tryEmit(it.message ?: "Couldn't claim") }
    }

    fun join(code: String, onJoined: () -> Unit) = viewModelScope.launch {
        graph.joinRoom(code)
            .onSuccess { onJoined() }
            .onFailure { messages.tryEmit(it.message ?: "Couldn't join") }
    }

    fun playNow(onOnline: () -> Unit, onOffline: () -> Unit) = viewModelScope.launch {
        val setup = MatchSetup(MatchKind.ONLINE, players = 4, mode = Mode.CLASSIC)
        graph.startQuickMatch(setup)
            .onSuccess { onOnline() }
            .onFailure {
                messages.tryEmit("${it.message} Starting a match against the computer instead.")
                graph.startLocal(MatchSetup(MatchKind.COMPUTER))
                onOffline()
            }
    }
}

private data class ModeTile(val title: String, val subtitle: String, val icon: ImageVector, val color: Color, val action: String)

private val modeTiles = listOf(
    ModeTile("Quick Play", "Fast 5m match", Icons.Filled.Bolt, Palette.SunshineYellow, "quick"),
    ModeTile("With Friends", "Invite squad", Icons.Filled.Group, Palette.EmeraldGreen, "friends"),
    ModeTile("Online 1v3", "Global tables", Icons.Filled.Public, Palette.RoyalBlue, "online"),
    ModeTile("Computer", "Practice bots", Icons.Filled.SmartToy, Palette.VibrantRed, "computer"),
    ModeTile("Pass & Play", "Local device", Icons.Filled.Smartphone, Palette.Tertiary, "local"),
    ModeTile("Private Room", "Enter code", Icons.Filled.VpnKey, Palette.DeepNavy, "friends"),
)

@Composable
fun HomeScreen(graph: AppGraph, nav: NavHostController) {
    val vm: HomeViewModel = viewModel { HomeViewModel(graph) }
    val home by vm.home.collectAsStateWithLifecycle()
    val user by graph.repo.user.collectAsStateWithLifecycle()
    val online by graph.repo.online.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    val scope = rememberCoroutineScope()
    LaunchedEffect(Unit) { vm.messages.collect { snackbar.showSnackbar(it) } }

    TabScaffold(Tab.HOME, nav, snackbar) {
        Column(
            Modifier
                .fillMaxSize()
                .verticalScroll(rememberScrollState())
                .statusBarsPadding()
                .padding(horizontal = 16.dp),
        ) {
            // Header: player, coins, invites, settings
            Row(Modifier.fillMaxWidth().padding(vertical = 12.dp), verticalAlignment = Alignment.CenterVertically) {
                Box {
                    Avatar(user?.displayName ?: "You", user?.avatarColor, size = 48.dp, ring = Palette.SunshineYellow)
                    Text(
                        "${user?.level ?: 1}",
                        style = LudoText.LabelSm,
                        color = Palette.OnSunshineYellow,
                        modifier = Modifier
                            .align(Alignment.BottomEnd)
                            .clip(CircleShape)
                            .background(Palette.SunshineYellow)
                            .padding(horizontal = 5.dp),
                    )
                }
                Spacer(Modifier.width(10.dp))
                Column(Modifier.weight(1f)) {
                    Text(user?.displayName ?: "Player", style = LudoText.TitleMd, color = Palette.DeepNavy, maxLines = 1, overflow = TextOverflow.Ellipsis)
                    val u = user
                    val frac = if (u != null && u.xpForNext > 0) u.xpInLevel.toFloat() / u.xpForNext else 0f
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        ProgressBar(frac, Modifier.width(80.dp), height = 6.dp)
                        Spacer(Modifier.width(6.dp))
                        Text("${(frac * 100).toInt()}% XP", style = LudoText.LabelSm, color = Palette.Outline)
                    }
                }
                CoinPill(user?.coins ?: 0, onClick = { nav.navigate(Routes.STORE) })
                Box {
                    IconButton(onClick = { nav.openTab(Tab.FRIENDS) }) {
                        Icon(Icons.Filled.Notifications, "Invites", tint = Palette.DeepNavy)
                    }
                    val count = home?.invites?.size ?: 0
                    if (count > 0) Badge("$count", Palette.VibrantRed, modifier = Modifier.align(Alignment.TopEnd))
                }
                IconButton(onClick = { nav.openTab(Tab.PROFILE) }) {
                    Icon(Icons.Filled.Settings, "Settings", tint = Palette.DeepNavy)
                }
            }

            if (!online) {
                LudoCard(Modifier.fillMaxWidth().padding(bottom = 12.dp), color = Palette.SurfaceLow) {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Icon(Icons.Filled.CloudOff, null, tint = Palette.Outline)
                        Spacer(Modifier.width(10.dp))
                        Text(
                            "Offline. You can still play the computer or pass-and-play.",
                            style = LudoText.Body,
                            color = Palette.OnSurfaceVariant,
                            modifier = Modifier.weight(1f),
                        )
                        TextButton(onClick = { scope.launch { vm.refresh() } }) { Text("Retry") }
                    }
                }
            }

            home?.invites?.forEach { invite -> InviteCard(invite) { vm.join(invite.code) { nav.navigate(Routes.FRIENDS) } } }

            // Hero card
            Box(
                Modifier
                    .fillMaxWidth()
                    .clip(Radius.Xl)
                    .background(Brush.linearGradient(listOf(Palette.RoyalBlue, Palette.RoyalBlueDeep)))
                    .padding(20.dp),
            ) {
                Column {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Icon(Icons.Filled.LocalFireDepartment, null, tint = Palette.SunshineYellow, modifier = Modifier.size(18.dp))
                        Spacer(Modifier.width(4.dp))
                        Text(
                            if (online) "${formatNumber(home?.onlineCount ?: 0)} ONLINE" else "OFFLINE",
                            style = LudoText.LabelSm,
                            color = Palette.SunshineYellow,
                        )
                    }
                    Spacer(Modifier.height(8.dp))
                    Text("Ready to Play?", style = LudoText.DisplayMobile, color = Color.White)
                    Text("Jump into a live 4-player match now.", style = LudoText.Body, color = Color.White.copy(alpha = 0.85f))
                    Spacer(Modifier.height(16.dp))
                    YellowButton(
                        "PLAY NOW",
                        icon = Icons.Filled.PlayArrow,
                        modifier = Modifier.fillMaxWidth(),
                        onClick = { vm.playNow({ nav.navigate(Routes.MATCHMAKING) }, { nav.navigate(Routes.GAME) }) },
                    )
                }
            }

            SectionHeader("Game Modes", Modifier.padding(top = 12.dp), trailing = "${modeTiles.size} Available")
            modeTiles.chunked(3).forEach { row ->
                Row(Modifier.fillMaxWidth().padding(bottom = 12.dp), horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                    row.forEach { tile ->
                        LudoCard(
                            Modifier.weight(1f),
                            padding = 12.dp,
                            onClick = {
                                when (tile.action) {
                                    "friends" -> nav.openTab(Tab.FRIENDS)
                                    else -> nav.navigate(Routes.play(tile.action))
                                }
                            },
                        ) {
                            IconTile(tile.icon, tile.color.copy(alpha = 0.15f), tile.color)
                            Spacer(Modifier.height(8.dp))
                            Text(tile.title, style = LudoText.LabelLg, color = Palette.DeepNavy, maxLines = 1, overflow = TextOverflow.Ellipsis)
                            Text(tile.subtitle, style = LudoText.LabelSm, color = Palette.Outline, maxLines = 1, overflow = TextOverflow.Ellipsis)
                        }
                    }
                }
            }

            val h = home
            if (h != null) {
                Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                    LudoCard(Modifier.weight(1f), onClick = { nav.navigate(Routes.STORE) }) {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            IconTile(Icons.Filled.Redeem, Palette.SunshineYellowTint, Palette.SunshineYellowDeep, size = 36.dp)
                            Spacer(Modifier.weight(1f))
                            Badge("Day ${h.daily.day}", Palette.SunshineYellow, Palette.OnSunshineYellow)
                        }
                        Spacer(Modifier.height(8.dp))
                        Text("Daily Reward", style = LudoText.TitleMd, color = Palette.DeepNavy)
                        Spacer(Modifier.height(8.dp))
                        GreenButton(
                            if (h.daily.claimable) "Claim +${h.daily.amount}" else "Claimed",
                            onClick = { vm.claimDaily() },
                            enabled = h.daily.claimable,
                            height = 44.dp,
                            modifier = Modifier.fillMaxWidth(),
                        )
                    }
                    LudoCard(Modifier.weight(1f)) {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            IconTile(Icons.Filled.TaskAlt, Palette.EmeraldGreenTint, Palette.EmeraldGreenDeep, size = 36.dp)
                            Spacer(Modifier.weight(1f))
                            Text("${h.quest.progress} / ${h.quest.target}", style = LudoText.Mono, color = Palette.DeepNavy)
                        }
                        Spacer(Modifier.height(8.dp))
                        Text("Daily Quest", style = LudoText.TitleMd, color = Palette.DeepNavy)
                        Text(h.quest.title, style = LudoText.LabelSm, color = Palette.Outline, maxLines = 2)
                        Spacer(Modifier.height(6.dp))
                        if (h.quest.claimable) {
                            GreenButton("Claim +${h.quest.reward}", onClick = { vm.claimQuest() }, height = 40.dp, modifier = Modifier.fillMaxWidth())
                        } else {
                            ProgressBar(h.quest.progress.toFloat() / h.quest.target, Modifier.fillMaxWidth(), color = Palette.EmeraldGreen)
                            if (h.quest.claimed) Text("Done for today", style = LudoText.LabelSm, color = Palette.EmeraldGreenDeep)
                        }
                    }
                }
                Spacer(Modifier.height(12.dp))
                LudoCard(Modifier.fillMaxWidth(), onClick = { nav.openTab(Tab.RANKS) }) {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Text(
                            h.weekly.rank?.let { "#$it" } ?: "–",
                            style = LudoText.HeadlineMd,
                            color = Palette.RoyalBlue,
                            modifier = Modifier.width(56.dp),
                        )
                        Column(Modifier.weight(1f)) {
                            Text("Weekly Leaderboard", style = LudoText.TitleMd, color = Palette.DeepNavy)
                            Text(
                                h.weekly.topPercent?.let { "Top $it% • ${formatNumber(h.weekly.points)} pts" } ?: "Play a match to get ranked",
                                style = LudoText.LabelSm,
                                color = Palette.Outline,
                            )
                        }
                        Icon(Icons.AutoMirrored.Filled.KeyboardArrowRight, null, tint = Palette.Outline)
                    }
                }
                val latest = h.user.achievements.lastOrNull()
                if (latest != null) {
                    Spacer(Modifier.height(12.dp))
                    LudoCard(Modifier.fillMaxWidth(), onClick = { nav.openTab(Tab.PROFILE) }) {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            IconTile(Icons.Filled.MilitaryTech, Palette.VibrantRedTint, Palette.VibrantRedDeep, size = 40.dp)
                            Spacer(Modifier.width(12.dp))
                            Column(Modifier.weight(1f)) {
                                Text("Achievements", style = LudoText.TitleMd, color = Palette.DeepNavy)
                                Text("${h.user.achievements.size} unlocked", style = LudoText.LabelSm, color = Palette.Outline)
                            }
                            Icon(Icons.AutoMirrored.Filled.KeyboardArrowRight, null, tint = Palette.Outline)
                        }
                    }
                }
            }
            Spacer(Modifier.height(24.dp))
        }
    }
}

@Composable
private fun InviteCard(invite: InviteDto, onJoin: () -> Unit) {
    LudoCard(
        Modifier
            .fillMaxWidth()
            .padding(bottom = 12.dp)
            .border(2.dp, Palette.EmeraldGreen, Radius.Lg),
    ) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            Column(Modifier.weight(1f)) {
                Text("${invite.fromName} invited you", style = LudoText.TitleMd, color = Palette.DeepNavy)
                Text(
                    "${invite.code} • ${invite.mode.replaceFirstChar { it.uppercase() }}" +
                        if (invite.entryCoins > 0) " • ${formatNumber(invite.entryCoins)} coins" else "",
                    style = LudoText.LabelSm,
                    color = Palette.Outline,
                )
            }
            GreenButton("Join", onClick = onJoin, height = 40.dp, modifier = Modifier.width(88.dp))
        }
    }
}
