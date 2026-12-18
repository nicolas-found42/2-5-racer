using Racer.Audio.Dsp;

namespace Racer.Audio;

/// <summary>Fixed pool of one-shot voices (no allocation after construction). Oldest voice is stolen when full.</summary>
internal sealed class VoicePool
{
    const int Size = 96;
    readonly Voice[] _voices = new Voice[Size];
    readonly int _sr;
    readonly int _noiseLen;
    Xorshift _rng = new(0xC0FFEEu); // start offsets of noise bursts (js: Math.random() seconds into the buffer)
    int _steal;

    public VoicePool(int sampleRate, float[] noise)
    {
        _sr = sampleRate; _noiseLen = noise.Length;
        for (int i = 0; i < Size; i++) _voices[i] = new Voice(sampleRate, noise);
    }

    Voice Alloc()
    {
        for (int i = 0; i < Size; i++) if (!_voices[i].Active) return _voices[i];
        var v = _voices[_steal]; _steal = (_steal + 1) % Size;
        return v;
    }

    public void Tone(long start, double f, double dur, Wave wave, double g, double f2 = 0, double bus = 1) =>
        Alloc().StartTone(start, f, dur, wave, g, f2, bus);

    public void Burst(long start, double dur, double g, FilterType type, double f, double q, double f2 = 0, double bus = 1)
    {
        int offset = (int)(_rng.NextDouble() * _sr); // 0..1 s, like start(t0, Math.random())
        Alloc().StartBurst(start, dur, g, type, f, q <= 0 ? 1 : q, f2, bus, offset % _noiseLen);
    }

    public void Render(double[] mix, int count, long blockStart)
    {
        for (int i = 0; i < Size; i++)
            if (_voices[i].Active) _voices[i].Render(mix, count, blockStart);
    }
}
