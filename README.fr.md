<p align="center">
  <img src="assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center">[Português](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [中文](README.zh.md) · [한국어](README.ko.md)</p>

# SNES in FF14

Un plugin Dalamud qui execute un emulateur SNES (libretro + snes9x) sur une **television placee dans le monde du jeu, devant votre personnage**, pour patienter (file de donjon, longs crafts, etc.). Tout est un HUD dessine sur le jeu, sans fenetre.

> **Avertissement :** les plugins Dalamud ne sont pas officiellement autorises par Square Enix. Utilisation a vos risques.
> Ce projet **ne contient ni ROM ni BIOS**. N'utilisez que des ROM dont vous avez le droit de vous servir.

## Installation

1. En jeu : `/xlsettings` → onglet **Experimental** → **Custom Plugin Repositories**.
2. Ajoutez cette URL et enregistrez :

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. Ouvrez `/xlplugins` → **All Plugins**, cherchez **SNES in FF14** et installez.

## Utilisation

- `/snes` ouvre/reduit l'emulateur. `/snes <chemin de la rom>` ouvre directement une ROM. `/snes pause` met en pause/reprend.
- Premiere fois : **OPTIONS → Telecharger le core libretro** (telecharge le `snes9x_libretro.dll` officiel depuis buildbot.libretro.com, uniquement au clic).
- Placez vos ROM dans le dossier des ROM (cree automatiquement ; l'entree **DOSSIER DES ROMS** du menu l'ouvre) et choisissez un jeu dans la liste.
- La TV apparait **dans le monde du jeu, devant votre personnage**. Dans les options : distance, hauteur et taille. L'arriere de la TV est noir. **TOURNER** place la TV de l'autre cote du personnage.
- La **barre de boutons est fixee en bas de l'ecran**, comme les boutons d'une television : LED (clic pour dedier/liberer le clavier), volume, **MENU**, **OPTIONS**, **TOURNER** et **REDUIRE**. Survolez un bouton pour voir sa description.
- **Clavier :** pendant la capture, les touches vont uniquement au SNES et ne deplacent pas votre personnage. Un clic hors du HUD rend le clavier au jeu.
- **Echap reduit** : pause, silence et une icone de manette dans le coin ; cliquez dessus pour revenir (deplacable).
- **Langue :** portugais par defaut. Dans OPTIONS → LANGUE, passez entre portugais, anglais, japonais, allemand, francais, chinois et coreen.
- Les etats sauvegardes et la save RAM sont stockes par ROM dans le dossier de configuration du plugin.

## Compiler

```
dotnet build SnesInFF14/SnesInFF14.csproj -c Release
```

## Publier une version

```
git tag v0.2.2.0
git push origin v0.2.2.0
```

Le workflow compile, cree la release avec `latest.zip` et met a jour `repo.json`.

## Licence

Le plugin est distribue par vous sous la licence de votre choix. Le core snes9x a sa propre licence (non commerciale) et est telecharge separement, non redistribue ici.
