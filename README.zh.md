<p align="center">
  <img src="assets/banner.webp" alt="SNES in FF14" width="880">
</p>

<p align="center">[Português](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [中文](README.zh.md) · [한국어](README.ko.md)</p>

# SNES in FF14

一个 Dalamud 插件，在**游戏世界中角色面前的电视**上运行 SNES 模拟器（libretro + snes9x），帮助你在排队（副本匹配）或长时间制作时打发时间。所有内容都是绘制在游戏之上的 HUD，不使用窗口。

> **提示：**Dalamud 插件未获得 Square Enix 官方许可，使用风险自负。
> 本项目**不包含 ROM 或 BIOS**，请仅使用你有权使用的 ROM。

## 安装

1. 在游戏中：`/xlsettings` → **Experimental** 标签 → **Custom Plugin Repositories**。
2. 添加以下网址并保存：

   ```
   https://raw.githubusercontent.com/yurammaruy/SNESFF14/main/repo.json
   ```

3. 打开 `/xlplugins` → **All Plugins**，搜索 **SNES in FF14** 并安装。

## 使用方法

- `/snes` 打开/最小化模拟器；`/snes <ROM路径>` 直接打开 ROM；`/snes pause` 暂停/继续。
- 首次使用：**设置 → 下载 libretro 核心**（仅在你点击时，从 buildbot.libretro.com 下载官方 `snes9x_libretro.dll`）。
- 将 ROM 放入 ROM 文件夹（自动创建；菜单中的 **ROM文件夹** 可直接打开），然后在列表中选择游戏。
- 电视出现在**游戏世界中角色的前方**。可在设置中调整距离、高度和大小。电视背面为黑色。点击**换边**可将电视移到角色的另一侧。
- **按钮栏固定在屏幕底部**，就像电视下方的按键：LED（点击以专用/释放键盘）、音量、**菜单**、**设置**、**换边**、**最小化**。鼠标悬停在按钮上会显示说明。
- **键盘：**捕获期间按键只发送给 SNES，不会移动角色。点击 HUD 之外的区域会把键盘还给游戏。
- **Esc 最小化**：暂停并静音，在角落显示手柄图标；点击图标即可返回（可拖动）。
- **语言：**默认为葡萄牙语。在 设置 → 语言 中可切换葡萄牙语、英语、日语、德语、法语、中文和韩语。
- 存档进度和存档 RAM 按 ROM 保存在插件的配置文件夹中。

## 编译

```
dotnet build SnesInFF14/SnesInFF14.csproj -c Release
```

## 发布版本

```
git tag v0.2.2.0
git push origin v0.2.2.0
```

工作流会编译、创建带有 `latest.zip` 的发布，并更新 `repo.json`。

## 许可证

插件由你按所选许可证分发。snes9x 核心有自己的（非商业）许可证，需单独下载，此处不再分发。
