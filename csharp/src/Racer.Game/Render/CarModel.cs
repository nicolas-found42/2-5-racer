using Racer.Core;

namespace Racer.Game.Render;

/// <summary>A car body in one paint.</summary>
public sealed class CarModel
{
    public required CarSpec Spec;
    public required string Name;
    public required double[] Tint;
    public required int Paint;
    public int Sx, Sy, Sz;
    public double WorldScale;
    public int Sw, Sh, N;
    /// <summary>Per-pixel customization shading, or null for factory paint.</summary>
    public CarShade? Shade;
    // Exhaust mouths in stock coordinates, with suspension drop already applied.
    public V3[] Outlets = [];

    private static readonly Dictionary<string, CarModel> Models = [];

    public static CarModel Get(string id, int paintIdx = 0)
    {
        var spec = Catalog.ById[id];
        var paints = spec.Paints;
        if (paintIdx < 0 || paintIdx >= paints.Count) paintIdx = 0;
        string key = id + ":" + paintIdx;
        lock (Models)
        {
            if (Models.TryGetValue(key, out var hit)) return hit;
            int f = spec.Factory, fr = f >> 16, fg = (f >> 8) & 255, fb = f & 255;
            double max = Math.Max(1, Math.Max(fr, Math.Max(fg, fb)));
            double ws = Catalog.WorldScale;
            var m = new CarModel
            {
                Spec = spec, Name = key, Paint = paintIdx != 0 ? paints[paintIdx].Body : 0,
                Tint = [fr / max, fg / max, fb / max, Math.Max(23, max * .44)],
                Sx = spec.Sx, Sy = spec.Sy, Sz = spec.Sz, WorldScale = ws,
                Sw = (int)Math.Ceiling(spec.Sx * ws), Sh = (int)Math.Ceiling(spec.Sy * ws), N = (int)Math.Ceiling(spec.Sz * ws),
            };
            Models[key] = m;
            return m;
        }
    }
}
