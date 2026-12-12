<p align="center">
  <img src="../assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center"><a href="../README.md">🇧🇷 Português</a> &nbsp;·&nbsp; <a href="README.en.md">🇺🇸 English</a> &nbsp;·&nbsp; <a href="README.ja.md">🇯🇵 日本語</a> &nbsp;·&nbsp; <a href="README.de.md">🇩🇪 Deutsch</a> &nbsp;·&nbsp; <a href="README.fr.md">🇫🇷 Français</a> &nbsp;·&nbsp; <a href="README.zh.md">🇨🇳 中文</a> &nbsp;·&nbsp; <a href="README.ko.md">🇰🇷 한국어</a></p>

<h1 align="center">🎮 SNES in FF14</h1>

<h3 align="center">40分のデュティ待ちが、あっという間に。</h3>

<p align="center">エオルゼアの中でスーファミ。<b>キャラの目の前の巨大テレビ</b>で遊べます。</p>

<p align="center">
  <img alt="Dalamud" src="https://img.shields.io/badge/Dalamud-plugin-8A2BE2?style=for-the-badge">
  <img alt="FFXIV" src="https://img.shields.io/badge/FINAL%20FANTASY%20XIV-ready-1E90FF?style=for-the-badge">
  <img alt="SNES" src="https://img.shields.io/badge/SNES-snes9x-FF4D6D?style=for-the-badge">
  <img alt="Languages" src="https://img.shields.io/badge/languages-7-2EC4B6?style=for-the-badge">
  <a href="https://github.com/yurammaruy/SNESFF14/releases"><img alt="Release" src="https://img.shields.io/github/v/release/yurammaruy/SNESFF14?style=for-the-badge&color=F5B700"></a>
</p>

---

<p align="center">「パーティ募集中」のバーをただ眺めていませんか？ ここでは待っている間に<b>クロノ・トリガー、ゼルダ、マリオワールド、FF6</b>が遊べます。Alt+Tabも別モニターも不要。マッチ成立も見逃しません。</p>

```text
   ┌──────────────────────────────┐
   │  ░░░░░░░░░░░░░░░░░░░░░░░░░░  │
   │  ░░   S N E S   I N   ░░░░░  │      テレビはゲーム世界の中、あなたの正面に現れます
   │  ░░   F F 1 4  ★  ▶   ░░░░░  │
   │  ░░░░░░░░░░░░░░░░░░░░░░░░░░  │
   └──────────────┬───────────────┘
        [ MENU ]  [ OPTIONS ]  [ ⟲ ]  [ _ ]
                  🧍  ←  you
```

## ✨ こんなところが嬉しい

| | |
|---|---|
| 📺 **世界の中に本物のテレビ** | 小さなウィンドウではなく、キャラの前に投影される3Dテレビ。距離・高さ・サイズを調整でき、裏側は真っ黒です。 |
| 🔄 **「反対側」ボタン** | 画面が逆側に出ても、ワンクリックでキャラの反対側へ。 |
| ⌨️ **キーボードはSNES専用** | プレイ中はキャラが動きません。Escで即・最小化、一時停止、ミュート。 |
| 🎮 **脈打つアイコン** | 最小化しても隅に小さなコントローラーが待機。クリックで続きから再開。 |
| 💾 **ステートセーブ対応** | どこでもセーブ。次の待ち時間に続きから。 |
| 🌎 **7言語対応** | ポルトガル語（既定）、English、日本語、Deutsch、Français、中文、한국어をゲーム内で切り替え。 |

## 🚀 1分でインストール

1. ゲーム内で `/xlsettings` → **Experimental** タブ → **Custom Plugin Repositories**。
2. このURLを貼り付け、**+**、続けて**フロッピー**をクリック：

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. `/xlplugins` → **All Plugins** で **SNES in FF14** を検索してインストール。あとは `/snes` で遊ぶだけ。

### 🧭 初回のみ

1. **設定 → libretroコアをダウンロード**（公式コアをクリック時のみ取得）。
2. メニューの **ROMフォルダ** で開くフォルダにROMを入れます。
3. リストからゲームを選んでスタート。

> **💡 ヒント:** **一人称視点**にするとエミュレーションが見やすくなります。ゲーム内で **`Home`** キーを押してください。キャラクターが邪魔にならず、テレビが目の前に表示されます。

## 🕹️ 既定の操作

| SNESボタン | キー |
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

### 🔘 ボタンバー（画面下に固定）

- **LED**：クリックでキーボードの専用/解除
- **VOL**：音量
- **メニュー**：ゲーム変更、ステート保存/読込、リセット
- **設定**：テレビ（距離/高さ/サイズ）、キー、言語
- **反対側**：テレビをキャラの反対側へ
- **最小化**：Escと同じ

## ❓ よくある質問

<details>
<summary><b>ゲームは付いていますか？</b></summary>

いいえ。**ROMもBIOSも含まれません**。使用権のあるROMのみをお使いください。

</details>

<details>
<summary><b>BANされますか？</b></summary>

DalamudプラグインはスクウェアEnixの公式許可を受けていません。自己責任でご利用ください。

</details>

<details>
<summary><b>テレビが反転・逆側に出ます。</b></summary>

設定の **反対側**、**画像を左右反転**、**画像を上下反転** をお試しください。

</details>

<details>
<summary><b>ゲームパッドは使えますか？</b></summary>

現在、SNESの操作はキーボードのみです。

</details>

## 💜 謝辞

このプラグインは、多くの方々の仕事のおかげで成り立っています：

- **[Snes9x](https://github.com/snes9xgit/snes9x)**：プラグイン内で動くSNESエミュレーター。長年開発を続ける開発チームの皆さんに感謝します。
- **[libretro / RetroArch](https://www.libretro.com)**：コアAPIと公式の `snes9x_libretro` ビルド。
- **[NAudio](https://github.com/naudio/NAudio)**（Mark Heath）：音声出力。
- **[Dalamud](https://github.com/goatcorp/Dalamud)** と **[XIVLauncher](https://github.com/goatcorp/FFXIVQuickLauncher)**（goatcorp）：すべてのFFXIVプラグインの土台。

<sub>Snes9xコアには独自の（非商用）ライセンスがあり、公式の配布元から直接ダウンロードされます。ここでは再配布していません。</sub>

---

<p align="center"><sub>待ち時間が嫌いな人のために、<a href="https://github.com/yurammaruy">yurammaruy</a> が 💜 を込めて制作。</sub></p>
