using Racer.Audio.Dsp;

namespace Racer.Audio;

/// <summary>
/// Procedural sound engine, a pure-DSP port of js/audio.js. Control methods may be called from the game thread,
/// <see cref="Render"/> from the audio callback thread. Commands cross threads through a short critical section
/// over preallocated arrays; Render never allocates.
/// </summary>
public sealed class Synth
{
    const int QueueSize = 256;
    const int Chunk = 256;

    enum Kind { Sfx, Volume, MusicEnabled, Music, Silence }
    struct Cmd { public Kind Kind; public Sfx Sfx; public double A; }

    readonly int _sr;
    readonly object _lock = new();

    // shared between threads, guarded by _lock
    readonly Cmd[] _queue = new Cmd[QueueSize];
    int _queueCount;
    EngineTargets _pending;
    bool _hasPending;

    // control thread only
    double _crowdNear;

    // audio thread only
    readonly Cmd[] _drain = new Cmd[QueueSize];
    readonly NoiseBuffer _noiseBuf;
    readonly VoicePool _pool;
    readonly MusicSequencer _music;
    readonly EngineBed _bed;
    readonly Compressor _comp;
    readonly double[] _mix = new double[Chunk];
    long _clock;
    int _noisePos;
    double _vol = 0.8;
    bool _musicOn = true, _musWanted;

    public Synth(int sampleRate = 48000)
    {
        if (sampleRate < 8000) throw new ArgumentOutOfRangeException(nameof(sampleRate));
        _sr = sampleRate;
        _noiseBuf = new NoiseBuffer(sampleRate);
        _pool = new VoicePool(sampleRate, _noiseBuf.Data);
        _music = new MusicSequencer(_pool, sampleRate);
        _bed = new EngineBed(sampleRate);
        _comp = new Compressor(sampleRate);
    }

    public int SampleRate => _sr;
    /// <summary>Frames rendered so far (the synth's own clock).</summary>
    public long Clock => Interlocked.Read(ref _clock);

    // ---- control surface (game thread) ----
    public void SetVolume(double v) => Enqueue(Kind.Volume, Sfx.Click, v);
    public void SetMusicEnabled(bool on) => Enqueue(Kind.MusicEnabled, Sfx.Click, on ? 1 : 0);
    public void Music(bool wanted) => Enqueue(Kind.Music, Sfx.Click, wanted ? 1 : 0);
    /// <summary>Fades the engine bed out. Also drops any engine update still waiting for the audio thread, so an older update cannot undo it.</summary>
    public void Silence()
    {
        lock (_lock) _hasPending = false;
        Enqueue(Kind.Silence, Sfx.Click, 0);
    }

    public void Click() => Play(Sfx.Click, 0);
    public void Back() => Play(Sfx.Back, 0);
    public void Deny() => Play(Sfx.Deny, 0);
    public void Buy() => Play(Sfx.Buy, 0);
    public void Beep(int n) => Play(Sfx.Beep, n);
    public void Chime() => Play(Sfx.Chime, 0);
    public void Finish() => Play(Sfx.Finish, 0);
    public void Medal(int place) => Play(Sfx.Medal, place);
    public void Thud(double v) => Play(Sfx.Thud, v);
    public void Crash(double v) => Play(Sfx.Crash, v);
    public void Knock() => Play(Sfx.Knock, 0);
    public void Splash() => Play(Sfx.Splash, 0);
    public void Whoosh() => Play(Sfx.Whoosh, 0);

    /// <summary>js Audio2.update. <paramref name="crowdNear01"/> is the caller's 0..1 "near the finish gate" value.</summary>
    public void Update(in CarAudio car, GameMode mode, double crowdNear01, double dt)
    {
        double near = EngineTargets.Clamp(double.IsFinite(crowdNear01) ? crowdNear01 : 0, 0, 1);
        double k = Math.Min(1, Math.Max(0, double.IsFinite(dt) ? dt : 0) * 3);
        _crowdNear += (near - _crowdNear) * k;
        var targets = EngineTargets.From(car, mode, _crowdNear);
        lock (_lock) { _pending = targets; _hasPending = true; }
    }

    void Play(Sfx sfx, double a) => Enqueue(Kind.Sfx, sfx, a);

    void Enqueue(Kind kind, Sfx sfx, double a)
    {
        lock (_lock)
        {
            if (_queueCount == QueueSize) return; // audio thread is stalled; drop rather than grow
            _queue[_queueCount++] = new Cmd { Kind = kind, Sfx = sfx, A = a };
        }
    }

    // ---- audio thread ----

    /// <summary>Fills <paramref name="output"/> with interleaved L,R floats in [-1,1] (mono duplicated).</summary>
    public void Render(Span<float> output)
    {
        int frames = output.Length / 2;
        int drained;
        EngineTargets targets = default;
        bool hasTargets;
        lock (_lock)
        {
            drained = _queueCount;
            if (drained > 0) { Array.Copy(_queue, _drain, drained); _queueCount = 0; }
            hasTargets = _hasPending;
            if (hasTargets) { targets = _pending; _hasPending = false; }
        }
        for (int i = 0; i < drained; i++) Execute(_drain[i]);
        if (hasTargets) _bed.Apply(targets);

        float[] noise = _noiseBuf.Data;
        int done = 0;
        while (done < frames)
        {
            int n = Math.Min(Chunk, frames - done);
            _music.Schedule(_clock + n);
            Array.Clear(_mix, 0, n);
            _pool.Render(_mix, n, _clock);
            for (int i = 0; i < n; i++)
            {
                double nz = noise[_noisePos];
                if (++_noisePos == noise.Length) _noisePos = 0;
                double x = (_mix[i] + _bed.Next(nz)) * _vol;
                float y = (float)SoftLimit(_comp.Process(x));
                int o = (done + i) * 2;
                output[o] = y; output[o + 1] = y;
            }
            done += n;
            Interlocked.Add(ref _clock, n);
        }
        if ((output.Length & 1) != 0) output[^1] = 0;
    }

    void Execute(in Cmd c)
    {
        switch (c.Kind)
        {
            case Kind.Sfx: Sounds.Trigger(c.Sfx, c.A, _pool, _clock, _sr); break;
            case Kind.Volume: if (double.IsFinite(c.A)) _vol = Math.Max(0, c.A); break;
            case Kind.MusicEnabled: _musicOn = c.A != 0; SyncMusic(); break;
            case Kind.Music: _musWanted = c.A != 0; SyncMusic(); break;
            case Kind.Silence: _bed.Silence(); break;
        }
    }

    void SyncMusic()
    {
        if (_musWanted && _musicOn) _music.Start(_clock, _sr); else _music.Stop();
    }

    /// <summary>Safety net after the compressor: identity below 0.9, asymptotically approaches 1 above; NaN becomes 0.</summary>
    static double SoftLimit(double y)
    {
        if (double.IsNaN(y)) return 0;
        double a = Math.Abs(y);
        if (a <= 0.9) return y;
        double r = 0.9 + 0.1 * Math.Tanh((a - 0.9) / 0.1);
        return y < 0 ? -r : r;
    }
}
