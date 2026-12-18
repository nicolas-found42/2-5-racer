using Racer.Audio.Dsp;

namespace Racer.Audio;

/// <summary>
/// One scheduled one-shot: either an oscillator tone (js tone()) or a filtered noise burst (js burst()),
/// with the same exponential envelopes. Starts at an absolute sample index of the synth clock.
/// </summary>
internal sealed class Voice
{
    const double Floor = 0.0001;
    readonly int _sr;
    readonly float[] _noise;
    readonly Biquad _filter = new();

    public bool Active;
    long _start, _n, _attackN, _rampN, _stopN;
    bool _isNoise;
    Wave _wave;
    double _phase, _freq, _freqMul, _gain, _r1, _r2, _bus, _q;
    FilterType _ftype;
    int _noisePos;

    public Voice(int sampleRate, float[] noise) { _sr = sampleRate; _noise = noise; }

    /// <summary>js tone(f, t0, dur, type, g, f2, dest): f2 &lt;= 0 means "no ramp".</summary>
    public void StartTone(long start, double f, double dur, Wave wave, double g, double f2, double bus)
    {
        g = Math.Max(g, Floor);
        _isNoise = false; _wave = wave; _start = start; _n = 0; _phase = 0; _bus = bus;
        _attackN = Math.Max(1, (long)Math.Round(0.008 * _sr));
        _rampN = Math.Max(_attackN + 1, (long)Math.Round(dur * _sr));
        _stopN = Math.Max(_rampN, (long)Math.Round((dur + 0.02) * _sr));
        _gain = Floor;
        _r1 = Math.Pow(g / Floor, 1.0 / _attackN);
        _r2 = Math.Pow(Floor / g, 1.0 / (_rampN - _attackN));
        _freq = f;
        _freqMul = f2 > 0 ? Math.Pow(f2 / f, 1.0 / _rampN) : 1;
        Active = true;
    }

    /// <summary>js burst(t0, dur, g, type, f, q, f2, dest): looped noise from <paramref name="noiseOffset"/>.</summary>
    public void StartBurst(long start, double dur, double g, FilterType type, double f, double q, double f2,
        double bus, int noiseOffset)
    {
        g = Math.Max(g, Floor);
        _isNoise = true; _start = start; _n = 0; _bus = bus; _ftype = type; _q = q;
        _rampN = Math.Max(1, (long)Math.Round(dur * _sr));
        _stopN = Math.Max(_rampN, (long)Math.Round((dur + 0.02) * _sr));
        _gain = g;
        _r1 = Math.Pow(Floor / g, 1.0 / _rampN);
        _freq = f;
        _freqMul = f2 > 0 ? Math.Pow(f2 / f, 1.0 / _rampN) : 1;
        _noisePos = noiseOffset % _noise.Length;
        _filter.Reset();
        _filter.Set(type, f, q, _sr);
        Active = true;
    }

    /// <summary>Adds this voice into <paramref name="mix"/>[0..count) for the block starting at <paramref name="blockStart"/>.</summary>
    public void Render(double[] mix, int count, long blockStart)
    {
        long first = _start - blockStart; // index in this block where the voice begins (may be negative or beyond)
        if (first >= count) return;
        int i = first > 0 ? (int)first : 0;
        for (; i < count; i++)
        {
            if (_n >= _stopN) { Active = false; return; }
            double s;
            if (_isNoise)
            {
                if (_freqMul != 1 && _n < _rampN)
                {
                    if ((_n & 7) == 0) _filter.Set(_ftype, _freq, _q, _sr);
                    _freq *= _freqMul;
                }
                s = _filter.Process(_noise[_noisePos]);
                if (++_noisePos == _noise.Length) _noisePos = 0;
                mix[i] += s * _gain * _bus;
                _gain = _n < _rampN ? _gain * _r1 : Floor;
            }
            else
            {
                s = Oscillator.Next(_wave, ref _phase, _freq, _sr);
                mix[i] += s * _gain * _bus;
                if (_n < _rampN) _freq *= _freqMul;
                _gain = _n < _attackN ? _gain * _r1 : _n < _rampN ? _gain * _r2 : Floor;
            }
            _n++;
        }
        if (_n >= _stopN) Active = false;
    }
}
