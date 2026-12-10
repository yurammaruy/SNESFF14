using System.IO;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using SnesInFF14.Emulation;
using SnesInFF14.Windows;

namespace SnesInFF14;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/snes";

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commands;
    private readonly WindowSystem windows = new("SnesInFF14");
    private readonly Emulator emulator;
    private readonly EmulatorWindow window;
    private readonly MiniIconWindow miniWindow;
    private readonly OptionsHudWindow optionsWindow;
    private readonly IKeyState keyState;
    private readonly IFramework framework;

    public Plugin(
        IDalamudPluginInterface pluginInterface,
        ICommandManager commands,
        ITextureProvider textures,
        IKeyState keyState,
        IFramework framework,
        IPluginLog log)
    {
        this.pluginInterface = pluginInterface;
        this.commands = commands;
        this.keyState = keyState;
        this.framework = framework;

        this.Config = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        var data = pluginInterface.GetPluginConfigDirectory();
        this.CoreDirectory = Path.Combine(data, "cores");

        // Pasta onde o usuário coloca as ROMs: criada automaticamente.
        this.RomDirectory = Path.Combine(data, "roms");
        Directory.CreateDirectory(this.RomDirectory);

        this.emulator = new Emulator(
            saveDir: Path.Combine(data, "saves"),
            systemDir: Path.Combine(data, "system"),
            log: log);

        var input = new InputBridge(this.Config);
        this.window = new EmulatorWindow(this, this.Config, this.emulator, input, textures, pluginInterface.UiBuilder);
        this.miniWindow = new MiniIconWindow(this, this.window, this.emulator, textures);
        this.optionsWindow = new OptionsHudWindow(this.window);
        this.window.Options = this.optionsWindow;
        this.windows.AddWindow(this.window);
        this.windows.AddWindow(this.optionsWindow);
        this.windows.AddWindow(this.miniWindow);

        this.commands.AddHandler(Command, new CommandInfo(this.OnCommand)
        {
            HelpMessage = "/snes  abre/minimiza o emulador.  /snes <caminho da rom>  abre uma ROM.  /snes pause  pausa/continua.",
        });

        framework.Update += this.OnFrameworkUpdate;
        pluginInterface.UiBuilder.Draw += this.windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi += this.Toggle;
        pluginInterface.UiBuilder.OpenConfigUi += this.ToggleOptions;
    }

    public Configuration Config { get; }

    public string CoreDirectory { get; }

    public string RomDirectory { get; }

    public void SaveConfig() => this.pluginInterface.SavePluginConfig(this.Config);

    // Enquanto o emulador captura, o FFXIV não pode "ver" nenhuma tecla: zera o buffer de teclas do jogo a cada tick.
    private void OnFrameworkUpdate(IFramework fw)
    {
        if (this.window.Capturing && this.emulator.IsRunning)
        {
            this.keyState.ClearAll();
        }
    }

    private void Toggle() => this.window.Toggle();

    private void ToggleOptions() => this.optionsWindow.Toggle();

    private void OnCommand(string command, string args)
    {
        args = args.Trim();
        if (args.Length == 0)
        {
            this.Toggle();
            return;
        }

        if (args.Equals("pause", System.StringComparison.OrdinalIgnoreCase))
        {
            this.emulator.Paused = !this.emulator.Paused;
            return;
        }

        this.window.IsOpen = true;
        this.window.StartRom(args.Trim('"'));
    }

    public void Dispose()
    {
        this.framework.Update -= this.OnFrameworkUpdate;
        this.pluginInterface.UiBuilder.Draw -= this.windows.Draw;
        this.pluginInterface.UiBuilder.OpenMainUi -= this.Toggle;
        this.pluginInterface.UiBuilder.OpenConfigUi -= this.ToggleOptions;
        this.commands.RemoveHandler(Command);

        this.window.CommitPlacement();
        this.SaveConfig();
        this.windows.RemoveAllWindows();
        this.miniWindow.Dispose();
        this.window.Dispose();
        this.emulator.Dispose();
    }
}
