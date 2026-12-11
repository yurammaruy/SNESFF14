<p align="center">
  <img src="assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center">[Português](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [中文](README.zh.md) · [한국어](README.ko.md)</p>

# SNES in FF14

SNESエミュレーター（libretro + snes9x）を、**ゲーム内のキャラクターの前に置いたテレビ**で動かすDalamudプラグインです。デューティ待ちや長いクラフト中の暇つぶしに。すべてゲーム画面に描画されるHUDで、ウィンドウは使いません。

> **注意:** Dalamudプラグインはスクウェア・エニックスの公式許可を受けていません。自己責任でご利用ください。
> 本プロジェクトには**ROMもBIOSも含まれません**。使用する権利のあるROMのみをご利用ください。

## インストール

1. ゲーム内で `/xlsettings` → **Experimental** タブ → **Custom Plugin Repositories**。
2. 次のURLを追加して保存します：

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. `/xlplugins` → **All Plugins** で **SNES in FF14** を検索してインストールします。

## 使い方

- `/snes` でエミュレーターを開く/最小化。`/snes <ROMのパス>` でROMを直接開く。`/snes pause` で一時停止/再開。
- 初回：**設定 → libretroコアをダウンロード**（buildbot.libretro.com から公式の `snes9x_libretro.dll` を、クリックしたときだけ取得します）。
- ROMはROMフォルダに入れます（自動作成。メニューの **ROMフォルダ** で開けます）。リストからゲームを選びます。
- テレビは**ゲーム世界のキャラクターの前**に表示されます。設定で距離・高さ・サイズを変更できます。テレビの裏側は黒です。**反対側**ボタンでテレビをキャラクターの反対側に移します。
- **ボタンバーは画面下部に固定**され、テレビの下のボタンのように並びます：LED（クリックでキーボードの専用/解除）、音量、**メニュー**、**設定**、**反対側**、**最小化**。ボタンにマウスを乗せると説明が表示されます。
- **キーボード：**キャプチャ中はキー入力がSNES専用になり、キャラクターは動きません。HUDの外をクリックするとキーボードがゲームに戻ります。
- **Esc で最小化**：一時停止・ミュートし、隅にゲームパッドのアイコンを表示します。クリックで復帰（ドラッグで移動可能）。
- **言語：**既定はポルトガル語です。設定 → 言語で、ポルトガル語・英語・日本語・ドイツ語・フランス語・中国語・韓国語を切り替えられます。
- ステートセーブとセーブRAMは、ROMごとにプラグインの設定フォルダに保存されます。

## ビルド

```
dotnet build SnesInFF14/SnesInFF14.csproj -c Release
```

## リリースの公開

```
git tag v0.2.2.0
git push origin v0.2.2.0
```

ワークフローがビルドし、`latest.zip` 付きのリリースを作成して `repo.json` を更新します。

## ライセンス

プラグインは任意のライセンスで配布できます。snes9xコアには独自の（非商用）ライセンスがあり、別途ダウンロードされ、ここでは再配布されません。
