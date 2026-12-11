<p align="center">
  <img src="assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center">[Português](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [中文](README.zh.md) · [한국어](README.ko.md)</p>

# SNES in FF14

A Dalamud plugin that runs an SNES emulator (libretro + snes9x) on a **TV inside the game world, in front of your character**, so you can pass the time while waiting (duty queues, long crafts, etc.). Everything is a HUD drawn over the game, no windows.

> **Warning:** Dalamud plugins are not officially allowed by Square Enix. Use at your own risk.
> This project **does not include ROMs or BIOS files**. Only use ROMs you have the right to use.

## Installation

1. In game: `/xlsettings` → **Experimental** tab → **Custom Plugin Repositories**.
2. Add this URL and save:

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. Open `/xlplugins` → **All Plugins**, search for **SNES in FF14** and install it.

## Usage

- `/snes` opens/minimizes the emulator. `/snes <rom path>` opens a ROM directly. `/snes pause` pauses/resumes.
- First time: **OPTIONS → Download libretro core** (downloads the official `snes9x_libretro.dll` from buildbot.libretro.com, only when you click).
- Put your ROMs in the ROM folder (created automatically; the **ROM FOLDER** menu item opens it) and pick a game from the list.
- The TV appears **in the game world, in front of your character**. In the options: distance, height and size. The back of the TV is black. **TURN** moves the TV to the opposite side of the character.
- The **button bar is fixed at the bottom of the screen**, like the buttons of a TV: LED (click to dedicate/release the keyboard), volume, **MENU**, **OPTIONS**, **TURN** and **MINIMIZE**. Hover a button to see its description.
- **Keyboard:** while capturing, keys go only to the SNES and do not move your character. Clicking outside the HUD gives the keyboard back to the game.
- **Esc minimizes**: pauses, mutes and leaves a gamepad icon in the corner; click it to return (it can be dragged).
- **Language:** Portuguese by default. In OPTIONS → LANGUAGE switch between Portuguese, English, Japanese, German, French, Chinese and Korean.
- Save states and save RAM are stored in the plugin's config folder, per ROM.

## Build

```
dotnet build SnesInFF14/SnesInFF14.csproj -c Release
```

## Publishing a release

```
git tag v0.2.2.0
git push origin v0.2.2.0
```

The workflow builds, creates the release with `latest.zip` and updates `repo.json`.

## License

The plugin is distributed by you under the license of your choice. The snes9x core has its own (non-commercial) license and is downloaded separately, not redistributed here.
