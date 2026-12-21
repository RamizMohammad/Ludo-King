package com.ramizmohammad.ludo.ui.screens

import android.content.Intent
import androidx.activity.compose.BackHandler
import androidx.compose.animation.core.LinearEasing
import androidx.compose.animation.core.animateFloat
import androidx.compose.animation.core.infiniteRepeatable
import androidx.compose.animation.core.rememberInfiniteTransition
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
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.systemBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Bolt
import androidx.compose.material.icons.filled.EmojiEvents
import androidx.compose.material.icons.filled.Home
import androidx.compose.material.icons.filled.MonetizationOn
import androidx.compose.material.icons.filled.Replay
import androidx.compose.material.icons.filled.Share
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.navigation.NavHostController
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.R
import com.ramizmohammad.ludo.game.MatchKind
import com.ramizmohammad.ludo.game.ordinal
import com.ramizmohammad.ludo.ui.components.Avatar
import com.ramizmohammad.ludo.ui.components.GhostButton
import com.ramizmohammad.ludo.ui.components.YellowButton
import com.ramizmohammad.ludo.ui.components.formatSigned
import com.ramizmohammad.ludo.ui.nav.Routes
import com.ramizmohammad.ludo.ui.nav.goHome
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import com.ramizmohammad.ludo.ui.theme.label
import com.ramizmohammad.ludo.ui.theme.main
import kotlinx.coroutines.launch
import kotlin.random.Random

@Composable
fun WinnerScreen(graph: AppGraph, nav: NavHostController) {
    val controller by graph.match.collectAsStateWithLifecycle()
    val match = controller
    val ui = match?.state?.collectAsStateWithLifecycle()?.value
    val results = ui?.results
    val context = LocalContext.current
    val scope = rememberCoroutineScope()
    val appName = stringResource(R.string.app_name)

    if (match == null || results == null) {
        LaunchedEffect(Unit) { nav.goHome() }
        return
    }
    val online = match.setup.kind == MatchKind.ONLINE
    val me = results.firstOrNull { it.isYou }
    val won = me?.rank == 1
    val winner = results.first()

    fun home() {
        if (online) graph.clearFinished() else graph.endMatch()
        nav.goHome()
    }
    BackHandler { home() }

    Box(
        Modifier
            .fillMaxSize()
            .background(Brush.verticalGradient(listOf(Palette.DeepNavy, Palette.RoyalBlueDeep, Palette.DeepNavy))),
    ) {
        if (won || match.setup.kind == MatchKind.PASS_AND_PLAY) Confetti()
        Column(
            Modifier
                .fillMaxSize()
                .systemBarsPadding()
                .verticalScroll(rememberScrollState())
                .padding(16.dp),
            horizontalAlignment = Alignment.CenterHorizontally,
        ) {
            Text(
                if (me != null) "MATCH COMPLETE • ${ordinal(me.rank).uppercase()} PLACE" else "MATCH COMPLETE",
                style = LudoText.LabelSm,
                color = Palette.SunshineYellow,
                modifier = Modifier.padding(top = 16.dp),
            )
            Text(
                when {
                    match.setup.kind == MatchKind.PASS_AND_PLAY -> "${winner.name} Wins!"
                    won -> "VICTORY!"
                    else -> "Good Game!"
                },
                style = LudoText.DisplayLg,
                color = Color.White,
            )
            Spacer(Modifier.height(12.dp))
            Box(
                Modifier.size(120.dp).clip(Radius.Xl).background(Palette.SunshineYellow.copy(alpha = 0.2f)),
                contentAlignment = Alignment.Center,
            ) { Icon(Icons.Filled.EmojiEvents, null, tint = Palette.SunshineYellow, modifier = Modifier.size(84.dp)) }
            Spacer(Modifier.height(8.dp))
            Text(winner.name, style = LudoText.HeadlineLg, color = Color.White)
            Text("${winner.color.label} Champion", style = LudoText.TitleMd, color = winner.color.main)

            if (online && me != null) {
                Spacer(Modifier.height(16.dp))
                Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                    StatTile(Icons.Filled.MonetizationOn, "Coins Earned", formatSigned(me.coinsDelta), Palette.SunshineYellow, Modifier.weight(1f))
                    StatTile(Icons.Filled.Bolt, "XP Gained", "+${me.xpGained} XP", Palette.EmeraldGreen, Modifier.weight(1f))
                }
            } else if (match.setup.kind == MatchKind.COMPUTER) {
                Text("Practice match: no coins or XP.", style = LudoText.Body, color = Color.White.copy(alpha = 0.75f), modifier = Modifier.padding(top = 12.dp))
            }

            Spacer(Modifier.height(16.dp))
            Column(
                Modifier.fillMaxWidth().clip(Radius.Xl).background(Color.White).padding(16.dp),
            ) {
                Text("Final Rankings", style = LudoText.HeadlineMd, color = Palette.DeepNavy)
                Spacer(Modifier.height(8.dp))
                results.forEach { r ->
                    Row(
                        Modifier
                            .fillMaxWidth()
                            .padding(vertical = 4.dp)
                            .clip(Radius.Md)
                            .background(if (r.isYou) Palette.RoyalBlueTint else Color.Transparent)
                            .padding(8.dp),
                        verticalAlignment = Alignment.CenterVertically,
                    ) {
                        Text(ordinal(r.rank), style = LudoText.LabelLg, color = Palette.Outline, modifier = Modifier.width(40.dp))
                        Avatar(r.name, null, size = 36.dp, color = r.color.main)
                        Spacer(Modifier.width(10.dp))
                        Text(
                            if (r.isYou) "${r.name} (You)" else r.name,
                            style = LudoText.TitleMd,
                            color = Palette.DeepNavy,
                            modifier = Modifier.weight(1f),
                        )
                        if (online) {
                            Text(formatSigned(r.coinsDelta), style = LudoText.Mono, color = if (r.coinsDelta >= 0) Palette.EmeraldGreenDeep else Palette.VibrantRedDeep)
                        } else {
                            Text("${r.captures} captures", style = LudoText.LabelSm, color = Palette.Outline)
                        }
                    }
                }
            }
            Spacer(Modifier.height(16.dp))
            YellowButton(
                "Play Again",
                icon = Icons.Filled.Replay,
                modifier = Modifier.fillMaxWidth(),
                onClick = {
                    if (online) {
                        graph.clearFinished()
                        nav.navigate(Routes.play("online")) { popUpTo(Routes.HOME) }
                    } else {
                        match.restart()
                        nav.navigate(Routes.GAME) { popUpTo(Routes.WINNER) { inclusive = true } }
                    }
                },
            )
            Spacer(Modifier.height(8.dp))
            GhostButton("Back to Home", { home() }, Modifier.fillMaxWidth(), icon = Icons.Filled.Home)
            Spacer(Modifier.height(8.dp))
            GhostButton(
                "Share Result",
                {
                    val text = buildString {
                        append(if (won) "I just won a game of $appName! " else "I just finished a game of $appName. ")
                        results.forEach { append("\n${ordinal(it.rank)} ${it.name}") }
                    }
                    val intent = Intent(Intent.ACTION_SEND).apply {
                        type = "text/plain"
                        putExtra(Intent.EXTRA_TEXT, text)
                    }
                    scope.launch { context.startActivity(Intent.createChooser(intent, "Share result")) }
                },
                Modifier.fillMaxWidth(),
                icon = Icons.Filled.Share,
            )
            Spacer(Modifier.height(24.dp))
        }
    }
}

@Composable
private fun StatTile(icon: ImageVector, label: String, value: String, color: Color, modifier: Modifier = Modifier) {
    Column(
        modifier
            .clip(Radius.Lg)
            .background(Color.White.copy(alpha = 0.12f))
            .border(1.dp, color.copy(alpha = 0.6f), Radius.Lg)
            .padding(12.dp),
    ) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            Icon(icon, null, tint = color, modifier = Modifier.size(18.dp))
            Spacer(Modifier.width(6.dp))
            Text(label, style = LudoText.LabelSm, color = Color.White.copy(alpha = 0.8f))
        }
        Text(value, style = LudoText.HeadlineMd, color = color)
    }
}

@Composable
private fun Confetti() {
    val pieces = remember {
        List(60) {
            Triple(Random.nextFloat(), Random.nextFloat(), listOf(Palette.VibrantRed, Palette.EmeraldGreen, Palette.SunshineYellow, Palette.RoyalBlue).random())
        }
    }
    val fall = rememberInfiniteTransition(label = "confetti")
    val t by fall.animateFloat(0f, 1f, infiniteRepeatable(tween(4000, easing = LinearEasing)), label = "t")
    Canvas(Modifier.fillMaxSize()) {
        pieces.forEach { (x, offset, color) ->
            val y = ((t + offset) % 1f) * size.height
            val wobble = kotlin.math.sin((t + offset) * 12f) * 12f
            drawRect(color, Offset(x * size.width + wobble, y), Size(10f, 16f))
        }
    }
}
