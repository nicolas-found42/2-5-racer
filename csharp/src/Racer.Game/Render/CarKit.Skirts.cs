using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private static void Skirts(Builder b, CarFit f, int style, int color)
    {
        if (f.SkirtX1 - f.SkirtX0 < 4) return;
        switch (style)
        {
            case 1: SkirtAero(b, f); break;
            case 2: SkirtStepped(b, f); break;
            case 3: SkirtVented(b, f); break;
            case 4: SkirtWinglet(b, f); break;
            default: SkirtPods(b, f); break;
        }
    }

    private static (double X0, double X1, double S) SkirtSpan(CarFit f)
    {
        double x0 = f.SkirtX0, x1 = f.SkirtX1;
        // The sampled sill can end short of the arch. Carry the return to
        // the wheel opening, staying outside the tyre even at hub height.
        if (!Utility(f) && f.WheelAt(0) is { } rear && f.WheelAt(1) is { } front)
        {
            x0 = Math.Max(x0 - 3, rear.X + rear.R + .8);
            x1 = Math.Min(x1 + 3, front.X - front.R - .8);
        }
        if (x1 - x0 < 14) { x0 = f.SkirtX0; x1 = f.SkirtX1; }
        if (x1 - x0 < 6) x1 = x0 + 6;
        return (x0, x1, x1 - x0);
    }

    /// <summary>Body side surface and lower sill height at x (plus a hair of clearance so panels sit flush).</summary>
    private static (double Surf, double Low) SkirtSide(CarFit f, double x)
    {
        var (w, z) = f.SideAt(x);
        // Average across adjacent sill stations so one noisy lower edge
        // sample cannot leave a sawtooth in a continuous rocker.
        double step = (f.SkirtX1 - f.SkirtX0) / (CarFit.SideN - 1);
        var left = f.SideAt(x - step);
        var right = f.SideAt(x + step);
        return ((left.W + 2 * w + right.W) * .25 + .12, Math.Max(1.1, (left.Z + 2 * z + right.Z + 6 * f.SillZ) * .1));
    }

    private static V3[] SideRing(double c, int s, double surf, double u0, double u1, double u2, double zBot, double zTop)
    {
        double Y(double u) => c + s * (surf + u);
        double h = Math.Max(0.4, zTop - zBot);
        return
        [
            new V3(0, Y(u0), zBot), new V3(0, Y(u1), zBot), new V3(0, Y(u2), zBot + Math.Min(0.55, h * 0.25)),
            new V3(0, Y(u2), zTop - Math.Min(0.42, h * 0.22)), new V3(0, Y(u2 - 0.42), zTop), new V3(0, Y(u0), zTop),
        ];
    }

    /// <summary>Loft a side profile along x on both sides of the car; section(surf, t, sillZ) returns (u0, u1, u2, zBot, zTop).</summary>
    private static void SideLoft(Builder b, CarFit f, double x0, double x1, int n, int? trim, int gloss,
        Func<double, double, double, (double U0, double U1, double U2, double ZBot, double ZTop)> section)
    {
        bool coupled = b.SidePanels != null && x1 - x0 >= 16;
        if (coupled)
        {
            // Leave room for the arch to turn into the sill. The dark
            // splitter continues to the wheel under the painted shoulder.
            double run = Clamp(f.R * .34, 2.7, 4.5);
            double inset = trim == null ? run : Math.Min(1.5, run * .4);
            x0 += inset;
            x1 -= inset;
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var rings = new List<V3[]>();
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)(n - 1), x = x0 + (x1 - x0) * t;
                var (surf, zl) = SkirtSide(f, x);
                var (u0, u1, u2, zb, zt) = section(surf, t, zl);
                double root = surf + u2 - .42;
                if (trim == null)
                {
                    double shoulder = 1 - Smooth(Math.Min(t, 1 - t) / .17);
                    zt = coupled ? zl + 2.45 + .32 * shoulder : Math.Max(zt, zl + 2.4 + shoulder);
                    u2 += (.84 - u2) * shoulder;
                    if (b.Source != null)
                    {
                        double side = MeshSide(b.Source, f, x, zt, s, surf);
                        u0 = Math.Min(u0, Clamp(side - surf - .6, -5, 0));
                        root = Clamp(side - .16, surf - 2.5, surf + u2 - .12);
                    }
                }
                if (zt < zb + 0.55) zt = zb + 0.55;
                // Many rockers curl several voxels inboard below the door.
                // Carry the inner return into that curve without moving the outer face.
                var rel = SideRing(f.Yc, s, surf, Math.Min(u0, -3.2), u1, u2, zb, zt);
                var abs = new V3[rel.Length];
                for (int j = 0; j < rel.Length; j++) abs[j] = new V3(x, rel[j].Y, rel[j].Z);
                if (trim == null)
                {
                    // Sweep the shoulder into the actual door instead of
                    // capping a vertical box with a reflective horizontal shelf.
                    double shoulder = Math.Min(surf + u2 - .12, .6 * (surf + u2) + .4 * root);
                    abs[3] = new V3(x, f.Yc + s * shoulder, zb + .64 * (zt - zb));
                    abs[4] = new V3(x, f.Yc + s * root, zt);
                }
                // Carry the inner return to the curved sill at the two mounting stations.
                if (i == n / 4 || i == n - 1 - n / 4)
                    abs[^1] = Seat(b, abs[^1]);
                rings.Add(abs);
            }
            if (coupled && trim == null)
            {
                b.SidePanels![s < 0 ? 0 : 1] = rings;
                b.AddLoftBox(rings);
                continue;
            }
            b.With(trim ?? b.Skin, () => b.Loft(rings, smooth: true), gloss, trim == null ? b.Flags : 0);
        }
    }

    private static void SkirtAero(Builder b, CarFit f)
    {
        var (x0, x1, _) = SkirtSpan(f);
        if (Utility(f)) { UtilityBoard(b, f, x0, x1, x1 - x0, 4.4, 1.5, false); return; }
        // Slim body-colour blade tucked against the sill with a slim dark lower lip.
        SideLoft(b, f, x0, x1, 13, null, 105, (surf, t, zl) =>
        {
            double ef = 0.22 + 0.78 * Smooth(Math.Min(t, 1 - t) / 0.14);
            return (-1.10, 0.10, 0.98 * ef, Math.Max(1.25, zl - 0.95 * ef), zl + 2.15 * (0.52 + 0.48 * ef));
        });
        SideLoft(b, f, x0 + 0.8, x1 - 0.8, 11, Dark, 55, (surf, t, zl) =>
        {
            double ef = 0.35 + 0.65 * Smooth(Math.Min(t, 1 - t) / 0.16);
            double zt = Math.Max(1.60, zl + 0.72);
            return (-0.90, 0.20, 1.08 * ef, Math.Max(1.18, zl - 1.38 * ef), zt);
        });
    }

    private static void SkirtStepped(Builder b, CarFit f)
    {
        var (x0, x1, S) = SkirtSpan(f);
        if (Utility(f)) { UtilityBoard(b, f, x0, x1, S, 4.8, 1.7, false); return; }
        // Two-tier stepped blade: painted upper cove and dark lower splitter.
        SideLoft(b, f, x0, x1, 13, null, 105, (surf, t, zl) =>
        {
            double ef = 0.25 + 0.75 * Smooth(Math.Min(t, 1 - t) / 0.13);
            double zt = zl + 1.95 * (0.52 + 0.48 * ef);
            return (-1.10, 0.10, 0.98 * ef, Math.Max(1.30, zl - 0.72 * ef), zt);
        });
        SideLoft(b, f, x0 - 0.3, x1 + 0.3, 11, Dark, 60, (surf, t, zl) =>
        {
            double ef = 0.32 + 0.68 * Smooth(Math.Min(t, 1 - t) / 0.15);
            double zt = Math.Max(1.55, zl + 0.62);
            return (-0.90, 0.20, 0.64 * ef, Math.Max(1.15, zl - 0.62 * ef), zt);
        });
    }

    private static void SkirtVented(Builder b, CarFit f)
    {
        var (x0, x1, S) = SkirtSpan(f);
        if (Utility(f)) { UtilityBoard(b, f, x0, x1, S, 5.1, 1.8, true); return; }
        SideLoft(b, f, x0, x1, 13, null, 105, (surf, t, zl) =>
        {
            double ef = 0.24 + 0.76 * Smooth(Math.Min(t, 1 - t) / 0.13);
            return (-1.10, 0.10, 0.98 * ef, Math.Max(1.20, zl - 0.98 * ef), zl + 2.05 * (0.52 + 0.48 * ef));
        });
        // Dark recessed scoop near the rear of the skirt with three slim gill slots.
        double sxA = x0 + S * 0.58, sxB = x0 + S * 0.78;
        for (int s = -1; s <= 1; s += 2)
        {
            var rings = new List<V3[]>();
            for (int i = 0; i < 4; i++)
            {
                double tt = i / 3.0, x = sxA + (sxB - sxA) * tt;
                var (surf, zl) = SkirtSide(f, x);
                double zLo = Math.Max(1.2, zl - 0.42), zHi = zl + 0.35 + 0.75 * tt;
                double yFace = f.Yc + s * (surf + 0.90);
                rings.Add([new V3(x, yFace, zLo), new V3(x, yFace + s * 0.20, zLo + 0.12), new V3(x, yFace + s * 0.20, zHi - 0.12),
                    new V3(x, yFace, zHi), new V3(x, yFace - s * 0.62, zHi), new V3(x, yFace - s * 0.62, zLo)]);
            }
            b.With(Deeper, () => b.Loft(rings), 55, 0);
            if (S >= 50)
            {
                for (int k = 0; k < 3; k++)
                {
                    double xg = sxB + 1.5 + k * 2.3;
                    if (xg > x1 - 2.0) break;
                    var (surf, zl) = SkirtSide(f, xg);
                    double ya = f.Yc + s * (surf + 0.55), yb = f.Yc + s * (surf + 0.94);
                    b.With(Deeper, () => b.Box(xg - 0.42, xg + 0.42, Math.Min(ya, yb), Math.Max(ya, yb), zl - 0.35, zl + 0.65), 55, 0);
                }
            }
        }
    }

    private static void SkirtWinglet(Builder b, CarFit f)
    {
        var (x0, x1, S) = SkirtSpan(f);
        if (Utility(f)) { UtilityBoard(b, f, x0, x1, S, 4.4, 1.6, true); return; }
        // Roll the painted shoulder up at the arches. The carbon edge
        // follows the same sill instead of adding separate flat end plates.
        SideLoft(b, f, x0, x1, 21, null, 105, (_, t, zl) =>
        {
            double wing = 1 - Smooth(Math.Min(t, 1 - t) / .19);
            return (-1.05, .22, .84 + .25 * wing, Math.Max(1.2, zl - .65), zl + 2.4 + 1.25 * wing);
        });
        SideLoft(b, f, x0, x1, 21, Carbon, 80, (_, t, zl) =>
        {
            double wing = 1 - Smooth(Math.Min(t, 1 - t) / .16);
            return (-1.05, .66, 1.12 + .22 * wing, Math.Max(1.1, zl - 1.05), zl + .08 + .84 * wing);
        });
    }

    /// <summary>Utility running board that meets the sill along its full length, with tread strips, brackets and an optional hoop rail.</summary>
    private static void UtilityBoard(Builder b, CarFit f, double x0, double x1, double S, double width, double drop, bool rail)
    {
        double k = Clamp(Scale(f), 0.82, 1.12);
        width *= k * 0.68;
        for (int s = -1; s <= 1; s += 2)
        {
            var rings = new List<V3[]>();
            int n = 11;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)(n - 1), x = x0 + S * t;
                var (surf, zl) = SkirtSide(f, x);
                double cut = 1.0 - 0.42 * Math.Pow(Math.Max(0, 1 - Math.Min(t, 1 - t) / 0.10), 1.25);
                double zT = Math.Max(3.0, zl - 0.2);
                double zB = Math.Max(1.8, zT - Math.Max(drop, 2.2));
                double yIn = f.Yc + s * (surf - 0.55);
                double yMid = f.Yc + s * (surf + width * 0.45 * cut);
                double yOut = f.Yc + s * (surf + width * cut);
                rings.Add([new V3(x, yIn, zB + 0.2), new V3(x, yMid, zB), new V3(x, yOut - s * 0.35, zB + 0.35),
                    new V3(x, yOut, zB + 0.85), new V3(x, yOut, zT - 0.25), new V3(x, yOut - s * 0.35, zT),
                    new V3(x, yMid, zT + 0.15), new V3(x, yIn, zT)]);
            }
            b.With(Dark, () => b.Loft(rings), 55, 0);
            // Continuous steel tread plate plus three raised cross ribs.
            var tread = new List<V3[]>();
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)(n - 1), x = x0 + S * t;
                var (surf, zl) = SkirtSide(f, x);
                double cut = 1.0 - 0.55 * Math.Pow(Math.Max(0, 1 - Math.Min(t, 1 - t) / 0.12), 1.25);
                double zT = Math.Max(3.0, zl - 0.2) + 0.40;
                double ya = f.Yc + s * (surf + width * 0.18 * cut), yb = f.Yc + s * (surf + width * 0.80 * cut);
                tread.Add([new V3(x, ya, zT - 0.22), new V3(x, yb, zT - 0.22), new V3(x, yb, zT), new V3(x, ya, zT)]);
            }
            b.With(0x5f6873, () => b.Loft(tread), 55, 0);
            foreach (double t in new[] { 0.24, 0.50, 0.76 })
            {
                double x = x0 + S * t;
                var (surf, zl) = SkirtSide(f, x);
                double zT = Math.Max(3.0, zl - 0.2) + 0.40;
                double ya = f.Yc + s * (surf + width * 0.22), yb = f.Yc + s * (surf + width * 0.74);
                b.With(Dark, () => b.Box(x - 1.05, x + 1.05, Math.Min(ya, yb), Math.Max(ya, yb), zT, zT + 0.18), 45, 0);
            }
            // Cast mounting brackets tie the board to the rocker.
            foreach (double t in new[] { 0.16, 0.50, 0.84 })
            {
                double x = x0 + S * t;
                var (surf, zl) = SkirtSide(f, x);
                double zT = Math.Max(3.0, zl - 0.2), zB = Math.Max(1.8, zT - drop);
                double ya = f.Yc + s * (surf - 4.5), yb = f.Yc + s * (surf + width * 0.34);
                b.With(Dark, () => b.Box(x - 0.95, x + 0.95, Math.Min(ya, yb), Math.Max(ya, yb), zB - 0.15, zT + 2.2), 35, 0);
            }
            if (rail)
            {
                var path = new List<V3>();
                for (int i = 0; i < 9; i++)
                {
                    double t = i / 8.0, x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double lift = 1.05 * Smooth((Math.Abs(t - 0.5) - 0.40) / 0.10);
                    path.Add(new V3(x, f.Yc + s * (surf + width * 0.78), Math.Max(3.4, zl - 0.2) + 1.15 + lift));
                }
                b.With(Steel, () => b.Tube(path, 0.72, 8), 80, 0);
                foreach (double t in new[] { 0.22, 0.50, 0.78 })
                {
                    double x = x0 + S * t, i = t * 8;
                    int idx = Math.Clamp((int)Math.Round(i), 0, 8);
                    var p = path[idx];
                    var (surf, zl) = SkirtSide(f, x);
                    double zT = Math.Max(3.0, zl - 0.2) + 0.40;
                    b.With(Dark, () => b.Tube([new V3(x, f.Yc + s * (surf + width * 0.70), zT - 0.05), new V3(x, p.Y, p.Z)], 0.52, 5), 45, 0);
                }
            }
        }
    }

    private static void SkirtPods(Builder b, CarFit f)
    {
        bool utility = Utility(f);
        var (x0, x1, S) = SkirtSpan(f);
        if (utility)
        {
            // Rock slider: angular matte rail hugging the sill with trail tread plates and bracket legs.
            for (int s = -1; s <= 1; s += 2)
            {
                var rings = new List<V3[]>();
                int n = 9;
                for (int i = 0; i < n; i++)
                {
                    double t = i / 8.0, x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double lift = 1.15 * Smooth((Math.Abs(t - 0.5) - 0.43) / 0.07);
                    double zT = Math.Max(3.6, zl + 0.45 + lift), zb = Math.Max(2.0, zT - 3.0);
                    double ya = f.Yc + s * (surf - 0.35), yMid = f.Yc + s * (surf + 1.8), yOut = f.Yc + s * (surf + 3.9);
                    rings.Add([new V3(x, ya, zb), new V3(x, yMid, zb - 0.18), new V3(x, yOut, zb + 1.0),
                        new V3(x, yOut, zT - 0.15), new V3(x, yMid, zT + 0.22), new V3(x, ya, zT)]);
                }
                b.With(Dark, () => b.Loft(rings), 45, 0);
                foreach (double t in new[] { 0.27, 0.72 })
                {
                    double x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double zT = Math.Max(3.6, zl + 0.45) + 0.18;
                    double ya = f.Yc + s * (surf + 1.2), yb = f.Yc + s * (surf + 3.6);
                    b.With(0x6f7884, () => b.Box(x - 4.2, x + 4.2, Math.Min(ya, yb), Math.Max(ya, yb), zT - 0.34, zT + 0.26), 65, 0);
                }
                foreach (double t in new[] { 0.12, 0.37, 0.63, 0.88 })
                {
                    double x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double ya = f.Yc + s * (surf - 4.5), yb = f.Yc + s * (surf + 1.7);
                    double zT = Math.Max(3.6, zl + 0.45), zb = Math.Max(2.2, zT - 2.9);
                    b.With(Dark, () => b.Box(x - 0.75, x + 0.75, Math.Min(ya, yb), Math.Max(ya, yb), zb, zT + 1.6), 35, 0);
                }
            }
            return;
        }

        // Clean body-colour rocker blade with a slim dark lower step and tapered ends.
        SideLoft(b, f, x0, x1, 13, null, 105, (surf, t, zl) =>
        {
            double ef = 0.24 + 0.76 * Smooth(Math.Min(t, 1 - t) / 0.14);
            double zt = zl + 2.0 * (0.50 + 0.50 * ef);
            return (-1.10, 0.10, 0.98 * ef, Math.Max(1.25, zl - 0.92 * ef), zt);
        });
        SideLoft(b, f, x0 + S * 0.03, x1 - S * 0.03, 11, Dark, 55, (surf, t, zl) =>
        {
            double ef = 0.34 + 0.66 * Smooth(Math.Min(t, 1 - t) / 0.15);
            double zt = Math.Max(1.55, zl + 0.68);
            return (-0.92, 0.20, 1.08 * ef, Math.Max(1.15, zl - 1.42 * ef), zt);
        });
    }
}
