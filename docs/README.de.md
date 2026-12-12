<p align="center">
  <img src="../assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center"><a href="../README.md">🇧🇷 Português</a> &nbsp;·&nbsp; <a href="README.en.md">🇺🇸 English</a> &nbsp;·&nbsp; <a href="README.ja.md">🇯🇵 日本語</a> &nbsp;·&nbsp; <a href="README.de.md">🇩🇪 Deutsch</a> &nbsp;·&nbsp; <a href="README.fr.md">🇫🇷 Français</a> &nbsp;·&nbsp; <a href="README.zh.md">🇨🇳 中文</a> &nbsp;·&nbsp; <a href="README.ko.md">🇰🇷 한국어</a></p>

<h1 align="center">🎮 SNES in FF14</h1>

<h3 align="center">Deine 40-Minuten-Duty-Warteschlange wird gerade kurz.</h3>

<p align="center">Super Nintendo <b>mitten in Eorzea</b> – auf einem riesigen Fernseher direkt vor deiner Figur.</p>

<p align="center">
  <img alt="Dalamud" src="https://img.shields.io/badge/Dalamud-plugin-8A2BE2?style=for-the-badge">
  <img alt="FFXIV" src="https://img.shields.io/badge/FINAL%20FANTASY%20XIV-ready-1E90FF?style=for-the-badge">
  <img alt="SNES" src="https://img.shields.io/badge/SNES-snes9x-FF4D6D?style=for-the-badge">
  <img alt="Languages" src="https://img.shields.io/badge/languages-7-2EC4B6?style=for-the-badge">
  <a href="https://github.com/yurammaruy/SNESFF14/releases"><img alt="Release" src="https://img.shields.io/github/v/release/yurammaruy/SNESFF14?style=for-the-badge&color=F5B700"></a>
</p>

---

<p align="center">Schon mal auf den Balken „Gruppe wird gesucht“ gestarrt und konntest nichts tun? Hier <b>spielst du Chrono Trigger, Zelda, Mario World, FF6</b> … waehrend das Spiel deine Gruppe sucht. Kein Alt-Tab, kein zweiter Bildschirm, kein verpasster Queue-Pop.</p>

```text
   ┌──────────────────────────────┐
   │  ░░░░░░░░░░░░░░░░░░░░░░░░░░  │
   │  ░░   S N E S   I N   ░░░░░  │      der Fernseher erscheint in der Spielwelt, dir zugewandt
   │  ░░   F F 1 4  ★  ▶   ░░░░░  │
   │  ░░░░░░░░░░░░░░░░░░░░░░░░░░  │
   └──────────────┬───────────────┘
        [ MENU ]  [ OPTIONS ]  [ ⟲ ]  [ _ ]
                  🧍  ←  you
```

## ✨ Darum wirst du es lieben

| | |
|---|---|
| 📺 **Echter Fernseher in der Welt** | Kein Fensterchen, sondern ein 3D-Fernseher vor deiner Figur. Abstand, Hoehe und Groesse einstellbar. Die Rueckseite ist schwarz. |
| 🔄 **Knopf DREHEN** | Bildschirm auf der falschen Seite? Ein Klick, und er springt auf die andere Seite der Figur. |
| ⌨️ **Tastatur nur fuers SNES** | Beim Spielen bewegen deine Tasten die Figur nicht. Esc minimiert, pausiert und schaltet stumm. |
| 🎮 **Pulsierendes Symbol** | Minimiert? Ein kleines Gamepad wartet in der Ecke. Klick – und du bist genau dort, wo du warst. |
| 💾 **Spielstaende speichern** | Speichere ueberall und mach in der naechsten Warteschlange weiter. |
| 🌎 **7 Sprachen** | Portugiesisch (Standard), English, 日本語, Deutsch, Français, 中文 und 한국어 direkt im Spiel. |

## 🚀 Installation in 1 Minute

1. Im Spiel `/xlsettings` → Reiter **Experimental** → **Custom Plugin Repositories**.
2. Diese URL einfuegen, auf **+** und dann auf die **Diskette** klicken:

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. `/xlplugins` oeffnen → **All Plugins** → **SNES in FF14** suchen → installieren. Dann `/snes` und los.

### 🧭 Beim ersten Mal

1. **OPTIONEN → libretro-Core laden** klicken (offizieller Core, nur auf Klick).
2. ROMs in den Ordner legen, den das Menue oeffnet (**ROM-ORDNER**).
3. Spiel aus der Liste waehlen – fertig.

> **💡 Tipp:** Fuer die beste Emulation nutze die **Ego-Perspektive**: Druecke im Spiel **`Pos1` (Home)**. Der Fernseher steht direkt vor dir, ohne dass die Figur im Weg ist.

## 🕹️ Standard-Steuerung

| SNES-Taste | Taste |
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

### 🔘 Die Tastenleiste (fest am unteren Bildschirmrand)

- **LED**: Klick, um die Tastatur zuzuweisen/freizugeben
- **VOL**: Lautstaerke
- **MENUE**: Spiel wechseln, Status speichern/laden, Neustart
- **OPTIONEN**: TV (Abstand/Hoehe/Groesse), Tasten, Sprache
- **DREHEN**: TV auf die andere Seite der Figur
- **MINIMIEREN**: wie Esc

## ❓ Kurze Fragen

<details>
<summary><b>Sind Spiele dabei?</b></summary>

Nein. Das Plugin **enthaelt keine ROMs oder BIOS-Dateien**. Nutze nur ROMs, zu deren Nutzung du berechtigt bist.

</details>

<details>
<summary><b>Kann ich gebannt werden?</b></summary>

Dalamud-Plugins sind von Square Enix nicht offiziell erlaubt. Das Risiko traegst du, wie bei jedem Plugin.

</details>

<details>
<summary><b>Der Fernseher ist gespiegelt oder auf der falschen Seite.</b></summary>

In den OPTIONEN: **BILDSCHIRM DREHEN**, **BILD SPIEGELN** oder **BILD KOPFUEBER**.

</details>

<details>
<summary><b>Geht es mit Gamepad?</b></summary>

Das SNES-Spiel wird vorerst nur per Tastatur gesteuert.

</details>

## 💜 Danke

Dieses Plugin gibt es nur dank der Arbeit vieler Menschen:

- **[Snes9x](https://github.com/snes9xgit/snes9x)**: der SNES-Emulator im Plugin. Danke an das gesamte Entwicklerteam, das ihn seit Jahrzehnten pflegt.
- **[libretro / RetroArch](https://www.libretro.com)**: die Core-API und der offizielle `snes9x_libretro`-Build.
- **[NAudio](https://github.com/naudio/NAudio)** (Mark Heath): Audioausgabe.
- **[Dalamud](https://github.com/goatcorp/Dalamud)** und **[XIVLauncher](https://github.com/goatcorp/FFXIVQuickLauncher)** (goatcorp): die Grundlage aller FFXIV-Plugins.

<sub>Der Snes9x-Core hat eine eigene (nicht kommerzielle) Lizenz und wird direkt von der offiziellen Quelle geladen, nie hier weitergegeben.</sub>

---

<p align="center"><sub>Mit 💜 gemacht von <a href="https://github.com/yurammaruy">yurammaruy</a> fuer alle, die Warteschlangen hassen.</sub></p>
