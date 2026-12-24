using static Racer.Core.Mathx;

namespace Racer.Core;

/// <summary>How much the car helps with the steering. Every level narrows the steering as the car speeds up, or no key or stick could be used at all.</summary>
public enum SteerAssist
{
    /// <summary>Forza 4's Normal Steering: aims the front wheels for the most grip and countersteers slides, against the driver when it has to.</summary>
    Full,
    /// <summary>The driver always decides which way the front wheels point. Let go and the rack centres while rotation settles.</summary>
    Light,
    /// <summary>The front wheels do what the key or stick says. Nothing catches a slide.</summary>
    Off,
}

/// <summary>Driver input for one physics step.</summary>
public struct Input
{
    public SteerAssist Assist;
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
public sealed partial class Car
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

    // 4-wheel vehicle dynamics & 3D animation state (0=RL, 1=RR, 2=FL, 3=FR)
    public double[] WheelLoadN { get; private set; } = new double[4];
    public double[] WheelOmega { get; private set; } = new double[4];
    public double[] WheelSpin { get; private set; } = new double[4];
    public double[] WheelSlip { get; private set; } = new double[4]; // per-wheel longitudinal slip ratio |kappa| in tire frame
    public double[] WheelAbsT { get; private set; } = new double[4]; // per-wheel ABS pulse timer (FM4 DurationABS)
    public double WheelSteer;      // visual front-wheel steer angle (rad, smoothed at FM4 265 deg/s)
    public double SteerAngle;      // physical front-wheel steer angle (rad)
    public double EngineRpm = 900; // engine/motor RPM
    public double ShiftCutT;       // gear-shift ignition/clutch cut timer
    public double ClutchOutT;      // post-shift clutch re-engagement timer (FM4 ClutchOutTime)
    public double UpshiftHoldT;    // WOT hysteresis timer preventing upshift/downshift hunting on wide-ratio boxes
    public double Ax, Ay;          // smoothed longitudinal/lateral acceleration (m/s^2) for 4-corner weight transfer
    public double ThrFiltered, BrkFiltered, HbFiltered;
    public bool WheelsInitialized; // explicit one-shot rolling-start wheel-omega initialization flag

    /// <summary>Resets all transient solver, drivetrain, steering, nitrous-effect, telemetry, and ABS state (preserving Nitro reserve).</summary>
    public void ResetPhysicsState()
    {
        Vx = 0; Vy = 0; Speed = 0; Vf = 0; Vl = 0; W = 0; Z = 0; Vz = 0;
        Steer = 0; Thr = 0; Brk = 0; Hb = false; NitroOn = false; Air = false; Lerp = false;
        SteerAngle = 0; WheelSteer = 0; Ax = 0; Ay = 0;
        Gear = 1; ShiftCutT = 0; ClutchOutT = 0; UpshiftHoldT = 0; ShiftT = 0;
        ThrFiltered = 0; BrkFiltered = 0; HbFiltered = 0;
        DriftAngle = 0; SlideAmt = 0; Slip = 0; BrakeGlow = 0;
        Pitch = 0; Roll = 0; Squash = 0; Sink = 0; HitT = 0; Bump = 0; NitroT = 0; Rpm = 0.20;
        EngineRpm = Spec != null ? Math.Max(0.0, ForzaPhysics.For(Spec).StallRpm) : 900.0;
        WheelsInitialized = false;
        Array.Clear(WheelLoadN);
        Array.Clear(WheelOmega);
        Array.Clear(WheelSlip);
        Array.Clear(WheelAbsT);
    }

    public static Car Make(string carId, int paint)
    {
        var spec = Catalog.ById[carId];
        return new Car { Spec = spec, PaintIndex = paint < spec.Paints.Count ? paint : 0 };
    }
}

public static class Sim
{
    public const double Dt = 1.0 / 120;

    // The light steering assist. Tuned with tools/playtest.py on front-, all- and rear-drive cars.
    /// <summary>Least share of the tyres' best slip angle a held key keeps, however fast the car is already turning.</summary>
    private const double LightMinSlip = .18;
    /// <summary>How hard the hands-off front wheels resist the car's turning, seconds. Stops it swinging back past straight.</summary>
    private const double LightReleaseDamp = .10;
    /// <summary>Share of the rear tyres' best slip angle where slide help starts.</summary>
    private const double LightSlideFrom = 1.1;
    /// <summary>Straightening turn for each radian of slide past that point, rad/s^2.</summary>
    private const double LightStraighten = 40;
    /// <summary>Share of the engine's pull removed for each radian of slide past that point, down to <see cref="LightLeastPower"/>.</summary>
    private const double LightPowerEase = 5, LightLeastPower = 0.15;

    private const double CollisionKnockSpeed = 12;
    private const double CollisionHeavyThreshold = 3.2;
    private const double CollisionCrashImpulse = 25;
    private const double CollisionHitCooldown = 0.25;

    /// <summary>Effective wheel-level drive acceleration in world units/s^2 (used by dyno UI &amp; tests).</summary>
    public static double DriveForce(CarSpec spec, Dynamics setup, double speed) =>
        DriveForce(spec, setup, speed, false);

    public static double DriveForce(CarSpec spec, Dynamics setup, double speed, bool nitro) =>
        DriveForce(ForzaPhysics.For(spec), setup, speed, nitro);

    /// <summary>Steady-state WOT wheel tractive force in Newtons in gear <paramref name="gearIndex"/> (matches StepCar torque/rev-cut/governor).</summary>
    public static double WheelDriveForceInGearNewtons(ForzaVehicle fm, Dynamics setup, double speedMps, int gearIndex, bool nitro = false)
    {
        double vMps = Math.Max(0, speedMps);
        double govScale = fm.TopSpeedGovernorScale(vMps, setup, nitro);
        if (govScale <= 0) return 0;

        double rDrive = fm.Drive == ForzaDrive.Fwd ? fm.RadiusFrontM : fm.RadiusRearM;
        double effFd = fm.EffectiveFinalDrive(setup);
        double stall = Math.Max(0.0, fm.StallRpm);
        int nGears = Math.Clamp((int)fm.NumGears, 1, 8);
        int g = Math.Clamp(gearIndex, 0, nGears - 1);
        double ratio = fm.GearRatios[g] * effFd;
        if (ratio <= 0.1) return 0;
        double wheelRpm = (vMps / Math.Max(0.2, rDrive)) * ratio * (60.0 / Math.Tau);
        double cutRpm = fm.GearRevCutRpm(g, nGears, setup, nitro);
        double revScale = ForzaVehicle.RevLimiterScale(wheelRpm, cutRpm);
        if (revScale <= 0) return 0;
        double launchFloor = g == 0 && stall > 0 ? Math.Max(stall, fm.StartRpm) : stall;
        double rpm = Clamp(Math.Max(launchFloor, wheelRpm), stall, cutRpm);
        double tq = Math.Max(0, fm.SampleRawTorqueNm(rpm, setup, nitro)) * revScale * govScale;
        return tq * fm.GameTorqueScale * ratio / Math.Max(0.2, rDrive);
    }

    /// <summary>Steady-state WOT wheel tractive force in Newtons in the actual automatic-shift gear (matches StepCar torque/rev-cut/governor).</summary>
    public static double WheelDriveForceNewtons(ForzaVehicle fm, Dynamics setup, double speedMps, bool nitro = false) =>
        WheelDriveForceInGearNewtons(fm, setup, speedMps, fm.AutoWotGearIndex(Math.Max(0, speedMps), setup, nitro), nitro);

    public static double DriveForce(ForzaVehicle fm, Dynamics setup, double speed, bool nitro = false)
    {
        const double U = ForzaPhysics.UnitsPerMeter;
        double bestWheelForce = WheelDriveForceNewtons(fm, setup, speed / U, nitro);
        return (bestWheelForce / Math.Max(400.0, fm.MassKg)) * U;
    }

    /// <summary>Advances one car by <paramref name="dt"/> using the catalog's mapped <see cref="ForzaVehicle"/>.</summary>
    public static void StepCar(Run run, Car car, Input input, double dt, IEffects? fx) =>
        StepCar(run, car, ForzaPhysics.For(car.Spec), input, dt, fx);

    /// <summary>
    /// 360 Hz 4-wheel vehicle dynamics solver driven by extracted Forza Motorsport 4 Disc 1 data
    /// (503 cars, 64-point stock+FI+hybrid torque curves, GameTorqueScale, up to 8 gears, 100-point load-sensitive
    /// tire friction curves, 21-point camber &amp; 11-point speed affect curves, stock wing/bumper aero at lbf@100mph,
    /// front/center/rear clutch-pack LSD, and ABS pulse parameters).
    /// Solver approximations beyond raw Disc 1 tables (Normal Steering countersteer assist, CG-height geometric
    /// estimate, simplified suspension pitch/roll, and 360 Hz sub-stepping) are documented inline.
    /// </summary>
    public static void StepCar(Run run, Car car, ForzaVehicle fm, Input input, double dt, IEffects? fx)
    {
        var fg = ForzaPhysics.Globals;
        var comp = fm.Compound;
        const double U = ForzaPhysics.UnitsPerMeter;
        const double G = ForzaPhysics.Gravity;

        double rawSteer = Clamp(input.Steer, -1, 1);
        double rawThr = Clamp(input.Thr, 0, 1);
        double rawBrk = Clamp(input.Brk, 0, 1);
        bool rawHb = input.Hb;

        // Surface friction & San Diego terrain elevation/slope:
        // Grass uses extracted GrassFrictionScale (0.80) & GrassPeakSADeg (20 deg) from surfaceTypes.xml;
        // velocity-dependent off-road drag coefficients and Water constants remain simplified approximations
        // (San Diego's current surface grid contains no Beach cells).
        double surfFric = 1.0;
        double surfRollDrag = 0.010;
        double surfPeakSaMin = 0.0;
        if (run.World.SanDiego is { } sd)
        {
            var sf = sd.SurfaceAt(car.X, car.Y);
            if (sf == SanDiegoSurface.Park)
            {
                surfFric = fg.GrassFrictionScale;
                surfRollDrag = 0.075;
                surfPeakSaMin = fg.GrassPeakSADeg;
            }
            else if (sf == SanDiegoSurface.Water)
            {
                surfFric = 0.52;
                surfRollDrag = 0.22;
                surfPeakSaMin = fg.GrassPeakSADeg;
            }
            car.GroundZ = sd.HeightAt(car.X, car.Y);
            double cS = Math.Cos(car.A), sS = Math.Sin(car.A);
            double hF = sd.HeightAt(car.X + cS * 16, car.Y + sS * 16);
            double hR = sd.HeightAt(car.X - sS * 10, car.Y + cS * 10);
            car.SlopePitch = Clamp((hF - car.GroundZ) / 16.0, -0.22, 0.22);
            car.SlopeRoll = Clamp((hR - car.GroundZ) / 10.0, -0.18, 0.18);
        }

        // Convert velocity into SI (m/s) in body frame (+X forward, +Y right)
        double vxW = car.Vx / U, vyW = car.Vy / U;
        double ca = Math.Cos(car.A), sa = Math.Sin(car.A);
        double vx = vxW * ca + vyW * sa;
        double vy = vyW * ca - vxW * sa;
        double w = car.W;

        // Nitrous reserve (disabled in pure stock Free Roam so every car is tested strictly stock)
        bool wantNitro = !run.FreeRoam && input.Nitro && rawThr > 0.1 && vx > 4.0 && !rawHb && rawBrk < 0.2;
        if (wantNitro && (car.NitroOn ? car.Nitro > 0.01 : car.Nitro > 0.18))
        {
            car.NitroOn = true;
            car.Nitro = Math.Max(0, car.Nitro - dt / 2.2);
            car.NitroT = Math.Min(1, car.NitroT + dt * 7.0);
        }
        else
        {
            car.NitroOn = false;
            car.NitroT = Math.Max(0, car.NitroT - dt * 5.0);
            double gain = Math.Abs(vx) > 18.0 ? 0.045 + 0.14 * Clamp(car.SlideAmt, 0, 1) : 0.025;
            car.Nitro = Math.Min(1.0, car.Nitro + dt * gain);
        }

        // Explicit one-shot wheel-omega initialization on first step after spawn/reset (never re-triggers on brake lockup!)
        if (!car.WheelsInitialized)
        {
            car.WheelsInitialized = true;
            if (Math.Abs(vx) > 0.5 && Math.Abs(car.WheelOmega[0]) < 0.01 && Math.Abs(car.WheelOmega[2]) < 0.01)
            {
                double omR = vx / Math.Max(0.2, fm.RadiusRearM);
                double omF = vx / Math.Max(0.2, fm.RadiusFrontM);
                car.WheelOmega[0] = car.WheelOmega[1] = omR;
                car.WheelOmega[2] = car.WheelOmega[3] = omF;
            }
        }

        // Chassis constants (SI)
        double mass = fm.MassKg;
        double wb = fm.WheelbaseM;
        double wdF = fm.NormalizedWeightDistFront;
        double lf = wb * (1.0 - wdF); // CG -> front axle (+X)
        double lr = wb * wdF;         // CG -> rear axle  (-X)
        double tfHalf = fm.TrackFrontM * 0.5;
        double trHalf = fm.TrackRearM * 0.5;
        double tAvg = 0.5 * (fm.TrackFrontM + fm.TrackRearM);
        double cgH = fm.CgHeightM;
        // Geometric box-inertia heuristic m*(L^2+W^2)/12 (L~1.47*wb; median Dynamic Index ~0.85 across FM4 fleet)
        double iz = mass * (0.18 * wb * wb + 0.08 * tAvg * tAvg);

        // Roll stiffness distribution from FM4 spring rates (kN/m -> 0.5*k*t^2) & anti-roll bars (kN/m differential -> k*t^2)
        double kRollF = (0.5 * fm.SpringFrontKNm + fm.SwayFront) * 1000.0 * fm.TrackFrontM * fm.TrackFrontM;
        double kRollR = (0.5 * fm.SpringRearKNm + fm.SwayRear) * 1000.0 * fm.TrackRearM * fm.TrackRearM;
        double rollFrontFrac = Clamp(kRollF / Math.Max(1.0, kRollF + kRollR), 0.32, 0.72);

        double rF = fm.RadiusFrontM, rR = fm.RadiusRearM;
        double iWheel = Math.Max(1.0, comp.MomentInertia); // 1.6 kg*m^2 from List_TireCompound
        double peakAlphaF = Math.Max(surfPeakSaMin, comp.PeakSlipAngleDeg(fm.SidewallFrontM, fg));
        double peakAlphaR = Math.Max(surfPeakSaMin, comp.PeakSlipAngleDeg(fm.SidewallRearM, fg));
        double peakKappaF = comp.PeakSlipRatio(fm.SidewallFrontM, fg);
        double peakKappaR = comp.PeakSlipRatio(fm.SidewallRearM, fg);
        double peakKappa = 0.5 * (peakKappaF + peakKappaR);
        double gripMult = surfFric * car.Setup.Grip;
        int nGears = Math.Clamp((int)fm.NumGears, 1, 8);
        double topMps = fm.GovernorTopMps(car.Setup, car.NitroOn);
        double redline = fm.EffectiveRedlineRpm(car.NitroOn);
        double stall = Math.Max(0.0, fm.StallRpm);

        // Consistent stock AWD rear torque split for both kinematics and torque distribution (preserves 0.40..0.90!)
        double awdRearShare = Clamp(fm.AwdRearSplit, 0.05, 0.95);

        // Physical front/rear brake bias from FM4 brake hardware + dynamic weight transfer + BrakeBiasOffsetRear
        double frontBias = fm.PhysicalFrontBrakeBias(fg);
        double brkGripFactor = fm.BrakeScale * (0.85 + 0.15 * car.Setup.Grip);

        // Precompute corner arrays (0=RL, 1=RR, 2=FL, 3=FR)
        ReadOnlySpan<double> wxPos = [-lr, -lr, lf, lf];
        ReadOnlySpan<double> wyPos = [-trHalf, trHalf, -tfHalf, tfHalf];
        ReadOnlySpan<double> wRad = [rR, rR, rF, rF];
        ReadOnlySpan<double> wWid = [fm.WidthRearMm, fm.WidthRearMm, fm.WidthFrontMm, fm.WidthFrontMm];
        ReadOnlySpan<double> wPeakA = [peakAlphaR, peakAlphaR, peakAlphaF, peakAlphaF];
        ReadOnlySpan<double> wPeakK = [peakKappaR, peakKappaR, peakKappaF, peakKappaF];
        ReadOnlySpan<double> wModFric = [fm.RearFrictionScale, fm.RearFrictionScale, fm.FrontFrictionScale, fm.FrontFrictionScale];
        ReadOnlySpan<double> wCamber = [fm.StaticCamberRearDeg, fm.StaticCamberRearDeg, fm.StaticCamberFrontDeg, fm.StaticCamberFrontDeg];

        int subSteps = Math.Clamp((int)Math.Round(fg.PhysicsUpdateHz / 120.0), 2, 4); // 359 Hz INI -> 3 * 120 Hz = 360 Hz
        double subDt = dt / subSteps;
        Span<double> fz = car.WheelLoadN;
        Span<double> tDrive = stackalloc double[4];

        for (int step = 0; step < subSteps; step++)
        {
            // 1. Controller input delays (PhysicsSettings.ini: Accel=5/s, Brake=20/s, Handbrake=12/s; quick throttle release)
            double thrRate = rawThr > car.ThrFiltered ? fg.AccelDelaySpeed : 25.0;
            car.ThrFiltered += Clamp(rawThr - car.ThrFiltered, -thrRate * subDt, thrRate * subDt);
            car.BrkFiltered += Clamp(rawBrk - car.BrkFiltered, -fg.BrakeDelaySpeed * subDt, fg.BrakeDelaySpeed * subDt);
            double hbTarget = rawHb ? 1.0 : 0.0;
            car.HbFiltered += Clamp(hbTarget - car.HbFiltered, -fg.HandBrakeDelaySpeed * subDt, fg.HandBrakeDelaySpeed * subDt);

            double speedMps = Math.Sqrt(vx * vx + vy * vy);
            double fwdSpeed = Math.Abs(vx);

            // 2. Forza 4 Normal Steering: low-speed rack lock -> high-speed Dynamic Find Peak (SteerAngVelDynFindPeak) + countersteer assist
            double maxSteerRad = fm.SteerMaxDeg * (Math.PI / 180.0);
            double filtSteerRad = fm.SteerFiltDeg * (Math.PI / 180.0);
            double minMaxSteerRad = fg.SteerSpeedSensitiveMinMaxDeg * (Math.PI / 180.0);
            var (dfF, dfR) = fm.DownforceNewtons(fwdSpeed);
            double aeroGripBoost = Math.Max(0.65, 1.0 + (dfF + dfR) / Math.Max(1000.0, mass * G));
            double estPeakMu = comp.SampleLateralMuNormalized(1.0, mass * G * 0.25, fm.WidthFrontMm, fm.StaticCamberFrontDeg)
                               * fm.FrontFrictionScale * gripMult * aeroGripBoost;
            double maxLatAccel = estPeakMu * G * Math.Max(0.85, fm.SteerMaxG);
            double peakSlipRad = peakAlphaF * (Math.PI / 180.0);
            double rearPeakRad = peakAlphaR * (Math.PI / 180.0);

            double speedSteerCap = fwdSpeed > 3.0
                ? Math.Max(minMaxSteerRad, Math.Atan(wb * maxLatAccel / Math.Max(18.0, fwdSpeed * fwdSpeed)) + peakSlipRad * 0.55)
                : maxSteerRad;
            double lowBlend = Clamp((fwdSpeed - 4.0) / 14.0, 0, 1);
            double steerLimit = Math.Min(maxSteerRad, maxSteerRad * (1.0 - lowBlend) + Math.Min(filtSteerRad, speedSteerCap) * lowBlend);

            double vyFront = vy + lf * w;
            double vyRear = vy - lr * w;
            double bodySlipRad = vx > 4.0 ? Math.Atan2(vy, vx) : 0.0;
            double frontVelRad = vx > 4.0 ? Math.Atan2(vyFront, vx) : 0.0;
            double rearSlipRad = vx > 4.0 ? Math.Atan2(vyRear, vx) : 0.0;

            // Smooth C1 blend between hands-off recovery (steerActive=0) and active Dynamic Find Peak steering (steerActive=1)
            double steerT = Clamp(Math.Abs(rawSteer) / 0.12, 0, 1);
            double steerActive = steerT * steerT * (3.0 - 2.0 * steerT);

            double recoverSteer = vx > 4.0 && (Math.Abs(rearSlipRad) > 0.02 || Math.Abs(bodySlipRad) > 0.02)
                ? Clamp(bodySlipRad * 1.38 - w * 0.34, -maxSteerRad * 0.98, maxSteerRad * 0.98)
                : 0.0;

            // Blend from direct rack steering at low speed into FM4 Dynamic Find Peak (tracks frontVelRad + rawSteer * peakSlipRad)
            double dynBlend = Clamp((vx - 6.0) / 14.0, 0, 1);
            double directTarget = rawSteer * steerLimit;
            // Derivative slip-rate damping (w - ay/vx = -d(beta)/dt): identically zero in steady-state cornering, prevents high-speed yaw runaway
            double yawRateExcess = vx > 6.0 ? w - car.Ay / Math.Max(6.0, vx) : 0.0;
            double dampGain = rawHb ? 0.08 : 0.45 + 0.55 * Clamp((vx - 15.0) / 35.0, 0, 1);
            double dynTarget = Clamp(frontVelRad + rawSteer * peakSlipRad * 0.96 - yawRateExcess * dampGain, -maxSteerRad, maxSteerRad);
            // When turning in (same sign as rawSteer), cap turn-in angle by speed-sensitive steerLimit to prevent high-speed transient snap
            if (dynTarget * rawSteer > 0)
                dynTarget = Clamp(dynTarget, -steerLimit, steerLimit);
            // If rear slip exceeds peak (true oversteer), trim front slip / countersteer proportionally (NormRearSlipAngleToCountersteer)
            if (vx > 6.0 && Math.Abs(rearSlipRad) > rearPeakRad * 1.10)
            {
                double excessRear = rearSlipRad - Sign(rearSlipRad) * rearPeakRad * 1.10;
                double csScale = Clamp(Math.Abs(rearSlipRad) / (fg.NormRearSlipAngleToCountersteer * Math.PI / 180.0), 0, 1);
                double assistWeight = rawSteer * rearSlipRad < 0 ? 0.45 : 0.75;
                dynTarget = Clamp(dynTarget + excessRear * assistWeight * (0.70 + 0.30 * csScale), -maxSteerRad * 0.92, maxSteerRad * 0.92);
            }
            double catchSlide = 0;
            if (input.Assist != SteerAssist.Full)
            {
                double side = Sign(rawSteer);
                // Steering into a slide gets the room to meet it: the usual limit, measured from the way the front is really going.
                double reach = Math.Min(maxSteerRad, steerLimit + Math.Max(0, side * frontVelRad));
                directTarget = rawSteer * reach;
                recoverSteer = 0;
                if (input.Assist == SteerAssist.Off) dynTarget = directTarget;
                else
                {
                    dynTarget = frontVelRad + rawSteer * peakSlipRad * 0.96 - yawRateExcess * dampGain;
                    dynTarget = side * Clamp(side * dynTarget, Math.Abs(rawSteer) * peakSlipRad * LightMinSlip, reach);
                    // Like stability control: past the rear tyres' best grip, ease the power and nudge the car straight instead of turning the wheels against the driver.
                    double past = Math.Max(0, Math.Abs(rearSlipRad) - rearPeakRad * LightSlideFrom);
                    if (vx > 6.0 && !rawHb) catchSlide = Sign(rearSlipRad) * past * (1 - car.HbFiltered);
                    if (vx > 4.0) recoverSteer = Clamp(-w * LightReleaseDamp, -maxSteerRad, maxSteerRad);
                }
            }
            double activeSteer = Clamp(directTarget * (1.0 - dynBlend) + dynTarget * dynBlend, -maxSteerRad, maxSteerRad);
            double desiredSteer = Clamp(recoverSteer * (1.0 - steerActive) + activeSteer * steerActive, -maxSteerRad, maxSteerRad);

            bool isCounter = Math.Abs(desiredSteer) < Math.Abs(car.SteerAngle) || desiredSteer * car.SteerAngle < 0;
            double rateDegS = isCounter
                ? Math.Max(fm.SteerCounterDegS, fg.SteerCountersteerRateDegS) * 1.65
                : Math.Max(fm.SteerTurnDegS, fg.SteerDynFindPeakRateDegS) * (1.35 - 0.65 * Clamp(fwdSpeed / 55.0, 0, 1));
            // Soften full digital turn-in at speed without delaying lift or countersteer.
            if (input.Assist == SteerAssist.Light && !isCounter && Math.Abs(rawSteer) == 1 && !rawHb)
                rateDegS *= 1 - .22 * dynBlend;
            double maxDelta = rateDegS * (Math.PI / 180.0) * subDt;
            car.SteerAngle += Clamp(desiredSteer - car.SteerAngle, -maxDelta, maxDelta);

            // Visual front wheel steer smoothed with FM4 GraphicsSteeringFilter SteeringMaxDegreePerSec (265 deg/s)
            double visMax = fg.GraphicsSteerMaxDegS * (Math.PI / 180.0) * subDt;
            car.WheelSteer += Clamp(car.SteerAngle - car.WheelSteer, -visMax, visMax);

            // 3. 4-Corner Dynamic Normal Loads (strictly conserving total vertical force FzF + FzR = m*g + dfF + dfR!)
            double totalStaticN = Math.Max(mass * G * 0.20, mass * G + dfF + dfR);
            double minCorner = mass * G * 0.025;
            double minAxle = minCorner * 2.0; // guarantees 0.5 * fzAxle >= minCorner (never inverted bounds!)
            double fzFrontStatic = Clamp(mass * G * wdF + dfF, minAxle, totalStaticN - minAxle);
            double fzRearStatic = totalStaticN - fzFrontStatic;
            double dFzLon = Clamp(-mass * car.Ax * cgH / wb, -(fzFrontStatic - minAxle), fzRearStatic - minAxle);
            double fzFrontAxle = fzFrontStatic + dFzLon;
            double fzRearAxle = fzRearStatic - dFzLon;
            double dFzLatF = Clamp(mass * car.Ay * cgH * rollFrontFrac / Math.Max(1.0, fm.TrackFrontM), -(0.5 * fzFrontAxle - minCorner), 0.5 * fzFrontAxle - minCorner);
            double dFzLatR = Clamp(mass * car.Ay * cgH * (1.0 - rollFrontFrac) / Math.Max(1.0, fm.TrackRearM), -(0.5 * fzRearAxle - minCorner), 0.5 * fzRearAxle - minCorner);
            fz[0] = 0.5 * fzRearAxle + dFzLatR;  // RL
            fz[1] = 0.5 * fzRearAxle - dFzLatR;  // RR
            fz[2] = 0.5 * fzFrontAxle + dFzLatF; // FL
            fz[3] = 0.5 * fzFrontAxle - dFzLatF; // FR

            // 4. Reverse, Clutch, 1..8-Speed Transmission & Automatic Gearbox
            bool reversing = rawBrk > 0.15 && rawThr < 0.08 && vx < 0.8 && !rawHb;
            double thrEff = reversing ? 0.0 : car.ThrFiltered;
            double brkEff = reversing ? 0.0 : fg.MapBrakeInput(car.BrkFiltered);

            double frontAxleOmega = 0.5 * (car.WheelOmega[2] + car.WheelOmega[3]);
            double rearAxleOmega = 0.5 * (car.WheelOmega[0] + car.WheelOmega[1]);
            double drivenOmega = fm.Drive switch
            {
                ForzaDrive.Fwd => frontAxleOmega,
                ForzaDrive.Awd => (1.0 - awdRearShare) * frontAxleOmega + awdRearShare * rearAxleOmega,
                _ => rearAxleOmega,
            };
            double rDrive = fm.Drive == ForzaDrive.Fwd ? rF : rR;
            double roadOmega = Math.Max(0, vx) / Math.Max(0.2, rDrive);

            car.Gear = Math.Clamp(car.Gear, 1, nGears);
            double effFd = fm.EffectiveFinalDrive(car.Setup);
            double gRatio = fm.GearRatios[car.Gear - 1] * effFd;
            double tcuRpm = roadOmega * gRatio * (60.0 / Math.Tau);
            double signedCoupledRpm = drivenOmega * gRatio * (60.0 / Math.Tau);
            double coupledRpm = Math.Max(0.0, signedCoupledRpm);

            if (car.UpshiftHoldT > 0) car.UpshiftHoldT = Math.Max(0, car.UpshiftHoldT - subDt);
            if (car.ClutchOutT > 0) car.ClutchOutT = Math.Max(0, car.ClutchOutT - subDt);
            if (car.ShiftCutT > 0)
            {
                car.ShiftCutT = Math.Max(0, car.ShiftCutT - subDt);
                if (car.ShiftCutT <= 0)
                    car.ClutchOutT = Math.Clamp(fm.ClutchOutTimeS, 0.02, 0.30);
            }
            else if (!reversing)
            {
                if (car.Gear < nGears && tcuRpm >= redline * 0.985 && thrEff > 0.15
                    && !(thrEff > 0.65 && fm.ShouldHoldGearOverdrive(car.Gear - 1, vx, car.Setup, car.NitroOn)))
                {
                    car.Gear++;
                    car.ShiftCutT = Math.Clamp(fm.ShiftTimeS + fm.ClutchInTimeS * 0.4, 0.04, 0.28);
                    car.UpshiftHoldT = 0.65;
                    car.ShiftT = 0.10;
                }
                else if (car.Gear > 1 && car.UpshiftHoldT <= 0)
                {
                    double lowerRatio = fm.GearRatios[car.Gear - 2] * effFd;
                    double lowerRpm = roadOmega * lowerRatio * (60.0 / Math.Tau);
                    bool topGearWotLock = car.Gear == nGears && thrEff > 0.65 && vx > topMps * 0.76;
                    double safeDown = fg.FullThrottleShiftDownSafetyScale; // 0.85 from PhysicsSettings.ini
                    if (!topGearWotLock && lowerRpm < redline * safeDown && (tcuRpm < redline * 0.50 || thrEff > 0.65 && lowerRpm < redline * (safeDown - 0.10)))
                    {
                        car.Gear--;
                        car.ShiftCutT = Math.Clamp(fm.ShiftTimeS * 0.65, 0.03, 0.14);
                        car.ShiftT = 0.08;
                    }
                }
                gRatio = fm.GearRatios[car.Gear - 1] * effFd;
                signedCoupledRpm = drivenOmega * gRatio * (60.0 / Math.Tau);
                coupledRpm = Math.Max(0.0, signedCoupledRpm);
            }

            // Launch clutch slip ONLY in 1st gear at low speed (never pins engine RPM in higher gears like CHE_Volt_11 6th!)
            double fuelCutRpm = fm.GearRevCutRpm(car.Gear - 1, nGears, car.Setup, car.NitroOn);
            bool launching = !reversing && car.Gear == 1 && stall > 0 && thrEff > 0.05 && vx > -1.0 && vx < 18.0;
            double launchTargetRpm = launching
                ? (fm.StartRpm > stall ? stall + (fm.StartRpm - stall) * thrEff : stall + (redline - stall) * (0.55 * thrEff))
                : stall;
            double revRpm = reversing ? Math.Abs(drivenOmega) * Math.Abs(fm.ReverseRatio) * effFd * (60.0 / Math.Tau) : 0.0;
            double targetRpm = reversing ? Math.Max(stall, revRpm) : Math.Max(stall, Math.Max(coupledRpm, launchTargetRpm));
            car.EngineRpm += (Clamp(targetRpm, stall, fuelCutRpm) - car.EngineRpm) * Math.Min(1.0, subDt * 28.0);

            // Post-shift clutch engagement factor using FM4 ClutchOutTimeS (0.0375..0.30s)
            double clutchOutDur = Math.Clamp(fm.ClutchOutTimeS, 0.02, 0.30);
            double shiftClutchEngage = car.ShiftCutT > 0 ? 0.0 : 1.0 - 0.55 * (car.ClutchOutT / clutchOutDur);
            double launchClutchLock = stall <= 0
                ? 1.0
                : launching
                    ? Clamp((coupledRpm - car.EngineRpm * 0.88) / Math.Max(200.0, car.EngineRpm * 0.10), 0.0, 1.0)
                    : 1.0;
            double clutchCoupling = shiftClutchEngage * launchClutchLock;

            // Engine flywheel torque * FM4 GameTorqueScale -> axle drive torque
            double wheelDriveTotal = 0.0;
            double tractionCut = 0, revCutScale = 1, governorScale = 1, slideScale = 1, recoveryScale = 1, requestedNm = 0;
            if (reversing)
            {
                double revSpeedCap = 18.0; // ~40 mph reverse cap
                if (vx > -revSpeedCap)
                {
                    double revRatio = Math.Abs(fm.ReverseRatio) * effFd;
                    double revTq = fm.TorqueAtRpm(Math.Max(stall * 1.5, revRpm), car.Setup, false);
                    wheelDriveTotal = -Math.Max(0, revTq) * fm.GameTorqueScale * revRatio * 0.65 * rawBrk;
                }
            }
            else if (car.ShiftCutT <= 0 && !rawHb)
            {
                double engTq = Math.Max(0, fm.SampleRawTorqueNm(car.EngineRpm, car.Setup, car.NitroOn));
                revCutScale = ForzaVehicle.RevLimiterScale(coupledRpm, fuelCutRpm);
                double netTq;
                if (thrEff > 0.02)
                {
                    requestedNm = engTq * thrEff;
                    netTq = requestedNm * shiftClutchEngage * revCutScale;
                }
                else if (Math.Abs(drivenOmega) > 0.25)
                {
                    // Engine drag strictly opposes signed wheel rotation (both forward coast and reverse-release coast!)
                    double coastRpm = Math.Max(car.EngineRpm, Math.Abs(drivenOmega) * gRatio * (60.0 / Math.Tau));
                    netTq = -Sign(drivenOmega) * fm.EngineBrakingNm(coastRpm) * shiftClutchEngage;
                }
                else
                {
                    netTq = 0.0;
                }
                // Straight-line launch traction modulation (eases off when steering so RWD powerslides break traction)
                double drivenSlip = (drivenOmega * rDrive - vx) / Math.Max(Math.Abs(vx), 2.0);
                double straightness = 1.0 - Clamp(Math.Abs(rawSteer) * 0.85, 0, 0.75);
                if (netTq > 0 && drivenSlip > peakKappa * 1.35)
                {
                    tractionCut = Clamp((drivenSlip - peakKappa * 1.35) / Math.Max(0.12, peakKappa * 2.2), 0, 0.78) * straightness;
                    netTq *= 1.0 - tractionCut;
                }
                // Shared top-speed governor taper (99.5%..102% of GovernorTopMps, identical to Sim.DriveForce)
                if (netTq > 0)
                {
                    governorScale = fm.TopSpeedGovernorScale(vx, car.Setup, car.NitroOn);
                    netTq *= governorScale;
                }
                if (catchSlide != 0 && netTq > 0)
                {
                    slideScale = Clamp(1.0 - Math.Abs(catchSlide) * LightPowerEase, LightLeastPower, 1.0);
                    netTq *= slideScale;
                }
                // Ease drive torque continuously during hands-off high-slip recovery
                if (input.Assist != SteerAssist.Off && steerActive < 0.99 && Math.Abs(bodySlipRad) > 0.16 && netTq > 0)
                {
                    double ease = Clamp(1.0 - (Math.Abs(bodySlipRad) - 0.16) * 2.2, 0.15, 1.0);
                    recoveryScale = ease + (1.0 - ease) * steerActive;
                    netTq *= recoveryScale;
                }
                wheelDriveTotal = netTq * fm.GameTorqueScale * gRatio;
            }

            var sensors = step == subSteps - 1 ? run.Sensors : null;
            if (sensors != null)
            {
                sensors.Power = new(thrEff, brkEff, car.HbFiltered, desiredSteer * 180 / Math.PI, steerLimit * 180 / Math.PI,
                    clutchCoupling, reversing, wheelDriveTotal, fuelCutRpm, tractionCut, catchSlide, dfF, dfR,
                    revCutScale, governorScale, slideScale, recoveryScale, reversing ? -Math.Abs(fm.ReverseRatio) * effFd : gRatio, requestedNm,
                    shiftClutchEngage, fm.GameTorqueScale);
                sensors.Contact = null;
            }

            // Distribute drive torque across axles & wheels with FM4 Front/Center/Rear clutch-pack LSDs
            tDrive.Clear();
            double relVelClamp = Math.Max(5.0, fm.LsdRelVelClamp);
            if (fm.Drive == ForzaDrive.Fwd)
            {
                SplitLsd(wheelDriveTotal, 0.5, car.WheelOmega[2], car.WheelOmega[3], fm.LsdFrontAcc, 0.0, relVelClamp, out tDrive[2], out tDrive[3]);
            }
            else if (fm.Drive == ForzaDrive.Awd)
            {
                // Torque-conserving center LSD biased around FM4 stock RearToqueSplit (0.40..0.90)
                SplitLsd(wheelDriveTotal, 1.0 - awdRearShare, frontAxleOmega, rearAxleOmega, fm.LsdCenterAcc, fm.LsdCenterDec, relVelClamp, out double frontAxleTq, out double rearAxleTq);
                SplitLsd(frontAxleTq, 0.5, car.WheelOmega[2], car.WheelOmega[3], fm.LsdFrontAcc, 0.0, relVelClamp, out tDrive[2], out tDrive[3]);
                SplitLsd(rearAxleTq, 0.5, car.WheelOmega[0], car.WheelOmega[1], fm.LsdRearAcc, fm.LsdRearDec, relVelClamp, out tDrive[0], out tDrive[1]);
            }
            else
            {
                SplitLsd(wheelDriveTotal, 0.5, car.WheelOmega[0], car.WheelOmega[1], fm.LsdRearAcc, fm.LsdRearDec, relVelClamp, out tDrive[0], out tDrive[1]);
            }

            // 5. Evaluate all 4 load-sensitive tires (normalized friction ellipse + ABS pulse state + wheel spin)
            double sumFx = 0, sumFy = 0, sumMz = 0;
            double absSteerFrac = Clamp(Math.Abs(car.SteerAngle) / Math.Max(0.1, maxSteerRad), 0, 1);
            // Steering-blended ABS thresholds derived from List_UpgradeBrakes ReleasePointABS* + NoABSSlipDef*
            double absTriggerScaleF = fg.NoAbsSlipFrontNoSteer * (1.0 - absSteerFrac) + fg.NoAbsSlipFrontFullSteer * absSteerFrac;
            double absTriggerScaleR = fg.NoAbsSlipRearNoSteer * (1.0 - absSteerFrac) + fg.NoAbsSlipRearFullSteer * absSteerFrac;
            double absSteerRatioF = Clamp((fm.AbsRelFrontNoSteer * (1.0 - absSteerFrac) + fm.AbsRelFrontFullSteer * absSteerFrac) / Math.Max(0.5, fm.AbsRelFrontNoSteer), 0.25, 1.0);
            double absSteerRatioR = Clamp((fm.AbsRelRearNoSteer * (1.0 - absSteerFrac) + fm.AbsRelRearFullSteer * absSteerFrac) / Math.Max(0.5, fm.AbsRelRearNoSteer), 0.35, 1.0);
            double totalNormalN = fz[0] + fz[1] + fz[2] + fz[3];
            double maxBrkTotalN = Math.Max(mass * G, totalNormalN) * 2.35 * brkGripFactor;
            double maxBrkTorqueF = maxBrkTotalN * frontBias * 0.5 * rF;
            double maxBrkTorqueR = maxBrkTotalN * (1.0 - frontBias) * 0.5 * rR;
            double hbTorqueR = mass * G * 1.25 * Clamp(fm.HandbrakeBias, 1.0, 2.0) * rR;

            for (int i = 0; i < 4; i++)
            {
                bool isFront = i >= 2;
                double delta = isFront ? car.SteerAngle : 0.0;
                double cd = Math.Cos(delta), sdA = Math.Sin(delta);

                double vxh = vx - w * wyPos[i];
                double vyh = vy + w * wxPos[i];
                double vLong = vxh * cd + vyh * sdA;
                double vLat = -vxh * sdA + vyh * cd;

                double rW = wRad[i];
                double omega = car.WheelOmega[i];
                double vWheel = omega * rW;

                double vDenomLon = Math.Max(Math.Abs(vLong), 1.8);
                double kappa = Clamp((vWheel - vLong) / vDenomLon, -comp.MaxSlipLon, comp.MaxSlipLon);
                car.WheelSlip[i] = Math.Abs(kappa);
                double vDenomLat = Math.Max(Math.Abs(vLong), 1.5);
                double alphaDeg = Math.Atan2(vLat, vDenomLat) * (180.0 / Math.PI);
                double latActive = Clamp(speedMps / 0.6, 0, 1);

                // Normalized friction ellipse (preserving surface & sidewall peak slip shifts without cancellation!)
                double sLon = kappa / Math.Max(0.05, wPeakK[i]);
                double sLat = (alphaDeg / Math.Max(2.0, wPeakA[i])) * latActive;
                double sMag = Math.Sqrt(sLon * sLon + sLat * sLat);

                double fLong = 0, fLat = 0;
                if (sMag > 1e-4)
                {
                    // Low-speed friction boost from List_TireAffectCurve SpeedAffectFriction (0..1.5 m/s),
                    // attenuated to 25% of raw curve magnitude (max 1.195x vs raw 1.781x) to avoid low-speed launch stickiness in the 4-wheel model
                    double lowSpdFric = speedMps < comp.SpeedFricMaxMps
                        ? 1.0 + (comp.LowSpeedFrictionFactor(speedMps) - 1.0) * 0.25
                        : 1.0;
                    double muLat = comp.SampleLateralMuNormalized(sMag, fz[i], wWid[i], wCamber[i]) * wModFric[i] * gripMult * lowSpdFric;
                    double muLon = comp.SampleLongitudinalMuNormalized(sMag, fz[i], wWid[i], wCamber[i])
                                   * wModFric[i] * gripMult * (sLon < 0 ? fm.BrakeScale : 1.0) * lowSpdFric;
                    fLong = (sLon / sMag) * muLon * fz[i];
                    fLat = -(sLat / sMag) * muLat * fz[i];
                }

                double fxB = fLong * cd - fLat * sdA;
                double fyB = fLong * sdA + fLat * cd;
                sumFx += fxB;
                sumFy += fyB;
                sumMz += wxPos[i] * fyB - wyPos[i] * fxB;

                // Wheel brake torque + per-wheel FM4 ABS pulse state (gated strictly on braking-direction slip, never positive wheelspin!)
                double tBrake = (isFront ? maxBrkTorqueF : maxBrkTorqueR) * brkEff;
                if (car.WheelAbsT[i] > 0) car.WheelAbsT[i] = Math.Max(0, car.WheelAbsT[i] - subDt);
                double absThresh = wPeakK[i] * (isFront ? absTriggerScaleF * (0.70 + 0.30 * absSteerRatioF) : absTriggerScaleR * (0.75 + 0.25 * absSteerRatioR));
                if (tBrake > 0 && vLong > 2.5)
                {
                    double brakeSlip = -kappa; // positive only when wheel rotates slower than ground (lockup)
                    if (brakeSlip > absThresh)
                        car.WheelAbsT[i] = Math.Max(car.WheelAbsT[i], Math.Clamp(fm.AbsDurationS, 0.02, 0.10));
                    else if (brakeSlip <= 0)
                        car.WheelAbsT[i] = 0;
                    if (car.WheelAbsT[i] > 0)
                    {
                        double overSlip = Clamp((brakeSlip - absThresh * fm.AbsReleasePoint) / Math.Max(0.04, absThresh), 0.0, 1.0);
                        tBrake *= Clamp(0.50 - overSlip * 0.42, 0.08, 0.50);
                    }
                }
                else
                {
                    car.WheelAbsT[i] = 0;
                }
                if (!isFront && car.HbFiltered > 0.05)
                    tBrake += hbTorqueR * car.HbFiltered;

                // Integrate wheel angular velocity with consistent effective inertia iEff for drive, tire AND brake torques!
                bool isDriven = fm.Drive == ForzaDrive.Awd || (fm.Drive == ForzaDrive.Fwd ? isFront : !isFront);
                double drivenShare = fm.Drive == ForzaDrive.Awd ? (isFront ? 0.5 * (1.0 - awdRearShare) : 0.5 * awdRearShare) : 0.50;
                double iReflected = isDriven && !reversing ? Math.Min(20.0, Math.Max(0.12, fm.EngineInertia) * gRatio * gRatio) * drivenShare * clutchCoupling : 0.0;
                double iEff = iWheel + iReflected;
                double netWheelTq = tDrive[i] - fLong * rW;
                double newOmega = omega + (netWheelTq / iEff) * subDt;
                if (tBrake > 0)
                {
                    double maxStop = (tBrake / iEff) * subDt;
                    if (Math.Abs(newOmega) <= maxStop) newOmega = 0;
                    else newOmega -= Sign(newOmega) * maxStop;
                }
                if (speedMps < 1.0 && thrEff < 0.02 && !reversing)
                    newOmega *= Math.Max(0, 1.0 - 4.0 * subDt);
                double gearMaxOm = isDriven && !reversing ? fuelCutRpm / (Math.Max(0.5, gRatio) * (60.0 / Math.Tau)) : (topMps * 1.35) / Math.Max(0.2, rW);
                double maxOm = Math.Min((topMps * 1.35) / Math.Max(0.2, rW), Math.Max(gearMaxOm, Math.Abs(vLong) / Math.Max(0.2, rW) * 1.25));
                car.WheelOmega[i] = Clamp(newOmega, -maxOm * 0.4, maxOm);
                if (sensors != null)
                    sensors.Wheels[i] = new(fz[i], kappa, alphaDeg, sMag, fLong, fLat, tDrive[i], tBrake,
                        car.WheelOmega[i] * 60 / Math.Tau, car.WheelAbsT[i] * 1000,
                        vLong, vLat, vWheel, wPeakK[i], wPeakA[i], absThresh);
                car.WheelSpin[i] = (car.WheelSpin[i] + car.WheelOmega[i] * subDt) % Math.Tau;
            }

            // 6. Body-axis Aerodynamics (zero lateral double-counting!) + Rolling Resistance + Hill Grade
            // Longitudinal drag opposes body-X velocity only; lateral drag (body + stock attachments) opposes body-Y at front/rear axles
            double fAeroLon = fm.AeroDragNewtons(vx, car.Setup);
            if (Math.Abs(vx) > 1e-4) sumFx -= Sign(vx) * fAeroLon;
            var (latAeroF, latAeroR) = fm.LateralAeroDragNewtons(vy + lf * w, vy - lr * w);
            sumFy += latAeroF + latAeroR;
            sumMz += lf * latAeroF - lr * latAeroR;

            double fRoll = surfRollDrag * mass * G * Clamp(speedMps / 0.5, 0, 1);
            if (speedMps > 1e-4)
            {
                sumFx -= fRoll * (vx / speedMps);
                sumFy -= fRoll * (vy / speedMps);
            }
            // Low-speed passive body damping applied directly to chassis (never back-fed into tire wheel-omega torque)
            if (speedMps < 1.2 && thrEff < 0.02 && !reversing)
            {
                sumFx -= vx * mass * 1.6;
                sumFy -= vy * mass * 1.6;
            }
            sumFx -= mass * G * Math.Sin(car.SlopePitch) * 0.45;

            // 7. FrictionTorqueMod yaw stability (PhysicsSettings.ini scales & mass-indexed yaw-acceleration clamps)
            double slipAng = speedMps > 1.5 ? Math.Atan2(vy, Math.Max(1.5, Math.Abs(vx))) : 0;
            double cosYaw = Math.Cos(slipAng);
            double fModT = Clamp((fg.FrictionTorqueCosYaw0 - cosYaw) / Math.Max(1e-4, fg.FrictionTorqueCosYaw0 - fg.FrictionTorqueCosYaw1), 0, 1);
            bool turningFurther = w * (-slipAng) > 0;
            double fModScale = turningFurther
                ? fg.FrictionTorqueTurnScale0 + (fg.FrictionTorqueTurnScale1 - fg.FrictionTorqueTurnScale0) * fModT
                : fg.FrictionTorqueStraightenScale0 + (fg.FrictionTorqueStraightenScale1 - fg.FrictionTorqueStraightenScale0) * fModT;
            double maxYawTqNm = fg.FrictionTorqueClampNm(mass, fModT, turningFurther);
            double clampedMz = Clamp(sumMz * fModScale, -maxYawTqNm, maxYawTqNm);
            double neutralRecoverDamp = input.Assist != SteerAssist.Off && !rawHb && Math.Abs(slipAng) > 0.08
                ? (1.0 - steerActive) * 2.4 * Clamp((Math.Abs(slipAng) - 0.08) / 0.35, 0, 1)
                : 0.0;
            // Tires (vy +/- l*w) and LateralAeroDrag provide primary yaw damping; mild speed-scaled stability + hands-off recovery assist
            double yawDampAccel = -w * (0.18 + 0.24 * Clamp(speedMps / 40.0, 0, 1) + neutralRecoverDamp);
            double correction = catchSlide * LightStraighten;
            if (input.Assist == SteerAssist.Light && vx > 6 && !rawHb)
            {
                // Dampen excess yaw on turn-in, then brake rotation as the rack returns to centre.
                double balance = steerActive * 6 * yawRateExcess + (1 - steerActive) * 16 * w;
                yawDampAccel -= balance * Clamp((vx - 6) / 14, 0, 1) * (1 - car.HbFiltered);
                // Never sustain a large assist moment against an intentional turn as a slide ends.
                if (correction * rawSteer < 0) correction *= Clamp(w * Math.Sign(rawSteer) * 1.4, .18, 1);
            }
            double alphaZ = clampedMz / iz + yawDampAccel + correction;

            // 8. Integrate body velocities (with rotating-frame Coriolis coupling)
            double ax = sumFx / mass;
            double ay = sumFy / mass;
            if (sensors != null)
                sensors.Chassis = new(gripMult, fAeroLon, fRoll, sumFx, sumFy, clampedMz, alphaZ,
                    dFzLon, dFzLatF + dFzLatR, frontBias);
            double vxNext = vx + (ax + w * vy) * subDt;
            double vyNext = vy + (ay - w * vx) * subDt;
            double wNext = w + alphaZ * subDt;

            bool brakingHold = speedMps < 0.25 && (brkEff > 0.05 || rawHb);
            bool passiveRest = speedMps < 0.08 && Math.Abs(w) < 0.03 && Math.Abs(car.SlopePitch) < 0.01;
            if (thrEff < 0.02 && !reversing && (brakingHold || passiveRest))
            {
                vxNext = 0; vyNext = 0; wNext = 0;
                car.WheelOmega[0] = car.WheelOmega[1] = car.WheelOmega[2] = car.WheelOmega[3] = 0;
            }

            vx = vxNext; vy = vyNext; w = Clamp(wNext, -4.8, 4.8);
            car.A += w * subDt;
            ca = Math.Cos(car.A); sa = Math.Sin(car.A);
            vxW = vx * ca - vy * sa;
            vyW = vx * sa + vy * ca;
            car.X += vxW * U * subDt;
            car.Y += vyW * U * subDt;

            // Stiffer springs build load sooner, extra rebound slows the return.
            double loadRate = 18 * Math.Sqrt(car.Setup.Spring) / car.Setup.Rebound;
            car.Ax += (ax - car.Ax) * Math.Min(1.0, subDt * loadRate);
            car.Ay += (ay - car.Ay) * Math.Min(1.0, subDt * loadRate);
        }

        // Write final world-unit velocities & collide with Car-HardWorld barrier physics
        car.Vx = vxW * U;
        car.Vy = vyW * U;
        car.W = w;
        car.Steer = rawSteer;
        car.Thr = car.ThrFiltered;
        car.Brk = car.BrkFiltered;
        car.Hb = rawHb;
        double targetBrakeGlow = rawBrk > 0.1 || rawHb ? 1.0 : 0.0;
        car.BrakeGlow += (targetBrakeGlow - car.BrakeGlow) * Math.Min(1, dt * (targetBrakeGlow > car.BrakeGlow ? 28 : 12));

        car.HitT = Math.Max(0, car.HitT - dt);
        CollideCar(run, car, fx);

        double cEnd = Math.Cos(car.A), sEnd = Math.Sin(car.A);
        car.Vf = car.Vx * cEnd + car.Vy * sEnd;
        car.Vl = car.Vy * cEnd - car.Vx * sEnd;
        car.Slip = Math.Abs(car.Vl);
        car.Speed = Hypot(car.Vx, car.Vy);

        double bodySlip = car.Speed > 12 ? Math.Atan2(car.Vl, Math.Max(12, Math.Abs(car.Vf))) : 0;
        car.DriftAngle = bodySlip;
        car.SlideAmt = Clamp((Math.Abs(bodySlip) - 0.08) / 0.42, 0, 1);

        // Simplified body pitch & roll driven by physical (Ax, Ay) and FM4 front/rear Spring/Bump/Rebound stiffness
        double avgSpring = 0.5 * (fm.SpringFrontKNm + fm.SpringRearKNm);
        double avgDamper = 0.25 * (fm.BumpFrontKNsm + fm.BumpRearKNsm + fm.ReboundFrontKNsm + fm.ReboundRearKNsm);
        double springScale = Clamp(55.0 / Math.Max(20.0, avgSpring), 0.55, 1.45) / car.Setup.Spring;
        double dampRate = Clamp(8.5 * (avgDamper / 5.5), 6.0, 14.0) / car.Setup.Rebound;
        double targetPitch = Clamp(-car.Ax * 0.0052 * springScale * (cgH / 0.52), -0.095, 0.095);
        double targetRoll = Clamp(-car.Ay * 0.0068 * springScale * (cgH / 0.52), -0.11, 0.11);
        car.Pitch += (targetPitch - car.Pitch) * Math.Min(1, dt * dampRate);
        car.Roll += (targetRoll - car.Roll) * Math.Min(1, dt * dampRate);

        car.ShiftT = Math.Max(0, car.ShiftT - dt);
        double rpmNorm = Clamp(0.20 + 0.80 * (car.EngineRpm - stall) / Math.Max(1000.0, redline - stall), 0.20, 1.0);
        car.Rpm += (rpmNorm - car.Rpm) * Math.Min(1, dt * 16.0);
    }

    /// <summary>
    /// Torque-conserving clutch-pack Limited Slip Differential (List_UpgradeDrivetrainDifferential):
    /// transfers torque from the faster output to the slower output smoothly across RelVelClamp (50 rad/s)
    /// up to accLockNm / decLockNm (0..1300 N*m), biased around <paramref name="leftFrac"/> : (1 - <paramref name="leftFrac"/>).
    /// </summary>
    public static void SplitLsd(double totalTorque, double leftFrac, double omLeft, double omRight, double accLockNm, double decLockNm, double relVelClamp, out double tLeft, out double tRight)
    {
        double baseLeft = totalTorque * leftFrac;
        double baseRight = totalTorque * (1.0 - leftFrac);
        double maxLockNm = totalTorque >= 0 ? accLockNm : decLockNm;
        if (maxLockNm <= 0.1)
        {
            tLeft = baseLeft;
            tRight = baseRight;
            return;
        }
        double relFrac = Clamp((omRight - omLeft) / Math.Max(1.0, relVelClamp), -1.0, 1.0);
        double loadScale = Clamp(Math.Abs(totalTorque) / 50.0, 0.20, 1.0);
        double lockTq = relFrac * maxLockNm * loadScale;
        double cap = Math.Max(maxLockNm * 0.25, Math.Abs(totalTorque) * 0.45);
        lockTq = Clamp(lockTq, -cap, cap);
        tLeft = baseLeft + lockTq;
        tRight = baseRight - lockTq;
    }

    public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);

    public static (double Radius, double Reach) CollisionShape(Car car)
    {
        double ws = Catalog.WorldScale;
        double cr = Clamp(car.Spec.Sy * ws * 0.44, 2.4, 9.8);
        double halfL = Clamp(car.Spec.Sx * ws * 0.48, cr + 1.0, 26.0);
        double reach = Math.Max(0.0, halfL - cr);
        return (cr, reach);
    }

    public static void CollideCar(Run run, Car car, IEffects? fx)
    {
        double ca = Math.Cos(car.A), sa = Math.Sin(car.A);
        var (cr, reach) = CollisionShape(car);
        double halfL = cr + reach;
        Span<double> colPts = [-reach, 0.0, reach];
        double queryPad = Math.Max(40.0, halfL + 16.0);
        // surfaceTypes.xml Car-HardWorld (Elasticity = 0.05, FrictionCoefficient = 0.70) & CarObjWorldCollTorqueScaleYaw = 0.65
        double wallE = ForzaPhysics.Globals.HardWorldElasticity;
        double wallMu = ForzaPhysics.Globals.HardWorldFriction;
        double yawCollScale = ForzaPhysics.Globals.CarWorldCollYawTorqueScale;

        void ResolveWall(double nx, double ny, double pen, double px, double py, int k, int modelIndex)
        {
            car.X += nx * pen; car.Y += ny * pen;
            double vn = car.Vx * nx + car.Vy * ny;
            if (vn >= 0) return;
            double tx = -ny, ty = nx, vt = car.Vx * tx + car.Vy * ty;
            double jn = -(1 + wallE) * vn;
            double jt = Math.Min(Math.Abs(vt) * 0.35, wallMu * jn);
            double newVt = vt - Sign(vt) * jt;
            car.Vx = tx * newVt - nx * vn * wallE;
            car.Vy = ty * newVt - ny * vn * wallE;
            double imp = -vn;
            double cross = ca * ny - sa * nx;
            double lever = (k - 1) != 0 ? (k - 1) : 0.5;
            car.W += Clamp(cross * imp * 0.008 * yawCollScale * lever, -2.2, 2.2);
            if (imp > CollisionCrashImpulse && car.HitT <= 0)
            {
                car.HitT = CollisionHitCooldown; run.Hits++;
                if (run.Sensors is { } sensors)
                {
                    const double u = ForzaPhysics.UnitsPerMeter;
                    sensors.Contact = new(imp / u, (px - nx * cr) / u, (py - ny * cr) / u, nx, ny, k, modelIndex);
                }
                fx?.Crash(car, imp, px - nx * cr, py - ny * cr, modelIndex);
            }
        }

        if (run.World.SanDiego is { } sd)
        {
            int gx0 = Math.Clamp((int)Math.Floor((car.X - queryPad) / SanDiegoMap.SpatialCell), 0, sd.SpW - 1);
            int gx1 = Math.Clamp((int)Math.Floor((car.X + queryPad) / SanDiegoMap.SpatialCell), 0, sd.SpW - 1);
            int gy0 = Math.Clamp((int)Math.Floor((car.Y - queryPad) / SanDiegoMap.SpatialCell), 0, sd.SpH - 1);
            int gy1 = Math.Clamp((int)Math.Floor((car.Y + queryPad) / SanDiegoMap.SpatialCell), 0, sd.SpH - 1);
            for (int gy = gy0; gy <= gy1; gy++)
                for (int gx = gx0; gx <= gx1; gx++)
                {
                    int cell = gy * sd.SpW + gx;
                    for (int j = sd.BldStart[cell]; j < sd.BldStart[cell + 1]; j++)
                    {
                        var b = sd.Buildings[sd.BldItems[j]];
                        double rad = b.HalfW + b.HalfD + halfL + 10.0;
                        if (Math.Abs(car.X - b.X) > rad || Math.Abs(car.Y - b.Y) > rad) continue;
                        double rc = Math.Cos(b.Rot), rs = Math.Sin(b.Rot);
                        for (int k = 0; k < 3; k++)
                        {
                            double px = car.X + ca * colPts[k], py = car.Y + sa * colPts[k];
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
        double objPad = Math.Max(34.0, halfL + 12.0);
        int wgx0 = (int)Math.Floor((car.X - objPad - w.Gx0) / gc), wgx1 = (int)Math.Floor((car.X + objPad - w.Gx0) / gc);
        int wgy0 = (int)Math.Floor((car.Y - objPad - w.Gy0) / gc), wgy1 = (int)Math.Floor((car.Y + objPad - w.Gy0) / gc);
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
                    double ox = w.Ox[o], oy = w.Oy[o], dx0 = ox - car.X, dy0 = oy - car.Y, rr = (double)w.Or[o] + halfL + 4.0;
                    if (dx0 * dx0 + dy0 * dy0 > rr * rr) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        double px = car.X + ca * colPts[k], py = car.Y + sa * colPts[k];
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
