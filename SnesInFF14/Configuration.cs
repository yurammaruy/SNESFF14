using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Dalamud.Configuration;
using SnesInFF14.Emulation;

namespace SnesInFF14;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 2;

    public string LastRomPath { get; set; } = string.Empty;
    public string CorePath { get; set; } = string.Empty;

    public float Volume { get; set; } = 0.4f;
    public bool MuteWhenUnfocused { get; set; } = true;
    public float WindowOpacity { get; set; } = 1.0f;
    public int Scale { get; set; } = 3;
    public bool PauseWhenReleased { get; set; } = false;

    public bool IntegerScale { get; set; } = true;

    /// <summary>Idioma da interface: pt (padrão), en, ja, de, fr, zh, ko.</summary>
    public string Language { get; set; } = "pt";

    /// <summary>Bloqueia o controle (gamepad) para o FFXIV enquanto captura. Faz o Dalamud mostrar o aviso "Gamepad Mode On".</summary>
    public bool BlockGamepad { get; set; } = false;

    // TV dentro do jogo (distâncias em unidades do jogo, ~metros).
    public bool TvSide { get; set; } = false;     // true = TV do lado oposto do personagem ("girar tela")
    public bool TvMirror { get; set; } = false;
    public bool TvFlipV { get; set; } = false;
    public float TvDistance { get; set; } = 4f;
    public float TvHeight { get; set; } = 2.2f;
    public float TvWidth { get; set; } = 3.2f;

    // Barra de controles (HUD 2D).
    public bool BarPlaced { get; set; } = false;
    public float BarX { get; set; }
    public float BarY { get; set; }

    // Posição do ícone minimizado: distância (em pixels sem escala) das bordas direita e inferior da tela.
    public float MiniRight { get; set; } = 14f;
    public float MiniBottom { get; set; } = 58f;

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
