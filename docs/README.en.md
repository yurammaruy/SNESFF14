<p align="center">
  <img src="../assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center"><a href="../README.md">🇧🇷 Português</a> &nbsp;·&nbsp; <a href="README.en.md">🇺🇸 English</a> &nbsp;·&nbsp; <a href="README.ja.md">🇯🇵 日本語</a> &nbsp;·&nbsp; <a href="README.de.md">🇩🇪 Deutsch</a> &nbsp;·&nbsp; <a href="README.fr.md">🇫🇷 Français</a> &nbsp;·&nbsp; <a href="README.zh.md">🇨🇳 中文</a> &nbsp;·&nbsp; <a href="README.ko.md">🇰🇷 한국어</a></p>

<h1 align="center">🎮 SNES in FF14</h1>

<h3 align="center">Your 40-minute duty queue just got short.</h3>

<p align="center">Super Nintendo <b>inside Eorzea</b>, on a giant TV standing right in front of your character.</p>

<p align="center">
  <img alt="Dalamud" src="https://img.shields.io/badge/Dalamud-plugin-8A2BE2?style=for-the-badge">
  <img alt="FFXIV" src="https://img.shields.io/badge/FINAL%20FANTASY%20XIV-ready-1E90FF?style=for-the-badge">
  <img alt="SNES" src="https://img.shields.io/badge/SNES-snes9x-FF4D6D?style=for-the-badge">
  <img alt="Languages" src="https://img.shields.io/badge/languages-7-2EC4B6?style=for-the-badge">
  <a href="https://github.com/yurammaruy/SNESFF14/releases"><img alt="Release" src="https://img.shields.io/github/v/release/yurammaruy/SNESFF14?style=for-the-badge&color=F5B700"></a>
</p>

---

<p align="center">Ever stared at the “Searching for party” bar with nothing to do? Here you <b>play Chrono Trigger, Zelda, Mario World, FF6</b>… while the game finds your party. No alt-tab, no second screen, no missing the queue pop.</p>

```text
   ┌──────────────────────────────┐
   │  ░░░░░░░░░░░░░░░░░░░░░░░░░░  │
   │  ░░   S N E S   I N   ░░░░░  │      the TV shows up in the game world, facing you
   │  ░░   F F 1 4  ★  ▶   ░░░░░  │
   │  ░░░░░░░░░░░░░░░░░░░░░░░░░░  │
   └──────────────┬───────────────┘
        [ MENU ]  [ OPTIONS ]  [ ⟲ ]  [ _ ]
                  🧍  ←  you
```

## ✨ Why you'll want this

| | |
|---|---|
| 📺 **A real TV in the world** | Not a little window: a 3D TV projected in front of your character. Tweak distance, height and size. The back is black, of course. |
| 🔄 **TURN button** | Screen on the wrong side? One click and it jumps to the other side of your character. |
| ⌨️ **Keyboard just for the SNES** | While playing, your keys don't move the character. Esc minimizes, pauses and mutes instantly. |
| 🎮 **Pulsing icon** | Minimized? A tiny gamepad waits in the corner. Click it and you're back exactly where you left off. |
| 💾 **Save states and save RAM** | Save anywhere. Pick up from the same spot in your next queue. |
| 🌎 **7 languages** | Português (default), English, 日本語, Deutsch, Français, 中文 and 한국어, right in the game. |

## 🚀 Install in 1 minute

1. In game, type `/xlsettings` → **Experimental** tab → **Custom Plugin Repositories**.
2. Paste this URL, click **+**, then the **floppy disk**:

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. Open `/xlplugins` → **All Plugins** → search **SNES in FF14** → install. Then `/snes` and have fun.

### 🧭 First time

1. Click **OPTIONS → Download libretro core** (the official core, downloaded only when you click).
2. Put your ROMs in the folder the menu opens (**ROM FOLDER**).
3. Pick a game from the list and go.

> **💡 Tip:** For the best emulation, use the **first-person camera**: press **`Home`** in game. The TV stays right in front of you, with no character in the way.

## 🕹️ Default controls

| SNES button | Key |
|---|---|
| ↑ ↓ ← → | `↑ ↓ ← →` |
| A | `X` |
| B | `Z` |
| X | `S` |
| Y | `A` |
| L | `Q` |
| R | `W` |
| Start | `Enter` |
| Select | `Right Shift` |

### 🔘 The button bar (fixed at the bottom of the screen)

- **LED**: click to dedicate/release the keyboard
- **VOL**: volume
- **MENU**: change game, save/load state, reset
- **OPTIONS**: TV (distance/height/size), keys, language
- **TURN**: moves the TV to the other side of the character
- **MINIMIZE**: same as Esc

## ❓ Quick questions

<details>
<summary><b>Does it come with games?</b></summary>

No. The plugin **includes no ROMs or BIOS**. Use ROMs you have the right to use.

</details>

<details>
<summary><b>Can I get banned?</b></summary>

Dalamud plugins are not officially allowed by Square Enix. The risk is yours, as with any plugin.

</details>

<details>
<summary><b>The TV is mirrored or on the wrong side.</b></summary>

In OPTIONS use **TURN SCREEN**, **MIRROR IMAGE** or **FLIP IMAGE**.

</details>

<details>
<summary><b>Does it work with a gamepad?</b></summary>

The SNES game is keyboard-only for now.

</details>

## 💜 Thanks

This plugin only exists thanks to the work of many people:

- **[Snes9x](https://github.com/snes9xgit/snes9x)**: the SNES emulator running inside the plugin. Thank you to the whole developer team that has maintained it for decades.
- **[libretro / RetroArch](https://www.libretro.com)**: the core API and the official `snes9x_libretro` build.
- **[NAudio](https://github.com/naudio/NAudio)** (Mark Heath): audio output.
- **[Dalamud](https://github.com/goatcorp/Dalamud)** and **[XIVLauncher](https://github.com/goatcorp/FFXIVQuickLauncher)** (goatcorp): the foundation of every FFXIV plugin.

<sub>The Snes9x core has its own (non-commercial) license and is downloaded straight from the official source, never redistributed here.</sub>

---

<p align="center"><sub>Made with 💜 by <a href="https://github.com/yurammaruy">yurammaruy</a> for people who hate waiting in queues.</sub></p>
