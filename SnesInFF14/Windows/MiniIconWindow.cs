using System;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;
using Dalamud.Plugin.Services;
using SnesInFF14.Emulation;

namespace SnesInFF14.Windows;

/// <summary>
/// Ícone de controle mostrado enquanto o emulador está minimizado (Esc). É um HUD (sem janela): flutua devagar.
/// Clique volta ao jogo; arrastar muda o ícone de lugar.
/// </summary>
public sealed class MiniIconWindow : IDisposable
{
    private const float IconWidth = 64f;      // largura em pixels (sem escala da interface)
    private const float Aspect = 256f / 134f; // largura / altura do gamepad.png

    private readonly Plugin plugin;
    private readonly EmulatorWindow main;
    private readonly Emulator emulator;
    private IDalamudTextureWrap? icon;
    private bool disposed;
    private bool pressing;
    private bool dragging;
    private float dragDistance;

    public MiniIconWindow(Plugin plugin, EmulatorWindow main, Emulator emulator, ITextureProvider textures)
    {
        this.plugin = plugin;
        this.main = main;
        this.emulator = emulator;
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

    public void Draw()
    {
        // Só aparece com um jogo carregado e a TV minimizada.
        if (!this.emulator.IsRunning || this.main.IsOpen)
        {
            this.pressing = false;
            this.dragging = false;
            return;
        }

        var scale = ImGuiHelpers.GlobalScale;
        var vp = ImGuiHelpers.MainViewport;
        var vpPos = vp.Pos;
        var vpSize = vp.Size;
        var cfg = this.plugin.Config;

        var pad = 16f * scale;
        var w = IconWidth * scale;
        var box = new Vector2(w + (pad * 2), (w / Aspect) + (pad * 2));
        var min = new Vector2(
            Math.Clamp(vpPos.X + vpSize.X - box.X - (cfg.MiniRight * scale), vpPos.X, Math.Max(vpPos.X, vpPos.X + vpSize.X - box.X)),
            Math.Clamp(vpPos.Y + vpSize.Y - box.Y - (cfg.MiniBottom * scale), vpPos.Y, Math.Max(vpPos.Y, vpPos.Y + vpSize.Y - box.Y)));
        var max = min + box;

        var mp = ImGui.GetIO().MousePos;
        var hovered = mp.X >= min.X && mp.X < max.X && mp.Y >= min.Y && mp.Y < max.Y;
        if (hovered || this.pressing)
        {
            ImGui.SetNextFrameWantCaptureMouse(true);
        }

        // Arrastar (movimento > 5 px) muda a posição; um clique simples abre o emulador.
        if (hovered && !this.pressing && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            this.pressing = true;
            this.dragging = false;
            this.dragDistance = 0f;
        }

        if (this.pressing)
        {
            if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                var delta = ImGui.GetIO().MouseDelta;
                this.dragDistance += delta.Length();
                if (this.dragDistance > 5f * scale)
                {
                    this.dragging = true;
                }

                if (this.dragging)
                {
                    cfg.MiniRight = Math.Max(0f, cfg.MiniRight - (delta.X / scale));
                    cfg.MiniBottom = Math.Max(0f, cfg.MiniBottom - (delta.Y / scale));
                }
            }
            else
            {
                this.pressing = false;
                if (this.dragging)
                {
                    this.plugin.SaveConfig();
                }
                else if (hovered)
                {
                    this.dragging = false;
                    this.main.Restore();
                    return;
                }

                this.dragging = false;
            }
        }

        // Movimento calmo: flutua devagar e "respira" de leve, sem brilho nem tremor.
        var t = (float)ImGui.GetTime();
        var bob = MathF.Sin(t * MathF.Tau / 3.2f);
        var grow = 1f + (0.025f * bob) + (hovered ? 0.08f : 0f);
        var size = new Vector2(IconWidth * scale, IconWidth * scale / Aspect) * grow;
        var center = ((min + max) * 0.5f) + new Vector2(0f, bob * 2.5f * scale);

        var draw = ImGui.GetForegroundDrawList();
        var tex = this.icon;
        if (tex != null)
        {
            draw.AddImage(tex.Handle, center - (size * 0.5f), center + (size * 0.5f), Vector2.Zero, Vector2.One, 0xFFFFFFFF);
        }
        else
        {
            draw.AddCircleFilled(center, size.Y * 0.4f, ImGui.GetColorU32(new Vector4(0.6f, 0.55f, 0.9f, 1f)));
        }

        if (hovered && !this.dragging)
        {
            ImGui.SetTooltip("SNES pausado - clique para voltar ao jogo\narraste para mudar de lugar");
        }
    }

    public void Dispose()
    {
        this.disposed = true;
        this.icon?.Dispose();
        this.icon = null;
    }
}
