using Racer.Audio;

namespace Racer.Audio.Tests;

/// <summary>Headless helpers: everything renders to memory; nothing here touches an audio device.</summary>
internal static class Helpers
{
    public const int Sr = 48000;

    /// <summary>Renders <paramref name="seconds"/> of audio in 512-frame blocks; returns the left channel and asserts L == R.</summary>
    public static float[] Render(Synth s, double seconds, Action<double>? perBlock = null)
    {
        int frames = (int)Math.Round(seconds * s.SampleRate);
        var left = new float[frames];
        var buf = new float[1024];
        for (int done = 0; done < frames; done += 512)
        {
            perBlock?.Invoke((double)done / s.SampleRate);
            s.Render(buf);
            for (int i = 0; i < 512 && done + i < frames; i++)
            {
                Assert.Equal(buf[i * 2], buf[i * 2 + 1]);
                left[done + i] = buf[i * 2];
            }
        }
        return left;
    }

    public static float Peak(float[] x, double fromSec, double toSec, int sr = Sr)
    {
        int a = Math.Max(0, (int)(fromSec * sr)), b = Math.Min(x.Length, (int)(toSec * sr));
        float p = 0;
        for (int i = a; i < b; i++) p = Math.Max(p, Math.Abs(x[i]));
        return p;
    }

    public static double Rms(float[] x, double fromSec, double toSec, int sr = Sr)
    {
        int a = Math.Max(0, (int)(fromSec * sr)), b = Math.Min(x.Length, (int)(toSec * sr));
        double s = 0;
        for (int i = a; i < b; i++) s += (double)x[i] * x[i];
        return Math.Sqrt(s / Math.Max(1, b - a));
    }

    /// <summary>Frequency (Hz) of the strongest FFT bin in the segment, Hann windowed, power-of-two length.</summary>
    public static double DominantFrequency(float[] x, int start, int length, int sr = Sr, double minHz = 20)
    {
        var re = new double[length]; var im = new double[length];
        for (int i = 0; i < length; i++)
            re[i] = x[start + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / length));
        Fft(re, im);
        int best = 0; double bestP = -1;
        for (int k = (int)(minHz * length / sr); k < length / 2; k++)
        {
            double p = re[k] * re[k] + im[k] * im[k];
            if (p > bestP) { bestP = p; best = k; }
        }
        return (double)best * sr / length;
    }

    public static void Fft(double[] re, double[] im)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2 * Math.PI / len;
            double wr = Math.Cos(ang), wi = Math.Sin(ang);
            for (int i = 0; i < n; i += len)
            {
                double cr = 1, ci = 0;
                for (int k = 0; k < len / 2; k++)
                {
                    int a = i + k, b = i + k + len / 2;
                    double tr = re[b] * cr - im[b] * ci, ti = re[b] * ci + im[b] * cr;
                    re[b] = re[a] - tr; im[b] = im[a] - ti; re[a] += tr; im[a] += ti;
                    double ncr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = ncr;
                }
            }
        }
    }
}
