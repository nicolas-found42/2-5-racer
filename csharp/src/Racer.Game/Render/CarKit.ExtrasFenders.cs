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
        double crown = w.R + Math.Max(stance.Drop + .35, Math.Min(w.Gap, 3.5) - .25);
        double bodyW = Math.Min(f.Hw - 0.2, Math.Max(w.Face + 0.4, f.SideAt(cx).W + 0.3));
        // The body drops after assembly. Leave room above the tyre
        // crown and cover the same width and offset used by the rim.
        // Lowering needs radial clearance above the hub. Applying that
        // same increase horizontally leaves a step where the skirt ends.
        double toe = w.R + .55;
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
        double r1Max = crown + band;

        // Ends stop on the lower body edge on each side of the wheel and inside the car's length.
        bool front = axle == 1;
        // The outboard edge of a bumper sweeps up from the measured
        // centreline. End the lip in its shoulder, above the lower splitter.
        double rise = Clamp(w.R * .18, 1.1, 2.5);
        double bottomAhead = front ? f.NoseZ + rise : SkirtSide(f, cx + r1Max).Low;
        double bottomBehind = front ? SkirtSide(f, cx - r1Max).Low : f.TailZ + rise;
        // Invert the same superellipse used in Dir. A circular angle makes
        // squared flares hang below the rocker at both ends.
        double AngleInput(double v) => Math.CopySign(Math.Pow(Math.Min(1, Math.Abs(v)), 1 / p), v);
        double EndAngle(double bottom) => Math.Asin(AngleInput(Clamp((bottom + .45 - cz) / toe, -.55, .5)));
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

        int n = 29;
        var rings = new List<V3[]>();
        var bolts = new List<(double Rho, double Y, double Dx, double Dz)>();
        for (int i = 0; i < n; i++)
        {
            double t = ta + (tb - ta) * i / (n - 1);
            double e = Smooth(Math.Min(t - ta, tb - t) / 0.5);
            var (dx, dz) = Dir(t);
            // The shifted tyre centre is at cz + Drop before the body moves.
            // The linear envelope also contains every point of the shifted circle.
            double r0 = toe + (crown - toe) * Math.Max(0, dz);
            double surface = b.Source == null ? bodyW :
                MeshSide(b.Source, f, cx + (r0 + band) * dx, cz + (r0 + band) * dz, s, bodyW);
            double yIn = Math.Min(root, Math.Max(bodyW - 5, surface - .95));
            double yOut = style == 1 ? yIn + 0.8 + (yTop - yIn - 0.8) * (0.6 + 0.4 * e) : yIn + 0.9 + (yTop - yIn - 0.9) * (0.3 + 0.7 * e);
            // Carry the lip into the rocker as the arch turns down. Sample
            // the outside of the return, beyond the cutout in the wheel well.
            bool sill = front ? dx < 0 : dx > 0;
            double r1 = r0 + band * (sill ? 1 : 0.6 + 0.4 * e);
            double foot = 1 - Smooth((dz + .08) / .49);
            yIn = Math.Min(yIn, root - 2.2 * foot);
            if (sill)
            {
                double join = SkirtSide(f, cx + r1 * dx).Surf + .84;
                yOut += (join - yOut) * foot;
            }
            else if (foot > 0)
            {
                // Broaden the buried return towards the bumper while
                // drawing the end of the visible lip back into its skin.
                double room = dx > 0 ? f.X1 - cx : cx - f.X0;
                r1 += Math.Min(foot * band, Math.Max(0, room - r1));
                double corner = b.Source == null ? bodyW :
                    MeshSide(b.Source, f, cx + r1 * dx, cz + r1 * dz, s, surface);
                double target = Clamp(corner - .2, bodyW - 5, yTop);
                yOut += (target - yOut) * foot;
                yIn = Math.Min(yIn, target - .95);
            }
            yOut = Math.Max(yOut, yIn + .65);
            // Never rise above the body's own top at the flare's inner edge: the flare follows the fender instead of floating.
            if (dz > 0.15)
            {
                double zTop = TopSurf(f, cx + r1 * dx, f.Yc + s * yIn) - 0.35;
                r1 = Math.Max(r0 + 0.8, Math.Min(r1, (zTop - cz) / dz));
            }
            // Feather the outer edge into the measured panel. Retain a deep
            // inboard return for contact behind the visible rounded shoulder.
            double seat = Clamp(surface - .12, yIn, yOut - .50);
            double m = yOut - yIn, bd = r1 - r0;
            (double R, double Y)[] sec = style switch
            {
                1 => [(r0, yIn), (r0, yOut - 0.35), (r0 + 0.35, yOut), (r1, yOut - 0.3), (r1, yIn)],
                2 => [(r0, yIn), (r0, yOut - 0.45), (r0 + 0.45, yOut), (r0 + 0.55 * bd, yOut - 0.12 * m), (r1 - 0.3, yIn + 0.4 * m), (r1, seat), (r1, yIn)],
                3 => [(r0, yIn), (r0, yOut), (r0 + .54 * bd, yOut), (r0 + .79 * bd, yOut - .32), (r1, seat), (r1, yIn)],
                _ => [(r0, yIn), (r0, yOut - 0.6), (r0 + 0.6, yOut), (r0 + 0.45 * bd, yOut - 0.12 * m), (r0 + 0.82 * bd, yIn + 0.42 * m), (r1, seat), (r1, yIn)],
            };
            // Roll the last section level with the sill. A radial cut
            // leaves the outside corner hanging below the blade.
            double level = dz < 0 ? foot : 0;
            rings.Add([.. sec.Select(q => new V3(cx + q.R * dx, f.Yc + s * q.Y,
                cz + (q.R + (r0 - q.R) * level) * dz))]);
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
