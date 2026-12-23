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

    // 4-wheel Forza Motorsport 4 dynamics & 3D animation state (0=RL, 1=RR, 2=FL, 3=FR)
    public readonly double[] WheelOmega = new double[4];
    public readonly double[] WheelSpin = new double[4];
    public readonly double[] WheelSlip = new double[4]; // per-wheel longitudinal slip ratio |kappa| from tire frame
    public double WheelSteer;      // visual front-wheel steer angle (rad, smoothed at FM4 265 deg/s)
    public double SteerAngle;      // physical front-wheel steer angle (rad, FM4 Normal Steering)
    public double EngineRpm = 900; // true engine RPM from 32-point torque curve & transmission
    public double ShiftCutT;       // FM4 GearShiftTime clutch/ignition cut timer
    public double UpshiftHoldT;    // WOT hysteresis timer preventing upshift/downshift hunting on wide-ratio boxes
    public double Ax, Ay;          // smoothed longitudinal/lateral acceleration (m/s^2) for 4-corner weight transfer
    public double ThrFiltered, BrkFiltered, HbFiltered;

    public static Car Make(string carId, int paint)
    {
        var spec = Catalog.ById[carId];
        return new Car { Spec = spec, PaintIndex = paint < spec.Paints.Count ? paint : 0 };
    }
}

public static class Sim
{
    public const double Dt = 1.0 / 120;
    private const int SubSteps = 3; // 3 * 120 Hz = 360 Hz (matches FM4 CarPhysicsUpdateHz = 359)

    private const double CollisionKnockSpeed = 12;
    private const double CollisionHeavyThreshold = 3.2;
    private const double CollisionCrashImpulse = 25;
    private const double CollisionHitCooldown = 0.25;

    /// <summary>Forza Motorsport 4 wheel-level drive acceleration in world units per second squared (used by dyno UI & tests).</summary>
    public static double DriveForce(CarSpec spec, Dynamics setup, double speed) =>
        DriveForce(spec, setup, speed, false);

    public static double DriveForce(CarSpec spec, Dynamics setup, double speed, bool nitro)
    {
        var fm = ForzaPhysics.For(spec);
        const double U = ForzaPhysics.UnitsPerMeter;
        double vMps = Math.Max(0, speed / U);
        double topMps = fm.EffectiveTopMps(setup) * (nitro ? 1.12 : 1.0);
        if (vMps >= topMps) return 0;

        // Pick best gear at this speed and sample exact 32-point FM4 torque curve
        double rDrive = fm.Drive == ForzaDrive.Fwd ? fm.RadiusFrontM : fm.RadiusRearM;
        double bestWheelForce = 0;
        double effFd = fm.FinalDrive * Math.Min(1.0, fm.SimTopMps / Math.Max(1.0, fm.EffectiveTopMps(setup)));
        int nGears = Math.Clamp((int)fm.NumGears, 2, 7);
        for (int g = 0; g < nGears; g++)
        {
            double ratio = fm.GearRatios[g] * effFd;
            if (ratio <= 0.1) continue;
            double rpm = Math.Max(fm.StallRpm * 1.6, (vMps / Math.Max(0.2, rDrive)) * ratio * (60.0 / Math.Tau));
            if (rpm > fm.RedlineRpm * (nitro ? 1.06 : 1.01)) continue;
            double tq = Math.Max(0, fm.TorqueAtRpm(rpm, setup, nitro));
            double fWheel = tq * ratio * 0.90 / Math.Max(0.2, rDrive);
            if (fWheel > bestWheelForce) bestWheelForce = fWheel;
        }
        return (bestWheelForce / Math.Max(400.0, fm.MassKg)) * U;
    }

    /// <summary>
    /// 1:1 Forza Motorsport 4 360 Hz 4-wheel vehicle dynamics solver consuming gamedb.slt
    /// (503 cars, 32-point torque curves, per-gear ratios, 100-point load-sensitive tire friction curves,
    /// aero downforce/drag, suspension stiffness, LSD/AWD) and PhysicsSettings.ini
    /// (Normal Steering, FrictionTorqueMod, BrakeInputScale, ABS, ControllerDelays, GraphicsSteeringFilter).
    /// </summary>
    public static void StepCar(Run run, Car car, Input input, double dt, IEffects? fx)
    {
        var fm = ForzaPhysics.For(car.Spec);
        var fg = ForzaPhysics.Globals;
        var comp = fm.Compound;
        const double U = ForzaPhysics.UnitsPerMeter;
        const double G = ForzaPhysics.Gravity;

        double rawSteer = Clamp(input.Steer, -1, 1);
        double rawThr = Clamp(input.Thr, 0, 1);
        double rawBrk = Clamp(input.Brk, 0, 1);
        bool rawHb = input.Hb;

        // Surface friction & San Diego terrain elevation/slope
        double surfFric = 1.0;
        double surfRollDrag = 0.010;
        if (run.World.SanDiego is { } sd)
        {
            var sf = sd.SurfaceAt(car.X, car.Y);
            if (sf == SanDiegoSurface.Park) { surfFric = 0.72; surfRollDrag = 0.075; }
            else if (sf == SanDiegoSurface.Water) { surfFric = 0.52; surfRollDrag = 0.22; }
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

        // Nitrous reserve (disabled in pure stock Free Roam so every car is tested strictly stock!)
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

        // Initialize wheel omega cleanly on first step if car starts with velocity (e.g. braking tests)
        if (Math.Abs(vx) > 1.0 && Math.Abs(car.WheelOmega[0]) < 0.01 && Math.Abs(car.WheelOmega[2]) < 0.01)
        {
            double omR = vx / Math.Max(0.2, fm.RadiusRearM);
            double omF = vx / Math.Max(0.2, fm.RadiusFrontM);
            car.WheelOmega[0] = car.WheelOmega[1] = omR;
            car.WheelOmega[2] = car.WheelOmega[3] = omF;
        }

        // Chassis constants (SI)
        double mass = fm.MassKg;
        double wb = fm.WheelbaseM;
        double lf = wb * (1.0 - fm.WeightDistFront); // CG -> front axle (+X)
        double lr = wb * fm.WeightDistFront;         // CG -> rear axle  (-X)
        double tfHalf = fm.TrackFrontM * 0.5;
        double trHalf = fm.TrackRearM * 0.5;
        double tAvg = 0.5 * (fm.TrackFrontM + fm.TrackRearM);
        double cgH = fm.CgHeightM;
        double iz = mass * (0.28 * wb * wb + 0.25 * tAvg * tAvg);

        // Roll stiffness distribution (springs + anti-roll bars -> authentic front/rear understeer-oversteer balance!)
        double kRollF = 0.5 * fm.SpringFrontKNm * 1000.0 * fm.TrackFrontM * fm.TrackFrontM + fm.SwayFront * 320.0;
        double kRollR = 0.5 * fm.SpringRearKNm * 1000.0 * fm.TrackRearM * fm.TrackRearM + fm.SwayRear * 320.0;
        double rollFrontFrac = Clamp(kRollF / Math.Max(1.0, kRollF + kRollR), 0.32, 0.72);

        double rF = fm.RadiusFrontM, rR = fm.RadiusRearM;
        double iWheel = Math.Max(1.0, comp.MomentInertia); // 1.6 kg*m^2 from FM4 List_TireCompound
        double peakAlphaF = comp.PeakSlipAngleDeg(fm.SidewallFrontM, fg);
        double peakAlphaR = comp.PeakSlipAngleDeg(fm.SidewallRearM, fg);
        double peakKappa = comp.PeakSlipRatio();
        double gripMult = surfFric * car.Setup.Grip;
        int nGears = Math.Clamp((int)fm.NumGears, 2, 7);
        double topMps = fm.EffectiveTopMps(car.Setup) * (car.NitroOn ? 1.12 : 1.0);
        double redline = fm.RedlineRpm * (car.NitroOn ? 1.06 : 1.0);
        double stall = Math.Max(750.0, fm.StallRpm);

        // Brake torque capacity per axle from FM4 Brakes table + PhysicsSettings BrakeBiasOffsetRear
        double frontBias = Clamp(fm.BrakeBiasFront - fg.BrakeBiasOffsetRear, 0.45, 0.78);
        double maxBrkTotalN = mass * G * 2.15 * Clamp(fm.BrakeScale / 1.15, 0.75, 1.45) * Math.Max(0.45, fm.BrakeMuScale) * (0.85 + 0.15 * car.Setup.Grip);
        double maxBrkTorqueF = maxBrkTotalN * frontBias * 0.5 * rF;
        double maxBrkTorqueR = maxBrkTotalN * (1.0 - frontBias) * 0.5 * rR;
        double hbTorqueR = maxBrkTotalN * 0.55 * Clamp(fm.HandbrakeBias, 1.0, 2.0) * rR;

        // Precompute corner positions (0=RL, 1=RR, 2=FL, 3=FR)
        ReadOnlySpan<double> wxPos = [-lr, -lr, lf, lf];
        ReadOnlySpan<double> wyPos = [-trHalf, trHalf, -tfHalf, tfHalf];
        ReadOnlySpan<double> wRad = [rR, rR, rF, rF];
        ReadOnlySpan<double> wWid = [fm.WidthRearMm, fm.WidthRearMm, fm.WidthFrontMm, fm.WidthFrontMm];
        ReadOnlySpan<double> wSw = [fm.SidewallRearM, fm.SidewallRearM, fm.SidewallFrontM, fm.SidewallFrontM];
        ReadOnlySpan<double> wPeakA = [peakAlphaR, peakAlphaR, peakAlphaF, peakAlphaF];

        double subDt = dt / SubSteps;
        Span<double> fz = stackalloc double[4];
        Span<double> tDrive = stackalloc double[4];

        for (int step = 0; step < SubSteps; step++)
        {
            // 1. Forza ControllerDelays (PhysicsSettings.ini: Accel=5/s, Brake=20/s, Handbrake=12/s)
            double thrRate = rawThr > car.ThrFiltered ? fg.AccelDelaySpeed * 2.2 : 22.0;
            car.ThrFiltered += (rawThr - car.ThrFiltered) * Math.Min(1.0, subDt * thrRate);
            car.BrkFiltered += (rawBrk - car.BrkFiltered) * Math.Min(1.0, subDt * fg.BrakeDelaySpeed);
            car.HbFiltered += ((rawHb ? 1.0 : 0.0) - car.HbFiltered) * Math.Min(1.0, subDt * fg.HandBrakeDelaySpeed);

            double speedMps = Math.Sqrt(vx * vx + vy * vy);
            double fwdSpeed = Math.Abs(vx);

            // 2. Forza Motorsport 4 Normal Steering (speed-sensitive max-G cap + dynamic rear-slip countersteer!)
            double maxSteerRad = fm.SteerMaxDeg * (Math.PI / 180.0);
            double filtSteerRad = fm.SteerFiltDeg * (Math.PI / 180.0);
            var (dfF, dfR) = fm.DownforceNewtons(fwdSpeed);
            double aeroGripBoost = Math.Max(0.75, 1.0 + (dfF + dfR) / Math.Max(1000.0, mass * G));
            double estPeakMu = comp.SampleLateralMu(peakAlphaF, mass * G * 0.25, fm.WidthFrontMm, fm.SidewallFrontM, fg) * gripMult * aeroGripBoost;
            double maxLatAccel = estPeakMu * G * Math.Max(0.85, fm.SteerMaxG);
            double peakSlipRad = peakAlphaF * (Math.PI / 180.0);

            // At low speed: full SteerMaxAngle (~36-40 deg); at highway speed: smoothly tracks peak tire grip angle!
            double speedSteerCap = fwdSpeed > 3.0
                ? Math.Atan(wb * maxLatAccel / Math.Max(18.0, fwdSpeed * fwdSpeed)) + peakSlipRad * 1.15
                : maxSteerRad;
            double lowBlend = Clamp((fwdSpeed - 4.0) / 14.0, 0, 1);
            double baseCap = maxSteerRad * (1.0 - lowBlend) + Math.Min(filtSteerRad, speedSteerCap) * lowBlend;
            double steerLimit = Math.Min(maxSteerRad, baseCap);

            // Rear slip angle for Forza Normal Steering dynamic countersteer assist (NormRearSlipAngleToCountersteer = 50 deg)
            double vyRear = vy - lr * w;
            double bodySlipRad = vx > 4.0 ? Math.Atan2(vy, vx) : 0.0;
            double rearSlipRad = vx > 4.0 ? Math.Atan2(vyRear, vx) : 0.0;
            double counterAssist = 0.0;
            if (vx > 4.0 && (Math.Abs(rearSlipRad) > 0.025 || Math.Abs(bodySlipRad) > 0.025))
            {
                if (Math.Abs(rawSteer) < 0.08)
                {
                    // Neutral hands-off recovery: steer slightly PAST velocity vector + strong yaw-rate damping
                    // so even high-downforce track prototypes align cleanly back to 0 deg with zero crabbing!
                    counterAssist = Clamp(bodySlipRad * 1.38 - w * 0.34, -maxSteerRad * 0.98, maxSteerRad * 0.98);
                }
                else
                {
                    double csScale = Clamp(Math.Abs(rearSlipRad) / (fg.NormRearSlipAngleToCountersteer * Math.PI / 180.0), 0, 1);
                    double assistWeight = rawSteer * rearSlipRad < 0 ? 0.28 : 0.60;
                    counterAssist = Clamp(rearSlipRad * assistWeight * (0.70 + 0.30 * csScale), -maxSteerRad * 0.85, maxSteerRad * 0.85);
                }
            }

            double desiredSteer = Clamp(rawSteer * steerLimit + counterAssist, -maxSteerRad, maxSteerRad);
            // Rate-limit physical steer angle using FM4 SteerMaxAngVelTurning & SteerAngVelCountersteer
            bool isCounter = Math.Abs(desiredSteer) < Math.Abs(car.SteerAngle) || desiredSteer * car.SteerAngle < 0;
            double rateDegS = isCounter
                ? Math.Max(fm.SteerCounterDegS, fg.SteerCountersteerRateDegS) * 1.65
                : Math.Max(fm.SteerTurnDegS, fg.SteerDynFindPeakRateDegS) * (1.45 - 0.55 * Clamp(fwdSpeed / 55.0, 0, 1));
            double maxDelta = rateDegS * (Math.PI / 180.0) * subDt;
            car.SteerAngle += Clamp(desiredSteer - car.SteerAngle, -maxDelta, maxDelta);

            // Visual front wheel steer smoothed with FM4 GraphicsSteeringFilter (265 deg/s)
            double visMax = fg.GraphicsSteerMaxDegS * (Math.PI / 180.0) * subDt;
            car.WheelSteer += Clamp(car.SteerAngle - car.WheelSteer, -visMax, visMax);

            // 3. 4-Corner Dynamic Normal Loads (static + FM4 aero downforce + longitudinal & lateral weight transfer)
            double fzFrontAxle = Math.Max(mass * G * 0.10, mass * G * fm.WeightDistFront + dfF - mass * car.Ax * cgH / wb);
            double fzRearAxle = Math.Max(mass * G * 0.10, mass * G * (1.0 - fm.WeightDistFront) + dfR + mass * car.Ax * cgH / wb);
            double dFzLatF = mass * car.Ay * cgH * rollFrontFrac / Math.Max(1.0, fm.TrackFrontM);
            double dFzLatR = mass * car.Ay * cgH * (1.0 - rollFrontFrac) / Math.Max(1.0, fm.TrackRearM);
            // Turning RIGHT (Ay > 0) shifts load to LEFT wheels (index 0=RL, 2=FL) and unloads RIGHT wheels (1=RR, 3=FR)!
            double minCorner = mass * G * 0.035;
            fz[0] = Math.Max(minCorner, 0.5 * fzRearAxle + dFzLatR);  // RL
            fz[1] = Math.Max(minCorner, 0.5 * fzRearAxle - dFzLatR);  // RR
            fz[2] = Math.Max(minCorner, 0.5 * fzFrontAxle + dFzLatF); // FL
            fz[3] = Math.Max(minCorner, 0.5 * fzFrontAxle - dFzLatF); // FR

            // 4. Reverse, Clutch, Transmission & Automatic Gearbox (exact FM4 GearRatios, FinalDrive, ShiftTime)
            bool reversing = rawBrk > 0.15 && rawThr < 0.08 && vx < 0.8 && !rawHb;
            double thrEff = reversing ? 0.0 : car.ThrFiltered;
            double brkEff = reversing ? 0.0 : fg.MapBrakeInput(car.BrkFiltered);

            // Driven wheel angular velocity & ground-referenced TCU speed (prevents bogus wheelspin upshifts into 6th!)
            double drivenOmega = fm.Drive switch
            {
                ForzaDrive.Fwd => 0.5 * (car.WheelOmega[2] + car.WheelOmega[3]),
                ForzaDrive.Awd => (1.0 - fm.AwdRearSplit) * 0.5 * (car.WheelOmega[2] + car.WheelOmega[3])
                                  + fm.AwdRearSplit * 0.5 * (car.WheelOmega[0] + car.WheelOmega[1]),
                _ => 0.5 * (car.WheelOmega[0] + car.WheelOmega[1]),
            };
            double rDrive = fm.Drive == ForzaDrive.Fwd ? rF : rR;
            double roadOmega = Math.Max(0, vx) / Math.Max(0.2, rDrive);

            car.Gear = Math.Clamp(car.Gear, 1, nGears);
            double effFd = fm.FinalDrive * Math.Min(1.0, fm.SimTopMps / Math.Max(1.0, fm.EffectiveTopMps(car.Setup)));
            double gRatio = fm.GearRatios[car.Gear - 1] * effFd;
            double tcuRpm = roadOmega * gRatio * (60.0 / Math.Tau);
            double coupledRpm = Math.Abs(drivenOmega) * gRatio * (60.0 / Math.Tau);

            // Automatic upshift & downshift driven by road speed (with FM4 ShiftTime cut & WOT anti-hunt hysteresis)
            if (car.UpshiftHoldT > 0) car.UpshiftHoldT = Math.Max(0, car.UpshiftHoldT - subDt);
            if (car.ShiftCutT > 0) car.ShiftCutT = Math.Max(0, car.ShiftCutT - subDt);
            else if (!reversing)
            {
                if (car.Gear < nGears && tcuRpm >= redline * 0.96 && thrEff > 0.15)
                {
                    car.Gear++;
                    car.ShiftCutT = Math.Clamp(fm.ShiftTimeS, 0.04, 0.16);
                    car.UpshiftHoldT = 0.65;
                    car.ShiftT = 0.10;
                }
                else if (car.Gear > 1 && car.UpshiftHoldT <= 0)
                {
                    double lowerRatio = fm.GearRatios[car.Gear - 2] * effFd;
                    double lowerRpm = roadOmega * lowerRatio * (60.0 / Math.Tau);
                    bool topGearWotLock = car.Gear == nGears && thrEff > 0.65 && vx > topMps * 0.76;
                    if (!topGearWotLock && lowerRpm < redline * 0.80 && (tcuRpm < redline * 0.50 || thrEff > 0.65 && lowerRpm < redline * 0.72))
                    {
                        car.Gear--;
                        car.ShiftCutT = Math.Clamp(fm.ShiftTimeS * 0.65, 0.03, 0.12);
                        car.ShiftT = 0.08;
                    }
                }
                gRatio = fm.GearRatios[car.Gear - 1] * effFd;
                coupledRpm = Math.Abs(drivenOmega) * gRatio * (60.0 / Math.Tau);
            }

            // Launch clutch slip below 35% redline so standing starts pull right in the heart of the torque curve
            bool isTopGear = car.Gear >= nGears;
            double topGearNeededRpm = isTopGear ? (topMps / Math.Max(0.2, rDrive)) * gRatio * (60.0 / Math.Tau) * 1.03 : 0.0;
            double fuelCutRpm = Math.Min(fm.CurveMaxRpm * 0.99, Math.Max(redline * (isTopGear ? (car.NitroOn ? 1.24 : 1.19) : 1.04), topGearNeededRpm));
            double launchTargetRpm = stall + (redline - stall) * (0.58 * thrEff);
            double targetRpm = Math.Max(stall, Math.Max(coupledRpm, launchTargetRpm));
            car.EngineRpm += (Clamp(targetRpm, stall, fuelCutRpm) - car.EngineRpm) * Math.Min(1.0, subDt * 28.0);

            // Engine flywheel torque -> axle drive torque
            double wheelDriveTotal = 0.0;
            if (reversing)
            {
                double revSpeedCap = 18.0; // ~40 mph reverse cap
                if (vx > -revSpeedCap)
                {
                    double revRatio = Math.Abs(fm.ReverseRatio) * fm.FinalDrive;
                    double revTq = fm.TorqueAtRpm(Math.Max(stall * 1.5, Math.Abs(drivenOmega) * revRatio * (60.0 / Math.Tau)), car.Setup, false);
                    wheelDriveTotal = -Math.Max(0, revTq) * revRatio * 0.62 * rawBrk;
                }
            }
            else if (car.ShiftCutT <= 0 && !rawHb)
            {
                double engTq = fm.TorqueAtRpm(car.EngineRpm, car.Setup, car.NitroOn, isTopGear);
                double netTq = thrEff > 0.02
                    ? Math.Max(0, engTq) * thrEff
                    : -0.09 * fm.TorqueScaleNm * Clamp((car.EngineRpm - stall) / Math.Max(1000.0, redline - stall), 0, 1);
                // Forza launch traction modulation on straight-line mash (keeps driven tires near peak slip ~0.16 instead of 100% burnout,
                // while easing off when steering so RWD powerslides still break traction cleanly!)
                double drivenSlip = (drivenOmega * rDrive - vx) / Math.Max(Math.Abs(vx), 2.0);
                double straightness = 1.0 - Clamp(Math.Abs(rawSteer) * 0.85, 0, 0.75);
                if (netTq > 0 && drivenSlip > peakKappa * 1.35)
                {
                    double tcsCut = Clamp((drivenSlip - peakKappa * 1.35) / Math.Max(0.12, peakKappa * 2.2), 0, 0.78) * straightness;
                    netTq *= 1.0 - tcsCut;
                }
                // Soft electronic top-speed governor matching FM4 SimTopSpeed cleanly
                if (vx > topMps * 0.97 && netTq > 0)
                    netTq *= Clamp((topMps * 1.008 - vx) / Math.Max(1.0, topMps * 0.038), 0, 1);
                // Ease rear drive torque during hands-off high-slip recovery so ultra-lightweight prototypes settle cleanly
                if (Math.Abs(rawSteer) < 0.08 && Math.Abs(bodySlipRad) > 0.16 && netTq > 0)
                    netTq *= Clamp(1.0 - (Math.Abs(bodySlipRad) - 0.16) * 2.2, 0.15, 1.0);
                wheelDriveTotal = netTq * gRatio * 0.94;
            }

            // Distribute drive torque across wheels with FM4 Drivetrain & LSD differential
            tDrive.Clear();
            if (fm.Drive == ForzaDrive.Fwd)
            {
                SplitLsd(wheelDriveTotal, car.WheelOmega[2], car.WheelOmega[3], fm.LsdFrontAcc, 0.15, out tDrive[2], out tDrive[3]);
            }
            else if (fm.Drive == ForzaDrive.Awd)
            {
                double rearShare = Clamp(fm.AwdRearSplit, 0.25, 0.85);
                SplitLsd(wheelDriveTotal * (1.0 - rearShare), car.WheelOmega[2], car.WheelOmega[3], fm.LsdFrontAcc, 0.15, out tDrive[2], out tDrive[3]);
                SplitLsd(wheelDriveTotal * rearShare, car.WheelOmega[0], car.WheelOmega[1], fm.LsdRearAcc, fm.LsdRearDec, out tDrive[0], out tDrive[1]);
            }
            else
            {
                SplitLsd(wheelDriveTotal, car.WheelOmega[0], car.WheelOmega[1], fm.LsdRearAcc, fm.LsdRearDec, out tDrive[0], out tDrive[1]);
            }

            // 5. Evaluate all 4 Forza Motorsport 4 load-sensitive tires (exact friction circle + wheel spin integration)
            double sumFx = 0, sumFy = 0, sumMz = 0;
            double absSteerFrac = Clamp(Math.Abs(car.SteerAngle) / Math.Max(0.1, maxSteerRad), 0, 1);
            // FM4 ABS slip ceiling scales down as you steer (NoABSSlipDefFrontNoSteer=1.0 -> FullSteer=0.71) so trail braking stays steerable!
            double absTargetKappa = peakKappa * (fg.NoAbsSlipFrontNoSteer * (1.0 - absSteerFrac) + fg.NoAbsSlipFrontFullSteer * absSteerFrac) * 1.05;

            for (int i = 0; i < 4; i++)
            {
                bool isFront = i >= 2;
                double delta = isFront ? car.SteerAngle : 0.0;
                double cd = Math.Cos(delta), sdA = Math.Sin(delta);

                // Hub velocity in body frame: vx_i = vx - w * y_i, vy_i = vy + w * x_i
                double vxh = vx - w * wyPos[i];
                double vyh = vy + w * wxPos[i];
                // Project into tire frame
                double vLong = vxh * cd + vyh * sdA;
                double vLat = -vxh * sdA + vyh * cd;

                double rW = wRad[i];
                double omega = car.WheelOmega[i];
                double vWheel = omega * rW;

                // Regularized slip ratio & slip angle (unconditionally stable down to v = 0 m/s!)
                double vDenomLon = Math.Max(Math.Abs(vLong), 1.8);
                double kappa = Clamp((vWheel - vLong) / vDenomLon, -comp.MaxSlipLon, comp.MaxSlipLon);
                car.WheelSlip[i] = Math.Abs(kappa);
                double vDenomLat = Math.Max(Math.Abs(vLong), 1.5);
                double alphaDeg = Math.Atan2(vLat, vDenomLat) * (180.0 / Math.PI);
                // Smooth low-speed lateral fade to prevent micro-jitter at rest
                double latActive = Clamp(speedMps / 0.6, 0, 1);

                // Exact Forza combined-slip friction ellipse
                double sLon = kappa / Math.Max(0.05, peakKappa);
                double sLat = (alphaDeg / Math.Max(2.0, wPeakA[i])) * latActive;
                double sMag = Math.Sqrt(sLon * sLon + sLat * sLat);

                double fLong = 0, fLat = 0;
                if (sMag > 1e-4)
                {
                    double effAlpha = Math.Min(comp.MaxSlipLatDeg, sMag * wPeakA[i]);
                    double effKappa = Math.Min(comp.MaxSlipLon, sMag * peakKappa);
                    double muLat = comp.SampleLateralMu(effAlpha, fz[i], wWid[i], wSw[i], fg) * gripMult;
                    double muLon = comp.SampleLongitudinalMu(effKappa, fz[i], wWid[i], sLon >= 0, speedMps) * gripMult * (sLon < 0 ? fm.BrakeMuScale : 1.0);
                    fLong = (sLon / sMag) * muLon * fz[i];
                    fLat = -(sLat / sMag) * muLat * fz[i];
                }

                // Low-speed viscous micro-damping so stationary car comes cleanly to zero
                if (speedMps < 1.2 && thrEff < 0.02 && !reversing)
                {
                    fLong -= vLong * mass * 0.8;
                    fLat -= vLat * mass * 0.8;
                }

                // Transform tire force back to body frame
                double fxB = fLong * cd - fLat * sdA;
                double fyB = fLong * sdA + fLat * cd;
                sumFx += fxB;
                sumFy += fyB;
                sumMz += wxPos[i] * fyB - wyPos[i] * fxB;

                // Wheel brake torque + Forza ABS slip control + rear handbrake lock
                double tBrake = (isFront ? maxBrkTorqueF : maxBrkTorqueR) * brkEff;
                if (tBrake > 0 && Math.Abs(kappa) > absTargetKappa && vLong > 2.5)
                    tBrake *= Clamp(1.0 - (Math.Abs(kappa) - absTargetKappa) / Math.Max(0.05, absTargetKappa), 0.12, 1.0);
                if (!isFront && car.HbFiltered > 0.05)
                    tBrake += hbTorqueR * car.HbFiltered;

                // Integrate wheel angular velocity including reflected engine/flywheel inertia (I_eng * gearRatio^2)
                bool isDriven = fm.Drive == ForzaDrive.Awd || (fm.Drive == ForzaDrive.Fwd ? isFront : !isFront);
                double iReflected = isDriven ? Math.Min(28.0, Math.Max(0.15, fm.EngineInertia) * 0.5 * gRatio * gRatio) : 0.0;
                double iEff = iWheel + iReflected;
                double netWheelTq = tDrive[i] - fLong * rW;
                double newOmega = omega + (netWheelTq / iEff) * subDt;
                // Apply brake torque strictly opposing rotation (never flips wheel backward on its own!)
                if (tBrake > 0)
                {
                    double maxStop = (tBrake / iWheel) * subDt;
                    if (Math.Abs(newOmega) <= maxStop) newOmega = 0;
                    else newOmega -= Sign(newOmega) * maxStop;
                }
                // Mild standstill damping only (chassis rolling resistance is already applied via fRoll!)
                if (speedMps < 1.0 && thrEff < 0.02 && !reversing)
                    newOmega *= Math.Max(0, 1.0 - 4.0 * subDt);
                // Clamp wheel spin to realistic envelope (including top-gear over-redline fuel cut!)
                double gearMaxOm = isDriven && !reversing ? fuelCutRpm / (Math.Max(0.5, gRatio) * (60.0 / Math.Tau)) : (topMps * 1.35) / Math.Max(0.2, rW);
                double maxOm = Math.Min((topMps * 1.35) / Math.Max(0.2, rW), Math.Max(gearMaxOm, Math.Abs(vLong) / Math.Max(0.2, rW) * 1.25));
                car.WheelOmega[i] = Clamp(newOmega, -maxOm * 0.4, maxOm);
                car.WheelSpin[i] = (car.WheelSpin[i] + car.WheelOmega[i] * subDt) % Math.Tau;
            }

            // 6. Forza Aero Drag + Rolling Resistance + San Diego Hill Grade
            double fAero = fm.AeroDragNewtons(speedMps);
            double fRoll = surfRollDrag * mass * G * Clamp(speedMps / 0.5, 0, 1);
            double fResist = fAero + fRoll;
            if (speedMps > 1e-4)
            {
                sumFx -= fResist * (vx / speedMps);
                sumFy -= fResist * (vy / speedMps);
            }
            // Hill grade pull
            sumFx -= mass * G * Math.Sin(car.SlopePitch) * 0.45;

            // 7. Forza Motorsport 4 FrictionTorqueMod yaw stability (PhysicsSettings.ini: TurnScale1=0.80, StraightenScale1=0.95)
            double slipAng = speedMps > 1.5 ? Math.Atan2(vy, Math.Max(1.5, Math.Abs(vx))) : 0;
            double cosYaw = Math.Cos(slipAng);
            double fModT = Clamp((0.996194 - cosYaw) / (0.996194 - 0.961261), 0, 1);
            bool turningFurther = w * (-slipAng) > 0; // yaw increasing slip angle
            double fModScale = turningFurther
                ? 0.95 + (fg.FrictionTorqueTurnScale1 - 0.95) * fModT
                : 1.0 + (fg.FrictionTorqueStraightenScale1 - 1.0) * fModT;
            // Mild yaw angular damping matching tire pneumatic trail & chassis aero yaw stability;
            // reinforce damping during hands-off recovery so high-downforce track prototypes never snap-spin
            double neutralRecoverDamp = Math.Abs(rawSteer) < 0.08 && !rawHb && Math.Abs(slipAng) > 0.08
                ? 2.4 * Clamp((Math.Abs(slipAng) - 0.08) / 0.35, 0, 1)
                : 0.0;
            double yawDampTorque = -w * iz * (0.45 + 0.35 * Clamp(speedMps / 40.0, 0, 1) + neutralRecoverDamp);
            double alphaZ = (sumMz * fModScale + yawDampTorque) / iz;

            // 8. Integrate body velocities (including rotating-frame Coriolis coupling: dvx/dt = ax + w*vy, dvy/dt = ay - w*vx!)
            double ax = sumFx / mass;
            double ay = sumFy / mass;
            double vxNext = vx + (ax + w * vy) * subDt;
            double vyNext = vy + (ay - w * vx) * subDt;
            double wNext = w + alphaZ * subDt;

            // Hard stop snap when parked with brakes held
            if (speedMps < 0.25 && thrEff < 0.02 && !reversing && (brkEff > 0.05 || rawHb))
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

            // Smooth physical accelerations for weight transfer & suspension pitch/roll
            car.Ax += (ax - car.Ax) * Math.Min(1.0, subDt * 18.0);
            car.Ay += (ay - car.Ay) * Math.Min(1.0, subDt * 18.0);
        }

        // Write final world-unit velocities & collide with Forza Car-HardWorld barrier physics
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

        // Suspension body pitch & roll driven by real physical (Ax, Ay) and FM4 Spring/Bump/Rebound stiffness!
        double avgSpring = 0.5 * (fm.SpringFrontKNm + fm.SpringRearKNm);
        double springScale = Clamp(55.0 / Math.Max(20.0, avgSpring), 0.55, 1.45) / car.Setup.Spring;
        double dampRate = Clamp(8.5 * (0.5 * (fm.BumpFrontKNsm + fm.ReboundFrontKNsm) / 5.5), 6.0, 14.0) / car.Setup.Rebound;
        // Positive Pitch = nose dive (braking Ax < 0); positive Roll = right side dips (turning left Ay < 0)
        double targetPitch = Clamp(-car.Ax * 0.0052 * springScale * (cgH / 0.52), -0.095, 0.095);
        double targetRoll = Clamp(-car.Ay * 0.0068 * springScale * (cgH / 0.52), -0.11, 0.11);
        car.Pitch += (targetPitch - car.Pitch) * Math.Min(1, dt * dampRate);
        car.Roll += (targetRoll - car.Roll) * Math.Min(1, dt * dampRate);

        // Normalized RPM [0.20..1.0] for HUD tach & audio engine
        car.ShiftT = Math.Max(0, car.ShiftT - dt);
        double rpmNorm = Clamp(0.20 + 0.80 * (car.EngineRpm - stall) / Math.Max(1000.0, redline - stall), 0.20, 1.0);
        car.Rpm += (rpmNorm - car.Rpm) * Math.Min(1, dt * 16.0);
    }

    private static void SplitLsd(double totalTorque, double omLeft, double omRight, double accLock, double decLock, out double tLeft, out double tRight)
    {
        double half = totalTorque * 0.5;
        double lockFrac = totalTorque >= 0 ? accLock : decLock;
        double diffBias = Clamp((omRight - omLeft) * lockFrac * 18.0, -Math.Abs(half) * 0.45, Math.Abs(half) * 0.45);
        tLeft = half + diffBias;
        tRight = half - diffBias;
    }

    public static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);

    public static void CollideCar(Run run, Car car, IEffects? fx)
    {
        double ca = Math.Cos(car.A), sa = Math.Sin(car.A);
        // Scale collision capsule directly from actual rendered vehicle dimensions (15u bikes -> 48u F-350 trucks)
        double ws = Catalog.WorldScale;
        double cr = Clamp(car.Spec.Sy * ws * 0.44, 2.4, 9.8);
        double halfL = Clamp(car.Spec.Sx * ws * 0.48, cr + 1.0, 26.0);
        double reach = Math.Max(0.0, halfL - cr);
        Span<double> colPts = [-reach, 0.0, reach];
        double queryPad = Math.Max(40.0, halfL + 16.0);
        // Forza Motorsport 4 surfaceTypes.xml Car-HardWorld (Elasticity = 0.05, FrictionCoefficient = 0.70)
        double wallE = ForzaPhysics.Globals.HardWorldElasticity;
        double wallMu = ForzaPhysics.Globals.HardWorldFriction;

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
            car.W += Clamp(cross * imp * 0.008 * lever, -2.2, 2.2);
            if (imp > CollisionCrashImpulse && car.HitT <= 0)
            {
                car.HitT = CollisionHitCooldown; run.Hits++;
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
