using static Racer.Core.Mathx;

namespace Racer.Core;

/// <summary>Driver input for one physics step.</summary>
public struct Input
{
    public double Steer, Thr, Brk;
    public bool Hb;
}

/// <summary>Sound, camera and particle hooks the sim calls when something happens. Tests pass null.</summary>
public interface IEffects
{
    void Knock(Run run, int o, Car car);
    void Crash(Car car, double impulse, double x, double y, int modelIndex);
    void Beep(int n);
    void Split();
    void Finish();
}

/// <summary>A drivable car and its simulation state.</summary>
public sealed class Car
{
    public CarSpec Spec = null!;
    public Dynamics Setup = Dynamics.Standard;
    public int PaintIndex;
    public double X, Y, A, Vx, Vy, W, Z, Vz;
    public double Steer, Thr, Brk;
    public bool Hb;
    public double Fi, Slip, Speed, Vf, Vl;
    public double Surf, Water, Edge;
    public bool On = true, Air;
    public double Roll, Pitch, Squash, Rpm, ShiftT, Sink, HitT, Bump, D, Bite, SlideAmt;
    public int Gear = 1;
    // Smoothing between the last two physics steps, so the picture does not stutter against the display rate.
    public double PX, PY, PA, RX, RY, RA, LX, LY;
    public bool Lerp, HasPrev;

    public static Car Make(string carId, int paint)
    {
        var spec = Catalog.ById[carId];
        return new Car { Spec = spec, PaintIndex = paint < spec.Paints.Count ? paint : 0 };
    }
}

public static class Sim
{
    public const double Dt = 1.0 / 120;

    private const double CarCollisionRadius = 6.2;
    private static readonly double[] CarCollisionPoints = [-8, 0, 8];
    private const double CollisionRestitution = 0.22;
    private const double CollisionTangentKeep = 0.86;
    private const double CollisionKnockSpeed = 12;
    private const double CollisionHeavyThreshold = 3.2;
    private const double CollisionCrashImpulse = 25;
    private const double CollisionHitCooldown = 0.25;

    public static double DriveForce(CarSpec spec, Dynamics setup, double speed) =>
        spec.Power * setup.Power * 186 * (1 - .7 * speed / (spec.TopSpeed * setup.Limit));

    /// <summary>Steering moves the nose. Tyre grip brings the velocity around behind it.</summary>
    public static void StepCar(Run run, Car car, Input input, double dt, IEffects? fx)
    {
        double steer = input.Steer, thr = input.Thr, brk = input.Brk;
        bool hb = input.Hb;
        var spec = car.Spec;
        double forward = car.Vx * Math.Cos(car.A) + car.Vy * Math.Sin(car.A);
        double lateral = car.Vy * Math.Cos(car.A) - car.Vx * Math.Sin(car.A);
        double limit = spec.TopSpeed * car.Setup.Limit;
        double speed = Math.Abs(forward);
        car.Thr = thr;
        car.Brk = brk;
        car.Hb = hb;
        car.Steer += (steer - car.Steer) * dt * (steer != 0 ? 11 : 18);
        double yaw = 3.65 * spec.Steer * Math.Min(1, speed / 58) / (1 + Math.Pow(speed / 264, 2));
        car.W += (car.Steer * yaw * (hb ? 1.52 : 1) * Sign(forward) - car.W) * dt * 17;
        car.A += car.W * dt;

        double throttle = thr * DriveForce(spec, car.Setup, speed);
        double brake = brk * (forward > 0 ? 330 : 92);
        double v = forward + (throttle - brake) * dt;
        double drag = (hb ? 180 : thr == 0 && brk == 0 ? 33 : 0) + Math.Abs(car.W) * speed * .055;
        v = Clamp(v - Sign(v) * Math.Min(Math.Abs(v), dt * drag), -76, limit);
        double side = (lateral - forward * car.W * dt) * Math.Exp(-dt * (hb ? 3 : 24 * spec.Grip * car.Setup.Grip));
        double c = Math.Cos(car.A), s = Math.Sin(car.A);
        car.Vx = c * v - s * side;
        car.Vy = s * v + c * side;
        car.X += car.Vx * dt;
        car.Y += car.Vy * dt;
        car.Vf = v;
        car.Vl = side;
        car.Slip = Math.Abs(side);
        car.Speed = Hypot(v, side);
        car.Roll += (-.047 * car.W / car.Setup.Spring - car.Roll) * dt * 10 / car.Setup.Rebound;
        car.Pitch += (.06 * (brk - thr) / car.Setup.Spring - car.Pitch) * dt * 10 / car.Setup.Rebound;
        double ratio = Math.Abs(v) / limit * 4.99;
        int gear = (int)Math.Floor(ratio) + 1;
        car.ShiftT = gear != car.Gear ? .11 : Math.Max(0, car.ShiftT - dt);
        car.Gear = gear;
        car.Rpm += (.24 + .76 * (ratio % 1) - car.Rpm) * dt * 10;
        car.HitT = Math.Max(0, car.HitT - dt);
        CollideCar(run, car, fx);
    }

    public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);

    public static void CollideCar(Run run, Car car, IEffects? fx)
    {
        var w = run.World;
        int gc = w.Gc;
        int gx0 = (int)Math.Floor((car.X - 34 - w.Gx0) / gc), gx1 = (int)Math.Floor((car.X + 34 - w.Gx0) / gc);
        int gy0 = (int)Math.Floor((car.Y - 34 - w.Gy0) / gc), gy1 = (int)Math.Floor((car.Y + 34 - w.Gy0) / gc);
        double ca = Math.Cos(car.A), sa = Math.Sin(car.A);
        const double cr = CarCollisionRadius;
        for (int gy = gy0; gy <= gy1; gy++)
        {
            if (gy < 0 || gy >= w.Ggh) continue;
            for (int gx = gx0; gx <= gx1; gx++)
            {
                if (gx < 0 || gx >= w.Ggw) continue;
                int cell = gy * w.Ggw + gx;
                for (int j = w.GStart[cell]; j < w.GStart[cell + 1]; j++)
                {
                    int o = w.GItems[j], fl = w.Ofl[o];
                    if ((fl & 3) == 0 || (fl & WorldData.ObGone) != 0) continue;
                    double ox = w.Ox[o], oy = w.Oy[o], dx0 = ox - car.X, dy0 = oy - car.Y, rr = (double)w.Or[o] + 16;
                    if (dx0 * dx0 + dy0 * dy0 > rr * rr) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        double px = car.X + ca * CarCollisionPoints[k], py = car.Y + sa * CarCollisionPoints[k];
                        double nx, ny, pen;
                        if ((fl & WorldData.ObCircle) != 0)
                        {
                            double dx = px - ox, dy = py - oy, d = Hypot(dx, dy), r = (double)w.Or[o] + cr;
                            if (d >= r) continue;
                            nx = d > 0.01 ? dx / d : 1; ny = d > 0.01 ? dy / d : 0; pen = r - d;
                        }
                        else
                        {
                            double rot = w.Orot[o], rc = Math.Cos(rot), rs = Math.Sin(rot);
                            double lx = (px - ox) * rc + (py - oy) * rs, ly = -(px - ox) * rs + (py - oy) * rc;
                            double hx = w.Ohx[o], hy = w.Ohy[o];
                            double qx = Clamp(lx, -hx, hx), qy = Clamp(ly, -hy, hy);
                            double ex = lx - qx, ey = ly - qy, d = Hypot(ex, ey);
                            if (d >= cr) continue;
                            if (d < 0.01)
                            { // centre inside: push out the short way
                                double px1 = hx - Math.Abs(lx), py1 = hy - Math.Abs(ly);
                                if (px1 < py1) { ex = Sign(lx) != 0 ? Sign(lx) : 1; ey = 0; pen = px1 + cr; }
                                else { ex = 0; ey = Sign(ly) != 0 ? Sign(ly) : 1; pen = py1 + cr; }
                            }
                            else { ex /= d; ey /= d; pen = cr - d; }
                            nx = ex * rc - ey * rs; ny = ex * rs + ey * rc;
                        }
                        if ((fl & WorldData.ObKnock) != 0 && car.Speed > CollisionKnockSpeed)
                        {
                            w.Ofl[o] |= WorldData.ObGone;
                            bool heavy = w.Or[o] > CollisionHeavyThreshold;
                            car.Vx *= heavy ? 0.9 : 0.97; car.Vy *= heavy ? 0.9 : 0.97;
                            fx?.Knock(run, o, car);
                            break;
                        }
                        car.X += nx * pen; car.Y += ny * pen;
                        double vn = car.Vx * nx + car.Vy * ny;
                        if (vn < 0)
                        {
                            double tx = -ny, ty = nx, vt = car.Vx * tx + car.Vy * ty;
                            const double e = CollisionRestitution;
                            car.Vx = tx * vt * CollisionTangentKeep - nx * vn * e; car.Vy = ty * vt * CollisionTangentKeep - ny * vn * e;
                            double imp = -vn;
                            // glancing blows turn the nose away
                            double cross = ca * ny - sa * nx;
                            double lever = (k - 1) != 0 ? (k - 1) : 0.5;
                            car.W += Clamp(cross * imp * 0.012 * lever, -2.5, 2.5);
                            if (imp > CollisionCrashImpulse && car.HitT <= 0)
                            {
                                car.HitT = CollisionHitCooldown; run.Hits++;
                                fx?.Crash(car, imp, px - nx * cr, py - ny * cr, w.Om[o]);
                            }
                        }
                    }
                }
            }
        }
    }
}
