using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private static void Rear(Builder b, CarFit f, int style, int color)
    {
        switch (style)
        {
            case 1: TailTrim(b, f, bar: false); break;
            case 2: RearSharkFins(b, f); break;
            case 3: RearGt3Diffuser(b, f); break;
            case 4: RearVented(b, f); break;
            default: TailTrim(b, f, bar: true); break;
        }
    }

    private static double TailW(CarFit f) => Math.Min(f.Hw * 0.92, Math.Max(f.Tw + 2.5, f.Hw * 0.82));
    private static double TailLow(CarFit f) => Math.Max(2.2, f.Tz - 0.3);
    private static double TailCap(CarFit f)
    {
        double lo = TailLow(f);
        return Math.Max(lo + 3.2, Math.Min(f.Dz - 1.5, f.Tz + Math.Max(4.0, 0.36 * (f.Hz - f.Tz))));
    }

    // A single continuous profile keeps the guards and stripe on the same
    // curve as the valance, including at the corners of a cut-away bumper.
    private static void TailTrim(Builder b, CarFit f, bool bar)
    {
        const int n = 25;
        double half = TailW(f) * (bar ? .82 : .99);
        double low = bar ? Math.Max(2.4, f.Tz + .25) : TailLow(f);
        bool steel = bar && Utility(f);
        double height = steel ? 3 : bar ? 2.5 : Muscle(f) ? 2.9 : 2.4;
        double step = 2 * half / (n - 1);
        var depth = new double[n];
        var rise = new double[n];
        for (int i = 0; i < n; i++)
            depth[i] = f.RearX(f.Yc - half + i * step, low + height * .65);
        if (b.Source != null)
        {
            // The centre of the diffuser may be below both bumper corners.
            // Prefer a low, rear-facing contact over the undertray or boot.
            var cells = b.Source.Cells;
            var hit = new double[n];
            Array.Fill(hit, double.PositiveInfinity);
            for (int j = 0; j < cells.Length; j += 3)
            {
                double x = cells[j], z = cells[j + 2];
                if (x > f.X0 + .14 * f.L || z < low - 1 || z > low + height + 4) continue;
                int i = (int)Math.Round((cells[j + 1] + .5 - f.Yc + half) / step);
                if (i < 0 || i >= n) continue;
                double lift = Math.Max(0, z - low - height * .62);
                double distance = x + lift * .8;
                if (distance >= hit[i]) continue;
                hit[i] = distance;
                depth[i] = x;
                rise[i] = lift;
            }
        }
        // Bridge cut-outs such as exhaust tunnels. Both sides of the bar
        // follow the same broad curve, with a deeper return into each recess.
        double Filter(double[] samples, int i)
        {
            double sum = 0;
            for (int j = -4; j <= 4; j++)
            {
                int index = Math.Clamp(i + j, 0, n - 1);
                sum += (5 - Math.Abs(j)) * (samples[index] + samples[n - 1 - index]);
            }
            return sum / 50;
        }
        var rings = new List<V3[]>();
        var stripe = new List<V3[]>();
        for (int i = 0; i < n; i++)
        {
            double y = f.Yc - half + i * step;
            double edge = Math.Abs(y - f.Yc) / half;
            double end = Smooth((edge - .78) / .22);
            double guard = Smooth((edge - .64) / .22) * (1 - .7 * end);
            double z = low + Filter(rise, i) + .65 * edge * edge;
            double h = height + guard * (bar ? .8 : 1.45) - end * .8;
            double surface = Filter(depth, i);
            double face = surface - (bar ? 1.55 : 1.15) * (1 - .88 * end);
            double back = Math.Max(surface, Math.Min(surface + 3, depth[i])) + 1.45;
            rings.Add([
                new V3(back, y, z), new V3(face + .4, y, z), new V3(face, y, z + .36),
                new V3(face, y, z + h - .42), new V3(face + .5, y, z + h), new V3(back, y, z + h)]);
            if (i > 0 && i < n - 1)
            {
                double line = bar ? z + h - .5 : z + .84;
                stripe.Add([new V3(face - .06, y, line - .42), new V3(face - .06, y, line)]);
            }
        }
        b.With(steel ? 0x49505b : b.Skin, () => b.Loft(rings, smooth: true), 95, steel ? 0 : b.Flags);
        b.With(steel ? 0x7d8693 : Carbon, () => b.Sheet(stripe, V3.Back), 75, 0);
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
}
