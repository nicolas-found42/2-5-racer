using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private const int LensIce = 0xc9dce8, LensYellow = 0xf0c02e, LensSmoke = 0x272b31, LensBlack = 0x0d0e11;
    private const int LensRed = 0xa91722, LensRedHot = 0xff3b36, PlateWhite = 0xe9e8df, PlateBlue = 0x17458f;
    private const int PlateGold = 0xd8ad45, PlateInk = 0x181b21, AlloyBright = 0xb8c0ca, AnodisedRed = 0xe12d2d;

    /// <summary>Exterior trim: grilles, mirrors, plates, bonnet pins, lamp covers, wipers, tow hooks and aerials.</summary>
    private static void Details(Builder b, CarFit fit, CarLook look, int color)
    {
        if (fit.IsBike) return;
        int grille = look["grille"], mirrors = look["mirrors"], plate = look["plate"], frame = look["plateframe"];
        int pins = look["bonnetpins"], headCovers = look["headlightcovers"], tailCovers = look["tailcovers"];
        int wipers = look["wipers"], tow = look["towhook"], aerial = look["aerial"];
        if (look.Build is { } sheet)
        {
            if (sheet.At("plate")==null) plate=frame=0;
            if (sheet.At("hood")==null) pins=0;
            if (sheet.At("front")==null) grille=headCovers=tow=0;
            if (sheet.At("rear")==null) tailCovers=0;
        }
        if (grille > 0) DetailGrille(b, fit, grille);
        if (mirrors > 0) DetailMirrors(b, fit, mirrors, color);
        if (plate > 0 || frame > 0) DetailPlates(b, fit, plate, frame);
        if (pins > 0) DetailBonnetPins(b, fit, pins);
        if (headCovers > 0) DetailHeadlightCovers(b, fit, headCovers);
        if (tailCovers > 0) DetailTailcovers(b, fit, tailCovers);
        if (wipers > 0) DetailWipers(b, fit, wipers);
        if (tow > 0) DetailTowHook(b, fit, tow);
        if (aerial > 0) DetailAerial(b, fit, aerial);
    }

    private static (double Lo, double Hi) Sorted(double a, double b) => a <= b ? (a, b) : (b, a);

    // Mirrors ---------------------------------------------------------------------------------------------------------

    private static void DetailMirrors(Builder b, CarFit f, int style, int color)
    {
        double c = f.Yc;
        double sx0 = Math.Min(f.SkirtX0, f.SkirtX1), sx1 = Math.Max(f.SkirtX0, f.SkirtX1);
        double xM = Clamp(f.Hx - 0.4, sx0 + 0.5, Math.Max(sx0 + 0.5, sx1 - 0.5));
        var (sideW, _) = f.SideAt(xM);
        double w = Math.Max(f.Hw * 0.88, sideW);
        double belt = Math.Max(f.Hz, f.Dz);
        double zM = Clamp(belt + 2.0, 6.5, f.H - 4.0);
        for (int s = -1; s <= 1; s += 2)
        {
            double yIn = c + s * (w - 0.9);
            double yStem = c + s * (w + 0.2);
            double zBase = Math.Max(3.0, belt - 0.6);
            switch (style)
            {
                case 1: // Aero mirrors: smooth body-coloured pod on a short dark stalk.
                {
                    var pod = new V3(xM + 0.2, yStem + s * 1.55, zM);
                    MirrorPod(b, pod, s, 3.9, 1.65, 1.55, 8, 0.72, 4);
                    b.With(Darker(b.Skin), () => b.Tube([new V3(xM + 0.4, yIn, zBase), new V3(xM + 0.35, yStem + s * 0.8, zBase + 1.3), pod], 0.55, 4), 40, 0);
                    b.With(Dark, () => b.Box(xM - 0.95, xM + 1.85, Math.Min(yIn, yStem), Math.Max(yIn, yStem), zBase - 0.5, zBase + 0.68), 55, 0);
                    break;
                }
                case 2: // Round mirrors: chrome-ringed circular housing on a round stalk.
                {
                    var ctr = new V3(xM - 0.2, yStem + s * 1.55, zM + 0.2);
                    var rings = new List<V3[]>();
                    for (int i = 0; i < 4; i++)
                    {
                        double t = i / 3.0, y = ctr.Y + s * (0.25 + t * 2.8);
                        double rr = 2.0 * (0.78 + 0.22 * Math.Sin(Math.PI * (0.18 + 0.72 * t)));
                        var ring = new V3[10];
                        for (int j = 0; j < 10; j++)
                        {
                            double a = Math.PI * 2 * j / 10;
                            ring[j] = new V3(ctr.X + Math.Cos(a) * rr, y, ctr.Z + Math.Sin(a) * rr);
                        }
                        rings.Add(ring);
                    }
                    b.With(Chrome, () => b.Loft(rings), 120, 0);
                    b.With(LensSmoke, () => b.Box(ctr.X - 1.35, ctr.X + 1.35, ctr.Y + s * 3.02, ctr.Y + s * 3.28, ctr.Z - 1.35, ctr.Z + 1.35), 110, 0);
                    b.With(Dark, () => b.Tube([new V3(xM, yIn, zBase + 0.2), new V3(xM, yStem + s * 0.5, zBase + 1.4), ctr - new V3(0, s * 0.8, 0.1)], 0.66, 6), 55, 0);
                    b.With(Chrome, () => b.Tube([new V3(xM, yStem + s * 0.4, zBase + 0.9), new V3(xM, yStem + s * 1.05, zBase + 1.45)], 0.42, 6), 120, 0);
                    break;
                }
                case 3: // Carbon mirrors: angular two-plane housing with a carbon cap and body-colour pinstripe.
                {
                    var apex = new V3(xM + 0.55, yStem + s * 1.35, zM + 0.1);
                    MirrorPod(b, apex, s, 3.6, 1.7, 1.65, 6, 0.58, 3);
                    b.With(CarbonHi, () => b.Box(apex.X - 0.65, apex.X + 1.85, apex.Y + s * 3.18, apex.Y + s * 3.52, apex.Z - 1.25, apex.Z + 1.3), 90, 0);
                    b.With(b.Skin, () => b.Box(apex.X - 0.2, apex.X + 1.55, apex.Y + s * 3.52, apex.Y + s * 3.72, apex.Z - 0.36, apex.Z + 0.36), 105, 0);
                    b.With(Carbon, () => b.Tube([new V3(xM + 0.5, yIn, zBase), new V3(xM + 0.6, yStem + s * 0.65, zBase + 1.45), apex + new V3(-0.3, -s * 0.6, -0.35)], 0.5, 4), 80, 0);
                    b.With(Dark, () => b.Box(xM - 1.1, xM + 1.9, Math.Min(yIn, yStem), Math.Max(yIn, yStem), zBase - 0.42, zBase + 0.62), 45, 0);
                    break;
                }
                case 4: // Carbon wing mirrors: long, thin horizontal blades on twin dropped stems.
                {
                    var ctr = new V3(xM + 0.15, yStem + s * 1.75, zM + 0.75);
                    var rings = new List<V3[]>();
                    for (int i = 0; i < 5; i++)
                    {
                        double t = i / 4.0, y = ctr.Y + s * (t * 3.6 - 0.25);
                        double halfX = 2.75 * (0.62 + 0.38 * Math.Sin(Math.PI * (0.12 + 0.78 * t)));
                        double halfZ = 0.82 * (0.7 + 0.3 * Math.Sin(Math.PI * (0.1 + 0.82 * t)));
                        var ring = new V3[6];
                        for (int j = 0; j < 6; j++)
                        {
                            double a = Math.PI * 2 * j / 6 + Math.PI / 6;
                            ring[j] = new V3(ctr.X + Math.Cos(a) * halfX, y, ctr.Z + Math.Sin(a) * halfZ);
                        }
                        rings.Add(ring);
                    }
                    b.With(Carbon, () => b.Loft(rings), 90, 0);
                    b.With(CarbonHi, () => b.Box(ctr.X - 1.8, ctr.X + 1.95, ctr.Y + s * 3.15, ctr.Y + s * 3.4, ctr.Z - 0.62, ctr.Z + 0.66), 100, 0);
                    foreach (double dx in new[] { -1.55, 1.35 })
                        b.With(Dark, () => b.Tube([new V3(xM + dx, yIn, zBase + 0.1), new V3(xM + dx * 0.8, yStem + s * 0.85, zBase + 1.55), new V3(ctr.X + dx * 0.8, ctr.Y - s * 0.25, ctr.Z - 0.4)], 0.42, 4), 55, 0);
                    b.With(b.Skin, () => b.Box(xM - 1.1, xM + 2.0, Math.Min(yIn, yStem), Math.Max(yIn, yStem), zBase - 0.42, zBase + 0.62), 95, 0);
                    break;
                }
                default: // Tow mirrors: tall rectangular housing held by two long arms.
                {
                    var ctr = new V3(xM - 0.2, yStem + s * 2.55, zM + 0.55);
                    var rings = new List<V3[]>();
                    for (int i = 0; i < 4; i++)
                    {
                        double t = i / 3.0, y = ctr.Y + s * (t * 2.9 - 0.15);
                        double halfX = 2.25 * (0.86 + 0.14 * Math.Sin(Math.PI * t));
                        double halfZ = 3.05 * (0.86 + 0.14 * Math.Sin(Math.PI * t));
                        rings.Add([
                            new V3(ctr.X - halfX, y, ctr.Z - halfZ), new V3(ctr.X + halfX, y, ctr.Z - halfZ),
                            new V3(ctr.X + halfX, y, ctr.Z + halfZ), new V3(ctr.X - halfX, y, ctr.Z + halfZ),
                        ]);
                    }
                    b.With(Dark, () => b.Loft(rings), 55, 0);
                    b.With(Chrome, () => b.Box(ctr.X - 1.75, ctr.X + 1.75, ctr.Y + s * 2.66, ctr.Y + s * 2.94, ctr.Z - 2.55, ctr.Z + 2.55), 110, 0);
                    b.With(LensIce, () => b.Box(ctr.X - 1.35, ctr.X + 1.35, ctr.Y + s * 2.92, ctr.Y + s * 3.14, ctr.Z - 2.1, ctr.Z + 2.1), 125, 0);
                    foreach (double dz in new[] { -1.45, 1.35 })
                        b.With(Steel, () => b.Tube([new V3(xM, yIn, zBase + 0.35 + dz * 0.2), new V3(xM + 0.1, yStem + s * 0.55, ctr.Z + dz * 0.55), ctr + new V3(0, -s * 0.55, dz * 0.4)], 0.52, 4), 85, 0);
                    b.With(Steel, () => b.Box(xM - 1.1, xM + 1.9, Math.Min(yIn, yStem), Math.Max(yIn, yStem), zBase - 0.42, zBase + 0.65), 80, 0);
                    break;
                }
            }
        }
    }

    private static int Darker(int rgb) => Shade(rgb, 0.62);

    /// <summary>A lofted ellipsoid-like mirror pod protruding outboard from a point.</summary>
    private static void MirrorPod(Builder b, V3 c, int side, double depth, double halfX, double halfZ, int sides, double taper, int rings)
    {
        halfX *= 1.24; halfZ *= 1.24; depth *= 1.14;
        var list = new List<V3[]>();
        for (int i = 0; i < rings; i++)
        {
            double t = i / (double)(rings - 1);
            double r = 0.72 + 0.28 * Math.Sin(Math.PI * (0.15 + 0.72 * t));
            double y = c.Y + side * (t * depth - 0.25);
            var ring = new V3[sides];
            for (int j = 0; j < sides; j++)
            {
                double a = Math.PI * 2 * j / sides;
                double rx = halfX * r;
                double rz = halfZ * r * (1 - (1 - taper) * t);
                ring[j] = new V3(c.X + Math.Cos(a) * rx, y, c.Z + Math.Sin(a) * rz);
            }
            list.Add(ring);
        }
        b.With(b.Skin, () => b.Loft(list), 105, 0);
        var outer = c + new V3(0, side * (depth - 0.18), 0);
        b.With(Dark, () => b.Box(outer.X - halfX * 0.72, outer.X + halfX * 0.72, outer.Y, outer.Y + side * 0.16, outer.Z - halfZ * 0.78, outer.Z + halfZ * 0.78), 90, 0);
    }

    // License plates --------------------------------------------------------------------------------------------------

    private static void DetailPlates(Builder b, CarFit f, int style, int frame)
    {
        double c = f.Yc;
        double pw = Math.Min(9.0, Math.Max(6.5, f.Hw * 0.31));
        double safeTop = Math.Min(Math.Max(f.Tt, f.Tz + 6.0), f.Tz + 18.5);
        double ph = Math.Min(3.5, 0.5 * (safeTop - f.Tz));
        double mid = 0.5 * (f.Tz + safeTop);
        double zLo = mid - ph, zHi = mid + ph;
        if (style > 0) PlateStyle(b, f, style, c, pw, zLo, zHi);
        if (frame > 0) PlateFrame(b, f, frame, c, pw, zLo, zHi);
    }

    private static void PlateStyle(Builder b, CarFit f, int style, double c, double pw, double zLo, double zHi)
    {
        double mid = (zLo + zHi) * 0.5, hh = (zHi - zLo) * 0.5;
        switch (style)
        {
            case 1: // Classic plate: dark backing rim, white face, five dark glyphs.
            {
                RearPatch(b, f, c - pw - 0.35, c + pw + 0.35, _ => zLo - 0.35, _ => zHi + 0.35, 0.82, 1.15, PlateInk, 35, 0, 6);
                RearPatch(b, f, c - pw, c + pw, _ => zLo, _ => zHi, 1.08, 1.05, PlateWhite, 65, 0, 7);
                PlateGlyphs(b, f, "RACER", c, pw * 0.86, mid, hh * 0.68, 1.36, PlateInk, 5);
                break;
            }
            case 2: // Euro plate: blue country band, white field, four glyphs, two small stars.
            {
                RearPatch(b, f, c - pw * 0.96, c + pw * 0.96, _ => zLo, _ => zHi, 1.02, 1.05, PlateWhite, 70, 0, 5);
                RearPatch(b, f, c - pw * 0.96, c - pw * 0.62, _ => zLo, _ => zHi, 1.22, 1.05, PlateBlue, 65, 0, 5);
                RearPatch(b, f, c - pw * 0.88, c - pw * 0.72, _ => mid - 0.55, _ => mid + 0.55, 1.42, 0.9, PlateWhite, 95, 0, 4);
                PlateGlyphs(b, f, "GT84", c + pw * 0.16, pw * 0.64, mid, hh * 0.72, 1.34, PlateInk, 4);
                break;
            }
            case 3: // Slim plate: shorter band, wider footprint, five slim bars.
            {
                double sl = 0.72 * hh, sm = mid - hh * 0.12;
                RearPatch(b, f, c - pw * 1.04, c + pw * 1.04, _ => sm - sl - 0.25, _ => sm + sl + 0.25, 0.84, 1.15, Carbon, 75, 0, 5);
                RearPatch(b, f, c - pw, c + pw, _ => sm - sl, _ => sm + sl, 1.05, 1.05, PlateWhite, 68, 0, 8);
                PlateGlyphs(b, f, "SLIM", c, pw * 0.78, sm, sl * 0.7, 1.32, PlateInk, 4);
                break;
            }
            case 4: // Vanity plate: black field, gold border and four gold glyphs.
            {
                RearPatch(b, f, c - pw * 0.94, c + pw * 0.94, _ => zLo - 0.2, _ => zHi + 0.2, 1.05, 1.1, PlateGold, 100, 0, 7);
                RearPatch(b, f, c - pw * 0.84, c + pw * 0.84, _ => zLo + 0.25, _ => zHi - 0.25, 1.22, 1.0, PlateInk, 50, 0, 6);
                PlateGlyphs(b, f, "V8", c, pw * 0.62, mid, hh * 0.62, 1.48, PlateGold, 2);
                break;
            }
            default: // Carbon plate: carbon field, bright highlight strip, three white glyphs.
            {
                RearPatch(b, f, c - pw, c + pw, _ => zLo, _ => zHi, 1.06, 1.1, Carbon, 90, 0, 4);
                RearPatch(b, f, c - pw, c + pw, _ => zHi - 0.75, _ => zHi - 0.18, 1.3, 0.95, CarbonHi, 100, 0, 4);
                PlateGlyphs(b, f, "CF1", c, pw * 0.64, mid - 0.3, hh * 0.58, 1.38, White, 3);
                break;
            }
        }
    }

    private static void PlateFrame(Builder b, CarFit f, int style, double c, double pw, double zLo, double zHi)
    {
        double ow = pw + 1.2, lo = zLo - 0.82, hi = zHi + 0.82;
        double bar = style switch { 1 => 0.62, 2 => 0.86, 3 => 0.78, 4 => 0.68, _ => 1.25 };
        int rgb = style switch { 1 => Dark, 2 => Chrome, 3 => b.Skin, 4 => CarbonHi, _ => PlateInk };
        int stations = style switch { 1 => 3, 2 => 5, 3 => 7, 4 => 4, _ => 8 };
        int gloss = style switch { 2 => 120, 3 => 105, 4 => 95, _ => 55 };
        double proud = style == 5 ? 1.72 : 1.48;
        double thick = style == 5 ? 1.4 : 1.15;
        RearPatch(b, f, c - ow, c + ow, _ => hi - bar, _ => hi, proud, thick, rgb, gloss, 0, stations);
        RearPatch(b, f, c - ow, c + ow, _ => lo, _ => lo + bar, proud, thick, rgb, gloss, 0, stations);
        RearPatch(b, f, c - ow, c - ow + bar, _ => lo + bar, _ => hi - bar, proud, thick, rgb, gloss, 0, Math.Max(2, stations - 2));
        RearPatch(b, f, c + ow - bar, c + ow, _ => lo + bar, _ => hi - bar, proud, thick, rgb, gloss, 0, Math.Max(2, stations - 2));
        if (style == 2)
        {
            foreach (double sx in new[] { c - ow + 0.25, c + ow - 0.25 })
                foreach (double sz in new[] { lo + 0.2, hi - 0.2 })
                    RearPatch(b, f, sx - 0.38, sx + 0.38, _ => sz - 0.38, _ => sz + 0.38, proud + 0.28, 1.1, Steel, 95, 0, 2);
        }
        else if (style == 4)
        {
            RearPatch(b, f, c - ow * 0.8, c + ow * 0.8, _ => hi + 0.02, _ => hi + 0.24, proud + 0.18, 1.0, Carbon, 85, 0, 3);
        }
        else if (style == 5)
        {
            foreach (double sx in new[] { c - ow + 0.45, c + ow - 0.45 })
                foreach (double sz in new[] { lo + 0.45, hi - 0.45 })
                    RearPatch(b, f, sx - 0.68, sx + 0.68, _ => sz - 0.68, _ => sz + 0.68, proud + 0.25, 1.3, Chrome, 115, 0, 3);
        }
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

    private static void DetailBonnetPins(Builder b, CarFit f, int style)
    {
        double c = f.Yc, L = Math.Max(1, f.X1 - f.X0);
        double xFront = f.X1 - Clamp(0.12 * L, 8.0, 16.0);
        double xRear = Math.Max(f.X0 + 0.35 * L, f.Hx + Clamp(0.13 * L, 2.5, 7.0));
        if (xRear > xFront - 5) xRear = Math.Max(f.X0 + 0.28 * L, xFront - Math.Max(7, 0.20 * L));
        double yOff = Math.Min(f.Hw * 0.46, Math.Max(4.5, f.Hw - 5.5));
        foreach (double x in new[] { xFront, xRear })
            foreach (int s in new[] { -1, 1 })
            {
                double y = c + s * yOff;
                double z = TopSurf(f, x, y) + 0.32;
                switch (style)
                {
                    case 1: // Alloy pins: bolted alloy base, tall steel post, bright cap and locking pin.
                    {
                        b.With(Steel, () => b.Box(x - 3.35, x + 3.35, y - 2.55, y + 2.55, z - 0.35, z + 0.78), 95, 0);
                        b.With(AlloyBright, () => b.Tube([new V3(x, y, z + 0.58), new V3(x, y, z + 3.65)], 1.25, 6), 105, 0);
                        b.With(Chrome, () => b.Tube([new V3(x, y, z + 3.32), new V3(x, y, z + 4.1)], 1.92, 6), 120, 0);
                        b.With(Dark, () => b.Box(x - 1.5, x + 1.5, y - 0.48, y + 0.48, z + 1.85, z + 2.48), 55, 0);
                        break;
                    }
                    case 2: // Carbon pins: wide carbon base with a raised cap and a slim chrome pin.
                    {
                        b.With(Carbon, () => b.Box(x - 3.6, x + 3.6, y - 2.75, y + 2.75, z - 0.35, z + 0.9), 90, 0);
                        b.With(CarbonHi, () => b.Box(x - 2.85, x + 2.85, y - 2.0, y + 2.0, z + 0.85, z + 1.26), 100, 0);
                        b.With(Chrome, () => b.Tube([new V3(x, y, z + 1.1), new V3(x, y, z + 3.6)], 1.0, 4), 118, 0);
                        b.With(AlloyBright, () => b.Tube([new V3(x, y, z + 3.38), new V3(x, y, z + 3.95)], 1.45, 4), 105, 0);
                        break;
                    }
                    case 3: // Flush locks: low chrome ring set into a dark plate with a central slot and fasteners.
                    {
                        b.With(Steel, () => b.Box(x - 3.5, x + 3.5, y - 2.65, y + 2.65, z - 0.35, z + 0.5), 80, 0);
                        b.With(Darker(Chrome), () => b.Tube([new V3(x, y, z + 0.42), new V3(x, y, z + 0.78)], 2.55, 8), 65, 0);
                        b.With(Chrome, () => b.Tube([new V3(x, y, z + 0.72), new V3(x, y, z + 1.22)], 2.05, 8), 120, 0);
                        b.With(PlateInk, () => b.Box(x - 0.35, x + 0.35, y - 1.7, y + 1.7, z + 1.15, z + 1.38), 50, 0);
                        foreach (double d in new[] { -2.4, 2.4 })
                            b.With(AlloyBright, () => b.Tube([new V3(x, y + d, z + 0.48), new V3(x, y + d, z + 0.92)], 0.48, 4), 95, 0);
                        break;
                    }
                    case 4: // Red anodised pins: alloy flange, red cap and tall red post with an alloy clip.
                    {
                        b.With(AlloyBright, () => b.Box(x - 3.1, x + 3.1, y - 2.4, y + 2.4, z - 0.35, z + 0.65), 100, 0);
                        b.With(AnodisedRed, () => b.Tube([new V3(x, y, z + 0.55), new V3(x, y, z + 1.45)], 2.15, 6), 115, 0);
                        b.With(AnodisedRed, () => b.Tube([new V3(x, y, z + 1.35), new V3(x, y, z + 3.75)], 1.05, 6), 118, 0);
                        b.With(Dark, () => b.Box(x - 1.65, x + 1.65, y - 0.46, y + 0.46, z + 2.2, z + 2.8), 55, 0);
                        b.With(Chrome, () => b.Tube([new V3(x, y, z + 3.45), new V3(x, y, z + 3.98)], 1.3, 6), 120, 0);
                        break;
                    }
                    default: // Quick-release latches: broad diamond plate with a raised lever and catch.
                    {
                        var plate = new[] { new V3(x - 5.2, y, z + 1.04), new V3(x, y - 3.7, z + 1.04), new V3(x + 5.2, y, z + 1.04), new V3(x, y + 3.7, z + 1.04) };
                        b.With(Carbon, () => b.Slab(plate, new V3(0, 0, 0.84), V3.Up), 85, 0);
                        b.With(CarbonHi, () => b.Box(x - 2.95, x + 2.95, y - 1.55, y + 1.55, z + 1.02, z + 1.46), 100, 0);
                        b.With(Chrome, () => b.Tube([new V3(x - 2.9, y, z + 1.42), new V3(x, y, z + 3.25), new V3(x + 3.4, y, z + 2.15)], 0.78, 4), 118, 0);
                        b.With(AnodisedRed, () => b.Box(x - 1.05, x + 1.05, y - 0.9, y + 0.9, z + 2.65, z + 4.0), 110, 0);
                        break;
                    }
                }
            }
    }

    // Wipers ----------------------------------------------------------------------------------------------------------

    private static void DetailWipers(Builder b, CarFit f, int style)
    {
        double c = f.Yc, L = Math.Max(1, f.X1 - f.X0);
        double xBase = Clamp(f.Hx + 0.05 * L, f.X0 + 0.42 * L, f.X1 - 0.24 * L);
        double hw = f.Hw;
        double zAt(double x, double y) => TopSurf(f, x, y) + 0.85;
        var arm = new List<V3>();
        var blade = new List<V3>();
        if (style == 4)
        {
            double y0 = c - hw * 0.72, y1 = c + hw * 0.72;
            for (int i = 0; i < 9; i++)
            {
                double t = i / 8.0, y = y0 + (y1 - y0) * t;
                double x = xBase + 1.0 + 0.85 * Math.Abs(t - 0.5) * 2;
                blade.Add(new V3(x, y, zAt(x, y)));
            }
            arm.AddRange([new V3(xBase - 0.9, c, zAt(xBase - 0.9, c) + 0.15), new V3(xBase + 0.1, c, zAt(xBase + 0.1, c) + 0.35), blade[4]]);
            b.With(Carbon, () => b.Tube(arm, 0.82, 4), 75, 0);
            b.With(CarbonHi, () => b.Tube(blade, 1.28, 4), 95, 0);
            b.With(Dark, () => b.Tube([new V3(xBase - 1.0, c, zAt(xBase - 1.0, c) - 0.25), new V3(xBase - 1.0, c, zAt(xBase - 1.0, c) + 0.82)], 1.35, 6), 55, 0);
            b.With(Chrome, () => b.Box(xBase - 1.3, xBase + 1.4, c - 0.65, c + 0.65, zAt(xBase, c) + 0.05, zAt(xBase, c) + 0.85), 105, 0);
            return;
        }
        int armSteps = style == 2 ? 4 : 3;
        int bladeSteps = style switch { 1 => 5, 2 => 6, _ => 7 };
        int sides = style == 1 ? 4 : 5;
        for (int s = -1; s <= 1; s += 2)
        {
            double pivotY = c + s * hw * 0.25;
            double px = xBase - 0.55;
            double pz = zAt(px, pivotY);
            double bx = xBase + (style == 2 ? 1.35 : 0.95);
            double by = c + s * hw * 0.38;
            arm.Clear();
            for (int i = 0; i < armSteps; i++)
            {
                double t = i / (double)(armSteps - 1);
                double x = px + (bx - px) * t, y = pivotY + (by - pivotY) * t;
                arm.Add(new V3(x, y, zAt(x, y) + 0.48 * t));
            }
            blade.Clear();
            for (int i = 0; i < bladeSteps; i++)
            {
                double t = i / (double)(bladeSteps - 1);
                double y = by + (t - 0.20) * s * hw * 0.68;
                double arc = Math.Sin(Math.PI * t);
                double x = bx + 0.85 * arc - 0.3;
                blade.Add(new V3(x, y, zAt(x, y)));
            }
            int armRgb = style == 2 ? b.Skin : Dark;
            int bladeRgb = style == 3 ? CarbonHi : Dark;
            int bladeGloss = style == 3 ? 95 : 55;
            b.With(armRgb, () => b.Tube(arm, style == 2 ? 0.62 : 0.75, sides), style == 2 ? 105 : 50, 0);
            b.With(bladeRgb, () => b.Tube(blade, style == 3 ? 1.36 : style == 2 ? 1.05 : 1.2, sides), bladeGloss, 0);
            b.With(style == 3 ? Chrome : Dark, () => b.Tube([new V3(px, pivotY, pz - 0.3), new V3(px, pivotY, pz + 0.78)], 1.05, 6), 70, 0);
            if (style == 3)
                b.With(Carbon, () => b.Box(bx - 2.0, bx + 2.0, by - 0.72, by + 0.72, zAt(bx, by) - 0.35, zAt(bx, by) + 0.75), 85, 0);
        }
    }

    // Tow hook --------------------------------------------------------------------------------------------------------

    private static void DetailTowHook(Builder b, CarFit f, int style)
    {
        double c = f.Yc;
        double y = c - f.Hw * 0.33;
        double z = Clamp(f.Nz + 2.4, 3.2, Math.Max(3.2, f.Hz - 3.2));
        if (f.Hz - f.Nz < 8) z = Math.Max(2.6, f.Nz + 1.2);
        double surf = FrontSurf(f, y, z);
        int ringRgb = style switch { 1 => Steel, 2 => AnodisedRed, 4 => PlateGold, _ => CarbonHi };
        int gloss = style == 2 || style == 4 ? 115 : 90;
        double ringR = style == 2 ? 3.45 : style == 4 ? 3.65 : style == 1 ? 3.3 : 3.2;
        double tubeR = style == 1 ? 1.1 : style == 2 || style == 4 ? 1.22 : 1.12;
        // Wide mounting plate bolted onto the bumper face with a dark inner recess and two visible bolts.
        FrontPatch(b, f, y - 5.0, y + 5.0, _ => z - 4.1, _ => z + 4.1, 1.05, 1.35, Carbon, 75, 0, 6);
        FrontPatch(b, f, y - 3.2, y + 3.2, _ => z - 2.75, _ => z + 2.75, 1.42, 1.1, Dark, 50, 0, 5);
        foreach (double dz in new[] { -3.2, 3.2 })
            b.With(AlloyBright, () => b.Tube([new V3(surf + 1.0, y - 3.7, z + dz), new V3(surf + 1.9, y - 3.7, z + dz)], 0.52, 6), 105, 0);
        if (style == 3)
        {
            // Carbon tow strap looped through a steel eye.
            var pts = new List<V3>();
            int n = 8;
            for (int i = 0; i < n; i++)
            {
                double a = Math.PI * 2 * i / n;
                double px = surf + 2.45 + Math.Cos(a) * 3.05;
                double pz = z + Math.Sin(a) * 3.85;
                pts.Add(new V3(px, y + Math.Sin(a * 2) * 0.85, pz));
            }
            var rings = new List<V3[]>();
            foreach (var p in pts)
                rings.Add([
                    new V3(p.X, y - 2.15, p.Z), new V3(p.X, y + 2.15, p.Z),
                    new V3(p.X + 0.85, y + 2.15, p.Z), new V3(p.X + 0.85, y - 2.15, p.Z),
                ]);
            b.With(CarbonHi, () => b.Loft(rings), 95, 0);
            b.With(Steel, () => b.Tube([new V3(surf + 1.4, y, z - 1.3), new V3(surf + 2.7, y, z - 1.3)], 0.74, 6), 95, 0);
            b.With(AnodisedRed, () => b.Box(surf + 2.35, surf + 3.15, y - 1.4, y + 1.4, z + 2.2, z + 2.85), 105, 0);
            return;
        }
        // Loop protruding forward through the mounting plate.
        var loop = new List<V3>();
        int count = style == 2 ? 10 : style == 4 ? 12 : 8;
        double xCtr = surf + 2.35;
        for (int i = 0; i <= count; i++)
        {
            double a = Math.PI * 2 * i / count;
            loop.Add(new V3(xCtr, y + Math.Cos(a) * ringR, z + Math.Sin(a) * (style == 4 ? ringR * 1.1 : ringR)));
        }
        b.With(ringRgb, () => b.Tube(loop, tubeR, style == 1 ? 5 : 6), gloss, 0);
        if (style == 4)
        {
            b.With(PlateGold, () => b.Tube([new V3(surf + 3.4, y, z + 3.9), new V3(surf + 4.2, y, z + 4.55)], 0.58, 6), 110, 0);
            b.With(Steel, () => b.Box(surf + 1.4, surf + 2.4, y - 2.0, y + 2.0, z - 2.2, z - 1.25), 95, 0);
        }
        else
        {
            // Collar where the loop enters the bumper mount.
            b.With(Darker(ringRgb), () => b.Tube([new V3(surf + 1.35, y, z), new V3(surf + 2.25, y, z)], tubeR * 1.4, 6), 80, 0);
        }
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
        double surf = TopSurf(f, x, y);
        double z = surf + 0.1;
        switch (style)
        {
            case 1: // Tall whip aerial swept gently back from a substantial base.
            {
                b.With(Dark, () => b.Box(x - 3.0, x + 3.0, y - 2.35, y + 2.35, z - 0.5, z + 1.15), 55, 0);
                b.With(AlloyBright, () => b.Tube([new V3(x, y, z + 0.85), new V3(x, y, z + 2.5)], 1.45, 6), 105, 0);
                var path = new[] { new V3(x, y, z + 1.9), new V3(x - 1.4, y, z + 15.5), new V3(x - 4.2, y, z + 33.5), new V3(x - 8.5, y, z + 44.0) };
                b.With(Steel, () => b.Tube(path, 1.1, 5), 95, 0);
                b.With(Chrome, () => b.Tube([new V3(x - 8.4, y, z + 42.8), new V3(x - 8.95, y, z + 45.4)], 1.55, 6), 115, 0);
                break;
            }
            case 2: // Body-coloured shark fin on a matching roof fairing.
            {
                var sec = new[]
                {
                    new V3(x - 9.2, y - 0.5, z + 0.35), new V3(x + 9.0, y - 0.5, z + 0.35),
                    new V3(x + 1.7, y - 0.5, z + 10.6), new V3(x - 5.5, y - 0.5, z + 10.6),
                };
                b.With(b.Skin, () => b.Prism(sec, new V3(0, 3.3, 0)), 105, 0);
                b.With(Dark, () => b.Box(x - 10.3, x + 10.2, y - 3.35, y + 3.35, z - 0.55, z + 0.85), 45, 0);
                b.With(b.Skin, () => b.Box(x - 10.0, x + 9.9, y - 3.0, y + 3.0, z + 0.72, z + 1.2), 100, 0);
                break;
            }
            case 3: // Carbon fin: larger swept blade with a raised spine and carbon base.
            {
                var sec = new[]
                {
                    new V3(x - 10.8, y - 0.6, z + 0.3), new V3(x + 10.4, y - 0.6, z + 0.3),
                    new V3(x + 5.2, y - 0.6, z + 7.4), new V3(x - 1.4, y - 0.6, z + 13.5),
                    new V3(x - 8.2, y - 0.6, z + 12.2),
                };
                b.With(Carbon, () => b.Prism(sec, new V3(0, 3.6, 0)), 90, 0);
                b.With(CarbonHi, () => b.Prism([
                    new V3(x - 7.9, y - 0.35, z + 11.8), new V3(x - 1.5, y - 0.35, z + 13.3), new V3(x + 4.1, y - 0.35, z + 7.8), new V3(x - 3.3, y - 0.35, z + 9.7)
                ], new V3(0, 4.3, 0), false), 100, 0);
                b.With(CarbonHi, () => b.Box(x - 11.6, x + 11.1, y - 3.9, y + 3.9, z - 0.55, z + 1.0), 85, 0);
                b.With(b.Skin, () => b.Box(x - 4.7, x + 1.8, y - 2.75, y - 1.0, z + 0.97, z + 1.45), 100, 0);
                break;
            }
            default: // Twin aerials mounted on both rear shoulders with different heights.
            {
                foreach (double s in new[] { -1.0, 1.0 })
                {
                    double yy = c + s * (m.Open ? f.Hw * 0.50 : m.Half * 0.55);
                    double xx = Clamp(x - (s < 0 ? 0.5 : 3.6), f.X0 + 3, f.X1 - 0.3 * L);
                    double zz = TopSurf(f, xx, yy) + 0.1;
                    double top = s < 0 ? 31.0 : 39.0;
                    b.With(Dark, () => b.Box(xx - 2.1, xx + 2.1, yy - 1.65, yy + 1.65, zz - 0.5, zz + 0.85), 55, 0);
                    b.With(Steel, () => b.Tube([new V3(xx, yy, zz + 0.5), new V3(xx, yy, zz + 1.8)], 1.05, 6), 95, 0);
                    var path = new[] { new V3(xx, yy, zz + 1.3), new V3(xx - 1.0, yy, zz + top * 0.48), new V3(xx - 3.3, yy, zz + top) };
                    b.With(Steel, () => b.Tube(path, 0.86, 4), 95, 0);
                    b.With(AnodisedRed, () => b.Tube([new V3(xx - 3.25, yy, zz + top - 1.0), new V3(xx - 3.55, yy, zz + top + 1.1)], 1.18, 6), 105, 0);
                }
                break;
            }
        }
    }
}
