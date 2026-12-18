namespace Racer.Audio.Dsp;

/// <summary>
/// Approximation of Web Audio's DynamicsCompressorNode (mono). The static curve (soft knee, ratio slope,
/// perceptual makeup gain) follows Chromium's DynamicsCompressorKernel; the detector is simplified to a
/// log-domain gain smoother (attack/release time constants) with a pre-delay lookahead.
/// It does NOT reproduce Chromium's adaptive multi-zone release curve.
/// </summary>
public sealed class Compressor
{
    readonly double _linearThreshold, _kneeThreshold, _kneeThresholdDb, _ykneeThresholdDb, _slope, _k, _makeup;
    readonly double _attackCoef, _releaseCoef;
    readonly double[] _delay;
    int _pos;
    double _gainDb; // current gain reduction in dB (<= 0)

    public double MakeupGain => _makeup;

    public Compressor(int sampleRate, double thresholdDb = -14, double ratio = 5, double kneeDb = 30,
        double attackSeconds = 0.003, double releaseSeconds = 0.25, double predelaySeconds = 0.006)
    {
        _linearThreshold = DbToLinear(thresholdDb);
        _slope = 1.0 / ratio;
        _k = KAtSlope(_slope, thresholdDb, kneeDb);
        _kneeThreshold = DbToLinear(thresholdDb + kneeDb);
        _kneeThresholdDb = LinearToDb(_kneeThreshold);
        _ykneeThresholdDb = LinearToDb(KneeCurve(_kneeThreshold, _k));
        double fullRangeGain = Saturate(1.0, _k);
        _makeup = Math.Pow(1.0 / fullRangeGain, 0.6); // Chromium's empirical makeup tweak
        _attackCoef = 1 - Math.Exp(-1.0 / (attackSeconds * sampleRate));
        _releaseCoef = 1 - Math.Exp(-1.0 / (releaseSeconds * sampleRate));
        _delay = new double[Math.Max(1, (int)Math.Round(predelaySeconds * sampleRate))];
    }

    public double Process(double x)
    {
        double a = Math.Abs(x);
        double desiredDb = 0;
        if (a > _linearThreshold)
        {
            double shaped = Saturate(a, _k);
            desiredDb = 20 * Math.Log10(shaped / a);
        }
        double coef = desiredDb < _gainDb ? _attackCoef : _releaseCoef;
        _gainDb += (desiredDb - _gainDb) * coef;
        if (_gainDb > -1e-9) _gainDb = 0;

        double delayed = _delay[_pos];
        _delay[_pos] = x;
        if (++_pos == _delay.Length) _pos = 0;
        return delayed * Math.Pow(10, _gainDb / 20) * _makeup;
    }

    double KneeCurve(double x, double k) =>
        x < _linearThreshold ? x : _linearThreshold + (1 - Math.Exp(-k * (x - _linearThreshold))) / k;

    double Saturate(double x, double k)
    {
        if (x < _kneeThreshold) return KneeCurve(x, k);
        double xDb = LinearToDb(x);
        return DbToLinear(_ykneeThresholdDb + _slope * (xDb - _kneeThresholdDb));
    }

    double SlopeAt(double x, double k)
    {
        if (x < _linearThreshold) return 1;
        double x2 = x * 1.001;
        double xDb = LinearToDb(x), x2Db = LinearToDb(x2);
        double yDb = LinearToDb(KneeCurve(x, k)), y2Db = LinearToDb(KneeCurve(x2, k));
        return (y2Db - yDb) / (x2Db - xDb);
    }

    double KAtSlope(double desiredSlope, double thresholdDb, double kneeDb)
    {
        double x = DbToLinear(thresholdDb + kneeDb);
        double minK = 0.1, maxK = 10000, k = 5;
        for (int i = 0; i < 15; i++)
        {
            if (SlopeAt(x, k) < desiredSlope) maxK = k; else minK = k;
            k = Math.Sqrt(minK * maxK);
        }
        return k;
    }

    static double DbToLinear(double db) => Math.Pow(10, db / 20);
    static double LinearToDb(double x) => 20 * Math.Log10(x);
}
