using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private static void Rear(Builder b, CarFit f, int style, int color)
    {
        switch (style)
        {
            case 1: RearSpatLip(b, f); break;
            case 2: RearSharkFins(b, f); break;
            case 3: RearGt3Diffuser(b, f); break;
            case 4: RearVented(b, f); break;
            default: RearBar(b, f); break;
        }
    }

    private static double TailW(CarFit f) => Math.Min(f.Hw * 0.92, Math.Max(f.Tw + 2.5, f.Hw * 0.82));
    private static double TailLow(CarFit f) => Math.Max(2.2, f.Tz - 0.3);
    private static double TailCap(CarFit f)
    {
        double lo = TailLow(f);
        return Math.Max(lo + 3.2, Math.Min(f.Dz - 1.5, f.Tz + Math.Max(4.0, 0.36 * (f.Hz - f.Tz))));
    }

    /// <summary>Compact lower valance lip with raised corner spats, all hugging the tail contour.</summary>
    private static void RearSpatLip(Builder b, CarFit f)
    {
        double c = f.Yc, w = TailW(f), z0 = TailLow(f);
        bool utility = Utility(f);
        double h = utility ? 2.5 : (Muscle(f) ? 2.9 : 2.4);
        double z1 = Math.Min(TailCap(f), z0 + h);
        RearPatch(b, f, c - w * 0.94, c + w * 0.94, _ => z0, _ => z1, 0.74, 1.15, b.Rgb, 95, b.Flags, 13);
        RearPatch(b, f, c - w * 0.90, c + w * 0.90, _ => z1 - 0.42, _ => z1 + 0.14, 0.86, 0.90, CarbonHi, 85, 0, 11);
        RearPatch(b, f, c - w * 0.92, c + w * 0.92, _ => z0 - 0.10, _ => z0 + 0.26, 0.70, 0.9, Deeper, 55, 0, 9);
        foreach (int s in new[] { -1, 1 })
        {
            // Raised corner spat wrapping from the lip up around the corner of the bumper.
            double inner = c + s * w * 0.72, outer = c + s * Math.Min(f.Hw * 0.97, w * 1.02);
            var (ya, yb) = Sorted(inner, outer);
            RearPatch(b, f, ya, yb, _ => utility ? z0 + 0.1 : z0 + 0.15, _ => Math.Min(TailCap(f), z0 + (utility ? 3.4 : 3.8)), 0.55, 0.95, Carbon, 70, 0, 4);
            if (utility)
                RearPatch(b, f, ya + 0.55, yb - 0.55, _ => z0 + 0.85, _ => z0 + 1.45, 0.72, 0.8, 0x7d8693, 85, 0, 3);
            else
                RearPatch(b, f, ya + 0.4, yb - 0.4, _ => z0 + 1.1, _ => z0 + 1.45, 0.69, 0.75, CarbonHi, 85, 0, 3);
        }
    }

    /// <summary>Low diffuser tray with four slim fins under the rear valance.</summary>
    private static void RearSharkFins(Builder b, CarFit f)
    {
        double c = f.Yc, w = TailW(f), zB = Math.Max(2.0, f.Tz - 0.4);
        bool utility = Utility(f);
        if (utility)
        {
            foreach (int s in new[] { -1, 1 })
            {
                double yc = c + s * Math.Min(w * 0.62, f.Hw * 0.64);
                Bracket(b, new V3(RearSurf(f, yc, zB + 1.2) + .5, yc, zB + 1.2), .78);
                RearPatch(b, f, yc - 1.9, yc + 1.9, _ => zB + 0.2, _ => Math.Min(TailCap(f), zB + 3.8), 0.58, 0.95, Carbon, 65, 0, 4);
                RearPatch(b, f, yc - 1.25, yc + 1.25, _ => zB + 0.65, _ => Math.Min(TailCap(f), zB + 3.1), 0.72, 0.6, Deeper, 55, 0, 3);
                foreach (double fz in new[] { 0.42, 0.70 })
                {
                    double z = zB + 0.65 + (Math.Min(TailCap(f), zB + 3.1) - zB - 0.65) * fz;
                    RearPatch(b, f, yc - 1.15, yc + 1.15, _ => z - 0.16, _ => z + 0.16, 0.80, 0.5, CarbonHi, 80, 0, 3);
                }
            }
            return;
        }
        double half = Math.Min(w * 0.60, f.Hw * 0.64);
        double zTop = zB + 1.35;
        RearPatch(b, f, c - half, c + half, _ => zB - 0.35, _ => zTop, 0.80, 1.25, b.Rgb, 95, b.Flags, 11);
        RearPatch(b, f, c - half * 0.94, c + half * 0.94, _ => zTop - 0.28, _ => zTop + 0.14, 0.92, 0.90, CarbonHi, 85, 0, 9);
        // Four slim swept fins under the tray, tucked inside the bumper width.
        double[] fracs = [-0.72, -0.28, 0.28, 0.72];
        double zBot = Math.Max(1.8, zB - 1.05);
        foreach (double fr in fracs)
        {
            double y = c + fr * half;
            double surf = RearSurf(f, y, zB);
            Bracket(b, new V3(surf + .8, y, zTop - .35), .48);
            var fin = new[]
            {
                new V3(surf + 1.2, y, zTop - 0.15), new V3(surf - 0.45, y, zTop - 0.25),
                new V3(surf - 0.15, y, zBot), new V3(surf + 1.2, y, zBot + 0.3),
            };
            b.With(fr is > -0.5 and < 0.5 ? Carbon : Dark, () => b.Slab(fin, new V3(0, 0.5, 0), new V3(0, 1, 0), false), 75, 0);
        }
    }

    /// <summary>Wide low rear diffuser: tray, two outer strakes and a body-colour top lip.</summary>
    private static void RearGt3Diffuser(Builder b, CarFit f)
    {
        double c = f.Yc, w = TailW(f), zB = Math.Max(2.0, f.Tz - 0.35);
        bool utility = Utility(f);
        double half = Math.Min(w * (utility ? 0.70 : 0.86), f.Hw * 0.88);
        double zTop = Math.Min(TailCap(f), zB + (utility ? 1.5 : 2.0));
        RearPatch(b, f, c - half, c + half, _ => zB - 0.25, _ => zTop, 0.80, 1.25, b.Rgb, 95, b.Flags, 13);
        RearPatch(b, f, c - half * 0.96, c + half * 0.96, _ => zTop - 0.28, _ => zTop + 0.14, 0.92, 0.90, utility ? Carbon : CarbonHi, utility ? 75 : 85, 0, 11);
        if (utility)
        {
            double yh = Math.Min(half * 0.72, f.Hw * 0.55);
            double s0 = RearSurf(f, c, zB);
            b.With(0x6f7884, () => b.Ramp(Math.Max(f.X0 - 3.0, s0 - 1.0), Math.Min(f.Wr - f.R - 1.5, s0 + 3.8), c - yh, c + yh, zB - 0.45, zB, zB + 0.35), 80, 0);
            return;
        }
        // Two outer strakes plus two short inner fins under the tray.
        double zBot = Math.Max(1.8, zB - 0.85);
        foreach (double fr in new[] { -0.82, -0.38, 0.38, 0.82 })
        {
            double y = c + fr * half;
            double surf = RearSurf(f, y, zB);
            double len = Math.Abs(fr) > 0.6 ? 0.85 : 0.55;
            var fin = new[]
            {
                new V3(surf + 1.1, y, zTop - 0.12), new V3(surf - len, y, zTop - 0.24),
                new V3(surf - len * 0.7, y, zBot), new V3(surf + 1.1, y, zBot + 0.3),
            };
            b.With(Math.Abs(fr) > 0.6 ? Dark : Carbon, () => b.Slab(fin, new V3(0, 0.52, 0), new V3(0, 1, 0), false), 75, 0);
        }
        // Short gurney lip across the centre top edge.
        RearPatch(b, f, c - half * 0.70, c + half * 0.70, _ => zTop + 0.08, _ => zTop + 0.42, 0.86, 0.8, CarbonHi, 85, 0, 7);
    }

    /// <summary>Twin compact vented corner panels on the lower bumper with a body-colour brow.</summary>
    private static void RearVented(Builder b, CarFit f)
    {
        double c = f.Yc, w = TailW(f);
        bool utility = Utility(f);
        double z0 = Math.Max(2.3, f.Tz + 0.1);
        double z1 = Math.Min(TailCap(f), z0 + (utility ? 4.1 : 4.2));
        double inner = Math.Max(0.27 * f.Hw, 0.22 * w), outer = Math.Min(w * 0.88, f.Hw * 0.86);
        if (outer < inner + 4.2) outer = inner + 4.2;
        int frameRgb = utility ? 0x7d8693 : Carbon;
        for (int s = -1; s <= 1; s += 2)
        {
            double y0 = c + s * inner, y1 = c + s * outer;
            var (lo, hi) = Sorted(y0, y1);
            RearPatch(b, f, lo, hi, _ => z0, _ => z1, 0.56, 1.0, frameRgb, 70, 0, 6);
            RearPatch(b, f, lo + 0.55, hi - 0.55, _ => z0 + 0.5, _ => z1 - 0.42, 0.68, 0.6, Deeper, 55, 0, 5);
            foreach (double fz in new[] { 0.36, 0.66 })
            {
                double z = z0 + (z1 - z0) * fz;
                RearPatch(b, f, lo + 0.7, hi - 0.7, _ => z - 0.22, _ => z + 0.22, 0.78, 0.5, utility ? Dark : CarbonHi, 80, 0, 4);
            }
            RearPatch(b, f, lo + 0.2, hi - 0.2, _ => z1 - 0.05, _ => z1 + 0.42, 0.64, 0.8, b.Skin, 105, b.Flags, 5);
            if (utility)
                RearPatch(b, f, lo + 0.9, lo + 1.75, _ => z0 + 0.55, _ => z1 - 0.45, 0.70, 0.5, 0xa9372f, 90, 0, 2);
        }
    }

    /// <summary>Slim painted rear bar on flush standoffs, with compact corner guards.</summary>
    private static void RearBar(Builder b, CarFit f)
    {
        double c = f.Yc, w = TailW(f);
        bool utility = Utility(f);
        double z0 = Math.Max(2.4, f.Tz + 0.25);
        double z1 = Math.Min(TailCap(f), z0 + (utility ? 3.0 : 2.5));
        double half = Math.Min(w * 0.82, f.Hw * 0.86);
        int barRgb = utility ? 0x49505b : b.Rgb;
        RearPatch(b, f, c - half, c + half, _ => z0, _ => z1, 0.86, 1.15, barRgb, 90, 0, 11);
        RearPatch(b, f, c - half * 0.94, c + half * 0.94, _ => z1 - 0.36, _ => z1 + 0.08, 0.98, 0.85, utility ? 0x7d8693 : CarbonHi, utility ? 85 : 85, 0, 9);
        RearPatch(b, f, c - half * 0.94, c + half * 0.94, _ => z0 - 0.06, _ => z0 + 0.34, 0.96, 0.85, Deeper, 55, 0, 9);
        // Short standoffs tie the bar into the bumper.
        foreach (double fr in new[] { -0.66, 0.0, 0.66 })
        {
            double y = c + fr * half;
            double surf = RearSurf(f, y, (z0 + z1) * 0.5);
            b.With(Dark, () => b.Box(Math.Min(surf + 0.8, surf + 1.1), surf + 1.6, y - 0.65, y + 0.65, z0 + 0.25, z1 - 0.25), 45, 0);
        }
        foreach (int s in new[] { -1, 1 })
        {
            double y0 = c + s * half * 0.86, y1 = c + s * Math.Min(f.Hw * 0.94, half * 1.02);
            var (lo, hi) = Sorted(y0, y1);
            RearPatch(b, f, lo, hi, _ => z0 + 0.1, _ => z1 + 1.3, 0.58, 0.95, Carbon, 70, 0, 3);
        }
    }

}
