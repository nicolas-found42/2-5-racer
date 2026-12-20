using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Racer.Core;

public enum PartSlot { Front, Skirts, Rear, Hood, Spoiler }

/// <summary>One measured wheel: centre (x, z), tyre and stock rim radii, outer and inner tyre faces as distances from the centre line, and the gap up to the arch.</summary>
public readonly record struct Wheel(double X, double Z, double R, double Rim, double Face, double Inner, double Gap, double CenterY);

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
    /// <summary>Wheels measured from the triangles by tools/car_mesh_fit.py: rear axle then front, WheelFields numbers each. Empty for bikes.</summary>
    [JsonPropertyName("wh")] public double[] WheelData { get; set; } = [];

    public const int GridX = 17, GridY = 5, GridZ = 5, SideN = 9;
    public static readonly double[] YFrac = [0, .22, .44, .66, .84];
    public static readonly double[] ZOff = [0, 4, 9, 15, 22];

    public bool Has(PartSlot slot) => Slots.Contains(slot.ToString().ToLowerInvariant());
    public bool IsPickup => Body == "pickup";
    public bool IsBike => Body == "bike";
    public const int WheelFields = 8;
    public bool HasWheels => WheelData.Length == 2 * WheelFields;
    /// <summary>One axle (0 rear, 1 front) as measured; null for bikes.</summary>
    public Wheel? WheelAt(int axle)
    {
        if (!HasWheels) return null;
        var w = WheelData.AsSpan(axle * WheelFields, WheelFields);
        return new Wheel(w[0], w[1], w[2], w[3], w[4], w[5], w[6], w[7]);
    }
    /// <summary>How far the body can drop before its lowest edge nears the ground (voxels).</summary>
    public double Clearance => Math.Min(Math.Min(NoseZ, TailZ), SideGridZ.Length > 0 ? SideGridZ.Min() : SillZ);
    public bool IsHatch => Body == "hatch";

    private static (int I, double T) Cell(double[] nodes, double v)
    {
        if (nodes.Length < 2 || v <= nodes[0]) return (0, 0);
        if (v >= nodes[^1]) return (nodes.Length - 2, 1);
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
        if (grid.Length < GridZ * GridY) return origin;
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
