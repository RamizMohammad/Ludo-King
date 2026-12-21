package com.ramizmohammad.ludo.ui.screens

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
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowForward
import androidx.compose.material.icons.filled.Casino
import androidx.compose.material.icons.filled.EmojiEvents
import androidx.compose.material.icons.filled.Groups
import androidx.compose.material.icons.filled.WorkspacePremium
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.rotate
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.R
import com.ramizmohammad.ludo.ui.components.DieFace
import com.ramizmohammad.ludo.ui.components.ProgressBar
import com.ramizmohammad.ludo.ui.components.YellowButton
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import kotlinx.coroutines.withTimeoutOrNull

@Composable
fun SplashScreen(graph: AppGraph, onDone: (onboarded: Boolean) -> Unit) {
    val wobble = rememberInfiniteTransition(label = "dice")
    val angle by wobble.animateFloat(-12f, 12f, infiniteRepeatable(tween(700), RepeatMode.Reverse), label = "angle")

    LaunchedEffect(Unit) {
        val started = System.currentTimeMillis()
        // Sign in quietly; if the server can't be reached the app still opens for offline play.
        withTimeoutOrNull(6_000) { graph.repo.signIn() }
        val waited = System.currentTimeMillis() - started
        if (waited < 1_200) delay(1_200 - waited)
        onDone(graph.session.current().onboarded)
    }

    Box(
        Modifier
            .fillMaxSize()
            .background(Brush.verticalGradient(listOf(Palette.DeepNavy, Palette.RoyalBlueDeep, Palette.DeepNavy))),
        contentAlignment = Alignment.Center,
    ) {
        Column(horizontalAlignment = Alignment.CenterHorizontally) {
            Text("ROLL • RACE • WIN", style = LudoText.LabelSm, color = Palette.SunshineYellow)
            Spacer(Modifier.height(24.dp))
            Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                listOf(Palette.VibrantRed, Palette.EmeraldGreen, Palette.SunshineYellow, Palette.RoyalBlue).forEachIndexed { i, c ->
                    Box(
                        Modifier
                            .size(46.dp)
                            .rotate(if (i % 2 == 0) angle else -angle)
                            .clip(Radius.Default)
                            .background(Color.White)
                            .padding(8.dp),
                    ) { DieFace(i + 3, Modifier.fillMaxSize(), c) }
                }
            }
            Spacer(Modifier.height(24.dp))
            Text(stringResource(R.string.app_name), style = LudoText.DisplayLg.copy(fontSize = 64.sp), color = Color.White)
            Text(stringResource(R.string.tagline), style = LudoText.TitleLg, color = Palette.SunshineYellow)
            Spacer(Modifier.height(48.dp))
            ProgressBar(0.6f, Modifier.width(180.dp), color = Palette.SunshineYellow, track = Color.White.copy(alpha = 0.2f))
            Spacer(Modifier.height(12.dp))
            Text("Shuffling dice & setting up board…", style = LudoText.Body, color = Color.White.copy(alpha = 0.8f))
        }
    }
}

private data class IntroPage(val icon: ImageVector, val color: Color, val kicker: String, val title: String, val body: String)

private val pages = listOf(
    IntroPage(
        Icons.Filled.Casino, Palette.RoyalBlue, "CLASSIC & QUICK MODES",
        "Roll the dice and race your tokens.",
        "Outsmart rivals, land on safe stars, and bring all four tokens home first.",
    ),
    IntroPage(
        Icons.Filled.Groups, Palette.EmeraldGreen, "SOCIAL MULTIPLAYER",
        "Challenge your friends and family.",
        "Create private rooms in one tap, send emoji reactions, or play pass-and-play on one phone.",
    ),
    IntroPage(
        Icons.Filled.EmojiEvents, Palette.SunshineYellow, "RANKED LEAGUES",
        "Become the ultimate Ludo champion.",
        "Climb the weekly leaderboard, earn coins and unlock custom dice and boards.",
    ),
)

@Composable
fun OnboardingScreen(graph: AppGraph, onDone: () -> Unit) {
    val pager = rememberPagerState { pages.size }
    val scope = rememberCoroutineScope()
    fun finish() = scope.launch {
        graph.session.setOnboarded()
        onDone()
    }
    Column(
        Modifier
            .fillMaxSize()
            .background(Palette.AppBg)
            .statusBarsPadding()
            .navigationBarsPadding()
            .padding(16.dp),
    ) {
        Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
            Text("${pager.currentPage + 1} of ${pages.size}", style = LudoText.LabelSm, color = Palette.Outline, modifier = Modifier.weight(1f))
            TextButton(onClick = { finish() }) { Text("Skip", style = LudoText.LabelLg, color = Palette.Primary) }
        }
        HorizontalPager(pager, Modifier.weight(1f)) { index ->
            val page = pages[index]
            Column(
                Modifier.fillMaxSize().padding(horizontal = 8.dp),
                verticalArrangement = Arrangement.Center,
                horizontalAlignment = Alignment.CenterHorizontally,
            ) {
                Box(
                    Modifier
                        .size(220.dp)
                        .clip(Radius.Xl)
                        .background(Brush.linearGradient(listOf(page.color.copy(alpha = 0.25f), page.color.copy(alpha = 0.6f)))),
                    contentAlignment = Alignment.Center,
                ) {
                    Icon(page.icon, null, tint = Color.White, modifier = Modifier.size(120.dp))
                    if (index == 1) {
                        Text(
                            "ROOM: LUDO-8492",
                            style = LudoText.Mono,
                            color = Palette.DeepNavy,
                            modifier = Modifier
                                .align(Alignment.BottomCenter)
                                .padding(12.dp)
                                .clip(Radius.Full)
                                .background(Color.White)
                                .padding(horizontal = 12.dp, vertical = 4.dp),
                        )
                    }
                    if (index == 2) {
                        Icon(
                            Icons.Filled.WorkspacePremium, null, tint = Palette.SunshineYellowDeep,
                            modifier = Modifier.align(Alignment.TopEnd).padding(12.dp).size(36.dp),
                        )
                    }
                }
                Spacer(Modifier.height(32.dp))
                Text(page.kicker, style = LudoText.LabelSm, color = page.color)
                Spacer(Modifier.height(8.dp))
                Text(page.title, style = LudoText.HeadlineLg, color = Palette.DeepNavy, textAlign = TextAlign.Center)
                Spacer(Modifier.height(12.dp))
                Text(page.body, style = LudoText.Body, color = Palette.OnSurfaceVariant, textAlign = TextAlign.Center)
            }
        }
        Row(Modifier.fillMaxWidth().padding(vertical = 16.dp), horizontalArrangement = Arrangement.Center) {
            repeat(pages.size) { i ->
                Box(
                    Modifier
                        .padding(4.dp)
                        .height(8.dp)
                        .width(if (i == pager.currentPage) 24.dp else 8.dp)
                        .clip(Radius.Full)
                        .background(if (i == pager.currentPage) Palette.RoyalBlue else Palette.OutlineVariant),
                )
            }
        }
        YellowButton(
            text = if (pager.currentPage == pages.lastIndex) "Let's Play" else "Continue",
            icon = Icons.AutoMirrored.Filled.ArrowForward,
            modifier = Modifier.fillMaxWidth(),
            onClick = {
                if (pager.currentPage == pages.lastIndex) finish()
                else scope.launch { pager.animateScrollToPage(pager.currentPage + 1) }
            },
        )
    }
}
