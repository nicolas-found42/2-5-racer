using Racer.Core;

namespace Racer.Game.Render;

/// <summary>
/// Per-pixel customization: paint colour and finish, vinyl patterns, window tint and lamp tint. Every pattern is a
/// function of the pixel's car-space position, scaled by the car's own measured length, width and height, so it
/// wraps any body without per-car artwork. Body pixels are the paintable ones that match the factory colour.
/// </summary>
public sealed partial class CarShade
{
    public int Paint, Factory, Finish, Vinyl, VinylRgb, Tint, TintRgb, Head, HeadRgb, Tail, TailRgb, HeadCover, TailCover, Neon, Smoke;
    /// <summary>Car-space frame in the drawn mesh's coordinates (after padding and lowering).</summary>
    public double X0, X1, Yc, Hw, H, Belt;
    public double Nz, Hz, Tz, Tt;

    public static CarModel Apply(CarModel model, CarFit fit, CarLook look, int body, int pad, CarMeshData? source = null)
    {
        double drop = Stance.For(fit, look).Drop;
        var s = new CarShade
        {
            Paint = body, Factory = model.Spec.Factory, Finish = look["finish"], Vinyl = look["vinyl"], VinylRgb = Mods.Get("vinylcolor").Options[look["vinylcolor"]].Rgb,
            Tint = look["tint"], TintRgb = Mods.Get("tint").Options[look["tint"]].Rgb,
            Head = look["headlights"], HeadRgb = Mods.Get("headlights").Options[look["headlights"]].Rgb,
            Tail = look["taillights"], TailRgb = Mods.Get("taillights").Options[look["taillights"]].Rgb,
            HeadCover = look.Build?.At("front") == null && look.Build != null ? 0 : Mods.ById.TryGetValue("headlightcovers", out var hc) ? look[hc] : 0,
            TailCover = look.Build?.At("rear") == null && look.Build != null ? 0 : Mods.ById.TryGetValue("tailcovers", out var tc) ? look[tc] : 0,
            Neon = look["neon"] > 0 ? Mods.Get("neon").Options[look["neon"]].Rgb : -1,
            Smoke = Mods.Get("smoke").Options[look["smoke"]].Rgb,
            X0 = fit.X0 + pad, X1 = fit.X1 + pad, Yc = fit.Yc + pad, Hw = Math.Max(1, fit.Hw), H = Math.Max(1, fit.H) - drop * 0.5,
            // Beltline sits at the lower of cowl and rear-deck heights. Hatchbacks report their
            // tailgate top in DeckZ, which would otherwise push the window zone up into the roof.
            Belt = Math.Min(fit.HoodZ, fit.DeckZ) - drop - 1,
            Nz = fit.NoseZ - drop, Hz = fit.HoodZ - drop, Tz = fit.TailZ - drop, Tt = fit.TailTop - drop,
        };
        s.ApplyLivery(fit, look, source);
        s._work = look.Build;
        return new CarModel
        {
            Spec = model.Spec, Name = model.Name + "~" + look.Key, Tint = model.Tint, Paint = body, Shade = s,
            Outlets = model.Outlets, Sx = model.Sx, Sy = model.Sy, Sz = model.Sz, WorldScale = model.WorldScale, Sw = model.Sw, Sh = model.Sh, N = model.N,
        };
    }

    private double L => Math.Max(1, X1 - X0);

    /// <summary>Whether a sample is part of a headlamp or a tail lamp, judged by its colour and by where on the car it is.</summary>
    internal (bool Head, bool Tail) Lamps(double r, double g, double b, bool body, bool glass, double x, double y, double z, double nx, double nz)
    {
        double side = Math.Abs(y - Yc), max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        // Bound both the lens material and the housing. A pale bonnet or red rear quarter
        // can share the lamp colour, so colour alone cannot decide which samples get film.
        bool nose = x >= X1 - .105 * L, rear = x <= X0 + .09 * L;
        bool corner = side > Hw * .48 && side < Hw * .94 && z < Belt + .5;
        // A baked lens can share the paint material. Restrict that fallback to
        // the reflector itself, away from the bonnet and the inner grille.
        double lensY = (side / Math.Max(1, Hw) - .74) / .16, lensZ = (z - .80 * Hz) / 1.6;
        bool headLamp = nose && corner && z > Nz + .26 * (Hz - Nz) && nx > .22 && nz < .83
            && (glass || !body && max - min < 90 && max > 26
                || nx > .62 && lensY * lensY + lensZ * lensZ < 1);
        bool tailLamp = rear && corner && z > Tz + .32 * (Math.Min(Tt, Belt) - Tz) && nx < -.26
            && (glass || !body && (r > 1.3 * g && r > 1.3 * b || max > 95 && max - min < 60)
                || !body && Math.Abs(z - .84 * Belt) < 1.8 && nx < -.64);
        return (headLamp, tailLamp);
    }

    /// <summary>Whether a sample is window glass drawn into the body's texture.</summary>
    internal bool PaintedGlass(double x, double y, double z, double nx, double ny, double nz, double lum) => IsWindowPixel(x, y, z, nx, ny, nz, lum);

    /// <summary>Recolours one sample. Position and normal are car space; eye is how squarely the surface faces the camera.</summary>
    public void Pixel(byte[] px, int o, bool body, bool glass, double x, double y, double z, double nx, double ny, double nz, double eye, bool part = false)
    {
        double r = px[o], g = px[o + 1], b = px[o + 2];
        double lum = .3 * r + .59 * g + .11 * b;
        double side = Math.Abs(y - Yc);
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        bool nose = x >= X1 - .105 * L, rear = x <= X0 + .09 * L;
        var (headLamp, tailLamp) = Lamps(r, g, b, body, glass, x, y, z, nx, nz);
        bool head = !part && (Head > 0 || HeadCover > 0) && headLamp;
        bool tail = !part && (Tail > 0 || TailCover > 0) && tailLamp;
        if (head || tail)
        {
            ApplyLamp(px, o, r, g, b, lum, x, y, z, head, head ? Head : Tail, head ? HeadRgb : TailRgb, head ? HeadCover : TailCover);
            return;
        }
        // Preserve the factory lamp texture under a repaint. A few headlight
        // textures are tagged as paint, including the reflective silver housing.
        if (!part && body && (headLamp || tailLamp)) return;
        // A cool, nearly neutral reflection can share the palette of a
        // dark shell. Saturated paint and bright door frames still take colour.
        bool reflection = max - min < 42 && (lum < 94 || b >= r + 2 && g >= r);
        bool painted = body && !glass && (part || !IsWindowPixel(x, y, z, nx, ny, nz, lum, reflection));
        if (painted)
        {
            int rgb = _work == null ? PanelLayers(x, y, z, nx, ny, nz)
                : WorkshopRgb(LiveryRgb(x, y, z, nx, ny, nz), x, y, z, ny, nz);
            if (rgb == Factory && Finish == 0) NeonWash(px, o, z);
            else
            {
                double lt = rgb == Factory ? lum / Math.Max(1, .3 * (Factory >> 16) + .59 * ((Factory >> 8) & 255) + .11 * (Factory & 255)) : .38 + lum / 255;
                Finished(px, o, rgb, lt, eye, x, y, z);
            }
        }
        // Lay ink over the finished panel. Factory racing graphics baked into
        // the texture must not cut holes or dark stripes through a new number.
        if (!glass && !part && _work == null && (Decal > 0 || Number > 0) && Math.Abs(ny) > .6)
        {
            int original = px[o] << 16 | px[o + 1] << 8 | px[o + 2];
            int marked = DoorGraphic(original, x, y, z, nx, ny, nz);
            if (marked != original)
            {
                px[o] = (byte)(marked >> 16);
                px[o + 1] = (byte)(marked >> 8);
                px[o + 2] = (byte)marked;
                return;
            }
        }
        if (painted) return;
        if (glass && _work != null && Math.Abs(ny) > .5 && _work.At(y > Yc ? "lg" : "rg") == null)
        {
            (r, g, b) = (15, 20, 23); (px[o], px[o + 1], px[o + 2]) = ((byte)15, (byte)20, (byte)23);
            lum = .3 * r + .59 * g + .11 * b;
        }
        else if (glass && _work != null && Math.Abs(ny) > .5 && _work.At(y > Yc ? "lg" : "rg") is { Color: > 0 } pane)
        {
            r = pane.Color >> 17; g = (pane.Color >> 9) & 127; b = (pane.Color & 255) / 2;
            (px[o], px[o + 1], px[o + 2]) = ((byte)r, (byte)g, (byte)b);
            lum = .3 * r + .59 * g + .11 * b;
        }
        if (Tint > 0 && (glass || (!part && IsWindowPixel(x, y, z, nx, ny, nz, lum))) && !(glass && z < Belt && (nose || rear)))
        {
            if (Tint == 8) // mirror film: reflective blue-grey rather than flat white
            {
                double l = Math.Min(70, lum * .55);
                double sheen = glass ? Math.Max(0, lum - 60) * .35 : 0;
                px[o] = Pixels.Clamp8(r * .34 + 48 + l * .72 + sheen);
                px[o + 1] = Pixels.Clamp8(g * .34 + 60 + l * .82 + sheen);
                px[o + 2] = Pixels.Clamp8(b * .34 + 76 + l * .94 + sheen);
            }
            else
            {
                double k = Tint switch { 1 => .34, 2 => .58, 3 => .84, _ => .50 };
                double tr = (TintRgb >> 16) & 255, tg = (TintRgb >> 8) & 255, tb = TintRgb & 255;
                double shade = .42 + .58 * Math.Min(1.2, lum / 130.0);
                double sheen = glass ? Math.Max(0, lum - 70) * .32 : 0;
                px[o] = Pixels.Clamp8(r * (1 - k) + tr * shade * k + sheen);
                px[o + 1] = Pixels.Clamp8(g * (1 - k) + tg * shade * k + sheen);
                px[o + 2] = Pixels.Clamp8(b * (1 - k) + tb * shade * k + sheen);
            }
        }
    }

    /// <summary>Lamp tint and fitted lens film (clear/yellow/smoked/blackout/carbon eyelid) applied only to lens texels.</summary>
    private void ApplyLamp(byte[] px, int o, double r, double g, double b, double lum, double x, double y, double z, bool front, int tint, int tintRgb, int cover)
    {
        double cr = r, cg = g, cb = b;
        if (tint > 0)
        {
            double tr = (tintRgb >> 16) & 255, tg = (tintRgb >> 8) & 255, tb = tintRgb & 255;
            bool pale = tr > 170 && tg > 170 && tb > 170;
            if (pale)
            {
                // Clear/translucent lens: brighten while keeping the original lens detail and hue.
                cr = r * .84 + 50;
                cg = g * .82 + 38;
                cb = b * .82 + 40;
            }
            else
            {
                // Preserve the reflector and the dark divisions in the lens.
                // The brightest glints are reflections on top of the film.
                double glint = Smooth(125, 220, lum);
                double film = .57 - .32 * glint;
                double l = Math.Min(1.2, lum / 145);
                cr = r * (1 - film) + tr * l * film;
                cg = g * (1 - film) + tg * l * film;
                cb = b * (1 - film) + tb * l * film;
            }
        }
        if (cover > 0)
        {
            if (cover == 5)
            {
                bool lid = front
                    ? z > Nz + Math.Min(.58 * Math.Max(1, Hz - Nz), 9.0)
                    : z > Tz + Math.Min(.50 * Math.Max(1, Tt - Tz), 7.0);
                if (lid) { cr = cr * .18 + 0x24 * .60; cg = cg * .18 + 0x29 * .60; cb = cb * .18 + 0x32 * .60; }
                else { cr *= .84; cg *= .84; cb *= .84; }
            }
            else if (front)
            {
                switch (cover)
                {
                    case 1: cr = cr * .78 + 18; cg = cg * .86 + 22; cb = cb * .96 + 30; break; // clear
                    case 2: cr = cr * .94 + 26; cg = cg * .82 + 14; cb = cb * .26; break; // yellow film
                    case 3: cr = cr * .46 + 12; cg = cg * .48 + 14; cb = cb * .54 + 18; break; // smoked
                    default: cr = cr * .34 + 8; cg = cg * .34 + 8; cb = cb * .34 + 10; break; // smoked blackout
                }
            }
            else
            {
                switch (cover)
                {
                    case 1: cr = cr * .70 + 34; cg = cg * .62 + 26; cb = cb * .62 + 28; break; // clear/pale
                    case 2: cr = cr * .48 + 12; cg = cg * .48 + 13; cb = cb * .52 + 16; break; // smoked
                    case 3: cr = cr * .92 + 26; cg = cg * .36 + 4; cb = cb * .36 + 6; break; // red
                    default: cr = cr * .34 + 8; cg = cg * .34 + 8; cb = cb * .34 + 10; break; // smoked blackout
                }
            }
        }
        px[o] = Pixels.Clamp8(cr);
        px[o + 1] = Pixels.Clamp8(cg);
        px[o + 2] = Pixels.Clamp8(cb);
    }

    /// <summary>
    /// Identify baked window texels on paintable faces. Many cars mix dedicated glass faces with textures
    /// that paint windows inside the body map; this geometric guard keeps paint, vinyl, decals and numbers off them.
    /// </summary>
    private bool IsWindowPixel(double x, double y, double z, double nx, double ny, double nz, double lum, bool protectReflections = false)
    {
        if (z <= Belt + 0.5 || z > H + 1.5) return false;
        if (nz > 0.84 && Math.Abs(nx) < 0.28) return false; // flat roof panel, not sloped windshield glass
        double factoryLum = .3 * (Factory >> 16) + .59 * ((Factory >> 8) & 255) + .11 * (Factory & 255);
        double cut = Math.Max(16, .68 * factoryLum);
        // Bright reflections baked into the side panes and windscreen can
        // pass the factory paint test. Keep the roof and sill paintable.
        double cabinRear = FitRx - 3.5, cabinFront = FitHx + 3.0;
        // Excluding paint here must not apply window tint to the pillars.
        if (protectReflections && x > cabinRear && x < CabinFront && z < H - 1 &&
            (Math.Abs(ny) > .55 || nx > .32 && nz > .08)) return true;
        if (lum > cut) return false;
        if (x > cabinRear && x < cabinFront) return true;
        // Rear hatch glass can sit behind the measured roof trailing edge.
        if (x > X0 + 1 && x <= cabinRear && nx < -0.18 && nz > 0.08) return true;
        return false;
    }

    private void Finished(byte[] px, int o, int rgb, double lt, double eye, double x, double y, double z)
    {
        double r = (rgb >> 16) & 255, g = (rgb >> 8) & 255, b = rgb & 255, add = 0;
        double grazing = 1 - Math.Clamp(eye, 0, 1);
        switch (Finish)
        {
            case 1: // metallic: fine flake grain and sparse glints
            {
                // Flake: a soft grain at a third of a voxel and a rare glint, both brighter where the panel faces the light.
                double h = Hash(x * 3.1, y * 3.1, z * 3.1);
                lt = lt * (.97 + .06 * h) + .08 * Math.Max(0, lt - .8);
                add = 3 + 8 * h;
                if (h > .985) add += 45 * Math.Clamp(lt - .5, 0, 1);
                break;
            }
            case 2: // pearl: a lighter, hue-shifted sheen at grazing angles
                (r, g, b) = Mix((r, g, b), Rotate((r, g, b), .1, 1.25), grazing * grazing);
                lt *= .95 + .1 * Hash(x * 2, y * 2, z * 2);
                break;
            case 3: lt = .55 + .35 * Math.Min(1, lt); break; // matte: flat, no highlight
            case 4: lt = .5 + .55 * Math.Min(1.1, lt); break; // satin: soft highlight
            case 5: // chrome: mirror contrast from the reflected sky and sun
            {
                double k = Math.Clamp((lt - .45) / .9, 0, 1);
                k = k * k * (3 - 2 * k);
                lt = .18 + 1.25 * k;
                add = 55 * k * k;
                break;
            }
            case 6: // candy: deep saturated shadows and a bright core
                (r, g, b) = Saturate((r, g, b), 1.35);
                lt = Math.Pow(Math.Max(0, lt), 1.7) * 1.08;
                break;
            case 7: // colour shift: the hue swings with viewing angle
                (r, g, b) = Rotate((r, g, b), .08 + grazing * .45, 1.05);
                break;
        }
        px[o] = Pixels.Clamp8(r * lt + add);
        px[o + 1] = Pixels.Clamp8(g * lt + add);
        px[o + 2] = Pixels.Clamp8(b * lt + add);
        NeonWash(px, o, z);
    }

    /// <summary>Underglow lighting the lower body surfaces: strongest at the sills, fading up toward the belt.</summary>
    private void NeonWash(byte[] px, int o, double z)
    {
        if (Neon < 0) return;
        double t = (z - H * 0.02) / (H * 0.30);
        if (t >= 1 || t <= -0.35) return;
        double f = t <= 0 ? 1 : Math.Pow(1 - t, 1.8);
        f *= .38;
        double nr = (Neon >> 16) & 255, ng = (Neon >> 8) & 255, nb = Neon & 255;
        px[o] = Pixels.Clamp8(px[o] * (1 - f * 0.55) + nr * f);
        px[o + 1] = Pixels.Clamp8(px[o + 1] * (1 - f * 0.55) + ng * f);
        px[o + 2] = Pixels.Clamp8(px[o + 2] * (1 - f * 0.55) + nb * f);
    }

    /// <summary>True where the vinyl covers this point. u runs tail to nose, s across, t up; faces pick top, side or end mapping.</summary>
    public bool Pattern(double x, double y, double z, double nx, double ny, double nz)
    {
        double u = (x - X0) / L, s = (y - Yc) / Hw, t = z / H;
        bool top = nz > .55, end = !top && Math.Abs(nx) > Math.Abs(ny), sideFace = !top && !end;
        double aspect = L / H;
        switch (Vinyl)
        {
            case 1: return (top || end) && Math.Abs(s) is > .07 and < .27;
            case 2: return (top || end) && s is > .12 and < .42;
            case 3: return sideFace && t is > .36 and < .47 && u is > .06 and < .94;
            case 4: return sideFace && Math.Abs(z - Math.Min(.6 * H, DoorTop - 1.2)) < .015 * Math.Max(60, H) && u is > .05 and < .95;
            case 5: // flames licking back from the nose along the sides and over the hood
                if (sideFace) return t is > .14 and < .64 && u > .46 + .26 * Tri(t * 5.5 + u * 1.5);
                return top && u > .78 + .1 * Tri(s * 3.2);
            case 6: // tribal blades along the flank
                if (!sideFace) return false;
                { double f = Frac(u * 5 + .2); return Math.Abs(t - .44) < .14 * (1 - f) && u is > .1 and < .92; }
            case 7: return sideFace && t is > .12 and < .28 && ((int)Math.Floor(u * aspect * 6) + (int)Math.Floor(t * 12)) % 2 == 0;
            case 8: return sideFace ? t < .4 : end && t < .4;
            case 9: return Hash(x, y, z) < Smooth(.25, .95, 1 - u) * (top ? .6 : 1);
            case 10: return Noise(x / 9, y / 9, z / 9) > .55;
            case 11: return Noise(x / 3.2, y / 3.2, z / 3.2) > .72;
            case 12: // hex mesh lines
            {
                double a = x, c = sideFace ? z : y;
                double q = a / 5.2, rr = c / 4.5 + (Math.Floor(q) % 2 == 0 ? .5 : 0);
                return Frac(q) < .14 || Math.Abs(Frac(rr) - .5) > .4;
            }
            case 13: return sideFace && Math.Abs(t - (.45 + .13 * (Tri(u * 7) - .5))) < .045 && u is > .08 and < .92;
            case 14: return sideFace && u > .7 && t is > .2 and < .5 && Frac(u * aspect * 3) < (.5 - t) / .3;
            case 15: { double du = (u - .5) * aspect, dt = t - .45; return sideFace && du * du + dt * dt < .065; }
            case 16: return sideFace && u > .25 && Math.Abs(t - .47) < .03 + .16 * (u - .25) / .75 && Math.Abs(t - .47) > .16 * (u - .25) / .75 - .03;
            case 17:
            {
                if (!sideFace) return false;
                for (int i = 0; i < 3; i++)
                    if (Math.Abs(t - (.35 + .07 * i)) < .014 && u > .18 + .12 * i && u < .82) return true;
                return false;
            }
        }
        return false;
    }

    private static double Frac(double v) => v - Math.Floor(v);
    private static double Tri(double v) => Math.Abs(Frac(v) * 2 - 1);
    private static double Smooth(double a, double b, double v) { double k = Math.Clamp((v - a) / (b - a), 0, 1); return k * k * (3 - 2 * k); }

    /// <summary>A fixed pseudo-random value in [0, 1) for a lattice point.</summary>
    public static double Hash(double x, double y, double z)
    {
        unchecked
        {
            uint h = (uint)(int)Math.Floor(x) * 73856093u ^ (uint)(int)Math.Floor(y) * 19349663u ^ (uint)(int)Math.Floor(z) * 83492791u;
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h & 0xffffff) / (double)0x1000000;
        }
    }

    /// <summary>Smooth value noise in [0, 1].</summary>
    public static double Noise(double x, double y, double z)
    {
        double fx = Math.Floor(x), fy = Math.Floor(y), fz = Math.Floor(z);
        double tx = x - fx, ty = y - fy, tz = z - fz;
        tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty); tz = tz * tz * (3 - 2 * tz);
        double Lerp(double a, double b, double k) => a + (b - a) * k;
        double c(int i, int j, int k) => Hash(fx + i, fy + j, fz + k);
        return Lerp(Lerp(Lerp(c(0, 0, 0), c(1, 0, 0), tx), Lerp(c(0, 1, 0), c(1, 1, 0), tx), ty),
            Lerp(Lerp(c(0, 0, 1), c(1, 0, 1), tx), Lerp(c(0, 1, 1), c(1, 1, 1), tx), ty), tz);
    }

    private static (double, double, double) Mix((double R, double G, double B) a, (double R, double G, double B) b, double k) =>
        (a.R + (b.R - a.R) * k, a.G + (b.G - a.G) * k, a.B + (b.B - a.B) * k);

    private static (double, double, double) Saturate((double R, double G, double B) c, double k)
    {
        double l = .3 * c.R + .59 * c.G + .11 * c.B;
        return (Math.Max(0, l + (c.R - l) * k), Math.Max(0, l + (c.G - l) * k), Math.Max(0, l + (c.B - l) * k));
    }

    /// <summary>Rotates hue by turns (0..1) around the grey axis and scales brightness.</summary>
    private static (double, double, double) Rotate((double R, double G, double B) c, double turns, double bright)
    {
        double a = turns * Math.PI * 2, cos = Math.Cos(a), sin = Math.Sin(a), k = 1 / 3.0, sq = Math.Sqrt(k);
        double m0 = cos + (1 - cos) * k, m1 = k * (1 - cos) - sq * sin, m2 = k * (1 - cos) + sq * sin;
        return (Math.Max(0, (c.R * m0 + c.G * m1 + c.B * m2) * bright), Math.Max(0, (c.R * m2 + c.G * m0 + c.B * m1) * bright), Math.Max(0, (c.R * m1 + c.G * m2 + c.B * m0) * bright));
    }
}
