using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Racer.Core;

public enum PartSlot { Front, Skirts, Rear, Hood, Spoiler }

/// <summary>Where cosmetic parts bolt onto one car, measured from its mesh by tools/car_fit.py. Voxel units; x runs to the nose.</summary>
public sealed class CarFit
{
    [JsonPropertyName("x0")] public double X0 { get; set; }
    [JsonPropertyName("x1")] public double X1 { get; set; }
    [JsonPropertyName("yc")] public double Yc { get; set; }
    [JsonPropertyName("hw")] public double Hw { get; set; }
    [JsonPropertyName("h")] public double H { get; set; }
    [JsonPropertyName("hx")] public double HoodX { get; set; }
    [JsonPropertyName("hz")] public double HoodZ { get; set; }
    [JsonPropertyName("dx")] public double DeckX { get; set; }
    [JsonPropertyName("dz")] public double DeckZ { get; set; }
    [JsonPropertyName("sz")] public double SillZ { get; set; }
    [JsonPropertyName("sw")] public double SillHalf { get; set; }
    [JsonPropertyName("sx0")] public double SkirtX0 { get; set; }
    [JsonPropertyName("sx1")] public double SkirtX1 { get; set; }
    [JsonPropertyName("wr")] public double Wr { get; set; }
    [JsonPropertyName("wf")] public double Wf { get; set; }
    [JsonPropertyName("r")] public double R { get; set; }
    [JsonPropertyName("wheels")] public bool Wheels { get; set; }
    [JsonPropertyName("skirts")] public bool Skirts { get; set; }
    [JsonPropertyName("nz")] public double NoseZ { get; set; }
    [JsonPropertyName("nw")] public double NoseHalf { get; set; }
    [JsonPropertyName("tz")] public double TailZ { get; set; }
    [JsonPropertyName("tw")] public double TailHalf { get; set; }
    public double Nz => NoseZ;
    public double Tz => TailZ;
    public double Tw => TailHalf;
    public double Hx => HoodX;
    public double Hz => HoodZ;
    public double Dx => DeckX;
    public double Dz => DeckZ;
    public double Sw => SillHalf;
    public double Sz => SillZ;
    [JsonPropertyName("roof")] public double RoofX { get; set; }
    [JsonPropertyName("body")] public string Body { get; set; } = "trunk";
    [JsonPropertyName("cat")] public string Category { get; set; } = "";
    [JsonPropertyName("tt")] public double TailTop { get; set; }
    [JsonPropertyName("rz")] public double RailZ { get; set; }
    public double Tt => TailTop;
    public double Rz => RailZ;
    public double L => X1 - X0 + 1;
    public double W => Hw * 2;
    /// <summary>Height field sampled on GridX stations from tail to nose and GridY lateral fractions (absolute top z).</summary>
    [JsonPropertyName("tg")] public double[] TopGrid { get; set; } = [];
    /// <summary>Front contour: GridZ rows of z offsets and GridY lateral fractions holding x - X1 (negative).</summary>
    [JsonPropertyName("ng")] public double[] NoseGrid { get; set; } = [];
    /// <summary>Tail contour: GridZ rows of z offsets and GridY lateral fractions holding x - X0 (positive).</summary>
    [JsonPropertyName("rg")] public double[] RearGrid { get; set; } = [];
    /// <summary>Half-width of the body side at SideN stations from SkirtX0 to SkirtX1.</summary>
    [JsonPropertyName("sgw")] public double[] SideGridW { get; set; } = [];
    /// <summary>Lower edge z of the body side at the same stations.</summary>
    [JsonPropertyName("sgz")] public double[] SideGridZ { get; set; } = [];
    [JsonPropertyName("slots")] public List<string> Slots { get; set; } = [];

    public const int GridX = 17, GridY = 5, GridZ = 5, SideN = 9;
    public static readonly double[] YFrac = [0, .22, .44, .66, .84];
    public static readonly double[] ZOff = [0, 4, 9, 15, 22];

    public bool Has(PartSlot slot) => Slots.Contains(slot.ToString().ToLowerInvariant());
    public bool IsPickup => Body == "pickup";
    public bool IsHatch => Body == "hatch";

    private static (int I, double T) Cell(double[] nodes, double v)
    {
        if (nodes.Length < 2 || v <= nodes[0]) return (0, 0);
        if (v >= nodes[^1]) return (nodes.Length - 1, 0);
        int i = 0;
        while (i < nodes.Length - 2 && v > nodes[i + 1]) i++;
        return (i, (v - nodes[i]) / (nodes[i + 1] - nodes[i]));
    }

    private static double Bilinear(double[] grid, double x, double y, int nx, double xFrac, double yFrac)
    {
        if (grid.Length < nx) return 0;
        double gx = Math.Clamp(xFrac, 0, 1) * (nx - 1), gy = Math.Clamp(yFrac, 0, 1) * (GridY - 1);
        int ix = Math.Min(nx - 2, (int)gx), iy = Math.Min(GridY - 2, (int)gy);
        double tx = gx - ix, ty = gy - iy;
        double a = grid[ix * GridY + iy], b = grid[(ix + 1) * GridY + iy], c = grid[ix * GridY + iy + 1], d = grid[(ix + 1) * GridY + iy + 1];
        return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty;
    }

    /// <summary>Top surface height at (x, y), bilinearly interpolated from the measured grid.</summary>
    public double TopAt(double x, double y)
    {
        if (TopGrid.Length < GridX * GridY) return HoodZ;
        return Bilinear(TopGrid, 0, 0, GridX, (x - X0) / Math.Max(1, X1 - X0), Math.Abs(y - Yc) / (YFrac[^1] * Math.Max(1, Hw)));
    }

    public double TopCenter(double x) => TopAt(x, Yc);

    private static double Contour(double[] grid, double y, double z, double baseZ, double origin, double limit)
    {
        if (grid.Length < GridZ * GridY) return limit;
        var (iz, tz) = Cell(ZOff, z - baseZ);
        // Contour rows are indexed by z (outer), columns by the lateral fraction |y-yc| / (0.84 hw).
        double gy = Math.Clamp(Math.Abs(y) / (YFrac[^1] * Math.Max(1, limit)), 0, 1.0) * (GridY - 1);
        int iy = Math.Min(GridY - 2, (int)gy); double ty = gy - iy;
        double a = grid[iz * GridY + iy], b = grid[iz * GridY + iy + 1], c = grid[(iz + 1) * GridY + iy], d = grid[(iz + 1) * GridY + iy + 1];
        double v = (a * (1 - ty) + b * ty) * (1 - tz) + (c * (1 - ty) + d * ty) * tz;
        return origin + v;
    }

    /// <summary>Most forward body x at (y, z) from the measured nose contour (absolute x).</summary>
    public double NoseX(double y, double z) => Contour(NoseGrid, y - Yc, z, NoseZ, X1, Hw);
    /// <summary>Rear-most body x at (y, z) from the measured tail contour (absolute x).</summary>
    public double RearX(double y, double z) => Contour(RearGrid, y - Yc, z, TailZ, X0, Hw);

    /// <summary>Body-side half-width and lower edge z at x, from the sill stations.</summary>
    public (double W, double Z) SideAt(double x)
    {
        if (SideGridW.Length < SideN || SideGridZ.Length < SideN) return (SillHalf, SillZ);
        double f = Math.Clamp((x - SkirtX0) / Math.Max(1, SkirtX1 - SkirtX0), 0, 1) * (SideN - 1);
        int i = Math.Min(SideN - 2, (int)f); double t = f - i;
        return (SideGridW[i] * (1 - t) + SideGridW[i + 1] * t, SideGridZ[i] * (1 - t) + SideGridZ[i + 1] * t);
    }

    private static readonly Dictionary<string, CarFit> All = Load();
    public static CarFit? For(string carId) => All.GetValueOrDefault(carId);

    private static Dictionary<string, CarFit> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("fit.json")
            ?? throw new InvalidOperationException("fit.json is not embedded");
        return JsonSerializer.Deserialize<Dictionary<string, CarFit>>(stream) ?? [];
    }
}

/// <summary>The five cosmetic slots, their styles, colours and prices.</summary>
public static class Parts
{
    public const int Slots = 5;
    public static readonly string[] SlotNames = ["Front", "Skirts", "Rear", "Hood", "Spoiler"];
    /// <summary>Style 0 is the stock look and is always free.</summary>
    public static readonly string[][] StyleNames =
    [
        ["Stock", "Contour lip", "GT splitter", "Corner kit", "Vented fascia", "Bull bar"],
        ["Stock", "Aero blade", "Stepped splitter", "Vented skirt", "Winglet rail", "Widebody pods"],
        ["Stock", "Spat lip", "Shark-fin diffuser", "GT3 diffuser", "Vented surround", "Rear bar"],
        ["Stock", "Rally scoop", "Twin vents", "Power dome", "Carbon hood", "Gill louvers"],
        ["Stock", "Deck lip", "Ducktail", "Sport wing", "GT swan-neck", "Active blade"],
    ];
    /// <summary>Colour 0 follows the car's paint.</summary>
    public static readonly (string Name, int Rgb)[] Colors = [("Body", -1), ("Carbon", 0x4a5160), ("White", 0xecedf0), ("Red", 0xd62a2a)];
    private static readonly double[] SlotRate = [.035, .030, .035, .045, .045];
    private static readonly double[] StyleTier = [0, 1, 1.3, 1.6, 2.0, 1.9];

    public static int Styles(int slot) => StyleNames[slot].Length;

    public static int Price(CarSpec car, int slot, int style)
    {
        if (style <= 0) return 0;
        return Math.Max(150, (int)Math.Round(car.Price * SlotRate[slot] * StyleTier[style] / 50) * 50);
    }

    /// <summary>The slots this car can take; bikes have none.</summary>
    public static bool Fits(string carId, int slot) => CarFit.For(carId)?.Has((PartSlot)slot) ?? false;

    public static int[] Installed(SaveData d, string carId)
    {
        var have = d.Parts.GetValueOrDefault(carId);
        var owned = d.PartsOwned.GetValueOrDefault(carId);
        var result = new int[Slots];
        for (int s = 0; s < Slots; s++)
        {
            int style = have != null && s < have.Length ? have[s] : 0;
            bool bought = owned != null && s < owned.Length && (owned[s] >> style & 1) != 0;
            result[s] = style > 0 && style < Styles(s) && bought && Fits(carId, s) ? style : 0;
        }
        return result;
    }

    public static bool Owns(SaveData d, string carId, int slot, int style)
    {
        if (style <= 0) return true;
        var owned = d.PartsOwned.GetValueOrDefault(carId);
        return owned != null && slot < owned.Length && (owned[slot] >> style & 1) != 0;
    }

    public static int Color(SaveData d, string carId) => Math.Clamp(d.PartColor.GetValueOrDefault(carId), 0, Colors.Length - 1);

    /// <summary>What the car wears, or null when it is stock.</summary>
    public static Loadout? Loadout(SaveData d, string carId)
    {
        var styles = Installed(d, carId);
        return styles.All(s => s == 0) ? null : new Loadout(styles, Color(d, carId));
    }

    /// <summary>Credits spent on a car's parts; selling the car returns part of it.</summary>
    public static double Spent(SaveData d, CarSpec car)
    {
        var owned = d.PartsOwned.GetValueOrDefault(car.Id);
        if (owned == null) return 0;
        double total = 0;
        for (int s = 0; s < Math.Min(Slots, owned.Length); s++)
            for (int style = 1; style < Styles(s); style++)
                if ((owned[s] >> style & 1) != 0) total += Price(car, s, style);
        return total;
    }
}

/// <summary>A set of part styles, one per slot, and a colour.</summary>
public sealed record Loadout(int[] Styles, int Color)
{
    public string Key => string.Join("", Styles) + ":" + Color;
}
