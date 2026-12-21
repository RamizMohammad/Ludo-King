package com.ramizmohammad.ludo.ui.board

import androidx.compose.animation.core.Animatable
import androidx.compose.animation.core.FastOutSlowInEasing
import androidx.compose.animation.core.LinearEasing
import androidx.compose.animation.core.RepeatMode
import androidx.compose.animation.core.VectorConverter
import androidx.compose.animation.core.animateFloat
import androidx.compose.animation.core.infiniteRepeatable
import androidx.compose.animation.core.rememberInfiniteTransition
import androidx.compose.animation.core.tween
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxWithConstraints
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.EmojiEvents
import androidx.compose.material3.Icon
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.scale
import androidx.compose.ui.draw.shadow
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.drawscope.rotate
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.unit.dp
import com.ramizmohammad.ludo.engine.BASE
import com.ramizmohammad.ludo.engine.Board
import com.ramizmohammad.ludo.engine.LudoColor
import com.ramizmohammad.ludo.game.MatchUi
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import com.ramizmohammad.ludo.ui.theme.main
import com.ramizmohammad.ludo.ui.theme.tint
import kotlin.math.cos
import kotlin.math.roundToInt
import kotlin.math.sin

private val STAR_TRACK_INDICES = listOf(8, 21, 34, 47)

/**
 * The 15x15 board with animated tokens. The board is turned so that
 * [MatchUi.viewColor] sits at the bottom-left, like the player's own seat.
 */
@Composable
fun LudoBoard(match: MatchUi, onToken: (Int) -> Unit, modifier: Modifier = Modifier, frame: Color = Palette.SurfaceHigh) {
    val turns = Board.turnsToBottomLeft(match.viewColor)
    BoxWithConstraints(
        modifier
            .fillMaxWidth()
            .aspectRatio(1f)
            .shadow(16.dp, Radius.Lg)
            .clip(Radius.Lg)
            .background(Color.White)
            .border(4.dp, frame, Radius.Lg)
            .padding(6.dp),
    ) {
        val boardPx = with(LocalDensity.current) { maxWidth.toPx() }
        val cellPx = boardPx / Board.SIZE
        val cellDp: Dp = maxWidth / Board.SIZE

        Canvas(Modifier.fillMaxSize()) {
            rotate(degrees = 90f * turns, pivot = center) { drawBoard(cellPx) }
        }
        Icon(
            Icons.Filled.EmojiEvents,
            contentDescription = null,
            tint = Palette.SunshineYellowDeep,
            modifier = Modifier.align(Alignment.Center).size(cellDp * 0.9f),
        )

        // Tokens: group the ones sharing a spot so they fan out a little.
        val placed = match.seats.flatMap { seat ->
            seat.tokens.mapIndexed { i, p -> Triple(seat, i, Board.tokenPoint(seat.color, p, i)) }
        }
        val groups = placed.groupBy { (_, _, pt) -> (pt.x * 10).roundToInt() to (pt.y * 10).roundToInt() }
        placed.forEach { (seat, index, point) -> key(seat.seat * 10 + index) {
            val group = groups.getValue((point.x * 10).roundToInt() to (point.y * 10).roundToInt())
            val slot = group.indexOfFirst { it.first.seat == seat.seat && it.second == index }
            val crowded = group.size > 1 && seat.tokens[index] != BASE
            val shift = if (crowded) stackShift(slot, group.size) else Offset.Zero
            val rotated = Board.rotate(point, turns)
            val selectable = seat.seat == match.current && index in match.validMoves
            AnimatedToken(
                key = seat.seat * 10 + index,
                color = seat.color,
                progress = seat.tokens[index],
                tokenIndex = index,
                target = Offset(rotated.x + shift.x, rotated.y + shift.y),
                turns = turns,
                cellPx = cellPx,
                cellDp = cellDp,
                scale = if (crowded) 0.72f else 1f,
                selectable = selectable,
                onClick = { onToken(index) },
            )
        } }
    }
}

private fun stackShift(slot: Int, count: Int): Offset {
    val d = 0.22f
    return when (count) {
        2 -> if (slot == 0) Offset(-d, -d) else Offset(d, d)
        3 -> listOf(Offset(-d, -d), Offset(d, -d), Offset(0f, d))[slot % 3]
        else -> listOf(Offset(-d, -d), Offset(d, -d), Offset(-d, d), Offset(d, d))[slot % 4]
    }
}

@Composable
private fun AnimatedToken(
    key: Int,
    color: LudoColor,
    progress: Int,
    tokenIndex: Int,
    target: Offset,
    turns: Int,
    cellPx: Float,
    cellDp: Dp,
    scale: Float,
    selectable: Boolean,
    onClick: () -> Unit,
) {
    val position = remember(key) { Animatable(target, Offset.VectorConverter) }
    var lastProgress by remember(key) { mutableIntStateOf(progress) }

    LaunchedEffect(progress, target) {
        val from = lastProgress
        lastProgress = progress
        val hops = progress - from
        if (from != BASE && hops in 1..6 && from <= 55) {
            // Hop square by square.
            for (pt in Board.path(color, from, progress, tokenIndex).dropLast(1)) {
                val r = Board.rotate(pt, turns)
                position.animateTo(Offset(r.x, r.y), tween(110, easing = LinearEasing))
            }
            position.animateTo(target, tween(130, easing = FastOutSlowInEasing))
        } else {
            position.animateTo(target, tween(if (progress == BASE) 420 else 260, easing = FastOutSlowInEasing))
        }
    }

    val pulse = rememberInfiniteTransition(label = "pulse")
    val ring by pulse.animateFloat(
        initialValue = 1f,
        targetValue = 1.35f,
        animationSpec = infiniteRepeatable(tween(650), RepeatMode.Reverse),
        label = "ring",
    )
    val tokenSize = cellDp * 0.86f
    val sizePx = cellPx * 0.86f
    Box(
        Modifier
            .offset {
                IntOffset(
                    (position.value.x * cellPx - sizePx / 2).roundToInt(),
                    (position.value.y * cellPx - sizePx / 2).roundToInt(),
                )
            }
            .size(tokenSize)
            .scale(scale)
            .clickable(
                interactionSource = remember { MutableInteractionSource() },
                indication = null,
                enabled = selectable,
                onClick = onClick,
            ),
        contentAlignment = Alignment.Center,
    ) {
        if (selectable) {
            Canvas(Modifier.fillMaxSize().scale(ring)) {
                drawCircle(Palette.SunshineYellow.copy(alpha = 0.55f), radius = size.minDimension / 2)
            }
        }
        TokenGlyph(color, Modifier.fillMaxSize().padding(cellDp * 0.06f), lifted = selectable)
    }
}

@Composable
fun TokenGlyph(color: LudoColor, modifier: Modifier = Modifier, lifted: Boolean = false) {
    Canvas(modifier) {
        val r = size.minDimension / 2
        val c = center
        drawCircle(Color.Black.copy(alpha = if (lifted) 0.3f else 0.2f), r * 0.95f, c + Offset(0f, r * 0.18f))
        drawCircle(Color.White, r * 0.95f, c)
        drawCircle(color.main, r * 0.78f, c)
        drawCircle(Color.White.copy(alpha = 0.45f), r * 0.36f, c - Offset(r * 0.08f, r * 0.1f))
    }
}

private fun DrawScope.cellRect(row: Int, col: Int, cs: Float, color: Color, inset: Float = 0f) {
    drawRect(color, Offset(col * cs + inset, row * cs + inset), Size(cs - 2 * inset, cs - 2 * inset))
}

private fun starPath(center: Offset, radius: Float): Path = Path().apply {
    for (i in 0 until 10) {
        val r = if (i % 2 == 0) radius else radius * 0.45f
        val angle = Math.toRadians((-90 + i * 36).toDouble())
        val x = center.x + (r * cos(angle)).toFloat()
        val y = center.y + (r * sin(angle)).toFloat()
        if (i == 0) moveTo(x, y) else lineTo(x, y)
    }
    close()
}

private fun DrawScope.drawBoard(cs: Float) {
    val line = Palette.OutlineVariant
    drawRect(Color.White)

    // Track squares
    Board.TRACK.forEachIndexed { i, cell ->
        val start = LudoColor.entries.firstOrNull { it.startIndex == i }
        when {
            start != null -> cellRect(cell.row, cell.col, cs, start.main)
            i in STAR_TRACK_INDICES -> cellRect(cell.row, cell.col, cs, Palette.SurfaceLow)
            else -> cellRect(cell.row, cell.col, cs, Color.White)
        }
        drawRect(line, Offset(cell.col * cs, cell.row * cs), Size(cs, cs), style = Stroke(1f))
        val mid = Offset(cell.col * cs + cs / 2, cell.row * cs + cs / 2)
        if (start != null) drawPath(starPath(mid, cs * 0.32f), Color.White)
        if (i in STAR_TRACK_INDICES) drawPath(starPath(mid, cs * 0.32f), Palette.OnSurfaceVariant, style = Stroke(cs * 0.06f))
    }

    // Home columns
    for (color in LudoColor.entries) {
        for (cell in Board.homeColumn(color)) {
            cellRect(cell.row, cell.col, cs, color.main)
            drawRect(line, Offset(cell.col * cs, cell.row * cs), Size(cs, cs), style = Stroke(1f))
        }
    }

    // Yards
    for (color in LudoColor.entries) {
        val o = Board.yardOrigin(color)
        val topLeft = Offset(o.col * cs, o.row * cs)
        drawRect(color.main, topLeft, Size(6 * cs, 6 * cs))
        drawRoundRect(
            Color.White,
            topLeft + Offset(0.7f * cs, 0.7f * cs),
            Size(4.6f * cs, 4.6f * cs),
            CornerRadius(0.6f * cs),
        )
        for (i in 0 until 4) {
            val p = Board.tokenPoint(color, BASE, i)
            val c = Offset(p.x * cs, p.y * cs)
            drawCircle(color.tint, cs * 0.72f, c)
            drawCircle(color.main, cs * 0.72f, c, style = Stroke(cs * 0.1f))
        }
    }

    // Centre home triangles
    val a = Offset(6 * cs, 6 * cs)
    val b = Offset(9 * cs, 6 * cs)
    val c = Offset(9 * cs, 9 * cs)
    val d = Offset(6 * cs, 9 * cs)
    val m = Offset(7.5f * cs, 7.5f * cs)
    fun tri(p1: Offset, p2: Offset, fill: Color) = drawPath(
        Path().apply { moveTo(p1.x, p1.y); lineTo(p2.x, p2.y); lineTo(m.x, m.y); close() },
        fill,
    )
    tri(a, d, LudoColor.RED.main)
    tri(a, b, LudoColor.GREEN.main)
    tri(b, c, LudoColor.YELLOW.main)
    tri(d, c, LudoColor.BLUE.main)
    drawCircle(Color.White, cs * 0.62f, m)
    drawCircle(Palette.DeepNavy, cs * 0.62f, m, style = Stroke(cs * 0.06f))
}
