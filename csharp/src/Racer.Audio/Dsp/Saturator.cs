namespace Racer.Audio.Dsp;

/// <summary>
/// Normalized asymmetric tanh harmonic saturator with first-order DC blocker adapted from
/// storytold/soundcraft (crates/dsp/src/plugins/harmonic.rs, MIT). Adds warm even/odd exhaust
/// harmonics to the engine oscillator bus with zero heap allocations.
/// </summary>
public struct Saturator
{
    double _dcX1, _dcY1;

    /// <summary>Process one sample with drive >= 1.0 and small bias (e.g. 0.08) for asymmetric warmth.</summary>
    public double Process(double x, double drive = 1.6, double bias = 0.08)
    {
        if (drive <= 1.001) return x;
        double norm = Math.Tanh(drive);
        double shaped = (Math.Tanh(x * drive + bias) - Math.Tanh(bias)) / Math.Max(1e-6, norm);
        // First-order DC blocker (R = 0.995) removes asymmetry offset cleanly
        double y = shaped - _dcX1 + 0.995 * _dcY1;
        _dcX1 = shaped;
        _dcY1 = y;
        return y;
    }

    public void Reset() => _dcX1 = _dcY1 = 0;
}
