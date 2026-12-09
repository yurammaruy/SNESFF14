using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SnesInFF14.Emulation;

/// <summary>
/// Wrapper fino da API libretro (https://docs.libretro.com/development/cores/developing-cores/).
/// Carrega uma DLL de core (ex.: snes9x_libretro.dll) e expõe: carregar ROM, rodar um frame,
/// frame de vídeo em BGRA, áudio, save RAM e save states.
/// Só pode existir um core ativo por vez (os callbacks do libretro não carregam contexto).
/// </summary>
public sealed unsafe class LibretroCore : IDisposable
{
    // Comandos de ambiente (retro_environment) que tratamos.
    private const uint EnvGetCanDupe = 3;
    private const uint EnvSetPerformanceLevel = 8;
    private const uint EnvGetSystemDirectory = 9;
    private const uint EnvSetPixelFormat = 10;
    private const uint EnvSetInputDescriptors = 11;
    private const uint EnvGetVariable = 15;
    private const uint EnvSetVariables = 16;
    private const uint EnvGetVariableUpdate = 17;
    private const uint EnvGetSaveDirectory = 31;
    private const uint EnvSetSystemAvInfo = 32;
    private const uint EnvSetControllerInfo = 35;
    private const uint EnvSetGeometry = 37;
    private const uint EnvGetCoreOptionsVersion = 52;

    private const uint DeviceJoypad = 1;
    private const uint DeviceIdJoypadMask = 256;
    public const uint MemorySaveRam = 0;

    private const int PixelFormatXrgb8888 = 1;
    private const int PixelFormatRgb565 = 2;

    private static LibretroCore? active;

    [StructLayout(LayoutKind.Sequential)]
    private struct GameInfo
    {
        public byte* Path;
        public void* Data;
        public nuint Size;
        public byte* Meta;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GameGeometry
    {
        public uint BaseWidth;
        public uint BaseHeight;
        public uint MaxWidth;
        public uint MaxHeight;
        public float AspectRatio;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemTiming
    {
        public double Fps;
        public double SampleRate;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemAvInfo
    {
        public GameGeometry Geometry;
        public SystemTiming Timing;
    }

    private nint library;

    private delegate* unmanaged[Cdecl]<void> retroInit;
    private delegate* unmanaged[Cdecl]<void> retroDeinit;
    private delegate* unmanaged[Cdecl]<void> retroRun;
    private delegate* unmanaged[Cdecl]<void> retroReset;
    private delegate* unmanaged[Cdecl]<void> retroUnloadGame;
    private delegate* unmanaged[Cdecl]<uint> retroApiVersion;
    private delegate* unmanaged[Cdecl]<SystemAvInfo*, void> retroGetSystemAvInfo;
    private delegate* unmanaged[Cdecl]<GameInfo*, byte> retroLoadGame;
    private delegate* unmanaged[Cdecl]<nuint> retroSerializeSize;
    private delegate* unmanaged[Cdecl]<void*, nuint, byte> retroSerialize;
    private delegate* unmanaged[Cdecl]<void*, nuint, byte> retroUnserialize;
    private delegate* unmanaged[Cdecl]<uint, void*> retroGetMemoryData;
    private delegate* unmanaged[Cdecl]<uint, nuint> retroGetMemorySize;

    private byte* systemDirPtr;
    private byte* saveDirPtr;
    private byte* romPathPtr;
    private void* romData;

    private bool initialized;
    private bool gameLoaded;
    private int pixelFormat = PixelFormatRgb565;

    private byte[] frame = Array.Empty<byte>();

    /// <summary>Trava que protege <see cref="frame"/> (escrito pela thread do emulador, lido pela UI).</summary>
    public object FrameLock { get; } = new();

    /// <summary>Incrementa a cada frame novo de vídeo.</summary>
    public long FrameVersion { get; private set; }

    public int FrameWidth { get; private set; }
    public int FrameHeight { get; private set; }
    public double Fps { get; private set; } = 60.0;
    public double SampleRate { get; private set; } = 32040.0;
    public float AspectRatio { get; private set; } = 4f / 3f;

    /// <summary>Máscara de botões do jogador 1 (bit i = <see cref="SnesButton"/> i). Escrita pela UI, lida pelo core.</summary>
    public volatile int InputMask;

    /// <summary>Destino do áudio. Pode ser nulo.</summary>
    public AudioOutput? Audio { get; set; }

    private LibretroCore()
    {
    }

    public static LibretroCore Load(string corePath, string systemDir, string saveDir)
    {
        if (!File.Exists(corePath))
        {
            throw new FileNotFoundException("Core libretro não encontrado.", corePath);
        }

        var core = new LibretroCore();
        try
        {
            core.Initialize(corePath, systemDir, saveDir);
            return core;
        }
        catch
        {
            core.Dispose();
            throw;
        }
    }

    private void Initialize(string corePath, string systemDir, string saveDir)
    {
        Directory.CreateDirectory(systemDir);
        Directory.CreateDirectory(saveDir);
        systemDirPtr = (byte*)Marshal.StringToCoTaskMemUTF8(systemDir);
        saveDirPtr = (byte*)Marshal.StringToCoTaskMemUTF8(saveDir);

        library = NativeLibrary.Load(corePath);

        retroInit = (delegate* unmanaged[Cdecl]<void>)Export("retro_init");
        retroDeinit = (delegate* unmanaged[Cdecl]<void>)Export("retro_deinit");
        retroRun = (delegate* unmanaged[Cdecl]<void>)Export("retro_run");
        retroReset = (delegate* unmanaged[Cdecl]<void>)Export("retro_reset");
        retroUnloadGame = (delegate* unmanaged[Cdecl]<void>)Export("retro_unload_game");
        retroApiVersion = (delegate* unmanaged[Cdecl]<uint>)Export("retro_api_version");
        retroGetSystemAvInfo = (delegate* unmanaged[Cdecl]<SystemAvInfo*, void>)Export("retro_get_system_av_info");
        retroLoadGame = (delegate* unmanaged[Cdecl]<GameInfo*, byte>)Export("retro_load_game");
        retroSerializeSize = (delegate* unmanaged[Cdecl]<nuint>)Export("retro_serialize_size");
        retroSerialize = (delegate* unmanaged[Cdecl]<void*, nuint, byte>)Export("retro_serialize");
        retroUnserialize = (delegate* unmanaged[Cdecl]<void*, nuint, byte>)Export("retro_unserialize");
        retroGetMemoryData = (delegate* unmanaged[Cdecl]<uint, void*>)Export("retro_get_memory_data");
        retroGetMemorySize = (delegate* unmanaged[Cdecl]<uint, nuint>)Export("retro_get_memory_size");

        if (retroApiVersion() != 1)
        {
            throw new InvalidOperationException("Versão da API libretro incompatível (esperado 1).");
        }

        var setEnvironment = (delegate* unmanaged[Cdecl]<delegate* unmanaged[Cdecl]<uint, void*, byte>, void>)Export("retro_set_environment");
        var setVideoRefresh = (delegate* unmanaged[Cdecl]<delegate* unmanaged[Cdecl]<void*, uint, uint, nuint, void>, void>)Export("retro_set_video_refresh");
        var setAudioSample = (delegate* unmanaged[Cdecl]<delegate* unmanaged[Cdecl]<short, short, void>, void>)Export("retro_set_audio_sample");
        var setAudioBatch = (delegate* unmanaged[Cdecl]<delegate* unmanaged[Cdecl]<short*, nuint, nuint>, void>)Export("retro_set_audio_sample_batch");
        var setInputPoll = (delegate* unmanaged[Cdecl]<delegate* unmanaged[Cdecl]<void>, void>)Export("retro_set_input_poll");
        var setInputState = (delegate* unmanaged[Cdecl]<delegate* unmanaged[Cdecl]<uint, uint, uint, uint, short>, void>)Export("retro_set_input_state");

        active = this;

        // Ordem exigida pelo libretro: environment -> init -> demais callbacks -> load_game.
        setEnvironment(&EnvironmentCb);
        retroInit();
        initialized = true;
        setVideoRefresh(&VideoRefreshCb);
        setAudioSample(&AudioSampleCb);
        setAudioBatch(&AudioSampleBatchCb);
        setInputPoll(&InputPollCb);
        setInputState(&InputStateCb);
    }

    private nint Export(string name) => NativeLibrary.GetExport(library, name);

    /// <summary>Carrega uma ROM (.sfc/.smc). O arquivo inteiro é entregue ao core em memória.</summary>
    public void LoadGame(string romPath)
    {
        var bytes = File.ReadAllBytes(romPath);

        romData = NativeMemory.Alloc((nuint)bytes.Length);
        bytes.AsSpan().CopyTo(new Span<byte>(romData, bytes.Length));
        romPathPtr = (byte*)Marshal.StringToCoTaskMemUTF8(romPath);

        var info = new GameInfo
        {
            Path = romPathPtr,
            Data = romData,
            Size = (nuint)bytes.Length,
            Meta = null,
        };

        if (retroLoadGame(&info) == 0)
        {
            throw new InvalidOperationException("O core recusou a ROM (arquivo inválido ou formato não suportado).");
        }

        gameLoaded = true;

        SystemAvInfo av = default;
        retroGetSystemAvInfo(&av);
        Fps = av.Timing.Fps > 1 ? av.Timing.Fps : 60.0;
        SampleRate = av.Timing.SampleRate > 1 ? av.Timing.SampleRate : 32040.0;
        AspectRatio = av.Geometry.AspectRatio > 0.1f ? av.Geometry.AspectRatio : 4f / 3f;
    }

    public void Run() => retroRun();

    public void Reset() => retroReset();

    public byte[]? Serialize()
    {
        var size = retroSerializeSize();
        if (size == 0)
        {
            return null;
        }

        var buffer = new byte[(int)size];
        fixed (byte* p = buffer)
        {
            return retroSerialize(p, size) != 0 ? buffer : null;
        }
    }

    public bool Unserialize(byte[] data)
    {
        fixed (byte* p = data)
        {
            return retroUnserialize(p, (nuint)data.Length) != 0;
        }
    }

    public byte[]? GetSaveRam()
    {
        var size = retroGetMemorySize(MemorySaveRam);
        var ptr = retroGetMemoryData(MemorySaveRam);
        if (size == 0 || ptr == null)
        {
            return null;
        }

        return new ReadOnlySpan<byte>(ptr, (int)size).ToArray();
    }

    public void SetSaveRam(byte[] data)
    {
        var size = retroGetMemorySize(MemorySaveRam);
        var ptr = retroGetMemoryData(MemorySaveRam);
        if (size == 0 || ptr == null)
        {
            return;
        }

        var count = Math.Min((int)size, data.Length);
        data.AsSpan(0, count).CopyTo(new Span<byte>(ptr, count));
    }

    /// <summary>Copia o frame atual (BGRA, alfa = 255) se houver um mais novo que <paramref name="version"/>.</summary>
    public bool TryCopyFrame(ref long version, ref byte[]? destination, out int width, out int height)
    {
        lock (FrameLock)
        {
            width = FrameWidth;
            height = FrameHeight;
            if (FrameVersion == version || frame.Length == 0)
            {
                return false;
            }

            if (destination == null || destination.Length < frame.Length)
            {
                destination = new byte[frame.Length];
            }

            Buffer.BlockCopy(frame, 0, destination, 0, frame.Length);
            version = FrameVersion;
            return true;
        }
    }

    // ---------------------------------------------------------------- callbacks (libretro -> nós)

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static byte EnvironmentCb(uint cmd, void* data)
    {
        try
        {
            var self = active;
            if (self == null)
            {
                return 0;
            }

            switch (cmd)
            {
                case EnvGetCanDupe:
                    *(byte*)data = 1;
                    return 1;

                case EnvSetPerformanceLevel:
                case EnvSetInputDescriptors:
                case EnvSetControllerInfo:
                case EnvSetVariables:
                case EnvSetGeometry:
                case EnvSetSystemAvInfo:
                    return 1;

                case EnvGetSystemDirectory:
                    *(byte**)data = self.systemDirPtr;
                    return 1;

                case EnvGetSaveDirectory:
                    *(byte**)data = self.saveDirPtr;
                    return 1;

                case EnvSetPixelFormat:
                {
                    var format = *(int*)data;
                    if (format == PixelFormatXrgb8888 || format == PixelFormatRgb565)
                    {
                        self.pixelFormat = format;
                        return 1;
                    }

                    return 0;
                }

                case EnvGetVariableUpdate:
                    *(byte*)data = 0;
                    return 1;

                case EnvGetCoreOptionsVersion:
                    *(uint*)data = 0;
                    return 1;

                case EnvGetVariable:
                default:
                    return 0;
            }
        }
        catch
        {
            return 0;
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void VideoRefreshCb(void* data, uint width, uint height, nuint pitch)
    {
        try
        {
            active?.OnVideo(data, width, height, pitch);
        }
        catch
        {
            // Exceções não podem atravessar a fronteira nativa.
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void AudioSampleCb(short left, short right)
    {
        try
        {
            var self = active;
            if (self?.Audio == null)
            {
                return;
            }

            var pair = stackalloc short[2];
            pair[0] = left;
            pair[1] = right;
            self.Audio.Push(pair, 1);
        }
        catch
        {
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static nuint AudioSampleBatchCb(short* data, nuint frames)
    {
        try
        {
            active?.Audio?.Push(data, (int)frames);
        }
        catch
        {
        }

        return frames;
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static void InputPollCb()
    {
        // A máscara já é atualizada pela UI a cada frame; nada a fazer aqui.
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static short InputStateCb(uint port, uint device, uint index, uint id)
    {
        var self = active;
        if (self == null || port != 0 || (device & 0xFF) != DeviceJoypad)
        {
            return 0;
        }

        var mask = self.InputMask;
        if (id == DeviceIdJoypadMask)
        {
            return (short)mask;
        }

        return id < 16 ? (short)((mask >> (int)id) & 1) : (short)0;
    }

    private void OnVideo(void* data, uint width, uint height, nuint pitch)
    {
        if (data == null || width == 0 || height == 0)
        {
            return; // frame repetido (dupe): mantém o anterior
        }

        var needed = checked((int)(width * height * 4));
        lock (FrameLock)
        {
            if (frame.Length != needed)
            {
                frame = new byte[needed];
            }

            fixed (byte* dstBase = frame)
            {
                for (uint y = 0; y < height; y++)
                {
                    var srcRow = (byte*)data + (nuint)y * pitch;
                    var dst = (uint*)(dstBase + (nint)y * (nint)width * 4);

                    if (pixelFormat == PixelFormatXrgb8888)
                    {
                        var src = (uint*)srcRow;
                        for (uint x = 0; x < width; x++)
                        {
                            dst[x] = src[x] | 0xFF000000u; // XRGB -> BGRA opaco
                        }
                    }
                    else
                    {
                        var src = (ushort*)srcRow;
                        for (uint x = 0; x < width; x++)
                        {
                            uint p = src[x];
                            uint r = (p >> 11) & 0x1F;
                            uint g = (p >> 5) & 0x3F;
                            uint b = p & 0x1F;
                            r = (r << 3) | (r >> 2);
                            g = (g << 2) | (g >> 4);
                            b = (b << 3) | (b >> 2);
                            dst[x] = 0xFF000000u | (r << 16) | (g << 8) | b;
                        }
                    }
                }
            }

            FrameWidth = (int)width;
            FrameHeight = (int)height;
            FrameVersion++;
        }
    }

    public void Dispose()
    {
        if (active == this)
        {
            active = null;
        }

        try
        {
            if (gameLoaded)
            {
                retroUnloadGame();
                gameLoaded = false;
            }

            if (initialized)
            {
                retroDeinit();
                initialized = false;
            }
        }
        catch
        {
            // Já estamos desmontando; ignorar falhas do core.
        }

        if (library != 0)
        {
            NativeLibrary.Free(library);
            library = 0;
        }

        if (romData != null)
        {
            NativeMemory.Free(romData);
            romData = null;
        }

        Free(ref romPathPtr);
        Free(ref systemDirPtr);
        Free(ref saveDirPtr);
    }

    private static void Free(ref byte* ptr)
    {
        if (ptr != null)
        {
            Marshal.FreeCoTaskMem((nint)ptr);
            ptr = null;
        }
    }
}
