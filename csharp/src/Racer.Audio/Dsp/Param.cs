namespace Racer.Audio.Dsp;

/// <summary>
/// Emulates an AudioParam driven by setTargetAtTime: v(t) = target + (v0 - target) * exp(-t / tc),
/// evaluated as a per-sample one-pole. A new SetTarget restarts from the current value, like the browser.
/// </summary>
public struct Param
{
    public double Value, Target, K;

    public Param(double value) { Value = Target = value; K = 0; }

    public void SetTarget(double target, double timeConstant, double sampleRate)
    {
        Target = target;
        K = 1 - Math.Exp(-1.0 / (timeConstant * sampleRate));
    }

    public void Set(double value) { Value = Target = value; K = 0; }

    public double Next()
    {
        double d = Target - Value;
        if (d > -1e-12 && d < 1e-12) Value = Target; else Value += d * K;
        return Value;
    }
}
