using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    /// <summary>Half-width of the nose surface at a given x and z, from the measured nose contour.</summary>
    private static double HalfWidthAt(CarFit f, double x, double z)
    {
        double c = f.Yc;
        if (f.NoseX(c, z) < x) return 0;
        double lo = 0, hi = Math.Max(1, f.Hw * 0.98);
        for (int i = 0; i < 14; i++)
        {
            double mid = (lo + hi) * 0.5;
            if (f.NoseX(c + mid, z) >= x) lo = mid; else hi = mid;
        }
        return lo;
    }

    /// <summary>Front-corner aero: one swept dive plane per side, stacked double planes, or small vertical corner fins.</summary>
    private static void CanardKit(Builder b, CarFit f, int style)
    {
        double k = Clamp(Scale(f), 0.82, 1.12);
        double span = Math.Max(2.0, f.Hz - f.Nz);
        double zLow = Clamp(f.Nz + 0.30 * span, 2.8, Math.Max(2.8, f.Hz - 4.6));
        double xMid = f.X1 - Clamp(0.050 * f.L, 4.2, 7.5);
        if (style == 3) { CornerFins(b, f, k, zLow, xMid); return; }
        foreach (int s in new[] { -1, 1 })
        {
            Winglet(b, f, s, zLow, k, 1.0, xMid);
            if (style == 2)
            {
                double z2 = Math.Min(zLow + 2.7 * k, f.Hz - 2.5);
                Winglet(b, f, s, z2, k * 0.84, 0.78, xMid + 0.6);
            }
        }
    }

    /// <summary>A compact swept carbon dive plane bolted to the bumper corner, protruding outboard from the nose side.</summary>
    private static void Winglet(Builder b, CarFit f, int s, double z, double k, double scale, double xMid)
    {
        double chord = Clamp(0.042 * f.L, 5.0, 7.0) * k * scale;
        double rise = 1.55 * k * scale;
        double zc = z + 0.5 * scale;
        double halfF = MeshSide(b.Source, f, xMid + chord * 0.5, zc, s);
        double halfR = MeshSide(b.Source, f, xMid - chord * 0.5, zc + rise * 0.5, s);
        double half = Math.Min(halfF, halfR);
        if (half < 2.0) half = HalfWidthAt(f, xMid, zc);
        if (half < 2.0) half = f.NoseHalf > 1 ? f.NoseHalf : f.Hw * 0.7;
        double yRoot = f.Yc + s * Math.Max(2.0, half - 1.15);
        double yTip = f.Yc + s * (Math.Max(halfF, halfR) + 4.0 * k);
        Bracket(b, new V3(xMid, yRoot, z + rise * .39 - .25), .48 * k);
        var top = new[]
        {
            new V3(xMid + chord * 0.55, yRoot, z + 0.08),
            new V3(xMid + chord * 0.30, yTip, z + rise * 0.55),
            new V3(xMid - chord * 0.55, yTip, z + rise),
            new V3(xMid - chord * 0.55, yRoot, z + rise * 0.78),
        };
        Detail(b, Carbon, 95, () => b.Slab(top, new V3(0, 0, 1.05 * k * scale), V3.Up, false));
        var fin = new[]
        {
            new V3(xMid + chord * 0.28, yTip, z + rise * 0.55),
            new V3(xMid - chord * 0.52, yTip, z + rise),
            new V3(xMid - chord * 0.52, yTip, z + rise + 1.65 * k * scale),
            new V3(xMid + chord * 0.16, yTip, z + rise * 0.55 + 1.25 * k * scale),
        };
        Painted(b, 105, () => b.Slab(fin, new V3(0, s * 0.42, 0), new V3(0, s, 0), false));
    }

    /// <summary>Two vertical carbon corner fins standing on the front bumper corners.</summary>
    private static void CornerFins(Builder b, CarFit f, double k, double zLow, double xMid)
    {
        double c = f.Yc;
        double zLo = Math.Max(2.6, zLow + 0.15);
        double zHi = Math.Min(f.Hz - 1.8, zLo + Clamp(4.6 * k, 3.8, 5.4));
        if (zHi < zLo + 2.4) zHi = zLo + 2.4;
        double zMid = (zLo + zHi) * 0.5;
        double chord = Clamp(0.042 * f.L, 5.0, 6.8) * k;
        for (int s = -1; s <= 1; s += 2)
        {
            double half = MeshSide(b.Source, f, xMid, zMid, s);
            if (half < 2.0) half = HalfWidthAt(f, xMid, zMid);
            if (half < 2.0) half = f.NoseHalf > 1 ? f.NoseHalf : f.Hw * 0.7;
            double ys = c + s * (Math.Max(2.0, half - 0.85) + 2.6 * k);
            Bracket(b, new V3(xMid - .4 * chord, ys - s * 2.5 * k, zMid), .6 * k);
            var plate = new[]
            {
                new V3(xMid - chord * 0.85, ys, zLo),
                new V3(xMid + chord * 0.35, ys, zLo + 0.20),
                new V3(xMid - chord * 0.20, ys, zHi),
                new V3(xMid - chord * 0.80, ys, zHi - 0.14),
            };
            Painted(b, 105, () => b.Slab(plate, new V3(0, s * 2.6 * k, 0), new V3(0, s, 0), false));
            var cap = new[]
            {
                new V3(xMid - chord * 0.76, ys + s * .15, zHi - 0.50),
                new V3(xMid - chord * 0.32, ys + s * .15, zHi - 0.42),
                new V3(xMid - chord * 0.22, ys + s * .15, zHi - 0.04),
                new V3(xMid - chord * 0.72, ys + s * .15, zHi - 0.12),
            };
            Detail(b, CarbonHi, 85, () => b.Slab(cap, new V3(0, s * 0.5, 0), new V3(0, s, 0), false));
        }
    }
}
