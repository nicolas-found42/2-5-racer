using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private static void Front(Builder b, CarFit f, int style, int color)
    {
        switch (style)
        {
            case 1: FrontLip(b, f); break;
            case 2: FrontSplitter(b, f); break;
            case 3: FrontCornerKit(b, f); break;
            case 4: FrontVented(b, f); break;
            default: FrontBullBar(b, f); break;
        }
    }

    /// <summary>Thin carbon contour lip hugging the lower bumper, upswept and tapered at both corners.</summary>
    private static void FrontLip(Builder b, CarFit f)
    {
        double c = f.Yc, span = Math.Max(2.0, f.Hz - f.Nz);
        double w = Math.Min(WrapHalf(f), f.Hw * 0.90);
        if (w < 4) w = Math.Max(3, f.Hw * 0.88);
        double hBase = Utility(f) ? Math.Max(1.8, Math.Min(2.8, 0.12 * span)) : Math.Max(1.6, Math.Min(2.5, 0.11 * span));
        double zBase = Math.Max(1.9, f.Nz - (Utility(f) ? 0.2 : 0.5));
        int n = 25;
        var rings = new List<V3[]>();
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)(n - 1), y = c - w + 2 * w * t;
            double u = Math.Abs(y - c) / Math.Max(1e-6, w);
            double ef = 0.34 + 0.66 * Smooth(Math.Min(t, 1 - t) / 0.09);
            double lift = 0.75 * Smooth((u - 0.72) / 0.28);
            double zLo = Math.Max(1.7, zBase + lift * 0.35), zHi = Math.Min(f.Hz - 1.2, zLo + hBase * (0.72 + 0.28 * ef) + lift * 0.45);
            if (zHi < zLo + 0.8) zHi = Math.Min(f.H - 0.8, zLo + 0.8);
            double proud = 0.72 * ef;
            double sLo = FrontSurf(f, y, zLo), sHi = FrontSurf(f, y, zHi);
            // The fit grid stops at 84% of the half width. Ease the
            // final stations back into the corner instead of leaving a
            // ledge across the tyre opening.
            double tuck = Smooth((u - .83) / .17);
            double xOutLo = sLo + proud - .8 * tuck, xOutHi = sHi + proud - .9 * tuck;
            if (f.WheelAt(1) is { } wheel && u > .65)
            {
                double stop = Math.Min(f.X1 - .6, wheel.X + wheel.R + .8);
                xOutLo = Math.Max(stop, xOutLo);
                xOutHi = Math.Max(stop, xOutHi);
            }
            rings.Add([
                new V3(sLo - 1.35, y, zLo), new V3(xOutLo - 0.45, y, zLo - 0.08), new V3(xOutLo, y, zLo + 0.32),
                new V3(xOutHi, y, zHi - 0.28), new V3(xOutHi - 0.25, y, zHi), new V3(sHi - 1.35, y, zHi)]);
        }
        b.With(b.Rgb, () => b.Loft(rings, smooth: true), 95, b.Flags);
    }

    /// <summary>A flat carbon splitter under the nose; short, tapered at the corners and tucked into the valance.</summary>
    private static void FrontSplitter(Builder b, CarFit f)
    {
        double c = f.Yc;
        bool utility = Utility(f);
        double w = Math.Min(WrapHalf(f), f.Hw * 0.91);
        if (w < 4) w = Math.Max(3, f.Hw * 0.9);
        double p = utility ? 2.4 : Clamp(Math.Round(0.017 * f.L), 2.0, 3.6);
        double z0 = Math.Max(1.75, f.Nz - (utility ? 0.3 : 0.6));
        double th = utility ? 1.1 : 0.72;
        int n = 25;
        var rings = new List<V3[]>();
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)(n - 1), y = c - w + 2 * w * t;
            double u = Math.Abs(y - c) / Math.Max(1e-6, w);
            double ef = 0.25 + 0.75 * Math.Pow(Math.Max(0, 1 - Math.Pow(u, 2.6)), 0.9);
            double surf = FrontSurf(f, y, z0 + 0.5);
            double xF = Math.Min(f.X1 + 5.2, surf + p * ef);
            double xB = surf - 1.45;
            if (xF < xB + 0.9) xF = xB + 0.9;
            rings.Add([
                new V3(xB, y, z0), new V3(xF - 0.35, y, z0), new V3(xF, y, z0 + 0.26),
                new V3(xF - 0.12, y, z0 + th), new V3(xB, y, z0 + th)]);
        }
        b.With(Carbon, () => b.Loft(rings, smooth: true), 100, 0);
        // Subtle bright leading edge along the blade.
        var edge = new List<V3[]>();
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)(n - 1), y = c - w + 2 * w * t;
            double u = Math.Abs(y - c) / Math.Max(1e-6, w);
            double ef = 0.25 + 0.75 * Math.Pow(Math.Max(0, 1 - Math.Pow(u, 2.6)), 0.9);
            double surf = FrontSurf(f, y, z0 + 0.5);
            double xF = Math.Min(f.X1 + 5.2, surf + p * ef);
            if (xF < surf - 0.55) xF = surf - 0.55;
            edge.Add([new V3(xF - 0.10, y, z0 + th + 0.02), new V3(Math.Max(surf - 1.3, xF - 0.85), y, z0 + th + 0.02)]);
        }
        b.With(CarbonHi, () => b.Sheet(edge, V3.Up), 85, 0);
    }

    /// <summary>Compact front-corner splitters with a short vertical end lip, hugging the bumper corners.</summary>
    private static void FrontCornerKit(Builder b, CarFit f)
    {
        double c = f.Yc;
        bool utility = Utility(f);
        double z0 = Math.Max(1.8, f.Nz - 0.55);
        double w = Math.Min(WrapHalf(f), f.Hw * 0.92);
        for (int s = -1; s <= 1; s += 2)
        {
            double yIn = c + s * f.Hw * (utility ? 0.56 : 0.58);
            double yOut = c + s * Math.Min(w, f.Hw * 0.89);
            var lo = Math.Min(yIn, yOut); var hi = Math.Max(yIn, yOut);
            int n = 7;
            var rings = new List<V3[]>();
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)(n - 1), y = lo + (hi - lo) * t;
                double u = Math.Abs(y - c) / Math.Max(1e-6, w);
                double ef = 0.30 + 0.70 * Smooth(Math.Min(t, 1 - t) / 0.16);
                double surf = FrontSurf(f, y, z0 + 0.5);
                double p = (utility ? 1.4 : 1.55) * (0.55 + 0.45 * (1 - u * u));
                double xF = Math.Min(f.X1 + 5.0, surf + p);
                double xB = surf - 1.3;
                if (xF < xB + 0.9) xF = xB + 0.9;
                rings.Add([
                    new V3(xB, y, z0), new V3(xF - 0.3, y, z0), new V3(xF, y, z0 + 0.28),
                    new V3(xF - 0.12, y, z0 + 1.05), new V3(xB, y, z0 + 1.05)]);
            }
            Bracket(b, rings[n / 2][^1], .56);
            b.With(b.Rgb, () => b.Loft(rings, smooth: true), 95, b.Flags);
            // Short vertical fence on the outer corner.
            double ye = c + s * Math.Min(w, f.Hw * 0.86);
            double se = FrontSurf(f, ye, z0 + 0.7);
            var fin = new[]
            {
                new V3(se - 1.2, ye, z0 + 0.15), new V3(se + 0.55, ye, z0 + 0.15), new V3(se + 0.25, ye, z0 + 2.35),
                new V3(se - 0.75, ye, z0 + 2.65),
            };
            b.With(Carbon, () => b.Slab(fin, new V3(0, s * 0.55, 0), new V3(0, s, 0), false), 85, 0);
        }
    }

    /// <summary>Recessed dark lower intake with a pair of slim body-colour bars and compact corner brake ducts.</summary>
    private static void FrontVented(Builder b, CarFit f)
    {
        double c = f.Yc, span = Math.Max(2.0, f.Hz - f.Nz);
        bool utility = Utility(f);
        double zLo = Math.Max(2.1, f.Nz + (utility ? 0.7 : 0.6));
        double h = Clamp(0.28 * span, 2.6, utility ? 5.0 : 4.4);
        double zHi = Math.Min(f.Hz - 1.6, zLo + h);
        if (zHi < zLo + 1.6) { zLo = Math.Max(1.9, zHi - 2.4); }
        double half = Math.Min(f.Hw * 0.38, utility ? 11.0 : 8.5);
        FrontPatch(b, f, c - half, c + half, _ => zLo, _ => zHi, 0.40, 0.80, Carbon, 60, 0, 7);
        FrontPatch(b, f, c - half * 0.90, c + half * 0.90, _ => zLo + 0.38, _ => zHi - 0.32, 0.50, 0.45, Deeper, 55, 0, 6);
        // Two slim horizontal body-colour bars inside the opening.
        double bh = Math.Max(0.38, (zHi - zLo) * 0.12);
        foreach (double fz in new[] { 0.34, 0.66 })
        {
            double zc = zLo + (zHi - zLo) * fz;
            FrontPatch(b, f, c - half * 0.88, c + half * 0.88, _ => zc - bh * 0.5, _ => zc + bh * 0.5, 0.58, 0.42, b.Skin, 105, b.Flags, 5);
        }
        // Small corner brake ducts.
        for (int s = -1; s <= 1; s += 2)
        {
            double yD = c + s * Math.Min(f.Hw * 0.64, WrapHalf(f) * 0.86);
            double zD = zLo + (zHi - zLo) * 0.48;
            Bracket(b, new V3(FrontSurf(f, yD, zD) - .45, yD, zD), .66);
            double yBar = c + s * half * .72;
            Bracket(b, new V3(FrontSurf(f, yBar, zD) - .45, yBar, zD), .66);
            FrontPatch(b, f, yD - 1.45, yD + 1.45, _ => zD - 1.05, _ => zD + 1.05, 0.36, 0.75, Dark, 45, 0, 4);
            FrontPatch(b, f, yD - 0.85, yD + 0.85, _ => zD - 0.58, _ => zD + 0.58, 0.45, 0.45, Deeper, 55, 0, 3);
        }
        if (utility)
        {
            // Low skid strip over the utility opening.
            FrontPatch(b, f, c - half, c + half, _ => zLo - 0.12, _ => zLo + 0.42, 0.62, 0.65, 0x6f7884, 80, 0, 6);
        }
    }

    /// <summary>Compact tubular nose guard hugging the bumper, with two small warm lamp pods.</summary>
    private static void FrontBullBar(Builder b, CarFit f)
    {
        double c = f.Yc, span = Math.Max(2.0, f.Hz - f.Nz);
        bool utility = Utility(f);
        double k = Clamp(Scale(f), 0.72, 1.08);
        double zLo = Math.Max(2.2, f.Nz + 0.45), zHi = Math.Min(f.Hz - 2.4, Math.Max(zLo + 3.4, f.Nz + 0.40 * span));
        if (zHi < zLo + 2.6) zHi = Math.Min(f.Hz - 1.8, zLo + 2.8);
        double yHalf = Math.Min(f.Hw * (utility ? 0.55 : 0.48), f.W * 0.38);
        if (yHalf < 4) yHalf = Math.Min(f.Hw * 0.6, 4.5);
        int rgb = utility ? Dark : CarbonDark;
        double proud = 0.78, tubeR = (utility ? 0.62 : 0.50) * k;

        V3 OnSurf(double y, double z, double pr)
        {
            double s = FrontSurf(f, y, z);
            return new V3(Math.Min(f.X1 + 5.6, s + pr), y, z);
        }
        // Two uprights and two cross tubes follow the measured bumper contour.
        for (int s = -1; s <= 1; s += 2)
        {
            double y = c + s * yHalf * 0.82;
            var path = new List<V3>();
            for (int i = 0; i <= 3; i++)
            {
                double z = zLo + (zHi - zLo) * i / 3.0;
                path.Add(OnSurf(y, z, proud * (1 - 0.12 * i / 3.0)));
            }
            b.With(rgb, () => b.Tube(path, tubeR, 6), 75, 0);
        }
        foreach (double zz in new[] { zLo + 0.25, zLo + (zHi - zLo) * 0.58, zHi })
        {
            var path = new List<V3>();
            for (int i = 0; i < 9; i++)
            {
                double t = i / 8.0, y = c + yHalf * 0.90 * (2 * t - 1);
                path.Add(OnSurf(y, zz, proud * (zz == zHi ? 0.90 : 1.0)));
            }
            b.With(rgb, () => b.Tube(path, tubeR * 0.94, 6), 75, 0);
        }
        // Short mounting feet into the bumper face.
        foreach (int s in new[] { -1, 1 })
        {
            double y = c + s * yHalf * 0.82;
            foreach (double zz in new[] { zLo + 0.4, zHi - 0.4 })
            {
                double surf = FrontSurf(f, y, zz);
                b.With(Dark, () => b.Box(surf - 1.2, surf + proud * 0.45, y - 0.75 * k, y + 0.75 * k, zz - 0.55 * k, zz + 0.55 * k), 45, 0);
            }
        }
        // Compact warm lamp pods on the upper bar.
        double zl = Math.Min(f.Hz - 1.8, zHi + 0.45);
        if (zl > zHi + 0.2 && zl < f.Hz - 1.0)
        {
            foreach (int s in new[] { -1, 1 })
            {
                double yl = c + s * Math.Min(yHalf * 0.42, 6.0);
                double xl = OnSurf(yl, zl, proud + 0.32).X;
                b.With(Dark, () => b.Box(xl - 1.0 * k, xl, yl - 0.85 * k, yl + 0.85 * k, zl - 0.7 * k, zl + 0.7 * k), 50, 0);
                b.With(Lamp, () => b.Box(xl - 0.12, xl + 0.24, yl - 0.60 * k, yl + 0.60 * k, zl - 0.50 * k, zl + 0.50 * k), 110, 0);
            }
        }
        if (utility)
        {
            double yh = Math.Min(yHalf * 0.8, f.Hw * 0.5);
            double zs = Math.Max(1.8, zLo - 0.7);
            double s0 = FrontSurf(f, c, zs);
            b.With(0x6f7884, () => b.Ramp(Math.Max(f.X0 + 2, s0 - 4.0), Math.Min(f.X1 + 4.6, s0 + 1.2), c - yh, c + yh, zs - 0.5, zs, zs - 0.05), 80, 0);
        }
    }
}
