using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    /// <summary>Tail and side exhaust tips built from the measured tail contour and body-side stations.</summary>
    private static void ExhaustKit(Builder b, CarFit f, int style)
    {
        double c = f.Yc, k = Clamp(Scale(f), 0.86, 1.16);
        double half = Math.Min(TailW(f), f.Hw * 0.92);
        // Exhausts exit at the lower bumper valance so centred tips never collide with the licence plate.
        double zE = Math.Max(2.8, f.Tz + 1.15);
        const int TipMetal = 0x5a6472;

        switch (style)
        {
            case 1:
                for (int s = -1; s <= 1; s += 2)
                    Tip(b, f, c + s * half * 0.44, zE, 1.72 * k, 1.72 * k, 2.35 * k, 10, TipMetal, 78);
                break;
            case 2:
                foreach (int s in new[] { -1, 1 })
                {
                    Tip(b, f, c + s * half * 0.40, zE, 1.48 * k, 1.48 * k, 2.2 * k, 10, TipMetal, 78);
                    Tip(b, f, c + s * (half * 0.40 + 3.36 * k), zE, 1.48 * k, 1.48 * k, 2.2 * k, 10, TipMetal, 78);
                }
                break;
            case 3:
                for (int s = -1; s <= 1; s += 2)
                    Tip(b, f, c + s * half * 0.44, zE, 2.20 * k, 1.04 * k, 2.3 * k, 12, TipMetal, 78);
                break;
            case 4:
                Tip(b, f, c, zE, 2.25 * k, 1.65 * k, 2.5 * k, 14, TipMetal, 78);
                break;
            case 5:
                SidePipes(b, f, k);
                break;
            default:
                Tip(b, f, c + half * 0.46, zE, 2.75 * k, 2.5 * k, 3.15 * k, 16, TipMetal, 80);
                break;
        }
    }

    /// <summary>A polished elliptical tip from inside the tail to xOut, capped with a dark recessed bore face.</summary>
    private static void Tip(Builder b, CarFit f, double y, double z, double ry, double rz, double proud, int sides, int rgb, int gloss)
    {
        double surf = RearSurf(f, y, z);
        double xIn = Math.Min(f.X0 + 0.12 * f.L, surf + 5.5);
        if (xIn < surf + 1.2) xIn = surf + 1.2;
        double xOut = Math.Max(f.X0 - 7.4, surf - proud);
        if (xOut > xIn - 2.2) xOut = xIn - 2.2;

        b.Outlets.Add(new V3(xOut, y, z));
        // A bent inlet joins the back of the silencer to the underbody on
        // open-frame cars where the valance grid spans empty space.
        var inlet = new V3(xIn, y, z);
        var mount = Seat(b, inlet);
        if ((mount - inlet).Length > .5)
            Detail(b, Dark, 35, () => b.Tube([inlet, mount], Math.Min(ry, rz) * .70, 8));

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
        // Dark valance surround seats the tip visually into the bumper skin.
        double sy0 = Math.Max(f.Yc - f.Hw * 0.94, y - ry * 1.16), sy1 = Math.Min(f.Yc + f.Hw * 0.94, y + ry * 1.16);
        double sz0 = Math.Max(1.8, z - rz * 1.20), sz1 = Math.Min(f.H + 1, z + rz * 1.20);
        RearPatch(b, f, sy0, sy1, _ => sz0, _ => sz1, 0.30, 0.90, Deeper, 30, 0, 4);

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

    /// <summary>Compact side-exit pipes hugging the rocker just ahead of the rear wheel.</summary>
    private static void SidePipes(Builder b, CarFit f, double k)
    {
        double c = f.Yc;
        double xExit = f.HasWheels && f.WheelAt(0) is { } rear ? rear.X + rear.R + 1.2 * k : f.X0 + 0.38 * f.L;
        xExit = Clamp(xExit, f.X0 + 8, f.X1 - 14);
        double xStart = Math.Min(xExit + 7.5 * k, f.X1 - 9);
        if (xStart < xExit + 4) xStart = xExit + 4;
        double r = 0.92 * k;
        foreach (int s in new[] { -1, 1 })
        {
            V3 At(double t)
            {
                double x = xStart + (xExit - xStart) * t;
                var (w, zSide) = f.SideAt(x);
                double body = Math.Min(f.Hw - 0.6, Math.Max(w, f.Hw * 0.80));
                double outAmt = t > 0.82 ? (t - 0.82) / 0.18 * 0.30 * k : 0.0;
                return new V3(x, c + s * (body + 0.32 * k + outAmt), Math.Max(2.5, zSide + 0.38));
            }
            var path = new List<V3> { At(0), At(0.3), At(0.6), At(0.86), At(1) };
            Detail(b, 0x3f4854, 65, () => b.Tube(path, r, 8));
            foreach (double t in new[] { 0.18, 0.52, 0.82 })
            {
                var p = At(t);
                var bracket = Seat(b, p - new V3(0, s * 1.2, 0));
                if ((p - bracket).Length > .1)
                    Detail(b, Dark, 40, () => b.Tube([p, bracket], .54 * k, 6));
            }
            Detail(b, 0x6d7784, 70, () => b.Tube([At(0.92), At(1)], r * 1.06, 8, false));
            var end = At(1);
            b.Outlets.Add(end);
            var bore = new V3[10];
            for (int i = 0; i < bore.Length; i++)
            {
                double a = Math.PI * 2 * i / bore.Length;
                bore[i] = new V3(end.X - 0.10, end.Y + Math.Cos(a) * r * 0.66, end.Z + Math.Sin(a) * r * 0.66);
            }
            Detail(b, Deeper, 20, () => b.Poly(bore, V3.Back));
        }
    }
}
