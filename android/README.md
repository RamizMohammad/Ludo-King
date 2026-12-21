# Ludo for Android

Kotlin + Jetpack Compose app built from the Stitch designs in `stitch_premium_ludo_mobile_game_ui/`. It plays offline against the computer or pass-and-play on one phone, and online against other people through the FastAPI server on the `backend` branch.

The name **Ludo** and the package `com.ramizmohammad.ludo` are placeholders. To rename the game, change `app_name` in `app/src/main/res/values/strings.xml` and `applicationId` in `app/build.gradle.kts`.

## Open and run

1. Open the `android/` folder in Android Studio (Ladybug or newer, JDK 17+).
2. Let Gradle sync (Gradle 8.14.3 wrapper, AGP 8.7.3, Kotlin 2.0.21, compile/target SDK 35, min SDK 26).
3. Run the `app` configuration on an emulator or phone.

Offline modes (Computer, Pass & Play) work without the server.

### Pointing the app at the server

The server address is the `ludoApiUrl` Gradle property in `gradle.properties`:

* Emulator with the backend on your computer: `http://10.0.2.2:8000/` (the default).
* Phone or release build: your HTTPS address, e.g. `https://ludo-api.example.com/`.

Plain `http` is only allowed for `10.0.2.2`, `localhost` and `127.0.0.1` (`res/xml/network_security_config.xml`).

### Tests

The rules engine is a plain Kotlin module, so its tests run on the JVM:

```bash
./gradlew :engine:test
```

## Project layout

```
engine/                      pure Kotlin rules (port of backend/app/game/engine.py)
  Rules.kt                   colours, modes, GameState: roll, move, captures, ranks
  Bot.kt                     computer player (easy / med / pro)
  Board.kt                   15x15 board geometry, token positions, rotation
app/src/main/java/com/ramizmohammad/ludo/
  AppGraph.kt                hand-made dependency container, current match
  data/                      DataStore session, Retrofit API, DTOs, WebSocket client
  game/                      LocalMatch (offline), OnlineMatch (server), shared UI model
  ui/theme/                  design-system colours, Boogaloo / Fredoka / Source Code Pro, shapes
  ui/components/             tactile buttons, cards, avatar, coin pill, dice, bottom bar
  ui/board/LudoBoard.kt      Canvas board + animated, tappable tokens
  ui/screens/                the 12 screens
  ui/nav/LudoNavHost.kt      navigation
```

## Screens (design → code)

| Design | Screen |
|---|---|
| 01 Splash | `IntroScreens.kt` SplashScreen (signs in as a guest in the background) |
| 02 Onboarding | `IntroScreens.kt` OnboardingScreen (3 pages, shown once) |
| 03 Home | `HomeScreen.kt` (Play Now, 6 modes, daily reward, daily quest, weekly rank, room invites) |
| 04 Game mode selection | `SetupScreen.kt` (Play tab: online / computer / pass & play, players, mode, tokens, bot level, entry coins) |
| 05 Gameplay | `GameScreen.kt` + `LudoBoard.kt` |
| 06 Dice rolling | `Dice.kt` tumble + "Rolled a 6!" banner in `GameScreen.kt` |
| 07 In-game menu | `GameScreen.kt` GameMenu (sounds, vibration, resume, restart, how to play, exit) |
| 08 Winner | `WinnerScreen.kt` (rankings, coins/XP, play again, share) |
| 09 Friends & private room | `FriendsScreen.kt` (friend code, requests, create/join room, invite, start) |
| 10 Profile | `ProfileScreen.kt` (XP, stats, achievements, match history, settings, account) |
| 11 Leaderboard | `LeaderboardScreen.kt` (global/friends, weekly/monthly/all time, podium) |
| 12 Rewards & store | `StoreScreen.kt` (daily streak, lucky spin, cosmetic shop) |

The board turns so your colour always sits at the bottom-left, as in the design.

## What's different from the Stitch mockups

* The mockups' photos and illustrations (avatars, trophy art) were hosted Stitch images; the app draws avatars as coloured initials and uses icons instead, so it ships no third-party images.
* The store has no real-money coin bundles; everything is bought with coins won in matches.
* There's no background music (no audio files); dice, moves and captures use short system tones and vibration.
* The tournament card from the home mockup isn't built yet.

## Fonts

Boogaloo, Fredoka and Source Code Pro are bundled from Google Fonts under the SIL Open Font License; the licence files are in `licenses/`.
