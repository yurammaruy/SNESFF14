using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using SnesInFF14.Emulation;

namespace SnesInFF14.Windows;

public sealed class EmulatorWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    private readonly Configuration config;
    private readonly Emulator emulator;
    private readonly InputBridge input;
    private readonly ITextureProvider textures;
    private readonly FileDialogManager dialogs = new();

    // Texturas antigas ficam numa fila curta antes do Dispose, para não destruir uma textura que ainda está
    // referenciada pelo draw list do frame corrente.
    private readonly Queue<IDalamudTextureWrap> retired = new();
    private IDalamudTextureWrap? texture;
    private long frameVersion;
    private byte[]? frameBuffer;
    private int frameW, frameH;

    private readonly List<string> roms = new();
    private DateTime lastRomScan = DateTime.MinValue;

    private readonly IUiBuilder uiBuilder;
    private bool menuOpen;
    private bool pausedByMenu;
    private int menuOpenedFrame = -1;
    private bool romPage;
    private int romScroll;

    private bool pausedByMinimize;
    private bool stylePushed;
    private bool volumeDirty;
    private string? toast;
    private DateTime toastUntil = DateTime.MinValue;
    private string? lastMessageSeen;

    private bool capturing;
    private bool showSettings;
    private string coreStatus = string.Empty;
    private bool downloading;

    public EmulatorWindow(Plugin plugin, Configuration config, Emulator emulator, InputBridge input, ITextureProvider textures, IUiBuilder uiBuilder)
        : base("SNES###SnesInFF14Main", ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoNav)
    {
        this.plugin = plugin;
        this.config = config;
        this.emulator = emulator;
        this.input = input;
        this.textures = textures;
        this.uiBuilder = uiBuilder;

        // Esc é do emulador (minimiza); o Dalamud não deve fechar a janela com ele.
        this.RespectCloseHotkey = false;

        this.Size = new Vector2(940, 750);
        this.SizeCondition = ImGuiCond.FirstUseEver;
        this.SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(340, 300) };
    }

    public bool Capturing
    {
        get => this.capturing;
        set
        {
            this.capturing = value;
            if (!value)
            {
                this.input.Rebinding = null;
            }
        }
    }

    public override void PreDraw()
    {
        var flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoCollapse;
        if (!this.showSettings)
        {
            flags |= ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
        }

        this.Flags = flags;

        // Sem moldura do ImGui: a TV é desenhada à mão e a janela fica sem margem interna.
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, this.showSettings ? new Vector2(16f, 16f) * ImGuiHelpers.GlobalScale : Vector2.Zero);
        this.stylePushed = true;
    }

    public override void PostDraw()
    {
        if (this.stylePushed)
        {
            ImGui.PopStyleVar();
            this.stylePushed = false;
        }
    }

    public override void OnOpen()
    {
        if (this.pausedByMinimize)
        {
            this.emulator.Paused = false;
            this.pausedByMinimize = false;
        }
    }

    public override void OnClose()
    {
        // Fechar = minimizar: o jogo fica pausado e mudo; o ícone flutuante leva de volta.
        this.Capturing = false;
        this.menuOpen = false;
        this.pausedByMenu = false;
        if (this.emulator.IsRunning)
        {
            this.emulator.Paused = true;
            this.pausedByMinimize = true;
        }

        this.emulator.Audio.Muted = true;
    }

    /// <summary>Esc ou botão da TV: devolve teclado ao FFXIV, pausa, silencia e mostra o ícone no canto.</summary>
    public void Minimize()
    {
        this.Capturing = false;
        this.menuOpen = false;
        this.IsOpen = false;
    }

    /// <summary>Clique no ícone minimizado: abre a TV e volta a capturar o teclado.</summary>
    public void Restore()
    {
        this.IsOpen = true;
        if (this.emulator.IsRunning)
        {
            this.showSettings = false;
            this.Capturing = true;
            this.Toast("Esc minimiza o jogo");
        }
    }

    public override void Draw()
    {
        this.dialogs.Draw();

        var focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);

        if (this.capturing)
        {
            // Só um clique do mouse fora da janela devolve o teclado ao jogo por foco.
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !ImGui.IsWindowHovered(ImGuiHoveredFlags.RootAndChildWindows))
            {
                this.Capturing = false;
            }
            else if (!focused)
            {
                ImGui.SetWindowFocus();
                focused = true;
            }
        }

        this.emulator.Audio.Volume = this.config.Volume;
        this.emulator.Audio.Muted = this.config.MuteWhenUnfocused && !focused;

        var mask = this.input.Poll(this.capturing && this.emulator.IsRunning, out var exit);
        if (exit)
        {
            this.Minimize();
        }

        this.emulator.SetInput(mask);

        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        var winPos = ImGui.GetWindowPos();
        var winSize = ImGui.GetWindowSize();

        this.DrawTvBody(draw, winPos, winSize, Math.Clamp(this.config.WindowOpacity, 0.2f, 1f), scale);
        this.DrawDragHandle(draw, winPos, winSize, scale);

        if (this.showSettings)
        {
            ImGui.SetCursorPos(new Vector2(16f, 26f) * scale);
            if (ImGui.Button("< Voltar"))
            {
                this.showSettings = false;
            }

            ImGui.Separator();
            this.DrawSettings();
            return;
        }

        this.DrawScreen(winPos, winSize, scale);
    }

    private const float TopMargin = 22f;
    private const float SideMargin = 14f;
    private const float StripHeight = 34f;

    private static uint Col(float r, float g, float b, float a = 1f) => ImGui.GetColorU32(new Vector4(r, g, b, a));

    private void DrawTvBody(ImDrawListPtr draw, Vector2 pos, Vector2 size, float opacity, float scale)
    {
        var rounding = 18f * scale;
        draw.AddRectFilled(pos, pos + size, Col(0.075f, 0.082f, 0.11f, opacity), rounding);
        draw.AddRect(pos + new Vector2(1f, 1f), pos + size - new Vector2(1f, 1f), Col(0.26f, 0.28f, 0.40f, opacity), rounding, ImDrawFlags.None, 2f);
    }

    /// <summary>Faixa superior da moldura: arrastar daqui move a janela (não há barra de título).</summary>
    private void DrawDragHandle(ImDrawListPtr draw, Vector2 pos, Vector2 size, float scale)
    {
        var h = TopMargin * scale;
        ImGui.SetCursorScreenPos(pos);
        ImGui.InvisibleButton("##drag", new Vector2(size.X, h));
        if (ImGui.IsItemActive())
        {
            ImGui.SetWindowPos(ImGui.GetWindowPos() + ImGui.GetIO().MouseDelta);
        }

        // três pontinhos de "pegada"
        var c = pos + new Vector2(size.X * 0.5f, h * 0.5f + 1f);
        for (var i = -1; i <= 1; i++)
        {
            draw.AddCircleFilled(c + new Vector2(i * 7f * scale, 0f), 1.8f * scale, Col(0.45f, 0.48f, 0.6f, 0.9f));
        }
    }

    private void DrawScreen(Vector2 winPos, Vector2 winSize, float scale)
    {
        this.UpdateTexture();

        var playing = this.emulator.IsRunning && this.texture != null && this.frameW > 0;
        if (!playing)
        {
            // Sem jogo: o menu fica sempre à mostra (ver menuVisible abaixo).
            this.menuOpen = false;
            this.pausedByMenu = false;
        }
        else if (this.menuOpen && !this.pausedByMenu)
        {
            this.emulator.Paused = true; // menu aberto = jogo pausado (não perde progresso)
            this.pausedByMenu = true;
        }
        else if (!this.menuOpen && this.pausedByMenu)
        {
            this.emulator.Paused = false;
            this.pausedByMenu = false;
        }

        var draw = ImGui.GetWindowDrawList();
        var margin = SideMargin * scale;
        var wellMin = winPos + new Vector2(margin, TopMargin * scale);
        var wellMax = winPos + winSize - new Vector2(margin, margin + (StripHeight * scale));
        var wellSize = wellMax - wellMin;
        if (wellSize.X < 60f || wellSize.Y < 60f)
        {
            return;
        }

        // Moldura dourada e "poço" preto da tela de tubo.
        var amber = Col(0.91f, 0.70f, 0.23f);
        draw.AddRect(wellMin - new Vector2(3f, 3f) * scale, wellMax + new Vector2(3f, 3f) * scale, amber, 14f * scale, ImDrawFlags.None, 2.5f * scale);
        draw.AddRectFilled(wellMin, wellMax, Col(0f, 0f, 0f), 11f * scale);

        // Tamanho da tela: mantém a proporção do SNES dentro do poço.
        var avail = wellSize - new Vector2(10f, 10f) * scale;
        var rows = playing ? this.frameH : 224;
        var cols = playing ? this.frameW : 256;
        var aspect = this.emulator.AspectRatio;
        var size = new Vector2(avail.X, avail.X / aspect);
        if (size.Y > avail.Y)
        {
            size = new Vector2(avail.Y * aspect, avail.Y);
        }

        // Escala inteira: cada pixel do jogo vira N x N pixels da tela (imagem mais nítida).
        if (this.config.IntegerScale && rows > 0)
        {
            var steps = Math.Floor(size.Y / rows);
            if (steps >= 1)
            {
                size = new Vector2((float)(steps * rows * aspect), (float)(steps * rows));
            }
        }

        if (size.X < 8f || size.Y < 8f)
        {
            return;
        }

        var pos = wellMin + ((wellSize - size) * 0.5f);
        ImGui.SetCursorScreenPos(pos);
        if (playing)
        {
            ImGui.Image(this.texture!.Handle, size);
        }
        else
        {
            ImGui.InvisibleButton("##screen", size);
        }

        if (playing && ImGui.IsItemClicked(ImGuiMouseButton.Left) && !this.menuOpen && !this.capturing)
        {
            this.menuOpen = true;
            this.romPage = false;
            this.menuOpenedFrame = ImGui.GetFrameCount();
        }

        var menuVisible = !playing || this.menuOpen;
        if (menuVisible)
        {
            this.DrawOsd(draw, pos, size, playing);
        }

        this.DrawToast(draw, pos, size);

        if (this.config.CrtEnabled)
        {
            this.DrawCrt(draw, pos, size, rows, cols);
        }

        // Vidro da TV: cantos arredondados, brilho suave no alto e borda de captura.
        var radius = 12f * scale;
        RoundCorners(draw, pos, pos + size, radius, Col(0f, 0f, 0f));
        var gloss = Col(1f, 1f, 1f, 0.07f);
        var clear = Col(1f, 1f, 1f, 0f);
        draw.AddRectFilledMultiColor(pos, new Vector2(pos.X + size.X, pos.Y + (size.Y * 0.32f)), gloss, gloss, clear, clear);

        if (this.capturing)
        {
            draw.AddRect(pos, pos + size, 0xFF3CC8FF, radius, ImDrawFlags.None, 2f);
        }

        this.DrawControlStrip(draw, winPos, winSize, wellMin, wellMax, playing, scale);
    }

    /// <summary>Faixa de baixo da TV: LED de estado, volume e três botões (menu, opções, minimizar).</summary>
    private void DrawControlStrip(ImDrawListPtr draw, Vector2 winPos, Vector2 winSize, Vector2 wellMin, Vector2 wellMax, bool playing, float scale)
    {
        var cy = wellMax.Y + (((SideMargin + StripHeight) * scale) * 0.5f);

        // LED: verde = teclado no emulador, âmbar = jogo rodando, vermelho apagado = parado
        var led = this.capturing ? new Vector4(0.30f, 1f, 0.42f, 1f)
            : playing ? new Vector4(1f, 0.75f, 0.2f, 1f)
            : new Vector4(0.55f, 0.16f, 0.12f, 1f);
        var ledPos = new Vector2(wellMin.X + (12f * scale), cy);
        draw.AddCircleFilled(ledPos, 8f * scale, ImGui.GetColorU32(new Vector4(led.X, led.Y, led.Z, 0.18f)));
        draw.AddCircleFilled(ledPos, 5f * scale, ImGui.GetColorU32(led));

        // Volume (clicar/arrastrar na barra)
        draw.AddText(new Vector2(wellMin.X + (30f * scale), cy - (ImGui.GetTextLineHeight() * 0.5f)), Col(0.55f, 0.58f, 0.7f), "VOL");
        var bx = wellMin.X + (62f * scale);
        var sq = 13f * scale;
        var gap = 9f * scale;
        var rightEdge = wellMax.X - (3f * (sq + gap)) + gap;
        var bw = Math.Clamp(rightEdge - bx - (16f * scale), 36f * scale, 170f * scale);

        ImGui.SetCursorScreenPos(new Vector2(bx, cy - (9f * scale)));
        ImGui.InvisibleButton("##vol", new Vector2(bw, 18f * scale));
        if (ImGui.IsItemActive())
        {
            var v = Math.Clamp((ImGui.GetIO().MousePos.X - bx) / bw, 0f, 1f);
            this.config.Volume = v;
            this.volumeDirty = true;
        }
        else if (this.volumeDirty && ImGui.IsItemDeactivated())
        {
            this.volumeDirty = false;
            this.plugin.SaveConfig();
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("Volume");
        }

        var barMin = new Vector2(bx, cy - (4f * scale));
        var barMax = new Vector2(bx + bw, cy + (4f * scale));
        draw.AddRectFilled(barMin, barMax, Col(0.13f, 0.14f, 0.19f), 4f * scale);
        draw.AddRectFilled(barMin, new Vector2(bx + (bw * Math.Clamp(this.config.Volume, 0f, 1f)), barMax.Y), Col(0.95f, 0.72f, 0.22f), 4f * scale);
        draw.AddRect(barMin, barMax, Col(0.30f, 0.32f, 0.44f), 4f * scale, ImDrawFlags.None, 1f);

        // Botões quadrados à direita: MENU (âmbar), OPCOES (azul), MINIMIZAR (cinza)
        var buttons = new (string Tip, Vector4 Color, Action Action)[]
        {
            (playing ? "Menu" : "Escolher jogo", new Vector4(0.95f, 0.72f, 0.22f, 1f), () =>
            {
                if (playing)
                {
                    this.menuOpen = !this.menuOpen;
                    this.romPage = false;
                    this.menuOpenedFrame = ImGui.GetFrameCount();
                    if (this.menuOpen)
                    {
                        this.Capturing = false;
                    }
                }
            }),
            ("Opcoes", new Vector4(0.30f, 0.55f, 0.95f, 1f), this.OpenSettings),
            (playing ? "Minimizar (Esc)" : "Fechar", new Vector4(0.50f, 0.54f, 0.64f, 1f), this.Minimize),
        };

        for (var i = 0; i < buttons.Length; i++)
        {
            var x = wellMax.X - ((buttons.Length - i) * (sq + gap)) + gap;
            var min = new Vector2(x, cy - (sq * 0.5f));
            var max = min + new Vector2(sq, sq);
            ImGui.SetCursorScreenPos(min);
            ImGui.InvisibleButton("##tvbtn" + i, new Vector2(sq, sq));
            var hovered = ImGui.IsItemHovered();
            var c = buttons[i].Color;
            draw.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4(c.X, c.Y, c.Z, hovered ? 1f : 0.78f)), 3f * scale);
            draw.AddRect(min, max, Col(0f, 0f, 0f, 0.5f), 3f * scale, ImDrawFlags.None, 1f);
            if (hovered)
            {
                ImGui.SetTooltip(buttons[i].Tip);
            }

            if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
            {
                buttons[i].Action();
            }
        }
    }

    /// <summary>Cantos arredondados do vidro: cobre os cantos com triângulos pretos (sem depender de AddImageRounded).</summary>
    private static void RoundCorners(ImDrawListPtr draw, Vector2 min, Vector2 max, float r, uint color)
    {
        const int Segments = 8;

        void Corner(Vector2 corner, Vector2 center, float start)
        {
            var prev = center + (new Vector2(MathF.Cos(start), MathF.Sin(start)) * r);
            for (var i = 1; i <= Segments; i++)
            {
                var a = start + (MathF.PI * 0.5f * i / Segments);
                var p = center + (new Vector2(MathF.Cos(a), MathF.Sin(a)) * r);
                draw.AddTriangleFilled(corner, prev, p, color);
                prev = p;
            }
        }

        Corner(min, min + new Vector2(r, r), MathF.PI);
        Corner(new Vector2(max.X, min.Y), new Vector2(max.X - r, min.Y + r), 1.5f * MathF.PI);
        Corner(max, max - new Vector2(r, r), 0f);
        Corner(new Vector2(min.X, max.Y), new Vector2(min.X + r, max.Y - r), 0.5f * MathF.PI);
    }

    public void Toast(string text)
    {
        this.toast = Ascii(text).ToUpperInvariant();
        this.toastUntil = DateTime.UtcNow.AddSeconds(3.2);
    }

    private static string Ascii(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Mensagens curtas (ex.: "ESTADO SALVO") aparecem como texto de TV no canto da tela.</summary>
    private void DrawToast(ImDrawListPtr draw, Vector2 pos, Vector2 size)
    {
        var msg = this.emulator.LastMessage;
        if (msg != null && msg != this.lastMessageSeen)
        {
            this.lastMessageSeen = msg;
            this.Toast(msg);
        }

        if (this.toast == null || DateTime.UtcNow > this.toastUntil)
        {
            return;
        }

        IDisposable? font = null;
        if (this.uiBuilder.MonoFontHandle.Available)
        {
            font = this.uiBuilder.MonoFontHandle.Push();
        }

        try
        {
            var text = Fit(this.toast, size.X - 28f);
            var p = pos + new Vector2(14f, size.Y - ImGui.GetTextLineHeight() - 14f);
            OsdText(draw, p, text, Col(0.55f, 1f, 0.6f));
        }
        finally
        {
            font?.Dispose();
        }
    }

    /// <summary>
    /// Efeito de TV de tubo sobre a imagem: linhas de varredura alinhadas às linhas do jogo,
    /// grade entre pixels e escurecimento nas bordas. Tudo por draw list, sem shader.
    /// </summary>
    private void DrawCrt(ImDrawListPtr draw, Vector2 pos, Vector2 size, int rows, int cols)
    {
        rows = Math.Max(1, rows);
        cols = Math.Max(1, cols);
        var rowH = size.Y / rows;
        var colW = size.X / cols;

        // Linhas de varredura: escurece a parte de baixo de cada linha do jogo (só se houver pixels sobrando).
        var scan = Math.Clamp(this.config.CrtScanlines, 0f, 1f);
        if (scan > 0.01f && rowH >= 2f)
        {
            var color = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, scan * 0.85f));
            var thickness = Math.Max(1f, rowH * 0.4f);
            for (var y = 0; y < rows; y++)
            {
                var y1 = pos.Y + ((y + 1) * rowH);
                draw.AddRectFilled(new Vector2(pos.X, y1 - thickness), new Vector2(pos.X + size.X, y1), color);
            }
        }

        // Grade vertical entre os pixels do jogo.
        var grid = Math.Clamp(this.config.CrtPixelGrid, 0f, 1f);
        if (grid > 0.01f && colW >= 2f)
        {
            var color = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, grid * 0.6f));
            for (var x = 1; x < cols; x++)
            {
                var x1 = pos.X + (x * colW);
                draw.AddRectFilled(new Vector2(x1 - 0.5f, pos.Y), new Vector2(x1 + 0.5f, pos.Y + size.Y), color);
            }
        }

        // Vignette: bordas mais escuras, como o vidro curvo de uma TV.
        var vig = Math.Clamp(this.config.CrtVignette, 0f, 1f);
        if (vig > 0.01f)
        {
            var edge = Math.Min(size.X, size.Y) * 0.14f;
            var dark = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, vig * 0.8f));
            var clear = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0f));
            var p2 = pos + size;

            draw.AddRectFilledMultiColor(pos, new Vector2(p2.X, pos.Y + edge), dark, dark, clear, clear);
            draw.AddRectFilledMultiColor(new Vector2(pos.X, p2.Y - edge), p2, clear, clear, dark, dark);
            draw.AddRectFilledMultiColor(pos, new Vector2(pos.X + edge, p2.Y), dark, clear, clear, dark);
            draw.AddRectFilledMultiColor(new Vector2(p2.X - edge, pos.Y), p2, clear, dark, dark, clear);
        }
    }

    private readonly record struct OsdItem(string Text, Action OnClick, bool Dim = false);

    private void DrawOsd(ImDrawListPtr draw, Vector2 pos, Vector2 size, bool playing)
    {
        // Fonte monoespaçada do Dalamud: lembra o OSD de TVs antigas. Se não estiver pronta, usa a padrão.
        IDisposable? font = null;
        if (this.uiBuilder.MonoFontHandle.Available)
        {
            font = this.uiBuilder.MonoFontHandle.Push();
        }

        try
        {
            this.DrawOsdContent(draw, pos, size, playing);
        }
        finally
        {
            font?.Dispose();
        }
    }

    private void DrawOsdContent(ImDrawListPtr draw, Vector2 pos, Vector2 size, bool playing)
    {
        var green = ImGui.GetColorU32(new Vector4(0.55f, 1f, 0.6f, 1f));
        var greenDim = ImGui.GetColorU32(new Vector4(0.33f, 0.68f, 0.4f, 1f));
        var amber = ImGui.GetColorU32(new Vector4(1f, 0.8f, 0.25f, 1f));
        var red = ImGui.GetColorU32(new Vector4(1f, 0.45f, 0.4f, 1f));
        var black = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 1f));

        var lineH = ImGui.GetTextLineHeight() * 1.5f;
        var pad = 12f;
        var boxW = Math.Min(size.X - 24f, 460f);
        var inner = boxW - (pad * 2);

        // Sem jogo, ou escolhendo outro jogo: lista de ROMs. Com jogo: menu principal.
        var showRoms = !playing || this.romPage;
        var scrolling = new List<OsdItem>();
        var footer = new List<OsdItem>();
        var notes = new List<(string Text, uint Color)>();

        if (showRoms)
        {
            if (DateTime.UtcNow - this.lastRomScan > TimeSpan.FromSeconds(2))
            {
                this.RescanRoms();
            }

            foreach (var rom in this.roms)
            {
                var path = rom;
                scrolling.Add(new OsdItem(Path.GetFileNameWithoutExtension(rom).ToUpperInvariant(), () => this.StartRom(path)));
            }

            footer.Add(new OsdItem("ABRIR ARQUIVO...", this.OpenFileDialog));
            footer.Add(new OsdItem("PASTA DE ROMS", this.OpenRomFolder));
            footer.Add(new OsdItem("OPCOES", this.OpenSettings));
            if (playing)
            {
                footer.Add(new OsdItem("< VOLTAR", () => this.romPage = false));
            }

            var coreOk = !string.IsNullOrEmpty(this.config.CorePath) && File.Exists(this.config.CorePath);
            if (!coreOk)
            {
                notes.Add(("BAIXE O CORE EM OPCOES", amber));
            }

            if (this.emulator.Error != null)
            {
                notes.Add(("ERRO: " + this.emulator.Error.ToUpperInvariant(), red));
            }

            if (this.roms.Count == 0)
            {
                notes.Add(("NENHUMA ROM NA PASTA.", greenDim));
                notes.Add(("USE \"PASTA DE ROMS\" E COPIE", greenDim));
                notes.Add(("SEUS ARQUIVOS .SFC / .SMC", greenDim));
            }
        }
        else
        {
            notes.Add(("ESC MINIMIZA O JOGO", greenDim));
            scrolling.Add(new OsdItem("> CONTINUAR", () =>
            {
                this.menuOpen = false;
                this.Capturing = true;
                this.Toast("Esc minimiza o jogo");
            }));
            scrolling.Add(new OsdItem("TROCAR JOGO", () =>
            {
                this.romPage = true;
                this.romScroll = 0;
            }));
            scrolling.Add(new OsdItem("SALVAR ESTADO", this.emulator.SaveState));
            scrolling.Add(new OsdItem("CARREGAR ESTADO", this.emulator.LoadState));
            scrolling.Add(new OsdItem("REINICIAR", this.emulator.Reset));
            scrolling.Add(new OsdItem("OPCOES", this.OpenSettings));
            scrolling.Add(new OsdItem("MINIMIZAR", this.Minimize));
            scrolling.Add(new OsdItem("ENCERRAR JOGO", () =>
            {
                this.emulator.Stop();
                this.menuOpen = false;
            }));
        }

        // ---- geometria da caixa
        var titleH = lineH * 2.2f;
        var notesH = notes.Count * lineH;
        var footerH = footer.Count * lineH;
        var avail = size.Y - 24f - titleH - notesH - footerH - (pad * 2);
        var maxRows = Math.Max(1, (int)(avail / lineH));
        var visible = Math.Min(scrolling.Count, maxRows);
        var boxH = titleH + notesH + (visible * lineH) + footerH + (pad * 2);
        var boxMin = pos + new Vector2((size.X - boxW) * 0.5f, Math.Max(8f, (size.Y - boxH) * 0.5f));
        var boxMax = boxMin + new Vector2(boxW, boxH);

        draw.AddRectFilled(boxMin, boxMax, ImGui.GetColorU32(new Vector4(0f, 0.02f, 0f, 0.9f)), 6f);
        draw.AddRect(boxMin, boxMax, greenDim, 6f, ImDrawFlags.None, 2f);

        var hoveringBox = ImGui.IsMouseHoveringRect(boxMin, boxMax);
        if (hoveringBox && showRoms && ImGui.GetIO().MouseWheel != 0f)
        {
            this.romScroll -= Math.Sign(ImGui.GetIO().MouseWheel);
        }

        this.romScroll = showRoms ? Math.Clamp(this.romScroll, 0, Math.Max(0, scrolling.Count - visible)) : 0;

        // ---- título
        var y = boxMin.Y + pad;
        var title = "SNES IN FF14";
        var tw = ImGui.CalcTextSize(title).X;
        OsdText(draw, new Vector2(boxMin.X + ((boxW - tw) * 0.5f), y), title, green);
        y += lineH;
        var sub = playing ? "-- MENU --" : "-- ESCOLHA UM JOGO --";
        var sw = ImGui.CalcTextSize(sub).X;
        OsdText(draw, new Vector2(boxMin.X + ((boxW - sw) * 0.5f), y), sub, greenDim);
        y += lineH * 1.2f;

        foreach (var (text, color) in notes)
        {
            var nt = Fit(text, inner);
            var nw = ImGui.CalcTextSize(nt).X;
            OsdText(draw, new Vector2(boxMin.X + ((boxW - nw) * 0.5f), y), nt, color);
            y += lineH;
        }

        // ---- itens (clique executa depois do desenho para não alterar listas em uso)
        Action? pending = null;
        var clicked = ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.GetFrameCount() != this.menuOpenedFrame;

        void Row(OsdItem item, float rowY)
        {
            var min = new Vector2(boxMin.X + pad, rowY);
            var max = new Vector2(boxMax.X - pad, rowY + lineH);
            var hovered = ImGui.IsMouseHoveringRect(min, max);
            if (hovered)
            {
                draw.AddRectFilled(min, max, green, 2f);
            }

            var label = Fit(item.Text, inner - 12f);
            var textPos = new Vector2(min.X + 6f, rowY + ((lineH - ImGui.GetTextLineHeight()) * 0.5f));
            OsdText(draw, textPos, label, hovered ? black : (item.Dim ? greenDim : green), glow: !hovered);

            if (hovered && clicked)
            {
                pending = item.OnClick;
            }
        }

        for (var i = 0; i < visible; i++)
        {
            Row(scrolling[this.romScroll + i], y);
            y += lineH;
        }

        if (showRoms && this.romScroll > 0)
        {
            OsdText(draw, new Vector2(boxMax.X - pad - 12f, boxMin.Y + pad + (lineH * 2.2f) + (notesH)), "^", amber);
        }

        if (showRoms && this.romScroll + visible < scrolling.Count)
        {
            OsdText(draw, new Vector2(boxMax.X - pad - 12f, y - lineH + 2f), "v", amber, glow: false);
        }

        foreach (var item in footer)
        {
            Row(item, y);
            y += lineH;
        }

        pending?.Invoke();
    }

    /// <summary>Texto com leve "brilho" cromático, como em TVs de tubo.</summary>
    private static void OsdText(ImDrawListPtr draw, Vector2 p, string text, uint color, bool glow = true)
    {
        if (glow)
        {
            draw.AddText(p + new Vector2(-1f, 0f), 0x5A3030FF, text); // franja avermelhada
            draw.AddText(p + new Vector2(1f, 0f), 0x5AFFFF30, text);  // franja azulada
        }

        draw.AddText(p, color, text);
    }

    private static string Fit(string text, float maxWidth)
    {
        if (ImGui.CalcTextSize(text).X <= maxWidth)
        {
            return text;
        }

        while (text.Length > 4 && ImGui.CalcTextSize(text + "...").X > maxWidth)
        {
            text = text[..^1];
        }

        return text + "...";
    }

    private void OpenSettings()
    {
        this.showSettings = true;
        this.Capturing = false;
    }

    private void OpenFileDialog()
    {
        this.dialogs.OpenFileDialog("Escolha uma ROM de SNES", "ROMs SNES{.sfc,.smc,.fig,.swc},Todos{.*}", (ok, path) =>
        {
            if (ok && path.Count > 0)
            {
                this.StartRom(path[0]);
            }
        }, 1, this.plugin.RomDirectory);
    }

    private void RescanRoms()
    {
        this.lastRomScan = DateTime.UtcNow;
        this.roms.Clear();
        try
        {
            foreach (var file in Directory.EnumerateFiles(this.plugin.RomDirectory))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext is ".sfc" or ".smc" or ".fig" or ".swc")
                {
                    this.roms.Add(file);
                }
            }

            this.roms.Sort(StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            // Pasta inacessível: lista vazia.
        }
    }

    private void OpenRomFolder()
    {
        try
        {
            Directory.CreateDirectory(this.plugin.RomDirectory);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "\"" + this.plugin.RomDirectory + "\"",
                UseShellExecute = true,
            });
        }
        catch
        {
            // Sem explorer (ex.: Linux/Wine sem integração): o caminho continua visível na lista.
        }
    }

    private void DrawSettings()
    {
        ImGui.TextUnformatted("Core snes9x");
        var coreOk = !string.IsNullOrEmpty(this.config.CorePath) && File.Exists(this.config.CorePath);
        ImGui.TextDisabled(coreOk ? this.config.CorePath : "Não instalado.");

        using (ImRaii.Disabled(this.downloading))
        {
            if (ImGui.Button(coreOk ? "Baixar novamente" : "Baixar core do libretro"))
            {
                this.DownloadCore();
            }
        }

        if (!string.IsNullOrEmpty(this.coreStatus))
        {
            ImGui.TextWrapped(this.coreStatus);
        }

        ImGui.TextDisabled("Download de buildbot.libretro.com (core oficial). Nada é baixado sem você clicar.");
        ImGui.Separator();

        var volume = this.config.Volume;
        if (ImGui.SliderFloat("Volume", ref volume, 0f, 1f))
        {
            this.config.Volume = volume;
            this.plugin.SaveConfig();
        }

        var opacity = this.config.WindowOpacity;
        if (ImGui.SliderFloat("Opacidade da janela", ref opacity, 0.2f, 1f))
        {
            this.config.WindowOpacity = opacity;
            this.plugin.SaveConfig();
        }

        var mute = this.config.MuteWhenUnfocused;
        if (ImGui.Checkbox("Silenciar quando a janela não estiver em foco", ref mute))
        {
            this.config.MuteWhenUnfocused = mute;
            this.plugin.SaveConfig();
        }

        ImGui.Separator();
        this.DrawPictureSettings();

        ImGui.Separator();
        this.DrawBindings();
    }

    private void DrawPictureSettings()
    {
        ImGui.TextUnformatted("Imagem");

        var integer = this.config.IntegerScale;
        if (ImGui.Checkbox("Escala inteira (pixels mais nítidos)", ref integer))
        {
            this.config.IntegerScale = integer;
            this.plugin.SaveConfig();
        }

        var crt = this.config.CrtEnabled;
        if (ImGui.Checkbox("Filtro de TV de tubo (CRT)", ref crt))
        {
            this.config.CrtEnabled = crt;
            this.plugin.SaveConfig();
        }

        using (ImRaii.Disabled(!this.config.CrtEnabled))
        {
            var scan = this.config.CrtScanlines;
            if (ImGui.SliderFloat("Linhas de varredura", ref scan, 0f, 1f))
            {
                this.config.CrtScanlines = scan;
                this.plugin.SaveConfig();
            }

            var grid = this.config.CrtPixelGrid;
            if (ImGui.SliderFloat("Grade entre pixels", ref grid, 0f, 1f))
            {
                this.config.CrtPixelGrid = grid;
                this.plugin.SaveConfig();
            }

            var vig = this.config.CrtVignette;
            if (ImGui.SliderFloat("Bordas escuras", ref vig, 0f, 1f))
            {
                this.config.CrtVignette = vig;
                this.plugin.SaveConfig();
            }
        }

        ImGui.TextDisabled("Linhas e grade só aparecem com a janela grande o bastante (cada pixel do jogo com 2+ pixels de tela).");
    }

    private void DrawBindings()
    {
        ImGui.TextUnformatted("Teclado (clique para remapear; Esc cancela)");

        if (this.input.Rebinding is { } rebinding)
        {
            ImGui.TextColored(new Vector4(1f, 0.8f, 0.25f, 1f), $"Pressione uma tecla para {rebinding}...");

            ImGui.SetNextFrameWantCaptureKeyboard(true);
            if (ImGui.IsKeyPressed(ImGuiKey.Escape, false))
            {
                this.input.Rebinding = null;
            }
            else if (this.input.CaptureKey() is { } key)
            {
                this.config.KeyMap[rebinding] = key;
                this.input.Rebinding = null;
                this.plugin.SaveConfig();
            }

            return;
        }

        if (ImGui.BeginTable("binds", 2, ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("Botão SNES");
            ImGui.TableSetupColumn("Tecla");
            ImGui.TableHeadersRow();

            foreach (var button in Enum.GetValues<SnesButton>())
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(button.ToString());

                ImGui.TableNextColumn();
                this.config.KeyMap.TryGetValue(button, out var key);
                if (ImGui.Button($"{(key == ImGuiKey.None ? "(nenhuma)" : key.ToString())}##k{button}", new Vector2(-1, 0)))
                {
                    this.input.Rebinding = button;
                }
            }

            ImGui.EndTable();
        }

        if (ImGui.Button("Restaurar padrões"))
        {
            this.config.KeyMap = Configuration.DefaultKeys();
            this.plugin.SaveConfig();
        }

        ImGui.TextDisabled("Esc minimiza o emulador. Controle (gamepad) não é suportado: o FFXIV continuaria recebendo os botões.");
    }

    public void StartRom(string romPath)
    {
        if (string.IsNullOrEmpty(this.config.CorePath) || !File.Exists(this.config.CorePath))
        {
            this.showSettings = true;
            this.coreStatus = "Baixe o core antes de abrir uma ROM.";
            return;
        }

        if (this.emulator.Start(this.config.CorePath, romPath))
        {
            this.config.LastRomPath = romPath;
            this.plugin.SaveConfig();
            this.showSettings = false;
            this.menuOpen = false;
            this.romPage = false;
            this.Capturing = true;
            this.Toast("Esc minimiza o jogo");
            this.frameVersion = 0;
        }
    }

    private void DownloadCore()
    {
        this.downloading = true;
        this.coreStatus = "Baixando...";
        CoreDownloader.DownloadAsync(this.plugin.CoreDirectory).ContinueWith(t =>
        {
            this.downloading = false;
            if (t.IsFaulted)
            {
                this.coreStatus = "Falha no download: " + t.Exception?.GetBaseException().Message;
                return;
            }

            this.config.CorePath = t.Result;
            this.plugin.SaveConfig();
            this.coreStatus = "Core instalado.";
        });
    }

    private void UpdateTexture()
    {
        if (!this.emulator.TryGetFrame(ref this.frameVersion, ref this.frameBuffer, out var w, out var h) || this.frameBuffer == null)
        {
            return;
        }

        var spec = RawImageSpecification.Bgra32(w, h);
        var fresh = this.textures.CreateFromRaw(spec, this.frameBuffer.AsSpan(0, w * h * 4), "SnesInFF14.Frame");

        if (this.texture != null)
        {
            this.retired.Enqueue(this.texture);
        }

        while (this.retired.Count > 2)
        {
            this.retired.Dequeue().Dispose();
        }

        this.texture = fresh;
        this.frameW = w;
        this.frameH = h;
    }

    public void Dispose()
    {
        this.Capturing = false;
        this.texture?.Dispose();
        while (this.retired.Count > 0)
        {
            this.retired.Dequeue().Dispose();
        }
    }
}
