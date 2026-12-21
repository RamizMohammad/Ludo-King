package com.ramizmohammad.ludo.ui.screens

import androidx.compose.animation.core.Animatable
import androidx.compose.animation.core.CubicBezierEasing
import androidx.compose.animation.core.tween
import androidx.compose.foundation.Canvas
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
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Autorenew
import androidx.compose.material.icons.filled.Casino
import androidx.compose.material.icons.filled.CheckCircle
import androidx.compose.material.icons.filled.Circle
import androidx.compose.material.icons.filled.GridView
import androidx.compose.material.icons.filled.WorkspacePremium
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Icon
import androidx.compose.material3.Scaffold
import androidx.compose.material3.SnackbarHost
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
import androidx.compose.ui.draw.rotate
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.navigation.NavHostController
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.data.DailyDto
import com.ramizmohammad.ludo.data.SpinDto
import com.ramizmohammad.ludo.data.StoreItemDto
import com.ramizmohammad.ludo.ui.components.CoinPill
import com.ramizmohammad.ludo.ui.components.EmptyState
import com.ramizmohammad.ludo.ui.components.GreenButton
import com.ramizmohammad.ludo.ui.components.LudoCard
import com.ramizmohammad.ludo.ui.components.SectionHeader
import com.ramizmohammad.ludo.ui.components.TactileButton
import com.ramizmohammad.ludo.ui.components.TopBar
import com.ramizmohammad.ludo.ui.components.YellowButton
import com.ramizmohammad.ludo.ui.components.formatNumber
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import kotlin.math.cos
import kotlin.math.sin

class StoreViewModel(private val graph: AppGraph) : ViewModel() {
    private val _items = MutableStateFlow<List<StoreItemDto>>(emptyList())
    val items = _items.asStateFlow()
    private val _daily = MutableStateFlow<DailyDto?>(null)
    val daily = _daily.asStateFlow()
    private val _spin = MutableStateFlow<SpinDto?>(null)
    val spin = _spin.asStateFlow()
    val messages = MutableSharedFlow<String>(extraBufferCapacity = 4)

    init { viewModelScope.launch { refresh() } }

    suspend fun refresh() {
        graph.repo.call { storeItems() }.onSuccess { _items.value = it }
        graph.repo.call { this.home() }.onSuccess { _daily.value = it.daily; graph.repo.setUser(it.user) }
    }

    fun buy(item: StoreItemDto) = viewModelScope.launch {
        graph.repo.call { this.buy(item.id) }
            .onSuccess { graph.repo.setUser(it); messages.tryEmit("${item.name} unlocked!"); refresh() }
            .onFailure { messages.tryEmit(it.message ?: "Couldn't buy") }
    }

    fun equip(item: StoreItemDto) = viewModelScope.launch {
        graph.repo.call { this.equip(item.id) }
            .onSuccess { graph.repo.setUser(it); refresh() }
            .onFailure { messages.tryEmit(it.message ?: "Couldn't equip") }
    }

    fun claimDaily() = viewModelScope.launch {
        graph.repo.call { this.claimDaily() }
            .onSuccess { graph.repo.setCoins(it.coins); messages.tryEmit("+${it.amount} coins!"); refresh() }
            .onFailure { messages.tryEmit(it.message ?: "Couldn't claim") }
    }

    fun spinWheel() = viewModelScope.launch {
        graph.repo.call { this.spin() }
            .onSuccess { _spin.value = it }
            .onFailure { messages.tryEmit(it.message ?: "No spin available") }
    }

    fun spinShown() {
        _spin.value?.let { graph.repo.setCoins(it.coins) }
        _spin.value = null
        viewModelScope.launch { refresh() }
    }
}

private val SPIN_COLORS = listOf(Palette.VibrantRed, Palette.EmeraldGreen, Palette.SunshineYellow, Palette.RoyalBlue, Palette.Tertiary, Palette.RoyalBlueDeep)
private val SPIN_DEFAULT = listOf(100, 250, 500, 1000, 2500, 5000)

@Composable
fun StoreScreen(graph: AppGraph, nav: NavHostController) {
    val vm: StoreViewModel = viewModel { StoreViewModel(graph) }
    val user by graph.repo.user.collectAsStateWithLifecycle()
    val items by vm.items.collectAsStateWithLifecycle()
    val daily by vm.daily.collectAsStateWithLifecycle()
    val spin by vm.spin.collectAsStateWithLifecycle()
    val snackbar = remember { SnackbarHostState() }
    var confirm by remember { mutableStateOf<StoreItemDto?>(null) }
    LaunchedEffect(Unit) { vm.messages.collect { snackbar.showSnackbar(it) } }

    Scaffold(containerColor = Palette.AppBg, snackbarHost = { SnackbarHost(snackbar) }) { padding ->
        Column(
            Modifier
                .fillMaxSize()
                .padding(padding)
                .statusBarsPadding()
                .navigationBarsPadding(),
        ) {
            TopBar("Rewards & Store", onBack = { nav.popBackStack() }) {
                CoinPill(user?.coins ?: 0, Modifier.padding(end = 8.dp))
            }
            Column(
                Modifier
                    .weight(1f)
                    .verticalScroll(rememberScrollState())
                    .padding(horizontal = 16.dp),
            ) {
                val d = daily
                if (user == null) {
                    EmptyState("Connect to the internet to collect rewards and visit the store.")
                }
                if (d != null) {
                    LudoCard(Modifier.fillMaxWidth()) {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            Text("Daily Login Streak", style = LudoText.TitleLg, color = Palette.DeepNavy, modifier = Modifier.weight(1f))
                            Text(
                                if (d.claimable) "Day ${d.day} Ready" else "Back tomorrow",
                                style = LudoText.LabelSm,
                                color = Palette.EmeraldGreenDeep,
                            )
                        }
                        Spacer(Modifier.height(12.dp))
                        Row(horizontalArrangement = Arrangement.spacedBy(4.dp)) {
                            d.schedule.forEachIndexed { i, amount ->
                                val day = i + 1
                                val current = day == minOf(d.day, d.schedule.size)
                                val done = day < d.day || (current && !d.claimable)
                                Column(
                                    Modifier
                                        .weight(1f)
                                        .clip(Radius.Default)
                                        .background(
                                            when {
                                                done -> Palette.EmeraldGreenTint
                                                current -> Palette.SunshineYellow
                                                else -> Palette.Surface
                                            },
                                        )
                                        .padding(vertical = 8.dp),
                                    horizontalAlignment = Alignment.CenterHorizontally,
                                ) {
                                    Text("D$day", style = LudoText.LabelSm, color = Palette.DeepNavy)
                                    if (done) Icon(Icons.Filled.CheckCircle, null, tint = Palette.EmeraldGreenDeep, modifier = Modifier.size(16.dp))
                                    else Text(shortAmount(amount), style = LudoText.LabelSm, color = Palette.DeepNavy)
                                }
                            }
                        }
                        Spacer(Modifier.height(12.dp))
                        GreenButton(
                            if (d.claimable) "Claim +${formatNumber(d.amount)}" else "Claimed today",
                            { vm.claimDaily() },
                            Modifier.fillMaxWidth(),
                            enabled = d.claimable,
                            height = 48.dp,
                        )
                    }
                    Spacer(Modifier.height(12.dp))
                    LudoCard(Modifier.fillMaxWidth()) {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            Icon(Icons.Filled.Autorenew, null, tint = Palette.Primary, modifier = Modifier.size(32.dp))
                            Spacer(Modifier.width(12.dp))
                            Column(Modifier.weight(1f)) {
                                Text("Lucky Spin Wheel", style = LudoText.TitleLg, color = Palette.DeepNavy)
                                Text(
                                    if (d.spinAvailable) "1 Free Spin Available!" else "Your free spin is back tomorrow",
                                    style = LudoText.LabelSm,
                                    color = Palette.Outline,
                                )
                            }
                            YellowButton("Spin", { vm.spinWheel() }, Modifier.width(96.dp), enabled = d.spinAvailable, height = 48.dp)
                        }
                    }
                }

                SectionHeader("Cosmetic Shop", Modifier.padding(top = 12.dp))
                Text(
                    "Buy looks with coins you win in matches. There are no real-money purchases.",
                    style = LudoText.LabelSm,
                    color = Palette.Outline,
                    modifier = Modifier.padding(bottom = 8.dp),
                )
                items.filter { it.price > 0 || it.equipped || it.owned }.chunked(2).forEach { row ->
                    Row(Modifier.padding(bottom = 12.dp), horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                        row.forEach { item ->
                            ShopTile(
                                item,
                                coins = user?.coins ?: 0,
                                onBuy = { confirm = item },
                                onEquip = { vm.equip(item) },
                                modifier = Modifier.weight(1f),
                            )
                        }
                        if (row.size == 1) Spacer(Modifier.weight(1f))
                    }
                }
                Spacer(Modifier.height(24.dp))
            }
        }
    }

    confirm?.let { item ->
        AlertDialog(
            onDismissRequest = { confirm = null },
            title = { Text("Buy ${item.name}?", style = LudoText.HeadlineMd) },
            text = { Text("This uses ${formatNumber(item.price)} of your in-game coins.", style = LudoText.Body) },
            confirmButton = { TextButton(onClick = { vm.buy(item); confirm = null }) { Text("Buy") } },
            dismissButton = { TextButton(onClick = { confirm = null }) { Text("Cancel") } },
        )
    }

    spin?.let { result -> SpinDialog(result) { vm.spinShown() } }
}

private fun shortAmount(n: Int) = if (n >= 1000) "${n / 1000}K" else "$n"

private fun slotIcon(slot: String): ImageVector = when (slot) {
    "dice" -> Icons.Filled.Casino
    "tokens" -> Icons.Filled.Circle
    "board" -> Icons.Filled.GridView
    else -> Icons.Filled.WorkspacePremium
}

private fun slotColor(slot: String): Color = when (slot) {
    "dice" -> Palette.RoyalBlue
    "tokens" -> Palette.VibrantRed
    "board" -> Palette.SunshineYellowDeep
    else -> Palette.EmeraldGreen
}

@Composable
private fun ShopTile(item: StoreItemDto, coins: Int, onBuy: () -> Unit, onEquip: () -> Unit, modifier: Modifier = Modifier) {
    val color = slotColor(item.slot)
    LudoCard(modifier, padding = 12.dp) {
        Text(item.slot.replaceFirstChar { it.uppercase() }, style = LudoText.LabelSm, color = color)
        Box(
            Modifier
                .fillMaxWidth()
                .padding(vertical = 8.dp)
                .height(72.dp)
                .clip(Radius.Md)
                .background(color.copy(alpha = 0.12f)),
            contentAlignment = Alignment.Center,
        ) { Icon(slotIcon(item.slot), null, tint = color, modifier = Modifier.size(40.dp)) }
        Text(item.name, style = LudoText.TitleMd, color = Palette.DeepNavy, maxLines = 1, overflow = TextOverflow.Ellipsis)
        Text(item.description, style = LudoText.LabelSm, color = Palette.Outline, maxLines = 1, overflow = TextOverflow.Ellipsis)
        Spacer(Modifier.height(8.dp))
        when {
            item.equipped -> Text(
                "Equipped",
                style = LudoText.LabelLg,
                color = Palette.EmeraldGreenDeep,
                textAlign = TextAlign.Center,
                modifier = Modifier
                    .fillMaxWidth()
                    .clip(Radius.Md)
                    .border(2.dp, Palette.EmeraldGreen, Radius.Md)
                    .padding(vertical = 8.dp),
            )
            item.owned -> TactileButton("Equip", onEquip, Modifier.fillMaxWidth(), height = 40.dp)
            else -> YellowButton("${formatNumber(item.price)} Coins", onBuy, Modifier.fillMaxWidth(), enabled = coins >= item.price, height = 40.dp)
        }
    }
}

@Composable
private fun SpinDialog(result: SpinDto, onDone: () -> Unit) {
    val prizes = result.prizes.ifEmpty { SPIN_DEFAULT }
    val turn = remember { Animatable(0f) }
    var finished by remember { mutableStateOf(false) }
    val segment = 360f / prizes.size
    LaunchedEffect(result) {
        // Stop with the winning segment under the pointer at the top.
        val target = 360f * 5 + (360f - (result.index * segment + segment / 2))
        turn.animateTo(target, tween(2600, easing = CubicBezierEasing(0.1f, 0.8f, 0.2f, 1f)))
        finished = true
    }
    AlertDialog(
        onDismissRequest = { if (finished) onDone() },
        title = { Text(if (finished) "You won ${formatNumber(result.amount)} coins!" else "Spinning…", style = LudoText.HeadlineMd) },
        text = {
            Box(Modifier.fillMaxWidth(), contentAlignment = Alignment.TopCenter) {
                Canvas(Modifier.size(220.dp).rotate(turn.value)) {
                    val r = size.minDimension / 2
                    prizes.forEachIndexed { i, _ ->
                        drawArc(
                            SPIN_COLORS[i % SPIN_COLORS.size],
                            startAngle = -90f + i * segment,
                            sweepAngle = segment,
                            useCenter = true,
                            topLeft = Offset.Zero,
                            size = Size(size.width, size.height),
                        )
                    }
                    prizes.forEachIndexed { i, _ ->
                        val mid = Math.toRadians((-90f + i * segment + segment / 2).toDouble())
                        drawCircle(Color.White, r * 0.08f, Offset(center.x + (r * 0.7f * cos(mid)).toFloat(), center.y + (r * 0.7f * sin(mid)).toFloat()))
                    }
                    drawCircle(Color.White, r * 0.18f, center)
                }
                Canvas(Modifier.size(24.dp)) {
                    drawPath(Path().apply { moveTo(0f, 0f); lineTo(size.width, 0f); lineTo(size.width / 2, size.height); close() }, Palette.DeepNavy)
                }
            }
        },
        confirmButton = { if (finished) TextButton(onClick = onDone) { Text("Collect") } },
    )
}
