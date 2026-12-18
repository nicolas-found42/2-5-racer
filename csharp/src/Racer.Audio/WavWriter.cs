namespace Racer.Audio;

/// <summary>Writes interleaved float samples as a 16-bit PCM WAV file (for offline listening / inspection).</summary>
public static class WavWriter
{
    public static void Write(string path, ReadOnlySpan<float> interleaved, int channels, int sampleRate)
    {
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        using var w = new BinaryWriter(fs);
        int dataBytes = interleaved.Length * 2;
        w.Write("RIFF"u8); w.Write(36 + dataBytes); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)channels);
        w.Write(sampleRate); w.Write(sampleRate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
        w.Write("data"u8); w.Write(dataBytes);
        for (int i = 0; i < interleaved.Length; i++)
        {
            float v = Math.Clamp(interleaved[i], -1f, 1f);
            w.Write((short)Math.Round(v * 32767f));
        }
    }
}
