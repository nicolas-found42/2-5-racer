namespace Racer.Core;

/// <summary>
/// Analytical closed-form damped harmonic oscillator for chase-camera yaw tracking.
/// Unconditionally stable and frame-rate independent across any timestep dt (30/60/120/144 Hz).
/// </summary>
public readonly record struct CraftSpring(double Omega, double Zeta)
{
    /// <summary>Critically damped spring (Zeta = 1.0) with natural frequency omega (rad/s).</summary>
    public static CraftSpring Critical(double omega) => new(Math.Max(0.1, omega), 1.0);

    /// <summary>Advance (x, v) toward target over dt seconds using the closed-form solution.</summary>
    public void Step(ref double x, ref double v, double target, double dt)
    {
        if (dt <= 0) return;
        double d0 = x - target;
        double w = Omega;
        double z = Zeta;

        if (Math.Abs(z - 1.0) < 1e-4)
        {
            // Critically damped: x(t) = target + (d0 + (v0 + w*d0)*t) * exp(-w*t)
            double e = Math.Exp(-w * dt);
            double c2 = v + w * d0;
            double d1 = (d0 + c2 * dt) * e;
            double v1 = (c2 - w * (d0 + c2 * dt)) * e;
            x = target + d1;
            v = v1;
        }
        else if (z < 1.0)
        {
            // Underdamped
            double wd = w * Math.Sqrt(1.0 - z * z);
            double e = Math.Exp(-z * w * dt);
            double cos = Math.Cos(wd * dt), sin = Math.Sin(wd * dt);
            double a = d0;
            double b = (v + z * w * d0) / wd;
            double d1 = e * (a * cos + b * sin);
            double v1 = e * ((b * wd - a * z * w) * cos - (a * wd + b * z * w) * sin);
            x = target + d1;
            v = v1;
        }
        else
        {
            // Overdamped
            double r = w * Math.Sqrt(z * z - 1.0);
            double r1 = -z * w + r;
            double r2 = -z * w - r;
            double c2 = (v - r1 * d0) / (r2 - r1);
            double c1 = d0 - c2;
            double e1 = Math.Exp(r1 * dt), e2 = Math.Exp(r2 * dt);
            x = target + c1 * e1 + c2 * e2;
            v = c1 * r1 * e1 + c2 * r2 * e2;
        }
    }

    /// <summary>Advance a circular angle (rad) toward target angle with shortest-arc wrap.</summary>
    public void StepAngle(ref double angle, ref double angVel, double targetAngle, double dt)
    {
        double err = Mathx.AngDiff(targetAngle, angle);
        double x = -err;
        Step(ref x, ref angVel, 0.0, dt);
        angle = targetAngle + x;
    }
}
