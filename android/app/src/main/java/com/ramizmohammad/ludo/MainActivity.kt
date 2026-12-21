package com.ramizmohammad.ludo

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.core.splashscreen.SplashScreen.Companion.installSplashScreen
import com.ramizmohammad.ludo.ui.nav.LudoNavHost
import com.ramizmohammad.ludo.ui.theme.LudoTheme

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        installSplashScreen()
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        val graph = (application as LudoApplication).graph
        setContent {
            LudoTheme {
                LudoNavHost(graph)
            }
        }
    }
}
