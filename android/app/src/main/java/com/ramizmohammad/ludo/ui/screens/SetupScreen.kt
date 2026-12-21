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
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Bolt
import androidx.compose.material.icons.filled.Casino
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.PlayCircle
import androidx.compose.material.icons.filled.RadioButtonUnchecked
import androidx.compose.material.icons.filled.WorkspacePremium
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.SnackbarHostState
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.navigation.NavHostController
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.engine.BotLevel
import com.ramizmohammad.ludo.engine.Mode
import com.ramizmohammad.ludo.game.MatchKind
import com.ramizmohammad.ludo.game.MatchSetup
import com.ramizmohammad.ludo.ui.components.Chip
import com.ramizmohammad.ludo.ui.components.CoinPill
import com.ramizmohammad.ludo.ui.components.SectionHeader
import com.ramizmohammad.ludo.ui.components.Tab
import com.ramizmohammad.ludo.ui.components.TopBar
import com.ramizmohammad.ludo.ui.components.YellowButton
import com.ramizmohammad.ludo.ui.components.formatNumber
import com.ramizmohammad.ludo.ui.nav.Routes
import com.ramizmohammad.ludo.ui.nav.TabScaffold
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import kotlinx.coroutines.launch

private val ENTRY_OPTIONS = listOf(0, 100, 500, 2_500, 10_000)

private fun shortCoins(n: Int) = when {
    n == 0 -> "Free"
    n >= 1000 && n % 1000 == 0 -> "${n / 1000}K"
    n >= 1000 -> "${n / 1000.0}K"
    else -> "$n"
}

/** "Configure Match": the Play tab. [kind] is online, quick, computer or local. */
@Composable
fun SetupScreen(graph: AppGraph, nav: NavHostController, kind: String) {
    val user by graph.repo.user.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    val scope = rememberCoroutineScope()

    var type by rememberSaveable {
        mutableStateOf(
            when (kind) {
                "computer" -> MatchKind.COMPUTER
                "local" -> MatchKind.PASS_AND_PLAY
                else -> MatchKind.ONLINE
            },
        )
    }
    var players by rememberSaveable { mutableIntStateOf(4) }
    var mode by rememberSaveable { mutableStateOf(if (kind == "quick") Mode.QUICK else Mode.CLASSIC) }
    var tokens by rememberSaveable { mutableIntStateOf(4) }
    var bot by rememberSaveable { mutableStateOf(BotLevel.MED) }
    var entry by rememberSaveable { mutableIntStateOf(if (kind == "quick") 100 else 0) }
    var starting by remember { mutableStateOf(false) }

    val coins = user?.coins ?: 0
    val online = type == MatchKind.ONLINE

    fun start() {
        val setup = MatchSetup(type, players, mode, tokens, bot, if (online) entry else 0)
        scope.launch {
            starting = true
            if (online) {
                graph.startQuickMatch(setup)
                    .onSuccess { nav.navigate(Routes.MATCHMAKING) }
                    .onFailure { snackbar.showSnackbar(it.message ?: "Couldn't find a table") }
            } else {
                graph.startLocal(setup)
                nav.navigate(Routes.GAME)
            }
            starting = false
        }
    }

    TabScaffold(Tab.PLAY, nav, snackbar) {
        Column(Modifier.fillMaxSize().statusBarsPadding()) {
            val back: (() -> Unit)? = if (nav.previousBackStackEntry != null) {
                { nav.popBackStack() }
            } else null
            TopBar("Configure Match", onBack = back) {
                CoinPill(coins, Modifier.padding(end = 8.dp))
            }
            Column(
                Modifier
                    .weight(1f)
                    .verticalScroll(rememberScrollState())
                    .padding(horizontal = 16.dp),
            ) {
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    Chip("Online", type == MatchKind.ONLINE, { type = MatchKind.ONLINE }, Modifier.weight(1f))
                    Chip("Computer", type == MatchKind.COMPUTER, { type = MatchKind.COMPUTER }, Modifier.weight(1f))
                    Chip("Pass & Play", type == MatchKind.PASS_AND_PLAY, { type = MatchKind.PASS_AND_PLAY }, Modifier.weight(1f))
                }

                SectionHeader("Number of Players", Modifier.padding(top = 12.dp))
                Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                    listOf(2 to "1 vs 1", 3 to "3-Way", 4 to "Full Table").forEach { (n, label) ->
                        OptionCard("${n}P", label, players == n, Modifier.weight(1f)) { players = n }
                    }
                }

                SectionHeader("Game Mode", Modifier.padding(top = 12.dp))
                ModeRow(Icons.Filled.Casino, "Classic Mode", "Traditional Ludo rules • All tokens home", mode == Mode.CLASSIC) { mode = Mode.CLASSIC }
                ModeRow(Icons.Filled.Bolt, "Quick Mode", "Only 1 token to finish • 5-min sprint", mode == Mode.QUICK) { mode = Mode.QUICK }
                ModeRow(Icons.Filled.WorkspacePremium, "Master Mode", "Capture once before any token can enter home", mode == Mode.MASTER) { mode = Mode.MASTER }

                Row(Modifier.padding(top = 12.dp), horizontalArrangement = Arrangement.spacedBy(16.dp)) {
                    Column(Modifier.weight(1f)) {
                        Text("Tokens", style = LudoText.TitleMd, color = Palette.DeepNavy)
                        Spacer(Modifier.height(8.dp))
                        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                            listOf(2, 4).forEach { t -> Chip("$t", tokens == t, { tokens = t }, Modifier.weight(1f)) }
                        }
                    }
                    if (type == MatchKind.COMPUTER) {
                        Column(Modifier.weight(1.5f)) {
                            Text("Bot Level", style = LudoText.TitleMd, color = Palette.DeepNavy)
                            Spacer(Modifier.height(8.dp))
                            Row(horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                                listOf(BotLevel.EASY to "Easy", BotLevel.MED to "Med", BotLevel.PRO to "Pro").forEach { (lvl, label) ->
                                    Chip(label, bot == lvl, { bot = lvl }, Modifier.weight(1f))
                                }
                            }
                        }
                    }
                }

                if (online) {
                    Row(Modifier.padding(top = 16.dp), verticalAlignment = Alignment.CenterVertically) {
                        Text("Entry Coins", style = LudoText.TitleMd, color = Palette.DeepNavy, modifier = Modifier.weight(1f))
                        Text("Prize Pool: ${formatNumber(entry * players)} Coins", style = LudoText.LabelSm, color = Palette.Primary)
                    }
                    Spacer(Modifier.height(8.dp))
                    Row(horizontalArrangement = Arrangement.spacedBy(6.dp)) {
                        ENTRY_OPTIONS.forEach { e ->
                            Chip(shortCoins(e), entry == e, { entry = e }, Modifier.weight(1f))
                        }
                    }
                    if (entry > coins) {
                        Text(
                            "You need ${formatNumber(entry - coins)} more coins for this table.",
                            style = LudoText.LabelSm,
                            color = Palette.VibrantRedDeep,
                            modifier = Modifier.padding(top = 6.dp),
                        )
                    }
                    Text(
                        "Empty seats are filled by computer players if nobody joins within a few seconds.",
                        style = LudoText.LabelSm,
                        color = Palette.Outline,
                        modifier = Modifier.padding(top = 8.dp),
                    )
                } else {
                    Text(
                        if (type == MatchKind.COMPUTER) "Practice match: no coins at stake." else "Pass the phone around: everyone plays on this device.",
                        style = LudoText.LabelSm,
                        color = Palette.Outline,
                        modifier = Modifier.padding(top = 16.dp),
                    )
                }
                Spacer(Modifier.height(16.dp))
            }
            Box(Modifier.padding(16.dp)) {
                if (starting) {
                    CircularProgressIndicator(Modifier.align(Alignment.Center))
                } else {
                    YellowButton(
                        if (online && entry > 0) "Start Match • ${formatNumber(entry)} Coins" else "Start Match",
                        icon = Icons.Filled.PlayCircle,
                        enabled = !online || entry <= coins,
                        modifier = Modifier.fillMaxWidth(),
                        onClick = { start() },
                    )
                }
            }
        }
    }
}

@Composable
private fun OptionCard(title: String, subtitle: String, selected: Boolean, modifier: Modifier = Modifier, onClick: () -> Unit) {
    Column(
        modifier
            .clip(Radius.Lg)
            .background(if (selected) Palette.RoyalBlueTint else Color.White)
            .border(2.dp, if (selected) Palette.RoyalBlue else Palette.OutlineVariant, Radius.Lg)
            .clickable(onClick = onClick)
            .padding(vertical = 14.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
    ) {
        Text(title, style = LudoText.HeadlineMd, color = if (selected) Palette.RoyalBlue else Palette.DeepNavy)
        Text(subtitle, style = LudoText.LabelSm, color = Palette.Outline)
    }
}

@Composable
private fun ModeRow(icon: ImageVector, title: String, subtitle: String, selected: Boolean, onClick: () -> Unit) {
    Row(
        Modifier
            .fillMaxWidth()
            .padding(bottom = 8.dp)
            .clip(Radius.Lg)
            .background(if (selected) Palette.RoyalBlueTint else Color.White)
            .border(2.dp, if (selected) Palette.RoyalBlue else Palette.OutlineVariant, Radius.Lg)
            .clickable(onClick = onClick)
            .padding(12.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Icon(icon, null, tint = if (selected) Palette.RoyalBlue else Palette.Outline, modifier = Modifier.size(28.dp))
        Spacer(Modifier.width(12.dp))
        Column(Modifier.weight(1f)) {
            Text(title, style = LudoText.TitleMd, color = Palette.DeepNavy)
            Text(subtitle, style = LudoText.LabelSm, color = Palette.Outline)
        }
        Icon(
            if (selected) Icons.Filled.CheckCircle else Icons.Filled.RadioButtonUnchecked,
            null,
            tint = if (selected) Palette.RoyalBlue else Palette.OutlineVariant,
        )
    }
}
