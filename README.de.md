<p align="center">
  <img src="assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center">[Português](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [中文](README.zh.md) · [한국어](README.ko.md)</p>

# SNES in FF14

Ein Dalamud-Plugin, das einen SNES-Emulator (libretro + snes9x) auf einem **Fernseher in der Spielwelt vor deiner Figur** ausfuehrt – zum Zeitvertreib beim Warten (Duty-Warteschlange, lange Handwerksaufgaben usw.). Alles ist ein HUD ueber dem Spiel, ohne Fenster.

> **Hinweis:** Dalamud-Plugins sind von Square Enix nicht offiziell erlaubt. Nutzung auf eigene Gefahr.
> Dieses Projekt **enthaelt keine ROMs oder BIOS-Dateien**. Verwende nur ROMs, zu deren Nutzung du berechtigt bist.

## Installation

1. Im Spiel: `/xlsettings` → Reiter **Experimental** → **Custom Plugin Repositories**.
2. Diese URL hinzufuegen und speichern:

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. `/xlplugins` oeffnen → **All Plugins**, nach **SNES in FF14** suchen und installieren.

## Benutzung

- `/snes` oeffnet/minimiert den Emulator. `/snes <ROM-Pfad>` oeffnet direkt eine ROM. `/snes pause` pausiert/setzt fort.
- Beim ersten Mal: **OPTIONEN → libretro-Core laden** (laedt die offizielle `snes9x_libretro.dll` von buildbot.libretro.com, nur auf Klick).
- Lege deine ROMs in den ROM-Ordner (wird automatisch angelegt; der Menuepunkt **ROM-ORDNER** oeffnet ihn) und waehle ein Spiel aus der Liste.
- Der Fernseher erscheint **in der Spielwelt vor deiner Figur**. In den Optionen: Abstand, Hoehe und Groesse. Die Rueckseite ist schwarz. **DREHEN** setzt den Fernseher auf die andere Seite der Figur.
- Die **Tastenleiste ist fest am unteren Bildschirmrand**, wie die Tasten eines Fernsehers: LED (Klick: Tastatur zuweisen/freigeben), Lautstaerke, **MENUE**, **OPTIONEN**, **DREHEN** und **MINIMIEREN**. Mit der Maus ueber einer Taste erscheint ihre Beschreibung.
- **Tastatur:** Waehrend der Aufnahme gehen Tasten nur an das SNES und bewegen deine Figur nicht. Ein Klick ausserhalb des HUDs gibt die Tastatur an das Spiel zurueck.
- **Esc minimiert**: pausiert, schaltet stumm und zeigt ein Gamepad-Symbol in der Ecke; Klick darauf kehrt zurueck (verschiebbar).
- **Sprache:** Standard ist Portugiesisch. Unter OPTIONEN → SPRACHE wechselst du zwischen Portugiesisch, Englisch, Japanisch, Deutsch, Franzoesisch, Chinesisch und Koreanisch.
- Spielstaende und Save-RAM liegen pro ROM im Konfigurationsordner des Plugins.

## Kompilieren

```
dotnet build SnesInFF14/SnesInFF14.csproj -c Release
```

## Version veroeffentlichen

```
git tag v0.2.2.0
git push origin v0.2.2.0
```

Der Workflow kompiliert, erstellt das Release mit `latest.zip` und aktualisiert `repo.json`.

## Lizenz

Das Plugin wird von dir unter einer Lizenz deiner Wahl verbreitet. Der snes9x-Core hat eine eigene (nicht kommerzielle) Lizenz und wird separat geladen, nicht hier weitergegeben.
