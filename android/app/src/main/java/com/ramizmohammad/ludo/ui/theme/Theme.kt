package com.ramizmohammad.ludo.ui.theme

import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Shapes
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp

private val LudoScheme = lightColorScheme(
    primary = Palette.Primary,
    onPrimary = Color.White,
    primaryContainer = Palette.PrimaryContainer,
    onPrimaryContainer = Color(0xFF00174A),
    secondary = Palette.Secondary,
    onSecondary = Color.White,
    secondaryContainer = Color(0xFFFFDAD9),
    onSecondaryContainer = Color(0xFF410008),
    tertiary = Palette.Tertiary,
    onTertiary = Color(0xFF070707),
    tertiaryContainer = Color(0xFFFFDF9A),
    onTertiaryContainer = Color(0xFF251A00),
    error = Palette.Error,
    onError = Color.White,
    background = Palette.AppBg,
    onBackground = Palette.DeepNavy,
    surface = Palette.AppBg,
    onSurface = Palette.DeepNavy,
    surfaceVariant = Palette.Surface,
    onSurfaceVariant = Palette.OnSurfaceVariant,
    outline = Palette.Outline,
    outlineVariant = Palette.OutlineVariant,
    surfaceContainerLowest = Palette.SurfaceLowest,
    surfaceContainerLow = Palette.SurfaceLow,
    surfaceContainer = Palette.Surface,
    surfaceContainerHigh = Palette.SurfaceHigh,
    surfaceContainerHighest = Palette.SurfaceHigh,
)

object Radius {
    val Sm = RoundedCornerShape(6.dp)
    val Default = RoundedCornerShape(12.dp)
    val Md = RoundedCornerShape(16.dp)
    val Lg = RoundedCornerShape(20.dp)
    val Xl = RoundedCornerShape(24.dp)
    val Full = RoundedCornerShape(percent = 50)
}

object Space {
    val Xs = 4.dp
    val Sm = 8.dp
    val Md = 16.dp
    val Lg = 24.dp
    val Xl = 32.dp
    val Page = 16.dp
}

@Composable
fun LudoTheme(content: @Composable () -> Unit) {
    MaterialTheme(
        colorScheme = LudoScheme,
        typography = LudoTypography,
        shapes = Shapes(
            small = Radius.Default,
            medium = Radius.Md,
            large = Radius.Lg,
            extraLarge = Radius.Xl,
        ),
        content = content,
    )
}
