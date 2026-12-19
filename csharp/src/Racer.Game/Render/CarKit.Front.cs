using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private static void Front(Builder b, CarFit f, int style, int color)
    {
        switch (style)
        {
            case 1: FrontLip(b, f, Utility(f) ? 4.0 : 4.0, Utility(f) ? 1.8 : 2.6); break;
            case 2: FrontSplitter(b, f); break;
            case 3: FrontCanards(b, f); break;
            case 4: FrontVented(b, f); break;
            default: FrontBullBar(b, f); break;
        }
    }

    /// <summary>Contour lip / valance: a thin strip wrapping the measured nose contour with an optional forward foot.</summary>
    private static void FrontLip(Builder b, CarFit f, double height, double proud, bool accent = true)
    {
        double c = f.Yc;
        bool utility = Utility(f);
        double w = Math.Min(WrapHalf(f), f.Hw * (utility ? 0.88 : 0.93));
        if (w < 4) w = Math.Max(3, f.Hw * 0.90);
        int n = 15;
        double zBase = utility ? Math.Max(2.6, f.Nz - 0.6) : Math.Max(2.2, f.Nz - 1.2);
        var rings = new List<V3[]>();
        var topFront = new List<V3>();
        var topBack = new List<V3>();
        for (int i = 0; i < n; i++)
        {
            double y = c - w + 2 * w * i / (n - 1);
            double u = Math.Abs(y - c) / Math.Max(1e-6, w);
            double lift = (utility ? 0.6 : 1.2) * Smooth((u - 0.68) / 0.32);
            double zLo = Math.Max(1.6, zBase + lift);
            double zHi = Math.Min(f.Hz, zLo + height + lift * 0.35);
            double surf = FrontSurf(f, y, (zLo + zHi) * 0.5);
            double p = proud * (1 - 0.55 * u * u);
            double foot = (utility ? 1.0 : 2.6) * (1 - 0.72 * u * u);
            double xBack = surf - 1.8;
            double xTop = Math.Min(f.X1 + 7.3, surf + p);
            double xFoot = Math.Min(f.X1 + 7.4, surf + p + foot);
            rings.Add([
                new V3(xBack, y, zLo - 0.35), new V3(xFoot, y, zLo - 0.35), new V3(xFoot + 0.15, y, zLo + 0.35),
                new V3(xTop + 0.05, y, zLo + Math.Min(1.2, height * 0.45)), new V3(xTop, y, zHi - 0.45),
                new V3(xTop - 0.45, y, zHi), new V3(xBack, y, zHi)]);
            double zt = zHi + 0.08;
            topFront.Add(new V3(xTop - 0.15, y, zt));
            topBack.Add(new V3(Math.Max(xBack, xTop - 1.25), y, zt));
        }
        b.With(Carbon, () => b.Loft(rings), 70, 0);
        if (accent)
            b.With(b.Skin, () => b.Sheet([topFront.ToArray(), topBack.ToArray()], V3.Up), 110, 0);
    }

    private static void FrontSplitter(Builder b, CarFit f)
    {
        double c = f.Yc;
        bool utility = Utility(f);
        double p = utility ? 3.4 : Clamp(Math.Round(0.022 * f.L), 3.5, 6.5) + (Exotic(f) ? 0.4 : 0);
        p = Math.Min(7.2, p);
        double z0 = utility ? Math.Max(3.6, f.Nz - 0.8) : Math.Max(1.8, f.Nz - 1.2);
        double th = utility ? 1.8 : 1.05;
        double w = Math.Min(WrapHalf(f), f.Hw * 0.94);
        if (w < 4) w = Math.Max(3, f.Hw * 0.92);
        int n = 17;
        var rings = new List<V3[]>();
        var edgeFront = new List<V3>();
        var edgeBack = new List<V3>();
        for (int i = 0; i < n; i++)
        {
            double y = c - w + 2 * w * i / (n - 1);
            double u = Math.Abs(y - c) / Math.Max(1e-6, w);
            double fall = 0.16 + 0.84 * Math.Pow(Math.Max(0, 1 - Math.Pow(u, 2.7)), 1.0);
            if (utility) fall = 0.25 + 0.75 * fall;
            double surf = FrontSurf(f, y, z0 + 0.6);
            double xF = Math.Min(f.X1 + 7.3, surf + p * fall);
            double xB = surf - 2.3;
            rings.Add([
                new V3(xB, y, z0), new V3(xF - 0.8, y, z0), new V3(xF, y, z0 + 0.45),
                new V3(xF - 0.15, y, z0 + th), new V3(xB, y, z0 + th)]);
            edgeFront.Add(new V3(xF - 0.12, y, z0 + th + 0.08));
            edgeBack.Add(new V3(Math.Max(xB, xF - 1.15), y, z0 + th + 0.08));
        }
        b.With(Carbon, () => b.Loft(rings), 105, 0);
        b.With(CarbonHi, () => b.Sheet([edgeFront.ToArray(), edgeBack.ToArray()], V3.Up), 85, 0);

        // Air dam ties the plate up into the bumper face.
        double damLo = Math.Min(z0 + th + 0.2, f.Nz + 0.8);
        double damHi = Math.Min(f.Hz - 2, Math.Max(damLo + 1.8, f.Nz + 2.6));
        FrontPatch(b, f, c - w * 0.56, c + w * 0.56, _ => damLo, _ => damHi, 0.9, 1.1, Dark, 30, 0, 9);

        // Vertical endplates at the corners.
        for (int s = -1; s <= 1; s += 2)
        {
            double yE = c + s * Math.Min(f.Hw * 0.90, w * 0.95);
            double surf = FrontSurf(f, yE, z0 + 1);
            double xF = Math.Min(f.X1 + 7.0, surf + p * 0.34 + 0.6);
            double xB = surf - 2.1;
            double hEnd = utility ? 3.0 : 3.2;
            var plate = new[]
            {
                new V3(xB, yE + s * 0.55, z0), new V3(xF + 0.4, yE + s * 0.55, z0),
                new V3(xF + 0.55, yE + s * 0.55, z0 + 1.25), new V3(xF - 0.5, yE + s * 0.55, z0 + hEnd),
                new V3(xB, yE + s * 0.55, z0 + hEnd),
            };
            int endRgb = Carbon;
            b.With(endRgb, () => b.Slab(plate, new V3(0, s * 1.0, 0), new V3(0, s, 0)), 100, 0);
            var cap = new[]
            {
                new V3(xF - 0.55, yE + s * 0.58, z0 + hEnd), new V3(xF + 0.25, yE + s * 0.58, z0 + hEnd),
                new V3(xF + 0.55, yE + s * 0.58, z0 + 1.25), new V3(xF + 0.25, yE + s * 0.58, z0 + 0.8),
            };
            b.With(CarbonHi, () => b.Slab(cap, new V3(0, s * 0.25, 0), new V3(0, s, 0), false), 85, 0);
        }

        bool rods = !(Exotic(f) && f.H / Math.Max(1, f.L) < 0.265);
        if (rods)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                double yR = c + s * Math.Min(w * 0.24, Clamp(0.16 * f.Hw, 4.0, 6.5));
                double xBlade = Math.Min(f.X1 + 6.5, FrontSurf(f, yR, z0 + 0.8) + p * 0.58);
                double zTop = Math.Min(f.Nz + 0.34 * (f.Hz - f.Nz) + 1.5, f.Hz - 2.4);
                if (zTop < z0 + 2.5) zTop = Math.Min(f.Hz - 1.8, z0 + 2.8);
                var path = new[]
                {
                    new V3(xBlade - 0.4, yR, z0 + th - 0.1),
                    new V3((xBlade + FrontSurf(f, yR, zTop)) * 0.5 + 0.35, yR, (z0 + th + zTop) * 0.5),
                    new V3(FrontSurf(f, yR, zTop) + 0.25, yR, zTop),
                };
                b.With(Steel, () => b.Tube(path, 0.58, 4), 120, 0);
                b.With(Dark, () => b.Box(xBlade - 1.2, xBlade + 0.6, yR - 0.85, yR + 0.85, z0 + th - 0.15, z0 + th + 0.7), 35, 0);
            }
        }

        if (utility)
        {
            double yh = Math.Min(w * 0.34, f.Hw * 0.42);
            double xF = Math.Min(f.X1 + 5.8, FrontSurf(f, c, z0) + 2.0);
            double xB = Math.Max(f.X0 + 2, FrontSurf(f, c, z0) - 5.5);
            double floor = Math.Max(1.4, z0 - 1.8);
            b.With(Steel, () => b.Ramp(xB, xF, c - yh, c + yh, floor, floor + 0.5, z0 - 0.15), 95, 0);
            for (int s = -1; s <= 1; s += 2)
                b.With(Red, () => b.Box(xF - 1.4, xF - 0.2, c + s * yh * 0.42 - 0.55, c + s * yh * 0.42 + 0.55, z0 - 0.9, z0 + 0.25), 90, 0);
        }
    }

    private static void FrontCanards(Builder b, CarFit f)
    {
        double c = f.Yc;
        bool utility = Utility(f);
        FrontLip(b, f, utility ? 3.4 : 2.5, 1.55, true);
        if (utility)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                double yP = c + s * Math.Min(f.Hw * 0.74, WrapHalf(f) * 0.84);
                double zP = Clamp(Math.Max(3.4, f.Nz + 2.2), 3.0, f.Hz - 5);
                // Corner guard + steel bezel around a compact warm lamp lens.
                FrontPatch(b, f, yP - 2.0, yP + 2.0, _ => zP - 1.5, _ => zP + 2.5, 2.15, 2.2, Carbon, 75, 0, 4);
                FrontPatch(b, f, yP - 0.80, yP + 0.80, _ => zP - 0.62, _ => zP + 1.34, 2.78, 0.95, Steel, 95, 0, 3);
                FrontPatch(b, f, yP - 0.60, yP + 0.60, _ => zP - 0.42, _ => zP + 1.12, 3.18, 0.78, Lamp, 120, 0, 3);
                double yG = c + s * Math.Min(f.Hw * 0.90, WrapHalf(f) * 0.98);
                FrontPatch(b, f, yG - 1.25, yG + 1.25, _ => Math.Max(2.2, f.Nz - 0.8), _ => Math.Min(f.Hz - 2.5, f.Nz + 4.6), 2.2, 1.8, Steel, 95, 0, 3);
            }
            return;
        }

        double chord = Clamp(Math.Round(0.06 * f.L), 7, 10);
        double zLow = Clamp(f.Nz + 3.0, 3.6, f.Hz - 6.8);
        double spacing = 3.55;
        double hw = f.Hw;
        for (int s = -1; s <= 1; s += 2)
        {
            for (int tier = 0; tier < 2; tier++)
            {
                double zB = zLow + tier * spacing;
                if (zB > f.Hz - 3.8) continue;
                double cChord = chord * (tier == 0 ? 1.0 : 0.78);
                double rise = tier == 0 ? 3.0 : 2.2;
                double yIn = c + s * hw * (tier == 0 ? 0.68 : 0.72);
                double yOut = c + s * Math.Min(hw * 0.93, hw + 1.0 - tier * 0.2);
                double xIn = FrontSurf(f, yIn, zB) + 1.0;
                double xOut = FrontSurf(f, yOut, zB + 0.5) + 1.45;
                double yTip = c + s * Math.Min(hw * 0.90, Math.Abs(yOut - c) + 0.9);
                var top = new[]
                {
                    new V3(xIn, yIn, zB),
                    new V3(xOut + 0.2, yOut + s * 0.25, zB + 0.55),
                    new V3(xOut - cChord * 0.82, yTip, zB + rise),
                    new V3(xIn - cChord * 0.55, c + s * Math.Abs(yOut - c) * 0.74, zB + rise * 0.56),
                };
                b.With(Carbon, () => b.Slab(top, new V3(0, 0, 1.0), V3.Up), 110, 0);
                // A short carbon outer flick (no free-standing ear) finishes the canard tip.
                double yFl = yTip - s * 0.15;
                var flick = new[]
                {
                    new V3(xOut - cChord * 0.82, yFl, zB + rise - 0.15),
                    new V3(xOut + 0.15, yFl, zB + 0.55),
                    new V3(xOut - cChord * 0.10, yFl, zB + rise + 0.78),
                    new V3(xOut - cChord * 0.60, yFl, zB + rise + 0.38),
                };
                b.With(CarbonHi, () => b.Slab(flick, new V3(0, s * 0.8, 0), new V3(0, s, 0), false), 85, 0);
            }
        }
    }

    private static void FrontVented(Builder b, CarFit f)
    {
        double c = f.Yc;
        bool utility = Utility(f);
        FrontLip(b, f, utility ? 2.6 : 1.8, 1.0, false);
        if (utility)
        {
            double zHi = Math.Min(f.Hz - 3, f.Nz + 0.58 * (f.Hz - f.Nz));
            double zLo = Math.Max(zHi - 3.3, f.Nz + 1.4);
            double yh = f.Hw * 0.56;
            FrontPatch(b, f, c - yh, c + yh, _ => zLo, _ => zHi, 1.2, 1.1, Carbon, 75, 0, 7);
            FrontPatch(b, f, c - yh * 0.93, c + yh * 0.93, _ => zLo + 0.55, _ => zLo + 1.45, 1.85, 0.7, Steel, 110, 0, 5);
            FrontPatch(b, f, c - yh * 0.93, c + yh * 0.93, _ => zLo + 1.85, _ => zLo + 2.75, 1.85, 0.7, Steel, 110, 0, 5);
            FrontPatch(b, f, c - 1.3, c + 1.3, _ => zLo + 1.1, _ => zLo + 2.2, 2.2, 0.7, b.Skin, 105, 0, 2);
            return;
        }

        double height = Clamp(0.20 * (f.Hz - f.Nz) + 2.4, 6.0, 8.2);
        double z0 = Math.Max(2.5, f.Nz + 0.8);
        if (z0 + height > f.Hz - 1.5) height = Math.Max(3.5, f.Hz - 1.5 - z0);
        double yB = f.W * 0.25, yT = f.W * 0.18;

        if (Muscle(f))
        {
            for (int s = -1; s <= 1; s += 2)
            {
                double cx = c + s * f.W * 0.185, hwM = Math.Min(f.W * 0.14, 4.6);
                FrontPatch(b, f, cx - hwM - 0.5, cx + hwM + 0.5, _ => z0, _ => z0 + height, 1.15, 1.0, Carbon, 65, 0, 4);
                FrontPatch(b, f, cx - hwM, cx + hwM, _ => z0 + 0.55, _ => z0 + height - 0.5, 1.65, 0.55, Deeper, 150, 127, 4);
                FrontPatch(b, f, cx - hwM, cx + hwM, _ => z0 + height * 0.46, _ => z0 + height * 0.46 + 0.95, 2.0, 0.55, b.Skin, 105, 0, 3);
            }
            FrontPatch(b, f, c - 1.1, c + 1.1, _ => z0 + 0.2, _ => z0 + height - 0.2, 1.45, 0.9, b.Skin, 100, 0, 2);
        }
        else
        {
            double h1 = height * 0.42, h2 = height * 0.30, h3 = height - h1 - h2;
            FrontPatch(b, f, c - yB, c + yB, _ => z0, _ => z0 + h1, 1.25, 1.0, Carbon, 65, 0, 7);
            FrontPatch(b, f, c - (yB + yT) * 0.5, c + (yB + yT) * 0.5, _ => z0 + h1, _ => z0 + h1 + h2, 1.25, 1.0, Carbon, 65, 0, 6);
            FrontPatch(b, f, c - yT, c + yT, _ => z0 + h1 + h2, _ => z0 + height, 1.25, 1.0, Carbon, 65, 0, 5);
            // Dark recessed vent mouth in three stepped panels (reads as a tapered opening).
            FrontPatch(b, f, c - yB * 0.86, c + yB * 0.86, _ => z0 + 0.5, _ => z0 + h1, 1.75, 0.5, Deeper, 150, 127, 6);
            FrontPatch(b, f, c - (yB + yT) * 0.5 * 0.83, c + (yB + yT) * 0.5 * 0.83, _ => z0 + h1, _ => z0 + h1 + h2, 1.75, 0.5, Deeper, 150, 127, 5);
            FrontPatch(b, f, c - yT * 0.80, c + yT * 0.80, _ => z0 + h1 + h2, _ => z0 + height - 0.4, 1.75, 0.5, Deeper, 150, 127, 4);
            if (Exotic(f))
            {
                foreach (double u in new[] { -0.45, 0.0, 0.45 })
                    FrontPatch(b, f, c + u * yB - 0.45, c + u * yB + 0.45, _ => z0 + 0.55, _ => z0 + height * 0.78, 2.05, 0.45, b.Skin, 105, 0, 2);
            }
            else
            {
                foreach (double zz in new[] { z0 + height * 0.36, z0 + height * 0.66 })
                {
                    double u = (zz - z0) / height;
                    double hw = yB + (yT - yB) * Clamp((u - 0.42) / 0.58, 0, 1);
                    FrontPatch(b, f, c - hw * 0.93, c + hw * 0.93, _ => zz, _ => zz + 1.0, 2.1, 0.55, b.Skin, 105, 0, 5);
                }
            }
        }

        // Brake ducts / fog pockets on both corners.
        for (int s = -1; s <= 1; s += 2)
        {
            double yD = c + s * Math.Min(f.Hw * 0.62, f.Hw * 0.94 - 2.6);
            double zD = z0 + height * 0.50;
            FrontPatch(b, f, yD - 2.0, yD + 2.0, _ => zD - 1.7, _ => zD + 1.7, 1.35, 1.0, Dark, 45, 0, 3);
            FrontPatch(b, f, yD - 1.25, yD + 1.25, _ => zD - 1.0, _ => zD + 1.0, 1.85, 0.55, Deeper, 150, 127, 3);
            FrontPatch(b, f, yD - 0.42, yD + 0.42, _ => zD - 0.45, _ => zD + 0.45, 2.15, 0.35, Lamp, 120, 0, 2);
            double yF = c + s * Math.Min(f.Hw * 0.88, WrapHalf(f) * 0.94);
            FrontPatch(b, f, yF - 0.9, yF + 0.9, _ => z0 + 0.1, _ => Math.Min(z0 + 3.8, f.Hz - 2), 1.55, 1.2, Carbon, 80, 0, 3);
            FrontPatch(b, f, yF - 0.55, yF + 0.55, _ => z0 + 0.6, _ => Math.Min(z0 + 1.25, f.Hz - 3), 2.0, 0.45, b.Skin, 105, 0, 2);
            FrontPatch(b, f, yF - 0.35, yF + 0.35, _ => z0 + 2.2, _ => Math.Min(z0 + 2.7, f.Hz - 3), 2.0, 0.45, b.Skin, 105, 0, 2);
        }
    }

    private static void FrontBullBar(Builder b, CarFit f)
    {
        double c = f.Yc;
        bool utility = Utility(f);
        if (utility)
        {
            double w = Math.Min(WrapHalf(f), f.Hw * 0.92);
            double zB = Math.Max(3.4, f.Nz + 0.7);
            double beamTop = zB + 3.2;
            FrontPatch(b, f, c - w, c + w, _ => zB, _ => beamTop, 2.2, 2.4, Dark, 60, 0, 11);
            FrontPatch(b, f, c - w * 0.95, c + w * 0.95, _ => beamTop - 0.55, _ => beamTop + 0.25, 2.65, 0.7, Steel, 105, 0, 9);
            for (int s = -1; s <= 1; s += 2)
            {
                double yG = c + s * Math.Min(f.Hw * 0.80, w * 0.90);
                FrontPatch(b, f, yG - 1.4, yG + 1.4, _ => zB - 0.3, _ => beamTop + 1.2, 2.0, 2.0, Dark, 55, 0, 3);
            }
            double ySpan = Math.Min(f.W * 0.27, f.Hw * 0.58);
            double topZ = Math.Min(f.Hz - 2.4, Math.Max(beamTop + 6.5, f.Nz + 0.55 * (f.Hz - f.Nz)));
            if (topZ < beamTop + 3.5) topZ = beamTop + 3.5;
            for (int s = -1; s <= 1; s += 2)
            {
                var path = new List<V3>();
                for (int k = 0; k < 4; k++)
                {
                    double t = k / 3.0;
                    double z = beamTop - 0.3 + (topZ - beamTop + 0.3) * t;
                    double y = c + s * ySpan * (1 - 0.12 * t);
                    double proud = 1.9 - 1.1 * t;
                    path.Add(new V3(FrontWrap(f, y, z, proud), y, z));
                }
                b.With(Dark, () => b.Tube(path, 0.95, 6), 80, 0);
            }
            double midBarZ = beamTop + (topZ - beamTop) * 0.55;
            foreach (double zz in new[] { topZ, midBarZ })
            {
                double shrink = zz == topZ ? 0.88 : 0.96;
                var path = new List<V3>();
                for (int k = 0; k < 9; k++)
                {
                    double t = k / 8.0;
                    double y = c + ySpan * shrink * (2 * t - 1);
                    double z = zz + (zz == topZ ? -0.05 : 0.15 * Math.Cos((t - 0.5) * Math.PI));
                    path.Add(new V3(FrontWrap(f, y, z, 1.45), y, z));
                }
                b.With(Dark, () => b.Tube(path, 0.88, 6), 80, 0);
            }
            for (int k = -1; k <= 1; k++)
            {
                double y = c + k * f.W * 0.115;
                b.With(Dark, () => b.Tube([new V3(FrontWrap(f, y, beamTop + 0.3, 1.6), y, beamTop + 0.3),
                    new V3(FrontWrap(f, y, midBarZ - 0.2, 1.1), y, midBarZ - 0.2)], 0.45, 4), 55, 0);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                double yl = c + s * f.W * 0.13, zl = midBarZ + 0.95;
                if (zl + 1.0 > f.Hz - 2.0) zl = midBarZ - 0.9;
                double xl = FrontWrap(f, yl, zl, 2.45);
                b.With(Dark, () => b.Box(xl - 1.25, xl, yl - 0.95, yl + 0.95, zl - 0.95, zl + 0.95), 55, 0);
                b.With(Lamp, () => b.Box(xl - 0.15, xl + 0.25, yl - 0.68, yl + 0.68, zl - 0.68, zl + 0.68), 120, 0);
            }
            double yh = Math.Min(w * 0.38, f.Hw * 0.46);
            double xSurf = FrontSurf(f, c, zB);
            double xF = Math.Min(f.X1 + 6.2, xSurf + 2.4);
            double xB = Math.Max(f.X0 + 2, xSurf - 5.0);
            double floor = Math.Max(1.4, zB - 1.9);
            b.With(Steel, () => b.Ramp(xB, xF, c - yh, c + yh, floor, floor + 0.4, zB - 0.1), 95, 0);
            for (int s = -1; s <= 1; s += 2)
                b.With(Red, () => b.Box(xF - 1.5, xF - 0.3, c + s * yh * 0.42 - 0.5, c + s * yh * 0.42 + 0.5, zB - 0.8, zB + 0.25), 95, 0);
            return;
        }

        // Street nudge / rally bar: two uprights, curved cross tubes and small warm lamp pods.
        double zStart = Math.Max(2.8, f.Nz - 0.3);
        double zTop = Math.Min(f.Hz - 2.2, Math.Max(zStart + 5.6, f.Nz + 0.48 * (f.Hz - f.Nz)));
        if (zTop < zStart + 3.0) zTop = Math.Min(f.Hz - 1.8, zStart + 3.2);
        if (LowNose(f)) zTop = Math.Min(f.Hz - 2.0, Math.Max(zTop, zStart + 4.4));
        double yHalf = Math.Min(f.W * 0.30, f.Hw * 0.56);
        bool chrome = Muscle(f);
        int barRgb = chrome ? Chrome : CarbonHi;
        for (int s = -1; s <= 1; s += 2)
        {
            double yb = c + s * yHalf, yt = c + s * yHalf * 0.90;
            var path = new[]
            {
                new V3(FrontWrap(f, yb, zStart, 2.8), yb, zStart),
                new V3(FrontWrap(f, (yb + yt) * 0.5, (zStart + zTop) * 0.5, 2.2), (yb + yt) * 0.5, (zStart + zTop) * 0.5),
                new V3(FrontWrap(f, yt, zTop, 1.7), yt, zTop),
            };
            b.With(barRgb, () => b.Tube(path, 1.20, 6), 95, 0);
        }
        double midZ = zStart + (zTop - zStart) * 0.48;
        foreach (double zz in new[] { zTop, midZ })
        {
            var path = new List<V3>();
            for (int k = 0; k < 7; k++)
            {
                double t = k / 6.0;
                double y = c + yHalf * 0.90 * (2 * t - 1);
                double z = zz + (zz == midZ ? -0.25 : 0.0) * Math.Sin(t * Math.PI);
                path.Add(new V3(FrontWrap(f, y, z, zz == zTop ? 1.9 : 2.2), y, z));
            }
            b.With(barRgb, () => b.Tube(path, 1.16, 6), 95, 0);
            b.With(b.Skin, () => b.Box(path[3].X - 0.45, path[3].X + 0.45, path[3].Y - 1.15, path[3].Y + 1.15, path[3].Z - 0.34, path[3].Z + 0.34), 110, 0);
        }
        bool lamps = zTop + 1.6 < f.Hz - 1.2;
        for (int s = -1; s <= 1; s += 2)
        {
            double yl = c + s * f.W * 0.11, zl = lamps ? zTop + 1.15 : midZ + 0.9;
            double xl = FrontWrap(f, yl, zl, 2.8);
            b.With(Dark, () => b.Box(xl - 1.35, xl, yl - 1.0, yl + 1.0, zl - 1.0, zl + 1.0), 55, 0);
            b.With(Lamp, () => b.Box(xl - 0.1, xl + 0.32, yl - 0.72, yl + 0.72, zl - 0.72, zl + 0.72), 120, 0);
            // Outboard lamp pod on the mid bar (reads as a rally light cluster).
            double y2 = c + s * f.W * 0.205, z2 = Math.Min(f.Hz - 1.8, midZ + 0.9);
            double x2 = FrontWrap(f, y2, z2, 2.65);
            b.With(Dark, () => b.Box(x2 - 1.15, x2, y2 - 0.82, y2 + 0.82, z2 - 0.82, z2 + 0.82), 55, 0);
            b.With(Lamp, () => b.Box(x2 - 0.1, x2 + 0.26, y2 - 0.58, y2 + 0.58, z2 - 0.58, z2 + 0.58), 120, 0);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            double yo = c + s * f.Hw * 0.40;
            FrontPatch(b, f, yo - 1.15, yo + 1.15, _ => Math.Max(2.3, zStart - 0.4), _ => Math.Min(f.Hz - 3, zStart + 3.8), 2.0, 1.6, Dark, 50, 0, 2);
        }
    }
}
