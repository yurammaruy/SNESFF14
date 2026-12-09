namespace SnesInFF14.Emulation;

/// <summary>
/// Botões do joypad SNES. Os valores numéricos são os mesmos IDs de RETRO_DEVICE_JOYPAD do libretro,
/// então o bit (1 &lt;&lt; (int)botão) da máscara de entrada já é o que o core espera.
/// </summary>
public enum SnesButton
{
    B = 0,
    Y = 1,
    Select = 2,
    Start = 3,
    Up = 4,
    Down = 5,
    Left = 6,
    Right = 7,
    A = 8,
    X = 9,
    L = 10,
    R = 11,
}
