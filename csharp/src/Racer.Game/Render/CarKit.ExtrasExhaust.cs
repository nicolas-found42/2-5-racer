using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    /// <summary>Tail and side exhaust tips built from the measured tail contour and body-side stations.</summary>
    private static void ExhaustKit(Builder b, CarFit f, int style)
    {
        double c = f.Yc, k = Clamp(Scale(f), 0.86, 1.16);
        double half = Math.Min(TailW(f), f.Hw * 0.92);
        double span = Math.Max(2.0, f.Tt - f.Tz);
        double zMin = Math.Max(2.0, f.Tz + 1.0);
        double zMax = Math.Max(zMin + 1.0, f.Tt - 1.2);
        double zE = Clamp(f.Tz + Clamp(0.24 * span, 2.6, 8.5), zMin, zMax);

        switch (style)
        {
            case 1:
                for (int s = -1; s <= 1; s += 2)
                    Tip(b, f, c + s * half * 0.34, zE, 2.05 * k, 2.05 * k, 4.6 * k, 10, Chrome, 125);
                break;
            case 2:
                foreach (int s in new[] { -1, 1 })
                {
                    Tip(b, f, c + s * half * 0.18, zE, 1.70 * k, 1.70 * k, 4.0 * k, 10, Chrome, 125);
                    Tip(b, f, c + s * half * 0.40, zE, 1.70 * k, 1.70 * k, 4.0 * k, 10, Chrome, 125);
                }
                break;
            case 3:
                for (int s = -1; s <= 1; s += 2)
                    Tip(b, f, c + s * half * 0.34, zE, 2.75 * k, 1.32 * k, 4.4 * k, 12, Chrome, 125);
                break;
            case 4:
                Tip(b, f, c, zE, 3.55 * k, 3.15 * k, 6.8 * k, 14, Chrome, 125);
                break;
            case 5:
                SidePipes(b, f, k);
                break;
            default:
                Tip(b, f, c + half * 0.40, zE, 3.75 * k, 3.75 * k, 7.2 * k, 16, Chrome, 130);
                break;
        }
    }

    /// <summary>A polished elliptical tip from inside the tail to xOut, capped with a dark recessed bore face.</summary>
    private static void Tip(Builder b, CarFit f, double y, double z, double ry, double rz, double proud, int sides, int rgb, int gloss)
    {
        double surf = RearSurf(f, y, z);
        double xIn = Math.Min(f.X0 + 0.12 * f.L, surf + 3.2);
        if (xIn < surf + 1.2) xIn = surf + 1.2;
        double xOut = Math.Max(f.X0 - 7.4, surf - proud);
        if (xOut > xIn - 2.2) xOut = xIn - 2.2;

        V3[] Ring(double x, double scale)
        {
            var ring = new V3[sides];
            for (int i = 0; i < sides; i++)
            {
                double a = Math.PI * 2 * i / sides;
                ring[i] = new V3(x, y + Math.Cos(a) * ry * scale, z + Math.Sin(a) * rz * scale);
            }
            return ring;
        }
        double dx = xOut - xIn;
        var rings = new List<V3[]>
        {
            Ring(xIn, 0.86), Ring(xIn + dx * 0.55, 1.0), Ring(xIn + dx * 0.86, 1.0), Ring(xOut, 1.05),
        };
        b.With(rgb, () => b.Loft(rings, true, true), gloss, 0);
        var bore = new V3[sides];
        for (int i = 0; i < sides; i++)
        {
            double a = Math.PI * 2 * i / sides;
            bore[i] = new V3(xOut - 0.07, y + Math.Cos(a) * ry * 0.68, z + Math.Sin(a) * rz * 0.68);
        }
        Detail(b, Deeper, 20, () => b.Poly(bore, V3.Back));
    }

    /// <summary>Chrome rocker pipes on both sides, ending just ahead of the rear wheel with heat-shield sleeves.</summary>
    private static void SidePipes(Builder b, CarFit f, double k)
    {
        double c = f.Yc;
        double xExit = f.X0 + 0.34 * f.L;
        double xStart = xExit + Clamp(0.26 * f.L, 18, 40);
        if (f.HasWheels && f.WheelAt(0) is { } rear && f.WheelAt(1) is { } front)
        {
            double ex = rear.X + rear.R + 2.1 * k, st = front.X - front.R - 1.8 * k;
            if (st - ex >= 10)
            {
                xExit = ex;
                xStart = Math.Min(st, ex + Clamp(0.30 * f.L, 22, 40));
            }
        }
        xExit = Clamp(xExit, f.X0 + 3, Math.Max(f.X0 + 4, f.X1 - 8));
        xStart = Math.Min(Math.Max(xExit + 6, xStart), Math.Max(xExit + 6, f.X1 - 3));
        double r = 1.55 * k;

        foreach (int s in new[] { -1, 1 })
        {
            V3 At(double t)
            {
                double x = xStart + (xExit - xStart) * t;
                var (w, zSide) = f.SideAt(x);
                double yOff = Math.Min(f.Hw + 5.0, Math.Max(w, f.Hw * 0.80) + 1.2 * k);
                double z = Math.Max(2.3, zSide + 1.5 * k);
                return new V3(x, c + s * yOff, z);
            }

            var path = new List<V3> { At(0), At(0.28), At(0.55), At(0.78), At(1) };
            Detail(b, Chrome, 120, () => b.Tube(path, r, 8));
            foreach (double t in new[] { 0.22, 0.58 })
                Detail(b, Steel, 85, () => b.Tube([At(t), At(t + 0.13)], r * 1.30, 8, false));

            var end = At(1);
            var bore = new V3[10];
            for (int i = 0; i < bore.Length; i++)
            {
                double a = Math.PI * 2 * i / bore.Length;
                bore[i] = new V3(end.X - 0.07, end.Y + Math.Cos(a) * r * 0.66, end.Z + Math.Sin(a) * r * 0.66);
            }
            Detail(b, Deeper, 20, () => b.Poly(bore, V3.Back));
        }
    }
}
