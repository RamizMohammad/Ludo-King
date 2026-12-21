package com.ramizmohammad.ludo.ui.nav

import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Scaffold
import androidx.compose.material3.SnackbarHost
import androidx.compose.material3.SnackbarHostState
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.navigation.NavHostController
import androidx.navigation.NavType
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import androidx.navigation.navArgument
import com.ramizmohammad.ludo.AppGraph
import com.ramizmohammad.ludo.ui.components.BottomBar
import com.ramizmohammad.ludo.ui.components.Tab
import com.ramizmohammad.ludo.ui.screens.FriendsScreen
import com.ramizmohammad.ludo.ui.screens.GameScreen
import com.ramizmohammad.ludo.ui.screens.HomeScreen
import com.ramizmohammad.ludo.ui.screens.LeaderboardScreen
import com.ramizmohammad.ludo.ui.screens.MatchmakingScreen
import com.ramizmohammad.ludo.ui.screens.OnboardingScreen
import com.ramizmohammad.ludo.ui.screens.ProfileScreen
import com.ramizmohammad.ludo.ui.screens.SetupScreen
import com.ramizmohammad.ludo.ui.screens.SplashScreen
import com.ramizmohammad.ludo.ui.screens.StoreScreen
import com.ramizmohammad.ludo.ui.screens.WinnerScreen
import com.ramizmohammad.ludo.ui.theme.Palette

object Routes {
    const val SPLASH = "splash"
    const val ONBOARDING = "onboarding"
    const val HOME = "home"
    const val PLAY = "play?kind={kind}"
    const val FRIENDS = "friends"
    const val RANKS = "ranks"
    const val PROFILE = "profile"
    const val STORE = "store"
    const val MATCHMAKING = "matchmaking"
    const val GAME = "game"
    const val WINNER = "winner"

    fun play(kind: String = "online") = "play?kind=$kind"
}

/** Moves between bottom-bar tabs without stacking copies of them. */
fun NavHostController.openTab(tab: Tab) {
    val route = when (tab) {
        Tab.HOME -> Routes.HOME
        Tab.PLAY -> Routes.play()
        Tab.FRIENDS -> Routes.FRIENDS
        Tab.RANKS -> Routes.RANKS
        Tab.PROFILE -> Routes.PROFILE
    }
    navigate(route) {
        popUpTo(Routes.HOME) { saveState = tab != Tab.HOME }
        launchSingleTop = true
        restoreState = tab != Tab.HOME
    }
}

/** Leaves the match screens and returns to the home tab. */
fun NavHostController.goHome() {
    navigate(Routes.HOME) {
        popUpTo(Routes.HOME) { inclusive = true }
        launchSingleTop = true
    }
}

@Composable
fun TabScaffold(
    tab: Tab,
    nav: NavHostController,
    snackbar: SnackbarHostState? = null,
    content: @Composable () -> Unit,
) {
    Scaffold(
        containerColor = Palette.AppBg,
        bottomBar = { BottomBar(tab, onSelect = { nav.openTab(it) }) },
        snackbarHost = { if (snackbar != null) SnackbarHost(snackbar) },
    ) { padding ->
        Box(Modifier.fillMaxSize().padding(padding)) { content() }
    }
}

@Composable
fun LudoNavHost(graph: AppGraph) {
    val nav = rememberNavController()
    NavHost(navController = nav, startDestination = Routes.SPLASH) {
        composable(Routes.SPLASH) {
            SplashScreen(graph) { onboarded ->
                nav.navigate(if (onboarded) Routes.HOME else Routes.ONBOARDING) {
                    popUpTo(Routes.SPLASH) { inclusive = true }
                }
            }
        }
        composable(Routes.ONBOARDING) {
            OnboardingScreen(graph) {
                nav.navigate(Routes.HOME) { popUpTo(Routes.ONBOARDING) { inclusive = true } }
            }
        }
        composable(Routes.HOME) { HomeScreen(graph, nav) }
        composable(
            Routes.PLAY,
            arguments = listOf(navArgument("kind") { type = NavType.StringType; defaultValue = "online" }),
        ) { entry ->
            SetupScreen(graph, nav, entry.arguments?.getString("kind") ?: "online")
        }
        composable(Routes.FRIENDS) { FriendsScreen(graph, nav) }
        composable(Routes.RANKS) { LeaderboardScreen(graph, nav) }
        composable(Routes.PROFILE) { ProfileScreen(graph, nav) }
        composable(Routes.STORE) { StoreScreen(graph, nav) }
        composable(Routes.MATCHMAKING) { MatchmakingScreen(graph, nav) }
        composable(Routes.GAME) { GameScreen(graph, nav) }
        composable(Routes.WINNER) { WinnerScreen(graph, nav) }
    }
}
