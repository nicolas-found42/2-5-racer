using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private const int LensIce = 0xb6cad8, LensYellow = 0xe2b538, LensSmoke = 0x22262c, LensBlack = 0x0c0d10;
    private const int LensRed = 0x9c1822, LensRedHot = 0xe23632, PlateWhite = 0xc9c7ba, PlateBlue = 0x1b3a74;
    private const int PlateGold = 0xba983d, PlateInk = 0x15181d, AlloyBright = 0xa4adb8, AnodisedRed = 0xbe2b2b;

    /// <summary>Exterior trim: grilles, mirrors, plates, bonnet pins, lamp covers, wipers, tow hooks and aerials.</summary>
    private static void Details(Builder b, CarFit fit, CarLook look, int color)
    {
        if (fit.IsBike) return;
        int grille = look["grille"], mirrors = look["mirrors"], plate = look["plate"], frame = look["plateframe"];
        int pins = look["bonnetpins"];
        int wipers = look["wipers"], tow = look["towhook"], aerial = look["aerial"];
        if (look.Build is { } sheet)
        {
            if (sheet.At("plate")==null) plate=frame=0;
            if (sheet.At("hood")==null) pins=0;
            if (sheet.At("front")==null) grille=tow=0;
        }
        if (grille > 0) DetailGrille(b, fit, grille);
        if (mirrors > 0) DetailMirrors(b, fit, mirrors, color);
        if (plate > 0 || frame > 0) DetailPlates(b, fit, plate, frame);
        if (pins > 0) DetailBonnetPins(b, fit, pins);
        if (wipers > 0) DetailWipers(b, fit, wipers);
        if (tow > 0) DetailTowHook(b, fit, tow);
        if (aerial > 0) DetailAerial(b, fit, aerial);
    }

    private static (double Lo, double Hi) Sorted(double a, double b) => a <= b ? (a, b) : (b, a);

    // Mirrors ---------------------------------------------------------------------------------------------------------

    private static void DetailMirrors(Builder b, CarFit f, int style, int color)
    {
        double c = f.Yc, L = Math.Max(1, f.X1 - f.X0), k = Clamp(L / 170.0, 0.86, 1.05);
        double sx0 = Math.Min(f.SkirtX0, f.SkirtX1), sx1 = Math.Max(f.SkirtX0, f.SkirtX1);
        double xM = Clamp(f.Hx - Clamp(0.015 * L, 0.8, 2.4), sx0 + 0.8, Math.Max(sx0 + 0.8, sx1 - 1.2));
        var (sideW, _) = f.SideAt(xM);
        double w = Math.Min(f.Hw * 0.97, Math.Max(f.Hw * 0.84, sideW)) - 0.15;
        double belt = f.Hz;
        for (int s = -1; s <= 1; s += 2)
        {
            // Root the pedestal inside the door skin below the beltline so the mirror never floats off the tumblehome.
            double yBody = c + s * (w - 1.55 * k);
            double yMid = c + s * (w + 0.05 * k);
            bool big = style == 5 && Utility(f);
            double zRoot = Math.Max(2.5, belt + 0.10 * k);
            double zPod = belt + (big ? 2.45 : 1.28) * k;
            double xo = xM + 0.10;
            V3[] Ring(double y, double cx, double cz, double hx, double hz, int sides, double squeeze = 1.0)
            {
                var r = new V3[sides];
                for (int j = 0; j < sides; j++)
                {
                    double a = Math.PI * 2 * j / sides + (sides == 4 ? Math.PI / 4 : 0);
                    r[j] = new V3(cx + Math.Cos(a) * hx * squeeze, y, cz + Math.Sin(a) * hz);
                }
                return r;
            }
            if (style == 4)
            {
                // Wing mirrors: slim carbon blade on a solid pedestal growing out of the door.
                double yOut = c + s * (w + 1.65 * k);
                b.With(Dark, () => b.Box(xM - 0.85 * k, xM + 1.05 * k, Math.Min(yBody, yMid), Math.Max(yBody, yMid), zRoot - 0.55 * k, zRoot + 0.85 * k), 45, 0);
                b.With(Dark, () => b.Box(xM - 0.55 * k, xM + 0.65 * k, Math.Min(yMid, yOut), Math.Max(yMid, yOut), zPod - 0.42 * k, zPod + 0.10 * k), 45, 0);
                var rings = new List<V3[]>
                {
                    Ring(yOut - s * 0.85 * k, xo - 0.15, zPod + 0.10 * k, 1.20 * k, 0.50 * k, 6),
                    Ring(yOut - s * 0.10 * k, xo + 0.05, zPod + 0.28 * k, 1.85 * k, 0.58 * k, 6),
                    Ring(yOut + s * 0.35 * k, xo - 0.05, zPod + 0.22 * k, 1.50 * k, 0.44 * k, 6),
                };
                b.With(Carbon, () => b.Loft(rings), 85, 0);
                b.With(CarbonHi, () => b.Box(xo - 1.55 * k, xo - 1.38 * k, yOut - s * 0.62 * k, yOut + s * 0.10 * k, zPod - 0.05 * k, zPod + 0.44 * k), 75, 0);
                continue;
            }
            if (style == 5)
            {
                // Tow mirrors on utilities, compact GT mirror elsewhere, on a solid arm.
                double hz = (big ? 1.95 : 1.05) * k, hx = (big ? 1.65 : 1.72) * k;
                double yOut = c + s * (w + (big ? 2.0 : 1.95) * k);
                var rings = new List<V3[]>
                {
                    Ring(yBody, xo - 0.15, zRoot, 0.90 * k, 0.55 * k, 4),
                    Ring(yMid, xo, (zRoot + zPod) * 0.5, 1.00 * k, 0.62 * k, 4),
                    Ring(yOut - s * 0.45 * k, xo, zPod, hx, hz, 4),
                    Ring(yOut, xo - 0.08, zPod, hx * 0.82, hz * 0.86, 4),
                };
                b.With(big ? Dark : Carbon, () => b.Loft(rings), big ? 55 : 70, 0);
                b.With(big ? LensSmoke : 0x9aa5b2, () => b.Box(xo - hx * 0.98, xo - hx * 0.74, yOut - s * 0.85 * k, yOut + s * 0.45 * k, zPod - hz * 0.66, zPod + hz * 0.66), big ? 70 : 90, 0);
                continue;
            }
            int sides = style == 2 ? 10 : style == 3 ? 6 : 8;
            double hxP = (style == 1 ? 1.78 : 1.68) * k, hzP = (style == 2 ? 1.18 : 0.88) * k;
            double yOutP = c + s * (w + 1.58 * k);
            var pod = new List<V3[]>
            {
                Ring(yBody, xo - 0.18, zRoot - 0.15 * k, 0.92 * k, 0.58 * k, sides),
                Ring(yMid, xo, zRoot + (zPod - zRoot) * 0.55, 0.98 * k, 0.62 * k, sides),
                Ring(yOutP - s * 0.82 * k, xo + 0.06, zPod, hxP * 0.86, hzP * 0.9, sides),
                Ring(yOutP - s * 0.20 * k, xo + 0.08, zPod, hxP, hzP, sides),
                Ring(yOutP + s * 0.08 * k, xo + 0.02, zPod, hxP * 0.70, hzP * 0.76, sides),
            };
            int rgb = style == 3 ? Carbon : b.Skin;
            b.With(rgb, () => b.Loft(pod), style == 3 ? 85 : 95, 0);
            // Mirror glass faces rearward on the trailing face of the pod.
            int glassRgb = style == 2 ? 0x9aa5b2 : LensSmoke;
            b.With(glassRgb, () => b.Box(xo - hxP * 0.98, xo - hxP * 0.78, yOutP - s * 1.05 * k, yOutP - s * 0.10 * k, zPod - hzP * 0.62, zPod + hzP * 0.62), style == 2 ? 95 : 70, 0);
        }
    }

    private static int Darker(int rgb) => Shade(rgb, 0.62);

    // License plates --------------------------------------------------------------------------------------------------

    private static void DetailPlates(Builder b, CarFit f, int style, int frame)
    {
        double c = f.Yc;
        double pw = Math.Clamp(f.Hw * 0.205, 5.2, 8.0);
        double safeTop = Math.Min(Math.Max(f.Tt, f.Tz + 6.0), f.Tz + 19.0);
        double ph = Math.Min(3.5, 0.50 * Math.Max(4.0, safeTop - f.Tz));
        // Place the plate over the factory plate band (higher on hatchbacks, lower on high-tail wedges).
        double bandLift = Math.Min(6.0, Math.Max(3.1, 0.30 * (f.Tt - f.Tz)));
        double mid = Math.Min(safeTop - ph, Math.Max(f.Tz + 0.4 + ph, TailLow(f) + bandLift));
        double zLo = Math.Max(2.25, mid - ph), zHi = Math.Min(safeTop + 0.3, mid + ph);
        // Dark carrier plate hides the factory plate and any bumper recess behind the new one.
        RearPatch(b, f, c - pw - 0.72, c + pw + 0.72, _ => zLo - 1.45, _ => zHi + 0.55, 0.96, 0.5, PlateInk, 35, 0, 7);
        if (style > 0) PlateStyle(b, f, style, c, pw, zLo, zHi);
        if (frame > 0) PlateFrame(b, f, frame, c, pw, zLo, zHi);
    }

    private static void PlateStyle(Builder b, CarFit f, int style, double c, double pw, double zLo, double zHi)
    {
        double mid = (zLo + zHi) * 0.5, hh = (zHi - zLo) * 0.5;
        const double p0 = 1.04, p1 = 1.10, p2 = 1.16;
        void Bar(double yc, double w, double zc, double h, int rgb, int gloss = 60) =>
            RearPatch(b, f, yc - w, yc + w, _ => zc - h, _ => zc + h, p2, 0.26, rgb, gloss, 0, 2);
        void Glyphs3(double zc, double h, int rgb) { foreach (double off in new[] { -0.40, 0.0, 0.40 }) Bar(c + off * pw, pw * 0.13, zc, h, rgb); }
        switch (style)
        {
            case 1: // Classic: dark rim, pale face, three dark registration blocks, small red tag.
                RearPatch(b, f, c - pw - 0.26, c + pw + 0.26, _ => zLo - 0.22, _ => zHi + 0.20, p0, 0.38, PlateInk, 35, 0, 7);
                RearPatch(b, f, c - pw, c + pw, _ => zLo, _ => zHi, p1, 0.36, PlateWhite, 60, 0, 8);
                Glyphs3(mid, hh * 0.34, PlateInk);
                Bar(c + pw * 0.80, pw * 0.07, zLo + 0.45, 0.20, 0xb23a30);
                break;
            case 2: // Euro: pale face, blue side band with a tiny pale mark, dark registration blocks.
                RearPatch(b, f, c - pw * 1.06, c + pw * 1.06, _ => zLo - 0.22, _ => zHi + 0.20, p0, 0.38, PlateInk, 38, 0, 7);
                RearPatch(b, f, c - pw * 0.98, c + pw * 0.98, _ => zLo, _ => zHi, p1, 0.36, PlateWhite, 65, 0, 7);
                RearPatch(b, f, c - pw * 0.98, c - pw * 0.70, _ => zLo, _ => zHi, p1 + 0.04, 0.30, PlateBlue, 55, 0, 5);
                foreach (double off in new[] { -0.28, 0.12, 0.50 }) Bar(c + off * pw, pw * 0.14, mid, hh * 0.34, PlateInk);
                break;
            case 3: // Slim: compact strip with two blocks.
                double sm = mid - hh * 0.08, sl = hh * 0.70;
                RearPatch(b, f, c - pw * 1.06, c + pw * 1.06, _ => sm - sl - 0.20, _ => sm + sl + 0.18, p0, 0.38, Carbon, 60, 0, 7);
                RearPatch(b, f, c - pw, c + pw, _ => sm - sl, _ => sm + sl, p1, 0.34, PlateWhite, 62, 0, 9);
                Bar(c - pw * 0.30, pw * 0.16, sm, sl * 0.38, PlateInk);
                Bar(c + pw * 0.30, pw * 0.16, sm, sl * 0.38, PlateInk);
                break;
            case 4: // Vanity: gold border, dark field, two gold blocks.
                RearPatch(b, f, c - pw * 1.02, c + pw * 1.02, _ => zLo - 0.22, _ => zHi + 0.20, p0, 0.38, PlateGold, 85, 0, 7);
                RearPatch(b, f, c - pw * 0.88, c + pw * 0.88, _ => zLo + 0.26, _ => zHi - 0.26, p1, 0.34, PlateInk, 45, 0, 7);
                Bar(c - pw * 0.28, pw * 0.15, mid, hh * 0.36, PlateGold, 80);
                Bar(c + pw * 0.28, pw * 0.15, mid, hh * 0.36, PlateGold, 80);
                break;
            default: // Carbon: steel rim, carbon field, slim lighter top band, pale registration blocks.
                RearPatch(b, f, c - pw * 1.08, c + pw * 1.08, _ => zLo - 0.22, _ => zHi + 0.20, p0, 0.38, 0x6c7581, 65, 0, 7);
                RearPatch(b, f, c - pw, c + pw, _ => zLo, _ => zHi, p1, 0.40, Carbon, 75, 0, 7);
                RearPatch(b, f, c - pw * 0.94, c + pw * 0.94, _ => zHi - 0.40, _ => zHi - 0.14, p1 + 0.04, 0.30, CarbonHi, 65, 0, 4);
                Glyphs3(mid - hh * 0.10, hh * 0.30, PlateWhite);
                break;
        }
    }

    private static void PlateFrame(Builder b, CarFit f, int style, double c, double pw, double zLo, double zHi)
    {
        double margin = style switch { 1 => 0.24, 2 => 0.30, 3 => 0.25, 4 => 0.26, _ => 0.34 };
        double ow = pw + margin, lo = zLo - margin, hi = zHi + margin;
        int rgb = style switch { 1 => Dark, 2 => 0x6c7581, 3 => b.Skin, 4 => Carbon, _ => Dark };
        int gloss = style switch { 2 => 70, 3 => 95, 4 => 70, _ => 50 };
        const double proud = 1.00, thick = 0.6;
        int stations = Math.Max(4, (int)Math.Ceiling(ow / 1.6));
        RearPatch(b, f, c - ow, c + ow, _ => lo, _ => hi, proud, thick, rgb, gloss, 0, stations);
        if (style == 2)
            RearPatch(b, f, c - ow + 0.10, c + ow - 0.10, _ => hi - 0.13, _ => hi + 0.05, proud + 0.05, 0.5, 0x9aa3ae, 85, 0, stations);
        else if (style == 4)
            RearPatch(b, f, c - ow + 0.10, c + ow - 0.10, _ => hi - 0.13, _ => hi + 0.05, proud + 0.05, 0.5, CarbonHi, 65, 0, stations);
    }

    /// <summary>Tiny block glyphs on the license plate: each character becomes a handful of raised bars.</summary>
    private static void PlateGlyphs(Builder b, CarFit f, string text, double yCenter, double halfSpan, double zMid, double halfH, double proud, int rgb, int stations)
    {
        int n = text.Length;
        if (n == 0) return;
        double cell = 2 * halfSpan / n;
        for (int i = 0; i < n; i++)
        {
            double yc = yCenter - halfSpan + cell * (i + 0.5);
            var rows = Glyph(text[i]);
            for (int r = 0; r < rows.Length; r++)
            {
                double z1 = zMid + halfH - 2 * halfH * r / rows.Length;
                double z0 = zMid + halfH - 2 * halfH * (r + 1) / rows.Length + 0.06;
                string row = rows[r];
                for (int col = 0; col < row.Length; col++)
                {
                    if (row[col] != '#') continue;
                    double w = cell / row.Length;
                    double y0 = yc - cell * 0.42 + col * w;
                    double y1 = y0 + w * 0.88;
                    if (y1 > yc + cell * 0.42) y1 = yc + cell * 0.42;
                    RearPatch(b, f, y0, y1, _ => z0, _ => z1, proud, 0.75, rgb, 80, 0, stations);
                }
            }
        }
    }

    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['R'] = ["###", "#.#", "###", "#.#", "#.#"],
        ['A'] = [".#.", "#.#", "###", "#.#", "#.#"],
        ['C'] = ["###", "#..", "#..", "#..", "###"],
        ['E'] = ["###", "#..", "##.", "#..", "###"],
        ['G'] = ["###", "#..", "#.#", "#.#", "###"],
        ['T'] = ["###", ".#.", ".#.", ".#.", ".#."],
        ['S'] = ["###", "#..", "###", "..#", "###"],
        ['L'] = ["#..", "#..", "#..", "#..", "###"],
        ['I'] = ["###", ".#.", ".#.", ".#.", "###"],
        ['M'] = ["#.#", "###", "###", "#.#", "#.#"],
        ['V'] = ["#.#", "#.#", "#.#", "#.#", ".#."],
        ['8'] = ["###", "#.#", "###", "#.#", "###"],
        ['4'] = ["#.#", "#.#", "###", "..#", "..#"],
        ['1'] = [".#.", "##.", ".#.", ".#.", "###"],
        ['F'] = ["###", "#..", "##.", "#..", "#.."],
    };

    private static string[] Glyph(char ch) => Glyphs.TryGetValue(char.ToUpperInvariant(ch), out var g) ? g : Glyphs['R'];

    // Bonnet pins -----------------------------------------------------------------------------------------------------

    private static void DetailBonnetPins(Builder dst, CarFit f, int style)
    {
        double c = f.Yc, L = Math.Max(1, f.X1 - f.X0), k = Clamp(L / 170.0, 0.62, 1.05);
        double xFront = Math.Max(f.Hx + 3.0, f.X1 - Clamp(0.105 * L, 5.0, 13.0));
        double xRear = Math.Max(f.Hx + Clamp(0.10 * L, 3.0, 7.0), xFront - Clamp(0.20 * L, 7.0, 18.0));
        if (xRear > xFront - 4.0) xRear = Math.Max(f.Hx + 1.8, xFront - 4.0);
        double yOff = Math.Min(f.Hw * 0.34, Math.Max(3.2, f.Hw - 6.5));
        foreach (double x in new[] { xFront, xRear })
            foreach (int s in new[] { -1, 1 })
            {
                double y = c + s * yOff;
                double z = f.TopAt(x, y) + 0.22;
                void Disc(double r, double lo, double hi, int rgb, int gloss, int sides = 10) =>
                    dst.With(rgb, () => dst.Tube([new V3(x, y, z + lo), new V3(x, y, z + hi)], r * k, sides), gloss, 0);
                // Every style uses a compact dark seat plate so the hardware reads as flush latch hardware.
                Disc(1.50, -0.44, 0.10, Dark, 40);
                switch (style)
                {
                    case 1: // Alloy pins: alloy disc with a bright centre pin.
                        Disc(1.20, 0.10, 0.34, 0x46505d, 80);
                        Disc(0.48, 0.34, 0.50, 0x8d96a2, 110, 8);
                        break;
                    case 2: // Carbon pins: carbon cap and slim chrome button.
                        Disc(1.46, 0.10, 0.38, Carbon, 90);
                        Disc(0.46, 0.34, 0.50, 0x8d96a2, 105, 8);
                        break;
                    case 3: // Flush locks: chrome ring around a recessed dark slot.
                        Disc(1.34, 0.10, 0.32, 0x505a67, 85);
                        Disc(1.06, 0.28, 0.44, 0x9aa3ae, 105);
                        Disc(0.52, 0.38, 0.52, Dark, 45);
                        Disc(0.24, 0.48, 0.58, 0x9aa3ae, 100, 6);
                        break;
                    case 4: // Red anodised: alloy flange with a muted red centre.
                        Disc(1.28, 0.10, 0.28, 0x5e6774, 85);
                        Disc(0.62, 0.24, 0.40, 0x692121, 85, 8);
                        Disc(0.34, 0.40, 0.54, Chrome, 110, 6);
                        break;
                    default: // Quick-release: low carbon diamond plate with a chrome lever.
                    {
                        var dia = new[]
                        {
                            new V3(x + 2.5 * k, y, z + 0.24), new V3(x, y - 1.75 * k, z + 0.24),
                            new V3(x - 2.5 * k, y, z + 0.24), new V3(x, y + 1.75 * k, z + 0.24),
                        };
                        dst.With(Carbon, () => dst.Slab(dia, new V3(0, 0, 0.34 * k), V3.Up, false), 85, 0);
                        dst.With(Chrome, () => dst.Tube([new V3(x - 1.55 * k, y, z + 0.44), new V3(x + 1.55 * k, y, z + 0.44)], 0.26 * k, 5), 110, 0);
                        dst.With(0x8a2c2c, () => dst.Tube([new V3(x + 0.6 * k, y, z + 0.44), new V3(x + 0.6 * k, y, z + 0.68)], 0.36 * k, 6), 90, 0);
                        break;
                    }
                }
            }
    }

    // Wipers ----------------------------------------------------------------------------------------------------------

    private static void DetailWipers(Builder dst, CarFit f, int style)
    {
        double c = f.Yc, L = Math.Max(1, f.X1 - f.X0), hw = f.Hw, k = Clamp(L / 170.0, 0.62, 1.05);
        // Pivot near the cowl at the base of the windscreen; blades rest just ahead of the cowl
        // where the measured top grid is free of windscreen blending.
        double hoodLen = Math.Max(2.0, f.X1 - f.Hx);
        double xBlade = Math.Min(f.X1 - 1.6, f.Hx + Clamp(0.12 * hoodLen, 1.6, 8.0));
        double xPivot = Math.Max(f.X0 + 1.2, xBlade - 1.5);
        xBlade = Math.Min(f.X1 - 1.6, f.Hx + Clamp(0.06 * hoodLen, 1.8, 4.5));
        xPivot = Math.Max(f.X0 + 1.2, xBlade - 1.2);
        var cowl = dst.Cowl;
        double Surface(double x, double y)
        {
            if (cowl is { Length: > 2 })
            {
                double u = Math.Clamp((y - c) / Math.Max(1, hw), -0.68, 0.68);
                double t = (u + 0.68) / 1.36 * (cowl.Length - 1);
                int k = Math.Clamp((int)t, 0, cowl.Length - 2);
                double frac = t - k;
                return cowl[k] * (1 - frac) + cowl[k + 1] * frac;
            }
            double u0 = (y - c) / Math.Max(1, hw);
            return Math.Max(f.Nz + 1.5, f.Hz + 1.9 - 0.8 * u0 * u0);
        }

        void Blade(IReadOnlyList<(double X, double Y)> pts, int rgb, double radius, int sides)
        {
            var path = new List<V3>();
            foreach (var (x, y) in pts) path.Add(new V3(x, y, Surface(x, y) + 0.22 + radius * 0.4));
            if (path.Count >= 2) dst.With(rgb, () => dst.Tube(path, radius, sides), rgb == Carbon ? 80 : 45, 0);
        }
        void Arm(V3 a, V3 b, int rgb, double radius)
        {
            double az = Surface(a.X, a.Y) + 0.42, bz = Surface(b.X, b.Y) + 0.46;
            var a2 = a with { Z = az }; var b2 = b with { Z = bz };
            dst.With(rgb, () => dst.Tube([a2, new V3((a.X + b.X) * .5, (a.Y + b.Y) * .5, Math.Max(az, bz) + 0.18), b2], radius, 4), 65, 0);
        }
        void Pivot(double y, int rgb)
        {
            double z = Surface(xPivot, y) + 0.12;
            dst.With(Dark, () => dst.Tube([new V3(xPivot, y, z - 0.15), new V3(xPivot, y, z + 0.42)], 0.48 * k, 6), 55, 0);
            if (rgb != Dark) dst.With(rgb, () => dst.Tube([new V3(xPivot, y, z + 0.34), new V3(xPivot, y, z + 0.62)], 0.36 * k, 6), 105, 0);
        }

        if (style == 4)
        {
            var pts = new List<(double, double)>();
            for (int i = 0; i < 9; i++)
            {
                double t = i / 8.0, y = c - hw * 0.62 + hw * 1.24 * t;
                double x = xBlade + 0.20 - 0.16 * Math.Sin(Math.PI * t);
                pts.Add((x, y));
            }
            Blade(pts, Carbon, 0.68 * k, 4);
            Arm(new V3(xPivot, c + hw * 0.10, 0), new V3(xBlade + 0.2, c - hw * 0.02, 0), Dark, 0.32 * k);
            Pivot(c + hw * 0.10, Dark);
            return;
        }
        for (int s = -1; s <= 1; s += 2)
        {
            double pivotY = c + s * hw * 0.24;
            int steps = style == 1 ? 5 : 6;
            var pts = new List<(double, double)>();
            for (int i = 0; i < steps; i++)
            {
                double t = i / (double)(steps - 1);
                double y = c + s * hw * (0.10 + 0.52 * t);
                double x = xBlade + 0.16 - 0.14 * Math.Sin(Math.PI * t) - 0.10 * t;
                pts.Add((x, y));
            }
            int bladeRgb = style == 3 ? Carbon : Dark;
            int armRgb = style == 2 ? Shade(dst.Skin, 0.66) : Dark;
            Blade(pts, bladeRgb, style == 3 ? 0.68 * k : 0.64 * k, style == 1 ? 4 : 5);
            var mid = pts[steps / 2];
            Arm(new V3(xPivot, pivotY, 0), new V3(mid.Item1, mid.Item2, 0), armRgb, style == 2 ? 0.34 * k : 0.30 * k);
            Pivot(pivotY, style == 2 ? armRgb : Dark);
        }
    }

    // Tow hook --------------------------------------------------------------------------------------------------------

    private static void DetailTowHook(Builder b, CarFit f, int style)
    {
        double c = f.Yc, L = Math.Max(1, f.X1 - f.X0), k = Clamp(L / 170.0, 0.62, 1.0);
        double y = c - f.Hw * 0.42;
        double span = Math.Max(3.0, f.Hz - f.Nz);
        double z = Clamp(f.Nz + 0.30 * span, 3.0, Math.Max(3.0, f.Hz - 3.4));
        double surf = FrontSurf(f, y, z);
        int ringRgb = style switch { 1 => 0x7c8593, 2 => 0xa92a2a, 4 => 0xa98a3c, _ => CarbonHi };
        int gloss = style is 2 or 4 ? 100 : 85;
        double ringR = (style == 4 ? 1.02 : style == 2 ? 1.0 : 0.94) * k;
        double tubeR = (style is 2 or 4 ? 0.33 : 0.30) * k;
        // Compact mounting plate bolted flush onto the bumper face.
        FrontPatch(b, f, y - 1.15 * k, y + 1.15 * k, _ => z - 1.0 * k, _ => z + 1.0 * k, 0.28, 0.5, Carbon, 55, 0, 5);
        FrontPatch(b, f, y - 0.72 * k, y + 0.72 * k, _ => z - 0.62 * k, _ => z + 0.62 * k, 0.38, 0.42, Dark, 40, 0, 4);
        if (style == 3)
        {
            // Short carbon tow strap folded through a steel eye.
            var pts = new List<V3>();
            for (int i = 0; i < 8; i++)
            {
                double a = Math.PI * 2 * i / 8;
                pts.Add(new V3(surf + 0.60 + Math.Cos(a) * 0.45 * k, y + Math.Sin(a * 2) * 0.30 * k, z + Math.Sin(a) * 0.92 * k));
            }
            var rings = new List<V3[]>();
            foreach (var p in pts)
                rings.Add([new V3(p.X, y - 0.58 * k, p.Z), new V3(p.X, y + 0.58 * k, p.Z), new V3(p.X + 0.34 * k, y + 0.58 * k, p.Z), new V3(p.X + 0.34 * k, y - 0.58 * k, p.Z)]);
            b.With(CarbonHi, () => b.Loft(rings), 90, 0);
            b.With(Steel, () => b.Tube([new V3(surf + 0.25, y, z - 0.35 * k), new V3(surf + 0.72, y, z - 0.35 * k)], 0.28 * k, 6), 85, 0);
            return;
        }
        double xCtr = surf + 0.58;
        var loop = new List<V3>();
        int count = style == 2 ? 10 : style == 4 ? 12 : 8;
        for (int i = 0; i <= count; i++)
        {
            double a = Math.PI * 2 * i / count;
            double rz = ringR * (style == 4 ? 1.08 : 1.0);
            loop.Add(new V3(xCtr, y + Math.Cos(a) * ringR, z + Math.Sin(a) * rz));
        }
        b.With(ringRgb, () => b.Tube(loop, tubeR, 6), gloss, 0);
        // Collar seats the loop into the mounting plate.
        b.With(Darker(ringRgb), () => b.Tube([new V3(surf + 0.22, y, z), new V3(surf + 0.68, y, z)], tubeR * 1.5, 6), 75, 0);
    }

    // Aerial ---------------------------------------------------------------------------------------------------------

    private static void DetailAerial(Builder b, CarFit f, int style)
    {
        double c = f.Yc, L = Math.Max(1, f.X1 - f.X0);
        var m = RoofOf(f);
        double x, y;
        if (!m.Open)
        {
            x = Clamp(m.Rear + 2.6, f.X0 + 0.12 * L, f.X1 - 0.3 * L);
            y = c - m.Half * 0.55;
        }
        else
        {
            x = Clamp(f.X0 + 0.24 * L, f.X0 + 3, f.X1 - 0.3 * L);
            y = c - f.Hw * 0.52;
        }
        // Sample the roof/deck at both ends of the footprint so the base sits on the curve instead of
        // spanning a single point at a guessed height.
        double RoofAt(double xx, double yy) => MeshTopOf(b, f, xx, yy);
        static double RoopFinRoof(Func<double, double, double> roof, double xx, double yy, double halfLen) =>
            Math.Min(roof(xx - halfLen, yy), roof(xx + halfLen, yy));
        double surf = RoofAt(x, y);
        double z = surf + 0.1;
        double ak = Clamp(L / 170.0, 0.55, 1.0) * Clamp(Scale(f), 0.72, 1.06);
        switch (style)
        {
            case 1: // Tall whip aerial swept gently back from a compact base.
            {
                b.With(Dark, () => b.Box(x - 1.8, x + 1.8, y - 1.35, y + 1.35, z - 0.55, z + 0.72), 55, 0);
                b.With(AlloyBright, () => b.Tube([new V3(x, y, z + 0.5), new V3(x, y, z + 1.55 * ak)], 0.78 * ak, 6), 95, 0);
                var path = new[] { new V3(x, y, z + 1.2 * ak), new V3(x - 1.2 * ak, y, z + 12.5 * ak), new V3(x - 3.4 * ak, y, z + 23.5 * ak), new V3(x - 6.2 * ak, y, z + 29.5 * ak) };
                b.With(Steel, () => b.Tube(path, 0.58 * ak, 5), 85, 0);
                b.With(Steel, () => b.Tube([new V3(x - 6.15 * ak, y, z + 28.8 * ak), new V3(x - 6.5 * ak, y, z + 30.3 * ak)], 0.86 * ak, 6), 95, 0);
                break;
            }
            case 2: // Body-coloured shark fin on a matching roof fairing.
            {
                double halfLen = Math.Min(3.6, Math.Max(2.2, (m.Open ? 9 : m.Front - m.Rear) * 0.24)), height = 3.9;
                double xf = m.Open ? x : Clamp(x, m.Rear + halfLen + 0.8, Math.Max(m.Rear + halfLen + 0.8, m.Front - halfLen - 0.8));
                double z0 = Math.Min(RoofAt(xf, y), RoopFinRoof(RoofAt, xf, y, halfLen)) - 0.25;
                x = xf;
                var sec = new[]
                {
                    new V3(x - halfLen, y - 0.5, z0 + 0.55), new V3(x + halfLen, y - 0.5, z0 + 0.55),
                    new V3(x + 1.1, y - 0.5, z0 + height), new V3(x - 3.0, y - 0.5, z0 + height),
                };
                b.With(b.Skin, () => b.Prism(sec, new V3(0, 2.0, 0)), 105, 0);
                b.With(Dark, () => b.Box(x - halfLen - 0.4, x + halfLen + 0.4, y - 1.95, y + 1.95, z0, z0 + 0.62), 45, 0);
                b.With(b.Skin, () => b.Box(x - halfLen - 0.35, x + halfLen + 0.35, y - 2.05, y + 2.05, z0 + 0.45, z0 + 0.82), 100, 0);
                break;
            }
            case 3: // Carbon fin: swept blade with a raised spine and carbon base.
            {
                double halfLen = Math.Min(4.2, Math.Max(2.5, (m.Open ? 10 : m.Front - m.Rear) * 0.26)), height = 4.8;
                double xf = m.Open ? x : Clamp(x, m.Rear + halfLen + 0.8, Math.Max(m.Rear + halfLen + 0.8, m.Front - halfLen - 0.8));
                double z0 = Math.Min(RoofAt(xf, y), RoopFinRoof(RoofAt, xf, y, halfLen)) - 0.25;
                x = xf;
                var sec = new[]
                {
                    new V3(x - halfLen, y - 0.6, z0 + 0.55), new V3(x + halfLen, y - 0.6, z0 + 0.55),
                    new V3(x + 3.0, y - 0.6, z0 + height * 0.55), new V3(x - 0.8, y - 0.6, z0 + height),
                    new V3(x - 4.6, y - 0.6, z0 + height * 0.90),
                };
                b.With(Dark, () => b.Prism(sec, new V3(0, 2.2, 0)), 85, 0);
                b.With(CarbonHi, () => b.Prism([
                    new V3(x - halfLen * 0.68, y - 0.30, z0 + height * 0.84), new V3(x - halfLen * 0.14, y - 0.30, z0 + height * 0.95),
                    new V3(x + halfLen * 0.38, y - 0.30, z0 + height * 0.54), new V3(x - halfLen * 0.30, y - 0.30, z0 + height * 0.70)
                ], new V3(0, 2.6, 0), false), 90, 0);
                b.With(Carbon, () => b.Box(x - halfLen - 0.5, x + halfLen + 0.5, y - 2.15, y + 2.15, z0, z0 + 0.6), 80, 0);
                break;
            }
            default: // Twin aerials mounted on both rear shoulders with different heights.
            {
                foreach (double s in new[] { -1.0, 1.0 })
                {
                    double yy = c + s * (m.Open ? f.Hw * 0.50 : m.Half * 0.55);
                    double xx = Clamp(x - (s < 0 ? 0.5 : 3.2), f.X0 + 3, f.X1 - 0.3 * L);
                    double zz = MeshTopOf(b, f, xx, yy) + 0.05;
                    double top = (s < 0 ? 18.0 : 23.0) * ak;
                    b.With(Dark, () => b.Box(xx - 1.35, xx + 1.35, yy - 1.05, yy + 1.05, zz - 0.5, zz + 0.68), 55, 0);
                    b.With(Steel, () => b.Tube([new V3(xx, yy, zz + 0.4), new V3(xx, yy, zz + 1.25 * ak)], 0.68 * ak, 6), 85, 0);
                    var path = new[] { new V3(xx, yy, zz + 0.95 * ak), new V3(xx - 0.8 * ak, yy, zz + top * 0.48), new V3(xx - 2.4 * ak, yy, zz + top) };
                    b.With(Steel, () => b.Tube(path, 0.52 * ak, 4), 85, 0);
                    b.With(AnodisedRed, () => b.Tube([new V3(xx - 2.35 * ak, yy, zz + top - 0.65 * ak), new V3(xx - 2.55 * ak, yy, zz + top + 0.72 * ak)], 0.72 * ak, 6), 100, 0);
                }
                break;
            }
        }
    }
}
