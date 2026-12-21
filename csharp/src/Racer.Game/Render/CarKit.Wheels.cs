using Racer.Core;

namespace Racer.Game.Render;

/// <summary>How far the body drops and the wheels move out, and which copied vertices belong to the wheels.</summary>
public readonly record struct Stance(double Drop, double Push, double Camber = 0, double Width = 0)
{
    public static double CamberAngle(int style) => style switch { 1 => .06, 2 => .12, 3 => .18, 4 => .26, _ => 0 };
    public static double WidthExtra(int style) => style switch { 1 => .55, 2 => 1.0, 3 => 1.45, 4 => 1.9, _ => 0 };

    public static Stance For(CarFit fit, CarLook look)
    {
        if (!fit.HasWheels || fit.IsBike) return default;
        int h = look["height"], o = look["offset"];
        int camber = Mods.ById.TryGetValue("camber", out var cc) ? look[cc] : 0;
        int width = Mods.ById.TryGetValue("width", out var wc) ? look[wc] : 0;
        // Slammed uses all the room under the body (at most 5 voxels, 14 cm); the other drops are even steps toward it.
        double drop = Math.Min(2.4, Math.Max(0, fit.Clearance - 0.8)) * h / 4;
        if (look.Build is { } build)
            drop = Math.Clamp(drop + Math.Clamp(128 - build.Tune[2] / 1000.0, -45, 45) / 28, -1.61, Math.Min(2.4, Math.Max(0, fit.Clearance - .8)));
        double face = Math.Max(fit.WheelAt(0)!.Value.Face, fit.WheelAt(1)!.Value.Face);
        double push = o > 0 ? Math.Clamp(Math.Min(o * 0.9, fit.Hw + 3 - face), 0, 3) : 0;
        return new(drop, push, CamberAngle(camber), WidthExtra(width));
    }

    /// <summary>True for a point of the stock tyre or rim: inside the tyre circle and outboard of the tyre's inner face.</summary>
    public static bool IsWheel(CarFit fit, double x, double y, double z)
    {
        for (int axle = 0; axle < 2; axle++)
        {
            var w = fit.WheelAt(axle)!.Value;
            double dx = x - w.X, dz = z - w.Z;
            double ay = Math.Abs(y - w.CenterY), rr = w.R - 0.75;
            if (dx * dx + dz * dz <= rr * rr && ay > w.Inner - 1.5 && ay <= w.Face + 0.6) return true;
        }
        return false;
    }

    /// <summary>Lowers the body and pushes out, tilts and widens the wheels on the copied stock vertices.</summary>
    public void Move(CarFit fit, float[] v, int length, BuildSheet? sheet = null)
    {
        if (!fit.HasWheels || (Drop == 0 && Push == 0 && Camber == 0 && Width == 0 && sheet == null)) return;
        double rear = CarKit.AxleOffset(sheet, 0, fit.WheelAt(0)!.Value), front = CarKit.AxleOffset(sheet, 1, fit.WheelAt(1)!.Value);
        double cos = Math.Cos(Camber), sin = Math.Sin(Camber);
        for (int i = 0; i < length; i += 13)
        {
            double x = v[i], y = v[i + 1], z = v[i + 2];
            bool wheel = false, arch = false;
            for (int axle = 0; axle < 2 && !wheel && !arch; axle++)
            {
                var w = fit.WheelAt(axle)!.Value;
                double dx = x - w.X, dz = z - w.Z, ay = Math.Abs(y - w.CenterY);
                if (ay <= w.Inner - 1.5 || ay > w.Face + 0.6) continue;
                double r2 = dx * dx + dz * dz;
                if (r2 > (w.R + 0.12) * (w.R + 0.12)) continue;
                double inner = w.R - 0.75;
                if (r2 > inner * inner) { arch = true; continue; }
                wheel = true;
                double side = y >= w.CenterY ? 1 : -1;
                double lo = side * (y - w.CenterY) - w.Face, lz = z - w.Z;
                double outward = w.Face + (axle == 0 ? rear : front) + Push + Width + lo * cos - lz * sin;
                v[i + 1] = (float)(w.CenterY + side * outward);
                v[i + 2] = (float)Math.Max(0.3, w.Z + lz * cos + lo * sin);
            }
            // Arch-lip vertices stay at their height and are never pushed or tilted with the wheel, so the fender
            // lip keeps wrapping the tyre without spawning stray body horns or torn panels.
            if (!wheel && !arch) v[i + 2] = (float)Math.Max(0.3, z - Drop);
        }
    }
}

public static partial class CarKit
{
    private const int Segments = 28;

    internal static double AxleOffset(BuildSheet? sheet, int axle, Wheel w)
    {
        if (sheet == null) return 0;
        string prefix = axle == 0 ? "r" : "f";
        var rim = sheet.At(prefix + "w");
        int width = Math.Max(rim?.Width ?? 0, sheet.At(prefix + "t")?.Width ?? 0);
        return width == 0 ? 0 : (width * 1.27 - (rim?.Offset ?? 0)) / 28 - (w.Face - w.Inner) / 2;
    }

    /// <summary>Aftermarket wheels, tyre sidewalls, brakes and wheel details on all four corners. Empty for stock.</summary>
    public static Builder BuildWheels(CarFit fit, CarLook look, int body, Stance stance)
    {
        var b = new Builder { Gloss = 60 };
        if (!fit.HasWheels || fit.IsBike) return b;
        int family = Pick(look, "rims"), tyres = Pick(look, "tyres");
        int rearFamily = Pick(look, "rearrims"), rearSize = Pick(look, "rearsize");
        int size = Pick(look, "rimsize"), rimFinish = Pick(look, "rimcolor");
        int lip = Pick(look, "rimlip"), caps = Pick(look, "caps"), rotors = Pick(look, "rotors");
        int camber = Pick(look, "camber"), widthStyle = Pick(look, "width"), spinners = Pick(look, "spinners");
        int frontFamily = family;
        int rearRimFamily = rearFamily > 0 ? rearFamily : frontFamily;
        if (look.Build == null && frontFamily == 0 && rearRimFamily == 0 && tyres == 0) return b;

        int rimRgb = Swatch(Mods.Get("rimcolor"), rimFinish, body);
        int caliper = Mods.Get("calipers").Options[Pick(look, "calipers")].Rgb;
        bool chrome = rimFinish == 1;
        var trim = new WheelTrim(lip, caps, rotors, spinners, body, chrome);
        double camberAngle = stance.Camber != 0 ? stance.Camber : Stance.CamberAngle(camber);
        double extraWidth = stance.Width != 0 ? stance.Width : Stance.WidthExtra(widthStyle);

        for (int axle = 0; axle < 2; axle++)
        {
            var w = fit.WheelAt(axle)!.Value;
            int fam = axle == 0 ? rearRimFamily : frontFamily;
            string prefix = axle == 0 ? "r" : "f";
            var assembly = look.Build?.At(prefix + "w");
            if (look.Build != null && assembly == null) continue;
            var brake = look.Build?.At(prefix + "b");
            if ((assembly is { Diameter: > 0 } || brake is { Color: > 0 }) && fam == 0) fam = 1;
            int rubber = look.Build?.At(prefix + "t") is { Diameter: > 0 } && tyres == 0 ? 1 : tyres;
            if (look.Build != null && look.Build.At(prefix + "t") == null) rubber = 0;
            if (fam == 0 && rubber == 0) continue;
            int axleSize = Math.Clamp(axle == 0 && rearSize > 0 ? rearSize : size, 0, 4);
            // Aftermarket rims start at the stock size (kept between 55 and 72 % of the tyre so there is sidewall to
            // spare) and each plus size takes an even share of what is left up to a 90 % low-profile tyre.
            double rim0 = Math.Clamp(w.Rim, w.R * 0.55, w.R * 0.72);
            double rim = fam > 0 ? rim0 + (w.R * 0.81 - rim0) * axleSize / 4 : w.Rim;
            double offset = AxleOffset(look.Build, axle, w);
            if (assembly is { Diameter: > 0 })
            {
                rim = assembly.Diameter * .0254 * 18;

            }
            double cover = Math.Clamp(Math.Max(w.Rim * 1.05, rim), rim, w.R * 0.995);
            foreach (int side in new[] { -1, 1 })
            {
                var c = new V3(w.X, w.CenterY + side * (w.Face + stance.Push + offset + extraWidth), w.Z);
                var wheel = new Corner(b, c, side, camberAngle);
                if (rubber > 0) Sidewall(wheel, rubber, rim, w.R);
                if (fam > 0) Rim(wheel, fam, rim, cover, rimRgb, brake is { Color: > 0 } ? brake.Color : caliper, chrome, trim, extraWidth);
            }
        }
        if (b.Vertices.Count > 0) b.Constrain(fit);
        return b;
    }

    /// <summary>Drawing helpers on one wheel face: polar coordinates in the wheel plane, depth outward from the tyre face.</summary>
    private readonly struct Corner
    {
        public readonly Builder B;
        private readonly V3 _centre;
        private readonly int _side;
        private readonly double _cos, _sin;

        public Corner(Builder b, V3 centre, int side, double camber = 0)
        {
            B = b; _centre = centre; _side = side; _cos = Math.Cos(camber); _sin = Math.Sin(camber);
        }

        public V3 Out => new(0, _side * _cos, _sin);

        private V3 Vec(double lx, double depth, double lz) =>
            new(lx, _side * (depth * _cos - lz * _sin), lz * _cos + depth * _sin);

        public V3 Local(double lx, double depth, double lz) => _centre + Vec(lx, depth, lz);
        public V3 At(double angle, double radius, double depth) =>
            Local(Math.Cos(angle) * radius, depth, Math.Sin(angle) * radius);

        /// <summary>A flat ring sector facing out, split into short quads so it stays convex.</summary>
        public void Sector(double r0, double r1, double a0, double a1, double depth, int rgb, int gloss = 60)
        {
            int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(a1 - a0) / (Math.PI * 2 / Segments)));
            for (int i = 0; i < n; i++)
            {
                double s = a0 + (a1 - a0) * i / n, e = a0 + (a1 - a0) * (i + 1) / n;
                if (r0 <= 0.01)
                {
                    var (bb, p0, p1, p2, o) = (B, At(0, 0, depth), At(s, r1, depth), At(e, r1, depth), Out);
                    bb.With(rgb, gloss, () => bb.Tri(p0, p1, p2, o));
                }
                else B.Quad(At(s, r0, depth), At(s, r1, depth), At(e, r1, depth), At(e, r0, depth), Out, rgb, gloss);
            }
        }

        public void Disc(double r, double depth, int rgb, int gloss = 60) => Sector(0, r, 0, Math.PI * 2, depth, rgb, gloss);
        public void Ring(double r0, double r1, double depth, int rgb, int gloss = 60) => Sector(r0, r1, 0, Math.PI * 2, depth, rgb, gloss);

        /// <summary>The rim barrel: a short cylinder from depth d0 to d1 so the lip shows thickness at an angle.</summary>
        public void Barrel(double r, double d0, double d1, int rgb, int gloss)
        {
            for (int i = 0; i < Segments; i++)
            {
                double s = Math.PI * 2 * i / Segments, e = Math.PI * 2 * (i + 1) / Segments, m = (s + e) / 2;
                var hint = new V3(Math.Cos(m), _side * (-Math.Sin(m) * _sin), Math.Sin(m) * _cos);
                B.Quad(At(s, r, d0), At(e, r, d0), At(e, r, d1), At(s, r, d1), hint, rgb, gloss);
            }
        }

        /// <summary>A spoke from radius r0 to r1 centred on angle a, with angular half-widths w0 and w1, twisted by twist radians at the tip.</summary>
        public void Spoke(double a, double r0, double r1, double w0, double w1, double depth, int rgb, int gloss, double twist = 0, int steps = 1, bool bevel = true)
        {
            for (int i = 0; i < steps; i++)
            {
                double t0 = (double)i / steps, t1 = (double)(i + 1) / steps;
                double ra = r0 + (r1 - r0) * t0, rb = r0 + (r1 - r0) * t1;
                double ca = a + twist * t0, cb = a + twist * t1;
                double wa = (w0 + (w1 - w0) * t0) / Math.Max(0.3, ra) * r0, wb = (w0 + (w1 - w0) * t1) / Math.Max(0.3, rb) * r0;
                // Keep grooves, badges and spinner graphics flat. The load-bearing
                // spokes get a recessed centre and two chamfered edges.
                if (!bevel)
                {
                    B.Quad(At(ca - wa, ra, depth), At(cb - wb, rb, depth), At(cb + wb, rb, depth), At(ca + wa, ra, depth), Out, rgb, gloss);
                    continue;
                }
                double da = depth - .09 * (1 - t0), db = depth - .09 * (1 - t1);
                var rootLeft = At(ca - wa * .68, ra, da);
                var tipLeft = At(cb - wb * .68, rb, db);
                var tipRight = At(cb + wb * .68, rb, db);
                var rootRight = At(ca + wa * .68, ra, da);
                B.Quad(rootLeft, tipLeft, tipRight, rootRight, Out, rgb, gloss);
                B.Quad(At(ca - wa, ra, da - .09), At(cb - wb, rb, db - .09), tipLeft, rootLeft, Out, Shade(rgb, .55), gloss);
                B.Quad(rootRight, tipRight, At(cb + wb, rb, db - .09), At(ca + wa, ra, da - .09), Out, Shade(rgb, 1.22), gloss);
            }
        }

        /// <summary>A round hole: a small dark disc on a solid face.</summary>
        public void Hole(double a, double radius, double size, double depth, int rgb, int sides = 10)
        {
            var pts = new V3[sides];
            double cx = Math.Cos(a) * radius, cz = Math.Sin(a) * radius;
            for (int i = 0; i < pts.Length; i++)
            {
                double t = Math.PI * 2 * i / pts.Length;
                pts[i] = Local(cx + Math.Cos(t) * size, depth, cz + Math.Sin(t) * size);
            }
            var (bb, o) = (B, Out);
            bb.With(rgb, 20, () => bb.Poly(pts, o));
        }
    }

    private static void Sidewall(Corner w, int style, double rim, double tyre)
    {
        // Reach right out to the tyre shoulder and keep a usable band even on low-profile plus-size rims and
        // restored cars whose original rims were already large, so lettering is never buried under the rim face.
        double outer = tyre * 0.995, inner = Math.Min(rim, outer - 0.10), wall = outer - inner, d = 0.12;
        if (wall <= 0.06) return;
        double band0 = inner + wall * 0.15, band1 = inner + wall * 0.82;
        switch (style)
        {
            case 1:
            case 5: // raised letters: subtle blocks around the middle of the sidewall
                int ink = style == 1 ? 0x9fa19d : 0x8e8162;
                for (int i = 0; i < 2; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        double a = (i == 0 ? Math.PI * 0.72 : Math.PI * 1.72) + (k - 1) * 0.115;
                        w.Sector(band0, band1, a - 0.026, a + 0.026, d, ink, 20);
                    }
                break;
            case 2: w.Ring(inner + wall * 0.18, inner + wall * 0.56, d, 0xb5b3ac, 20); break;
            case 3: w.Ring(inner + wall * 0.34, inner + wall * 0.56, d, 0x932226, 20); break;
            case 4: w.Ring(inner + wall * 0.34, inner + wall * 0.56, d, 0x1d407c, 20); break;
        }
    }

    private static void Rim(Corner w, int family, double r, double cover, int rgb, int caliper, bool chrome, WheelTrim trim, double width)
    {
        int gloss = chrome ? 160 : 70, dark = 0x15171b, shade = Shade(rgb, 0.78);
        var (lip, lipGloss, lipInner) = LipLook(trim, rgb);
        double face = 0.42, spoke = 0.36;
        // Hide the stock rim, then the brake, then the face. A dark bowl behind the spokes keeps the
        // negative space reading clearly from a distance so the wheel never flattens into a grey disc.
        w.Disc(cover, 0.06, dark, 10);
        Rotor(w, r, trim.Rotor);
        w.Ring(r * .69, r * .89, .10, 0x0e1014, 10);
        if (caliper >= 0) w.Sector(r * 0.50, r * 0.72, Math.PI * 0.56, Math.PI * 0.82, 0.16, caliper, 55);
        w.Barrel(r, 0.06 - width * 0.9, face, Shade(rgb, 0.42), gloss / 2);
        double hub = r * 0.24;
        int bright = chrome ? Shade(rgb, 1.18) : Shade(rgb, 1.12);
        switch (family)
        {
            case 1: Spokes(w, 5, r, 0.26, 0.15, 0, spoke, bright, gloss); break;
            case 2: Spokes(w, 6, r, 0.20, 0.14, 0, spoke, bright, gloss); break;
            case 3: Spokes(w, 10, r, 0.11, 0.10, 0, spoke, bright, gloss); break;
            case 4:
                for (int i = 0; i < 5; i++) { double a = Math.PI * 2 * i / 5; w.Spoke(a - 0.12, hub, r * 0.9, 0.055 * r, 0.042 * r, spoke, bright, gloss); w.Spoke(a + 0.12, hub, r * 0.9, 0.055 * r, 0.042 * r, spoke, bright, gloss); }
                break;
            case 5:
                for (int i = 0; i < 5; i++)
                {
                    double a = Math.PI * 2 * i / 5;
                    w.Spoke(a, hub, r * 0.55, 0.075 * r, 0.055 * r, spoke, bright, gloss);
                    w.Spoke(a - 0.08, r * 0.55, r * 0.9, 0.055 * r, 0.042 * r, spoke, bright, gloss, -0.22);
                    w.Spoke(a + 0.08, r * 0.55, r * 0.9, 0.055 * r, 0.042 * r, spoke, bright, gloss, 0.22);
                }
                break;
            case 6:
                for (int i = 0; i < 12; i++) { double a = Math.PI * 2 * i / 12; w.Spoke(a, hub, r * 0.9, 0.036 * r, 0.03 * r, spoke, bright, gloss, 0.5, 3); w.Spoke(a, hub, r * 0.9, 0.036 * r, 0.03 * r, spoke + 0.02, Shade(bright, 0.82), gloss, -0.5, 3); }
                break;
            case 7: Spokes(w, 12, r, 0.13, 0.13, 0, spoke, bright, gloss); break;
            case 8:
                // Turbofan: dark recessed bowl with a thin bright rim and nine swept turbine vanes.
                w.Ring(r * 0.80, r * 0.92, face - 0.06, Shade(rgb, 0.82), gloss);
                Spokes(w, 9, r, 0.17, 0.10, 0.55, spoke, bright, gloss, 2);
                w.Ring(r * 0.20, r * 0.30, spoke + 0.04, bright, gloss);
                break;
            case 9:
                // Dish: deep dark bowl with five tapered spokes and a stepped rim edge.
                w.Ring(r * 0.84, r * 0.94, face - 0.04, Shade(rgb, 0.92), gloss);
                Spokes(w, 5, r * 0.94, 0.30, 0.18, 0, spoke, bright, gloss);
                w.Ring(r * 0.24, r * 0.36, spoke + 0.02, bright, gloss);
                break;
            case 10:
                // Deep dish: bright outer lip, recessed barrel and five broad spokes.
                w.Ring(r * 0.68, r * 0.88, spoke - 0.08, Shade(rgb, 0.42), gloss / 2);
                Spokes(w, 5, r * 0.84, 0.085 * 5 / 2.4, 0.06 * 5 / 2.4, 0, spoke - 0.02, bright, gloss);
                break;
            case 11:
                // Monoblock: six sculpted spokes over a dark recessed bowl.
                w.Ring(r * 0.80, r * 0.93, face - 0.05, Shade(rgb, 0.88), gloss);
                Spokes(w, 6, r * 0.92, 0.30, 0.17, 0, spoke, bright, gloss);
                break;
            case 12: Spokes(w, 8, r, 0.13, 0.10, 0.55, spoke, bright, gloss, 4); break;
            case 13:
                w.Disc(r * 0.88, spoke - 0.05, Shade(rgb, 0.72), 35);
                w.Ring(r * 0.82, r * 0.94, face - 0.03, Shade(rgb, 0.9), gloss);
                for (int i = 0; i < 8; i++) w.Sector(r * 0.54, r * 0.72, Math.PI * 2 * i / 8 - 0.17, Math.PI * 2 * i / 8 + 0.17, spoke + 0.01, Shade(rgb, 0.25), 10);
                w.Disc(r * 0.32, spoke + 0.03, Shade(rgb, 1.14), 100);
                w.Ring(r * 0.30, r * 0.40, spoke + 0.05, 0x9aa3ae, 110);
                break;
            case 14:
                w.Ring(r * 0.84, r * 0.94, face - 0.04, Shade(rgb, 0.88), gloss);
                for (int i = 0; i < 18; i++) { double a = Math.PI * 2 * i / 18; w.Spoke(a, hub * 0.7, r * 0.88, 0.028 * r, 0.022 * r, spoke, bright, gloss, i % 2 == 0 ? 0.35 : -0.35, 2); }
                w.Disc(hub * 0.9, spoke + 0.05, Shade(bright, 1.05), 130);
                break;
            case 15:
                // Rally: eight-spoke competition wheel over a dark bowl with a polished outer ring.
                w.Ring(r * 0.84, r * 0.95, face - 0.04, Shade(rgb, 0.88), gloss);
                Spokes(w, 8, r, 0.22, 0.14, 0, spoke, bright, gloss);
                w.Ring(r * 0.22, r * 0.32, spoke + 0.03, bright, gloss);
                break;
            case 16: Spokes(w, 3, r, 0.32, 0.19, 0, spoke, bright, gloss); break;
        }
        // Lip and centre cap over everything; the lip widens when a custom finish is chosen so it reads clearly.
        // A rolled lip catches the overhead light along its inner bevel.
        w.Ring(r * lipInner, r * .965, face, lip, lipGloss);
        w.Ring(r * .965, r, face + .015, Shade(lip, 1.28), lipGloss);
        for (int i = 0; i < Segments; i++)
        {
            double a = Math.Tau * i / Segments, b = Math.Tau * (i + 1) / Segments;
            w.B.Quad(w.At(a, r * .86, .23), w.At(a, r * lipInner, face),
                w.At(b, r * lipInner, face), w.At(b, r * .86, .23), w.Out, Shade(lip, .72), lipGloss);
        }
        CenterCap(w, r, hub, spoke, shade, rgb, gloss, trim);
        Spinner(w, r, hub, spoke, rgb, trim);
    }

    private static void Spokes(Corner w, int n, double r, double rootWidth, double tipWidth, double twist, double depth, int rgb, int gloss, int steps = 1)
    {
        double hub = r * 0.24;
        for (int i = 0; i < n; i++)
            w.Spoke(Math.PI * 2 * i / n + Math.PI / 2, hub, r * 0.9, rootWidth * 12 / n, tipWidth * 12 / n, depth, rgb, gloss, twist, steps);
    }
}
