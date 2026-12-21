package com.ramizmohammad.ludo.ui.components

import androidx.compose.animation.core.Animatable
import androidx.compose.animation.core.CubicBezierEasing
import androidx.compose.animation.core.tween
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.rotate
import androidx.compose.ui.draw.scale
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import kotlin.random.Random

private val DiceEasing = CubicBezierEasing(0.2f, 0.8f, 0.2f, 1f)

/** Pip positions on a 3x3 grid (column, row) for each face. */
private fun pips(face: Int): List<Pair<Int, Int>> = when (face) {
    1 -> listOf(1 to 1)
    2 -> listOf(0 to 0, 2 to 2)
    3 -> listOf(0 to 0, 1 to 1, 2 to 2)
    4 -> listOf(0 to 0, 2 to 0, 0 to 2, 2 to 2)
    5 -> listOf(0 to 0, 2 to 0, 1 to 1, 0 to 2, 2 to 2)
    else -> listOf(0 to 0, 2 to 0, 0 to 1, 2 to 1, 0 to 2, 2 to 2)
}

@Composable
fun DieFace(face: Int, modifier: Modifier = Modifier, pipColor: Color = Palette.DeepNavy) {
    Canvas(modifier) {
        val cell = size.minDimension / 3f
        val r = cell * 0.22f
        for ((c, row) in pips(face)) {
            drawCircle(pipColor, r, Offset(cell * c + cell / 2f, cell * row + cell / 2f))
        }
    }
}

/**
 * The big 3D-looking die. Tumbles whenever [rollSeq] changes, then settles on [value].
 * [glow] adds the blue ring that invites a tap.
 */
@Composable
fun Dice(
    value: Int?,
    rollSeq: Int,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    size: Dp = 64.dp,
    enabled: Boolean = true,
    glow: Boolean = false,
    lip: Color = Palette.SunshineYellow,
    face: Color = Color.White,
    pipColor: Color = Palette.DeepNavy,
) {
    var shown by remember { mutableIntStateOf(value ?: 5) }
    val spin = remember { Animatable(0f) }
    val bounce = remember { Animatable(1f) }
    LaunchedEffect(rollSeq) {
        if (rollSeq == 0) return@LaunchedEffect
        launch { spin.snapTo(0f); spin.animateTo(360f * 2, tween(420, easing = DiceEasing)) }
        launch { bounce.snapTo(0.85f); bounce.animateTo(1f, tween(420, easing = DiceEasing)) }
        repeat(6) {
            shown = Random.nextInt(1, 7)
            delay(60)
        }
        shown = value ?: shown
    }
    LaunchedEffect(value) { if (value != null && !spin.isRunning) shown = value }

    Box(
        modifier
            .size(size)
            .scale(bounce.value)
            .then(if (glow) Modifier.border(4.dp, Palette.RoyalBlue.copy(alpha = 0.55f), Radius.Lg).padding(4.dp) else Modifier)
            .clip(Radius.Md)
            .background(lip)
            .clickable(enabled = enabled, onClick = onClick),
        contentAlignment = Alignment.TopCenter,
    ) {
        Box(
            Modifier
                .fillMaxSize()
                .padding(bottom = 4.dp)
                .clip(Radius.Md)
                .background(face)
                .rotate(spin.value)
                .padding(size * 0.14f),
        ) {
            DieFace(shown, Modifier.fillMaxSize(), pipColor)
        }
    }
}
