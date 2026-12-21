package com.ramizmohammad.ludo.ui.theme

import androidx.compose.material3.Typography
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.sp
import com.ramizmohammad.ludo.R

// Fredoka and Source Code Pro are variable fonts; the weight picks the axis value.
val Boogaloo = FontFamily(Font(R.font.boogaloo, FontWeight.Normal))
val Fredoka = FontFamily(
    Font(R.font.fredoka, FontWeight.Normal),
    Font(R.font.fredoka, FontWeight.Medium),
    Font(R.font.fredoka, FontWeight.SemiBold),
    Font(R.font.fredoka, FontWeight.Bold),
)
val SourceCodePro = FontFamily(Font(R.font.source_code_pro, FontWeight.Bold))

object LudoText {
    val DisplayLg = TextStyle(fontFamily = Boogaloo, fontSize = 44.sp, lineHeight = 48.sp, letterSpacing = 0.5.sp)
    val DisplayMobile = TextStyle(fontFamily = Boogaloo, fontSize = 32.sp, lineHeight = 36.sp, letterSpacing = 0.25.sp)
    val HeadlineLg = TextStyle(fontFamily = Fredoka, fontWeight = FontWeight.Bold, fontSize = 26.sp, lineHeight = 32.sp, letterSpacing = (-0.2).sp)
    val HeadlineMd = TextStyle(fontFamily = Fredoka, fontWeight = FontWeight.Bold, fontSize = 22.sp, lineHeight = 28.sp)
    val TitleLg = TextStyle(fontFamily = Fredoka, fontWeight = FontWeight.SemiBold, fontSize = 18.sp, lineHeight = 24.sp)
    val TitleMd = TextStyle(fontFamily = Fredoka, fontWeight = FontWeight.SemiBold, fontSize = 16.sp, lineHeight = 22.sp)
    val Body = TextStyle(fontFamily = Fredoka, fontWeight = FontWeight.Medium, fontSize = 14.sp, lineHeight = 20.sp)
    val LabelLg = TextStyle(fontFamily = Fredoka, fontWeight = FontWeight.Bold, fontSize = 15.sp, lineHeight = 20.sp, letterSpacing = 0.2.sp)
    val LabelSm = TextStyle(fontFamily = Fredoka, fontWeight = FontWeight.SemiBold, fontSize = 12.sp, lineHeight = 16.sp, letterSpacing = 0.3.sp)
    val Mono = TextStyle(fontFamily = SourceCodePro, fontWeight = FontWeight.Bold, fontSize = 14.sp, lineHeight = 20.sp, letterSpacing = 0.5.sp)
}

val LudoTypography = Typography(
    displayLarge = LudoText.DisplayLg,
    displayMedium = LudoText.DisplayMobile,
    headlineLarge = LudoText.HeadlineLg,
    headlineMedium = LudoText.HeadlineMd,
    titleLarge = LudoText.TitleLg,
    titleMedium = LudoText.TitleMd,
    bodyLarge = LudoText.Body.copy(fontSize = 16.sp),
    bodyMedium = LudoText.Body,
    bodySmall = LudoText.LabelSm,
    labelLarge = LudoText.LabelLg,
    labelMedium = LudoText.LabelSm,
    labelSmall = LudoText.LabelSm.copy(fontSize = 11.sp),
)
