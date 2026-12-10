using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace SnesInFF14.Windows;

/// <summary>
/// HUD de opções: janela separada, aberta em paralelo à TV, no mesmo estilo de OSD (texto verde sobre preto).
/// O conteúdo é desenhado por <see cref="EmulatorWindow.DrawOptions"/>.
/// </summary>
public sealed class OptionsHudWindow : Window
{
    private readonly EmulatorWindow main;
    private bool stylePushed;

    public OptionsHudWindow(EmulatorWindow main)
        : base(
            "Opcoes###SnesInFF14Options",
            ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        this.main = main;
        this.RespectCloseHotkey = false;
        this.IsOpen = false;
        this.Size = new Vector2(500, 660);
        this.SizeCondition = ImGuiCond.FirstUseEver;
        this.SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(320, 260) };
    }

    public override void PreDraw()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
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

    public override void Draw()
    {
        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        var end = pos + size;

        // painel: preto com aro dourado fino, como a moldura da TV
        draw.AddRectFilled(pos, end, ImGui.GetColorU32(new Vector4(0.02f, 0.025f, 0.02f, 0.97f)), 14f * scale);
        draw.AddRect(pos + new Vector2(1f, 1f), end - new Vector2(1f, 1f), ImGui.GetColorU32(new Vector4(0.80f, 0.62f, 0.22f, 1f)), 14f * scale, ImDrawFlags.None, 1.8f * scale);

        // faixa de cima: arrastar daqui move o HUD
        var handle = 22f * scale;
        ImGui.SetCursorScreenPos(pos);
        ImGui.InvisibleButton("##hudDrag", new Vector2(size.X, handle));
        if (ImGui.IsItemActive())
        {
            ImGui.SetWindowPos(ImGui.GetWindowPos() + ImGui.GetIO().MouseDelta);
        }

        for (var i = -1; i <= 1; i++)
        {
            draw.AddCircleFilled(pos + new Vector2((size.X * 0.5f) + (i * 7f * scale), handle * 0.5f), 1.8f * scale, ImGui.GetColorU32(new Vector4(0.55f, 0.5f, 0.35f, 0.9f)));
        }

        this.main.DrawOptions(pos + new Vector2(6f, 24f) * scale, size - new Vector2(12f, 30f) * scale);
    }
}
