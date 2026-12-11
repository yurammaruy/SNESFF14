using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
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

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    private static readonly Dictionary<ImGuiKey, int> VkMap = BuildVkMap();

    private readonly Configuration config;
    private readonly HashSet<ImGuiKey> prevDown = new();
    private bool padBlocked;
    private bool prevEsc;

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
        if (this.config.BlockGamepad && !this.padBlocked)
        {
            io.ConfigFlags |= ImGuiConfigFlags.NavEnableGamepad;
            this.padBlocked = true;
        }

        // Reserva: lê também direto do Windows, caso o ImGui não receba as teclas neste ambiente.
        var foreground = IsGameForeground();
        var escNow = foreground && (GetAsyncKeyState(0x1B) & 0x8000) != 0;
        var escEdge = escNow && !this.prevEsc;
        this.prevEsc = escNow;

        if (ImGui.IsKeyPressed(ImGuiKey.Escape, false) || escEdge)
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
            if (this.config.KeyMap.TryGetValue(button, out var key) && key != ImGuiKey.None && (ImGui.IsKeyDown(key) || IsDownRaw(key, foreground)))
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
        if (!this.padBlocked)
        {
            return;
        }

        this.padBlocked = false;
        try
        {
            var io = ImGui.GetIO();
            io.ConfigFlags &= ~ImGuiConfigFlags.NavEnableGamepad;
        }
        catch
        {
            // ImGui indisponível (descarregando): nada a desfazer.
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

            var raw = VkMap.ContainsKey(key) && IsDownRaw(key, IsGameForeground());
            var edge = raw && !this.prevDown.Contains(key);
            if (raw)
            {
                this.prevDown.Add(key);
            }
            else
            {
                this.prevDown.Remove(key);
            }

            if (ImGui.IsKeyPressed(key, false) || edge)
            {
                return key;
            }
        }

        return null;
    }

    private static bool IsGameForeground()
    {
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }

            GetWindowThreadProcessId(hwnd, out var pid);
            return pid == (uint)Environment.ProcessId;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsDownRaw(ImGuiKey key, bool foreground)
    {
        return foreground && VkMap.TryGetValue(key, out var vk) && (GetAsyncKeyState(vk) & 0x8000) != 0;
    }

    private static Dictionary<ImGuiKey, int> BuildVkMap()
    {
        var named = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["UpArrow"] = 0x26, ["DownArrow"] = 0x28, ["LeftArrow"] = 0x25, ["RightArrow"] = 0x27,
            ["Enter"] = 0x0D, ["Space"] = 0x20, ["Tab"] = 0x09, ["Backspace"] = 0x08,
            ["LeftShift"] = 0xA0, ["RightShift"] = 0xA1, ["LeftCtrl"] = 0xA2, ["RightCtrl"] = 0xA3,
            ["LeftAlt"] = 0xA4, ["RightAlt"] = 0xA5,
            ["Insert"] = 0x2D, ["Delete"] = 0x2E, ["Home"] = 0x24, ["End"] = 0x23, ["PageUp"] = 0x21, ["PageDown"] = 0x22,
        };

        var map = new Dictionary<ImGuiKey, int>();
        foreach (var key in Enum.GetValues<ImGuiKey>())
        {
            var name = key.ToString();
            int vk;
            if (named.TryGetValue(name, out vk))
            {
                map[key] = vk;
            }
            else if (name.Length == 1 && name[0] >= 'A' && name[0] <= 'Z')
            {
                map[key] = name[0];
            }
            else if (name.Length == 4 && name.StartsWith("Key", StringComparison.Ordinal) && char.IsDigit(name[3]))
            {
                map[key] = name[3];
            }
            else if (name.Length == 2 && name[0] == '_' && char.IsDigit(name[1]))
            {
                map[key] = name[1];
            }
            else if (name.Length >= 2 && name.Length <= 3 && name[0] == 'F' && int.TryParse(name.AsSpan(1), out var f) && f >= 1 && f <= 12)
            {
                map[key] = 0x6F + f;
            }
        }

        return map;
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
