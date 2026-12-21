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
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.EmojiEvents
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.navigation.NavHostController
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.data.LeaderEntryDto
import com.ramizmohammad.ludo.data.LeaderboardDto
import com.ramizmohammad.ludo.ui.components.Avatar
import com.ramizmohammad.ludo.ui.components.Chip
import com.ramizmohammad.ludo.ui.components.EmptyState
import com.ramizmohammad.ludo.ui.components.Tab
import com.ramizmohammad.ludo.ui.components.formatNumber
import com.ramizmohammad.ludo.ui.nav.TabScaffold
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch

class LeaderboardViewModel(private val graph: AppGraph) : ViewModel() {
    private val _board = MutableStateFlow<LeaderboardDto?>(null)
    val board = _board.asStateFlow()
    val scope = MutableStateFlow("global")
    val period = MutableStateFlow("weekly")
    private val _loaded = MutableStateFlow(false)
    val loaded = _loaded.asStateFlow()

    init { load() }

    fun select(scope: String = this.scope.value, period: String = this.period.value) {
        this.scope.value = scope
        this.period.value = period
        load()
    }

    private fun load() = viewModelScope.launch {
        _loaded.value = false
        graph.repo.call { leaderboard(scope.value, period.value) }
            .onSuccess { _board.value = it }
            .onFailure { _board.value = null }
        _loaded.value = true
    }
}

@Composable
fun LeaderboardScreen(graph: AppGraph, nav: NavHostController) {
    val vm: LeaderboardViewModel = viewModel { LeaderboardViewModel(graph) }
    val board by vm.board.collectAsStateWithLifecycle()
    val scope by vm.scope.collectAsStateWithLifecycle()
    val period by vm.period.collectAsStateWithLifecycle()
    val loaded by vm.loaded.collectAsStateWithLifecycle()

    TabScaffold(Tab.RANKS, nav) {
        Column(Modifier.fillMaxSize().statusBarsPadding()) {
            Column(Modifier.padding(horizontal = 16.dp)) {
                Row(Modifier.fillMaxWidth().padding(vertical = 12.dp), verticalAlignment = Alignment.CenterVertically) {
                    Text("Leaderboard", style = LudoText.HeadlineLg, color = Palette.DeepNavy, modifier = Modifier.weight(1f))
                }
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    Chip("Global", scope == "global", { vm.select(scope = "global") }, Modifier.weight(1f))
                    Chip("Friends", scope == "friends", { vm.select(scope = "friends") }, Modifier.weight(1f))
                }
                Spacer(Modifier.height(8.dp))
                Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                    Chip("Weekly", period == "weekly", { vm.select(period = "weekly") }, Modifier.weight(1f))
                    Chip("Monthly", period == "monthly", { vm.select(period = "monthly") }, Modifier.weight(1f))
                    Chip("All Time", period == "all", { vm.select(period = "all") }, Modifier.weight(1f))
                }
            }
            val b = board
            val entries = b?.entries.orEmpty()
            LazyColumn(
                Modifier.weight(1f).fillMaxWidth(),
                contentPadding = androidx.compose.foundation.layout.PaddingValues(16.dp),
                verticalArrangement = Arrangement.spacedBy(8.dp),
            ) {
                if (entries.isEmpty()) {
                    item {
                        EmptyState(
                            when {
                                !loaded -> "Loading…"
                                b == null -> "Can't reach the server right now."
                                else -> "No ranked matches yet for this period. Win online matches to earn points."
                            },
                        )
                    }
                } else {
                    item { Podium(entries.take(3), graph.repo.myId) }
                    items(entries.drop(3)) { e -> RankRow(e, e.userId == graph.repo.myId) }
                }
            }
            val me = b?.me
            if (me != null) {
                Box(Modifier.padding(horizontal = 16.dp, vertical = 8.dp)) { RankRow(me, true) }
            }
        }
    }
}

@Composable
private fun Podium(top: List<LeaderEntryDto>, myId: Int?) {
    Row(
        Modifier
            .fillMaxWidth()
            .clip(Radius.Xl)
            .background(Brush.verticalGradient(listOf(Palette.RoyalBlue, Palette.RoyalBlueDeep)))
            .padding(16.dp),
        horizontalArrangement = Arrangement.SpaceEvenly,
        verticalAlignment = Alignment.Bottom,
    ) {
        val order = listOfNotNull(top.getOrNull(1), top.getOrNull(0), top.getOrNull(2))
        order.forEach { e ->
            val first = e.rank == 1
            PodiumSpot(e, if (first) 72.dp else 56.dp, if (first) 64.dp else if (e.rank == 2) 44.dp else 32.dp, e.userId == myId)
        }
    }
}

@Composable
private fun PodiumSpot(e: LeaderEntryDto, avatar: Dp, block: Dp, me: Boolean) {
    Column(horizontalAlignment = Alignment.CenterHorizontally, modifier = Modifier.width(96.dp)) {
        if (e.rank == 1) Icon(Icons.Filled.EmojiEvents, null, tint = Palette.SunshineYellow, modifier = Modifier.size(28.dp))
        Avatar(e.name, e.avatarColor, size = avatar, ring = if (e.rank == 1) Palette.SunshineYellow else Color.White)
        Text(if (me) "${e.name} (You)" else e.name, style = LudoText.LabelLg, color = Color.White, maxLines = 1, overflow = TextOverflow.Ellipsis)
        Text("${formatNumber(e.points)} pts", style = LudoText.LabelSm, color = Palette.SunshineYellow)
        Spacer(Modifier.height(6.dp))
        Box(
            Modifier.fillMaxWidth().height(block).clip(Radius.Default).background(Color.White.copy(alpha = 0.2f)),
            contentAlignment = Alignment.Center,
        ) { Text("#${e.rank}", style = LudoText.HeadlineMd, color = Color.White) }
    }
}

@Composable
private fun RankRow(e: LeaderEntryDto, me: Boolean) {
    Row(
        Modifier
            .fillMaxWidth()
            .clip(Radius.Lg)
            .background(if (me) Palette.RoyalBlueTint else Color.White)
            .border(if (me) 2.dp else 1.dp, if (me) Palette.RoyalBlue else Palette.OutlineVariant.copy(alpha = 0.6f), Radius.Lg)
            .padding(12.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Text("${e.rank}", style = LudoText.HeadlineMd, color = Palette.Outline, modifier = Modifier.width(40.dp))
        Avatar(e.name, e.avatarColor, size = 40.dp)
        Spacer(Modifier.width(12.dp))
        Column(Modifier.weight(1f)) {
            Text(if (me) "${e.name} (You)" else e.name, style = LudoText.TitleMd, color = Palette.DeepNavy, maxLines = 1, overflow = TextOverflow.Ellipsis)
            Text("${e.wins} Wins • ${e.winRate}% Rate", style = LudoText.LabelSm, color = Palette.Outline)
        }
        Text(formatNumber(e.points), style = LudoText.Mono, color = Palette.RoyalBlue)
    }
}
