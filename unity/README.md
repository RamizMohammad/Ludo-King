# Ludo for Unity

A Unity 6 version of the Ludo client, built from the Stitch designs in `stitch_premium_ludo_mobile_game_ui/`.
It talks to the FastAPI server on the `backend` branch (same REST and WebSocket API as the Android app on the `android` branch).

The whole interface is made in C# at run time (uGUI), so there are no prefabs or hand-made scenes to break.
All pictures (icons, dice, tokens, boards, trophy, stickers) are PNGs drawn by `Tools/generate_art.py`;
all sound effects are synthesised in code.

The name **Ludo** and the package `com.ramizmohammad.ludo` are placeholders.

## Open it

1. Install **Unity 6 LTS** (6000.0 or newer) with **Android Build Support** (OpenJDK, Android SDK & NDK) from Unity Hub.
2. Unity Hub → **Add** → **Add project from disk** → pick this `unity/` folder.
   If Hub asks about the editor version, open it with the Unity 6 version you have.
3. The first import takes a few minutes. When it finishes, the project sets itself up:
   * `Assets/Scenes/Main.unity` is created and added to the build,
   * the art in `Assets/Resources/Art` is imported as crisp UI sprites,
   * player settings are set once: name, package, portrait only, internet permission, IL2CPP ARM64, app icon.

   You can run that again any time from the menu **Ludo → Apply Project Settings**.
4. Press **Play**. The game boots from any scene (the scene can stay empty).
   In the Game view pick a portrait size such as 1080x2400.

## Point it at the server

The server address comes from `Assets/Resources/ludo_config.json`:

```json
{
  "serverUrl": "http://10.0.2.2:8000",
  "editorServerUrl": "http://localhost:8000"
}
```

* `editorServerUrl` is used when you press Play in the Unity Editor (backend running on your computer).
* `serverUrl` is used in the Android build. `10.0.2.2` is your computer as seen from the Android emulator.
  For a phone or a release build use your HTTPS address, e.g. `https://ludo-api.example.com`.

You can also change it inside the game: **Home → ⚙ Settings → Server**, then **Test** and **Save**.
The address typed there is kept on the device and wins over the config file.

Plain `http://` is allowed (Player Settings → Allow downloads over HTTP) so local testing works;
switch to HTTPS before you publish.

Start the backend from the `backend` branch as its README says (for example `docker compose up -d --build` in `backend/`).
Computer and Pass & Play work without the server.

## Build for Android

File → Build Profiles (Build Settings) → **Android** → **Switch Platform** → **Build** (or **Build And Run** with a phone plugged in).

## What's in it

| Design | Code |
|---|---|
| 01 Splash | `UI/Screens/IntroPages.cs` SplashPage: signs in as a guest in the background, falls back to offline |
| 02 Onboarding | `IntroPages.cs` OnboardingPage: 3 swipeable slides, shown once |
| 03 Home | `HomePage.cs`: player header, live count, Play Now, 6 game modes, daily reward, quest, weekly rank, store, invites, rejoin a running match |
| 04 Game mode selection | `SetupPage.cs`: online / computer / pass & play, players, mode, tokens, bot level, entry coins |
| 05 Gameplay | `GamePage.cs` + `BoardView.cs`: board turned so your colour is bottom-left, hopping tokens, stacking, captures fly home, turn timer rings, emoji reactions, match log |
| 06 Dice rolling | `DiceView.cs`: the die travels to the player whose turn it is, tumbles, glows on a 6 |
| 07 In-game menu | `GamePage.cs` OpenMenu: music, sounds, vibration, resume, restart, how to play, exit |
| 08 Winner | `WinnerPage.cs`: trophy, confetti, coins and XP earned, new achievements, final ranking |
| 09 Friends & private room | `FriendsPage.cs`, `RoomPages.cs` (lobby and quick-play matchmaking) |
| 10 Profile | `ProfilePage.cs`: colour, name, stats, achievements, match history, username / sign in |
| 11 Leaderboard | `LeaderboardPage.cs`: global / friends, weekly / monthly / all time, podium |
| 12 Rewards & store | `StorePage.cs`: daily streak, lucky spin wheel, dice / tokens / boards / frames shop |

Other folders:

```
Assets/Scripts/Engine/   rules engine and bot, a C# port of backend/app/game/engine.py and bot.py
Assets/Scripts/Game/     board geometry, local match (vs computer, pass & play), online match + room socket
Assets/Scripts/Net/      REST client (UnityWebRequest), session/sign-in, WebSocket client
Assets/Scripts/Core/     app bootstrap, tweens, settings, synthesised sound effects
Assets/Scripts/UI/       design tokens, UI builder helpers, navigation, modals, toasts, shared widgets
Assets/Editor/           first-open project setup and art import settings
Assets/Resources/Art/    generated PNGs     Assets/Resources/Fonts/  Boogaloo, Fredoka, Source Code Pro (OFL)
Tools/                   generate_art.py, the script that draws the art (python3 + numpy + Pillow)
```

## Changing the look

* Colours and fonts: `Assets/Scripts/UI/Theme.cs`.
* Pictures: edit `Tools/generate_art.py` and run `python3 Tools/generate_art.py` from this folder,
  or replace any PNG in `Assets/Resources/Art` with your own art of the same name.
* Sounds: drop a clip in `Assets/Resources/Audio/` named `dice`, `hop`, `capture`, `home`, `win`, `lose`,
  `turn`, `six`, `coin`, `click`, `pop`, `tick` or `error` to replace the built-in one.
  A clip named `music` is played as a loop (the Music switch turns it off).

## Not done yet

* Real-money coin bundles: the server has no purchases, so the store only sells items for coins.
* Push notifications for room invites (they show on Home when you open it).
* Background music: there is a switch and a hook, but no music file.
* Tablets and landscape: the layout is made for portrait phones.
