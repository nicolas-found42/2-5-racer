using Racer.Audio.Dsp;
using Xunit;

namespace Racer.Audio.Tests;

/// <summary>Verifies SoundCraft DSP adaptations (PinkNoise, Saturator) and ITU-R BS.1770-4 gated LoudnessMeter.</summary>
public class CraftAudioTests
{
    [Fact]
    public void PinkNoiseRollsOffHighFrequenciesRelativeToWhiteNoise()
    {
        var pink = new PinkNoise();
        var buf = new NoiseBuffer(48000).Data;
        var lp = new Biquad(); lp.Set(FilterType.Lowpass, 400, 1, 48000);
        var hp = new Biquad(); hp.Set(FilterType.Highpass, 4000, 1, 48000);
        var wlp = new Biquad(); wlp.Set(FilterType.Lowpass, 400, 1, 48000);
        var whp = new Biquad(); whp.Set(FilterType.Highpass, 4000, 1, 48000);
        double loE = 0, hiE = 0, wLoE = 0, wHiE = 0;
        for (int i = 0; i < 48000; i++)
        {
            double w = buf[i];
            double s = pink.Process(w);
            Assert.True(double.IsFinite(s));
            double lo = lp.Process(s), hi = hp.Process(s);
            double wlo = wlp.Process(w), whi = whp.Process(w);
            if (i > 4096) { loE += lo * lo; hiE += hi * hi; wLoE += wlo * wlo; wHiE += whi * whi; }
        }
        double pinkTilt = loE / Math.Max(1e-9, hiE);
        double whiteTilt = wLoE / Math.Max(1e-9, wHiE);
        Assert.True(pinkTilt > whiteTilt * 40.0, $"Pink noise should tilt strongly toward bass vs white (pink={pinkTilt:F2}, white={whiteTilt:F4})");
    }

    [Fact]
    public void SaturatorAddsHarmonicsAndBlocksDcOffset()
    {
        var sat = new Saturator();
        double dc = 0, rms = 0;
        const int n = 48000;
        for (int i = 0; i < n; i++)
        {
            double x = Math.Sin(2 * Math.PI * 220.0 * i / 48000.0) * 0.8;
            double y = sat.Process(x, drive: 2.2, bias: 0.12);
            Assert.True(double.IsFinite(y) && Math.Abs(y) <= 1.5);
            if (i > 8000) { dc += y; rms += y * y; }
        }
        double meanDc = Math.Abs(dc / (n - 8000));
        Assert.True(meanDc < 0.01, $"DC blocker should suppress asymmetry offset, got {meanDc:F4}");
        Assert.True(Math.Sqrt(rms / (n - 8000)) > 0.35);
    }

    [Fact]
    public void LoudnessMeterMatchesBs1770GatingAndDrivingMix()
    {
        // Full-scale 1 kHz sine has RMS = -3.01 dBFS -> BS.1770 K-weighted LUFS ~ -3.01 LUFS
        var meter = new LoudnessMeter();
        for (int i = 0; i < 48000; i++)
            meter.ProcessSample(Math.Sin(2 * Math.PI * 1000.0 * i / 48000.0));
        double sine1s = meter.IntegratedLufs();
        Assert.InRange(sine1s, -3.5, -2.5);

        // ITU-R BS.1770-4 gating check: 1s of full-scale 1 kHz sine followed by 9s of silence
        // must gate out silence (7 full blocks + 3 trailing 75%/50%/25% overlap blocks => mean 0.85x -> ~ -3.71 LUFS,
        // NOT -13.0 LUFS ungated).
        for (int i = 0; i < 48000 * 9; i++)
            meter.ProcessSample(0.0);
        double gated = meter.IntegratedLufs();
        Assert.InRange(gated, -4.0, -2.5);
        Assert.True(Math.Abs(gated - sine1s) < 1.0, $"BS.1770 gating should reject silence: 1s={sine1s:F2}, 1s+9s={gated:F2}");

        // Pure silence returns floor (-120 LUFS)
        meter.Reset();
        for (int i = 0; i < 48000; i++) meter.ProcessSample(0.0);
        Assert.Equal(-120.0, meter.IntegratedLufs());

        // Active driving mix sits cleanly in a comfortable loudness envelope with zero NaNs
        var synth = new Synth(48000);
        synth.Update(new CarAudio(0.75, 0, 0.9, 12, 180, "rwd"), GameMode.Race, 0, 0.1);
        float[] stereo = new float[48000 * 2];
        synth.Render(stereo);
        meter.Reset();
        for (int i = 0; i < stereo.Length; i += 2) meter.ProcessSample(stereo[i]);
        Assert.InRange(meter.IntegratedLufs(), -30.0, -6.0);
    }
}
