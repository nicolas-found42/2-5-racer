namespace Racer.Audio.Dsp;

/// <summary>
/// ITU-R BS.1770-4 / EBU R128 K-weighted gated integrated loudness (LUFS) meter at 48 kHz.
/// Implements two-stage K-weighting (1681 Hz high-shelf + 38 Hz RLB high-pass), 400 ms blocks
/// with 75% overlap (100 ms hop), -70 LUFS absolute gate, and -10 LU relative gate.
/// </summary>
public sealed class LoudnessMeter
{
    private const int HopSamples = 4800;     // 100 ms @ 48 kHz
    private const int BlockSamples = 19200;  // 400 ms @ 48 kHz (4 hops)
    private static readonly double AbsGateMeanSq = Math.Pow(10.0, (-70.0 + 0.691) / 10.0);

    // ITU-R BS.1770-4 Stage 1 (+4 dB high-shelf @ 1681 Hz) & Stage 2 (RLB high-pass @ 38 Hz) @ 48 kHz
    private double _s1x1, _s1x2, _s1y1, _s1y2;
    private double _s2x1, _s2x2, _s2y1, _s2y2;

    // 4-hop ring buffer for 400 ms / 75% overlap BS.1770-4 gating blocks
    private readonly double[] _hopSq = new double[4];
    private readonly List<double> _blocks = [];
    private int _hopIdx, _hopsFilled, _inHop;
    private double _curHopSq, _totalSq;
    private long _totalCount;

    public double ProcessSample(double x)
    {
        // Stage 1: pre-filter
        double y1 = 1.53512485958697 * x - 2.69169618940638 * _s1x1 + 1.19839281085285 * _s1x2
                  + 1.69065929318241 * _s1y1 - 0.73248077421585 * _s1y2;
        _s1x2 = _s1x1; _s1x1 = x; _s1y2 = _s1y1; _s1y1 = y1;

        // Stage 2: RLB high-pass
        double y2 = y1 - 2.0 * _s2x1 + _s2x2 + 1.99004745483398 * _s2y1 - 0.99007225036621 * _s2y2;
        _s2x2 = _s2x1; _s2x1 = y1; _s2y2 = _s2y1; _s2y1 = y2;

        double sq = y2 * y2;
        _curHopSq += sq;
        _totalSq += sq;
        _totalCount++;

        if (++_inHop == HopSamples)
        {
            _hopSq[_hopIdx] = _curHopSq;
            _hopIdx = (_hopIdx + 1) & 3;
            _curHopSq = 0;
            _inHop = 0;
            if (_hopsFilled < 4) _hopsFilled++;
            if (_hopsFilled == 4)
            {
                double blockMs = (_hopSq[0] + _hopSq[1] + _hopSq[2] + _hopSq[3]) / BlockSamples;
                _blocks.Add(blockMs);
            }
        }
        return y2;
    }

    public void MeasureMono(ReadOnlySpan<float> samples)
    {
        for (int i = 0; i < samples.Length; i++) ProcessSample(samples[i]);
    }

    /// <summary>ITU-R BS.1770-4 gated integrated loudness in LUFS (-70 LUFS absolute gate, -10 LU relative gate).</summary>
    public double IntegratedLufs()
    {
        if (_blocks.Count == 0)
        {
            if (_totalCount == 0) return -120.0;
            double ms = _totalSq / _totalCount;
            return ms <= AbsGateMeanSq ? -120.0 : -0.691 + 10.0 * Math.Log10(ms);
        }

        // Step 1: Absolute gate (-70 LUFS)
        double absSum = 0;
        int absCount = 0;
        for (int i = 0; i < _blocks.Count; i++)
        {
            if (_blocks[i] > AbsGateMeanSq) { absSum += _blocks[i]; absCount++; }
        }
        if (absCount == 0) return -120.0;

        // Step 2: Relative gate (-10 LU below mean of blocks passing absolute gate)
        double relGate = (absSum / absCount) * 0.1; // 10^(-10 / 10) == 0.1
        double relSum = 0;
        int relCount = 0;
        for (int i = 0; i < _blocks.Count; i++)
        {
            if (_blocks[i] > AbsGateMeanSq && _blocks[i] > relGate) { relSum += _blocks[i]; relCount++; }
        }
        if (relCount == 0) return -120.0;
        return -0.691 + 10.0 * Math.Log10(relSum / relCount);
    }

    public void Reset()
    {
        _s1x1 = _s1x2 = _s1y1 = _s1y2 = 0;
        _s2x1 = _s2x2 = _s2y1 = _s2y2 = 0;
        Array.Clear(_hopSq);
        _blocks.Clear();
        _hopIdx = _hopsFilled = _inHop = 0;
        _curHopSq = _totalSq = 0;
        _totalCount = 0;
    }
}
