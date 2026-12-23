using System.Reflection;
using System.Text;
using static Racer.Core.Mathx;

namespace Racer.Core;

public enum ForzaDrive : byte { Rwd = 0, Fwd = 1, Awd = 2 }

/// <summary>
/// Global physics constants extracted from Forza Motorsport 4 PhysicsSettings.ini and surfaceTypes.xml.
/// Every loaded field is consumed by <see cref="ForzaPhysics"/> or <see cref="Sim"/>.
/// </summary>
public sealed class ForzaGlobals
{
    public float PhysicsUpdateHz;
    public float BrakeBiasOffsetRear;
    public float NoAbsSlipFrontNoSteer;
    public float NoAbsSlipFrontFullSteer;
    public float NoAbsSlipRearNoSteer;
    public float NoAbsSlipRearFullSteer;
    public float NormRearSlipAngleToCountersteer;
    public float SteerCountersteerRateDegS;
    public float SteerDynFindPeakRateDegS;
    public float SteerSpeedSensitiveMinMaxDeg;
    public float BrakeInput2;
    public float BrakeOutput1;
    public float BrakeOutput2;
    public float BrakeOutput3;
    public float AccelDelaySpeed;
    public float BrakeDelaySpeed;
    public float HandBrakeDelaySpeed;
    public float TireSidewall0;
    public float TireSidewall1;
    public float TireSidewallScale0;
    public float TireSidewallScale1;
    public float TireClampHeavyPeakSALow;
    public float TireClampHeavyPeakSAHigh;
    public float GraphicsSteerMaxDegS;
    public float FrictionTorqueMass0Kg;
    public float FrictionTorqueMass1Kg;
    public float FrictionTorqueCosYaw0;
    public float FrictionTorqueCosYaw1;
    public float FrictionTorqueTurnScale0;
    public float FrictionTorqueTurnScale1;
    public float FrictionTorqueStraightenScale0;
    public float FrictionTorqueStraightenScale1;
    public float FrictionTorqueTurnClampLight0;
    public float FrictionTorqueTurnClampLight1;
    public float FrictionTorqueTurnClampHeavy0;
    public float FrictionTorqueTurnClampHeavy1;
    public float FrictionTorqueStraightenClampLight0;
    public float FrictionTorqueStraightenClampLight1;
    public float FrictionTorqueStraightenClampHeavy0;
    public float FrictionTorqueStraightenClampHeavy1;
    public float FullThrottleShiftDownSafetyScale;
    public float HighSpeedDragSpeed0Mps;
    public float HighSpeedDragSpeed1Mps;
    public float HighSpeedDragScale0;
    public float HighSpeedDragScale1;
    public float HardWorldFriction;
    public float HardWorldElasticity;
    public float CarWorldCollYawTorqueScale;
    public float GrassFrictionScale;
    public float GrassPeakSADeg;

    /// <summary>Forza Motorsport 4 BrakeInputScale piecewise curve (PhysicsSettings.ini).</summary>
    public double MapBrakeInput(double raw)
    {
        double x = Clamp(raw, 0, 1);
        if (x <= 0.001) return x / 0.001 * BrakeOutput1;
        if (x <= BrakeInput2) return BrakeOutput1 + (x - 0.001) / Math.Max(1e-4, BrakeInput2 - 0.001) * (BrakeOutput2 - BrakeOutput1);
        return BrakeOutput2 + (x - BrakeInput2) / Math.Max(1e-4, 1.0 - BrakeInput2) * (BrakeOutput3 - BrakeOutput2);
    }

    /// <summary>High-speed aerodynamic drag ramp above 119.3 m/s (PhysicsSettings.ini HighSpeedDrag*).</summary>
    public double HighSpeedDragMultiplier(double speedMps)
    {
        double t = Clamp((speedMps - HighSpeedDragSpeed0Mps) / Math.Max(0.1, HighSpeedDragSpeed1Mps - HighSpeedDragSpeed0Mps), 0, 1);
        return HighSpeedDragScale0 + (HighSpeedDragScale1 - HighSpeedDragScale0) * t;
    }

    /// <summary>Mass- and yaw-interpolated FrictionTorqueMod yaw-torque clamp in N*m (FM4 100 N*m units from PhysicsSettings.ini).</summary>
    public double FrictionTorqueClampNm(double massKg, double yawFrac, bool turningFurther)
    {
        double m = Clamp((massKg - FrictionTorqueMass0Kg) / Math.Max(100.0, FrictionTorqueMass1Kg - FrictionTorqueMass0Kg), 0, 1);
        double light = turningFurther
            ? FrictionTorqueTurnClampLight0 + (FrictionTorqueTurnClampLight1 - FrictionTorqueTurnClampLight0) * yawFrac
            : FrictionTorqueStraightenClampLight0 + (FrictionTorqueStraightenClampLight1 - FrictionTorqueStraightenClampLight0) * yawFrac;
        double heavy = turningFurther
            ? FrictionTorqueTurnClampHeavy0 + (FrictionTorqueTurnClampHeavy1 - FrictionTorqueTurnClampHeavy0) * yawFrac
            : FrictionTorqueStraightenClampHeavy0 + (FrictionTorqueStraightenClampHeavy1 - FrictionTorqueStraightenClampHeavy0) * yawFrac;
        return (light + (heavy - light) * m) * 100.0;
    }
}

/// <summary>100-sample Forza 4 tire friction curve extracted from gamedb.slt List_TireFrictionCurve.</summary>
public sealed class ForzaTireCurve
{
    public readonly float Scale;
    public readonly float[] Samples;
    public readonly double PeakIndexNorm;
    public readonly double PeakValue;

    public ForzaTireCurve(float scale, float[] samples)
    {
        Scale = scale;
        Samples = samples;
        double best = 0; int bestI = 10;
        for (int i = 0; i < samples.Length; i++)
            if (samples[i] > best) { best = samples[i]; bestI = i; }
        PeakValue = best * scale;
        PeakIndexNorm = (double)bestI / Math.Max(1, samples.Length - 1);
    }

    public double Sample(double normSlip)
    {
        double u = Clamp(normSlip, 0, 1) * (Samples.Length - 1);
        int i0 = (int)u;
        int i1 = Math.Min(Samples.Length - 1, i0 + 1);
        double f = u - i0;
        return (Samples[i0] * (1.0 - f) + Samples[i1] * f) * Scale;
    }
}

/// <summary>
/// Load-sensitive Forza 4 tire compound combining light/heavy load curves, width scaling,
/// 21-point camber affect curves (lat &amp; lon), 11-point low-speed friction curve, and sidewall stiffness.
/// </summary>
public sealed class ForzaTireCompound
{
    // Reference-only TorqueFree assist multipliers from List_TireCompound (unused in normal simulation)
    public float LatScale, BrakeScale, AccelScale0, AccelScale1, AccelSpeed0, AccelSpeed1;
    // Active simulation parameters from List_TireCompound & List_TireAffectCurve
    public float MomentInertia, Width0Mm, Width1Mm, WidthScale0, WidthScale1;
    public float MaxSlipLatDeg, MaxSlipLon, MinLoadKgf, MaxLoadKgf, LoadClampKgf;
    public float SpeedFricMinMps, SpeedFricMaxMps;
    public float[] CamberLatCurve = new float[21];
    public float[] CamberLonCurve = new float[21];
    public float[] SpeedFricCurve = new float[11];
    public ForzaTireCurve LatLight = null!, LatHeavy = null!;
    public ForzaTireCurve LonLight = null!, LonHeavy = null!;

    private static double SampleUniform(float[] samples, double x, double minX, double maxX)
    {
        double u = Clamp((x - minX) / Math.Max(1e-4, maxX - minX), 0, 1) * (samples.Length - 1);
        int i0 = (int)u;
        int i1 = Math.Min(samples.Length - 1, i0 + 1);
        double f = u - i0;
        return samples[i0] * (1.0 - f) + samples[i1] * f;
    }

    public double WidthFactor(double widthMm)
    {
        double t = Clamp((widthMm - Width0Mm) / Math.Max(1.0, Width1Mm - Width0Mm), 0, 1);
        return WidthScale0 + (WidthScale1 - WidthScale0) * t;
    }

    public double LoadBlend(double loadN)
    {
        double kgf = Clamp(loadN / ForzaPhysics.Gravity, MinLoadKgf, LoadClampKgf);
        return Clamp((kgf - MinLoadKgf) / Math.Max(100.0, MaxLoadKgf - MinLoadKgf), 0, 1);
    }

    public double SidewallSlipScale(double sidewallM, ForzaGlobals g)
    {
        double t = Clamp((sidewallM - g.TireSidewall0) / Math.Max(1e-4, g.TireSidewall1 - g.TireSidewall0), 0, 1);
        return g.TireSidewallScale0 + (g.TireSidewallScale1 - g.TireSidewallScale0) * t;
    }

    /// <summary>Evaluates the extracted 21-sample List_TireAffectCurve camber curve (-10..+10 deg).</summary>
    public double CamberFactor(double camberDeg, bool lateral) =>
        SampleUniform(lateral ? CamberLatCurve : CamberLonCurve, camberDeg, -10.0, 10.0);

    /// <summary>Evaluates the extracted 11-sample List_TireAffectCurve low-speed friction boost (0..1.5 m/s).</summary>
    public double LowSpeedFrictionFactor(double speedMps) =>
        SampleUniform(SpeedFricCurve, speedMps, SpeedFricMinMps, SpeedFricMaxMps);

    public double BasePeakLatNorm() => 0.5 * (LatLight.PeakIndexNorm + LatHeavy.PeakIndexNorm);
    public double BasePeakLonNorm() => 0.5 * (LonLight.PeakIndexNorm + LonHeavy.PeakIndexNorm);

    public double PeakSlipAngleDeg(double sidewallM, ForzaGlobals g)
    {
        double basePeak = BasePeakLatNorm() * MaxSlipLatDeg;
        return Clamp(basePeak * SidewallSlipScale(sidewallM, g), g.TireClampHeavyPeakSALow, g.TireClampHeavyPeakSAHigh);
    }

    public double PeakSlipRatio() => Math.Max(0.06, BasePeakLonNorm() * MaxSlipLon);

    public double PeakSlipRatio(double sidewallM, ForzaGlobals g) =>
        Clamp(PeakSlipRatio() * (0.85 + 0.15 * SidewallSlipScale(sidewallM, g)), 0.06, 0.30);

    /// <summary>
    /// Samples lateral friction coefficient in normalized slip-peak coordinates (<paramref name="normSlipMag"/> = 1 at peak).
    /// Evaluating in peak-normalized coordinates preserves surface/sidewall peak shifts (e.g. Grass 20 deg) without cancellation.
    /// </summary>
    public double SampleLateralMuNormalized(double normSlipMag, double loadN, double widthMm, double camberDeg = 0)
    {
        double norm = Clamp(normSlipMag * BasePeakLatNorm(), 0, 1);
        double lb = LoadBlend(loadN);
        double mu = LatLight.Sample(norm) * (1.0 - lb) + LatHeavy.Sample(norm) * lb;
        return mu * WidthFactor(widthMm) * CamberFactor(camberDeg, true);
    }

    /// <summary>Convenience wrapper evaluating lateral friction at a physical slip angle in degrees.</summary>
    public double SampleLateralMu(double absSlipDeg, double loadN, double widthMm, double sidewallM, ForzaGlobals g, double camberDeg = 0, double surfacePeakMinDeg = 0)
    {
        double peakDeg = Math.Max(surfacePeakMinDeg, PeakSlipAngleDeg(sidewallM, g));
        return SampleLateralMuNormalized(absSlipDeg / Math.Max(2.0, peakDeg), loadN, widthMm, camberDeg);
    }

    /// <summary>
    /// Samples longitudinal friction coefficient in normalized slip-peak coordinates (<paramref name="normSlipMag"/> = 1 at peak).
    /// </summary>
    public double SampleLongitudinalMuNormalized(double normSlipMag, double loadN, double widthMm, double camberDeg = 0)
    {
        double norm = Clamp(normSlipMag * BasePeakLonNorm(), 0, 1);
        double lb = LoadBlend(loadN);
        double mu = LonLight.Sample(norm) * (1.0 - lb) + LonHeavy.Sample(norm) * lb;
        return mu * WidthFactor(widthMm) * CamberFactor(camberDeg, false);
    }

    /// <summary>Convenience wrapper evaluating longitudinal friction at a physical slip ratio.</summary>
    public double SampleLongitudinalMu(double absSlipRatio, double loadN, double widthMm, double sidewallM, ForzaGlobals g, double camberDeg = 0)
    {
        double peakK = PeakSlipRatio(sidewallM, g);
        return SampleLongitudinalMuNormalized(absSlipRatio / Math.Max(0.05, peakK), loadN, widthMm, camberDeg);
    }
}

/// <summary>Forza Motorsport 4 vehicle physics specification extracted from Disc 1 gamedb.slt.</summary>
public sealed class ForzaVehicle
{
    public string Media = "";
    public ushort Id, Year;
    public byte ClassId, NumGears, CompoundIdx;
    public ForzaDrive Drive;

    // Chassis & tires
    public float MassKg, WeightDistFront, WheelbaseM, TrackFrontM, TrackRearM, CgHeightM;
    public float RadiusFrontM, RadiusRearM, WidthFrontMm, WidthRearMm, SidewallFrontM, SidewallRearM;
    public float FrontFrictionScale, RearFrictionScale, StaticCamberFrontDeg, StaticCamberRearDeg;
    // Aero (inferred FM4 unit: lbf @ 100 mph, including stock RearWing & FrontBumper List_AeroPhysics + LateralDrag)
    public float AeroDrag, DownforceFrontLbf100, DownforceRearLbf100, AeroLatDragFront, AeroLatDragRear;
    // Steering (Forza Normal Steering parameters)
    public float SteerMaxDeg, SteerFiltDeg, SteerTurnDegS, SteerCounterDegS, SteerMaxG;
    // Transmission & Engine (up to 8 forward gears, stock+FI+hybrid torque curve, GameTorqueScale)
    public float FinalDrive, ShiftTimeS, ClutchInTimeS, ClutchOutTimeS, ReverseRatio;
    public float[] GearRatios = new float[8];
    public float RedlineRpm, StallRpm, StartRpm, CurveMaxRpm, TorqueScaleNm, GameTorqueScale, ZeroThrottleTorqueNm, EngineInertia;
    public float[] TorqueCurve = new float[64];
    // Brakes, ABS, Suspension, Swaybars, Front/Center/Rear Differential
    public float BrakeFrontSize, BrakeRearSize, BrakeFrontPistons, BrakeRearPistons;
    public float BrakeScale, BrakeBiasFront, HandbrakeBias, AbsReleasePoint, AbsDurationS;
    public float AbsRelFrontNoSteer, AbsRelFrontFullSteer, AbsRelRearNoSteer, AbsRelRearFullSteer;
    public float SpringFrontKNm, SpringRearKNm, BumpFrontKNsm, BumpRearKNsm, ReboundFrontKNsm, ReboundRearKNsm;
    public float SwayFront, SwayRear;
    public float LsdFrontAcc, LsdRearAcc, LsdRearDec, LsdCenterAcc, LsdCenterDec, LsdRelVelClamp, AwdRearSplit;
    // Turn 10 gamedb Sim* benchmark targets
    public float SimTopMps, Sim0To60S, Sim0To100S, SimQuarterS, SimQuarterMps;
    public float SimBrake60M, SimBrake100M, SimLat60G, SimLat120G, SimPeakKw, SimPeakTorqueNm, PI;

    public ForzaTireCompound Compound => ForzaPhysics.Compounds[CompoundIdx];

    /// <summary>Normalized front weight fraction (guards corrupt DB rows such as BEN_8Litre_31 with WeightDistribution=0).</summary>
    public double NormalizedWeightDistFront => WeightDistFront is > 0.15f and < 0.85f ? WeightDistFront : 0.50;

    /// <summary>Governor speed ceiling in m/s (final-drive dial changes gearing rather than governor/aero ceiling).</summary>
    public double GovernorTopMps(Dynamics setup, bool nitro = false)
    {
        double pScale = Math.Pow(Math.Max(0.75, setup.Power), 1.0 / 3.0);
        double govLimit = Math.Abs(setup.FinalDriveScale - 1.0) > 1e-4 ? 1.0 : setup.Limit;
        double lScale = 0.65 + 0.35 * govLimit;
        return SimTopMps * pScale * lScale * (nitro ? 1.12 : 1.0);
    }

    /// <summary>Effective final drive ratio shared by Sim.StepCar (forward &amp; reverse) and Sim.DriveForce.</summary>
    public double EffectiveFinalDrive(Dynamics setup)
    {
        double fdScale = Math.Clamp(setup.FinalDriveScale > 0 ? setup.FinalDriveScale : 1.0, 0.5, 2.0);
        // GovernorTopMps already neutralizes gearing-derived Limit when FinalDriveScale != 1, so upgrade stretch is independent of the final-drive dial
        double baseGovTop = GovernorTopMps(setup, false);
        double upgradeStretch = Math.Min(1.0, SimTopMps / Math.Max(1.0, baseGovTop));
        return FinalDrive * fdScale * upgradeStretch;
    }

    /// <summary>Shared top-speed governor torque taper (99.5%..102% of GovernorTopMps) used by Sim.StepCar and Sim.DriveForce.</summary>
    public double TopSpeedGovernorScale(double speedMps, Dynamics setup, bool nitro = false)
    {
        double topMps = GovernorTopMps(setup, nitro);
        if (speedMps <= topMps * 0.995) return 1.0;
        return Clamp((topMps * 1.02 - speedMps) / Math.Max(1.0, topMps * 0.025), 0.0, 1.0);
    }

    /// <summary>Effective tach/shift redline RPM shared by Sim.StepCar and Sim.DriveForce.</summary>
    public double EffectiveRedlineRpm(bool nitro) => RedlineRpm * (nitro ? 1.06 : 1.0);

    /// <summary>Over-redline fuel-cut RPM shared by Sim.StepCar and Sim.DriveForce.</summary>
    public double FuelCutRpm(bool topGear, bool nitro)
    {
        double cutMult = topGear ? (nitro ? 1.24 : 1.20) : (nitro ? 1.09 : 1.03);
        return Math.Min(CurveMaxRpm, RedlineRpm * cutMult);
    }

    /// <summary>
    /// Shared rev-limiter ceiling for a specific gear: preserves stock top-gear over-rev needed to hit SimTopMps
    /// without artificially extending the engine rev limit when the user shortens FinalDriveScale (&gt; 1).
    /// </summary>
    public double GearRevCutRpm(int gearIndex, int nGears, Dynamics setup, bool nitro = false)
    {
        bool isTop = gearIndex >= nGears - 1;
        double baseCut = FuelCutRpm(isTop, nitro);
        if (!isTop) return baseCut;
        double fdScale = Math.Clamp(setup.FinalDriveScale > 0 ? setup.FinalDriveScale : 1.0, 0.5, 2.0);
        double baseGovTop = GovernorTopMps(setup, false);
        double upgradeStretch = Math.Min(1.0, SimTopMps / Math.Max(1.0, baseGovTop));
        double unshortenedFd = FinalDrive * Math.Min(1.0, fdScale) * upgradeStretch;
        double topRatio = GearRatios[gearIndex] * unshortenedFd;
        double rDrive = Drive == ForzaDrive.Fwd ? RadiusFrontM : RadiusRearM;
        double neededRpm = (GovernorTopMps(setup, nitro) / Math.Max(0.2, rDrive)) * topRatio * (60.0 / Math.Tau) * 1.03;
        return Math.Min(CurveMaxRpm, Math.Max(baseCut, neededRpm));
    }

    /// <summary>
    /// True when upshifting from <paramref name="gearIndex"/> into an overdrive next gear at WOT would decelerate
    /// the car (next-gear thrust &lt; road resistance while current gear still produces more thrust).
    /// Shared identically by Sim.StepCar, AutoWotGearIndex, and SolveWotTerminal.
    /// </summary>
    public bool ShouldHoldGearOverdrive(int gearIndex, double speedMps, Dynamics setup, bool nitro = false)
    {
        int nGears = Math.Clamp((int)NumGears, 1, 8);
        if (gearIndex >= nGears - 1) return false;
        double dragN = AeroDragNewtons(speedMps, setup) + 0.010 * MassKg * ForzaPhysics.Gravity;
        double fNext = Sim.WheelDriveForceInGearNewtons(this, setup, speedMps, gearIndex + 1, nitro);
        if (fNext >= dragN) return false;
        double fCur = Sim.WheelDriveForceInGearNewtons(this, setup, speedMps, gearIndex, nitro);
        return fCur > fNext;
    }

    /// <summary>0-based WOT gear selected by the automatic transmission at <paramref name="speedMps"/> (evaluates upshift &amp; overdrive-hold at each gear's actual shift speed, matching StepCar and SolveWotTerminal).</summary>
    public int AutoWotGearIndex(double speedMps, Dynamics setup, bool nitro = false)
    {
        int nGears = Math.Clamp((int)NumGears, 1, 8);
        double rDrive = Math.Max(0.2, Drive == ForzaDrive.Fwd ? RadiusFrontM : RadiusRearM);
        double effFd = EffectiveFinalDrive(setup);
        double upshiftRpm = EffectiveRedlineRpm(nitro) * 0.985;
        double vMps = Math.Max(0.0, speedMps);
        for (int g = 0; g < nGears - 1; g++)
        {
            double ratio = GearRatios[g] * effFd;
            if (ratio <= 0.1) continue;
            double vShift = (upshiftRpm / (ratio * (60.0 / Math.Tau))) * rDrive;
            if (vMps < vShift || ShouldHoldGearOverdrive(g, vShift, setup, nitro))
                return g;
        }
        return nGears - 1;
    }

    /// <summary>
    /// Solves WOT shift progression gear-by-gear (sharing StepCar's upshift &amp; overdrive-hold rules)
    /// to return the exact settled terminal speed (m/s) and 0-based held gear index.
    /// </summary>
    public (double SpeedMps, int GearIndex) SolveWotTerminal(Dynamics setup, bool nitro = false)
    {
        int nGears = Math.Clamp((int)NumGears, 1, 8);
        double govTop = GovernorTopMps(setup, nitro);
        double maxV = govTop * 1.025;
        double rDrive = Math.Max(0.2, Drive == ForzaDrive.Fwd ? RadiusFrontM : RadiusRearM);
        double effFd = EffectiveFinalDrive(setup);
        double upshiftRpm = EffectiveRedlineRpm(nitro) * 0.985;
        double rollN = 0.010 * MassKg * ForzaPhysics.Gravity;
        double NetInGear(double v, int gear) =>
            Sim.WheelDriveForceInGearNewtons(this, setup, v, gear, nitro) - (AeroDragNewtons(v, setup) + rollN);

        int g = 0;
        double vCur = 1.0;
        for (int guard = 0; guard < nGears; guard++)
        {
            double ratio = GearRatios[g] * effFd;
            double vShift = g < nGears - 1 && ratio > 0.1
                ? Math.Min(maxV, (upshiftRpm / (ratio * (60.0 / Math.Tau))) * rDrive)
                : maxV;
            bool holdOverdrive = g < nGears - 1 && ShouldHoldGearOverdrive(g, vShift, setup, nitro);
            double vLimit = holdOverdrive ? maxV : vShift;

            if (vLimit > vCur)
            {
                const int segs = 24;
                double lo = vCur, hi = vLimit;
                bool crossed = false;
                for (int i = 1; i <= segs; i++)
                {
                    double v = vCur + (vLimit - vCur) * i / segs;
                    if (NetInGear(v, g) <= 0)
                    {
                        hi = v;
                        lo = vCur + (vLimit - vCur) * (i - 1) / segs;
                        crossed = true;
                        break;
                    }
                }
                if (crossed)
                {
                    for (int iter = 0; iter < 14; iter++)
                    {
                        double mid = 0.5 * (lo + hi);
                        if (NetInGear(mid, g) > 0) lo = mid;
                        else hi = mid;
                    }
                    return (0.5 * (lo + hi), g);
                }
                vCur = vLimit;
            }

            if (holdOverdrive || g >= nGears - 1 || vCur >= maxV - 1e-4)
                return (vCur, g);

            g++;
        }
        return (vCur, g);
    }

    /// <summary>Smooth 200 RPM over-cut rev-limiter torque taper shared identically by Sim.StepCar and Sim.DriveForce.</summary>
    public static double RevLimiterScale(double coupledRpm, double cutRpm)
    {
        if (coupledRpm <= cutRpm) return 1.0;
        return Clamp((cutRpm + 200.0 - coupledRpm) / 200.0, 0.0, 1.0);
    }

    /// <summary>Samples raw 64-point stock+FI+hybrid flywheel torque curve (N*m) without fuel-cut gating.</summary>
    public double SampleRawTorqueNm(double rpm, Dynamics setup, bool nitro = false)
    {
        double u = Clamp(rpm / Math.Max(1000.0, CurveMaxRpm), 0, 1) * (TorqueCurve.Length - 1);
        int i0 = (int)u;
        int i1 = Math.Min(TorqueCurve.Length - 1, i0 + 1);
        double f = u - i0;
        double norm = TorqueCurve[i0] * (1.0 - f) + TorqueCurve[i1] * f;
        double scale = TorqueScaleNm * setup.Power * (nitro ? 1.48 : 1.0);
        return norm * scale;
    }

    /// <summary>64-point stock Forza 4 engine torque curve (including stock FI / restrictor / hybrid) in N*m at flywheel.</summary>
    public double TorqueAtRpm(double rpm, Dynamics setup, bool nitro = false, bool topGear = false)
    {
        if (rpm > FuelCutRpm(topGear, nitro)) return -EngineBrakingNm(rpm);
        return SampleRawTorqueNm(rpm, setup, nitro);
    }

    /// <summary>Off-throttle engine/driveline braking torque (N*m) derived from List_TorqueCurve.ZeroThrottleTorqueScale.</summary>
    public double EngineBrakingNm(double rpm)
    {
        double frac = Clamp((rpm - StallRpm) / Math.Max(1000.0, RedlineRpm - StallRpm), 0, 1.2);
        return Math.Max(10.0, ZeroThrottleTorqueNm) * 0.30 * Math.Max(0.25, frac);
    }

    /// <summary>Physical front brake torque fraction from FM4 caliper/rotor hardware, dynamic weight transfer, and BrakeBiasOffsetRear.</summary>
    public double PhysicalFrontBrakeBias(ForzaGlobals g)
    {
        double hwF = Math.Max(6.0, BrakeFrontSize) * Math.Max(2.0, BrakeFrontPistons);
        double hwR = Math.Max(6.0, BrakeRearSize) * Math.Max(2.0, BrakeRearPistons);
        double hwFrac = hwF / Math.Max(1.0, hwF + hwR);
        double dynFront = Clamp(NormalizedWeightDistFront + 0.90 * CgHeightM / Math.Max(1.8, WheelbaseM), 0.50, 0.78);
        return Clamp(0.45 * hwFrac + 0.55 * dynFront + (BrakeBiasFront - 0.50) - g.BrakeBiasOffsetRear, 0.50, 0.78);
    }

    /// <summary>Longitudinal aerodynamic drag force in Newtons (stock).</summary>
    public double AeroDragNewtons(double speedMps) => AeroDragNewtons(speedMps, Dynamics.Standard);

    /// <summary>Longitudinal aerodynamic drag force in Newtons (lbf @ 100 mph + HighSpeedDrag ramp + Workshop Limit scaling).</summary>
    public double AeroDragNewtons(double speedMps, Dynamics setup)
    {
        double v = Math.Abs(speedMps);
        // Changing final-drive ratio does not alter aerodynamic drag; only non-gearing top-speed upgrades scale Limit aero ceiling
        double aeroLimit = Math.Abs(setup.FinalDriveScale - 1.0) > 1e-4 ? 1.0 : setup.Limit;
        double lScale = 0.65 + 0.35 * aeroLimit;
        double effSpeed = v / Math.Max(0.5, lScale);
        double dragScale = 1.0 / Math.Max(0.25, lScale * lScale * lScale);
        return AeroDrag * ForzaPhysics.Lbf100MphToNPerMps2 * v * v * dragScale
               * ForzaPhysics.Globals.HighSpeedDragMultiplier(effSpeed);
    }

    /// <summary>Front and rear aerodynamic downforce/lift in Newtons (lbf @ 100 mph, including stock wing and front bumper).</summary>
    public (double FrontN, double RearN) DownforceNewtons(double speedMps)
    {
        double q = ForzaPhysics.Lbf100MphToNPerMps2 * speedMps * speedMps;
        double wdF = NormalizedWeightDistFront;
        double minFrontLift = -MassKg * ForzaPhysics.Gravity * wdF * 0.45;
        double minRearLift = -MassKg * ForzaPhysics.Gravity * (1.0 - wdF) * 0.45;
        double fF = Math.Max(minFrontLift, DownforceFrontLbf100 * q);
        double fR = Math.Max(minRearLift, DownforceRearLbf100 * q);
        return (fF, fR);
    }

    /// <summary>Front and rear lateral aerodynamic drag forces in Newtons (body + stock attachment LateralDrag, lbf @ 100 mph).</summary>
    public (double FrontN, double RearN) LateralAeroDragNewtons(double vyFront, double vyRear)
    {
        double fF = -Math.Sign(vyFront) * AeroLatDragFront * ForzaPhysics.Lbf100MphToNPerMps2 * vyFront * vyFront;
        double fR = -Math.Sign(vyRear) * AeroLatDragRear * ForzaPhysics.Lbf100MphToNPerMps2 * vyRear * vyRear;
        return (fF, fR);
    }

    /// <summary>
    /// Attainable top speed in m/s: returns Disc 1 SimTopMps for stock builds, and solves the exact
    /// WOT gear-progression &amp; held-gear equilibrium for Workshop tunes.
    /// </summary>
    public double EffectiveTopMps(Dynamics setup) =>
        setup == Dynamics.Standard ? SimTopMps : SolveWotTerminal(setup, false).SpeedMps;

    /// <summary>Effective rated engine peak power in kW for Showroom/Dealer display.</summary>
    public double EffectivePeakKw(Dynamics setup) => SimPeakKw * setup.Power;
}

/// <summary>Loads and serves the extracted Forza Motorsport 4 physics database (503 vehicles, 9 tire compounds, 36 curves).</summary>
public static class ForzaPhysics
{
    public const double UnitsPerMeter = 7.5;
    public const double MpsToMph = 2.23693629;
    public const double MphToMps = 0.44704;
    public const double MphToUnitsPerSec = MphToMps * UnitsPerMeter; // 3.3528 u/s per mph
    public const double Gravity = 9.80665;
    public const double Lbf100MphToNPerMps2 = 4.4482216 / (44.704 * 44.704); // inferred FM4 aero unit: lbf @ 100 mph

    public static ForzaGlobals Globals { get; }
    public static IReadOnlyList<ForzaTireCurve> Curves { get; }
    public static IReadOnlyList<ForzaTireCompound> Compounds { get; }
    public static IReadOnlyList<ForzaVehicle> Vehicles { get; }
    private static readonly ForzaVehicle[] ByCatalogIndex;
    private static readonly Dictionary<string, int> CatalogIndex;

    static ForzaPhysics()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("forza4_physics.bin")
            ?? throw new InvalidOperationException("forza4_physics.bin is not embedded");
        using var br = new BinaryReader(stream, Encoding.ASCII);

        if (br.ReadByte() != 'F' || br.ReadByte() != 'M' || br.ReadByte() != '4' || br.ReadByte() != 'P')
            throw new InvalidDataException("Invalid forza4_physics.bin magic");
        uint version = br.ReadUInt32();
        if (version != 2) throw new InvalidDataException($"Unsupported forza4_physics.bin version {version}");
        int nCompounds = (int)br.ReadUInt32();
        int nCurves = (int)br.ReadUInt32();
        int nCars = (int)br.ReadUInt32();
        int nCatMap = (int)br.ReadUInt32();

        Globals = new ForzaGlobals
        {
            PhysicsUpdateHz = br.ReadSingle(),
            BrakeBiasOffsetRear = br.ReadSingle(),
            NoAbsSlipFrontNoSteer = br.ReadSingle(),
            NoAbsSlipFrontFullSteer = br.ReadSingle(),
            NoAbsSlipRearNoSteer = br.ReadSingle(),
            NoAbsSlipRearFullSteer = br.ReadSingle(),
            NormRearSlipAngleToCountersteer = br.ReadSingle(),
            SteerCountersteerRateDegS = br.ReadSingle(),
            SteerDynFindPeakRateDegS = br.ReadSingle(),
            SteerSpeedSensitiveMinMaxDeg = br.ReadSingle(),
            BrakeInput2 = br.ReadSingle(),
            BrakeOutput1 = br.ReadSingle(),
            BrakeOutput2 = br.ReadSingle(),
            BrakeOutput3 = br.ReadSingle(),
            AccelDelaySpeed = br.ReadSingle(),
            BrakeDelaySpeed = br.ReadSingle(),
            HandBrakeDelaySpeed = br.ReadSingle(),
            TireSidewall0 = br.ReadSingle(),
            TireSidewall1 = br.ReadSingle(),
            TireSidewallScale0 = br.ReadSingle(),
            TireSidewallScale1 = br.ReadSingle(),
            TireClampHeavyPeakSALow = br.ReadSingle(),
            TireClampHeavyPeakSAHigh = br.ReadSingle(),
            GraphicsSteerMaxDegS = br.ReadSingle(),
            FrictionTorqueMass0Kg = br.ReadSingle(),
            FrictionTorqueMass1Kg = br.ReadSingle(),
            FrictionTorqueCosYaw0 = br.ReadSingle(),
            FrictionTorqueCosYaw1 = br.ReadSingle(),
            FrictionTorqueTurnScale0 = br.ReadSingle(),
            FrictionTorqueTurnScale1 = br.ReadSingle(),
            FrictionTorqueStraightenScale0 = br.ReadSingle(),
            FrictionTorqueStraightenScale1 = br.ReadSingle(),
            FrictionTorqueTurnClampLight0 = br.ReadSingle(),
            FrictionTorqueTurnClampLight1 = br.ReadSingle(),
            FrictionTorqueTurnClampHeavy0 = br.ReadSingle(),
            FrictionTorqueTurnClampHeavy1 = br.ReadSingle(),
            FrictionTorqueStraightenClampLight0 = br.ReadSingle(),
            FrictionTorqueStraightenClampLight1 = br.ReadSingle(),
            FrictionTorqueStraightenClampHeavy0 = br.ReadSingle(),
            FrictionTorqueStraightenClampHeavy1 = br.ReadSingle(),
            FullThrottleShiftDownSafetyScale = br.ReadSingle(),
            HighSpeedDragSpeed0Mps = br.ReadSingle(),
            HighSpeedDragSpeed1Mps = br.ReadSingle(),
            HighSpeedDragScale0 = br.ReadSingle(),
            HighSpeedDragScale1 = br.ReadSingle(),
            HardWorldFriction = br.ReadSingle(),
            HardWorldElasticity = br.ReadSingle(),
            CarWorldCollYawTorqueScale = br.ReadSingle(),
            GrassFrictionScale = br.ReadSingle(),
            GrassPeakSADeg = br.ReadSingle(),
        };

        var curves = new ForzaTireCurve[nCurves];
        for (int i = 0; i < nCurves; i++)
        {
            float sc = br.ReadSingle();
            var smp = new float[100];
            for (int k = 0; k < 100; k++) smp[k] = br.ReadUInt16() / 32768f;
            curves[i] = new ForzaTireCurve(sc, smp);
        }
        Curves = curves;

        var compounds = new ForzaTireCompound[nCompounds];
        for (int i = 0; i < nCompounds; i++)
        {
            var c = new ForzaTireCompound
            {
                LatScale = br.ReadSingle(),
                BrakeScale = br.ReadSingle(),
                AccelScale0 = br.ReadSingle(),
                AccelScale1 = br.ReadSingle(),
                AccelSpeed0 = br.ReadSingle(),
                AccelSpeed1 = br.ReadSingle(),
                MomentInertia = br.ReadSingle(),
                Width0Mm = br.ReadSingle(),
                Width1Mm = br.ReadSingle(),
                WidthScale0 = br.ReadSingle(),
            };
            int lat0 = br.ReadUInt16(), lat1 = br.ReadUInt16();
            int lon0 = br.ReadUInt16(), lon1 = br.ReadUInt16();
            c.WidthScale1 = br.ReadSingle();
            c.MaxSlipLatDeg = br.ReadSingle();
            c.MaxSlipLon = br.ReadSingle();
            c.MinLoadKgf = br.ReadSingle();
            c.MaxLoadKgf = br.ReadSingle();
            c.LoadClampKgf = br.ReadSingle();
            for (int k = 0; k < 21; k++) c.CamberLatCurve[k] = br.ReadSingle();
            for (int k = 0; k < 21; k++) c.CamberLonCurve[k] = br.ReadSingle();
            c.SpeedFricMinMps = br.ReadSingle();
            c.SpeedFricMaxMps = br.ReadSingle();
            for (int k = 0; k < 11; k++) c.SpeedFricCurve[k] = br.ReadSingle();
            c.LatLight = curves[lat0]; c.LatHeavy = curves[lat1];
            c.LonLight = curves[lon0]; c.LonHeavy = curves[lon1];
            compounds[i] = c;
        }
        Compounds = compounds;

        var cars = new ForzaVehicle[nCars];
        for (int i = 0; i < nCars; i++)
        {
            int len = br.ReadByte();
            string media = Encoding.ASCII.GetString(br.ReadBytes(len));
            var v = new ForzaVehicle
            {
                Media = media,
                Id = br.ReadUInt16(),
                Year = br.ReadUInt16(),
                ClassId = br.ReadByte(),
                Drive = (ForzaDrive)br.ReadByte(),
                NumGears = br.ReadByte(),
                CompoundIdx = br.ReadByte(),

                MassKg = br.ReadSingle(),
                WeightDistFront = br.ReadSingle(),
                WheelbaseM = br.ReadSingle(),
                TrackFrontM = br.ReadSingle(),
                TrackRearM = br.ReadSingle(),
                CgHeightM = br.ReadSingle(),

                RadiusFrontM = br.ReadSingle(),
                RadiusRearM = br.ReadSingle(),
                WidthFrontMm = br.ReadSingle(),
                WidthRearMm = br.ReadSingle(),
                SidewallFrontM = br.ReadSingle(),
                SidewallRearM = br.ReadSingle(),
                FrontFrictionScale = br.ReadSingle(),
                RearFrictionScale = br.ReadSingle(),
                StaticCamberFrontDeg = br.ReadSingle(),
                StaticCamberRearDeg = br.ReadSingle(),

                AeroDrag = br.ReadSingle(),
                DownforceFrontLbf100 = br.ReadSingle(),
                DownforceRearLbf100 = br.ReadSingle(),
                AeroLatDragFront = br.ReadSingle(),
                AeroLatDragRear = br.ReadSingle(),

                SteerMaxDeg = br.ReadSingle(),
                SteerFiltDeg = br.ReadSingle(),
                SteerTurnDegS = br.ReadSingle(),
                SteerCounterDegS = br.ReadSingle(),
                SteerMaxG = br.ReadSingle(),

                FinalDrive = br.ReadSingle(),
                ShiftTimeS = br.ReadSingle(),
                ClutchInTimeS = br.ReadSingle(),
                ClutchOutTimeS = br.ReadSingle(),
                ReverseRatio = br.ReadSingle(),
            };
            for (int g = 0; g < 8; g++) v.GearRatios[g] = br.ReadSingle();
            v.RedlineRpm = br.ReadSingle();
            v.StallRpm = br.ReadSingle();
            v.StartRpm = br.ReadSingle();
            v.CurveMaxRpm = br.ReadSingle();
            v.TorqueScaleNm = br.ReadSingle();
            v.GameTorqueScale = br.ReadSingle();
            v.ZeroThrottleTorqueNm = br.ReadSingle();
            v.EngineInertia = br.ReadSingle();

            v.BrakeFrontSize = br.ReadSingle();
            v.BrakeRearSize = br.ReadSingle();
            v.BrakeFrontPistons = br.ReadSingle();
            v.BrakeRearPistons = br.ReadSingle();
            v.BrakeScale = br.ReadSingle();
            v.BrakeBiasFront = br.ReadSingle();
            v.HandbrakeBias = br.ReadSingle();
            v.AbsReleasePoint = br.ReadSingle();
            v.AbsDurationS = br.ReadSingle();
            v.AbsRelFrontNoSteer = br.ReadSingle();
            v.AbsRelFrontFullSteer = br.ReadSingle();
            v.AbsRelRearNoSteer = br.ReadSingle();
            v.AbsRelRearFullSteer = br.ReadSingle();

            v.SpringFrontKNm = br.ReadSingle();
            v.SpringRearKNm = br.ReadSingle();
            v.BumpFrontKNsm = br.ReadSingle();
            v.BumpRearKNsm = br.ReadSingle();
            v.ReboundFrontKNsm = br.ReadSingle();
            v.ReboundRearKNsm = br.ReadSingle();
            v.SwayFront = br.ReadSingle();
            v.SwayRear = br.ReadSingle();

            v.LsdFrontAcc = br.ReadSingle();
            v.LsdRearAcc = br.ReadSingle();
            v.LsdRearDec = br.ReadSingle();
            v.LsdCenterAcc = br.ReadSingle();
            v.LsdCenterDec = br.ReadSingle();
            v.LsdRelVelClamp = br.ReadSingle();
            v.AwdRearSplit = br.ReadSingle();

            v.SimTopMps = br.ReadSingle();
            v.Sim0To60S = br.ReadSingle();
            v.Sim0To100S = br.ReadSingle();
            v.SimQuarterS = br.ReadSingle();
            v.SimQuarterMps = br.ReadSingle();
            v.SimBrake60M = br.ReadSingle();
            v.SimBrake100M = br.ReadSingle();
            v.SimLat60G = br.ReadSingle();
            v.SimLat120G = br.ReadSingle();
            v.SimPeakKw = br.ReadSingle();
            v.SimPeakTorqueNm = br.ReadSingle();
            v.PI = br.ReadSingle();

            for (int t = 0; t < 64; t++) v.TorqueCurve[t] = br.ReadInt16() / 16384f;
            cars[i] = v;
        }
        Vehicles = cars;

        ByCatalogIndex = new ForzaVehicle[nCatMap];
        for (int i = 0; i < nCatMap; i++)
            ByCatalogIndex[i] = cars[br.ReadUInt16()];

        CatalogIndex = new Dictionary<string, int>(Catalog.Cars.Count, StringComparer.Ordinal);
        for (int i = 0; i < Catalog.Cars.Count; i++)
            CatalogIndex[Catalog.Cars[i].Id] = i;
    }

    public static ForzaVehicle For(CarSpec spec)
    {
        if (CatalogIndex.TryGetValue(spec.Id, out int idx) && idx < ByCatalogIndex.Length)
            return ByCatalogIndex[idx];
        return Vehicles[0];
    }

    public static ForzaVehicle? ByMedia(string media)
    {
        for (int i = 0; i < Vehicles.Count; i++)
            if (Vehicles[i].Media == media) return Vehicles[i];
        return null;
    }

    /// <summary>Effective Forza 4 top speed in world units/sec (7.5 u/m).</summary>
    public static double TopSpeedUnits(CarSpec spec, Dynamics setup) =>
        For(spec).EffectiveTopMps(setup) * UnitsPerMeter;
}
