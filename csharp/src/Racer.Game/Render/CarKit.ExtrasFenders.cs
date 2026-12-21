using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    /// <summary>Flares on all four wheel arches, wide enough to cover the tyre even when the wheels are pushed out.</summary>
    private static void Fenders(Builder b, CarFit f, int style, Stance stance)
    {
        foreach (int side in new[] { -1, 1 })
        {
            var skirt = b.SidePanels?[side < 0 ? 0 : 1];
            var rear = Arch(b, f, 0, side, style, stance, skirt?[0]);
            var front = Arch(b, f, 1, side, style, stance, skirt?[^1]);
            void Draw(List<V3[]> rings)
            {
                void Sweep() => b.Loft(rings, shadow: false, smooth: true);
                if (style == 1) Detail(b, 0x2a2e36, 55, Sweep);
                else Painted(b, 110, Sweep);
            }
            if (skirt == null)
            {
                Draw(rear);
                Draw(front);
                continue;
            }

            // One uninterrupted surface from the rear bumper to the nose.
            // Keep the shared rings only once, with no internal cap faces.
            rear.Reverse();
            front.Reverse();
            rear.RemoveAt(rear.Count - 1);
            front.RemoveAt(0);
            foreach (var ring in skirt)
                rear.Add(FitSection(ring, front[0].Length));
            rear.AddRange(front);
            Draw(rear);
        }
    }

    // Seven-point lips split the lower bevel without changing its shape.
    private static V3[] FitSection(V3[] ring, int count) => count == 6 ? ring :
        [ring[0], ring[1], V3.Lerp(ring[1], ring[2], .5), ring[2], ring[3], ring[4], ring[5]];

    /// <summary>One flare lofted around the arch lip, in the plane of the wheel; (rho, y) sections are radius from the hub and distance from the centre line.</summary>
    private static List<V3[]> Arch(Builder b, CarFit f, int axle, int s, int style, Stance stance, V3[]? end)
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

        const int turn = 5;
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
            double seat = Clamp(surface - .2, yIn + .1, yOut - .50);
            double m = yOut - yIn, bd = r1 - r0;
            (double R, double Y)[] sec = style switch
            {
                1 => [(r0, yIn), (r0, yOut - 0.35), (r0 + 0.35, yOut), (r1, yOut - 0.3), (r1, yIn)],
                2 => [(r0, yIn), (r0, yOut - 0.45), (r0 + Math.Min(.45, .35 * bd), yOut), (r0 + 0.55 * bd, yOut - 0.12 * m), (r1 - Math.Min(.3, .25 * bd), seat + .15 * (yOut - seat)), (r1, seat), (r1, yIn)],
                3 => [(r0, yIn), (r0, yOut), (r0 + .36 * bd, yOut), (r0 + .69 * bd, .64 * yOut + .36 * seat), (r1, seat), (r1, yIn)],
                _ => [(r0, yIn), (r0, yOut - 0.6), (r0 + Math.Min(.6, .3 * bd), yOut), (r0 + 0.45 * bd, yOut - 0.12 * m), (r0 + 0.82 * bd, seat + .15 * (yOut - seat)), (r1, seat), (r1, yIn)],
            };
            // Roll the last section level with the sill. A radial cut
            // leaves the outside corner hanging below the blade.
            double level = dz < 0 ? foot : 0;
            rings.Add([.. sec.Select(q => new V3(cx + q.R * dx, f.Yc + s * q.Y,
                cz + (q.R + (r0 - q.R) * level) * dz))]);
            if (i == n / 3 || i == 2 * n / 3)
                rings[^1][^1] = Seat(b, rings[^1][^1]);
            if ((style == 5 || style == 2) && i % 3 == 0 && i > 0 && i < n - 1 &&
                (end == null || (front ? n - 1 - i : i) >= turn))
            {
                // Seat each fastener on the actual sloped face of the lip.
                double rb = r0 + .72 * bd;
                double u = (rb - sec[3].R) / (sec[4].R - sec[3].R);
                bolts.Add((rb, sec[3].Y + (sec[4].Y - sec[3].Y) * u, dx, dz));
            }
        }
        // On cars with enough overhang, let the outside of the flare
        // roll into the bumper skin rather than terminate in a vertical cut.
        double roomAtEnd = (front ? f.X1 - cx : cx - f.X0) - toe;
        if (style > 1 && roomAtEnd >= 8 && b.Source != null && !Utility(f))
        {
            double x = cx + (front ? 1 : -1) * (toe + Math.Min(7, roomAtEnd * .44));
            double low = front ? f.NoseZ : f.TailZ;
            double side = MeshSide(b.Source, f, x, low + 1.7, s, 0);
            if (side > .74 * f.Hw && low < cz + .26 * w.R)
            {
                var cheek = SideRing(f.Yc, s, side, -2.5, -.65, -.1, low + .28, low + 2.6);
                for (int i = 0; i < cheek.Length; i++) cheek[i] = cheek[i] with { X = x };
                Bend(cheek, !front, 3);
            }
        }
        if (end != null) Bend(end, front, turn, Math.Min(2.7, band));

        void Bend(V3[] target, bool reverse, int steps, double overlap = 0)
        {
            // Bend the last few sections through a quarter turn. The
            // wheel-facing edge feeds the bottom of the skirt, and the
            // inboard return feeds the top.
            int Index(int step) => reverse ? n - 1 - step : step;
            var start = rings[Index(steps)];
            var finish = FitSection(target, start.Length);
            for (int i = 0; i < steps; i++)
            {
                var ring = rings[Index(i)];
                double t = i / (double)steps;
                for (int j = 0; j < ring.Length; j++)
                {
                    var a = finish[j];
                    var lip = start[j];
                    // The stock wheel opening can flare out at the base.
                    // Fan the shoulder into the sill behind the lip, leaving
                    // the tyre-facing edge on its original clearance curve.
                    double spread = overlap * Smooth((j - (ring.Length - 5)) / 3.0);
                    var corner = new V3(lip.X + (front ? -spread : spread), a.Y, a.Z);
                    ring[j] = V3.Lerp(V3.Lerp(a, corner, t), V3.Lerp(corner, lip, t), t);
                }
            }
        }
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
        return rings;
    }
}
