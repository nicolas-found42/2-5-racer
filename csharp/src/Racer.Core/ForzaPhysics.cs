using System.Reflection;
using System.Text;
using static Racer.Core.Mathx;

namespace Racer.Core;

public enum ForzaDrive : byte { Rwd = 0, Fwd = 1, Awd = 2 }

/// <summary>Global physics constants extracted directly from Forza Motorsport 4 PhysicsSettings.ini and surfaceTypes.xml.</summary>
public sealed class ForzaGlobals
{
    public float PhysicsUpdateHz;
    public float AirborneGravityScale;
    public float BrakeBiasOffsetRear;
    public float NoAbsSlipFrontNoSteer;
    public float NoAbsSlipFrontFullSteer;
    public float NormRearSlipAngleToCountersteer;
    public float SteerCountersteerRateDegS;
    public float SteerDynFindPeakRateDegS;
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
    public float GraphicsSteerMaxDegS;
    public float FrictionTorqueTurnScale1;
    public float FrictionTorqueStraightenScale1;
    public float HardWorldFriction;
    public float HardWorldElasticity;

    /// <summary>Forza Motorsport 4 BrakeInputScale piecewise curve (PhysicsSettings.ini).</summary>
    public double MapBrakeInput(double raw)
    {
        double x = Clamp(raw, 0, 1);
        if (x <= 0.001) return x / 0.001 * BrakeOutput1;
        if (x <= BrakeInput2) return BrakeOutput1 + (x - 0.001) / Math.Max(1e-4, BrakeInput2 - 0.001) * (BrakeOutput2 - BrakeOutput1);
        return BrakeOutput2 + (x - BrakeInput2) / Math.Max(1e-4, 1.0 - BrakeInput2) * (BrakeOutput3 - BrakeOutput2);
    }
}

/// <summary>100-sample exact Forza 4 tire friction curve from gamedb.slt List_TireFrictionCurve.</summary>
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

/// <summary>Load-sensitive Forza 4 tire compound combining light/heavy load curves, tire width scaling, and sidewall stiffness.</summary>
public sealed class ForzaTireCompound
{
    public float LatScale, BrakeScale, AccelScale0, AccelScale1, AccelSpeed0, AccelSpeed1;
    public float MomentInertia, Width0Mm, Width1Mm, WidthScale0, WidthScale1;
    public float MaxSlipLatDeg, MaxSlipLon, MaxLoadKgf;
    public ForzaTireCurve LatLight = null!, LatHeavy = null!;
    public ForzaTireCurve LonLight = null!, LonHeavy = null!;

    public double WidthFactor(double widthMm)
    {
        double t = Clamp((widthMm - Width0Mm) / Math.Max(1.0, Width1Mm - Width0Mm), 0, 1);
        return WidthScale0 + (WidthScale1 - WidthScale0) * t;
    }

    public double LoadBlend(double loadN)
    {
        double kgf = loadN / 9.80665;
        return Clamp((kgf - 10.1972) / Math.Max(100.0, MaxLoadKgf - 10.1972), 0, 1);
    }

    public double SidewallSlipScale(double sidewallM, ForzaGlobals g)
    {
        double t = Clamp((sidewallM - g.TireSidewall0) / Math.Max(1e-4, g.TireSidewall1 - g.TireSidewall0), 0, 1);
        return g.TireSidewallScale0 + (g.TireSidewallScale1 - g.TireSidewallScale0) * t;
    }

    public double PeakSlipAngleDeg(double sidewallM, ForzaGlobals g)
    {
        double basePeak = 0.5 * (LatLight.PeakIndexNorm + LatHeavy.PeakIndexNorm) * MaxSlipLatDeg;
        return Clamp(basePeak * SidewallSlipScale(sidewallM, g), 4.0, 18.0);
    }

    public double PeakSlipRatio() => Math.Max(0.06, 0.5 * (LonLight.PeakIndexNorm + LonHeavy.PeakIndexNorm) * MaxSlipLon);

    public double SampleLateralMu(double absSlipDeg, double loadN, double widthMm, double sidewallM, ForzaGlobals g)
    {
        double sw = SidewallSlipScale(sidewallM, g);
        double norm = (absSlipDeg / Math.Max(0.5, sw)) / Math.Max(1.0, MaxSlipLatDeg);
        double lb = LoadBlend(loadN);
        double mu = LatLight.Sample(norm) * (1.0 - lb) + LatHeavy.Sample(norm) * lb;
        return mu * WidthFactor(widthMm);
    }

    public double SampleLongitudinalMu(double absSlipRatio, double loadN, double widthMm, bool isAccel, double speedMps)
    {
        double norm = absSlipRatio / Math.Max(0.1, MaxSlipLon);
        double lb = LoadBlend(loadN);
        double mu = LonLight.Sample(norm) * (1.0 - lb) + LonHeavy.Sample(norm) * lb;
        double modeRatio;
        if (isAccel)
        {
            double st = Clamp((speedMps - AccelSpeed0) / Math.Max(0.5, AccelSpeed1 - AccelSpeed0), 0, 1);
            // Smooth warm-up traction scale from FM4 AccelScale0..1 normalized around peak warm grip
            double lo = Clamp(0.92 * (AccelScale0 / Math.Max(0.8, AccelScale1)) + 0.25, 0.90, 1.15);
            modeRatio = lo + (1.06 - lo) * st;
        }
        else modeRatio = BrakeScale / Math.Max(0.5, LatScale);
        return mu * modeRatio * WidthFactor(widthMm);
    }
}

/// <summary>Exact Forza Motorsport 4 vehicle physics specification extracted from gamedb.slt.</summary>
public sealed class ForzaVehicle
{
    public string Media = "";
    public ushort Id, Year;
    public byte ClassId, NumGears, CompoundIdx;
    public ForzaDrive Drive;

    // Chassis & tires
    public float MassKg, WeightDistFront, WheelbaseM, TrackFrontM, TrackRearM, CgHeightM;
    public float RadiusFrontM, RadiusRearM, WidthFrontMm, WidthRearMm, SidewallFrontM, SidewallRearM;
    // Aero (Downforce in lbf @ 60 mph: + = downforce, - = lift)
    public float AeroDrag, DownforceFrontLbf60, DownforceRearLbf60;
    // Steering (Forza Normal Steering parameters)
    public float SteerMaxDeg, SteerFiltDeg, SteerTurnDegS, SteerCounterDegS, SteerMaxG;
    // Transmission & Engine
    public float FinalDrive, ShiftTimeS, ReverseRatio;
    public float[] GearRatios = new float[7];
    public float RedlineRpm, StallRpm, CurveMaxRpm, TorqueScaleNm, EngineInertia;
    public float[] TorqueCurve = new float[32];
    // Brakes, Suspension, Swaybars, Differential
    public float BrakeFrontSize, BrakeRearSize, BrakeScale, BrakeBiasFront, HandbrakeBias;
    public float SpringFrontKNm, SpringRearKNm, BumpFrontKNsm, BumpRearKNsm, ReboundFrontKNsm, ReboundRearKNsm;
    public float SwayFront, SwayRear;
    public float LsdFrontAcc, LsdRearAcc, LsdRearDec, AwdRearSplit;
    // Turn 10 gamedb Sim* benchmark targets
    public float SimTopMps, Sim0To60S, SimBrake60M, SimLat60G, SimPeakKw, PI;
    // Per-vehicle aero & braking calibration derived at load time from Turn 10 SimTopMps & SimBrake60M
    public double AeroDragCoeff;
    public double BrakeMuScale = 1.0;

    public ForzaTireCompound Compound => ForzaPhysics.Compounds[CompoundIdx];

    internal void CalibrateFromBenchmarks(ForzaTireCompound comp)
    {
        // 1. Calibrate aerodynamic drag so high-drag classics/high-rev cars actually reach Turn 10 SimTopMps
        double baseCoeff = AeroDrag * 0.00215;
        double rDrive = Drive == ForzaDrive.Fwd ? RadiusFrontM : RadiusRearM;
        int nGears = Math.Clamp((int)NumGears, 2, 7);
        double maxWheelN = 0;
        for (int g = 0; g < nGears; g++)
        {
            double ratio = GearRatios[g] * FinalDrive;
            if (ratio <= 0.1) continue;
            double rpm = (SimTopMps / Math.Max(0.2, rDrive)) * ratio * (60.0 / Math.Tau);
            double maxAllowed = Math.Min(CurveMaxRpm * 0.98, RedlineRpm * (g == nGears - 1 ? 1.24 : 1.04));
            if (rpm > maxAllowed) continue;
            double tq = Math.Max(0, TorqueAtRpm(rpm, Dynamics.Standard, false, g == nGears - 1));
            double fW = tq * ratio * 0.94 / Math.Max(0.2, rDrive);
            if (fW > maxWheelN) maxWheelN = fW;
        }
        double fRoll = 0.010 * MassKg * ForzaPhysics.Gravity;
        double availAeroN = Math.Max(120.0, maxWheelN - fRoll);
        double maxCoeff = (availAeroN * 0.86) / Math.Max(400.0, SimTopMps * SimTopMps);
        AeroDragCoeff = maxWheelN > fRoll + 150.0 ? Math.Min(baseCoeff, maxCoeff) : baseCoeff;

        // 2. Calibrate braking tire efficiency cleanly to Turn 10 SimBrake60M (26.8224^2 / (2 * d * g))
        if (SimBrake60M > 15.0)
        {
            double targetG = (26.8224 * 26.8224) / (2.0 * SimBrake60M * ForzaPhysics.Gravity);
            double peakK = comp.PeakSlipRatio();
            double avgW = 0.5 * (WidthFrontMm + WidthRearMm);
            double baseBrkMu = comp.SampleLongitudinalMu(peakK, MassKg * ForzaPhysics.Gravity * 0.25, avgW, false, 15.0);
            // Empirical factor ~0.92 accounts for brake ramp-in delay, ABS cycling, and 4-corner load transfer
            double idealScale = targetG / Math.Max(0.45, baseBrkMu * 0.92);
            BrakeMuScale = Clamp(idealScale, 0.36, 1.48);
        }
    }

    /// <summary>Normalized 32-point engine torque curve evaluated at rpm (returns N*m at flywheel).</summary>
    public double TorqueAtRpm(double rpm, Dynamics setup, bool nitro = false, bool topGear = false)
    {
        // Forza 4 redline is the tach/shift point; top gear can rev into the over-redline fuel-cut zone (matching Charger '69 143 mph & McLaren F1 242 mph!)
        double cutMult = topGear ? (nitro ? 1.24 : 1.19) : (nitro ? 1.09 : 1.03);
        double fuelCut = Math.Min(CurveMaxRpm * 0.98, RedlineRpm * cutMult);
        if (rpm > fuelCut) return -0.18 * TorqueScaleNm;
        double u = Clamp(rpm / Math.Max(1000.0, CurveMaxRpm), 0, 1) * (TorqueCurve.Length - 1);
        int i0 = (int)u;
        int i1 = Math.Min(TorqueCurve.Length - 1, i0 + 1);
        double f = u - i0;
        double norm = TorqueCurve[i0] * (1.0 - f) + TorqueCurve[i1] * f;
        double scale = TorqueScaleNm * setup.Power * (nitro ? 1.48 : 1.0);
        return norm * scale;
    }

    /// <summary>Aero drag force in Newtons at speed v (m/s), matched to FM4 SimTopSpeed equilibrium.</summary>
    public double AeroDragNewtons(double speedMps) => AeroDragCoeff * speedMps * speedMps;

    /// <summary>Front and rear aero downforce in Newtons (positive = downforce at 60 mph reference; negative lift capped at 22% static axle weight so boxy classics stay planted).</summary>
    public (double FrontN, double RearN) DownforceNewtons(double speedMps)
    {
        double k = 0.0061829 * speedMps * speedMps;
        double minFrontLift = -MassKg * ForzaPhysics.Gravity * WeightDistFront * 0.22;
        double minRearLift = -MassKg * ForzaPhysics.Gravity * (1.0 - WeightDistFront) * 0.22;
        double fF = DownforceFrontLbf60 >= 0 ? DownforceFrontLbf60 * k : Math.Max(minFrontLift, DownforceFrontLbf60 * (0.0022258 * speedMps * speedMps));
        double fR = DownforceRearLbf60 >= 0 ? DownforceRearLbf60 * k : Math.Max(minRearLift, DownforceRearLbf60 * (0.0022258 * speedMps * speedMps));
        return (fF, fR);
    }

    /// <summary>Effective top speed in m/s accounting for Workshop setup upgrades (Power & Limit).</summary>
    public double EffectiveTopMps(Dynamics setup)
    {
        // Stock (Power=1, Limit=1) matches Turn 10's exact SimTopMps; upgrades raise aerodynamic ceiling by cube-root of power * Limit
        double pScale = Math.Pow(Math.Max(0.75, setup.Power), 1.0 / 3.0);
        double lScale = 0.65 + 0.35 * setup.Limit;
        return SimTopMps * pScale * lScale;
    }

    /// <summary>Effective peak power in kW for Showroom/Dyno display.</summary>
    public double EffectivePeakKw(Dynamics setup) => SimPeakKw * setup.Power;
}

/// <summary>Loads and serves Forza Motorsport 4's exact physics database (503 cars, 9 tire compounds, 36 curves, PhysicsSettings.ini).</summary>
public static class ForzaPhysics
{
    public const double UnitsPerMeter = 7.5;
    public const double MpsToMph = 2.23693629;
    public const double MphToMps = 0.44704;
    public const double MphToUnitsPerSec = MphToMps * UnitsPerMeter; // 3.3528 u/s per mph
    public const double Gravity = 9.80665;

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
        if (version != 1) throw new InvalidDataException($"Unsupported forza4_physics.bin version {version}");
        int nCompounds = (int)br.ReadUInt32();
        int nCurves = (int)br.ReadUInt32();
        int nCars = (int)br.ReadUInt32();
        int nCatMap = (int)br.ReadUInt32();

        Globals = new ForzaGlobals
        {
            PhysicsUpdateHz = br.ReadSingle(),
            AirborneGravityScale = br.ReadSingle(),
            BrakeBiasOffsetRear = br.ReadSingle(),
            NoAbsSlipFrontNoSteer = br.ReadSingle(),
            NoAbsSlipFrontFullSteer = br.ReadSingle(),
            NormRearSlipAngleToCountersteer = br.ReadSingle(),
            SteerCountersteerRateDegS = br.ReadSingle(),
            SteerDynFindPeakRateDegS = br.ReadSingle(),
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
            GraphicsSteerMaxDegS = br.ReadSingle(),
            FrictionTorqueTurnScale1 = br.ReadSingle(),
            FrictionTorqueStraightenScale1 = br.ReadSingle(),
            HardWorldFriction = br.ReadSingle(),
            HardWorldElasticity = br.ReadSingle(),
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
            c.MaxLoadKgf = br.ReadSingle();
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

                AeroDrag = br.ReadSingle(),
                DownforceFrontLbf60 = br.ReadSingle(),
                DownforceRearLbf60 = br.ReadSingle(),

                SteerMaxDeg = br.ReadSingle(),
                SteerFiltDeg = br.ReadSingle(),
                SteerTurnDegS = br.ReadSingle(),
                SteerCounterDegS = br.ReadSingle(),
                SteerMaxG = br.ReadSingle(),

                FinalDrive = br.ReadSingle(),
                ShiftTimeS = br.ReadSingle(),
                ReverseRatio = br.ReadSingle(),
            };
            for (int g = 0; g < 7; g++) v.GearRatios[g] = br.ReadSingle();
            v.RedlineRpm = br.ReadSingle();
            v.StallRpm = br.ReadSingle();
            v.CurveMaxRpm = br.ReadSingle();
            v.TorqueScaleNm = br.ReadSingle();
            v.EngineInertia = br.ReadSingle();

            v.BrakeFrontSize = br.ReadSingle();
            v.BrakeRearSize = br.ReadSingle();
            v.BrakeScale = br.ReadSingle();
            v.BrakeBiasFront = br.ReadSingle();
            v.HandbrakeBias = br.ReadSingle();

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
            v.AwdRearSplit = br.ReadSingle();

            v.SimTopMps = br.ReadSingle();
            v.Sim0To60S = br.ReadSingle();
            v.SimBrake60M = br.ReadSingle();
            v.SimLat60G = br.ReadSingle();
            v.SimPeakKw = br.ReadSingle();
            v.PI = br.ReadSingle();

            for (int t = 0; t < 32; t++) v.TorqueCurve[t] = br.ReadInt16() / 16384f;
            v.CalibrateFromBenchmarks(compounds[v.CompoundIdx]);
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
