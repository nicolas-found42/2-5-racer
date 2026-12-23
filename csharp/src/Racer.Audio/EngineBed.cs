using Racer.Audio.Dsp;

namespace Racer.Audio;

/// <summary>
/// The continuous voices: engine (saw + square + saw -> lowpass Q 2.5 -> gain), tyre skid, road roll,
/// ambience and crowd (noise through filters), all driven by setTargetAtTime-style parameters.
/// All continuous noise sources read the same shared noise position, as the JS buffer sources all start together.
/// </summary>
internal sealed class EngineBed
{
    readonly int _sr;
    readonly double _lfoStep;
    Param _f1 = new(440), _f2 = new(440), _f3 = new(440); // oscillators default to 440 Hz
    double _p1, _p2, _p3, _lfoPhase;
    readonly Biquad _eng = new(), _skid = new(), _roll = new(), _amb = new(), _crowd = new();
    PinkNoise _pink;
    Saturator _sat;
    Param _engFreq = new(500), _engGain = new(0);
    Param _skidFreq = new(1000), _skidGain = new(0);
    double _skidQ = 5;
    Param _rollFreq = new(500), _rollGain = new(0);
    Param _ambFreq = new(2500), _ambGain = new(0);
    bool _ambLowpass;
    Param _crowdGain = new(0);
    int _tick;

    public EngineBed(int sampleRate)
    {
        _sr = sampleRate;
        _lfoStep = 7.0 / sampleRate;
        UpdateCoefficients();
    }

    /// <summary>js Audio2.update: sets the param targets with their time constants.</summary>
    public void Apply(in EngineTargets t)
    {
        _f1.SetTarget(t.Freq, 0.03, _sr);
        _f2.SetTarget(t.Freq * 0.5, 0.03, _sr);
        _f3.SetTarget(t.Freq * 1.505, 0.03, _sr);
        _engFreq.SetTarget(t.EngFilt, 0.05, _sr);
        _engGain.SetTarget(t.EngGain, 0.05, _sr);
        _skidQ = 7; // js: skidFilt.Q.value = 7 (set directly)
        _skidFreq.SetTarget(t.SkidFreq, 0.05, _sr);
        _skidGain.SetTarget(t.SkidGain, 0.04, _sr);
        _rollFreq.SetTarget(380, 0.1, _sr);
        _rollGain.SetTarget(t.RollGain, 0.08, _sr);
        _ambFreq.Set(500); _ambLowpass = true; // js: ambFilt.frequency.value = 500; type = 'lowpass'
        _ambGain.SetTarget(t.AmbGain, 0.3, _sr);
        _crowdGain.SetTarget(t.CrowdGain, 0.1, _sr);
    }

    /// <summary>js Audio2.silence: fade the five bed gains to 0 (tc 0.05).</summary>
    public void Silence()
    {
        _engGain.SetTarget(0, 0.05, _sr);
        _skidGain.SetTarget(0, 0.05, _sr);
        _rollGain.SetTarget(0, 0.05, _sr);
        _ambGain.SetTarget(0, 0.05, _sr);
        _crowdGain.SetTarget(0, 0.05, _sr);
    }

    public double Next(double noise)
    {
        if ((_tick++ & 7) == 0) UpdateCoefficients();

        double e = Oscillator.Next(Wave.Sawtooth, ref _p1, _f1.Next(), _sr) * 0.5
                 + Oscillator.Next(Wave.Square, ref _p2, _f2.Next(), _sr) * 0.35
                 + Oscillator.Next(Wave.Sawtooth, ref _p3, _f3.Next(), _sr) * 0.3;
        double engG = _engGain.Next();
        double shaped = e * 0.80 + _sat.Process(e, 1.45 + engG * 1.1, 0.025) * 0.20;
        double sum = _eng.Process(shaped) * engG;
        sum += _skid.Process(noise) * _skidGain.Next();
        sum += _roll.Process(_pink.Process(noise)) * _rollGain.Next();
        sum += _amb.Process(noise) * _ambGain.Next();
        sum += _crowd.Process(noise) * _crowdGain.Next();

        _engFreq.Next(); _skidFreq.Next(); _rollFreq.Next(); _ambFreq.Next();
        _lfoPhase += _lfoStep; if (_lfoPhase >= 1) _lfoPhase -= 1;
        return sum;
    }

    void UpdateCoefficients()
    {
        _eng.Set(FilterType.Lowpass, _engFreq.Value, 2.5, _sr);
        _skid.Set(FilterType.Bandpass, _skidFreq.Value, _skidQ, _sr);
        _roll.Set(FilterType.Lowpass, _rollFreq.Value, 1, _sr); // BiquadFilter default Q = 1 (dB for lowpass)
        if (_ambLowpass) _amb.Set(FilterType.Lowpass, _ambFreq.Value, 1, _sr);
        else _amb.Set(FilterType.Highpass, _ambFreq.Value, 1, _sr);
        // crowd: bandpass 1100 Hz, Q 0.8, with a 7 Hz LFO of depth 300 Hz added to its frequency
        _crowd.Set(FilterType.Bandpass, 1100 + 300 * Math.Sin(2 * Math.PI * _lfoPhase), 0.8, _sr);
    }
}
