package com.ramizmohammad.ludo.ui.components

import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Casino
import androidx.compose.material.icons.filled.Group
import androidx.compose.material.icons.filled.Home
import androidx.compose.material.icons.filled.Leaderboard
import androidx.compose.material.icons.filled.Person
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.unit.dp
import com.ramizmohammad.ludo.ui.theme.LudoText
import com.ramizmohammad.ludo.ui.theme.Palette
import com.ramizmohammad.ludo.ui.theme.Radius

enum class Tab(val label: String, val icon: ImageVector) {
    HOME("Home", Icons.Filled.Home),
    PLAY("Play", Icons.Filled.Casino),
    FRIENDS("Friends", Icons.Filled.Group),
    RANKS("Ranks", Icons.Filled.Leaderboard),
    PROFILE("Profile", Icons.Filled.Person),
}

@Composable
fun BottomBar(selected: Tab, onSelect: (Tab) -> Unit, modifier: Modifier = Modifier) {
    Row(
        modifier
            .fillMaxWidth()
            .background(Color.White)
            .border(1.dp, Palette.OutlineVariant.copy(alpha = 0.6f))
            .navigationBarsPadding()
            .height(72.dp)
            .padding(horizontal = 8.dp),
        horizontalArrangement = Arrangement.SpaceAround,
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Tab.entries.forEach { tab ->
            val active = tab == selected
            Column(
                Modifier
                    .clip(Radius.Md)
                    .clickable { onSelect(tab) }
                    .background(if (active) Palette.SurfaceLow else Color.Transparent)
                    .padding(horizontal = 12.dp, vertical = 6.dp),
                horizontalAlignment = Alignment.CenterHorizontally,
            ) {
                Icon(tab.icon, tab.label, tint = if (active) Palette.RoyalBlue else Palette.Outline, modifier = Modifier.size(24.dp))
                Text(tab.label, style = LudoText.LabelSm, color = if (active) Palette.RoyalBlue else Palette.Outline)
            }
        }
    }
}
