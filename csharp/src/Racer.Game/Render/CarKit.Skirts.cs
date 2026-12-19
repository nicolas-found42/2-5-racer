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
        double x0 = f.SkirtX0 + 1.4, x1 = f.SkirtX1 - 1.4;
        if (x1 - x0 < 14) { x0 = f.SkirtX0; x1 = f.SkirtX1; }
        if (x1 - x0 < 6) x1 = x0 + 6;
        return (x0, x1, x1 - x0);
    }

    private static (double Surf, double Low) SkirtSide(CarFit f, double x)
    {
        var (w, z) = f.SideAt(x);
        return (w + 0.8, Math.Max(1.0, z));
    }

    private static V3[] SideRing(double c, int s, double surf, double u0, double u1, double u2, double zBot, double zTop)
    {
        double Y(double u) => c + s * (surf + u);
        return
        [
            new V3(0, Y(u0), zBot), new V3(0, Y(u1), zBot), new V3(0, Y(u2), zBot + Math.Min(0.8, (zTop - zBot) * 0.25)),
            new V3(0, Y(u2), zTop - Math.Min(0.45, (zTop - zBot) * 0.2)), new V3(0, Y(u2 - 0.45), zTop), new V3(0, Y(u0), zTop),
        ];
    }

    private static V3[] RingsAtX(IReadOnlyList<(double X, V3[] Ring)> stations, int i)
    {
        var (x, ring) = stations[i];
        var outRing = new V3[ring.Length];
        for (int j = 0; j < ring.Length; j++) outRing[j] = new V3(x, ring[j].Y, ring[j].Z);
        return outRing;
    }

    /// <summary>Loft a side profile along x on both sides of the car; make(c, x, t) returns the section (outboard offset, zLo, zHi).</summary>
    private static void SideLoft(Builder b, CarFit f, double x0, double x1, int n, int rgb, int gloss,
        Func<double, double, double, (double U0, double U1, double U2, double ZBot, double ZTop)> section)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            var stations = new List<(double X, V3[] Ring)>();
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)(n - 1);
                double x = x0 + (x1 - x0) * t;
                var (surf, zl) = SkirtSide(f, x);
                var (u0, u1, u2, zb, zt) = section(surf, t, zl);
                var rel = SideRing(f.Yc, s, surf, u0, u1, u2, zb, zt);
                // Store y as signed distance relative to the centreline; rings need x attached.
                var abs = new V3[rel.Length];
                for (int j = 0; j < rel.Length; j++) abs[j] = new V3(x, rel[j].Y, rel[j].Z);
                stations.Add((x, abs));
            }
            b.With(rgb, () => b.Loft([.. stations.Select(p => p.Ring)]), gloss, 0);
        }
    }

    private static void SkirtAero(Builder b, CarFit f)
    {
        bool utility = Utility(f);
        var (x0, x1, S) = SkirtSpan(f);
        if (utility)
        {
            // Flat running board with cut ends, three brackets and a steel tread strip.
            var rings = new List<V3[]>();
            for (int s = -1; s <= 1; s += 2)
            {
                rings.Clear();
                int n = 9;
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)(n - 1), x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double cut = 1.0 - 0.55 * Math.Pow(Math.Max(0, 1 - Math.Min(t, 1 - t) / 0.10), 1.2);
                    double zT = Math.Max(3.4, zl - 0.2);
                    double yIn = f.Yc + s * (surf + 0.6), yOut = f.Yc + s * (surf + 7.4 * cut);
                    double zB = zT - 2.0;
                    rings.Add([new V3(x, yIn, zB + 0.25), new V3(x, yOut - s * 0.35, zB), new V3(x, yOut, zB + 0.5),
                        new V3(x, yOut, zT - 0.3), new V3(x, yOut - s * 0.35, zT), new V3(x, yIn, zT)]);
                }
                b.With(Dark, () => b.Loft(rings), 55, 0);
                // Steel tread strip sitting on the top face.
                var tread = new List<V3[]>();
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)(n - 1), x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double cut = 1.0 - 0.78 * Math.Pow(Math.Max(0, 1 - Math.Min(t, 1 - t) / 0.12), 1.2);
                    double zT = Math.Max(3.4, zl - 0.2) + 0.05;
                    double ya = f.Yc + s * (surf + 2.2), yb = f.Yc + s * (surf + 6.2 * cut);
                    tread.Add([new V3(x, ya, zT), new V3(x, yb, zT), new V3(x, yb, zT + 0.45), new V3(x, ya, zT + 0.45)]);
                }
                b.With(Steel, () => b.Loft(tread), 75, 0);
                for (int k = 0; k < 3; k++)
                {
                    double x = x0 + S * (0.18 + k * 0.32);
                    var (surf, zl) = SkirtSide(f, x);
                    double ya = f.Yc + s * (surf - 0.6), yb = f.Yc + s * (surf + 1.2);
                    double zT = Math.Max(3.4, zl - 1.1);
                    b.With(Dark, () => b.Box(x - 1.1, x + 1.1, Math.Min(ya, yb), Math.Max(ya, yb), zT - 1.6, zT), 30, 0);
                }
            }
            return;
        }

        // Low T/L-section aero blade: body-colour upper web, dark lower flange, gently upswept ends.
        SideLoft(b, f, x0, x1, 11, b.Skin, 105, (surf, t, zl) =>
        {
            double ef = 0.35 + 0.65 * Smooth(Math.Min(t, 1 - t) / 0.10);
            double p = 1.35 * ef;
            double zT = zl + 2.2;
            double zb = Math.Max(1.2, zl - 1.45 - 0.35 * (1 - ef));
            return (-1.2, 0.35, p, zb, zT);
        });
        SideLoft(b, f, x0 + 1.5, x1 - 1.5, 9, Dark, 60, (surf, t, zl) =>
        {
            double ef = 0.45 + 0.55 * Smooth(Math.Min(t, 1 - t) / 0.12);
            double p = 1.85 * ef;
            double zb = Math.Max(1.15, zl - 1.65 - 0.4 * (1 - ef));
            return (-1.0, 0.45, p, zb, zl + 0.35);
        });
    }

    private static void SkirtStepped(Builder b, CarFit f)
    {
        bool utility = Utility(f);
        var (x0, x1, S) = SkirtSpan(f);
        if (utility)
        {
            // Drop-step bars: an octagonal outer rail on drop hoops with steel pads.
            for (int s = -1; s <= 1; s += 2)
            {
                var path = new List<V3>();
                for (int i = 0; i < 9; i++)
                {
                    double t = i / 8.0, x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double lift = 1.0 * Smooth((Math.Abs(t - 0.5) - 0.42) / 0.08);
                    path.Add(new V3(x, f.Yc + s * (surf + 5.6), Math.Max(3.0, zl - 0.6 + lift)));
                }
                b.With(Steel, () => b.Tube(path, 1.85, 8), 95, 0);
                double[] stops = S < 58 ? [0.32, 0.68] : [0.22, 0.50, 0.78];
                foreach (double t in stops)
                {
                    double x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double zPad = Math.Max(2.6, zl - 3.9);
                    double ya = f.Yc + s * (surf + 1.6), yb = f.Yc + s * (surf + 7.9);
                    b.With(Dark, () => b.Box(x - 3.2, x + 3.2, Math.Min(ya, yb), Math.Max(ya, yb), zPad, zPad + 1.35), 45, 0);
                    b.With(Steel, () => b.Box(x - 2.95, x + 2.95, Math.Min(ya, yb) + 0.25, Math.Max(ya, yb) - 0.25, zPad + 1.35, zPad + 1.8), 95, 0);
                    double yRail = f.Yc + s * (surf + 5.6), zRail = Math.Max(3.0, zl - 0.6);
                    b.With(Dark, () => b.Tube([new V3(x, yRail, zRail), new V3(x, yRail, zPad + 1.3)], 0.78, 4), 45, 0);
                    double zb0 = f.Yc + s * (surf - 0.6), zb1 = f.Yc + s * (surf + 2.2);
                    b.With(Dark, () => b.Box(x - 1.0, x + 1.0, Math.Min(zb0, zb1), Math.Max(zb0, zb1), Math.Max(2.4, zl - 1.8), Math.Max(3.2, zl - 0.3)), 35, 0);
                }
            }
            return;
        }

        // Two-tier stepped splitter: painted upper cove, dark lower blade with cascaded ends.
        SideLoft(b, f, x0, x1, 11, b.Skin, 105, (surf, t, zl) =>
        {
            double ef = 0.45 + 0.55 * Smooth(Math.Min(t, 1 - t) / 0.09);
            double zT = zl + 2.55;
            double zStep = Math.Max(1.9, zl + 0.55);
            return (-1.2, 0.35, 1.15 * ef, zStep, zT);
        });
        double lx0 = x0 + S * 0.02, lx1 = x1 - S * 0.02;
        SideLoft(b, f, lx0, lx1, 11, Dark, 65, (surf, t, zl) =>
        {
            double ef = 0.45 + 0.55 * Smooth(Math.Min(t, 1 - t) / 0.10);
            double zT = Math.Max(2.1, zl + 0.75);
            double zb = Math.Max(1.15, zl - 2.65);
            return (-1.0, 0.45, 2.7 * ef, zb, zT);
        });
    }

    private static void SkirtVented(Builder b, CarFit f)
    {
        bool utility = Utility(f);
        var (x0, x1, S) = SkirtSpan(f);
        if (utility)
        {
            // Wide step board with tread pads and a front kick-stop lip.
            for (int s = -1; s <= 1; s += 2)
            {
                var rings = new List<V3[]>();
                int n = 9;
                for (int i = 0; i < n; i++)
                {
                    double t = i / 8.0, x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double cut = 1.0 - 0.45 * Math.Pow(Math.Max(0, 1 - Math.Min(t, 1 - t) / 0.08), 1.3);
                    double zT = Math.Max(3.4, zl - 0.1);
                    double yIn = f.Yc + s * (surf + 0.8), yOut = f.Yc + s * (surf + 7.9 * cut);
                    double zB = zT - 1.95;
                    rings.Add([new V3(x, yIn, zB + 0.2), new V3(x, yOut - s * 0.4, zB), new V3(x, yOut, zB + 0.45),
                        new V3(x, yOut, zT - 0.35), new V3(x, yOut - s * 0.4, zT), new V3(x, yIn, zT)]);
                }
                b.With(Dark, () => b.Loft(rings), 55, 0);
                foreach (double t in new[] { 0.22, 0.50, 0.78 })
                {
                    double x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double zT = Math.Max(3.4, zl - 0.1) + 0.12;
                    double ya = f.Yc + s * (surf + 2.1), yb = f.Yc + s * (surf + 6.6);
                    b.With(Steel, () => b.Box(x - 2.8, x + 2.8, Math.Min(ya, yb), Math.Max(ya, yb), zT, zT + 0.44), 85, 0);
                }
                double xf = x1 - 2.2;
                var (sf, zlf) = SkirtSide(f, xf);
                double yfa = f.Yc + s * (sf + 1.4), yfb = f.Yc + s * (sf + 7.2);
                double zfb = Math.Max(3.2, zlf - 0.2), zft = Math.Min(zlf + 2.1, 0.42 * f.H);
                if (zft > zfb + 0.8)
                    b.With(Dark, () => b.Box(xf - 0.8, xf + 1.0, Math.Min(yfa, yfb), Math.Max(yfa, yfb), zfb, zft), 55, 0);
            }
            return;
        }

        // Body-colour shell with a rear-mid dark scoop and optional gill slots.
        SideLoft(b, f, x0, x1, 11, b.Skin, 105, (surf, t, zl) =>
        {
            double ef = 0.45 + 0.55 * Smooth(Math.Min(t, 1 - t) / 0.09);
            double zT = zl + 2.6;
            double zb = Math.Max(1.2, zl - 2.2);
            return (-1.2, 0.35, 2.0 * ef, zb, zT);
        });
        double sxA = x0 + S * (S < 54 ? 0.55 : 0.60), sxB = x0 + S * (S < 54 ? 0.72 : 0.78);
        for (int s = -1; s <= 1; s += 2)
        {
            var rings = new List<V3[]>();
            int n = 5;
            for (int i = 0; i < n; i++)
            {
                double tt = i / (double)(n - 1), x = sxA + (sxB - sxA) * tt;
                var (surf, zl) = SkirtSide(f, x);
                double zLo = zl - 1.35, zHi = zl + 0.1 + 1.55 * tt;
                double yFace = f.Yc + s * (surf + 2.06);
                rings.Add([new V3(x, yFace, zLo), new V3(x, yFace + s * 0.35, zLo + 0.15), new V3(x, yFace + s * 0.35, zHi - 0.15),
                    new V3(x, yFace, zHi), new V3(x, yFace - s * 0.75, zHi), new V3(x, yFace - s * 0.75, zLo)]);
            }
            b.With(Deeper, () => b.Loft(rings), 100, 127);
            if (S >= 56)
            {
                for (int k = 0; k < 3; k++)
                {
                    double x = sxA + (sxB - sxA) * (0.12 + 0.11 * k * 3.0);
                    double xg = Math.Min(x1 - 2.0, sxB + 1.8 + k * 2.6);
                    var (surf, zl) = SkirtSide(f, xg);
                    double ya = f.Yc + s * (surf + 1.5), yb = f.Yc + s * (surf + 2.18);
                    b.With(Deeper, () => b.Box(xg - 0.55, xg + 0.55, Math.Min(ya, yb), Math.Max(ya, yb), zl - 1.2, zl + 1.1), 100, 127);
                }
            }
        }
    }

    private static void SkirtWinglet(Builder b, CarFit f)
    {
        bool utility = Utility(f);
        var (x0, x1, S) = SkirtSpan(f);
        if (utility)
        {
            // Octagonal hoop rail with under-slung step hoops and tread pads.
            for (int s = -1; s <= 1; s += 2)
            {
                var path = new List<V3>();
                for (int i = 0; i < 9; i++)
                {
                    double t = i / 8.0, x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double lift = 1.4 * Smooth((Math.Abs(t - 0.5) - 0.43) / 0.07);
                    path.Add(new V3(x, f.Yc + s * (surf + 5.0), Math.Max(3.1, zl - 0.55 + lift)));
                }
                b.With(Dark, () => b.Tube(path, 1.85, 8), 70, 0);
                var railTopPath = path.Select(p => new V3(p.X, p.Y, p.Z + 1.9)).ToList();
                b.With(Steel, () => b.Tube(railTopPath, 0.6, 6), 95, 0);
                double[] stops = S < 56 ? [0.30, 0.70] : [0.24, 0.50, 0.76];
                foreach (double t in stops)
                {
                    double x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double zPad = Math.Max(2.6, zl - 4.1);
                    double ya = f.Yc + s * (surf + 1.4), yb = f.Yc + s * (surf + 7.9);
                    b.With(Dark, () => b.Box(x - 3.4, x + 3.4, Math.Min(ya, yb), Math.Max(ya, yb), zPad, zPad + 1.25), 45, 0);
                    b.With(Steel, () => b.Box(x - 3.1, x + 3.1, Math.Min(ya, yb) + 0.25, Math.Max(ya, yb) - 0.25, zPad + 1.25, zPad + 1.85), 95, 0);
                    b.With(Dark, () => b.Box(x - 1.6, x + 1.6, Math.Min(f.Yc + s * (surf + 5.0), f.Yc + s * (surf + 6.0)), Math.Max(f.Yc + s * (surf + 5.0), f.Yc + s * (surf + 6.0)), Math.Max(2.4, zPad + 1.2), Math.Max(3.4, zl - 0.6)), 45, 0);
                    b.With(Dark, () => b.Box(x - 1.0, x + 1.0, Math.Min(f.Yc + s * (surf - 0.6), f.Yc + s * (surf + 2.0)), Math.Max(f.Yc + s * (surf - 0.6), f.Yc + s * (surf + 2.0)), Math.Max(2.2, zl - 1.8), Math.Max(3.0, zl - 0.4)), 35, 0);
                }
            }
            return;
        }

        // Deep dark blade with body-coloured end winglets and a rear kick fin.
        SideLoft(b, f, x0, x1, 9, Carbon, 85, (surf, t, zl) =>
        {
            double ef = 0.55 + 0.45 * Smooth(Math.Min(t, 1 - t) / 0.06);
            double zT = zl + 1.45;
            double zb = Math.Max(1.15, zl - 2.8);
            return (-1.1, 0.4, 2.45 * ef, zb, zT);
        });
        SideLoft(b, f, x0 + 1.2, x1 - 1.2, 9, Dark, 55, (surf, t, zl) =>
        {
            double zb = Math.Max(1.15, zl - 2.55);
            return (-0.9, 0.7, 2.52, zb, Math.Min(zl + 0.25, zb + 1.6));
        });
        for (int s = -1; s <= 1; s += 2)
        {
            foreach (double xe in new[] { x0 + 1.6, x1 - 1.6 })
            {
                bool front = xe > (x0 + x1) * 0.5;
                var (surf, zl) = SkirtSide(f, xe);
                double zBot = Math.Max(1.15, zl - 2.85), zTopW = Math.Min(zl + 3.5, 0.42 * f.H);
                if (zTopW < zBot + 2) zTopW = zBot + 2.2;
                double xp = xe + 0.7;
                var plate = new[]
                {
                    new V3(xp, f.Yc + s * (surf - 0.8), zBot),
                    new V3(xp, f.Yc + s * (surf + 2.65), zBot),
                    new V3(xp, f.Yc + s * (surf + 3.30), zl + 0.75),
                    new V3(xp, f.Yc + s * (surf + 2.75), zTopW),
                    new V3(xp, f.Yc + s * (surf - 0.8), zTopW - 0.8),
                };
                var down = front ? new V3(-1.4, 0, 0) : new V3(1.4, 0, 0);
                b.With(b.Skin, () => b.Slab(plate, down, down * -1), 110, 0);
                // Dark outer cap ties the winglet visually into the blade below.
                var cap = new[]
                {
                    new V3(xp + (front ? 0.05 : -0.05), f.Yc + s * (surf + 2.1), zBot),
                    new V3(xp + (front ? 0.05 : -0.05), f.Yc + s * (surf + 2.75), zBot),
                    new V3(xp + (front ? 0.05 : -0.05), f.Yc + s * (surf + 3.36), zl + 0.75),
                    new V3(xp + (front ? 0.05 : -0.05), f.Yc + s * (surf + 2.8), zTopW - 0.45),
                    new V3(xp + (front ? 0.05 : -0.05), f.Yc + s * (surf + 2.1), zTopW - 0.65),
                };
                b.With(CarbonHi, () => b.Slab(cap, front ? new V3(-0.28, 0, 0) : new V3(0.28, 0, 0), (front ? down : down) * -1, false), 85, 0);
            }
            if (S >= 54)
            {
                double xf = x0 + S * 0.80;
                var (surf, zl) = SkirtSide(f, xf);
                double yF = f.Yc + s * (surf + 2.65);
                double zBase = zl + 0.3, zPeak = Math.Min(zl + 3.0, 0.42 * f.H);
                var fin = new[]
                {
                    new V3(xf + 3.6, yF, zBase), new V3(xf - 2.2, yF, zBase),
                    new V3(xf - 2.2, yF, Math.Max(zBase + 0.8, zPeak - 1.2)), new V3(xf + 0.8, yF, zPeak),
                };
                b.With(b.Skin == Carbon ? Carbon : b.Skin, () => b.Slab(fin, new V3(0, -s * 0.85, 0), new V3(0, s, 0), false), 105, 0);
            }
        }
    }

    private static void SkirtPods(Builder b, CarFit f)
    {
        bool utility = Utility(f);
        var (x0, x1, S) = SkirtSpan(f);
        if (utility)
        {
            // Rock slider: angular matte rail with trail tread plates and bracket legs.
            for (int s = -1; s <= 1; s += 2)
            {
                var rings = new List<V3[]>();
                int n = 9;
                for (int i = 0; i < n; i++)
                {
                    double t = i / 8.0, x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double lift = 1.8 * Smooth((Math.Abs(t - 0.5) - 0.43) / 0.07);
                    double zT = Math.Max(4.4, zl + 0.8 + lift), zb = Math.Max(2.2, zT - 4.1);
                    double ya = f.Yc + s * (surf - 0.4), yMid = f.Yc + s * (surf + 3.1), yOut = f.Yc + s * (surf + 6.8);
                    rings.Add([new V3(x, ya, zb), new V3(x, yMid, zb - 0.25), new V3(x, yOut, zb + 1.5),
                        new V3(x, yOut, zT - 0.2), new V3(x, yMid, zT + 0.3), new V3(x, ya, zT)]);
                }
                b.With(Dark, () => b.Loft(rings), 45, 0);
                foreach (double t in new[] { 0.27, 0.72 })
                {
                    double x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double zT = Math.Max(4.4, zl + 0.8) + 0.25;
                    double ya = f.Yc + s * (surf + 1.8), yb = f.Yc + s * (surf + 6.1);
                    b.With(Steel, () => b.Box(x - 5.8, x + 5.8, Math.Min(ya, yb), Math.Max(ya, yb), zT - 0.45, zT + 0.35), 75, 0);
                }
                foreach (double t in new[] { 0.12, 0.37, 0.63, 0.88 })
                {
                    double x = x0 + S * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double ya = f.Yc + s * (surf - 0.5), yb = f.Yc + s * (surf + 2.6);
                    double zT = Math.Max(4.4, zl + 0.8), zb = Math.Max(2.4, zT - 3.7);
                    b.With(Dark, () => b.Box(x - 0.9, x + 0.9, Math.Min(ya, yb), Math.Max(ya, yb), zb, zT), 35, 0);
                }
            }
            return;
        }

        // Body-colour shell plus two swept flare pods over the arch ends and a dark lower strip.
        SideLoft(b, f, x0, x1, 11, b.Skin, 105, (surf, t, zl) =>
        {
            double zT = zl + 2.4;
            double zb = Math.Max(1.2, zl - 2.1);
            return (-1.2, 0.35, 1.85, zb, zT);
        });
        SideLoft(b, f, x0 + S * 0.08, x1 - S * 0.08, 9, Dark, 60, (surf, t, zl) =>
        {
            double zb = Math.Max(1.15, zl - 1.9);
            return (-1.0, 0.45, 1.95, zb, Math.Min(zl + 0.35, zb + 1.2));
        });
        foreach (double podX in new[] { f.SkirtX0 + 4.2, f.SkirtX1 - 4.2 })
        {
            double halfLen = Math.Min(5.2, S * 0.16);
            double xa = podX - halfLen, xb = podX + halfLen;
            for (int s = -1; s <= 1; s += 2)
            {
                var rings = new List<V3[]>();
                int n = 7;
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)(n - 1), x = xa + (xb - xa) * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double bell = Math.Pow(Math.Sin(Math.PI * Clamp(t, 0, 1)), 0.75);
                    double bulge = 1.9 * bell;
                    double rise = 1.6 * bell;
                    double zT = Math.Min(0.44 * f.H, zl + 2.4 + rise), zb = Math.Max(1.2, zl - 2.0);
                    double ya = f.Yc + s * (surf - 1.2), yo = f.Yc + s * (surf + 1.85 + bulge);
                    rings.Add([new V3(x, ya, zb), new V3(x, f.Yc + s * (surf + 1.2 + bulge * 0.6), zb - 0.1),
                        new V3(x, yo, zb + 0.9), new V3(x, yo, zT - 0.8), new V3(x, f.Yc + s * (surf + 1.4 + bulge * 0.7), zT),
                        new V3(x, ya, zT)]);
                }
                b.With(b.Skin, () => b.Loft(rings), 110, 0);
                // Dark lip along the pod's lower outer edge.
                var lip = new List<V3[]>();
                for (int i = 0; i < n; i++)
                {
                    double t = i / (double)(n - 1), x = xa + (xb - xa) * t;
                    var (surf, zl) = SkirtSide(f, x);
                    double bell = Math.Pow(Math.Sin(Math.PI * Clamp(t, 0, 1)), 0.75);
                    double bulge = 1.9 * bell, zb = Math.Max(1.2, zl - 2.0);
                    double yIn = f.Yc + s * (surf + 1.5 + bulge * 0.55), yOut = f.Yc + s * (surf + 1.95 + bulge);
                    lip.Add([new V3(x, yIn, zb), new V3(x, yOut, zb + 0.85), new V3(x, yOut, zb + 1.55), new V3(x, yIn, zb + 1.25)]);
                }
                b.With(Dark, () => b.Loft(lip), 55, 0);
            }
        }
    }
}
