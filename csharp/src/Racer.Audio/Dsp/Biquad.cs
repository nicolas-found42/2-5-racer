namespace Racer.Audio.Dsp;

public enum FilterType { Lowpass, Highpass, Bandpass }

/// <summary>
/// Second-order IIR filter with the coefficient formulas of the Web Audio spec (RBJ cookbook).
/// Lowpass/highpass Q is in dB, bandpass Q is linear, exactly like BiquadFilterNode.
/// </summary>
public sealed class Biquad
{
    double _b0 = 1, _b1, _b2, _a1, _a2;
    double _x1, _x2, _y1, _y2;

    public void Reset() { _x1 = _x2 = _y1 = _y2 = 0; }

    public void Set(FilterType type, double frequencyHz, double q, double sampleRate)
    {
        double nf = frequencyHz / (sampleRate * 0.5); // 1 == Nyquist
        double b0, b1, b2, a0, a1, a2;
        switch (type)
        {
            case FilterType.Lowpass:
                if (nf >= 1) { b0 = 1; b1 = b2 = a1 = a2 = 0; a0 = 1; }
                else if (nf <= 0) { b0 = b1 = b2 = a1 = a2 = 0; a0 = 1; }
                else
                {
                    var (s, c) = Math.SinCos(Math.PI * nf);
                    double alpha = s / (2 * Math.Pow(10, q / 20));
                    b0 = (1 - c) / 2; b1 = 1 - c; b2 = b0;
                    a0 = 1 + alpha; a1 = -2 * c; a2 = 1 - alpha;
                }
                break;
            case FilterType.Highpass:
                if (nf >= 1) { b0 = b1 = b2 = a1 = a2 = 0; a0 = 1; }
                else if (nf <= 0) { b0 = 1; b1 = b2 = a1 = a2 = 0; a0 = 1; }
                else
                {
                    var (s, c) = Math.SinCos(Math.PI * nf);
                    double alpha = s / (2 * Math.Pow(10, q / 20));
                    b0 = (1 + c) / 2; b1 = -(1 + c); b2 = b0;
                    a0 = 1 + alpha; a1 = -2 * c; a2 = 1 - alpha;
                }
                break;
            default: // Bandpass, constant 0 dB peak gain
                if (nf <= 0 || nf >= 1) { b0 = b1 = b2 = a1 = a2 = 0; a0 = 1; }
                else if (q <= 0) { b0 = 1; b1 = b2 = a1 = a2 = 0; a0 = 1; }
                else
                {
                    var (s, c) = Math.SinCos(Math.PI * nf);
                    double alpha = s / (2 * q);
                    b0 = alpha; b1 = 0; b2 = -alpha;
                    a0 = 1 + alpha; a1 = -2 * c; a2 = 1 - alpha;
                }
                break;
        }
        double inv = 1 / a0;
        _b0 = b0 * inv; _b1 = b1 * inv; _b2 = b2 * inv; _a1 = a1 * inv; _a2 = a2 * inv;
    }

    public double Process(double x)
    {
        double y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
        if (Math.Abs(y) < 1e-30) y = 0; // keep denormals out of the audio thread
        _x2 = _x1; _x1 = x; _y2 = _y1; _y1 = y;
        return y;
    }
}
