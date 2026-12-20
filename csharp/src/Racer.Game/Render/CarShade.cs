using Racer.Core;

namespace Racer.Game.Render;

/// <summary>
/// Per-pixel customization: paint colour and finish, vinyl patterns, window tint and lamp tint. Every pattern is a
/// function of the pixel's car-space position, scaled by the car's own measured length, width and height, so it
/// wraps any body without per-car artwork. Body pixels are the paintable ones that match the factory colour.
/// </summary>
public sealed partial class CarShade
{
    public int Paint, Factory, Finish, Vinyl, VinylRgb, Tint, TintRgb, Head, HeadRgb, Tail, TailRgb, Neon, Smoke;
    /// <summary>Car-space frame in the drawn mesh's coordinates (after padding and lowering).</summary>
    public double X0, X1, Yc, Hw, H, Belt;

    public static CarModel Apply(CarModel model, CarFit fit, CarLook look, int body, int pad)
    {
        double drop = Stance.For(fit, look).Drop;
        var s = new CarShade
        {
            Paint = body, Factory = model.Spec.Factory, Finish = look["finish"], Vinyl = look["vinyl"], VinylRgb = Mods.Get("vinylcolor").Options[look["vinylcolor"]].Rgb,
            Tint = look["tint"], TintRgb = Mods.Get("tint").Options[look["tint"]].Rgb,
            Head = look["headlights"], HeadRgb = Mods.Get("headlights").Options[look["headlights"]].Rgb,
            Tail = look["taillights"], TailRgb = Mods.Get("taillights").Options[look["taillights"]].Rgb,
            Neon = look["neon"] > 0 ? Mods.Get("neon").Options[look["neon"]].Rgb : -1,
            Smoke = Mods.Get("smoke").Options[look["smoke"]].Rgb,
            X0 = fit.X0 + pad, X1 = fit.X1 + pad, Yc = fit.Yc + pad, Hw = Math.Max(1, fit.Hw), H = Math.Max(1, fit.H) - drop * 0.5,
            Belt = Math.Max(fit.HoodZ, fit.DeckZ) - drop - 1,
        };
        s.ApplyLivery(fit, look);
        s._work = look.Build;
        return new CarModel
        {
            Spec = model.Spec, Name = model.Name + "~" + look.Key, Tint = model.Tint, Paint = body, Shade = s,
            Sx = model.Sx, Sy = model.Sy, Sz = model.Sz, WorldScale = model.WorldScale, Sw = model.Sw, Sh = model.Sh, N = model.N,
        };
    }

    private double L => Math.Max(1, X1 - X0);

    /// <summary>Recolours one sample. Position and normal are car space; eye is how squarely the surface faces the camera.</summary>
    public void Pixel(byte[] px, int o, bool body, bool glass, double x, double y, double z, double nx, double ny, double nz, double eye)
    {
        double r = px[o], g = px[o + 1], b = px[o + 2];
        double lum = .3 * r + .59 * g + .11 * b;
        if (body)
        {
            int rgb = WorkshopRgb(LiveryRgb(x, y, z, nx, ny, nz), x,y,z,ny,nz);
            if (rgb == Factory && Finish == 0) return; // the car's own paint, exactly as modelled
            // The factory colour keeps the mesh's own shading; any other colour is relit from the pixel's brightness
            // the way the showroom paints are.
            double lt = rgb == Factory ? lum / Math.Max(1, .3 * (Factory >> 16) + .59 * ((Factory >> 8) & 255) + .11 * (Factory & 255)) : .38 + lum / 255;
            Finished(px, o, rgb, lt, eye, x, y, z);
            return;
        }
        if (glass && _work!=null && Math.Abs(ny)>.5 && _work.At(y>Yc ? "lg":"rg")==null)
        {
            px[o]=15; px[o+1]=20; px[o+2]=23; return;
        }
        if (glass && _work!=null && Math.Abs(ny)>.5 && _work.At(y>Yc ? "lg":"rg") is { Color:>0 } pane)
        {
            px[o] = (byte)(pane.Color>>17); px[o+1]=(byte)((pane.Color>>9)&127); px[o+2]=(byte)((pane.Color&255)/2);
            return;
        }
        double side = Math.Abs(y - Yc);
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        double reach = Math.Max(10, .14 * L);
        bool lampZone = side >= Hw * .15 && z >= H * .1 && z <= Math.Min(H * .82, Belt + 1);
        // Lamps: bright near-white texels or lens glass in the nose; red texels or lens glass in the tail.
        bool nose = lampZone && x >= X1 - reach, rear = lampZone && x <= X0 + reach;
        bool head = Head > 0 && nose && (glass || max > 100 && max - min < 90 || side > Hw * .52 && Math.Abs(z - Belt * .8) < 2 && nx > .6);
        bool tail = Tail > 0 && rear && (glass || r > 60 && r > 1.35 * g && r > 1.35 * b);
        if (!head && !tail)
        {
            if (Tint > 0 && (glass || (z > Belt && lum < 110 && side < Hw * 0.98)) && !(glass && z < Belt && (nose || rear)))
            {
                double k = Tint == 8 ? .75 : .55 + Tint * .05;
                double sheen = glass ? Math.Max(0, lum - 60) * .4 : 0;
                px[o] = Pixels.Clamp8(r * (1 - k) + ((TintRgb >> 16) & 255) * k * .6 + sheen);
                px[o + 1] = Pixels.Clamp8(g * (1 - k) + ((TintRgb >> 8) & 255) * k * .6 + sheen);
                px[o + 2] = Pixels.Clamp8(b * (1 - k) + (TintRgb & 255) * k * .6 + sheen);
            }
            return;
        }
        int t = head ? HeadRgb : TailRgb;
        double l = Math.Min(1.25, .35 + lum / 255);
        px[o] = Pixels.Clamp8(((t >> 16) & 255) * l);
        px[o + 1] = Pixels.Clamp8(((t >> 8) & 255) * l);
        px[o + 2] = Pixels.Clamp8((t & 255) * l);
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
            case 4: return sideFace && Math.Abs(t - .6) < .012 * Math.Max(1, 60 / H) && u is > .05 and < .95;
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
