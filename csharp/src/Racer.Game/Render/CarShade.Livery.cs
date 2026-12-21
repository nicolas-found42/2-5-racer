using Racer.Core;

namespace Racer.Game.Render;

/// <summary>
/// Layered per-pixel livery. Paint is the base; fitted panel masks (hood, roof, trunk) recolor body panels;
/// the original vinyl pattern sits on top; then a second vinyl, a decal and a race number each get their own
/// colour, transform stack (scale, rotation, position, mirror, opacity) and alpha blend. Every layer is evaluated
/// from car-space position and normal only, so it conforms to any body without UVs or per-pixel allocations.
/// </summary>
public sealed partial class CarShade
{
    private static readonly double[] LiveryScale = [1, .75, 1.25, 1.5, 2, .5];
    private static readonly double[] LiveryRot = [0, -15, 15, -30, 30, 45, 90];
    private static readonly double[] LiveryPosX = [0, .08, -.08, .16, -.16];
    private static readonly double[] LiveryPosY = [0, .09, -.09, .18, -.18];
    private static readonly double[] LiveryAlpha = [1, .8, .6, .4, .25];

    private int Vinyl2, Vinyl2Rgb, Decal, DecalRgb, Number, NumberRgb;
    private int PanelHood = -1, PanelRoof = -1, PanelTrunk = -1;
    private double V2Scale = 1, V2Cos = 1, V2Sin, V2Dx, V2Dy, V2Alpha = 1;
    private bool V2Mirror;
    private double DScale = 1, DCos = 1, DSin, DDx, DDy, DAlpha = 1;
    private bool DMirror;
    private double NScale = 1, NCos = 1, NSin, NDx, NDy, NAlpha = 1;
    private bool NMirror;
    private int NumA = -1, NumB = -1;
    // Fitted panel landmarks in the drawn mesh's coordinates.
    private double FitHx, FitDx, FitRx;
    private double DoorCenter, DoorBottom, DoorTop, DoorHalf, CabinFront;

    /// <summary>Reads the livery categories from a look and fits their masks to this car. Called after CarShade.Apply initializes the base fields.</summary>
    public void ApplyLivery(CarFit fit, CarLook look, CarMeshData? source = null)
    {
        double shift = X0 - fit.X0;
        FitHx = fit.Hx + shift;
        FitDx = fit.Dx + shift;
        FitRx = fit.RoofX + shift;

        // Position graphics between the arches and below the window line, in the same
        // padded and lowered coordinates used by the rasterizer.
        double drop = Stance.For(fit, look).Drop;
        DoorCenter = (fit.SkirtX0 + fit.SkirtX1) * .5 + shift;
        DoorHalf = Math.Max(1, (fit.SkirtX1 - fit.SkirtX0) * .48);
        DoorBottom = Math.Max(.12 * H, fit.SillZ - drop + 1.8);
        DoorTop = Math.Min(Belt - 1.0, .52 * H);
        CabinFront = Math.Max(FitHx + .035 * L, fit.SkirtX1 + shift);

        PanelHood = PanelRgb(look, "panelhood");
        PanelRoof = PanelRgb(look, "panelroof");
        PanelTrunk = PanelRgb(look, "paneltrunk");

        Vinyl2 = look["vinyl2"];
        Vinyl2Rgb = SwatchRgb(look, "vinyl2color");
        V2Scale = Pick(LiveryScale, look["vinyl2scale"]);
        double rot = Pick(LiveryRot, look["vinyl2rotate"]) * Math.PI / 180;
        V2Cos = Math.Cos(rot); V2Sin = Math.Sin(rot);
        V2Dx = Pick(LiveryPosX, look["vinyl2x"]);
        V2Dy = Pick(LiveryPosY, look["vinyl2y"]);
        V2Mirror = look["vinyl2mirror"] != 0;
        V2Alpha = Pick(LiveryAlpha, look["vinyl2opacity"]);

        Decal = look["decal"];
        DecalRgb = SwatchRgb(look, "decalcolor");
        DScale = Pick(LiveryScale, look["decalscale"]);
        rot = Pick(LiveryRot, look["decalrotate"]) * Math.PI / 180;
        DCos = Math.Cos(rot); DSin = Math.Sin(rot);
        DDx = Pick(LiveryPosX, look["decalx"]);
        DDy = Pick(LiveryPosY, look["decaly"]);
        DMirror = look["decalmirror"] != 0;
        DAlpha = Pick(LiveryAlpha, look["decalopacity"]);

        Number = look["number"];
        NumberRgb = SwatchRgb(look, "numbercolor");
        NScale = Pick(LiveryScale, look["numberscale"]);
        rot = Pick(LiveryRot, look["numberrotate"]) * Math.PI / 180;
        NCos = Math.Cos(rot); NSin = Math.Sin(rot);
        NDx = Pick(LiveryPosX, look["numberx"]);
        NDy = Pick(LiveryPosY, look["numbery"]);
        NMirror = look["numbermirror"] != 0;
        NAlpha = Pick(LiveryAlpha, look["numberopacity"]);
        if (source != null && (Decal != 0 || Number != 0))
            FitOpenSide(fit, source.Cells, drop);
        FitGraphic(ref DScale, ref DDx, ref DDy, DCos, DSin, .31, .23);
        FitGraphic(ref NScale, ref NDx, ref NDy, NCos, NSin, .22, .16);
        string text = Mods.NumberText(Number);
        NumA = text.Length >= 1 ? text[0] - '0' : -1;
        NumB = text.Length >= 2 ? text[1] - '0' : -1;
    }

    // Open-sided cars may carry a narrow sill below an empty cockpit.
    // Find the continuous band of exterior skin shared by the two sides.
    private void FitOpenSide(CarFit fit, byte[] cells, double drop)
    {
        int lo = (int)Math.Ceiling(DoorBottom + drop), hi = (int)Math.Floor(DoorTop + drop);
        if (hi <= lo + 3) return;
        int x0 = (int)(fit.SkirtX0 * .8 + fit.SkirtX1 * .2);
        int x1 = (int)(fit.SkirtX0 * .2 + fit.SkirtX1 * .8);
        int width = x1 - x0 + 1;
        if (width < 4) return;
        var rows = new byte[width * (hi - lo + 1)];
        var outer = new byte[rows.Length];
        for (int i = 0; i < cells.Length; i += 3)
        {
            int x = cells[i], z = cells[i + 2];
            if (z < lo || z > hi || x < x0 || x > x1) continue;
            double side = cells[i + 1] + .5 - fit.Yc;
            if (Math.Abs(side) < .68 * fit.Hw) continue;
            int index = (z - lo) * width + x - x0;
            rows[index] |= (byte)(side > 0 ? 1 : 2);
            outer[index] = Math.Max(outer[index], (byte)Math.Abs(side));
        }
        for (int z = lo + 4; z <= hi; z++)
        {
            int covered = 0;
            for (int i = 0; i < width; i++)
                if (rows[(z - lo) * width + i] == 3) covered++;
            if (covered >= .70 * width) continue;
            DoorTop = z - drop;
            break;
        }
        // A raised side skirt can split a digit across two vertical panels.
        // Move the whole graphic above a continuous ledge, leaving isolated
        // door handles and badges out of the fit.
        for (int z = lo + 1; z <= DoorTop + drop - 6; z++)
        {
            int ledge = 0;
            for (int i = (z - lo) * width; i < (z - lo + 1) * width; i++)
                if (rows[i] == 3 && rows[i - width] == 3 && outer[i - width] >= outer[i] + 2)
                    ledge++;
            if (ledge >= .55 * width) DoorBottom = z + .5 - drop;
        }
    }

    // Reserve space for the *rotated* graphic, then map the position controls
    // into the remaining travel. Clipping the pixels alone cuts digits in half.
    private void FitGraphic(ref double scale, ref double x, ref double y, double cos, double sin, double w, double h)
    {
        double rx = Math.Abs(cos) * w + Math.Abs(sin) * h;
        double ry = Math.Abs(sin) * w + Math.Abs(cos) * h;
        double half = Math.Max(.5, (DoorTop - DoorBottom) * .5);
        double limit = Math.Min(DoorHalf / rx, half / ry) / H;
        scale = Math.Min(scale, limit * (.55 + .20 * scale));
        x *= Math.Min(1, Math.Max(0, DoorHalf - scale * H * rx) / (.16 * L));
        y *= Math.Max(0, half - scale * H * ry) / (.18 * H);
    }

    private static int PanelRgb(CarLook look, string id)
    {
        var c = Mods.Get(id);
        int o = look[c];
        return o > 0 ? c.Options[o].Rgb : -1;
    }

    private static int SwatchRgb(CarLook look, string id)
    {
        var c = Mods.Get(id);
        int rgb = c.Options[look[c]].Rgb;
        return rgb < 0 ? look[Mods.Get("paint")] : rgb;
    }

    private static double Pick(double[] values, int option) => values[Math.Clamp(option, 0, values.Length - 1)];

    /// <summary>The final body colour of one pixel before finish shading. Position and normal are car space.</summary>
    public int LiveryRgb(double x, double y, double z, double nx, double ny, double nz) =>
        DoorGraphic(PanelLayers(x, y, z, nx, ny, nz), x, y, z, nx, ny, nz);

    private int PanelLayers(double x, double y, double z, double nx, double ny, double nz)
    {
        int rgb = Paint;
        if (AboveBeltGlass(x, z, nx, ny, nz)) return rgb;
        if ((PanelHood >= 0 || PanelRoof >= 0 || PanelTrunk >= 0) && nz > .3)
        {
            int panel = -1;
            if (PanelHood >= 0 && x >= FitHx - .5) panel = PanelHood;
            else if (PanelRoof >= 0 && x >= FitRx - .5 && x <= FitHx + .5) panel = PanelRoof;
            else if (PanelTrunk >= 0 && x <= FitDx + .5) panel = PanelTrunk;
            if (panel >= 0) rgb = MixRgb(rgb, panel, Smooth(.3, .62, nz));
        }
        if (Vinyl > 0 && Pattern(x, y, z, nx, ny, nz)) rgb = VinylRgb;

        if (Vinyl2 > 0 && SurfaceQr(x, y, z, nx, ny, nz, out double q, out double r, out int face))
        {
            if (face != 0 || SideBand(z))
            {
                Transform(ref q, ref r, V2Scale, V2Cos, V2Sin, V2Dx, V2Dy, V2Mirror);
                if (SecondPattern(Vinyl2, q, r, face)) rgb = MixRgb(rgb, Vinyl2Rgb, V2Alpha);
            }
        }
        return rgb;
    }

    // Graphics can cover a baked-in factory race number on the exterior door,
    // even when the contrasting print fails the body-paint colour test.
    private int DoorGraphic(int rgb, double x, double y, double z, double nx, double ny, double nz)
    {
        double q, r;
        if (Decal > 0 && SideQr(x, y, z, nx, ny, nz, out q, out r))
        {
            // Keep decals a tidy graphic on the panel: never a giant patch spanning the whole flank.
            Transform(ref q, ref r, DScale, DCos, DSin, DDx, DDy, DMirror);
            if (DecalHit(Decal, q, r)) rgb = MixRgb(rgb, DecalRgb, DAlpha);
            else if (Math.Abs(q) <= .31 && Math.Abs(r) <= .23 &&
                (DecalHit(Decal, q - .01, r) || DecalHit(Decal, q + .01, r) ||
                 DecalHit(Decal, q, r - .01) || DecalHit(Decal, q, r + .01)))
                rgb = MixRgb(rgb, Contrast(DecalRgb), .78 * DAlpha);
        }
        if (Number > 0 && NumA >= 0 && SideQr(x, y, z, nx, ny, nz, out q, out r))
        {
            Transform(ref q, ref r, NScale, NCos, NSin, NDx, NDy, NMirror);
            // Give the number a contrasting backing over baked lettering.
            // Its border shares the glyph transform, opacity and door mask.
            q -= .105 * r;
            double dx = (NumB >= 0 ? .203 : .113) - Math.Abs(q), dy = .16 - Math.Abs(r);
            double edge = Math.Min(Math.Min(dx, dy), (dx + dy - .025) * .707);
            if (edge >= 0)
            {
                int ink = edge < .009 || NumberHit(q, r) ? NumberRgb : Contrast(NumberRgb);
                rgb = MixRgb(rgb, ink, NAlpha);
            }
        }
        return rgb;
    }

    // Some imported meshes paint bright reflections directly into the door texture.
    // Conservatively exclude the side glass and both sloping windscreens from every layer.
    private bool AboveBeltGlass(double x, double z, double nx, double ny, double nz) =>
        z > DoorTop && x >= X0 + .025 * L && x <= CabinFront &&
        (Math.Abs(ny) > .48 || Math.Abs(nx) > .28 && nz < .9);

    private bool SideBand(double z)
    {
        double t = z / H;
        return t > .1 && t < .88;
    }

    /// <summary>Centred, height-normalised surface coordinates per face: 0 side, 1 top, 2 end. Mirrored across the centreline.</summary>
    private bool SurfaceQr(double x, double y, double z, double nx, double ny, double nz, out double q, out double r, out int face)
    {
        bool top = nz > .55, end = !top && Math.Abs(nx) > Math.Abs(ny);
        if (top)
        {
            q = (x - X0 - .5 * L) / H;
            r = (y - Yc) / H;
            face = 1;
            return true;
        }
        if (end)
        {
            q = (y - Yc) / H;
            r = z / H - .46;
            face = 2;
            return true;
        }
        q = (x - X0 - .5 * L) / H;
        if (y < Yc) q = -q;
        r = z / H - .46;
        face = 0;
        return true;
    }

    /// <summary>Side-face coordinates (q along the car, r up), mirrored across the car's centreline so both flanks read outward.</summary>
    private bool SideQr(double x, double y, double z, double nx, double ny, double nz, out double q, out double r)
    {
        bool top = nz > .55, end = !top && Math.Abs(nx) > Math.Abs(ny);
        q = r = 0;
        if (top || end || Math.Abs(y - Yc) < .68 * Hw) return false;
        if (z < DoorBottom || z > DoorTop || Math.Abs(x - DoorCenter) > DoorHalf) return false;
        q = (x - DoorCenter) / H;
        if (y < Yc) q = -q;
        r = (z - (DoorTop + DoorBottom) * .5) / H;
        return true;
    }

    private void Transform(ref double q, ref double r, double scale, double cos, double sin, double dx, double dy, bool mirror)
    {
        double aspect = L / H;
        q -= dx * aspect;
        r -= dy;
        if (mirror) q = -q;
        q /= scale;
        r /= scale;
        double tq = q * cos - r * sin;
        r = q * sin + r * cos;
        q = tq;
    }

    private bool SecondPattern(int style, double q, double r, int face)
    {
        switch (style)
        {
            case 1: return Math.Abs(Math.Abs(r) - .13) < .045; // twin lengthwise stripes
            case 2: return Math.Abs(r) < .085; // centre band
            case 3: return Math.Abs(r) < .06 || Math.Abs(Math.Abs(r) - .18) < .032; // trident bands
            case 4: return Math.Abs(q + r * .9 - .05) < .075; // diagonal slash
            case 5: return Math.Abs(r - .12 * Math.Sin(q * 8)) < .05; // chevron wave
            case 6: // polka dots
            {
                double u = Frac(q * 3.2) - .5, v = Frac(r * 3.2) - .5;
                return u * u + v * v < .055;
            }
            case 7: // overlapping scale arcs
            {
                double u = Frac(q * 4) - .5, v = Frac(r * 4) - .5;
                double ring = u * u + v * v;
                return ring < .2 && ring > .09;
            }
            case 8: return Noise(q * 4.5 + 3.1, r * 4.5, 1.7) > .55; // camo blobs
            case 9: return Noise(q * 11, r * 11, 2.3) > .67; // splatter
            case 10: // hex mesh lines
            {
                double a = q / .22, c = r / .2 + (Math.Floor(a) % 2 == 0 ? .5 : 0);
                return Frac(a) < .16 || Math.Abs(Frac(c) - .5) > .37;
            }
            case 11: return r > -.4 && r < .34 && q > .1 + .2 * Tri(r * 6 + q * 1.5); // flames from the nose
            case 12: return Math.Abs(r - .1 * Math.Sin(q * 10)) < .042; // wave pinstripe
            case 13: return q < -.35 && Math.Abs(r) < .3; // rear quarter panel
            case 14: // sunburst rays
            {
                double rr = q * q + r * r;
                if (rr > .36 * .36 || rr < .01) return false;
                return Frac(Math.Atan2(r, q) / Math.PI * 5 + .5) < .5;
            }
            default: // fade speckle toward the sill
            {
                if (r > .12) return false;
                double k = Math.Clamp((.14 - r) * 2.2, 0, .85);
                return Hash(Math.Floor(q * 7), Math.Floor(r * 9), 1.3) < k;
            }
        }
    }

    private bool DecalHit(int style, double q, double r)
    {
        switch (style)
        {
            case 1: // star
            {
                double rr = q * q + r * r;
                if (rr > .055) return false;
                double a = Math.Atan2(r, q);
                double rad = .075 + .14 * Tri(a * 5 / (2 * Math.PI) + .5);
                return rr < rad * rad;
            }
            case 2: return Math.Abs(q) * .72 + Math.Abs(r) < .2; // diamond
            case 3: // crown
            {
                double u = Math.Abs(q);
                if (r < -.16 || r > .2 || u > .24) return false;
                if (r < -.10) return u < .18 && r < -.12;
                if (u > .18 + (r + .10) * .20) return false;
                return r < Math.Max(.20 - 1.58 * u, 1.16 * u - .11)
                    && Math.Abs(r + .045) + Math.Abs(u - .095) >= .032;
            }
            case 4: // bolt
            {
                if (Math.Abs(q) > .16 || Math.Abs(r) > .22) return false;
                double edge = .38 * r + (r > 0 ? -.035 : .035);
                return Math.Abs(q - edge) < .055 + .04 * (1 - Math.Abs(r) / .22);
            }
            case 5: return Math.Abs(q) < .28 && (Math.Abs(r) < .045 || Math.Abs(Math.Abs(r) - .13) < .045); // triple bars
            case 6: // ring
            {
                double rr = q * q + r * r;
                return rr < .05 && rr > .022;
            }
            case 7: // wing
            {
                double u = Math.Abs(q);
                if (u > .30) return false;
                double v = r - .42 * u;
                return v is > -.015 and < .052
                    || u < .236 && v is > -.10 and < -.041
                    || u < .153 && v is > -.177 and < -.125;
            }
            case 8: // chevrons
            {
                if (Math.Abs(r) > .22 || Math.Abs(q) > .26) return false;
                double f = (q + Math.Abs(r) * .75) * 3.2 + .5;
                return Frac(f) < .34;
            }
            default: // crest shield
            {
                if (r < -.2 || r > .2) return false;
                double half = r > 0 ? .2 - r * .45 : .2 + r * .35;
                if (Math.Abs(q) > half) return false;
                return !(Math.Abs(q) < half - .04 && Math.Abs(r) < .165) || Math.Abs(r) > .13;
            }
        }
    }

    private static int Contrast(int rgb) =>
        .3 * (rgb >> 16) + .59 * (rgb >> 8 & 255) + .11 * (rgb & 255) > 135 ? 0x12171e : 0xf6f5ed;

    // Vector strokes in a unit box keep diagonals and chamfered corners
    // smooth when the race plate is rotated or viewed from close up.
    private bool NumberHit(double q, double r)
    {
        bool second = NumB >= 0 && q > 0;
        int digit = second ? NumB : NumA;
        double centre = NumB < 0 ? 0 : second ? .089 : -.089;
        double x = .5 + (q - centre) / .15, y = .5 - r / .247;
        if (x < 0 || x > 1 || y < 0 || y > 1) return false;
        if (digit == 1) return x is > .38 and < .72 || y < .32 && Math.Abs(y + .55 * x - .33) < .115;
        if (digit == 7) return y < .18 || Math.Abs(x + .65 * y - .96) < .165;
        if (digit == 4) return x is > .53 and < .82 || y is > .55 and < .72
            || y <= .55 && Math.Abs(x + .76 * y - .54) < .148;
        if (Math.Min(x, 1 - x) + 1.6 * Math.Min(y, 1 - y) < .145) return false;
        if (y < .175 || y > .825) return true;
        if (Math.Abs(y - .5) < .082 && digit != 0) return true;
        if (x < .29) return y < .5 ? digit is 0 or 5 or 6 or 8 or 9 : digit is 0 or 2 or 6 or 8;
        return x > .71 && (y < .5 ? digit is not (5 or 6) : digit != 2);
    }

    private static int MixRgb(int under, int over, double k)
    {
        if (k >= .999) return over;
        k = Math.Clamp(k, 0, 1);
        double r = ((under >> 16) & 255) * (1 - k) + ((over >> 16) & 255) * k;
        double g = ((under >> 8) & 255) * (1 - k) + ((over >> 8) & 255) * k;
        double b = (under & 255) * (1 - k) + (over & 255) * k;
        return ((int)Math.Round(r) << 16) | ((int)Math.Round(g) << 8) | (int)Math.Round(b);
    }
}
