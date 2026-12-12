<p align="center">
  <img src="../assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center"><a href="../README.md">🇧🇷 Português</a> &nbsp;·&nbsp; <a href="README.en.md">🇺🇸 English</a> &nbsp;·&nbsp; <a href="README.ja.md">🇯🇵 日本語</a> &nbsp;·&nbsp; <a href="README.de.md">🇩🇪 Deutsch</a> &nbsp;·&nbsp; <a href="README.fr.md">🇫🇷 Français</a> &nbsp;·&nbsp; <a href="README.zh.md">🇨🇳 中文</a> &nbsp;·&nbsp; <a href="README.ko.md">🇰🇷 한국어</a></p>

<h1 align="center">🎮 SNES in FF14</h1>

<h3 align="center">40分钟的副本排队，一下就变短了。</h3>

<p align="center">艾欧泽亚里的超级任天堂——<b>角色面前的巨大电视</b>。</p>

<p align="center">
  <img alt="Dalamud" src="https://img.shields.io/badge/Dalamud-plugin-8A2BE2?style=for-the-badge">
  <img alt="FFXIV" src="https://img.shields.io/badge/FINAL%20FANTASY%20XIV-ready-1E90FF?style=for-the-badge">
  <img alt="SNES" src="https://img.shields.io/badge/SNES-snes9x-FF4D6D?style=for-the-badge">
  <img alt="Languages" src="https://img.shields.io/badge/languages-7-2EC4B6?style=for-the-badge">
  <a href="https://github.com/yurammaruy/SNESFF14/releases"><img alt="Release" src="https://img.shields.io/github/v/release/yurammaruy/SNESFF14?style=for-the-badge&color=F5B700"></a>
</p>

---

<p align="center">盯着“正在寻找队伍”的进度条却什么都做不了？现在你可以在等待时玩<b>《时空之轮》、《塞尔达》、《马里奥世界》、《FF6》</b>……无需 Alt+Tab，无需副屏，也不会错过匹配成功。</p>

```text
   ┌──────────────────────────────┐
   │  ░░░░░░░░░░░░░░░░░░░░░░░░░░  │
   │  ░░   S N E S   I N   ░░░░░  │      电视出现在游戏世界中，正对着你
   │  ░░   F F 1 4  ★  ▶   ░░░░░  │
   │  ░░░░░░░░░░░░░░░░░░░░░░░░░░  │
   └──────────────┬───────────────┘
        [ MENU ]  [ OPTIONS ]  [ ⟲ ]  [ _ ]
                  🧍  ←  you
```

## ✨ 你会爱上它的理由

| | |
|---|---|
| 📺 **世界里的真电视** | 不是小窗口，而是投影在角色面前的 3D 电视。可调距离、高度和大小，背面是黑色的。 |
| 🔄 **“换边”按钮** | 画面出现在错误的一侧？点一下就移到角色的另一侧。 |
| ⌨️ **键盘专供 SNES** | 游玩时按键不会移动角色。Esc 立即最小化、暂停并静音。 |
| 🎮 **会呼吸的图标** | 最小化后角落会有个小手柄。点击即可从原处继续。 |
| 💾 **随时存档** | 随处存档，下次排队接着玩。 |
| 🌎 **7 种语言** | 葡萄牙语（默认）、English、日本語、Deutsch、Français、中文、한국어，游戏内即可切换。 |

## 🚀 1 分钟安装

1. 游戏内输入 `/xlsettings` → **Experimental** 标签 → **Custom Plugin Repositories**。
2. 粘贴此网址，点击 **+**，再点击**软盘**图标：

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. 打开 `/xlplugins` → **All Plugins** → 搜索 **SNES in FF14** → 安装。然后输入 `/snes` 开玩。

### 🧭 首次使用

1. 点击 **设置 → 下载 libretro 核心**（官方核心，仅在点击时下载）。
2. 把 ROM 放进菜单打开的文件夹（**ROM文件夹**）。
3. 在列表中选择游戏，开始！

> **💡 小提示:** 为获得更好的模拟效果，请使用**第一人称视角**：在游戏中按 **`Home`** 键。电视就在你眼前，不会被角色挡住。

## 🕹️ 默认按键

| SNES 按钮 | 按键 |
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

### 🔘 按钮栏（固定在屏幕底部）

- **LED**：点击以专用/释放键盘
- **VOL**：音量
- **菜单**：换游戏、存读档、重置
- **设置**：电视（距离/高度/大小）、按键、语言
- **换边**：把电视移到角色另一侧
- **最小化**：等同于 Esc

## ❓ 常见问题

<details>
<summary><b>自带游戏吗？</b></summary>

不带。插件**不包含 ROM 或 BIOS**，请仅使用你有权使用的 ROM。

</details>

<details>
<summary><b>会被封号吗？</b></summary>

Dalamud 插件未获 Square Enix 官方许可，风险自负，与任何插件一样。

</details>

<details>
<summary><b>电视镜像了或在错误的一侧。</b></summary>

在设置中使用 **换边**、**镜像图像** 或 **上下翻转图像**。

</details>

<details>
<summary><b>能用手柄吗？</b></summary>

目前 SNES 游戏仅支持键盘操作。

</details>

## 💜 致谢

这个插件离不开许多人的工作：

- **[Snes9x](https://github.com/snes9xgit/snes9x)**：插件内运行的 SNES 模拟器。感谢数十年来持续维护它的整个开发团队。
- **[libretro / RetroArch](https://www.libretro.com)**：核心 API 及官方 `snes9x_libretro` 构建。
- **[NAudio](https://github.com/naudio/NAudio)**（Mark Heath）：音频输出。
- **[Dalamud](https://github.com/goatcorp/Dalamud)** 与 **[XIVLauncher](https://github.com/goatcorp/FFXIVQuickLauncher)**（goatcorp）：所有 FFXIV 插件的基础。

<sub>Snes9x 核心有自己的（非商业）许可证，直接从官方来源下载，此处不再分发。</sub>

---

<p align="center"><sub>由 <a href="https://github.com/yurammaruy">yurammaruy</a> 用 💜 制作，献给讨厌排队的人。</sub></p>
