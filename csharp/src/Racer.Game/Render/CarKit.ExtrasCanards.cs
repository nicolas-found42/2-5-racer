using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    /// <summary>Front-corner aero: a single dive plane per side, stacked double planes, or vertical corner fins.</summary>
    private static void CanardKit(Builder b, CarFit f, int style)
    {
        double c = f.Yc, hw = f.Hw;
        double k = Clamp(Scale(f), 0.85, 1.18);
        double zSpan = Math.Max(1.0, f.Hz - f.Nz);
        double zLow = Clamp(f.Nz + Clamp(0.34 * zSpan, 2.2, 8.5), 2.4, Math.Max(2.6, f.Hz - 2.2));
        if (style == 3) { CornerFins(b, f, k); return; }

        double chord = Clamp(0.075 * f.L, 8.5, 12.5);
        double rise = Clamp(2.8 * k, 2.3, 3.3);
        double yIn = hw * 0.62, yOut = Math.Min(hw * 0.97 + 0.6, hw + 1.1 * k), yTip = hw + 1.15 * k;
        if (style == 1)
        {
            foreach (int s in new[] { -1, 1 }) Blade(b, f, s, zLow, chord, rise, yIn, yOut, yTip, k);
            return;
        }

        double upper = Math.Min(zLow + 3.6 * k, Math.Max(zLow + 1.8, f.Hz - 1.4));
        foreach (int s in new[] { -1, 1 })
        {
            Blade(b, f, s, zLow, chord, rise, yIn, yOut, yTip, k);
            Blade(b, f, s, upper, chord * 0.80, rise * 0.78, yIn * 1.04, yOut * 1.01, yTip * 1.01, k);
        }
    }

    /// <summary>One swept carbon blade attached to the measured nose corner at height z, with an outer end flick.</summary>
    private static void Blade(Builder b, CarFit f, int s, double z, double chord, double rise,
        double yInAbs, double yOutAbs, double yTipAbs, double k)
    {
        double c = f.Yc;
        double yIn = c + s * yInAbs, yOut = c + s * yOutAbs, yTip = c + s * yTipAbs;
        double xIn = FrontSurf(f, yIn, z) + 0.75 * k;
        double xOut = FrontSurf(f, yOut, z + 0.5) + 1.25 * k;
        double thick = Clamp(0.9 * k, 0.78, 1.12);
        var top = new[]
        {
            new V3(xIn, yIn, z),
            new V3(xOut, yOut, z + 0.55 * rise),
            new V3(xOut - chord * 0.82, yTip, z + rise),
            new V3(xIn - chord * 0.55, yIn + s * (yOutAbs - yInAbs) * 0.34, z + rise * 0.52),
        };
        Detail(b, Carbon, 110, () => b.Slab(top, new V3(0, 0, thick), V3.Up));

        double yF = yTip + s * 0.12;
        var flick = new[]
        {
            new V3(xOut - chord * 0.82, yF, z + rise - 0.2),
            new V3(xOut + 0.15, yF, z + 0.55 * rise),
            new V3(xOut - chord * 0.30, yF, z + rise + 1.35 * k),
            new V3(xOut - chord * 0.62, yF, z + rise + 0.65 * k),
        };
        Detail(b, CarbonHi, 85, () => b.Slab(flick, new V3(0, s * 0.55 * k, 0), new V3(0, s, 0), false));
    }

    /// <summary>Tall vertical carbon fins standing on the front bumper corners, swept back toward the top.</summary>
    private static void CornerFins(Builder b, CarFit f, double k)
    {
        double c = f.Yc, hw = f.Hw;
        double zLo = Math.Max(1.9, f.Nz + 0.2);
        double zHi = Math.Min(f.Hz - 1.2, zLo + Clamp(10.5 * k, 8.0, 11.8));
        if (zHi < zLo + 4.2) zHi = zLo + 4.2;
        double chord = Clamp(0.055 * f.L, 5.5, 8.6), sweep = chord * 0.55, thick = Clamp(0.78 * k, 0.66, 0.95);
        double yAbs = Math.Min(hw * 0.95, hw + 0.2);
        double zMid = (zLo + zHi) * 0.5;
        foreach (int s in new[] { -1, 1 })
        {
            double y = c + s * yAbs;
            double surf = FrontSurf(f, y, zMid);
            double xBack = Math.Min(surf + 1.1, f.X1 + 2.0);
            double xFront = Math.Min(f.X1 + 7.1, surf + chord);
            if (xFront < xBack + 2.2) xFront = xBack + 2.2;
            var fin = new[]
            {
                new V3(xBack, y, zLo),
                new V3(xFront, y, zLo + 0.15),
                new V3(Math.Max(xBack + 0.45, xFront - sweep), y, zHi),
                new V3(xBack + chord * 0.12, y, zHi),
            };
            Detail(b, Carbon, 105, () => b.Slab(fin, new V3(0, s * thick, 0), new V3(0, s, 0), false));
            b.AddBox(xBack - 0.2, xFront + 0.2, Math.Min(y - s * 0.6, y + s * thick), Math.Max(y - s * 0.6, y + s * thick), zLo, zHi);
        }
    }
}
