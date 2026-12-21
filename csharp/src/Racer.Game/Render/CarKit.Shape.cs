using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    internal static double Clamp(double v, double lo, double hi) => Math.Max(lo, Math.Min(hi, v));
    internal static double Smooth(double t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    internal static double Const(double v) => v;
    internal static double Norm(double x, double x0, double x1) => Clamp((x - x0) / Math.Max(1e-9, x1 - x0), 0, 1);

    /// <summary>Trucks, pickups, vans and tall box utilities get guard/valance variants instead of low car aero.</summary>
    internal static bool Utility(CarFit f) => f.Category == "truck" && (f.Body == "pickup" || f.H / Math.Max(1, f.L) > 0.35 || f.Nz / Math.Max(1, f.H) > 0.18);
    internal static bool Muscle(CarFit f) => f.Category == "muscle";
    internal static bool Exotic(CarFit f) => f.Category == "exotic";
    internal static bool LowNose(CarFit f) => !Utility(f) && f.H / Math.Max(1, f.L) < 0.285;

    /// <summary>Approximate visible nose surface x at (y, z); cells are floored so add one voxel.</summary>
    internal static double FrontSurf(CarFit f, double y, double z) => Math.Min(f.X1 + 0.8, f.NoseX(y, z) + 0.9);
    /// <summary>Approximate visible tail surface x at (y, z).</summary>
    internal static double RearSurf(CarFit f, double y, double z) => Math.Max(f.X0 - 0.8, f.RearX(y, z) - 0.9);
    /// <summary>Approximate visible top surface z at (x, y).</summary>
    internal static double TopSurf(CarFit f, double x, double y) => Math.Max(0.5, Math.Min(f.H + 1.2, f.TopAt(x, y) + 0.35));

    /// <summary>Front lip wraps out to this half width; keep clear of tyres and the pad edge.</summary>
    internal static double WrapHalf(CarFit f) => Math.Min(f.Hw * 0.94, f.Hw + 1.5);
    internal static double FrontWrap(CarFit f, double y, double z, double proud) => Math.Min(f.X1 + 7.5, FrontSurf(f, y, z) + proud);
    internal static double RearWrap(CarFit f, double y, double z, double proud) => Math.Max(f.X0 - 4.5, RearSurf(f, y, z) - proud);

    /// <summary>A curved strip or plate hugging the nose face between y0 and y1 and zLo(y)..zHi(y).</summary>
    internal static void FrontPatch(Builder b, CarFit f, double y0, double y1, Func<double, double> zLo, Func<double, double> zHi,
        double proud, double thick, int rgb, int gloss = 45, int flags = 0, int stations = 5, Action<Builder, double>? extra = null)
    {
        if (y1 - y0 < 0.4) return;
        stations = Math.Max(2, stations);
        var rings = new List<V3[]>();
        for (int i = 0; i < stations; i++)
        {
            double y = y0 + (y1 - y0) * i / (stations - 1);
            double lo = Math.Min(zLo(y), zHi(y) - 0.5), hi = Math.Max(zLo(y) + 0.5, zHi(y));
            lo = Math.Max(1.2, lo); hi = Math.Min(f.H + 1.0, hi);
            // Sample the nose contour at both edges of the patch so raked fascias do not leave it
            // floating at one end and buried at the other.
            double surfLo = FrontSurf(f, y, lo), surfHi = FrontSurf(f, y, hi);
            double xLo = FrontWrap(f, y, lo, proud), xHi = FrontWrap(f, y, hi, proud);
            double xBackLo = Math.Min(xLo - thick, surfLo - 1.2), xBackHi = Math.Min(xHi - thick, surfHi - 1.2);
            rings.Add([new V3(xBackLo, y, lo), new V3(xLo, y, lo), new V3(xHi, y, hi), new V3(xBackHi, y, hi)]);
        }
        b.With(rgb, () => b.Loft(rings), gloss, flags);
    }

    /// <summary>A curved strip or plate hugging the tail face between y0 and y1 and zLo(y)..zHi(y).</summary>
    internal static void RearPatch(Builder b, CarFit f, double y0, double y1, Func<double, double> zLo, Func<double, double> zHi,
        double proud, double thick, int rgb, int gloss = 45, int flags = 0, int stations = 5)
    {
        if (y1 - y0 < 0.4) return;
        stations = Math.Max(2, stations);
        var rings = new List<V3[]>();
        for (int i = 0; i < stations; i++)
        {
            double y = y0 + (y1 - y0) * i / (stations - 1);
            double lo = Math.Max(1.2, Math.Min(zLo(y), zHi(y) - 0.5)), hi = Math.Min(f.H + 1.0, Math.Max(zLo(y) + 0.5, zHi(y)));
            double surfLo = RearSurf(f, y, lo), surfHi = RearSurf(f, y, hi);
            double xLo = RearWrap(f, y, lo, proud), xHi = RearWrap(f, y, hi, proud);
            double xInLo = Math.Max(xLo + thick, surfLo + 1.2), xInHi = Math.Max(xHi + thick, surfHi + 1.2);
            rings.Add([new V3(xLo, y, lo), new V3(xInLo, y, lo), new V3(xInHi, y, hi), new V3(xHi, y, hi)]);
        }
        b.With(rgb, () => b.Loft(rings), gloss, flags);
    }

    /// <summary>An extruded tail section (vertical fin/spat/beam) hugging x = RearSurf(y) at stations.</summary>
    internal static V3[] XZRing(double xFront, double xBack, double zLo, double zHi) =>
        [new V3(xFront, 0, zLo), new V3(xBack, 0, zLo), new V3(xBack, 0, zHi), new V3(xFront, 0, zHi)];

    /// <summary>Height of a small rounded tube path above a point, used for winglets and frames.</summary>
    internal static V3 AtX(double x, double y, double z) => new(x, y, z);
}
