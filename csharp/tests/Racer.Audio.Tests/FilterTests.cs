using Racer.Audio.Dsp;

namespace Racer.Audio.Tests;

public class FilterTests
{
    /// <summary>Steady-state output amplitude for a unit sine through the filter.</summary>
    static double Gain(FilterType type, double fc, double q, double tone)
    {
        var f = new Biquad();
        f.Set(type, fc, q, Helpers.Sr);
        double phase = 0, peak = 0;
        int n = Helpers.Sr / 2;
        for (int i = 0; i < n; i++)
        {
            double y = f.Process(Math.Sin(2 * Math.PI * phase));
            phase += tone / Helpers.Sr; if (phase >= 1) phase -= 1;
            if (i > n / 2) peak = Math.Max(peak, Math.Abs(y));
        }
        return peak;
    }

    static double Db(double g) => 20 * Math.Log10(g);

    [Theory]
    [InlineData(1.0)]   // BiquadFilter default Q (dB)
    [InlineData(0.0)]
    public void Lowpass_500Hz_AttenuatesHighAndPassesLow(double qDb)
    {
        Assert.True(Db(Gain(FilterType.Lowpass, 500, qDb, 5000)) < -20);
        Assert.InRange(Db(Gain(FilterType.Lowpass, 500, qDb, 100)), -3, 3);
    }

    [Fact]
    public void Lowpass_QIsInDecibels_ResonanceBoostsCutoff()
    {
        // WebAudio lowpass: gain at fc is Q dB (here +6 dB), not a linear Q.
        Assert.InRange(Db(Gain(FilterType.Lowpass, 1000, 6, 1000)), 5.5, 6.5);
    }

    [Fact]
    public void Highpass_AttenuatesLowAndPassesHigh()
    {
        Assert.True(Db(Gain(FilterType.Highpass, 2500, 1, 100)) < -20);
        Assert.InRange(Db(Gain(FilterType.Highpass, 2500, 1, 15000)), -3, 3);
    }

    [Fact]
    public void Bandpass_PeaksNearCentreWithUnityGain()
    {
        const double fc = 1000, q = 5;
        double bestF = 0, bestG = 0;
        for (double f = 200; f <= 5000; f += 25)
        {
            double g = Gain(FilterType.Bandpass, fc, q, f);
            if (g > bestG) { bestG = g; bestF = f; }
        }
        Assert.InRange(bestF, fc - 50, fc + 50);
        Assert.InRange(bestG, 0.97, 1.03);
        Assert.True(Gain(FilterType.Bandpass, fc, q, 200) < 0.2);
        Assert.True(Gain(FilterType.Bandpass, fc, q, 5000) < 0.2);
        // half-power point: gain 1/sqrt(2)
        Assert.InRange(Gain(FilterType.Bandpass, fc, q, 1105), 0.68, 0.73); // -3 dB point at fc*(sqrt(1+1/4q^2)+1/2q)
    }

    [Fact]
    public void Oscillators_AreBoundedAndHaveCorrectFrequency()
    {
        foreach (var wave in Enum.GetValues<Wave>())
        {
            double phase = 0, peak = 0; int crossings = 0; double prev = 0;
            for (int i = 0; i < Helpers.Sr; i++)
            {
                double v = Oscillator.Next(wave, ref phase, 440, Helpers.Sr);
                peak = Math.Max(peak, Math.Abs(v));
                if (prev < 0 && v >= 0) crossings++;
                prev = v;
            }
            Assert.InRange(peak, 0.9, 1.15);          // PolyBLEP overshoot is small
            Assert.InRange(crossings, 438, 442);     // 440 Hz
        }
    }

    [Fact]
    public void Compressor_ReducesLoudSignalsMoreThanQuietOnes()
    {
        double Steady(double amp)
        {
            var c = new Compressor(Helpers.Sr);
            double phase = 0, peak = 0;
            for (int i = 0; i < Helpers.Sr; i++)
            {
                double y = c.Process(amp * Math.Sin(2 * Math.PI * phase));
                phase += 220.0 / Helpers.Sr; if (phase >= 1) phase -= 1;
                if (i > Helpers.Sr / 2) peak = Math.Max(peak, Math.Abs(y));
            }
            return peak;
        }
        double quiet = Steady(0.05), loud = Steady(1.0), veryLoud = Steady(4.0);
        Assert.InRange(quiet / 0.05, 1.0, 1.6);   // below threshold: only the makeup gain
        Assert.True(loud / 1.0 < quiet / 0.05);   // loud is attenuated relative to quiet
        Assert.True(veryLoud / loud < 3.0, $"{veryLoud} {loud}"); // 4x (+12 dB) in -> clearly less than 4x out
    }
}
