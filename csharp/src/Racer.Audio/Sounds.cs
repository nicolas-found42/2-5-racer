using Racer.Audio.Dsp;

namespace Racer.Audio;

internal enum Sfx { Click, Back, Deny, Buy, Beep, Chime, Finish, Medal, Thud, Crash, Knock, Splash, Whoosh }

/// <summary>The one-shot sound recipes, transcribed line by line from js/audio.js (A.click ... A.whoosh).</summary>
internal static class Sounds
{
    public static void Trigger(Sfx sfx, double a, VoicePool p, long t0, int sr)
    {
        switch (sfx)
        {
            case Sfx.Click: p.Tone(t0, 660, 0.05, Wave.Square, 0.06, 880); break;
            case Sfx.Back: p.Tone(t0, 520, 0.06, Wave.Square, 0.05, 360); break;
            case Sfx.Deny:
                p.Tone(t0, 160, 0.12, Wave.Sawtooth, 0.08);
                p.Tone(t0 + At(0.1, sr), 120, 0.14, Wave.Sawtooth, 0.08);
                break;
            case Sfx.Buy:
                for (int i = 0; i < BuyNotes.Length; i++)
                    p.Tone(t0 + At(i * 0.07, sr), BuyNotes[i], 0.16, Wave.Square, 0.07);
                break;
            case Sfx.Beep:
                if (a == 0) p.Tone(t0, 880, 0.5, Wave.Square, 0.12); else p.Tone(t0, 440, 0.16, Wave.Square, 0.12);
                break;
            case Sfx.Chime:
                p.Tone(t0, 784, 0.12, Wave.Triangle, 0.16);
                p.Tone(t0 + At(0.09, sr), 1175, 0.22, Wave.Triangle, 0.16);
                break;
            case Sfx.Finish:
                for (int i = 0; i < FinishNotes.Length; i++)
                    p.Tone(t0 + At(i * 0.09, sr), FinishNotes[i], 0.3, Wave.Triangle, 0.14);
                break;
            case Sfx.Medal:
            {
                int m = (int)a;
                double b = m == 1 ? 392 : m == 2 ? 440 : m == 3 ? 523 : 392; // js: [392,440,523][m-1] || 392
                for (int i = 0; i < MedalMults.Length; i++)
                    p.Tone(t0 + At(i * 0.08, sr), b * MedalMults[i], 0.35, Wave.Square, 0.06);
                break;
            }
            case Sfx.Thud:
                p.Tone(t0, 110, 0.2, Wave.Sine, 0.35 * a + 0.08, 40);
                p.Burst(t0, 0.14, 0.2 * a + 0.04, FilterType.Lowpass, 700, 1, 200);
                break;
            case Sfx.Crash:
                p.Burst(t0, 0.3, 0.35 * a + 0.1, FilterType.Lowpass, 2400, 1, 300);
                p.Tone(t0, 80, 0.22, Wave.Sine, 0.4 * a + 0.1, 36);
                p.Tone(t0, 310, 0.07, Wave.Square, 0.07, 120);
                break;
            case Sfx.Knock:
                p.Burst(t0, 0.09, 0.2, FilterType.Bandpass, 1500, 2, 600);
                p.Tone(t0, 240, 0.06, Wave.Square, 0.06, 110);
                break;
            case Sfx.Splash: p.Burst(t0, 0.5, 0.3, FilterType.Bandpass, 2600, 0.7, 700); break;
            case Sfx.Whoosh: p.Burst(t0, 0.35, 0.1, FilterType.Bandpass, 500, 1.5, 1600); break;
        }
    }

    static readonly double[] BuyNotes = { 523, 659, 784, 1047 };
    static readonly double[] FinishNotes = { 523, 659, 784, 1047, 1319 };
    static readonly double[] MedalMults = { 1, 1.25, 1.5, 2, 2.5, 3 };

    static long At(double seconds, int sr) => (long)Math.Round(seconds * sr);
}
