using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    /// <summary>Flares on all four wheel arches, wide enough to cover the tyre even when the wheels are pushed out.</summary>
    private static void Fenders(Builder b, CarFit f, int style, Stance stance)
    {
        for (int axle = 0; axle < 2; axle++)
            foreach (int s in new[] { -1, 1 })
                Arch(b, f, axle, s, style, stance);
    }

    /// <summary>One flare lofted around the arch lip, in the plane of the wheel; (rho, y) sections are radius from the hub and distance from the centre line.</summary>
    private static void Arch(Builder b, CarFit f, int axle, int s, int style, Stance stance)
    {
        var w = f.WheelAt(axle)!.Value;
        double k = Scale(f), cx = w.X, cz = w.Z;
        double r0 = w.R + Math.Max(0.35, Math.Min(w.Gap, 3.5) - 0.25);
        double bodyW = Math.Min(f.Hw - 0.2, Math.Max(w.Face + 0.4, f.SideAt(cx).W + 0.3));
        // The body drops after assembly. Leave room above the tyre
        // crown and cover the same width and offset used by the rim.
        r0 = Math.Max(r0, w.R + stance.Drop + .35);
        double tyreOut = w.Face + stance.Push + stance.Width;
        // Radial band, outward reach from the body, extra cover past the tyre, superellipse power (1 round, lower squarer).
        var (band, reach, cover, p) = style switch
        {
            1 => (Clamp(0.145 * w.R, 1.6, 2.2), 0.95 * k, 0.35, 1.0),
            2 => (Clamp(0.19 * w.R, 1.9, 2.9), 1.55 * k, 0.7, 0.96),
            3 => (Clamp(0.18 * w.R, 1.9, 2.8), 1.7 * k, 0.7, 0.66),
            _ => (Clamp(0.205 * w.R, 2.1, 3.0), 1.95 * k, 0.8, 0.9),
        };
        double root = bodyW - 1.3;
        double yTop = Math.Min(f.Hw + 7.0, Math.Max(bodyW + reach, tyreOut + cover));
        double r1Max = r0 + band;

        // Ends stop on the lower body edge on each side of the wheel and inside the car's length.
        bool front = axle == 1;
        double bottomAhead = front ? f.NoseZ : f.SideAt(cx + r1Max).Z;
        double bottomBehind = front ? f.SideAt(cx - r1Max).Z : f.TailZ;
        // Invert the same superellipse used in Dir. A circular angle makes
        // squared flares hang below the rocker at both ends.
        double AngleInput(double v) => Math.CopySign(Math.Pow(Math.Min(1, Math.Abs(v)), 1 / p), v);
        double EndAngle(double bottom) => Math.Asin(AngleInput(Clamp((bottom + .6 - cz) / r0, -.3, .5)));
        double ta = EndAngle(bottomAhead), tb = Math.PI - EndAngle(bottomBehind);
        double aheadRoom = (f.X1 - 2.0 - cx) / r1Max, behindRoom = (f.X0 + 2.0 - cx) / r1Max;
        if (aheadRoom < 1) ta = Math.Max(ta, Math.Acos(AngleInput(Math.Max(-.2, aheadRoom))));
        if (behindRoom > -1) tb = Math.Min(tb, Math.Acos(AngleInput(Math.Min(.2, behindRoom))));
        if (tb - ta < 1.2) { double m = (ta + tb) * 0.5; ta = m - 0.6; tb = m + 0.6; }

        (double X, double Z) Dir(double t)
        {
            double c = Math.Cos(t), sn = Math.Sin(t);
            return (Math.Sign(c) * Math.Pow(Math.Abs(c), p), Math.Sign(sn) * Math.Pow(Math.Abs(sn), p));
        }

        int n = 19;
        var rings = new List<V3[]>();
        var bolts = new List<(double Rho, double Y, double Dx, double Dz)>();
        for (int i = 0; i < n; i++)
        {
            double t = ta + (tb - ta) * i / (n - 1);
            double e = Smooth(Math.Min(t - ta, tb - t) / 0.5);
            var (dx, dz) = Dir(t);
            double yIn = root;
            if (b.Source != null)
            {
                double surface = MeshSide(b.Source, f, cx + r1Max * dx, cz + r1Max * dz, s);
                yIn = Math.Min(root, Math.Max(bodyW - 5, surface - .95));
            }
            double yOut = style == 1 ? yIn + 0.8 + (yTop - yIn - 0.8) * (0.6 + 0.4 * e) : yIn + 0.9 + (yTop - yIn - 0.9) * (0.3 + 0.7 * e);
            // Carry the lip into the rocker as the arch turns down. Sample
            // the outside of the return, beyond the cutout in the wheel well.
            bool sill = front ? dx < 0 : dx > 0;
            double r1 = r0 + band * (sill ? 1 : 0.6 + 0.4 * e);
            if (dz < .25) yIn = Math.Min(yIn, bodyW - 3.5);
            if (sill && dz < .25)
            {
                yOut = Math.Max(yOut, f.SideAt(cx + r1 * dx).W + .85);
            }
            // Never rise above the body's own top at the flare's inner edge: the flare follows the fender instead of floating.
            if (dz > 0.15)
            {
                double zTop = TopSurf(f, cx + r1 * dx, f.Yc + s * yIn) - 0.35;
                r1 = Math.Max(r0 + 0.8, Math.Min(r1, (zTop - cz) / dz));
            }
            double m = yOut - yIn, bd = r1 - r0;
            (double R, double Y)[] sec = style switch
            {
                1 => [(r0, yIn), (r0, yOut - 0.35), (r0 + 0.35, yOut), (r1, yOut - 0.3), (r1, yIn)],
                2 => [(r0, yIn), (r0, yOut - 0.45), (r0 + 0.45, yOut), (r0 + 0.55 * bd, yOut - 0.12 * m), (r1 - 0.3, yIn + 0.4 * m), (r1, yIn)],
                3 => [(r0, yIn), (r0, yOut), (r1 - 0.45, yOut), (r1, yOut - 0.45), (r1, yIn)],
                _ => [(r0, yIn), (r0, yOut - 0.6), (r0 + 0.6, yOut), (r0 + 0.45 * bd, yOut - 0.12 * m), (r0 + 0.82 * bd, yIn + 0.42 * m), (r1, yIn + 0.1 * m), (r1, yIn)],
            };
            rings.Add([.. sec.Select(q => new V3(cx + q.R * dx, f.Yc + s * q.Y, cz + q.R * dz))]);
            if (i == n / 3 || i == 2 * n / 3)
                rings[^1][^1] = Seat(b, rings[^1][^1]);
            if ((style == 5 || style == 2) && i % 3 == 0 && i > 0 && i < n - 1)
            {
                double rb = r0 + 0.72 * bd, u = (rb - (r0 + 0.55 * bd)) / Math.Max(0.1, (r1 - 0.3) - (r0 + 0.55 * bd));
                bolts.Add((rb, (yOut - 0.12 * m) + ((yIn + 0.4 * m) - (yOut - 0.12 * m)) * Clamp(u, 0, 1), dx, dz));
            }
        }
        if (style == 1) Detail(b, 0x2a2e36, 55, () => b.Loft(rings, true, false));
        else Painted(b, 110, () => b.Loft(rings, true, false));
        for (int i = 0; i + 1 < n; i += 3)
        {
            var pts = rings[i].Concat(rings[Math.Min(n - 1, i + 3)]).ToList();
            b.AddBox(pts.Min(q => q.X), pts.Max(q => q.X), pts.Min(q => q.Y), pts.Max(q => q.Y), Math.Max(0.2, pts.Min(q => q.Z)), pts.Max(q => q.Z));
        }
        foreach (var (rho, y, dx, dz) in bolts)
        {
            var at = new V3(cx + rho * dx, f.Yc + s * (y - 0.35), cz + rho * dz);
            Detail(b, Shade(b.Skin, 0.55), 55, () => b.Tube([at, at + new V3(0, s * 0.62, 0)], 0.36 * Math.Max(0.8, k), 6, false));
        }
    }
}
