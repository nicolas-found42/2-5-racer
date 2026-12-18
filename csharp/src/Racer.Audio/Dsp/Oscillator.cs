namespace Racer.Audio.Dsp;

public enum Wave { Sine, Square, Sawtooth, Triangle }

/// <summary>
/// Oscillator waveforms with the phase convention of Web Audio's PeriodicWave types
/// (sine-phase: every wave crosses zero rising at phase 0). Saw and square are PolyBLEP
/// band-limited; the triangle is naive (its aliasing falls off as 1/n^2).
/// </summary>
public static class Oscillator
{
    public static double Next(Wave wave, ref double phase, double freqHz, double sampleRate)
    {
        double dt = freqHz / sampleRate;
        if (dt < 0) dt = 0; else if (dt > 0.5) dt = 0.5;
        double p = phase, v;
        switch (wave)
        {
            case Wave.Sine:
                v = Math.Sin(2 * Math.PI * p);
                break;
            case Wave.Square:
            {
                double q = p + 0.5; if (q >= 1) q -= 1;
                v = (p < 0.5 ? 1.0 : -1.0) + PolyBlep(p, dt) - PolyBlep(q, dt);
                break;
            }
            case Wave.Sawtooth:
            {
                double q = p + 0.5; if (q >= 1) q -= 1; // discontinuity at p = 0.5, value 0 at p = 0
                v = 2 * q - 1 - PolyBlep(q, dt);
                break;
            }
            default:
                v = p < 0.25 ? 4 * p : p < 0.75 ? 2 - 4 * p : 4 * p - 4;
                break;
        }
        p += dt;
        if (p >= 1) p -= 1;
        phase = p;
        return v;
    }

    static double PolyBlep(double t, double dt)
    {
        if (t < dt) { t /= dt; return t + t - t * t - 1; }
        if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; }
        return 0;
    }
}
