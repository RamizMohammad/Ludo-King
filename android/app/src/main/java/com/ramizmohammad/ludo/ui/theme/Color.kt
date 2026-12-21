package com.ramizmohammad.ludo.ui.theme

import androidx.compose.ui.graphics.Color
import com.ramizmohammad.ludo.engine.LudoColor

object Palette {
    val RoyalBlue = Color(0xFF356AE6)
    val RoyalBlueTint = Color(0xFFEEF0FF)
    val RoyalBlueDeep = Color(0xFF003EA6)
    val VibrantRed = Color(0xFFF04452)
    val VibrantRedTint = Color(0xFFFFEDEC)
    val VibrantRedDeep = Color(0xFFBA1830)
    val SunshineYellow = Color(0xFFFFCA42)
    val OnSunshineYellow = Color(0xFF251A00)
    val SunshineYellowTint = Color(0xFFFFEFD2)
    val SunshineYellowDeep = Color(0xFF775A00)
    val EmeraldGreen = Color(0xFF22B879)
    val EmeraldGreenTint = Color(0xFFC0FFD7)
    val EmeraldGreenDeep = Color(0xFF006D44)
    val DeepNavy = Color(0xFF171D35)
    val AppBg = Color(0xFFF5F6FC)

    val Primary = Color(0xFF1555D1)
    val PrimaryContainer = Color(0xFFDBE1FF)
    val Secondary = Color(0xFFBA1830)
    val Tertiary = Color(0xFF967200)
    val Error = Color(0xFFBA1A1A)
    val SurfaceLowest = Color.White
    val SurfaceLow = Color(0xFFEEF0FF)
    val Surface = Color(0xFFE6E9F8)
    val SurfaceHigh = Color(0xFFDDE1FF)
    val OnSurfaceVariant = Color(0xFF434654)
    val Outline = Color(0xFF737685)
    val OutlineVariant = Color(0xFFC3C6D6)
}

val LudoColor.main: Color
    get() = when (this) {
        LudoColor.RED -> Palette.VibrantRed
        LudoColor.GREEN -> Palette.EmeraldGreen
        LudoColor.YELLOW -> Palette.SunshineYellow
        LudoColor.BLUE -> Palette.RoyalBlue
    }

val LudoColor.tint: Color
    get() = when (this) {
        LudoColor.RED -> Palette.VibrantRedTint
        LudoColor.GREEN -> Palette.EmeraldGreenTint
        LudoColor.YELLOW -> Palette.SunshineYellowTint
        LudoColor.BLUE -> Palette.RoyalBlueTint
    }

val LudoColor.deep: Color
    get() = when (this) {
        LudoColor.RED -> Palette.VibrantRedDeep
        LudoColor.GREEN -> Palette.EmeraldGreenDeep
        LudoColor.YELLOW -> Palette.SunshineYellowDeep
        LudoColor.BLUE -> Palette.RoyalBlueDeep
    }

val LudoColor.label: String
    get() = when (this) {
        LudoColor.RED -> "Red"
        LudoColor.GREEN -> "Green"
        LudoColor.YELLOW -> "Yellow"
        LudoColor.BLUE -> "Blue"
    }

/** Avatar colour names used by the server ("red", "green", ...). */
fun avatarColor(name: String?): Color = when (name) {
    "red" -> Palette.VibrantRed
    "green" -> Palette.EmeraldGreen
    "yellow" -> Palette.SunshineYellow
    else -> Palette.RoyalBlue
}
