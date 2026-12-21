package com.ramizmohammad.ludo.game

import androidx.compose.ui.graphics.Color
import com.ramizmohammad.ludo.ui.theme.Palette

/** Looks for the equipped store items. Unknown ids fall back to the classic look. */
data class DiceSkin(val face: Color, val pips: Color, val lip: Color)

fun diceSkin(id: String?): DiceSkin = when (id) {
    "dice_sapphire" -> DiceSkin(Palette.RoyalBlue, Color.White, Palette.RoyalBlueDeep)
    "dice_ember" -> DiceSkin(Palette.VibrantRed, Palette.SunshineYellow, Palette.VibrantRedDeep)
    else -> DiceSkin(Color.White, Palette.DeepNavy, Palette.SunshineYellow)
}

fun boardFrame(id: String?): Color = when (id) {
    "board_golden_palace" -> Palette.SunshineYellow
    "board_night" -> Palette.DeepNavy
    else -> Palette.SurfaceHigh
}
