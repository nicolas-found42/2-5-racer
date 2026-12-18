using Racer.Audio;

namespace Racer.Audio.Tests;

/// <summary>
/// Renders a listening scenario to a 16-bit stereo WAV so a human can audition it. Assertions are numeric only;
/// nothing is ever played. Output dir: $RACER_AUDIO_OUT, else the system temp directory.
/// </summary>
public class ScenarioWavTests
{
    [Fact]
    public void RenderScenario_WritesWavFile()
    {
        const int sr = 48000;
        var s = new Synth(sr);
        const double seconds = 20;
        int frames = (int)(seconds * sr);
        var all = new float[frames * 2];
        var buf = new float[1024];

        void At(double t, double prev, Action act) { if (prev < t && t <= prev + 512.0 / sr) act(); }

        s.Music(true);
        for (int done = 0; done < frames; done += 512)
        {
            double t = (double)done / sr;
            // 0-6 s menu music, then a race: rev up, corner with skid, crowd near the gate, crash, finish jingle
            if (t >= 6)
            {
                double r = Math.Min(1, (t - 6) / 4.0);
                double slip = t > 11 && t < 14 ? 110 : 5;
                double near = t > 15 ? 1 : 0;
                var car = new CarAudio(r, t > 9.0 && t < 9.2 ? 0.1 : 0, t < 13 ? 1 : 0.2, slip, 40 + 220 * r, "awd");
                s.Update(car, GameMode.Race, near, 512.0 / sr);
            }
            At(6, t - 0.01, () => s.Music(false));
            At(0.5, t - 0.01, s.Click); At(1.0, t - 0.01, s.Buy); At(2.0, t - 0.01, s.Back); At(2.5, t - 0.01, s.Deny);
            At(6.0, t - 0.01, () => s.Beep(3)); At(7.0, t - 0.01, () => s.Beep(3)); At(8.0, t - 0.01, () => s.Beep(0));
            At(12, t - 0.01, s.Whoosh); At(14.5, t - 0.01, () => s.Crash(0.8)); At(15.5, t - 0.01, () => s.Thud(0.5));
            At(16, t - 0.01, s.Knock); At(16.5, t - 0.01, s.Splash);
            At(17, t - 0.01, s.Chime); At(17.5, t - 0.01, s.Finish); At(18.5, t - 0.01, () => s.Medal(1));
            if (t > 18.9) s.Silence();
            s.Render(buf);
            int n = Math.Min(512, frames - done);
            Array.Copy(buf, 0, all, done * 2, n * 2);
        }

        string dir = Environment.GetEnvironmentVariable("RACER_AUDIO_OUT") ?? Path.GetTempPath();
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "racer-audio-scenario.wav");
        WavWriter.Write(path, all, 2, sr);

        var info = new FileInfo(path);
        Assert.Equal(44 + (long)all.Length * 2, info.Length);
        Assert.True(all.Max(Math.Abs) is > 0.1f and <= 1f);
        Console.WriteLine("WAV written: " + path);
    }
}
