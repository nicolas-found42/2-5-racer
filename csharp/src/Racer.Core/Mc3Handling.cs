using System.Reflection;
using System.Text;
using static Racer.Core.Mathx;

namespace Racer.Core;

public enum Mc3Class : byte { Culture, Muscle, Luxury, Suv, Performance, Sportbike, Chopper, CopCar, CopBike }
public enum Mc3Drive : byte { Rwd, Fwd, Awd }

/// <summary>Authentic Midnight Club 3 vehicle handling parameters extracted from mc3.iso.</summary>
public readonly record struct Mc3Vehicle(
    string Code, Mc3Class Class, byte Group, Mc3Drive Drive, int Gears,
    double MassKg, double WheelbaseM, double CgHeightM,
    double HpStock, double HpFull, double OptRpm, double MaxRpm,
    double BoostDurStock, double BoostDurFull, double BoostHpStock, double BoostHpFull,
    double ReverseMph, double LowMph, double TopMphStock, double TopMphFull,
    double AngCDamp, double YawDamp, double YawDamp2,
    double Drag, double DragSlipstream, double Downforce, double TurnConst,
    double BrakeDecelStock, double BrakeDecelFull,
    double SteerScalar, double FrictionMult, double SlideFriction,
    double MaxSteerRad, double FrontBrakeCoef, double RearBrakeCoef, double HbRearCoef,
    double InputSteer, double InputDrift)
{
    /// <summary>Authentic MC3 stock values; Workshop upgrades interpolate smoothly from stock (0) to full (1).</summary>
    public double Hp => HpStock;
    public double TopMph => TopMphStock;
    public double BoostDuration => BoostDurStock;
    public double BoostHp => BoostHpStock;
    public double BrakeDecel => BrakeDecelStock;

    /// <summary>Reachable 0..1 Workshop progression factor (Power=1.0 stock -> 0.0, Power>=1.40 full build -> 1.0).</summary>
    public static double UpgradeProgress(Dynamics setup) => Clamp((setup.Power - 1.0) / 0.40, 0, 1);

    public double EffectiveHp(Dynamics setup)
    {
        if (setup.Power <= 1.0) return HpStock * Math.Max(0.70, setup.Power);
        double t = UpgradeProgress(setup);
        return HpStock + (HpFull - HpStock) * t;
    }

    public double EffectiveTopMph(Dynamics setup)
    {
        double t = UpgradeProgress(setup);
        return (TopMphStock + (TopMphFull - TopMphStock) * t) * setup.Limit;
    }

    public double EffectiveBrakeDecel(Dynamics setup)
    {
        double t = UpgradeProgress(setup);
        double baseDecel = BrakeDecelStock + (BrakeDecelFull - BrakeDecelStock) * t;
        return baseDecel * (0.85 + 0.15 * Clamp(setup.Grip, 0.5, 1.0));
    }

    public double EffectiveBoostDuration(Dynamics setup)
    {
        double t = UpgradeProgress(setup);
        return BoostDurStock + (BoostDurFull - BoostDurStock) * t;
    }

    public double EffectiveBoostHp(Dynamics setup)
    {
        double t = UpgradeProgress(setup);
        return BoostHpStock + (BoostHpFull - BoostHpStock) * t;
    }
}

/// <summary>Global surface constants from MC3 physicslib/*.physicst plus all 94 vehicle handling rows.</summary>
public static class Mc3Handling
{
    public const double UnitsPerMeter = 7.5;
    public const double MphToUnitsPerSec = 0.44704 * UnitsPerMeter; // 3.3528 u/s per mph

    public static double WallRestitution { get; private set; } = 0.20;
    public static double WallFriction { get; private set; } = 0.50;
    public static double RoadFriction { get; private set; } = 1.00;
    public static double GrassFriction { get; private set; } = 0.90;
    public static double DirtFriction { get; private set; } = 1.30;
    public static double WaterDrag { get; private set; } = 0.003;

    public static IReadOnlyList<Mc3Vehicle> Vehicles { get; }
    private static readonly Dictionary<string, Mc3Vehicle> ByCode;
    private static readonly Dictionary<Mc3Class, Mc3Vehicle> ClassArchetype;
    private static readonly Dictionary<string, Mc3Vehicle> ResolvedCache = [];

    static Mc3Handling()
    {
        var list = Load();
        Vehicles = list;
        ByCode = list.ToDictionary(v => v.Code, StringComparer.OrdinalIgnoreCase);
        ClassArchetype = BuildArchetypes(list);
    }

    private static List<Mc3Vehicle> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("mc3_handling.bin")
            ?? throw new InvalidOperationException("mc3_handling.bin is not embedded");
        using var r = new BinaryReader(stream, Encoding.ASCII);
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "MC3H") throw new InvalidDataException("Bad mc3_handling.bin magic");
        uint ver = r.ReadUInt32();
        if (ver != 1) throw new InvalidDataException("Unsupported mc3_handling.bin version " + ver);
        int count = (int)r.ReadUInt32();
        WallRestitution = r.ReadSingle();
        WallFriction = r.ReadSingle();
        RoadFriction = r.ReadSingle();
        GrassFriction = r.ReadSingle();
        DirtFriction = r.ReadSingle();
        WaterDrag = r.ReadSingle();
        var list = new List<Mc3Vehicle>(count);
        for (int i = 0; i < count; i++)
        {
            int len = r.ReadByte();
            string code = Encoding.ASCII.GetString(r.ReadBytes(len));
            var cls = (Mc3Class)r.ReadByte();
            byte grp = r.ReadByte();
            var drv = (Mc3Drive)r.ReadByte();
            int gears = r.ReadByte();
            var f = new float[33];
            for (int k = 0; k < 33; k++) f[k] = r.ReadSingle();
            list.Add(new Mc3Vehicle(
                code, cls, grp, drv, gears,
                f[0], f[1], f[2], f[3], f[4], f[5], f[6], f[7], f[8], f[9], f[10],
                f[11], f[12], f[13], f[14], f[15], f[16], f[17], f[18], f[19], f[20],
                f[21], f[22], f[23], f[24], f[25], f[26], f[27], f[28], f[29], f[30],
                f[31], f[32]));
        }
        return list;
    }

    private static Dictionary<Mc3Class, Mc3Vehicle> BuildArchetypes(List<Mc3Vehicle> list)
    {
        var map = new Dictionary<Mc3Class, Mc3Vehicle>();
        foreach (var group in list.GroupBy(v => v.Class))
        {
            double Avg(Func<Mc3Vehicle, double> sel) => group.Average(sel);
            var first = group.First();
            map[group.Key] = new Mc3Vehicle(
                "archetype_" + group.Key, group.Key, 1, first.Drive, (int)Math.Round(Avg(v => v.Gears)),
                Avg(v => v.MassKg), Avg(v => v.WheelbaseM), Avg(v => v.CgHeightM),
                Avg(v => v.HpStock), Avg(v => v.HpFull), Avg(v => v.OptRpm), Avg(v => v.MaxRpm),
                Avg(v => v.BoostDurStock), Avg(v => v.BoostDurFull), Avg(v => v.BoostHpStock), Avg(v => v.BoostHpFull),
                Avg(v => v.ReverseMph), Avg(v => v.LowMph), Avg(v => v.TopMphStock), Avg(v => v.TopMphFull),
                Avg(v => v.AngCDamp), Avg(v => v.YawDamp), Avg(v => v.YawDamp2),
                Avg(v => v.Drag), Avg(v => v.DragSlipstream), Avg(v => v.Downforce), Avg(v => v.TurnConst),
                Avg(v => v.BrakeDecelStock), Avg(v => v.BrakeDecelFull),
                Avg(v => v.SteerScalar), Avg(v => v.FrictionMult), Avg(v => v.SlideFriction),
                Avg(v => v.MaxSteerRad), Avg(v => v.FrontBrakeCoef), Avg(v => v.RearBrakeCoef), Avg(v => v.HbRearCoef),
                Avg(v => v.InputSteer), Avg(v => v.InputDrift));
        }
        return map;
    }

    /// <summary>Resolve an authentic MC3 handling profile for any catalog car (direct match for all 94 MC3 cars, class-matched & spec-scaled for others).</summary>
    public static Mc3Vehicle For(CarSpec spec)
    {
        lock (ResolvedCache)
        {
            if (ResolvedCache.TryGetValue(spec.Id, out var cached)) return cached;
        }
        Mc3Vehicle result = ResolveUncached(spec);
        lock (ResolvedCache) ResolvedCache[spec.Id] = result;
        return result;
    }

    private static Mc3Vehicle ResolveUncached(CarSpec spec)
    {
        if (spec.Id.StartsWith("mc3_", StringComparison.OrdinalIgnoreCase))
        {
            string code = spec.Id[4..];
            if (ByCode.TryGetValue(code, out var exact)) return exact;
        }
        // Match notable non-MC3 cars to iconic MC3 counterparts or class archetypes
        Mc3Vehicle proto = spec.Id switch
        {
            "mcla_vp_vw_golf_83" when ByCode.TryGetValue("vp_golfr32_04", out var g) => g,
            "ford_gt" when ByCode.TryGetValue("vp_gallardo_04", out var e) => e,
            "cobra" when ByCode.TryGetValue("vp_charger_69", out var m) => m,
            _ => ClassArchetype[spec.Category switch
            {
                "muscle" => Mc3Class.Muscle,
                "exotic" => Mc3Class.Performance,
                "truck" => Mc3Class.Suv,
                "bike" => Mc3Class.Sportbike,
                "sport" => Mc3Class.Culture,
                _ => Mc3Class.Culture,
            }],
        };
        var drive = spec.Drive switch
        {
            "fwd" => Mc3Drive.Fwd,
            "awd" => Mc3Drive.Awd,
            _ => Mc3Drive.Rwd,
        };
        // Scale archetype cleanly by catalog relative ratings so progression & differences stay authentic
        double pScale = Clamp(spec.Power / 1.0, 0.78, 1.38);
        double tScale = Clamp(spec.Top / 1.0, 0.84, 1.18);
        double gScale = Clamp(spec.Grip / 1.0, 0.86, 1.16);
        double sScale = Clamp(spec.Steer / 1.0, 0.86, 1.18);
        return proto with
        {
            Code = spec.Id,
            Drive = drive,
            HpStock = proto.HpStock * pScale,
            HpFull = proto.HpFull * pScale,
            TopMphStock = Clamp(proto.TopMphStock * tScale, 138, 255),
            TopMphFull = Clamp(proto.TopMphFull * tScale, 158, 275),
            FrictionMult = proto.FrictionMult * gScale,
            TurnConst = Clamp(proto.TurnConst * sScale, 0.30, 1.35),
        };
    }

    /// <summary>MC3 top speed in world units per second for a car and its Workshop build.</summary>
    public static double TopSpeedUnits(CarSpec spec, Dynamics setup) =>
        For(spec).EffectiveTopMph(setup) * MphToUnitsPerSec;
}
