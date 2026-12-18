namespace Racer.Audio.Dsp;

/// <summary>Seeded white noise (uniform [-1,1)), two seconds long like the JS buffer, played looped.</summary>
public sealed class NoiseBuffer
{
    public readonly float[] Data;

    public NoiseBuffer(int sampleRate, uint seed = 0x9E3779B9u)
    {
        Data = new float[sampleRate * 2];
        var rng = new Xorshift(seed);
        for (int i = 0; i < Data.Length; i++) Data[i] = (float)(rng.NextDouble() * 2 - 1);
    }
}

/// <summary>Tiny deterministic PRNG (xorshift32) - no global state, no allocation.</summary>
public struct Xorshift
{
    uint _s;
    public Xorshift(uint seed) { _s = seed == 0 ? 1u : seed; }
    public uint NextUInt()
    {
        uint x = _s;
        x ^= x << 13; x ^= x >> 17; x ^= x << 5;
        return _s = x;
    }
    public double NextDouble() => (NextUInt() >> 8) / 16777216.0;
}
