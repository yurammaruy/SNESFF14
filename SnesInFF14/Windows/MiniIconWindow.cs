using System;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using SnesInFF14.Emulation;

namespace SnesInFF14.Windows;

/// <summary>
/// Ícone de controle no canto inferior direito, mostrado enquanto o emulador está minimizado (Esc).
/// Pulsa de leve e dá uma pequena "vibrada" a cada poucos segundos. Clicar nele volta ao jogo.
/// </summary>
public sealed class MiniIconWindow : Window, IDisposable
{
    private const float IconWidth = 64f;     // largura em pixels (sem escala da interface)
    private const float Aspect = 256f / 134f; // largura / altura do gamepad.png

    private readonly Plugin plugin;
    private readonly EmulatorWindow main;
    private readonly Emulator emulator;
    private IDalamudTextureWrap? icon;
    private bool disposed;
    private bool dragging;
    private float dragDistance;

    public MiniIconWindow(Plugin plugin, EmulatorWindow main, Emulator emulator, ITextureProvider textures)
        : base(
            "##SnesInFF14Mini",
            ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove |
            ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.AlwaysAutoResize)
    {
        this.plugin = plugin;
        this.main = main;
        this.emulator = emulator;

        this.IsOpen = true;
        this.RespectCloseHotkey = false;
        this.ShowCloseButton = false;

        this.LoadIcon(textures);
    }

    private void LoadIcon(ITextureProvider textures)
    {
        try
        {
            using var stream = typeof(MiniIconWindow).Assembly.GetManifestResourceStream("gamepad.png");
            if (stream == null)
            {
                return;
            }

            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            textures.CreateFromImageAsync(ms.ToArray()).ContinueWith(t =>
            {
                if (!t.IsCompletedSuccessfully)
                {
                    return;
                }

                if (this.disposed)
                {
                    t.Result.Dispose();
                }
                else
                {
                    this.icon = t.Result;
                }
            }, TaskScheduler.Default);
        }
        catch
        {
            // Sem ícone: o botão continua funcionando (círculo simples).
        }
    }

    // Só aparece com um jogo carregado e a janela principal fechada/minimizada.
    public override bool DrawConditions() => this.emulator.IsRunning && !this.main.IsOpen;

    private static Vector2 BoxSize(float scale)
    {
        var pad = 16f * scale;
        var w = IconWidth * scale;
        return new Vector2(w + (pad * 2), (w / Aspect) + (pad * 2));
    }

    public override void PreDraw()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var vp = ImGuiHelpers.MainViewport;
        var box = BoxSize(scale);

        // Posição escolhida pelo usuário (arrastando o ícone); padrão: canto inferior direito.
        var cfg = this.plugin.Config;
        var x = vp.Pos.X + vp.Size.X - box.X - (cfg.MiniRight * scale);
        var y = vp.Pos.Y + vp.Size.Y - box.Y - (cfg.MiniBottom * scale);
        x = Math.Clamp(x, vp.Pos.X, Math.Max(vp.Pos.X, vp.Pos.X + vp.Size.X - box.X));
        y = Math.Clamp(y, vp.Pos.Y, Math.Max(vp.Pos.Y, vp.Pos.Y + vp.Size.Y - box.Y));
        this.Position = new Vector2(x, y);
        this.PositionCondition = ImGuiCond.Always;
    }

    public override void Draw()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var t = (float)ImGui.GetTime();
        var box = BoxSize(scale);

        ImGui.SetCursorPos(Vector2.Zero);
        ImGui.InvisibleButton("##miniicon", box);
        var hovered = ImGui.IsItemHovered();

        // Arrastar (movimento > 5 px) muda a posição; um clique simples abre o emulador.
        var clicked = false;
        if (ImGui.IsItemActivated())
        {
            this.dragging = false;
            this.dragDistance = 0f;
        }

        if (ImGui.IsItemActive())
        {
            var delta = ImGui.GetIO().MouseDelta;
            this.dragDistance += delta.Length();
            if (this.dragDistance > 5f * scale)
            {
                this.dragging = true;
            }

            if (this.dragging)
            {
                var cfg = this.plugin.Config;
                cfg.MiniRight = Math.Max(0f, cfg.MiniRight - (delta.X / scale));
                cfg.MiniBottom = Math.Max(0f, cfg.MiniBottom - (delta.Y / scale));
            }
        }

        if (ImGui.IsItemDeactivated())
        {
            if (this.dragging)
            {
                this.plugin.SaveConfig();
            }
            else if (ImGui.IsItemHovered())
            {
                clicked = true;
            }

            this.dragging = false;
        }
        var origin = ImGui.GetItemRectMin();

        // Movimento calmo: flutua devagar e "respira" de leve, sem brilho nem tremor.
        var bob = MathF.Sin(t * MathF.Tau / 3.2f);
        var sy = bob * 2.5f * scale;
        var grow = 1f + (0.025f * bob) + (hovered ? 0.08f : 0f);
        var size = new Vector2(IconWidth * scale, IconWidth * scale / Aspect) * grow;
        var center = origin + (box * 0.5f) + new Vector2(0f, sy);

        var draw = ImGui.GetWindowDrawList();

        var tex = this.icon;
        if (tex != null)
        {
            ImGui.SetCursorScreenPos(center - (size * 0.5f));
            ImGui.Image(tex.Handle, size);
        }
        else
        {
            draw.AddCircleFilled(center, size.Y * 0.4f, ImGui.GetColorU32(new Vector4(0.6f, 0.55f, 0.9f, 1f)));
        }

        if (hovered && !this.dragging)
        {
            ImGui.SetTooltip("SNES pausado - clique para voltar ao jogo\narraste para mudar de lugar");
        }

        if (clicked)
        {
            this.main.Restore();
        }
    }

    public void Dispose()
    {
        this.disposed = true;
        this.icon?.Dispose();
        this.icon = null;
    }
}
