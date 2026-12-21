package com.ramizmohammad.ludo.ui.screens

import androidx.activity.compose.BackHandler
import androidx.compose.animation.core.RepeatMode
import androidx.compose.animation.core.animateFloat
import androidx.compose.animation.core.infiniteRepeatable
import androidx.compose.animation.core.rememberInfiniteTransition
import androidx.compose.animation.core.tween
import androidx.compose.foundation.background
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
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Close
import androidx.compose.material.icons.filled.SmartToy
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.rotate
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.navigation.NavHostController
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.ui.components.Avatar
import com.ramizmohammad.ludo.ui.components.DieFace
import com.ramizmohammad.ludo.ui.components.GhostButton
import com.ramizmohammad.ludo.ui.components.formatNumber
import com.ramizmohammad.ludo.ui.nav.Routes
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius

/** Waiting for a public table to fill. */
@Composable
fun MatchmakingScreen(graph: AppGraph, nav: NavHostController) {
    val match = graph.online
    if (match == null) {
        LaunchedEffect(Unit) { nav.popBackStack() }
        return
    }
    val room by match.room.collectAsStateWithLifecycle()
    val closed by match.closed.collectAsStateWithLifecycle()

    fun cancel() {
        graph.endMatch()
        nav.popBackStack()
    }
    BackHandler { cancel() }

    LaunchedEffect(room.status) {
        if (room.status == "playing") {
            nav.navigate(Routes.GAME) { popUpTo(Routes.MATCHMAKING) { inclusive = true } }
        }
    }
    LaunchedEffect(closed) { if (closed != null) cancel() }

    val spin = rememberInfiniteTransition(label = "spin")
    val angle by spin.animateFloat(0f, 360f, infiniteRepeatable(tween(1600), RepeatMode.Restart), label = "angle")

    Box(
        Modifier
            .fillMaxSize()
            .background(Brush.verticalGradient(listOf(Palette.DeepNavy, Palette.RoyalBlueDeep, Palette.DeepNavy)))
            .systemBarsPadding()
            .padding(24.dp),
    ) {
        Column(Modifier.align(Alignment.Center), horizontalAlignment = Alignment.CenterHorizontally) {
            Box(Modifier.size(96.dp).rotate(angle).clip(Radius.Lg).background(Color.White).padding(16.dp)) {
                DieFace(6, Modifier.fillMaxSize())
            }
            Spacer(Modifier.height(24.dp))
            Text("Finding players…", style = LudoText.DisplayMobile, color = Color.White)
            Text(
                "${room.seats.size} of ${room.settings.maxPlayers} seated" +
                    if (room.settings.entryCoins > 0) " • Pot ${formatNumber(room.pot)}" else "",
                style = LudoText.TitleMd,
                color = Palette.SunshineYellow,
            )
            Spacer(Modifier.height(24.dp))
            Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                repeat(room.settings.maxPlayers) { i ->
                    val seat = room.seats.getOrNull(i)
                    if (seat != null) {
                        Avatar(seat.name, seat.avatarColor, size = 56.dp, ring = Color.White)
                    } else {
                        Box(
                            Modifier.size(56.dp).clip(CircleShape).background(Color.White.copy(alpha = 0.15f)),
                            contentAlignment = Alignment.Center,
                        ) { Icon(Icons.Filled.SmartToy, null, tint = Color.White.copy(alpha = 0.5f)) }
                    }
                }
            }
            Spacer(Modifier.height(16.dp))
            Text(
                "Computer players take any empty seats if nobody joins soon.",
                style = LudoText.Body,
                color = Color.White.copy(alpha = 0.8f),
                textAlign = TextAlign.Center,
            )
        }
        GhostButton(
            "Cancel",
            icon = Icons.Filled.Close,
            onClick = { cancel() },
            modifier = Modifier.align(Alignment.BottomCenter).fillMaxWidth(),
        )
    }
}
