using Racer.Audio.Dsp;

namespace Racer.Audio;

/// <summary>
/// The menu groove (js A.music): 104 bpm, 16th-note steps, bass/arp/hat/snare/kick through a 0.5 gain bus.
/// Steps are scheduled sample-exactly from the synth clock instead of the JS 80 ms timer + 0.25 s lookahead.
/// </summary>
internal sealed class MusicSequencer
{
    const double MusGain = 0.5;
    static readonly int[] Scale = { 0, 3, 5, 7, 10, 12, 15, 17 };
    static readonly int[] Bass = { 0, 0, 7, 0, 5, 5, 3, 3 };
    static readonly int[] Arp = { 0, 2, 4, 2, 5, 4, 2, 4, 1, 2, 4, 6, 5, 4, 2, 1 };

    readonly VoicePool _pool;
    readonly double _stepSamples;
    int _step;
    double _next;

    public bool Running { get; private set; }

    public MusicSequencer(VoicePool pool, int sampleRate)
    {
        _pool = pool;
        _stepSamples = sampleRate * 60.0 / 104 / 4;
    }

    public void Start(long nowSample, int sampleRate)
    {
        if (Running) return;
        Running = true;
        _next = nowSample + 0.1 * sampleRate; // js: musNext = currentTime + 0.1
    }

    public void Stop() { Running = false; }

    /// <summary>Spawn every step whose start falls before <paramref name="untilSample"/>.</summary>
    public void Schedule(long untilSample)
    {
        while (Running && _next < untilSample)
        {
            Step(_step++, (long)Math.Round(_next));
            _next += _stepSamples;
        }
    }

    void Step(int s, long t)
    {
        int bar = (s / 16) % 8;
        double root = 110 * Math.Pow(2, Bass[bar] / 12.0);
        if (s % 4 == 0 || s % 16 == 10) _pool.Tone(t, root / 2, 0.22, Wave.Triangle, 0.22, 0, MusGain);
        if (s % 2 == 0)
            _pool.Tone(t, root * 2 * Math.Pow(2, Scale[Arp[(s / 2) % 16]] / 12.0), 0.14, Wave.Square, 0.035, 0, MusGain);
        if (s % 4 == 2) _pool.Burst(t, 0.04, 0.05, FilterType.Highpass, 7000, 1, 0, MusGain);
        if (s % 8 == 4) _pool.Burst(t, 0.1, 0.09, FilterType.Bandpass, 1800, 1, 0, MusGain);
        if (s % 8 == 0) _pool.Tone(t, 120, 0.12, Wave.Sine, 0.3, 45, MusGain);
    }
}
