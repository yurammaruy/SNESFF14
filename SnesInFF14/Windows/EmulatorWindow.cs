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
using Dalamud.Plugin.Services;
using SnesInFF14.Emulation;

namespace SnesInFF14.Windows;

/// <summary>A TV é um HUD: tudo é desenhado direto sobre o jogo (foreground draw list), sem janela do Dalamud/ImGui.</summary>
public sealed class EmulatorWindow : IDisposable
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
    private bool volumeDirty;
    private string? toast;
    private DateTime toastUntil = DateTime.MinValue;
    private string? lastMessageSeen;

    private bool capturing;
    private int settingsScroll;
    private bool settingsDirty;
    private string coreStatus = string.Empty;
    private bool downloading;

    private readonly WorldTv world;

    // Tudo aqui é HUD (sem janela): barra de controles, menu e opções são painéis 2D; a TV é projetada no mundo.
    private bool isOpen;
    private bool barDragging;
    private bool volDrag;
    private Vector2 barPos;
    private bool barPlaced;
    private bool optionsOpen;
    private Vector2 hudMin;
    private Vector2 hudMax;
    private Vector2 barMin;
    private Vector2 barMax;
    private Vector2 menuBoxMin;
    private Vector2 menuBoxMax;

    private const float BarW = 540f;
    private const float BarH = 46f;

    public EmulatorWindow(Plugin plugin, Configuration config, Emulator emulator, InputBridge input, ITextureProvider textures, IUiBuilder uiBuilder, WorldTv world)
    {
        this.plugin = plugin;
        this.config = config;
        this.emulator = emulator;
        this.input = input;
        this.textures = textures;
        this.uiBuilder = uiBuilder;
        this.world = world;

        if (config.BarPlaced)
        {
            this.barPos = new Vector2(config.BarX, config.BarY);
            this.barPlaced = true;
        }
    }

    public bool IsOpen
    {
        get => this.isOpen;
        set
        {
            if (this.isOpen == value)
            {
                return;
            }

            this.isOpen = value;
            if (value)
            {
                this.OnOpen();
            }
            else
            {
                this.OnClose();
            }
        }
    }

    public void Toggle() => this.IsOpen = !this.IsOpen;

    /// <summary>Abre a TV e o HUD de opções (usado pelo botão "Settings" do Dalamud).</summary>
    public void ShowOptions()
    {
        this.IsOpen = true;
        this.optionsOpen = true;
    }

    /// <summary>Teste de "mouse sobre o retângulo" feito à mão (o do ImGui recorta pela janela atual, que aqui não existe).</summary>
    private static bool Over(Vector2 min, Vector2 max)
    {
        var m = ImGui.GetIO().MousePos;
        return m.X >= min.X && m.X < max.X && m.Y >= min.Y && m.Y < max.Y;
    }

    private bool MouseOverHud() => this.optionsOpen && Over(this.hudMin, this.hudMax);

    private bool MouseOverUi() =>
        this.MouseOverHud() || Over(this.barMin, this.barMax) || (this.menuBoxMax.X > this.menuBoxMin.X && Over(this.menuBoxMin, this.menuBoxMax));

    public bool Capturing
    {
        get => this.capturing;
        set
        {
            this.capturing = value;
            if (!value)
            {
                this.input.Rebinding = null;
                this.input.Release(); // devolve o controle ao jogo assim que o emulador solta a captura
            }
        }
    }

    /// <summary>Guarda a posição da barra de controles.</summary>
    public void CommitPlacement()
    {
        if (!this.barPlaced)
        {
            return;
        }

        this.config.BarPlaced = true;
        this.config.BarX = this.barPos.X;
        this.config.BarY = this.barPos.Y;
    }

    /// <summary>"Girar tela": passa a TV para o lado oposto do personagem (e volta).</summary>
    public void TurnTv()
    {
        this.config.TvSide = !this.config.TvSide;
        this.plugin.SaveConfig();
        this.Toast(this.config.TvSide ? "TV: atras do personagem" : "TV: na frente do personagem");
    }

    private void OnOpen()
    {
        if (this.pausedByMinimize)
        {
            this.emulator.Paused = false;
            this.pausedByMinimize = false;
        }
    }

    private void OnClose()
    {
        // Fechar = minimizar: o jogo fica pausado e mudo; o ícone flutuante leva de volta.
        this.Capturing = false;
        this.menuOpen = false;
        this.pausedByMenu = false;
        this.barDragging = false;
        this.volDrag = false;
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
            this.Capturing = true;
            this.Toast("Esc minimiza o jogo");
        }
    }

    public void Draw()
    {
        this.dialogs.Draw();
        if (!this.isOpen)
        {
            this.barDragging = false;
            this.volDrag = false;
            return;
        }

        var scale = ImGuiHelpers.GlobalScale;
        var vp = ImGuiHelpers.MainViewport;
        var vpPos = vp.Pos;
        var vpSize = vp.Size;
        var barSize = new Vector2(BarW * scale, BarH * scale);

        if (!this.barPlaced)
        {
            this.barPos = new Vector2(vpPos.X + ((vpSize.X - barSize.X) * 0.5f), vpPos.Y + (24f * scale));
            this.barPlaced = true;
        }

        this.barPos = new Vector2(
            Math.Clamp(this.barPos.X, vpPos.X, Math.Max(vpPos.X, vpPos.X + vpSize.X - barSize.X)),
            Math.Clamp(this.barPos.Y, vpPos.Y, Math.Max(vpPos.Y, vpPos.Y + vpSize.Y - barSize.Y)));
        this.barMin = this.barPos;
        this.barMax = this.barPos + barSize;

        // Mouse sobre o HUD: o clique não passa para o jogo.
        var overUi = this.MouseOverUi();
        if (overUi || this.barDragging || this.volDrag)
        {
            ImGui.SetNextFrameWantCaptureMouse(true);
        }

        // Um clique fora do HUD devolve o teclado ao jogo.
        if (this.capturing && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !overUi)
        {
            this.Capturing = false;
        }

        this.emulator.Audio.Volume = this.config.Volume;
        this.emulator.Audio.Muted = this.config.MuteWhenUnfocused && !(this.capturing || overUi || this.barDragging || this.volDrag);

        var mask = this.input.Poll(this.capturing && this.emulator.IsRunning, out var exit);
        if (exit)
        {
            this.Minimize();
            this.emulator.SetInput(0);
            return;
        }

        this.emulator.SetInput(mask);
        this.UpdateTexture();

        var playing = this.emulator.IsRunning && this.texture != null && this.frameW > 0;
        if (!playing)
        {
            this.menuOpen = false;
            this.pausedByMenu = false;
        }
        else
        {
            // Menu aberto pausa o jogo; fechar devolve (se foi o menu que pausou).
            if (this.menuOpen && !this.pausedByMenu && !this.emulator.Paused)
            {
                this.emulator.Paused = true;
                this.pausedByMenu = true;
            }
            else if (!this.menuOpen && this.pausedByMenu)
            {
                this.emulator.Paused = false;
                this.pausedByMenu = false;
            }
        }

        var draw = ImGui.GetForegroundDrawList();

        // A TV no mundo.
        var aspect = Math.Clamp(this.emulator.AspectRatio, 1.2f, 2f);
        this.world.Draw(draw, playing ? this.texture : null, aspect, playing && this.emulator.Paused ? 0.35f : 0f);

        // Barra de controles (arrastável) e painéis.
        this.DrawBar(draw, this.barPos, barSize, scale);

        var menuVisible = !playing || this.menuOpen;
        this.menuBoxMin = this.menuBoxMax = Vector2.Zero;
        if (menuVisible)
        {
            var mw = Math.Min(560f * scale, vpSize.X - 20f);
            var mx = Math.Clamp(this.barPos.X + ((barSize.X - mw) * 0.5f), vpPos.X + 6f, Math.Max(vpPos.X + 6f, vpPos.X + vpSize.X - mw - 6f));
            var my = this.barPos.Y + barSize.Y + (8f * scale);
            var mh = Math.Max(160f, vpPos.Y + vpSize.Y - my - (20f * scale));
            this.DrawOsd(draw, new Vector2(mx, my), new Vector2(mw, Math.Min(mh, 560f * scale)), playing);
        }

        var toastY = menuVisible ? vpPos.Y + vpSize.Y - (150f * scale) : this.barPos.Y + barSize.Y + (2f * scale);
        this.DrawToast(draw, new Vector2(this.barPos.X, toastY), new Vector2(barSize.X, 48f * scale));

        this.DrawOptionsHud(this.barPos, barSize, scale);
    }

    private static uint Col(float r, float g, float b, float a = 1f) => ImGui.GetColorU32(new Vector4(r, g, b, a));

    /// <summary>Barra de controles: LED, volume e os botões (menu, opções, girar tela, minimizar).</summary>
    private void DrawBar(ImDrawListPtr draw, Vector2 pos, Vector2 size, float scale)
    {
        var end = pos + size;
        var r = 12f * scale;
        var a = Math.Clamp(this.config.WindowOpacity, 0.2f, 1f);

        draw.AddRectFilled(pos, end, Col(0.12f, 0.105f, 0.10f, 0.96f * a), r);
        draw.AddRect(pos + new Vector2(1f, 1f), end - new Vector2(1f, 1f), Col(0.80f, 0.62f, 0.22f, a), r, ImDrawFlags.None, 1.6f * scale);
        draw.AddRect(pos + new Vector2(4f, 4f) * scale, end - (new Vector2(4f, 4f) * scale), Col(0.42f, 0.37f, 0.33f, 0.45f * a), r - (3f * scale), ImDrawFlags.None, 1f * scale);

        var cy = pos.Y + (size.Y * 0.5f);
        var clicked = ImGui.IsMouseClicked(ImGuiMouseButton.Left);

        // Alça de arrastar (pontinhos à esquerda).
        var gripMin = pos;
        var gripMax = new Vector2(pos.X + (24f * scale), end.Y);
        var gripOver = Over(gripMin, gripMax);
        for (var i = 0; i < 3; i++)
        {
            for (var j = -1; j <= 1; j++)
            {
                draw.AddCircleFilled(new Vector2(pos.X + ((9f + (i * 5f)) * scale), cy + (j * 7f * scale)), 1.4f * scale, Col(0.62f, 0.55f, 0.40f, gripOver || this.barDragging ? 1f : 0.7f));
            }
        }

        if (!this.barDragging && gripOver && clicked && !this.MouseOverHud())
        {
            this.barDragging = true;
        }

        if (this.barDragging)
        {
            if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                this.barPos += ImGui.GetIO().MouseDelta;
            }
            else
            {
                this.barDragging = false;
                this.CommitPlacement();
                this.plugin.SaveConfig();
            }
        }

        if (gripOver && !this.barDragging)
        {
            ImGui.SetTooltip("Arraste para mover");
        }

        // LED de estado.
        var running = this.emulator.IsRunning;
        var ledCol = !running ? Col(0.55f, 0.15f, 0.15f) : this.emulator.Paused ? Col(1f, 0.75f, 0.2f) : Col(0.3f, 1f, 0.45f);
        var ledPos = new Vector2(pos.X + (38f * scale), cy);
        draw.AddCircleFilled(ledPos, 5f * scale, Col(0.05f, 0.05f, 0.05f));
        draw.AddCircleFilled(ledPos, 3.6f * scale, ledCol);
        var ledOver = !this.MouseOverHud() && Over(ledPos - new Vector2(9f, 9f) * scale, ledPos + new Vector2(9f, 9f) * scale);
        if (this.capturing)
        {
            draw.AddCircle(ledPos, 7.5f * scale, Col(0.3f, 1f, 0.45f, 0.9f), 0, 1.4f * scale);
        }

        if (ledOver)
        {
            ImGui.SetTooltip(this.capturing ? "Teclado dedicado ao SNES (clique para soltar)" : "Clique para dedicar o teclado ao SNES");
            if (clicked && running)
            {
                this.Capturing = !this.capturing;
                this.menuOpen = false;
            }
        }

        draw.AddText(new Vector2(pos.X + (54f * scale), cy - (ImGui.GetTextLineHeight() * 0.5f)), Col(0.75f, 0.72f, 0.65f), "VOL");

        var buttons = new (string Label, string Tip, Vector4 Color, Action Action)[]
        {
            ("MENU", "Menu / trocar jogo", new Vector4(0.95f, 0.72f, 0.22f, 1f), this.ToggleMenu),
            ("OPCOES", "Opcoes: TV, volume, teclas", new Vector4(0.35f, 0.62f, 1f, 1f), this.OpenSettings),
            ("GIRAR", "Girar tela (TV para o outro lado do personagem)", new Vector4(0.30f, 0.85f, 0.72f, 1f), this.TurnTv),
            ("MINIMIZAR", "Minimizar (Esc)", new Vector4(0.70f, 0.72f, 0.80f, 1f), this.Minimize),
        };

        var gap = 7f * scale;
        var btnH = 22f * scale;
        var widths = new float[buttons.Length];
        var totalW = 0f;
        for (var i = 0; i < buttons.Length; i++)
        {
            widths[i] = ImGui.CalcTextSize(buttons[i].Label).X + (14f * scale);
            totalW += widths[i] + gap;
        }

        var bx = pos.X + (86f * scale);
        var rightEdge = end.X - (12f * scale) - totalW + gap;
        var bw = Math.Clamp(rightEdge - bx - (12f * scale), 36f * scale, 190f * scale);

        // Volume (clique/arraste).
        var volMin = new Vector2(bx, cy - (10f * scale));
        var volMax = new Vector2(bx + bw, cy + (10f * scale));
        var volOver = !this.MouseOverHud() && Over(volMin, volMax);
        if (!this.volDrag && volOver && clicked)
        {
            this.volDrag = true;
        }

        if (this.volDrag)
        {
            if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                this.config.Volume = Math.Clamp((ImGui.GetIO().MousePos.X - bx) / bw, 0f, 1f);
                this.volumeDirty = true;
            }
            else
            {
                this.volDrag = false;
                if (this.volumeDirty)
                {
                    this.volumeDirty = false;
                    this.plugin.SaveConfig();
                }
            }
        }

        if (volOver)
        {
            ImGui.SetTooltip("Volume");
        }

        var barA = new Vector2(bx, cy - (4f * scale));
        var barB = new Vector2(bx + bw, cy + (4f * scale));
        draw.AddRectFilled(barA, barB, Col(0.13f, 0.14f, 0.19f), 4f * scale);
        draw.AddRectFilled(barA, new Vector2(bx + (bw * Math.Clamp(this.config.Volume, 0f, 1f)), barB.Y), Col(0.95f, 0.72f, 0.22f), 4f * scale);
        draw.AddRect(barA, barB, Col(0f, 0f, 0f, 0.6f), 4f * scale, ImDrawFlags.None, 1f);

        var cursorX = end.X - (12f * scale) - totalW + gap;
        for (var i = 0; i < buttons.Length; i++)
        {
            var min = new Vector2(cursorX, cy - (btnH * 0.5f));
            var max = min + new Vector2(widths[i], btnH);
            cursorX += widths[i] + gap;
            var hovered = !this.MouseOverHud() && !this.barDragging && Over(min, max);
            var c = buttons[i].Color;
            draw.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4(c.X, c.Y, c.Z, hovered ? 1f : 0.82f)), 4f * scale);
            draw.AddRect(min, max, Col(0f, 0f, 0f, 0.6f), 4f * scale, ImDrawFlags.None, 1f);
            var ts = ImGui.CalcTextSize(buttons[i].Label);
            draw.AddText(min + new Vector2((widths[i] - ts.X) * 0.5f, (btnH - ts.Y) * 0.5f), Col(0.04f, 0.04f, 0.05f), buttons[i].Label);
            if (hovered)
            {
                ImGui.SetTooltip(buttons[i].Tip);
                if (clicked)
                {
                    buttons[i].Action();
                }
            }
        }
    }

    private void ToggleMenu()
    {
        if (!this.emulator.IsRunning)
        {
            return;
        }

        this.menuOpen = !this.menuOpen;
        this.romPage = false;
        this.menuOpenedFrame = ImGui.GetFrameCount();
        if (this.menuOpen)
        {
            this.Capturing = false;
        }
        else
        {
            this.Capturing = true;
        }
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
            if (playing)
            {
                footer.Add(new OsdItem("< VOLTAR", () => this.romPage = false));
            }

            var coreOk = !string.IsNullOrEmpty(this.config.CorePath) && File.Exists(this.config.CorePath);
            if (!coreOk)
            {
                notes.Add(("BAIXE O CORE NO BOTAO AZUL DA TV", amber));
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
            scrolling.Add(new OsdItem("GIRAR TELA", this.TurnTv));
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
        var boxMin = pos + new Vector2((size.X - boxW) * 0.5f, 0f);
        var boxMax = boxMin + new Vector2(boxW, boxH);
        this.menuBoxMin = boxMin;
        this.menuBoxMax = boxMax;

        draw.AddRectFilled(boxMin, boxMax, ImGui.GetColorU32(new Vector4(0f, 0.02f, 0f, 0.9f)), 6f);
        draw.AddRect(boxMin, boxMax, greenDim, 6f, ImDrawFlags.None, 2f);

        var hoveringBox = Over(boxMin, boxMax);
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
            var hovered = !this.MouseOverHud() && Over(min, max);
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
        // As opções abrem ao lado, sem soltar o teclado: o jogo continua onde está.
        this.optionsOpen = !this.optionsOpen;
        this.menuOpenedFrame = ImGui.GetFrameCount();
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

    /// <summary>HUD de opções: painel sobre o jogo, encostado na TV (direita, ou esquerda se faltar espaço).</summary>
    private void DrawOptionsHud(Vector2 winPos, Vector2 winSize, float scale)
    {
        if (!this.optionsOpen)
        {
            return;
        }

        var mainVp = ImGuiHelpers.MainViewport;
        var vpPos = mainVp.Pos;
        var vpSize = mainVp.Size;
        var w = Math.Min(480f * scale, vpSize.X - 20f);
        var h = Math.Min(Math.Max(winSize.Y, 420f * scale), vpSize.Y - 20f);
        var gap = 10f * scale;

        var x = winPos.X + winSize.X + gap;
        if (x + w > vpPos.X + vpSize.X)
        {
            x = winPos.X - w - gap;
        }

        if (x < vpPos.X)
        {
            x = vpPos.X + vpSize.X - w - 10f; // sem espaço dos lados: encosta na borda direita da tela
        }

        var y = Math.Clamp(winPos.Y, vpPos.Y + 10f, Math.Max(vpPos.Y + 10f, vpPos.Y + vpSize.Y - h - 10f));
        this.hudMin = new Vector2(x, y);
        this.hudMax = this.hudMin + new Vector2(w, h);

        // Mouse sobre o HUD: o clique não passa para o jogo.
        if (Over(this.hudMin, this.hudMax))
        {
            ImGui.SetNextFrameWantCaptureMouse(true);
        }

        var fg = ImGui.GetForegroundDrawList();
        fg.AddRectFilled(this.hudMin, this.hudMax, Col(0.02f, 0.025f, 0.02f, 0.97f), 14f * scale);
        fg.AddRect(this.hudMin + new Vector2(1f, 1f), this.hudMax - new Vector2(1f, 1f), Col(0.80f, 0.62f, 0.22f, 1f), 14f * scale, ImDrawFlags.None, 1.8f * scale);

        IDisposable? font = null;
        if (this.uiBuilder.MonoFontHandle.Available)
        {
            font = this.uiBuilder.MonoFontHandle.Push();
        }

        try
        {
            this.DrawSettingsOsd(fg, this.hudMin + new Vector2(6f, 6f) * scale, new Vector2(w, h) - new Vector2(12f, 12f) * scale);
        }
        finally
        {
            font?.Dispose();
        }
    }

    private enum RowKind { Header, Text, Action, Toggle, Slider, Key }

    private sealed record SettingRow(RowKind Kind, string Label, string Value = "", Action? OnClick = null, float Fraction = 0f, Action<float>? OnSlide = null);

    /// <summary>Opções no mesmo estilo do menu da tela: texto verde de OSD sobre fundo preto, tudo por clique.</summary>
    private void DrawSettingsOsd(ImDrawListPtr draw, Vector2 pos, Vector2 size)
    {
        var green = ImGui.GetColorU32(new Vector4(0.55f, 1f, 0.6f, 1f));
        var greenDim = ImGui.GetColorU32(new Vector4(0.33f, 0.68f, 0.4f, 1f));
        var amber = ImGui.GetColorU32(new Vector4(1f, 0.8f, 0.25f, 1f));
        var black = ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 1f));

        // Remapeamento de tecla em andamento: a próxima tecla vira o botão escolhido (Esc cancela).
        if (this.input.Rebinding is { } rebinding)
        {
            ImGui.SetNextFrameWantCaptureKeyboard(true);
            if (ImGui.IsKeyPressed(ImGuiKey.Escape, false))
            {
                this.input.Rebinding = null;
            }
            else if (this.input.CaptureKey() is { } newKey)
            {
                this.config.KeyMap[rebinding] = newKey;
                this.input.Rebinding = null;
                this.plugin.SaveConfig();
            }
        }

        var coreOk = !string.IsNullOrEmpty(this.config.CorePath) && File.Exists(this.config.CorePath);
        var rows = new List<SettingRow>
        {
            new(RowKind.Header, "CORE SNES9X"),
            new(RowKind.Text, "STATUS", coreOk ? "INSTALADO" : "NAO INSTALADO"),
            new(RowKind.Action, this.downloading ? "BAIXANDO..." : coreOk ? "BAIXAR NOVAMENTE" : "BAIXAR CORE DO LIBRETRO", OnClick: this.downloading ? null : this.DownloadCore),
        };

        if (!string.IsNullOrEmpty(this.coreStatus))
        {
            rows.Add(new SettingRow(RowKind.Text, Ascii(this.coreStatus).ToUpperInvariant()));
        }

        rows.Add(new SettingRow(RowKind.Header, "AUDIO E JANELA"));
        rows.Add(new SettingRow(
            RowKind.Slider,
            "VOLUME",
            ((int)MathF.Round(this.config.Volume * 100f)).ToString(CultureInfo.InvariantCulture) + "%",
            Fraction: this.config.Volume,
            OnSlide: f => this.config.Volume = f));
        rows.Add(new SettingRow(
            RowKind.Slider,
            "OPACIDADE",
            ((int)MathF.Round(this.config.WindowOpacity * 100f)).ToString(CultureInfo.InvariantCulture) + "%",
            Fraction: (Math.Clamp(this.config.WindowOpacity, 0.2f, 1f) - 0.2f) / 0.8f,
            OnSlide: f => this.config.WindowOpacity = 0.2f + (f * 0.8f)));
        rows.Add(new SettingRow(RowKind.Toggle, "SILENCIAR SEM FOCO", this.config.MuteWhenUnfocused ? "[X]" : "[ ]", () =>
        {
            this.config.MuteWhenUnfocused = !this.config.MuteWhenUnfocused;
            this.plugin.SaveConfig();
        }));
        rows.Add(new SettingRow(RowKind.Toggle, "BLOQUEAR CONTROLE (AVISO DALAMUD)", this.config.BlockGamepad ? "[X]" : "[ ]", () =>
        {
            this.config.BlockGamepad = !this.config.BlockGamepad;
            this.input.Release();
            this.plugin.SaveConfig();
        }));
        rows.Add(new SettingRow(RowKind.Toggle, "ESCALA INTEIRA", this.config.IntegerScale ? "[X]" : "[ ]", () =>
        {
            this.config.IntegerScale = !this.config.IntegerScale;
            this.plugin.SaveConfig();
        }));

        rows.Add(new SettingRow(RowKind.Header, "TV NO JOGO"));
        rows.Add(new SettingRow(RowKind.Action, "GIRAR TELA (LADO)", this.config.TvSide ? "ATRAS" : "FRENTE", this.TurnTv));
        rows.Add(new SettingRow(RowKind.Toggle, "ESPELHAR IMAGEM", this.config.TvMirror ? "[X]" : "[ ]", () =>
        {
            this.config.TvMirror = !this.config.TvMirror;
            this.plugin.SaveConfig();
        }));
        rows.Add(new SettingRow(RowKind.Toggle, "INVERTER IMAGEM (CIMA/BAIXO)", this.config.TvFlipV ? "[X]" : "[ ]", () =>
        {
            this.config.TvFlipV = !this.config.TvFlipV;
            this.plugin.SaveConfig();
        }));
        rows.Add(new SettingRow(
            RowKind.Slider,
            "DISTANCIA",
            this.config.TvDistance.ToString("0.0", CultureInfo.InvariantCulture) + " M",
            Fraction: (Math.Clamp(this.config.TvDistance, 1f, 15f) - 1f) / 14f,
            OnSlide: f => this.config.TvDistance = 1f + (f * 14f)));
        rows.Add(new SettingRow(
            RowKind.Slider,
            "ALTURA",
            this.config.TvHeight.ToString("0.0", CultureInfo.InvariantCulture) + " M",
            Fraction: (Math.Clamp(this.config.TvHeight, 0f, 8f)) / 8f,
            OnSlide: f => this.config.TvHeight = f * 8f));
        rows.Add(new SettingRow(
            RowKind.Slider,
            "TAMANHO",
            this.config.TvWidth.ToString("0.0", CultureInfo.InvariantCulture) + " M",
            Fraction: (Math.Clamp(this.config.TvWidth, 0.8f, 12f) - 0.8f) / 11.2f,
            OnSlide: f => this.config.TvWidth = 0.8f + (f * 11.2f)));
        rows.Add(new SettingRow(RowKind.Action, "REDEFINIR TV", OnClick: () =>
        {
            this.config.TvSide = false;
            this.config.TvMirror = false;
            this.config.TvFlipV = false;
            this.config.TvDistance = 4f;
            this.config.TvHeight = 2.2f;
            this.config.TvWidth = 3.2f;
            this.plugin.SaveConfig();
        }));

        rows.Add(new SettingRow(RowKind.Header, "TECLADO - CLIQUE E APERTE A TECLA"));
        foreach (var button in Enum.GetValues<SnesButton>())
        {
            var b = button;
            this.config.KeyMap.TryGetValue(b, out var key);
            var waiting = this.input.Rebinding == b;
            var keyText = waiting ? "APERTE UMA TECLA..." : key == ImGuiKey.None ? "(NENHUMA)" : key.ToString().ToUpperInvariant();
            rows.Add(new SettingRow(RowKind.Key, b.ToString().ToUpperInvariant(), keyText, () => this.input.Rebinding = b));
        }

        rows.Add(new SettingRow(RowKind.Action, "RESTAURAR TECLAS", OnClick: () =>
        {
            this.config.KeyMap = Configuration.DefaultKeys();
            this.plugin.SaveConfig();
        }));
        rows.Add(new SettingRow(RowKind.Text, "ESC MINIMIZA O JOGO. SO TECLADO."));

        // ---- geometria da caixa
        var lineH = ImGui.GetTextLineHeight() * 1.5f;
        var pad = 12f;
        var boxW = Math.Min(size.X - 16f, 540f);
        var inner = boxW - (pad * 2);
        var titleH = lineH * 2.2f;
        var avail = size.Y - 16f - titleH - lineH - (pad * 2);
        var maxRows = Math.Max(1, (int)(avail / lineH));
        var visible = Math.Min(rows.Count, maxRows);
        var boxH = titleH + (visible * lineH) + lineH + (pad * 2);
        var boxMin = pos + new Vector2((size.X - boxW) * 0.5f, Math.Max(8f, (size.Y - boxH) * 0.5f));
        var boxMax = boxMin + new Vector2(boxW, boxH);

        draw.AddRectFilled(boxMin, boxMax, ImGui.GetColorU32(new Vector4(0f, 0.02f, 0f, 0.96f)), 6f);
        draw.AddRect(boxMin, boxMax, greenDim, 6f, ImDrawFlags.None, 2f);

        if (Over(boxMin, boxMax) && ImGui.GetIO().MouseWheel != 0f)
        {
            this.settingsScroll -= Math.Sign(ImGui.GetIO().MouseWheel);
        }

        this.settingsScroll = Math.Clamp(this.settingsScroll, 0, Math.Max(0, rows.Count - visible));

        // ---- título
        var y = boxMin.Y + pad;
        var title = "OPCOES";
        OsdText(draw, new Vector2(boxMin.X + ((boxW - ImGui.CalcTextSize(title).X) * 0.5f), y), title, green);
        y += lineH;
        var sub = "-- SNES IN FF14 --";
        OsdText(draw, new Vector2(boxMin.X + ((boxW - ImGui.CalcTextSize(sub).X) * 0.5f), y), sub, greenDim);
        y += lineH * 1.2f;

        Action? pending = null;
        var io = ImGui.GetIO();
        var clicked = ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.GetFrameCount() != this.menuOpenedFrame;
        var down = ImGui.IsMouseDown(ImGuiMouseButton.Left) && ImGui.GetFrameCount() != this.menuOpenedFrame;

        void DrawRow(SettingRow row, float rowY)
        {
            var min = new Vector2(boxMin.X + pad, rowY);
            var max = new Vector2(boxMax.X - pad, rowY + lineH);
            var textY = rowY + ((lineH - ImGui.GetTextLineHeight()) * 0.5f);

            if (row.Kind == RowKind.Header)
            {
                OsdText(draw, new Vector2(min.X + 6f, textY), Fit(row.Label, inner - 12f), amber);
                return;
            }

            var interactive = row.Kind != RowKind.Text && (row.OnClick != null || row.Kind == RowKind.Slider);
            var hovered = interactive && Over(min, max);
            if (hovered)
            {
                draw.AddRectFilled(min, max, green, 2f);
            }

            var fg = hovered ? black : (row.Kind == RowKind.Text ? greenDim : green);
            OsdText(draw, new Vector2(min.X + 6f, textY), Fit(row.Label, inner * 0.55f), fg, glow: !hovered);

            var valueW = row.Value.Length > 0 ? ImGui.CalcTextSize(row.Value).X : 0f;
            if (row.Value.Length > 0)
            {
                OsdText(draw, new Vector2(max.X - 6f - valueW, textY), row.Value, fg, glow: !hovered);
            }

            if (row.Kind == RowKind.Slider)
            {
                var bx0 = min.X + (inner * 0.46f);
                var bx1 = max.X - 14f - Math.Max(valueW, 44f);
                var cy = rowY + (lineH * 0.5f);
                if (bx1 - bx0 > 20f)
                {
                    var barCol = hovered ? black : greenDim;
                    draw.AddRect(new Vector2(bx0, cy - 4f), new Vector2(bx1, cy + 4f), barCol, 2f, ImDrawFlags.None, 1.5f);
                    draw.AddRectFilled(new Vector2(bx0 + 2f, cy - 2f), new Vector2(bx0 + 2f + ((bx1 - bx0 - 4f) * Math.Clamp(row.Fraction, 0f, 1f)), cy + 2f), hovered ? black : green, 1f);

                    if (hovered && down && row.OnSlide != null)
                    {
                        row.OnSlide(Math.Clamp((io.MousePos.X - bx0) / (bx1 - bx0), 0f, 1f));
                        this.settingsDirty = true;
                    }
                }
            }
            else if (hovered && clicked && row.OnClick != null)
            {
                pending = row.OnClick;
            }
        }

        for (var i = 0; i < visible; i++)
        {
            DrawRow(rows[this.settingsScroll + i], y);
            y += lineH;
        }

        if (this.settingsScroll > 0)
        {
            OsdText(draw, new Vector2(boxMax.X - pad - 12f, boxMin.Y + pad + 2f), "^", amber, glow: false);
        }

        if (this.settingsScroll + visible < rows.Count)
        {
            OsdText(draw, new Vector2(boxMax.X - pad - 12f, y - lineH + 2f), "v", amber, glow: false);
        }

        DrawRow(new SettingRow(RowKind.Action, "FECHAR OPCOES", OnClick: () =>
        {
            this.input.Rebinding = null;
            this.optionsOpen = false;
        }), y);

        if (this.settingsDirty && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            this.settingsDirty = false;
            this.CommitPlacement();
            this.plugin.SaveConfig();
        }

        pending?.Invoke();
    }

    public void StartRom(string romPath)
    {
        if (string.IsNullOrEmpty(this.config.CorePath) || !File.Exists(this.config.CorePath))
        {
            this.coreStatus = "Baixe o core antes de abrir uma ROM.";
            this.optionsOpen = true;

            return;
        }

        if (this.emulator.Start(this.config.CorePath, romPath))
        {
            this.config.LastRomPath = romPath;
            this.plugin.SaveConfig();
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
        this.input.Release();
        this.texture?.Dispose();
        while (this.retired.Count > 0)
        {
            this.retired.Dequeue().Dispose();
        }
    }
}
