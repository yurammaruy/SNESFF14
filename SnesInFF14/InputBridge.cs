using System;
using Dalamud.Bindings.ImGui;
using SnesInFF14.Emulation;

namespace SnesInFF14;

/// <summary>
/// Lê o teclado (via ImGui) e produz a máscara do joypad SNES.
/// Enquanto "capturando", o teclado é reservado ao ImGui: o Dalamud não repassa essas teclas ao jogo.
/// O controle (gamepad) também é bloqueado para o jogo enquanto captura, mas o emulador é jogado só pelo teclado.
/// </summary>
public sealed class InputBridge
{
    private static readonly SnesButton[] AllButtons = Enum.GetValues<SnesButton>();

    private readonly Configuration config;
    private bool padBlocked;

    public InputBridge(Configuration config)
    {
        this.config = config;
    }

    /// <summary>Botão que o usuário está remapeando agora (null = nenhum).</summary>
    public SnesButton? Rebinding { get; set; }

    /// <summary>Chame todo frame de UI. Retorna a máscara e informa se o usuário apertou Esc (minimizar).</summary>
    public ushort Poll(bool capturing, out bool exitRequested)
    {
        exitRequested = false;
        var io = ImGui.GetIO();
        if (!capturing)
        {
            // Devolve a navegação por controle ao estado normal.
            if (this.padBlocked)
            {
                io.ConfigFlags &= ~ImGuiConfigFlags.NavEnableGamepad;
                this.padBlocked = false;
            }

            return 0;
        }

        // Reserva o teclado ao ImGui (e portanto ao emulador) neste frame.
        ImGui.SetNextFrameWantCaptureKeyboard(true);

        // Navegação por controle ligada no ImGui: o Dalamud deixa de repassar o controle ao jogo.
        if (!this.padBlocked)
        {
            io.ConfigFlags |= ImGuiConfigFlags.NavEnableGamepad;
            this.padBlocked = true;
        }

        if (ImGui.IsKeyPressed(ImGuiKey.Escape, false))
        {
            exitRequested = true;
            return 0;
        }

        if (this.Rebinding != null)
        {
            return 0;
        }

        var mask = 0;
        foreach (var button in AllButtons)
        {
            if (this.config.KeyMap.TryGetValue(button, out var key) && key != ImGuiKey.None && ImGui.IsKeyDown(key))
            {
                mask |= 1 << (int)button;
            }
        }

        // D-pad não pode ter esquerda+direita ou cima+baixo ao mesmo tempo (alguns jogos travam).
        if ((mask & (1 << (int)SnesButton.Left)) != 0 && (mask & (1 << (int)SnesButton.Right)) != 0)
        {
            mask &= ~((1 << (int)SnesButton.Left) | (1 << (int)SnesButton.Right));
        }

        if ((mask & (1 << (int)SnesButton.Up)) != 0 && (mask & (1 << (int)SnesButton.Down)) != 0)
        {
            mask &= ~((1 << (int)SnesButton.Up) | (1 << (int)SnesButton.Down));
        }

        return (ushort)mask;
    }

    /// <summary>Desfaz o bloqueio do controle (ao descarregar o plugin).</summary>
    public void Release()
    {
        if (this.padBlocked)
        {
            ImGui.GetIO().ConfigFlags &= ~ImGuiConfigFlags.NavEnableGamepad;
            this.padBlocked = false;
        }
    }

    /// <summary>Devolve a próxima tecla pressionada (para remapear), ou null.</summary>
    public ImGuiKey? CaptureKey()
    {
        ImGui.SetNextFrameWantCaptureKeyboard(true);
        foreach (var key in Enum.GetValues<ImGuiKey>())
        {
            if (key == ImGuiKey.None || key == ImGuiKey.Escape || IsModifierMouseOrPad(key))
            {
                continue;
            }

            if (ImGui.IsKeyPressed(key, false))
            {
                return key;
            }
        }

        return null;
    }

    private static bool IsModifierMouseOrPad(ImGuiKey key)
    {
        var name = key.ToString();
        return name.StartsWith("Mouse", StringComparison.Ordinal) ||
               name.StartsWith("Gamepad", StringComparison.Ordinal) ||
               name.Contains("Mod", StringComparison.Ordinal) ||
               name.EndsWith("Ctrl", StringComparison.Ordinal) ||
               name.EndsWith("Alt", StringComparison.Ordinal) ||
               name.EndsWith("Super", StringComparison.Ordinal);
    }
}
