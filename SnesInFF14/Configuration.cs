using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Dalamud.Configuration;
using SnesInFF14.Emulation;

namespace SnesInFF14;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public string LastRomPath { get; set; } = string.Empty;
    public string CorePath { get; set; } = string.Empty;

    public float Volume { get; set; } = 0.4f;
    public bool MuteWhenUnfocused { get; set; } = true;
    public float WindowOpacity { get; set; } = 1.0f;
    public int Scale { get; set; } = 3;
    public bool PauseWhenReleased { get; set; } = false;

    // Filtro de imagem estilo TV de tubo (CRT).
    public bool IntegerScale { get; set; } = true;
    public bool CrtEnabled { get; set; } = true;
    public float CrtScanlines { get; set; } = 0.35f;
    public float CrtPixelGrid { get; set; } = 0.15f;
    public float CrtVignette { get; set; } = 0.35f;

    /// <summary>SnesButton -> ImGuiKey (teclado). 0 = sem tecla.</summary>
    public Dictionary<SnesButton, ImGuiKey> KeyMap { get; set; } = DefaultKeys();

    public static Dictionary<SnesButton, ImGuiKey> DefaultKeys() => new()
    {
        [SnesButton.Up] = ImGuiKey.UpArrow,
        [SnesButton.Down] = ImGuiKey.DownArrow,
        [SnesButton.Left] = ImGuiKey.LeftArrow,
        [SnesButton.Right] = ImGuiKey.RightArrow,
        [SnesButton.A] = ImGuiKey.X,
        [SnesButton.B] = ImGuiKey.Z,
        [SnesButton.X] = ImGuiKey.S,
        [SnesButton.Y] = ImGuiKey.A,
        [SnesButton.L] = ImGuiKey.Q,
        [SnesButton.R] = ImGuiKey.W,
        [SnesButton.Start] = ImGuiKey.Enter,
        [SnesButton.Select] = ImGuiKey.RightShift,
    };
}
