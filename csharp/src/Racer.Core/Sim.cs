using static Racer.Core.Mathx;

namespace Racer.Core;

/// <summary>Driver input for one physics step.</summary>
public struct Input
{
    public double Steer, Thr, Brk;
    public bool Hb, Nitro;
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
    public bool Hb, NitroOn;
    public double Fi, Slip, Speed, Vf, Vl;
    public double Surf, Water, Edge;
    public bool On = true, Air;
    public double Roll, Pitch, Squash, Rpm, ShiftT, Sink, HitT, Bump, D, Bite, SlideAmt;
    public double Nitro = 1.0, NitroT, DriftAngle, BrakeGlow, GroundZ, SlopePitch, SlopeRoll;
    public int Gear = 1;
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
    private const double CollisionKnockSpeed = 12;
    private const double CollisionHeavyThreshold = 3.2;
    private const double CollisionCrashImpulse = 25;
    private const double CollisionHitCooldown = 0.25;

    /// <summary>MC3-derived drive acceleration in world units per second squared.</summary>
    public static double DriveForce(CarSpec spec, Dynamics setup, double speed) =>
        DriveForce(spec, setup, speed, false);

    public static double DriveForce(CarSpec spec, Dynamics setup, double speed, bool nitro)
    {
        var mc = Mc3Handling.For(spec);
        double limit = Mc3Handling.TopSpeedUnits(spec, setup) * (nitro ? 1.15 : 1.0);
        double hp = mc.EffectiveHp(setup) + (nitro ? mc.EffectiveBoostHp(setup) * 2.1 : 0);
        // Authentic power-to-weight scaling (heavier 3200kg SUVs launch slower than nimble tuners/exotics!)
        double p2w = hp / Math.Max(350, mc.MassKg);
        double massPenalty = Clamp(Math.Pow(1450.0 / Math.Max(450, mc.MassKg), 0.18), 0.78, 1.18);
        double baseAccel = (18 + 50 * Math.Pow(p2w / 0.50, 0.78)) * massPenalty * (mc.Drive == Mc3Drive.Awd ? 1.05 : 1.0) * (nitro ? 1.28 : 1.0);
        double frac = Clamp(speed / Math.Max(1, limit), 0, 1.05);
        double curve = 1.24 - 0.84 * Math.Pow(Math.Min(1.0, frac), 0.80);
        // Drag-compensated governor taper: exact equilibrium DriveForce(limit) == aeroDrag(limit) across all drag profiles!
        double aeroAtLimit = mc.Drag * 0.000042 * limit * limit;
        double raw = Math.Max(aeroAtLimit + 18.0, baseAccel * curve);
        if (frac <= 0.94) return raw;
        if (frac <= 1.0)
        {
            double t = (frac - 0.94) / 0.06;
            return raw + (aeroAtLimit - raw) * t;
        }
        return aeroAtLimit * Clamp((1.015 - frac) / 0.015, 0, 1);
    }

    /// <summary>
    /// Midnight Club 3 data-driven arcade-sim physics consuming all extracted vehCarSim, corrected
    /// vehInput (+0x0C), and physicslib surface parameters.
    /// </summary>
    public static void StepCar(Run run, Car car, Input input, double dt, IEffects? fx)
    {
        double steer = input.Steer, thr = input.Thr, brk = input.Brk;
        bool hb = input.Hb;
        var spec = car.Spec;
        var mc = Mc3Handling.For(spec);

        double c0 = Math.Cos(car.A), s0 = Math.Sin(car.A);
        double forward = car.Vx * c0 + car.Vy * s0;
        double lateral = car.Vy * c0 - car.Vx * s0;
        double speed = Math.Abs(forward);

        // Nitrous boost using extracted MC3 BoostDuration & BoostHP
        bool wantNitro = input.Nitro && thr > 0.1 && forward > 25 && !hb && brk < 0.2;
        if (wantNitro && (car.NitroOn ? car.Nitro > 0.01 : car.Nitro > 0.18))
        {
            car.NitroOn = true;
            car.Nitro = Math.Max(0, car.Nitro - dt / Math.Max(0.9, mc.EffectiveBoostDuration(car.Setup)));
            car.NitroT = Math.Min(1, car.NitroT + dt * 7);
        }
        else
        {
            car.NitroOn = false;
            car.NitroT = Math.Max(0, car.NitroT - dt * 5);
            double gain = speed > 140 ? 0.045 + 0.14 * Clamp(car.SlideAmt, 0, 1) : 0.025;
            car.Nitro = Math.Min(1.0, car.Nitro + dt * gain);
        }

        car.Thr = thr;
        car.Brk = brk;
        car.Hb = hb;
        double targetBrakeGlow = brk > 0.1 || hb ? 1.0 : 0.0;
        car.BrakeGlow += (targetBrakeGlow - car.BrakeGlow) * Math.Min(1, dt * (targetBrakeGlow > car.BrakeGlow ? 28 : 12));

        // Surface friction & drag from MC3 physicslib/*.physicst + San Diego terrain slope
        double surfFric = Mc3Handling.RoadFriction;
        double surfDrag = 0;
        if (run.World.SanDiego is { } sd)
        {
            var sf = sd.SurfaceAt(car.X, car.Y);
            if (sf == SanDiegoSurface.Park) { surfFric = Mc3Handling.GrassFriction; surfDrag = 14; }
            else if (sf == SanDiegoSurface.Water)
            {
                surfFric = 0.72;
                surfDrag = 60 + Mc3Handling.WaterDrag * speed * 120;
            }
            car.GroundZ = sd.HeightAt(car.X, car.Y);
            double hF = sd.HeightAt(car.X + c0 * 16, car.Y + s0 * 16);
            double hR = sd.HeightAt(car.X - s0 * 10, car.Y + c0 * 10);
            car.SlopePitch = Clamp((hF - car.GroundZ) / 16.0, -0.22, 0.22);
            car.SlopeRoll = Clamp((hR - car.GroundZ) / 10.0, -0.18, 0.18);
        }

        // Steering input response driven directly by extracted vehInput (+0x0C InputSteer, +0x10 InputDrift) & SteerScalar!
        double inSteer = mc.InputSteer > 0.05 ? mc.InputSteer : 0.45;
        double inDrift = mc.InputDrift > 0.05 ? mc.InputDrift : 0.50;
        // Lower InputSteer = quicker sports-car turn-in (McLaren 0.39, 350Z 0.41 vs Escalade 0.67, H2 0.80)
        double steerInRate = steer != 0
            ? Clamp((14.5 * (0.45 / inSteer)) * (mc.SteerScalar / 0.70), 7.0, 22.0)
            : Clamp(21.0 * (0.48 / inDrift), 12.0, 28.0);
        car.Steer += (steer - car.Steer) * Math.Min(1, dt * steerInRate);

        double normalLimit = Mc3Handling.TopSpeedUnits(spec, car.Setup);
        double nitroLimit = normalLimit * 1.15;
        double activeLimit = car.NitroOn ? nitroLimit : normalLimit;
        double reverseLimit = mc.ReverseMph * Mc3Handling.MphToUnitsPerSec;
        double speedMps = speed / Mc3Handling.UnitsPerMeter;

        // MC3 steering authority: TurnConst + MaxSteerRad + SteerScalar, smoothly attenuated at high speed
        double turnFactor = Clamp(0.84 + 0.34 * mc.TurnConst, 0.88, 1.32) * (mc.MaxSteerRad / 0.50) * (mc.SteerScalar / 0.70);
        double lowRamp = Clamp(speedMps / 7.5, 0, 1);
        double hiAtten = 1.0 / (1.0 + Math.Pow(speedMps / 44.0, 1.65));
        double maxYaw = 3.05 * turnFactor * lowRamp * hiAtten;

        // Weight transfer using authentic MC3 CG height, wheelbase & Front/Rear brake balance
        double cgRatio = mc.CgHeightM / Math.Max(1.8, mc.WheelbaseM);
        double brakeBias = mc.FrontBrakeCoef / Math.Max(0.15, mc.FrontBrakeCoef + mc.RearBrakeCoef);
        double longTransfer = Clamp((brk * (0.85 + brakeBias) - thr * 0.65) * cgRatio * 1.35, -0.28, 0.38);
        double trailBrakeBite = 1.0 + Math.Max(0, longTransfer) * 0.42;

        // Drivetrain yaw bias: RWD oversteers on throttle; FWD stays planted; AWD carves cleanly
        double driveYaw = mc.Drive switch
        {
            Mc3Drive.Rwd => 1.0 + thr * 0.16 * Clamp(speedMps / 18.0, 0, 1),
            Mc3Drive.Fwd => 0.94 - thr * 0.08 * Clamp(speedMps / 24.0, 0, 1),
            _ => 1.04,
        };
        double hbYawMult = hb ? Clamp(1.38 + (0.85 - mc.HbRearCoef) * 0.50 + (inDrift - 0.45) * 0.35, 1.28, 1.85) : 1.0;

        // Slip angle & STABLE self-aligning recovery torque (+slipAng opposes excess yaw so neutral steering straightens!)
        double slipAng = speed > 18 ? Math.Atan2(lateral, Math.Max(18, Math.Abs(forward))) : 0;
        car.DriftAngle = slipAng;
        double yawDampEff = 0.55 * mc.YawDamp + 0.25 * mc.AngCDamp + 0.20 * mc.YawDamp2;
        double yawSettle = Clamp(8.5 + 5.0 * yawDampEff, 9.5, 21.0);
        double targetW = car.Steer * maxYaw * trailBrakeBite * driveYaw * hbYawMult * (forward >= -1 ? 1 : -1);
        double selfAlign = +slipAng * (hb ? 0.45 : 1.35) * Clamp(yawDampEff / 1.5, 0.65, 1.5);
        car.W += (targetW + selfAlign - car.W) * Math.Min(1, dt * yawSettle);
        car.A += car.W * dt;

        // Longitudinal acceleration, MC3 braking, hill grade, aero drag & smooth post-nitrous bleed
        double throttleAccel = thr * DriveForce(spec, car.Setup, speed, car.NitroOn);
        double brakeAccel = brk * (forward > 4 ? mc.EffectiveBrakeDecel(car.Setup) * Mc3Handling.UnitsPerMeter * 1.15 : 88.0);
        double gradeAccel = -73.6 * Math.Sin(car.SlopePitch) * 0.35; // gentle realistic San Diego hill pull
        double v = forward + (throttleAccel - brakeAccel + gradeAccel) * dt;
        double aeroDrag = mc.Drag * 0.000042 * speed * speed;
        double coastDrag = (hb ? 130 : thr < 0.05 && brk < 0.05 ? 20 * (0.7 + mc.Drag) : 0) + surfDrag;
        double cornerScrub = Math.Abs(slipAng) * speed * (hb ? 0.34 : 0.14);
        double overSpeedBleed = !car.NitroOn && v > normalLimit ? (v - normalLimit) * 2.2 : 0;
        double totalDrag = aeroDrag + coastDrag + cornerScrub + overSpeedBleed;
        v = Clamp(v - Sign(v) * Math.Min(Math.Abs(v), dt * totalDrag), -reverseLimit, nitroLimit);
        if (car.NitroOn && v > activeLimit) v = activeLimit;

        // Lateral tire grip: FrictionMult + SlideFriction (active during drift/handbrake!) + Downforce + weight transfer
        double downforceGrip = 1.0 + 0.16 * mc.Downforce * Clamp(speedMps / 55.0, 0, 1);
        double baseGrip = 14.5 * (mc.FrictionMult / 0.85) * car.Setup.Grip * surfFric * downforceGrip;
        double slideScale = Clamp(mc.SlideFriction / 0.50, 0.65, 1.35);
        double slideFactor = Clamp(Math.Abs(slipAng) / 0.32, 0, 1);
        double activeGrip = baseGrip * (1.0 - slideFactor * (1.0 - 0.62 * slideScale));
        double driftDecay = hb
            ? Clamp((2.0 + mc.HbRearCoef * 2.0) * slideScale * (0.50 / inDrift), 1.9, 4.4)
            : activeGrip * (1.0 - Math.Max(0, longTransfer) * 0.30) * (mc.Drive == Mc3Drive.Rwd && thr > 0.7 && Math.Abs(car.Steer) > 0.65 ? 0.80 : 1.0);
        double side = (lateral - forward * car.W * dt) * Math.Exp(-dt * driftDecay);

        double c = Math.Cos(car.A), s = Math.Sin(car.A);
        car.Vx = c * v - s * side;
        car.Vy = s * v + c * side;
        car.X += car.Vx * dt;
        car.Y += car.Vy * dt;

        // Collide FIRST, then compute consistent post-collision Speed / Vf / Vl!
        car.HitT = Math.Max(0, car.HitT - dt);
        CollideCar(run, car, fx);

        car.Vf = car.Vx * c + car.Vy * s;
        car.Vl = car.Vy * c - car.Vx * s;
        car.Slip = Math.Abs(car.Vl);
        car.Speed = Hypot(car.Vx, car.Vy);
        car.SlideAmt = Clamp((Math.Abs(slipAng) - 0.08) / 0.42, 0, 1);

        // Weight-transfer body roll & pitch scaled by MC3 CG height and mass
        double cgScale = Clamp((mc.CgHeightM / 0.605) * Math.Pow(mc.MassKg / 1420.0, 0.35), 0.72, 1.45);
        car.Roll += (-.052 * cgScale * car.W / car.Setup.Spring - car.Roll) * Math.Min(1, dt * 10 / car.Setup.Rebound);
        double longPitch = (.068 * (brk * 1.15 - thr * (car.NitroOn ? 1.45 : 1.0)) * cgScale) / car.Setup.Spring;
        car.Pitch += (longPitch - car.Pitch) * Math.Min(1, dt * 10 / car.Setup.Rebound);

        // Preserve true MC3 4..7 gear counts (including 7-speed ME Four-Twelve & SL500) + OptRpm/MaxRpm shift band!
        int maxGears = Math.Clamp(mc.Gears, 4, 7);
        double ratio = Clamp(Math.Abs(car.Vf) / Math.Max(1, normalLimit), 0, 0.999) * maxGears;
        int gear = (int)Math.Floor(ratio) + 1;
        car.ShiftT = gear != car.Gear ? .10 : Math.Max(0, car.ShiftT - dt);
        car.Gear = gear;
        double gearFrac = ratio - Math.Floor(ratio);
        double optFrac = Clamp(mc.OptRpm / Math.Max(3000, mc.MaxRpm), 0.72, 0.94);
        double rpmTarget = 0.20 + optFrac * Math.Pow(gearFrac, 0.85) + (car.NitroOn ? 0.08 : 0);
        car.Rpm += (Clamp(rpmTarget, 0.18, 1.0) - car.Rpm) * Math.Min(1, dt * 12);
    }

    public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);

    public static void CollideCar(Run run, Car car, IEffects? fx)
    {
        double ca = Math.Cos(car.A), sa = Math.Sin(car.A);
        const double cr = CarCollisionRadius;
        double wallE = Mc3Handling.WallRestitution; // 0.20 from physicslib/wall.physicst
        double wallMu = Mc3Handling.WallFriction;   // 0.50 from physicslib/wall.physicst

        void ResolveWall(double nx, double ny, double pen, double px, double py, int k, int modelIndex)
        {
            car.X += nx * pen; car.Y += ny * pen;
            double vn = car.Vx * nx + car.Vy * ny;
            if (vn >= 0) return;
            double tx = -ny, ty = nx, vt = car.Vx * tx + car.Vy * ty;
            double jn = -(1 + wallE) * vn;
            // Direct Coulomb scrape bounded by arcade tangent cap so wall glancing doesn't freeze the car
            double jt = Math.Min(Math.Abs(vt) * 0.35, wallMu * jn);
            double newVt = vt - Sign(vt) * jt;
            car.Vx = tx * newVt - nx * vn * wallE;
            car.Vy = ty * newVt - ny * vn * wallE;
            double imp = -vn;
            double cross = ca * ny - sa * nx;
            double lever = (k - 1) != 0 ? (k - 1) : 0.5;
            car.W += Clamp(cross * imp * 0.008 * lever, -2.2, 2.2);
            if (imp > CollisionCrashImpulse && car.HitT <= 0)
            {
                car.HitT = CollisionHitCooldown; run.Hits++;
                fx?.Crash(car, imp, px - nx * cr, py - ny * cr, modelIndex);
            }
        }

        if (run.World.SanDiego is { } sd)
        {
            int gx0 = Math.Clamp((int)Math.Floor((car.X - 40) / SanDiegoMap.SpatialCell), 0, sd.SpW - 1);
            int gx1 = Math.Clamp((int)Math.Floor((car.X + 40) / SanDiegoMap.SpatialCell), 0, sd.SpW - 1);
            int gy0 = Math.Clamp((int)Math.Floor((car.Y - 40) / SanDiegoMap.SpatialCell), 0, sd.SpH - 1);
            int gy1 = Math.Clamp((int)Math.Floor((car.Y + 40) / SanDiegoMap.SpatialCell), 0, sd.SpH - 1);
            for (int gy = gy0; gy <= gy1; gy++)
                for (int gx = gx0; gx <= gx1; gx++)
                {
                    int cell = gy * sd.SpW + gx;
                    for (int j = sd.BldStart[cell]; j < sd.BldStart[cell + 1]; j++)
                    {
                        var b = sd.Buildings[sd.BldItems[j]];
                        double rad = b.HalfW + b.HalfD + 24;
                        if (Math.Abs(car.X - b.X) > rad || Math.Abs(car.Y - b.Y) > rad) continue;
                        double rc = Math.Cos(b.Rot), rs = Math.Sin(b.Rot);
                        for (int k = 0; k < 3; k++)
                        {
                            double px = car.X + ca * CarCollisionPoints[k], py = car.Y + sa * CarCollisionPoints[k];
                            double lx = (px - b.X) * rc + (py - b.Y) * rs;
                            double ly = -(px - b.X) * rs + (py - b.Y) * rc;
                            double qx = Clamp(lx, -b.HalfW, b.HalfW), qy = Clamp(ly, -b.HalfD, b.HalfD);
                            double ex = lx - qx, ey = ly - qy, d = Hypot(ex, ey);
                            if (d >= cr) continue;
                            double enx, eny, pen;
                            if (d < 0.01)
                            {
                                double px1 = b.HalfW - Math.Abs(lx), py1 = b.HalfD - Math.Abs(ly);
                                if (px1 < py1) { enx = Sign(lx) != 0 ? Sign(lx) : 1; eny = 0; pen = px1 + cr; }
                                else { enx = 0; eny = Sign(ly) != 0 ? Sign(ly) : 1; pen = py1 + cr; }
                            }
                            else { enx = ex / d; eny = ey / d; pen = cr - d; }
                            double nx = enx * rc - eny * rs, ny = enx * rs + eny * rc;
                            ResolveWall(nx, ny, pen, px, py, k, -1);
                        }
                    }
                }
        }

        var w = run.World;
        if (w.Ggw == 0 || w.Ggh == 0) return;
        int gc = w.Gc;
        int wgx0 = (int)Math.Floor((car.X - 34 - w.Gx0) / gc), wgx1 = (int)Math.Floor((car.X + 34 - w.Gx0) / gc);
        int wgy0 = (int)Math.Floor((car.Y - 34 - w.Gy0) / gc), wgy1 = (int)Math.Floor((car.Y + 34 - w.Gy0) / gc);
        for (int gy = wgy0; gy <= wgy1; gy++)
        {
            if (gy < 0 || gy >= w.Ggh) continue;
            for (int gx = wgx0; gx <= wgx1; gx++)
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
                            {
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
                        ResolveWall(nx, ny, pen, px, py, k, w.Om[o]);
                    }
                }
            }
        }
    }
}
