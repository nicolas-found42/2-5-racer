namespace Racer.Core;

/// <summary>The shop sections of the customize screen.</summary>
public enum ModGroup { Body, Wheels, Paint, Lights, Extras }

/// <summary>How a category reaches the screen: new or moved triangles, per-pixel shading, or effects drawn around the car.</summary>
public enum ModKind { Geometry, Shading, World }

/// <summary>Where the customize camera looks while a category is open.</summary>
public enum ModFocus { Three, Front, Rear, Side, Top, Wheel }

/// <summary>One choice in a category. Tier scales the price; Rgb is the swatch colour, or -1 for none and -2 for "follow the body".</summary>
public sealed record ModOption(string Name, double Tier = 1, int Rgb = -1);

/// <summary>One customizable aspect of a car. Option 0 is always the stock look and costs nothing.</summary>
public sealed class ModCategory
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required ModGroup Group { get; init; }
    public required ModKind Kind { get; init; }
    public required ModFocus Focus { get; init; }
    /// <summary>Share of the car's price that a tier-1 option costs.</summary>
    public required double Rate { get; init; }
    public required ModOption[] Options { get; init; }
    /// <summary>Whether a car can take the category at all, from its measured fit.</summary>
    public required Func<CarFit, bool> Fits { get; init; }
    public int Index { get; internal set; }
    public bool IsColor => Options.Skip(1).All(o => o.Rgb != -1);
}

/// <summary>Everything a car wears, one option per category, in registry order.</summary>
public sealed class CarLook
{
    private readonly int[] _values;
    public BuildSheet? Build { get; }
    private readonly string _buildKey;
    public CarLook WithBuild(BuildSheet sheet) => new(_values, sheet);
    public CarLook(int[] values, BuildSheet? build = null)
    {
        Build = build;
        _buildKey = build == null ? "" : "~" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(build)));
        _values = new int[Mods.All.Length];
        for (int i = 0; i < Math.Min(values.Length, _values.Length); i++)
            _values[i] = Math.Clamp(values[i], 0, Mods.All[i].Options.Length - 1);
    }

    public static CarLook Stock => new([]);
    public int this[ModCategory c] => _values[c.Index];
    public int this[string id] => _values[Mods.ById[id].Index];
    public CarLook With(ModCategory c, int option)
    {
        var copy = (int[])_values.Clone();
        copy[c.Index] = option;
        return new CarLook(copy, Build);
    }

    public bool IsStock => Build == null && _values.All(v => v == 0);
    private string Join(ModKind? kind) => string.Join(".", Mods.All.Where(c => kind == null || c.Kind == kind).Select(c => _values[c.Index]));
    /// <summary>Changes whenever anything visible changes.</summary>
    public string Key => Join(null) + _buildKey;
    /// <summary>Changes only when the triangles change: the composite mesh cache keys on this.</summary>
    public string GeometryKey => Join(ModKind.Geometry) + _buildKey;
    public bool HasGeometry => Build != null || Mods.All.Any(c => c.Kind == ModKind.Geometry && _values[c.Index] != 0);
}

/// <summary>The customization registry and the save-data rules for buying and installing.</summary>
public static partial class Mods
{
    // Built on first use: the catalog reads colour tables declared in the other part of this class, and C# gives
    // no initialization order across the files of a partial class.
    private static ModCategory[]? _all;
    private static Dictionary<string, ModCategory>? _byId;
    public static ModCategory[] All => _all ??= Build();
    public static Dictionary<string, ModCategory> ById => _byId ??= All.ToDictionary(c => c.Id);
    public static ModCategory Get(string id) => ById[id];
    public static IEnumerable<ModCategory> In(ModGroup g) => All.Where(c => c.Group == g);
    public static readonly string[] GroupNames = ["Body shop", "Wheels & stance", "Paint & livery", "Lights & glass", "Extras"];

    /// <summary>The old five body slots, in the order v1 saves stored them.</summary>
    public static readonly string[] BodySlots = ["front", "skirts", "rear", "hood", "spoiler"];

    private static ModCategory[] Build()
    {
        var list = Catalog().ToArray();
        for (int i = 0; i < list.Length; i++) list[i].Index = i;
        return list;
    }

    public static int Price(CarSpec car, ModCategory c, int option)
    {
        if (option <= 0 || option >= c.Options.Length || c.Options[option].Tier <= 0) return 0;
        return Math.Max(100, (int)Math.Round(car.Price * c.Rate * c.Options[option].Tier / 50) * 50);
    }

    public static bool Fits(string carId, ModCategory c) => CarFit.For(carId) is { } fit && c.Fits(fit);

    /// <summary>Installed workshop hardware takes precedence over cosmetic overlays.</summary>
    public static string? HardwareConflict(BuildSheet? build, string category)
    {
        if (build == null) return null;
        if (category is "rimsize" or "rearsize")
        {
            string axle = category == "rimsize" ? "f" : "r";
            if (build.At(axle + "w") is { Diameter: > 0 } || build.At(axle + "t") is { Diameter: > 0 })
                return "Set in the workbench";
        }
        string? mount = category switch
        {
            "front" or "grille" or "headlightcovers" or "towhook" or "canards" => "front",
            "rear" or "tailcovers" => "rear",
            "bonnetpins" or "hood" => "hood",
            "roof" or "exhaust" or "plate" => category,
            "plateframe" => "plate",
            _ => null
        };
        return mount != null && build.At(mount) == null ? "Missing " + Workshop.Mount(mount).Name : null;
    }

    public static bool Owns(SaveData d, string carId, ModCategory c, int option)
    {
        if (option == 0) return true;
        if (option < 0 || option >= c.Options.Length || option > 62) return false;
        return d.ModsOwned.GetValueOrDefault(carId)?.GetValueOrDefault(c.Id) is long bits && (bits >> option & 1) != 0;
    }

    /// <summary>The option a car shows for a category: the saved one when it is owned and fits, else stock.</summary>
    public static int Installed(SaveData d, string carId, ModCategory c)
    {
        int option = d.Mods.GetValueOrDefault(carId)?.GetValueOrDefault(c.Id) ?? 0;
        return option > 0 && option < c.Options.Length && Owns(d, carId, c, option) && Fits(carId, c) ? option : 0;
    }

    /// <summary>What the car wears, or null when it is completely stock.</summary>
    public static CarLook? Look(SaveData d, string carId)
    {
        var look = new CarLook([.. All.Select(c => Installed(d, carId, c))], d.Shop.Cars.GetValueOrDefault(carId));
        return look.IsStock ? null : look;
    }

    /// <summary>Credits spent on a car's customization; selling the car returns part of it.</summary>
    public static double Spent(SaveData d, CarSpec car)
    {
        if (d.ModsOwned.GetValueOrDefault(car.Id) is not { } owned) return 0;
        double total = 0;
        foreach (var c in All)
            if (owned.GetValueOrDefault(c.Id) is long bits and not 0)
                for (int o = 1; o < Math.Min(63, c.Options.Length); o++)
                    if ((bits >> o & 1) != 0) total += Price(car, c, o);
        return total;
    }

    /// <summary>Folds the v1 five-slot fields into the registry maps. Safe to run on any save, any number of times.</summary>
    public static void Migrate(SaveData d)
    {
        d.Mods ??= []; d.ModsOwned ??= [];
        foreach (var (car, styles) in d.Parts ?? [])
            for (int s = 0; s < Math.Min(styles.Length, BodySlots.Length); s++)
                if (styles[s] > 0) Map(d.Mods, car)[BodySlots[s]] = styles[s];
        foreach (var (car, masks) in d.PartsOwned ?? [])
            for (int s = 0; s < Math.Min(masks.Length, BodySlots.Length); s++)
                if (masks[s] != 0) MapOwned(d.ModsOwned, car)[BodySlots[s]] = MapOwned(d.ModsOwned, car).GetValueOrDefault(BodySlots[s]) | (uint)masks[s];
        foreach (var (car, color) in d.PartColor ?? [])
            if (color > 0)
            {
                // Kit colours were free in v1, so carry them over as owned.
                Map(d.Mods, car)["kitcolor"] = color;
                MapOwned(d.ModsOwned, car)["kitcolor"] = MapOwned(d.ModsOwned, car).GetValueOrDefault("kitcolor") | 1L << color;
            }
        d.Parts = null; d.PartsOwned = null; d.PartColor = null;
    }

    private static Dictionary<string, int> Map(Dictionary<string, Dictionary<string, int>> all, string car) =>
        all.TryGetValue(car, out var m) ? m : all[car] = [];
    private static Dictionary<string, long> MapOwned(Dictionary<string, Dictionary<string, long>> all, string car) =>
        all.TryGetValue(car, out var m) ? m : all[car] = [];

    internal static void Own(SaveData d, string carId, ModCategory c, int option) =>
        MapOwned(d.ModsOwned, carId)[c.Id] = MapOwned(d.ModsOwned, carId).GetValueOrDefault(c.Id) | 1L << option;
    internal static void Put(SaveData d, string carId, ModCategory c, int option)
    {
        var m = Map(d.Mods, carId);
        if (option == 0) m.Remove(c.Id); else m[c.Id] = option;
    }
}
