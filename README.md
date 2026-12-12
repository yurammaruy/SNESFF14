<p align="center">
  <img src="assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center"><a href="README.md">🇧🇷 Português</a> &nbsp;·&nbsp; <a href="docs/README.en.md">🇺🇸 English</a> &nbsp;·&nbsp; <a href="docs/README.ja.md">🇯🇵 日本語</a> &nbsp;·&nbsp; <a href="docs/README.de.md">🇩🇪 Deutsch</a> &nbsp;·&nbsp; <a href="docs/README.fr.md">🇫🇷 Français</a> &nbsp;·&nbsp; <a href="docs/README.zh.md">🇨🇳 中文</a> &nbsp;·&nbsp; <a href="docs/README.ko.md">🇰🇷 한국어</a></p>

<h1 align="center">🎮 SNES in FF14</h1>

<h3 align="center">Sua fila de duty de 40 minutos acabou de ficar curta.</h3>

<p align="center">Super Nintendo <b>dentro do Eorzea</b>, numa TV gigante parada na frente do seu personagem.</p>

<p align="center">
  <img alt="Dalamud" src="https://img.shields.io/badge/Dalamud-plugin-8A2BE2?style=for-the-badge">
  <img alt="FFXIV" src="https://img.shields.io/badge/FINAL%20FANTASY%20XIV-ready-1E90FF?style=for-the-badge">
  <img alt="SNES" src="https://img.shields.io/badge/SNES-snes9x-FF4D6D?style=for-the-badge">
  <img alt="Languages" src="https://img.shields.io/badge/languages-7-2EC4B6?style=for-the-badge">
  <a href="https://github.com/yurammaruy/SNESFF14/releases"><img alt="Release" src="https://img.shields.io/github/v/release/yurammaruy/SNESFF14?style=for-the-badge&color=F5B700"></a>
</p>

---

<p align="center">Você já ficou encarando a barra de “procurando grupo” sem poder fazer nada? Aqui você <b>joga Chrono Trigger, Zelda, Mario World, FF6</b>… enquanto o jogo procura seu grupo. Sem alt-tab, sem segunda tela, sem perder o pop da fila.</p>

```text
   ┌──────────────────────────────┐
   │  ░░░░░░░░░░░░░░░░░░░░░░░░░░  │
   │  ░░   S N E S   I N   ░░░░░  │      a TV aparece no mundo do jogo, de frente pra você
   │  ░░   F F 1 4  ★  ▶   ░░░░░  │
   │  ░░░░░░░░░░░░░░░░░░░░░░░░░░  │
   └──────────────┬───────────────┘
        [ MENU ]  [ OPTIONS ]  [ ⟲ ]  [ _ ]
                  🧍  ←  you
```

## ✨ Por que você vai querer isso

| | |
|---|---|
| 📺 **TV de verdade no mundo** | Não é janelinha: é uma TV 3D projetada à frente do personagem. Ajuste distância, altura e tamanho. O verso é preto, claro. |
| 🔄 **Botão GIRAR** | A tela apareceu do lado errado? Um clique e ela vai pro outro lado do personagem. |
| ⌨️ **Teclado só pro SNES** | Enquanto joga, suas teclas não movem o personagem. Esc minimiza, pausa e silencia na hora. |
| 🎮 **Ícone que pulsa** | Minimizou? Um mini controle fica no canto. Clicou, voltou exatamente de onde parou. |
| 💾 **Save state e save RAM** | Salve em qualquer lugar. Volte na próxima fila de onde parou. |
| 🌎 **7 idiomas** | Português (padrão), English, 日本語, Deutsch, Français, 中文 e 한국어, dentro do jogo. |

## 🚀 Instalação em 1 minuto

1. No jogo, digite `/xlsettings` → aba **Experimental** → **Custom Plugin Repositories**.
2. Cole esta URL, clique no **+** e depois no **disquete**:

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. Abra `/xlplugins` → **All Plugins** → procure **SNES in FF14** → instale. Depois, `/snes` e divirta-se.

### 🧭 Primeira vez

1. Clique em **OPÇÕES → Baixar core do libretro** (o core oficial, baixado só quando você clica).
2. Coloque suas ROMs na pasta que o menu abre (**PASTA DE ROMS**).
3. Escolha o jogo na lista e pronto.

> **💡 Dica:** Para a emulação ficar melhor, use a **câmera em primeira pessoa**: aperte **`Home`** no jogo. A TV fica à sua frente, sem o personagem atrapalhando.

## 🕹️ Controles padrão

| Botão SNES | Tecla |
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

### 🔘 A barra de botões (fixa embaixo da tela)

- **LED**: clique para dedicar/soltar o teclado
- **VOL**: volume
- **MENU**: trocar jogo, salvar/carregar estado, reiniciar
- **OPÇÕES**: TV (distância/altura/tamanho), teclas, idioma
- **GIRAR**: passa a TV para o outro lado do personagem
- **MINIMIZAR**: igual ao Esc

## ❓ Perguntas rápidas

<details>
<summary><b>Vem com jogos?</b></summary>

Não. O plugin **não inclui ROMs nem BIOS**. Use ROMs que você tem direito de usar.

</details>

<details>
<summary><b>Dá pra levar ban?</b></summary>

Plugins Dalamud não são oficialmente permitidos pela Square Enix. O risco é seu, como em qualquer plugin.

</details>

<details>
<summary><b>A TV apareceu espelhada ou do lado errado.</b></summary>

Em OPÇÕES use **GIRAR TELA**, **ESPELHAR IMAGEM** ou **INVERTER IMAGEM**.

</details>

<details>
<summary><b>Funciona com controle?</b></summary>

O jogo de SNES é controlado só pelo teclado, por enquanto.

</details>

## 💜 Agradecimentos

Este plugin só existe graças ao trabalho de muita gente:

- **[Snes9x](https://github.com/snes9xgit/snes9x)**: o emulador de SNES que roda dentro do plugin. Obrigado a toda a equipe de desenvolvedores, que mantém o projeto há décadas.
- **[libretro / RetroArch](https://www.libretro.com)**: a API de cores e a build oficial do `snes9x_libretro`.
- **[NAudio](https://github.com/naudio/NAudio)** (Mark Heath): a saída de áudio.
- **[Dalamud](https://github.com/goatcorp/Dalamud)** e **[XIVLauncher](https://github.com/goatcorp/FFXIVQuickLauncher)** (goatcorp): a base de todos os plugins do FFXIV.

<sub>O core Snes9x tem licença própria (não comercial) e é baixado direto da fonte oficial, nunca redistribuído aqui.</sub>

---

<p align="center"><sub>Feito com 💜 por <a href="https://github.com/yurammaruy">yurammaruy</a> para quem odeia esperar fila.</sub></p>
