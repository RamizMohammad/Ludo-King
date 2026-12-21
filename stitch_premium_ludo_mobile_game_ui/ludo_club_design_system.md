---
name: "Ludo Club — Tactile Arcade"
description: "Playful, tactile 3D-inspired 2D casual mobile game design system for Ludo Club, built around the four traditional Ludo player colors, rounded typography, and crisp arcade depth."
---

# Ludo Club — Design System

## Overview

Ludo Club is a competitive, social, and joyful mobile board game designed to feel like a flagship Google Play Store casual hit. The visual language blends **Tactile / Skeuomorphic** arcade polish—bouncy 3D-beveled buttons, glossy game tokens, soft ambient elevation, and crisp rounded cards—with clean **Modern Casual** information hierarchy so the board and active turn always command attention.

- **Brand Personality:** Fun, competitive, social, friendly, exciting.
- **Target Platform:** Android mobile (`390px` portrait primary viewport), designed for effortless one-handed play.
- **Visual Direction:** Light, airy `#F5F6FC` canvas with `#171D35` Deep Navy ink and the four iconic Ludo player hues—Royal Blue, Vibrant Red, Sunshine Yellow, and Emerald Green—used consistently across player badges, board quadrants, tokens, and rewards.

## Colors

The palette preserves the exact Ludo Club brand and traditional four-player colors verbatim while pairing them with contrast-compliant tonal spreads for surfaces, containers, borders, and accessible text.

- **Brand & Player Colors:** `royal-blue` (`#356AE6`), `vibrant-red` (`#F04452`), `sunshine-yellow` (`#FFCA42`), `emerald-green` (`#22B879`), `deep-navy` (`#171D35`), and `app-bg` (`#F5F6FC`).
- **Semantic Roles:** `primary` (`#1555D1`) and `on-primary` (`#FFFFFF`) anchor primary actions; `secondary` (`#BA1830`) and `emerald-dark` (`#006D44`) provide high-contrast text/icon states; `sunshine-yellow` always pairs with dark `#251A00` or `#171D35` ink.

```yaml
colors:
  royal-blue: "#356AE6"
  on-royal-blue: "#FFFFFF"
  royal-blue-tint: "#EEF0FF"
  royal-blue-deep: "#003EA6"
  vibrant-red: "#F04452"
  on-vibrant-red: "#410008"
  vibrant-red-tint: "#FFEDEC"
  vibrant-red-deep: "#BA1830"
  sunshine-yellow: "#FFCA42"
  on-sunshine-yellow: "#251A00"
  sunshine-yellow-tint: "#FFEFD2"
  sunshine-yellow-deep: "#775A00"
  emerald-green: "#22B879"
  on-emerald-green: "#002111"
  emerald-green-tint: "#C0FFD7"
  emerald-green-deep: "#006D44"
  deep-navy: "#171D35"
  on-deep-navy: "#FFFFFF"
  app-bg: "#F5F6FC"
  light:
    primary: "#1555D1"
    on-primary: "#FFFFFF"
    primary-container: "#DBE1FF"
    on-primary-container: "#00174A"
    secondary: "#BA1830"
    on-secondary: "#FFFFFF"
    secondary-container: "#FFDAD9"
    on-secondary-container: "#410008"
    tertiary: "#967200"
    on-tertiary: "#070707"
    tertiary-container: "#FFDF9A"
    on-tertiary-container: "#251A00"
    success: "#006D44"
    on-success: "#FFFFFF"
    error: "#BA1A1A"
    on-error: "#FFFFFF"
    surface: "#F5F6FC"
    on-surface: "#171D35"
    surface-container-lowest: "#FFFFFF"
    surface-container-low: "#EEF0FF"
    surface-container: "#E6E9F8"
    surface-container-high: "#DDE1FF"
    on-surface-variant: "#434654"
    outline: "#737685"
    outline-variant: "#C3C6D6"
```

## Typography

Ludo Club pairs **Boogaloo** for expressive, arcade-style display headlines with **Fredoka** for rounded, bold, highly readable UI labels and body copy, and **Source Code Pro** for room codes, timers, and tabular stats.

```yaml
typography:
  display-lg:
    fontFamily: "Boogaloo"
    fontSize: 44px
    fontWeight: 400
    lineHeight: 48px
    letterSpacing: 0.5px
  display-lg-mobile:
    fontFamily: "Boogaloo"
    fontSize: 32px
    fontWeight: 400
    lineHeight: 36px
    letterSpacing: 0.25px
  headline-lg:
    fontFamily: "Fredoka"
    fontSize: 36px
    fontWeight: 700
    lineHeight: 42px
    letterSpacing: -0.25px
  headline-lg-mobile:
    fontFamily: "Fredoka"
    fontSize: 26px
    fontWeight: 700
    lineHeight: 32px
    letterSpacing: -0.2px
  headline-md:
    fontFamily: "Fredoka"
    fontSize: 22px
    fontWeight: 700
    lineHeight: 28px
    letterSpacing: 0px
  title-lg:
    fontFamily: "Fredoka"
    fontSize: 18px
    fontWeight: 600
    lineHeight: 24px
    letterSpacing: 0px
  title-md:
    fontFamily: "Fredoka"
    fontSize: 16px
    fontWeight: 600
    lineHeight: 22px
    letterSpacing: 0px
  body-md:
    fontFamily: "Fredoka"
    fontSize: 14px
    fontWeight: 500
    lineHeight: 20px
    letterSpacing: 0px
  label-lg:
    fontFamily: "Fredoka"
    fontSize: 15px
    fontWeight: 700
    lineHeight: 20px
    letterSpacing: 0.2px
  label-sm:
    fontFamily: "Fredoka"
    fontSize: 12px
    fontWeight: 600
    lineHeight: 16px
    letterSpacing: 0.3px
  mono-md:
    fontFamily: "Source Code Pro"
    fontSize: 14px
    fontWeight: 700
    lineHeight: 20px
    letterSpacing: 0.5px
```

## Layout & Spacing

Mobile-first `390px` portrait layout with an `8px` base rhythm (`4px` micro-step). Page content uses `16px` horizontal padding (`page-margin`), `12px`–`16px` card gaps, and generous bottom clearance above the persistent `72px` bottom navigation bar.

```yaml
spacing:
  gutter-xs: 4px
  gutter-sm: 8px
  gutter-md: 16px
  gutter-lg: 24px
  gutter-xl: 32px
  section: 24px
  page-margin: 16px
```

## Elevation & Depth

Tactile arcade depth without heavy clutter or glassmorphism:
- **Cards & Containers:** Crisp white `#FFFFFF` (`light-surface-container-lowest`) surfaces with subtle `1px` `light-outline-variant` borders and soft downward ambient shadows (`0 6px 16px rgba(23, 29, 53, 0.08)`).
- **3D-Inspired Interactive Controls:** Primary action buttons, dice, and Ludo tokens use a solid bottom-lip bezel (`border-b-4`) and soft top highlight to feel physically pressable.
- **No excessive glassmorphism:** Avoid heavy `backdrop-blur` across cards; use clean solid surfaces and a simple `bg-deep-navy/70` scrim for modal overlays.

## Shapes

Friendly, plump rounded geometry throughout. Cards use `20px` (`lg`) or `24px` (`xl`), buttons use `16px` (`md`) or `full` pills, and the Ludo board cells use crisp `4px` (`sm`) corners inside a `20px` (`lg`) framed board.

```yaml
rounded:
  sm: 6px
  DEFAULT: 12px
  md: 16px
  lg: 20px
  xl: 24px
  full: 9999px
```

## Motion & Micro-interaction

Snappy, springy arcade responsiveness. Button presses compress `2px` downward in `100ms`; dice tumbles and token hops use energetic ease-out curves; modals scale in smoothly in `220ms`.

```yaml
motion:
  press:
    duration: 100ms
    delay: 0ms
    timingFunction: ease-out
  surface-enter:
    duration: 220ms
    delay: 0ms
    timingFunction: cubic-bezier(0.2, 0.9, 0.3, 1.1)
  dice-roll:
    duration: 360ms
    delay: 0ms
    timingFunction: cubic-bezier(0.2, 0.8, 0.2, 1)
```

## Voice & Content Strategy

- **Tone:** Energetic, welcoming, playful, and clear. Short punchy prompts ("Ready to Play?", "Your Turn!", "Roll a 6!").
- **Capitalization:** Title Case for screen headers, mode names, and primary CTAs; Sentence case for helper copy and descriptions.
- **Numbers:** Tabular numerals (`tabular-nums`) for coins, XP, ranks, win rates, and turn timers.

## Components

Component implementations live as individual HTML sticker sheet files in
`components/`. Each file contains the canonical, styled HTML components with
`<!-- COMPONENT: name -->` comment markers. Read each file before use.

- **Avatar** → `@components/avatar.html` — `avatar-image`, `avatar-editable`
- **Badge** → `@components/badge.html` — `badge-numeric`, `badge-dot`
- **Button** → `@components/button.html` — `button-primary`, `button-icon`, `button-with-icon`
- **Card** → `@components/card.html` — `card-elevated`, `card-action`, `card-interactive`, `card-interactive-2`
- **Modal** → `@components/modal.html` — `modal-standard`, `modal-alert`, `modal-drawer`
