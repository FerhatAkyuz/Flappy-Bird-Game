using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace FlappyBird.Core;

/// <summary>
/// Düşük gecikmeli ses motoru: efektler başlangıçta sentezlenir, ayrı bir iş parçacığında
/// karıştırılıp Windows waveOut API'sine akıtılır. Aynı anda birden çok ses çalabilir.
/// Ses aygıtı yoksa oyun sessizce çalışmaya devam eder.
/// </summary>
internal sealed class AudioEngine : IDisposable
{
    private const int SampleRate = 44100;
    private const int BufferSamples = 512;   // ~11.6 ms
    private const int BufferCount = 4;
    private const float MasterVolume = 0.85f;

    private sealed class Voice
    {
        public required short[] Data;
        public int Position;
        public float Gain;
    }

    private readonly Dictionary<Sfx, short[]> _sounds = new();
    private readonly List<Voice> _voices = new();
    private readonly object _lock = new();
    private readonly AutoResetEvent _bufferDone = new(false);
    private readonly IntPtr[] _headers = new IntPtr[BufferCount];
    private readonly IntPtr[] _buffers = new IntPtr[BufferCount];
    private readonly int[] _mix = new int[BufferSamples];
    private readonly short[] _out = new short[BufferSamples];

    private IntPtr _device = IntPtr.Zero;
    private Thread? _thread;
    private volatile bool _running;

    public bool Muted { get; set; }
    public bool Available { get; private set; }

    public AudioEngine()
    {
        foreach (Sfx sfx in Enum.GetValues<Sfx>()) _sounds[sfx] = Synth.Create(sfx, SampleRate);
        try
        {
            Open();
        }
        catch
        {
            Available = false;
        }
    }

    public void Play(Sfx sfx, float gain = 1f)
    {
        if (Muted || !Available) return;
        lock (_lock)
        {
            // Aynı sesin üst üste binmesini sınırla (ör. çok hızlı kanat çırpma).
            int same = 0;
            for (int i = _voices.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_voices[i].Data, _sounds[sfx]) && ++same >= 3) _voices.RemoveAt(i);
            }
            _voices.Add(new Voice { Data = _sounds[sfx], Gain = gain });
        }
    }

    public void StopAll()
    {
        lock (_lock) _voices.Clear();
    }

    // ------------------------------------------------------------------ aygıt

    private void Open()
    {
        var format = new WaveFormatEx
        {
            wFormatTag = 1, // PCM
            nChannels = 1,
            nSamplesPerSec = SampleRate,
            wBitsPerSample = 16,
            nBlockAlign = 2,
            nAvgBytesPerSec = SampleRate * 2,
            cbSize = 0,
        };

        IntPtr eventHandle = _bufferDone.SafeWaitHandle.DangerousGetHandle();
        int result = waveOutOpen(out _device, WaveMapper, ref format, eventHandle, IntPtr.Zero, CallbackEvent);
        if (result != 0 || _device == IntPtr.Zero)
        {
            _device = IntPtr.Zero;
            Available = false;
            return;
        }

        int headerSize = Marshal.SizeOf<WaveHeader>();
        for (int i = 0; i < BufferCount; i++)
        {
            _buffers[i] = Marshal.AllocHGlobal(BufferSamples * 2);
            Marshal.Copy(new byte[BufferSamples * 2], 0, _buffers[i], BufferSamples * 2);
            _headers[i] = Marshal.AllocHGlobal(headerSize);
            var header = new WaveHeader { lpData = _buffers[i], dwBufferLength = BufferSamples * 2 };
            Marshal.StructureToPtr(header, _headers[i], false);
            waveOutPrepareHeader(_device, _headers[i], headerSize);
        }

        Available = true;
        _running = true;
        _thread = new Thread(MixLoop) { IsBackground = true, Name = "FlappyBird Audio", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    private void MixLoop()
    {
        int headerSize = Marshal.SizeOf<WaveHeader>();
        int flagsOffset = Marshal.OffsetOf<WaveHeader>(nameof(WaveHeader.dwFlags)).ToInt32();
        var queued = new bool[BufferCount];
        try
        {
            while (_running)
            {
                for (int i = 0; i < BufferCount && _running; i++)
                {
                    int flags = Marshal.ReadInt32(_headers[i], flagsOffset);
                    bool free = !queued[i] || (flags & WhdrDone) != 0;
                    if (!free) continue;
                    FillBuffer(_buffers[i]);
                    waveOutWrite(_device, _headers[i], headerSize);
                    queued[i] = true;
                }
                _bufferDone.WaitOne(15);
            }
        }
        catch
        {
            // Ses hatası oyunu asla düşürmemeli.
            Available = false;
        }
    }

    private void FillBuffer(IntPtr target)
    {
        Array.Clear(_mix);
        lock (_lock)
        {
            for (int v = _voices.Count - 1; v >= 0; v--)
            {
                var voice = _voices[v];
                int count = Math.Min(BufferSamples, voice.Data.Length - voice.Position);
                float gain = voice.Gain * MasterVolume;
                for (int i = 0; i < count; i++) _mix[i] += (int)(voice.Data[voice.Position + i] * gain);
                voice.Position += count;
                if (voice.Position >= voice.Data.Length) _voices.RemoveAt(v);
            }
        }
        for (int i = 0; i < BufferSamples; i++)
        {
            // Yumuşak sınırlayıcı: birden çok ses üst üste gelince cızırtı olmasın.
            float x = _mix[i] / 32768f;
            if (x > 0.8f || x < -0.8f) x = MathF.Sign(x) * (0.8f + 0.2f * MathF.Tanh((MathF.Abs(x) - 0.8f) / 0.2f));
            _out[i] = (short)Math.Clamp((int)(x * 32767f), short.MinValue, short.MaxValue);
        }
        Marshal.Copy(_out, 0, target, BufferSamples);
    }

    public void Dispose()
    {
        _running = false;
        _bufferDone.Set();
        _thread?.Join(500);
        if (_device != IntPtr.Zero)
        {
            int headerSize = Marshal.SizeOf<WaveHeader>();
            waveOutReset(_device);
            for (int i = 0; i < BufferCount; i++)
            {
                if (_headers[i] != IntPtr.Zero) waveOutUnprepareHeader(_device, _headers[i], headerSize);
            }
            waveOutClose(_device);
            _device = IntPtr.Zero;
        }
        for (int i = 0; i < BufferCount; i++)
        {
            if (_headers[i] != IntPtr.Zero) Marshal.FreeHGlobal(_headers[i]);
            if (_buffers[i] != IntPtr.Zero) Marshal.FreeHGlobal(_buffers[i]);
            _headers[i] = IntPtr.Zero;
            _buffers[i] = IntPtr.Zero;
        }
        _bufferDone.Dispose();
        Available = false;
    }

    // ------------------------------------------------------------------ P/Invoke

    private const int WaveMapper = -1;
    private const int CallbackEvent = 0x00050000;
    private const int WhdrDone = 0x00000001;

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveFormatEx
    {
        public ushort wFormatTag;
        public ushort nChannels;
        public int nSamplesPerSec;
        public int nAvgBytesPerSec;
        public ushort nBlockAlign;
        public ushort wBitsPerSample;
        public ushort cbSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHeader
    {
        public IntPtr lpData;
        public int dwBufferLength;
        public int dwBytesRecorded;
        public IntPtr dwUser;
        public int dwFlags;
        public int dwLoops;
        public IntPtr lpNext;
        public IntPtr reserved;
    }

    [DllImport("winmm.dll")]
    private static extern int waveOutOpen(out IntPtr device, int deviceId, ref WaveFormatEx format, IntPtr callback, IntPtr instance, int flags);

    [DllImport("winmm.dll")]
    private static extern int waveOutPrepareHeader(IntPtr device, IntPtr header, int size);

    [DllImport("winmm.dll")]
    private static extern int waveOutUnprepareHeader(IntPtr device, IntPtr header, int size);

    [DllImport("winmm.dll")]
    private static extern int waveOutWrite(IntPtr device, IntPtr header, int size);

    [DllImport("winmm.dll")]
    private static extern int waveOutReset(IntPtr device);

    [DllImport("winmm.dll")]
    private static extern int waveOutClose(IntPtr device);
}

/// <summary>Efektlerin prosedürel sentezi (harici ses dosyası gerekmez).</summary>
internal static class Synth
{
    public static short[] Create(Sfx sfx, int rate)
    {
        float[] samples = sfx switch
        {
            Sfx.Wing => Wing(rate),
            Sfx.Point => Point(rate),
            Sfx.Hit => Hit(rate),
            Sfx.Die => Die(rate),
            Sfx.Swoosh => Swoosh(rate),
            Sfx.Click => Click(rate),
            Sfx.Medal => MedalJingle(rate),
            _ => new float[1],
        };
        // Başta ve sonda çok kısa geçiş: tık sesi olmasın.
        int fade = Math.Min(samples.Length / 2, rate / 500);
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            samples[i] *= k;
            samples[samples.Length - 1 - i] *= k;
        }
        var result = new short[samples.Length];
        for (int i = 0; i < samples.Length; i++)
            result[i] = (short)Math.Clamp((int)(samples[i] * 32767f), short.MinValue, short.MaxValue);
        return result;
    }

    private static float[] Buffer(int rate, float seconds) => new float[Math.Max(1, (int)(rate * seconds))];

    /// <summary>Kanat: süpürülen filtreli gürültü + hafif alçalan ton ("fwip").</summary>
    private static float[] Wing(int rate)
    {
        var s = Buffer(rate, 0.11f);
        var rng = new Random(11);
        float lp = 0f, phase = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)rate;
            float k = t / 0.11f;
            float noise = (float)(rng.NextDouble() * 2 - 1);
            float cutoff = 0.55f - 0.45f * k;
            lp += cutoff * (noise - lp);
            float freq = 520f - 300f * k;
            phase += freq / rate;
            float tone = MathF.Sin(phase * MathF.PI * 2f) * 0.35f;
            float env = MathF.Min(1f, t / 0.006f) * MathF.Pow(1f - k, 2.2f);
            s[i] = (lp * 0.9f + tone) * env * 0.5f;
        }
        return s;
    }

    /// <summary>Puan: iki notalı parlak "ding".</summary>
    private static float[] Point(int rate)
    {
        var s = Buffer(rate, 0.42f);
        Note(s, rate, 987.77f, 0f, 0.09f, 0.28f, 18f);
        Note(s, rate, 1318.51f, 0.075f, 0.34f, 0.3f, 7f);
        return s;
    }

    /// <summary>Çarpma: kısa gürültü patlaması ve tok vuruş.</summary>
    private static float[] Hit(int rate)
    {
        var s = Buffer(rate, 0.2f);
        var rng = new Random(5);
        float lp = 0f, phase = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)rate;
            float noise = (float)(rng.NextDouble() * 2 - 1);
            lp += 0.35f * (noise - lp);
            float freq = 150f * MathF.Exp(-t * 9f) + 50f;
            phase += freq / rate;
            float thump = MathF.Sin(phase * MathF.PI * 2f) * MathF.Exp(-t * 18f);
            s[i] = (lp * MathF.Exp(-t * 32f) * 0.8f + thump * 0.9f) * 0.75f;
        }
        return s;
    }

    /// <summary>Düşüş: alçalan, hafif titreşimli ıslık.</summary>
    private static float[] Die(int rate)
    {
        const float duration = 0.55f;
        var s = Buffer(rate, duration);
        float phase = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)rate;
            float k = t / duration;
            float freq = 620f * MathF.Pow(0.22f, k) * (1f + 0.03f * MathF.Sin(t * 2f * MathF.PI * 28f));
            phase += freq / rate;
            float wave = MathF.Tanh(MathF.Sin(phase * MathF.PI * 2f) * 2.5f);
            float env = MathF.Min(1f, t / 0.01f) * (1f - k);
            s[i] = wave * env * 0.22f;
        }
        return s;
    }

    /// <summary>Geçiş: yükselip alçalan filtreli gürültü ("whoosh").</summary>
    private static float[] Swoosh(int rate)
    {
        const float duration = 0.34f;
        var s = Buffer(rate, duration);
        var rng = new Random(23);
        float lp1 = 0f, lp2 = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)rate;
            float k = t / duration;
            float noise = (float)(rng.NextDouble() * 2 - 1);
            float cutoff = 0.05f + 0.25f * MathF.Sin(k * MathF.PI);
            lp1 += cutoff * (noise - lp1);
            lp2 += cutoff * 0.35f * (lp1 - lp2);
            float band = lp1 - lp2;
            float env = MathF.Pow(MathF.Sin(k * MathF.PI), 1.5f);
            s[i] = band * env * 1.1f;
        }
        return s;
    }

    private static float[] Click(int rate)
    {
        var s = Buffer(rate, 0.05f);
        Note(s, rate, 1480f, 0f, 0.05f, 0.22f, 70f);
        return s;
    }

    /// <summary>Madalya / rekor: yükselen arpej.</summary>
    private static float[] MedalJingle(int rate)
    {
        var s = Buffer(rate, 0.6f);
        float[] notes = { 1046.5f, 1318.51f, 1567.98f, 2093f };
        for (int n = 0; n < notes.Length; n++)
            Note(s, rate, notes[n], n * 0.07f, 0.6f - n * 0.07f, 0.17f, 6f);
        return s;
    }

    /// <summary>Harmonikli, üstel sönümlü nota ekler.</summary>
    private static void Note(float[] s, int rate, float freq, float start, float length, float amp, float decay)
    {
        int i0 = (int)(start * rate);
        int i1 = Math.Min(s.Length, (int)((start + length) * rate));
        for (int i = i0; i < i1; i++)
        {
            float t = (i - i0) / (float)rate;
            float w = 2f * MathF.PI * freq * t;
            float wave = MathF.Sin(w) + 0.35f * MathF.Sin(2f * w) + 0.12f * MathF.Sin(3f * w);
            float env = MathF.Min(1f, t / 0.003f) * MathF.Exp(-t * decay);
            s[i] += wave * env * amp;
        }
    }
}
