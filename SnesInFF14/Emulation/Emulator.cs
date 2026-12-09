using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Dalamud.Plugin.Services;

namespace SnesInFF14.Emulation;

/// <summary>
/// Orquestra core + thread de execução + áudio + saves.
/// A thread roda o core em ritmo de relógio (fps do core), independente do FPS do FFXIV.
/// </summary>
public sealed class Emulator : IDisposable
{
    private readonly string saveDir;
    private readonly string systemDir;
    private readonly IPluginLog log;
    private readonly object coreLock = new();

    private LibretroCore? core;
    private Thread? thread;
    private volatile bool running;
    private volatile bool paused;
    private string romName = string.Empty;

    public Emulator(string saveDir, string systemDir, IPluginLog log)
    {
        this.saveDir = saveDir;
        this.systemDir = systemDir;
        this.log = log;
    }

    public AudioOutput Audio { get; } = new();

    public bool IsRunning => this.running && this.core != null;

    public bool Paused
    {
        get => this.paused;
        set => this.paused = value;
    }

    public string? Error { get; private set; }

    public string? RomName => this.core != null ? this.romName : null;

    public float AspectRatio => this.core?.AspectRatio ?? (4f / 3f);

    public string? LastMessage { get; private set; }

    public bool Start(string corePath, string romPath)
    {
        this.Stop();
        this.Error = null;
        this.LastMessage = null;

        try
        {
            Directory.CreateDirectory(this.saveDir);

            var newCore = LibretroCore.Load(corePath, this.systemDir, this.saveDir);
            this.core = newCore;
            newCore.Audio = this.Audio;
            newCore.LoadGame(romPath);

            this.romName = Path.GetFileNameWithoutExtension(romPath);
            this.LoadSaveRam();

            this.Audio.Start((int)Math.Round(newCore.SampleRate));

            this.paused = false;
            this.running = true;
            this.thread = new Thread(this.Loop) { IsBackground = true, Name = "SnesInFF14-Emulator" };
            this.thread.Start();
            return true;
        }
        catch (Exception ex)
        {
            this.log.Error(ex, "Falha ao iniciar o emulador");
            this.Error = ex.Message;
            this.Teardown();
            return false;
        }
    }

    public void Stop()
    {
        if (this.core == null && this.thread == null)
        {
            return;
        }

        this.running = false;
        this.thread?.Join(2000);
        this.thread = null;

        this.SaveSaveRam();
        this.Teardown();
    }

    public void Reset()
    {
        lock (this.coreLock)
        {
            this.core?.Reset();
        }
    }

    public void SaveState()
    {
        try
        {
            byte[]? data;
            lock (this.coreLock)
            {
                data = this.core?.Serialize();
            }

            if (data == null)
            {
                this.LastMessage = "Não foi possível salvar o estado.";
                return;
            }

            Directory.CreateDirectory(this.saveDir);
            File.WriteAllBytes(this.StatePath, data);
            this.LastMessage = "Estado salvo.";
        }
        catch (Exception ex)
        {
            this.log.Error(ex, "Falha ao salvar estado");
            this.LastMessage = "Erro ao salvar estado: " + ex.Message;
        }
    }

    public void LoadState()
    {
        try
        {
            if (!File.Exists(this.StatePath))
            {
                this.LastMessage = "Nenhum estado salvo para esta ROM.";
                return;
            }

            var data = File.ReadAllBytes(this.StatePath);
            bool ok;
            lock (this.coreLock)
            {
                ok = this.core?.Unserialize(data) ?? false;
            }

            this.LastMessage = ok ? "Estado carregado." : "O core recusou o estado salvo.";
        }
        catch (Exception ex)
        {
            this.log.Error(ex, "Falha ao carregar estado");
            this.LastMessage = "Erro ao carregar estado: " + ex.Message;
        }
    }

    public void SetInput(ushort mask)
    {
        var c = this.core;
        if (c != null)
        {
            c.InputMask = mask;
        }
    }

    public bool TryGetFrame(ref long version, ref byte[]? buffer, out int width, out int height)
    {
        var c = this.core;
        if (c == null)
        {
            width = height = 0;
            return false;
        }

        return c.TryCopyFrame(ref version, ref buffer, out width, out height);
    }

    private string StatePath => Path.Combine(this.saveDir, this.romName + ".state");

    private string SaveRamPath => Path.Combine(this.saveDir, this.romName + ".srm");

    private void LoadSaveRam()
    {
        try
        {
            if (this.core != null && File.Exists(this.SaveRamPath))
            {
                this.core.SetSaveRam(File.ReadAllBytes(this.SaveRamPath));
            }
        }
        catch (Exception ex)
        {
            this.log.Warning(ex, "Não foi possível carregar a save RAM");
        }
    }

    private void SaveSaveRam()
    {
        try
        {
            var data = this.core?.GetSaveRam();
            if (data != null && data.Length > 0)
            {
                Directory.CreateDirectory(this.saveDir);
                File.WriteAllBytes(this.SaveRamPath, data);
            }
        }
        catch (Exception ex)
        {
            this.log.Warning(ex, "Não foi possível salvar a save RAM");
        }
    }

    private void Teardown()
    {
        this.running = false;
        this.Audio.Stop();
        var c = this.core;
        this.core = null;
        c?.Dispose();
    }

    private void Loop()
    {
        var c = this.core;
        if (c == null)
        {
            return;
        }

        var clock = Stopwatch.StartNew();
        var step = 1.0 / Math.Max(30.0, c.Fps);
        var next = clock.Elapsed.TotalSeconds;

        while (this.running)
        {
            if (this.paused)
            {
                Thread.Sleep(8);
                next = clock.Elapsed.TotalSeconds;
                continue;
            }

            try
            {
                lock (this.coreLock)
                {
                    c.Run();
                }
            }
            catch (Exception ex)
            {
                this.log.Error(ex, "Erro durante a execução do core");
                this.Error = ex.Message;
                this.running = false;
                break;
            }

            next += step;
            var now = clock.Elapsed.TotalSeconds;
            if (now - next > 0.25)
            {
                next = now; // ficou muito atrasado: não tenta recuperar
                continue;
            }

            while (true)
            {
                var remaining = next - clock.Elapsed.TotalSeconds;
                if (remaining <= 0)
                {
                    break;
                }

                if (remaining > 0.004)
                {
                    Thread.Sleep(1);
                }
                else
                {
                    Thread.SpinWait(200);
                }
            }
        }
    }

    public void Dispose()
    {
        this.Stop();
        this.Audio.Dispose();
    }
}
