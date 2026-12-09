using System;
using NAudio.Wave;

namespace SnesInFF14.Emulation;

/// <summary>Saída de áudio PCM 16-bit estéreo (NAudio WaveOutEvent) com volume próprio e mute.</summary>
public sealed unsafe class AudioOutput : IDisposable
{
    private readonly object gate = new();
    private WaveOutEvent? output;
    private BufferedWaveProvider? buffer;
    private byte[] scratch = new byte[16384];
    private float volume = 0.5f;

    /// <summary>Quando verdadeiro o áudio do emulador é descartado (ex.: janela sem foco).</summary>
    public volatile bool Muted;

    public float Volume
    {
        get => this.volume;
        set
        {
            this.volume = Math.Clamp(value, 0f, 1f);
            lock (this.gate)
            {
                if (this.output != null)
                {
                    this.output.Volume = this.volume;
                }
            }
        }
    }

    public void Start(int sampleRate)
    {
        lock (this.gate)
        {
            this.StopInternal();

            var format = new WaveFormat(sampleRate, 16, 2);
            this.buffer = new BufferedWaveProvider(format)
            {
                DiscardOnBufferOverflow = true,
                BufferDuration = TimeSpan.FromMilliseconds(250),
            };

            this.output = new WaveOutEvent { DesiredLatency = 80 };
            this.output.Init(this.buffer);
            this.output.Volume = this.volume;
            this.output.Play();
        }
    }

    /// <summary>Recebe <paramref name="frames"/> quadros estéreo (L,R intercalados) do core.</summary>
    public void Push(short* data, int frames)
    {
        if (this.Muted || frames <= 0)
        {
            return;
        }

        var bytes = frames * 4;
        lock (this.gate)
        {
            if (this.buffer == null)
            {
                return;
            }

            if (this.scratch.Length < bytes)
            {
                this.scratch = new byte[bytes];
            }

            new ReadOnlySpan<byte>(data, bytes).CopyTo(this.scratch);
            this.buffer.AddSamples(this.scratch, 0, bytes);
        }
    }

    public void Stop()
    {
        lock (this.gate)
        {
            this.StopInternal();
        }
    }

    private void StopInternal()
    {
        this.output?.Stop();
        this.output?.Dispose();
        this.output = null;
        this.buffer = null;
    }

    public void Dispose() => this.Stop();
}
