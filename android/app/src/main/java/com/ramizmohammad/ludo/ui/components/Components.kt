package com.ramizmohammad.ludo.ui.components

import androidx.compose.animation.core.animateDpAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.collectIsPressedAsState
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ColumnScope
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.filled.MonetizationOn
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.alpha
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.shadow
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Shape
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius
import com.ramizmohammad.ludo.ui.theme.avatarColor
import java.text.NumberFormat

fun formatNumber(n: Int): String = NumberFormat.getIntegerInstance().format(n)

fun formatSigned(n: Int): String = (if (n > 0) "+" else if (n < 0) "-" else "") + formatNumber(kotlin.math.abs(n))

/** Pressable button with the design's solid bottom lip; sinks 2dp when pressed. */
@Composable
fun TactileButton(
    text: String,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    color: Color = Palette.RoyalBlue,
    lip: Color = Palette.RoyalBlueDeep,
    contentColor: Color = Color.White,
    icon: ImageVector? = null,
    enabled: Boolean = true,
    height: Dp = 56.dp,
    shape: Shape = Radius.Md,
    textStyle: TextStyle = LudoText.LabelLg,
) {
    val interaction = remember { MutableInteractionSource() }
    val pressed by interaction.collectIsPressedAsState()
    val drop by animateDpAsState(if (pressed && enabled) 2.dp else 0.dp, tween(100), label = "press")
    Box(
        modifier
            .height(height)
            .alpha(if (enabled) 1f else 0.5f)
            .clip(shape)
            .background(lip)
            .clickable(interaction, indication = null, enabled = enabled, onClick = onClick),
    ) {
        Row(
            Modifier
                .fillMaxWidth()
                .height(height - 4.dp)
                .offset(y = drop)
                .clip(shape)
                .background(color)
                .padding(horizontal = 14.dp),
            horizontalArrangement = Arrangement.Center,
            verticalAlignment = Alignment.CenterVertically,
        ) {
            if (icon != null) {
                Icon(icon, contentDescription = null, tint = contentColor, modifier = Modifier.size(22.dp))
                Spacer(Modifier.width(8.dp))
            }
            Text(text, style = textStyle, color = contentColor, maxLines = 1, overflow = TextOverflow.Ellipsis)
        }
    }
}

@Composable
fun YellowButton(text: String, onClick: () -> Unit, modifier: Modifier = Modifier, icon: ImageVector? = null, enabled: Boolean = true, height: Dp = 56.dp) =
    TactileButton(text, onClick, modifier, Palette.SunshineYellow, Palette.SunshineYellowDeep, Palette.OnSunshineYellow, icon, enabled, height)

@Composable
fun GreenButton(text: String, onClick: () -> Unit, modifier: Modifier = Modifier, icon: ImageVector? = null, enabled: Boolean = true, height: Dp = 56.dp) =
    TactileButton(text, onClick, modifier, Palette.EmeraldGreen, Palette.EmeraldGreenDeep, Color.White, icon, enabled, height)

@Composable
fun GhostButton(text: String, onClick: () -> Unit, modifier: Modifier = Modifier, icon: ImageVector? = null, enabled: Boolean = true, height: Dp = 56.dp) =
    TactileButton(text, onClick, modifier, Color.White, Palette.OutlineVariant, Palette.DeepNavy, icon, enabled, height)

/** White card with a hairline border and soft shadow. */
@Composable
fun LudoCard(
    modifier: Modifier = Modifier,
    onClick: (() -> Unit)? = null,
    shape: Shape = Radius.Lg,
    color: Color = Color.White,
    padding: Dp = 16.dp,
    content: @Composable ColumnScope.() -> Unit,
) {
    val base = modifier
        .shadow(6.dp, shape, ambientColor = Palette.DeepNavy.copy(alpha = 0.08f), spotColor = Palette.DeepNavy.copy(alpha = 0.08f))
        .clip(shape)
        .background(color)
        .border(BorderStroke(1.dp, Palette.OutlineVariant.copy(alpha = 0.6f)), shape)
    Column((if (onClick != null) base.clickable(onClick = onClick) else base).padding(padding), content = content)
}

@Composable
fun Avatar(
    name: String,
    colorName: String?,
    modifier: Modifier = Modifier,
    size: Dp = 44.dp,
    ring: Color? = null,
    color: Color = avatarColor(colorName),
) {
    val initials = name.split(" ").filter { it.isNotBlank() }.take(2).joinToString("") { it.first().uppercase() }.ifEmpty { "?" }
    Box(
        modifier
            .size(size)
            .then(if (ring != null) Modifier.border(3.dp, ring, CircleShape).padding(3.dp) else Modifier)
            .clip(CircleShape)
            .background(color),
        contentAlignment = Alignment.Center,
    ) {
        Text(
            initials,
            style = LudoText.LabelLg.copy(fontSize = (size.value * 0.36f).sp),
            color = if (color == Palette.SunshineYellow) Palette.OnSunshineYellow else Color.White,
        )
    }
}

@Composable
fun CoinPill(coins: Int, modifier: Modifier = Modifier, dark: Boolean = false, onClick: (() -> Unit)? = null) {
    Row(
        modifier
            .clip(Radius.Full)
            .background(if (dark) Palette.DeepNavy.copy(alpha = 0.7f) else Color.White)
            .border(1.dp, Palette.SunshineYellow.copy(alpha = if (dark) 0.5f else 1f), Radius.Full)
            .then(if (onClick != null) Modifier.clickable(onClick = onClick) else Modifier)
            .padding(horizontal = 10.dp, vertical = 4.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Icon(Icons.Filled.MonetizationOn, null, tint = Palette.SunshineYellow, modifier = Modifier.size(20.dp))
        Spacer(Modifier.width(6.dp))
        Text(formatNumber(coins), style = LudoText.Mono, color = if (dark) Palette.SunshineYellow else Palette.DeepNavy)
    }
}

@Composable
fun SectionHeader(title: String, modifier: Modifier = Modifier, trailing: String? = null) {
    Row(modifier.fillMaxWidth().padding(top = 8.dp, bottom = 8.dp), verticalAlignment = Alignment.CenterVertically) {
        Text(title, style = LudoText.HeadlineMd, color = Palette.DeepNavy, modifier = Modifier.weight(1f))
        if (trailing != null) {
            Text(
                trailing,
                style = LudoText.LabelSm,
                color = Palette.Primary,
                modifier = Modifier.clip(Radius.Full).background(Palette.SurfaceLow).padding(horizontal = 10.dp, vertical = 4.dp),
            )
        }
    }
}

@Composable
fun TopBar(title: String, onBack: (() -> Unit)?, modifier: Modifier = Modifier, actions: @Composable () -> Unit = {}) {
    Row(
        modifier.fillMaxWidth().padding(horizontal = 8.dp, vertical = 8.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        if (onBack != null) {
            IconButton(onClick = onBack) { Icon(Icons.AutoMirrored.Filled.ArrowBack, "Back", tint = Palette.DeepNavy) }
        } else Spacer(Modifier.width(8.dp))
        Text(title, style = LudoText.HeadlineMd, color = Palette.DeepNavy, modifier = Modifier.weight(1f))
        actions()
    }
}

@Composable
fun ProgressBar(fraction: Float, modifier: Modifier = Modifier, color: Color = Palette.RoyalBlue, track: Color = Palette.Surface, height: Dp = 8.dp) {
    LinearProgressIndicator(
        progress = { fraction.coerceIn(0f, 1f) },
        modifier = modifier.height(height).clip(Radius.Full),
        color = color,
        trackColor = track,
        strokeCap = StrokeCap.Round,
        gapSize = 0.dp,
        drawStopIndicator = {},
    )
}

@Composable
fun IconTile(icon: ImageVector, background: Color, tint: Color, modifier: Modifier = Modifier, size: Dp = 44.dp) {
    Box(modifier.size(size).clip(Radius.Default).background(background), contentAlignment = Alignment.Center) {
        Icon(icon, null, tint = tint, modifier = Modifier.size(size * 0.55f))
    }
}

@Composable
fun Chip(text: String, selected: Boolean, onClick: () -> Unit, modifier: Modifier = Modifier) {
    Box(
        modifier
            .clip(Radius.Md)
            .background(if (selected) Palette.RoyalBlue else Color.White)
            .border(1.dp, if (selected) Palette.RoyalBlueDeep else Palette.OutlineVariant, Radius.Md)
            .clickable(onClick = onClick)
            .padding(horizontal = 14.dp, vertical = 10.dp),
        contentAlignment = Alignment.Center,
    ) {
        Text(text, style = LudoText.LabelLg, color = if (selected) Color.White else Palette.DeepNavy, maxLines = 1)
    }
}

@Composable
fun EmptyState(text: String, modifier: Modifier = Modifier) {
    Surface(modifier.fillMaxWidth(), color = Palette.SurfaceLow, shape = Radius.Lg) {
        Text(text, style = LudoText.Body, color = Palette.OnSurfaceVariant, modifier = Modifier.padding(20.dp))
    }
}

@Composable
fun Badge(text: String, color: Color, contentColor: Color = Color.White, modifier: Modifier = Modifier) {
    Text(
        text,
        style = LudoText.LabelSm,
        color = contentColor,
        modifier = modifier.clip(Radius.Full).background(color).padding(horizontal = 8.dp, vertical = 2.dp),
    )
}
