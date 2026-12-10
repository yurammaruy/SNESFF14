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

    public EmulatorWindow(Plugin plugin, Configuration config, Emulator emulator, InputBridge input, ITextureProvider textures, IUiBuilder uiBuilder)
    {
        this.plugin = plugin;
        this.config = config;
        this.emulator = emulator;
        this.input = input;
        this.textures = textures;
        this.uiBuilder = uiBuilder;

        if (config.TvPlaced)
        {
            this.tvPos = new Vector2(config.TvX, config.TvY);
            this.tvSize = new Vector2(config.TvW, config.TvH);
            this.placed = true;
        }
    }

    private Vector2 tvPos;
    private Vector2 tvSize = new(940f, 750f);
    private bool placed;
    private bool isOpen;
    private bool dragging;
    private bool resizing;
    private bool volDrag;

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

    // HUD de opções: painel desenhado direto sobre o jogo (não é uma janela), ao lado da TV.
    private bool optionsOpen;
    private Vector2 hudMin;
    private Vector2 hudMax;

    /// <summary>Abre a TV e o HUD de opções (usado pelo botão "Settings" do Dalamud).</summary>
    public void ShowOptions()
    {
        this.IsOpen = true;
        this.optionsOpen = true;
        this.Capturing = false;
    }

    private bool MouseOverHud() => this.optionsOpen && ImGui.IsMouseHoveringRect(this.hudMin, this.hudMax);

    /// <summary>Posição e tamanho da TV no último frame desenhado.</summary>
    public Vector2 LastPos => this.tvPos;

    public Vector2 LastSize => this.tvSize;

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

    /// <summary>Move e/ou redimensiona a TV (usado pelas opções).</summary>
    public void SetPlacement(Vector2? pos, Vector2? size)
    {
        if (pos != null)
        {
            this.tvPos = pos.Value;
        }

        if (size != null)
        {
            this.tvSize = size.Value;
        }

        this.ClampPlacement();
    }

    private void ClampPlacement()
    {
        var vp = ImGuiHelpers.MainViewport;
        var vpPos = vp.Pos;
        var vpSize = vp.Size;
        this.tvSize = new Vector2(Math.Clamp(this.tvSize.X, 340f, Math.Max(340f, vpSize.X)), Math.Clamp(this.tvSize.Y, 300f, Math.Max(300f, vpSize.Y)));
        this.tvPos = new Vector2(
            Math.Clamp(this.tvPos.X, vpPos.X, Math.Max(vpPos.X, vpPos.X + vpSize.X - this.tvSize.X)),
            Math.Clamp(this.tvPos.Y, vpPos.Y, Math.Max(vpPos.Y, vpPos.Y + vpSize.Y - this.tvSize.Y)));
    }

    /// <summary>Guarda no arquivo de configuração a posição e o tamanho atuais.</summary>
    public void CommitPlacement()
    {
        if (!this.placed)
        {
            return;
        }

        this.config.TvPlaced = true;
        this.config.TvX = this.LastPos.X;
        this.config.TvY = this.LastPos.Y;
        this.config.TvW = this.LastSize.X;
        this.config.TvH = this.LastSize.Y;
    }

    private static readonly string[] ModeNames = { "NORMAL", "ESPELHADA", "INVERTIDA", "GIRADA 180", "VERSO PRETO" };

    public string ScreenModeName => ModeNames[Math.Clamp(this.config.ScreenMode, 0, ModeNames.Length - 1)];

    /// <summary>Botão "girar tela": normal, espelhada, invertida, girada 180° e verso (preto).</summary>
    public void CycleScreen()
    {
        this.config.ScreenMode = (this.config.ScreenMode + 1) % ModeNames.Length;
        this.plugin.SaveConfig();
        this.Toast("Tela: " + this.ScreenModeName);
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
            this.dragging = false;
            this.resizing = false;
            return;
        }

        var scale = ImGuiHelpers.GlobalScale;
        if (!this.placed)
        {
            // Primeira vez: centralizada, num tamanho que cabe na tela.
            var vp = ImGuiHelpers.MainViewport;
            var vpSize = vp.Size;
            this.tvSize = new Vector2(Math.Min(940f, vpSize.X * 0.7f), Math.Min(750f, vpSize.Y * 0.75f));
            this.tvPos = vp.Pos + ((vpSize - this.tvSize) * 0.5f);
            this.placed = true;
        }

        this.ClampPlacement();

        var io = ImGui.GetIO();
        var pos = this.tvPos;
        var size = this.tvSize;
        var overHud = this.MouseOverHud();
        var overTv = ImGui.IsMouseHoveringRect(pos, pos + size) && !overHud;
        var busy = this.dragging || this.resizing || this.volDrag;

        // Mouse sobre a TV ou sobre o HUD: o clique não vai para o jogo.
        if (overTv || overHud || busy)
        {
            ImGui.SetNextFrameWantCaptureMouse(true);
        }

        // Um clique fora da TV devolve o teclado ao jogo.
        if (this.capturing && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !overTv && !overHud)
        {
            this.Capturing = false;
        }

        this.emulator.Audio.Volume = this.config.Volume;
        this.emulator.Audio.Muted = this.config.MuteWhenUnfocused && !(this.capturing || overTv || overHud || busy);

        var mask = this.input.Poll(this.capturing && this.emulator.IsRunning, out var exit);
        if (exit)
        {
            this.Minimize();
            this.emulator.SetInput(0);
            return;
        }

        this.emulator.SetInput(mask);

        var draw = ImGui.GetForegroundDrawList();
        this.HandleDragResize(draw, scale, overHud);

        pos = this.tvPos;
        size = this.tvSize;
        this.DrawTvBody(draw, pos, size, Math.Clamp(this.config.WindowOpacity, 0.2f, 1f), scale);
        this.DrawScreen(pos, size, scale);
        this.DrawGrip(draw, pos, size, scale);
        this.DrawOptionsHud(pos, size, scale);
    }

    private const float TopMargin = 28f;
    private const float SideMargin = 20f;
    private const float StripHeight = 40f;
    private const float Bezel = 9f;

    private static uint Col(float r, float g, float b, float a = 1f) => ImGui.GetColorU32(new Vector4(r, g, b, a));

    /// <summary>Gabinete de uma TV de tubo: plástico escuro, moldura rebaixada da tela, parafusos, placa da marca e painel de controles.</summary>
    private void DrawTvBody(ImDrawListPtr draw, Vector2 pos, Vector2 size, float a, float scale)
    {
        var end = pos + size;
        var r = 22f * scale;

        // plástico do gabinete + brilho suave no topo
        draw.AddRectFilled(pos, end, Col(0.16f, 0.14f, 0.13f, a), r);
        draw.AddRectFilledMultiColor(
            pos + new Vector2(r * 0.6f, 3f * scale),
            new Vector2(end.X - (r * 0.6f), pos.Y + (size.Y * 0.40f)),
            Col(1f, 0.95f, 0.85f, 0.09f * a), Col(1f, 0.95f, 0.85f, 0.09f * a), Col(1f, 0.95f, 0.85f, 0f), Col(1f, 0.95f, 0.85f, 0f));
        draw.AddRectFilledMultiColor(
            new Vector2(pos.X + (r * 0.6f), end.Y - (size.Y * 0.22f)),
            end - new Vector2(r * 0.6f, 3f * scale),
            Col(0f, 0f, 0f, 0f), Col(0f, 0f, 0f, 0f), Col(0f, 0f, 0f, 0.28f * a), Col(0f, 0f, 0f, 0.28f * a));

        // borda externa escura e filete claro interno (chanfro do plástico)
        draw.AddRect(pos + new Vector2(1f, 1f), end - new Vector2(1f, 1f), Col(0.03f, 0.03f, 0.03f, a), r, ImDrawFlags.None, 2f * scale);
        draw.AddRect(pos + new Vector2(4f, 4f) * scale, end - (new Vector2(4f, 4f) * scale), Col(0.42f, 0.37f, 0.33f, 0.75f * a), r - (3f * scale), ImDrawFlags.None, 1f * scale);

        // moldura rebaixada da tela (chanfro: claro embaixo/direita, escuro em cima/esquerda)
        var wMin = pos + (new Vector2(SideMargin, TopMargin) * scale);
        var wMax = end - (new Vector2(SideMargin, SideMargin + StripHeight) * scale);
        var bz = Bezel * scale;
        var rMin = wMin - new Vector2(bz, bz);
        var rMax = wMax + new Vector2(bz, bz);
        draw.AddRectFilled(rMin, rMax, Col(0.045f, 0.04f, 0.04f, a), 17f * scale);
        draw.AddRect(rMin + new Vector2(1.5f, 1.5f) * scale, rMax + new Vector2(1.5f, 1.5f) * scale, Col(0.50f, 0.44f, 0.38f, 0.65f * a), 17f * scale, ImDrawFlags.None, 2f * scale);
        draw.AddRect(rMin, rMax, Col(0f, 0f, 0f, a), 17f * scale, ImDrawFlags.None, 2f * scale);

        // aro dourado fino em volta do vidro
        draw.AddRect(wMin - new Vector2(3f, 3f) * scale, wMax + new Vector2(3f, 3f) * scale, Col(0.80f, 0.62f, 0.22f, a), 14f * scale, ImDrawFlags.None, 1.6f * scale);

        // painel dos controles (embaixo)
        var panelMin = new Vector2(rMin.X, rMax.Y + (5f * scale));
        var panelMax = new Vector2(rMax.X, end.Y - (9f * scale));
        draw.AddRectFilled(panelMin, panelMax, Col(0.085f, 0.075f, 0.07f, a), 9f * scale);
        draw.AddRect(panelMin, panelMax, Col(0.30f, 0.26f, 0.23f, 0.8f * a), 9f * scale, ImDrawFlags.None, 1f * scale);

        // parafusos nos cantos
        foreach (var c in new[]
        {
            pos + new Vector2(15f, 14f) * scale,
            new Vector2(end.X - (15f * scale), pos.Y + (14f * scale)),
            new Vector2(pos.X + (15f * scale), end.Y - (14f * scale)),
            end - new Vector2(15f, 14f) * scale,
        })
        {
            draw.AddCircleFilled(c, 4f * scale, Col(0.07f, 0.065f, 0.06f, a));
            draw.AddCircleFilled(c - new Vector2(0.4f, 0.4f) * scale, 3.1f * scale, Col(0.50f, 0.47f, 0.43f, a));
            draw.AddLine(c + new Vector2(-2.2f, 1.4f) * scale, c + new Vector2(2.2f, -1.4f) * scale, Col(0.12f, 0.11f, 0.10f, a), 1.2f * scale);
        }

        // placa da marca (centro do topo) e grade de ventilação (direita)
        var brand = "SNES-VISION";
        var bw = ImGui.CalcTextSize(brand).X + (22f * scale);
        var bh = 17f * scale;
        var bMin = new Vector2(pos.X + ((size.X - bw) * 0.5f), pos.Y + (5f * scale));
        draw.AddRectFilled(bMin, bMin + new Vector2(bw, bh), Col(0.07f, 0.06f, 0.055f, a), 4f * scale);
        draw.AddRect(bMin, bMin + new Vector2(bw, bh), Col(0.80f, 0.62f, 0.22f, 0.85f * a), 4f * scale, ImDrawFlags.None, 1f * scale);
        draw.AddText(bMin + new Vector2(11f * scale, (bh - ImGui.GetTextLineHeight()) * 0.5f), Col(0.95f, 0.78f, 0.35f, a), brand);

        for (var i = 0; i < 5; i++)
        {
            var vx = end.X - ((52f - (i * 6f)) * scale);
            draw.AddRectFilled(new Vector2(vx, pos.Y + (8f * scale)), new Vector2(vx + (2.5f * scale), pos.Y + (19f * scale)), Col(0.05f, 0.045f, 0.04f, a), 1f * scale);
        }

        // alto-falante (esquerda do topo)
        for (var i = 0; i < 5; i++)
        {
            var vx = pos.X + ((34f + (i * 6f)) * scale);
            draw.AddRectFilled(new Vector2(vx, pos.Y + (8f * scale)), new Vector2(vx + (2.5f * scale), pos.Y + (19f * scale)), Col(0.05f, 0.045f, 0.04f, a), 1f * scale);
        }
    }

    private const float GripSize = 18f;

    /// <summary>Arrastar a faixa de cima move a TV; arrastar o canto de baixo à direita muda o tamanho.</summary>
    private void HandleDragResize(ImDrawListPtr draw, float scale, bool overHud)
    {
        var pos = this.tvPos;
        var size = this.tvSize;
        var io = ImGui.GetIO();
        var clicked = ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !overHud;
        var down = ImGui.IsMouseDown(ImGuiMouseButton.Left);

        var handleMax = pos + new Vector2(size.X, (TopMargin - 4f) * scale);
        var grip = GripSize * scale;
        var gripMin = pos + size - new Vector2(grip, grip);

        if (clicked && ImGui.IsMouseHoveringRect(gripMin, pos + size))
        {
            this.resizing = true;
        }
        else if (clicked && ImGui.IsMouseHoveringRect(pos, handleMax))
        {
            this.dragging = true;
        }

        if (this.dragging || this.resizing)
        {
            if (down)
            {
                if (this.dragging)
                {
                    this.tvPos += io.MouseDelta;
                }
                else
                {
                    this.tvSize += io.MouseDelta;
                }

                this.ClampPlacement();
            }
            else
            {
                this.dragging = false;
                this.resizing = false;
                this.CommitPlacement();
                this.plugin.SaveConfig();
            }
        }
    }

    private void DrawGrip(ImDrawListPtr draw, Vector2 pos, Vector2 size, float scale)
    {
        var end = pos + size - new Vector2(8f, 8f) * scale;
        var c = Col(0.62f, 0.55f, 0.42f, 0.9f);
        for (var i = 1; i <= 3; i++)
        {
            var d = i * 4f * scale;
            draw.AddLine(new Vector2(end.X - d, end.Y), new Vector2(end.X, end.Y - d), c, 1.2f * scale);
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

        var draw = ImGui.GetForegroundDrawList();
        var margin = SideMargin * scale;
        var wellMin = winPos + new Vector2(margin, TopMargin * scale);
        var wellMax = winPos + winSize - new Vector2(margin, margin + (StripHeight * scale));
        var wellSize = wellMax - wellMin;
        if (wellSize.X < 60f || wellSize.Y < 60f)
        {
            return;
        }

        // "Poço" preto do vidro da tela (a moldura é desenhada em DrawTvBody).
        draw.AddRectFilled(wellMin, wellMax, Col(0f, 0f, 0f), 12f * scale);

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
        var mode = this.config.ScreenMode;
        if (playing && mode != 4)
        {
            // Girar tela: inverte as coordenadas da textura (espelhar / virar / 180°).
            var uv0 = mode switch { 1 => new Vector2(1f, 0f), 2 => new Vector2(0f, 1f), 3 => new Vector2(1f, 1f), _ => Vector2.Zero };
            var uv1 = mode switch { 1 => new Vector2(0f, 1f), 2 => new Vector2(1f, 0f), 3 => new Vector2(0f, 0f), _ => Vector2.One };
            draw.AddImage(this.texture!.Handle, pos, pos + size, uv0, uv1, 0xFFFFFFFF);
        }

        var screenClicked = ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !this.MouseOverHud() && ImGui.IsMouseHoveringRect(pos, pos + size) && !this.dragging && !this.resizing;
        if (playing && screenClicked && !this.menuOpen && !this.capturing)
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

        // Vidro da TV: cantos bem arredondados, bordas levemente escuras, reflexo suave e borda de captura.
        var radius = 18f * scale;
        var edge = Math.Min(size.X, size.Y) * 0.06f;
        var shade = Col(0f, 0f, 0f, 0.30f);
        var none = Col(0f, 0f, 0f, 0f);
        var p2 = pos + size;
        draw.AddRectFilledMultiColor(pos, new Vector2(p2.X, pos.Y + edge), shade, shade, none, none);
        draw.AddRectFilledMultiColor(new Vector2(pos.X, p2.Y - edge), p2, none, none, shade, shade);
        draw.AddRectFilledMultiColor(pos, new Vector2(pos.X + edge, p2.Y), shade, none, none, shade);
        draw.AddRectFilledMultiColor(new Vector2(p2.X - edge, pos.Y), p2, none, shade, shade, none);

        RoundCorners(draw, pos, p2, radius, Col(0f, 0f, 0f));

        var gloss = Col(1f, 1f, 1f, 0.06f);
        var clear = Col(1f, 1f, 1f, 0f);
        draw.AddRectFilledMultiColor(pos + new Vector2(radius * 0.5f, 3f * scale), new Vector2(p2.X - (radius * 0.5f), pos.Y + (size.Y * 0.30f)), gloss, gloss, clear, clear);
        draw.AddTriangleFilled(
            pos + new Vector2(radius, 5f * scale),
            pos + new Vector2(size.X * 0.42f, 5f * scale),
            pos + new Vector2(radius, size.Y * 0.45f),
            Col(1f, 1f, 1f, 0.035f));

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
        var rightEdge = wellMax.X - (4f * (sq + gap)) + gap;
        var bw = Math.Clamp(rightEdge - bx - (16f * scale), 36f * scale, 170f * scale);

        var volMin = new Vector2(bx, cy - (9f * scale));
        var volMax = new Vector2(bx + bw, cy + (9f * scale));
        var volOver = !this.MouseOverHud() && ImGui.IsMouseHoveringRect(volMin, volMax);
        if (!this.volDrag && volOver && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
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
            ("Girar tela", new Vector4(0.30f, 0.80f, 0.70f, 1f), this.CycleScreen),
            (playing ? "Minimizar (Esc)" : "Fechar", new Vector4(0.50f, 0.54f, 0.64f, 1f), this.Minimize),
        };

        for (var i = 0; i < buttons.Length; i++)
        {
            var x = wellMax.X - ((buttons.Length - i) * (sq + gap)) + gap;
            var min = new Vector2(x, cy - (sq * 0.5f));
            var max = min + new Vector2(sq, sq);
            var hovered = !this.MouseOverHud() && !this.dragging && !this.resizing && ImGui.IsMouseHoveringRect(min, max);
            var c = buttons[i].Color;
            draw.AddRectFilled(min, max, ImGui.GetColorU32(new Vector4(c.X, c.Y, c.Z, hovered ? 1f : 0.78f)), 3f * scale);
            draw.AddRect(min, max, Col(0f, 0f, 0f, 0.5f), 3f * scale, ImDrawFlags.None, 1f);
            if (hovered)
            {
                ImGui.SetTooltip(buttons[i].Tip);
            }

            if (hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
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
            scrolling.Add(new OsdItem("GIRAR TELA", this.CycleScreen));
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
            var hovered = !this.MouseOverHud() && ImGui.IsMouseHoveringRect(min, max);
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
        // Só o botão azul da TV abre/fecha as opções; o jogo continua onde está.
        this.Capturing = false;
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
        if (ImGui.IsMouseHoveringRect(this.hudMin, this.hudMax))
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
        rows.Add(new SettingRow(RowKind.Toggle, "ESCALA INTEIRA", this.config.IntegerScale ? "[X]" : "[ ]", () =>
        {
            this.config.IntegerScale = !this.config.IntegerScale;
            this.plugin.SaveConfig();
        }));

        var mainVp = ImGuiHelpers.MainViewport;
        var vpPos = mainVp.Pos;
        var vpSize = mainVp.Size;
        var curPos = this.LastPos - vpPos;
        var curSize = this.LastSize;
        rows.Add(new SettingRow(RowKind.Header, "TELA E POSICAO"));
        rows.Add(new SettingRow(RowKind.Action, "GIRAR TELA", this.ScreenModeName, this.CycleScreen));
        rows.Add(new SettingRow(
            RowKind.Slider,
            "DISTANCIA (X)",
            ((int)curPos.X).ToString(CultureInfo.InvariantCulture) + " PX",
            Fraction: Math.Clamp(curPos.X / Math.Max(1f, vpSize.X - curSize.X), 0f, 1f),
            OnSlide: f => this.SetPlacement(vpPos + new Vector2(f * Math.Max(0f, vpSize.X - curSize.X), curPos.Y), null)));
        rows.Add(new SettingRow(
            RowKind.Slider,
            "ALTURA (Y)",
            ((int)curPos.Y).ToString(CultureInfo.InvariantCulture) + " PX",
            Fraction: Math.Clamp(curPos.Y / Math.Max(1f, vpSize.Y - curSize.Y), 0f, 1f),
            OnSlide: f => this.SetPlacement(vpPos + new Vector2(curPos.X, f * Math.Max(0f, vpSize.Y - curSize.Y)), null)));
        rows.Add(new SettingRow(
            RowKind.Slider,
            "LARGURA",
            ((int)curSize.X).ToString(CultureInfo.InvariantCulture) + " PX",
            Fraction: Math.Clamp((curSize.X - 340f) / Math.Max(1f, Math.Max(340f, vpSize.X) - 340f), 0f, 1f),
            OnSlide: f => this.SetPlacement(null, new Vector2(340f + (f * (Math.Max(340f, vpSize.X) - 340f)), curSize.Y))));
        rows.Add(new SettingRow(
            RowKind.Slider,
            "ALTURA DA TV",
            ((int)curSize.Y).ToString(CultureInfo.InvariantCulture) + " PX",
            Fraction: Math.Clamp((curSize.Y - 300f) / Math.Max(1f, Math.Max(300f, vpSize.Y) - 300f), 0f, 1f),
            OnSlide: f => this.SetPlacement(null, new Vector2(curSize.X, 300f + (f * (Math.Max(300f, vpSize.Y) - 300f))))));
        rows.Add(new SettingRow(RowKind.Action, "CENTRALIZAR TV", OnClick: () =>
            this.SetPlacement(vpPos + ((vpSize - curSize) * 0.5f), null)));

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

        if (ImGui.IsMouseHoveringRect(boxMin, boxMax) && ImGui.GetIO().MouseWheel != 0f)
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
            var hovered = interactive && ImGui.IsMouseHoveringRect(min, max);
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
