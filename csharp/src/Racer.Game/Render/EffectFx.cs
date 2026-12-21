using Racer.Core;
using SkiaSharp;

namespace Racer.Game.Render;

/// <summary>Cached soft glow, smoke and flame sprites plus the underglow/flame drawing helpers shared by the street and the turntable.</summary>
public static class EffectFx
{
    private static readonly Dictionary<(int Rgb, int Kind), SKImage> Cache = [];

    private static SKColor Col(int rgb, byte a) => new((byte)((rgb >> 16) & 255), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), a);
    public static SKColor ColorOf(int rgb) => new((byte)((rgb >> 16) & 255), (byte)((rgb >> 8) & 255), (byte)(rgb & 255));

    /// <summary>Kind 0: soft falloff; kind 1: bright core; kind 2: tighter smoke puff.</summary>
    private static SKImage Sprite(int rgb, int kind)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue((rgb, kind), out var hit)) return hit;
            const int d = 65, r = 32;
            using var bmp = Pixels.Make(d, d);
            var px = bmp.GetPixelSpan();
            int pr = (rgb >> 16) & 255, pg = (rgb >> 8) & 255, pb = rgb & 255;
            for (int y = 0; y < d; y++)
                for (int x = 0; x < d; x++)
                {
                    double dx = (x - r) / (double)r, dy = (y - r) / (double)r, dist = Math.Sqrt(dx * dx + dy * dy);
                    if (dist >= 1) continue;
                    double f = kind switch
                    {
                        1 => Math.Pow(1 - dist, 2.2) * 1.1 + (dist < .28 ? .35 * (1 - dist / .28) : 0),
                        2 => Math.Pow(1 - dist, 1.5) * .8,
                        _ => Math.Pow(1 - dist, 1.7),
                    };
                    int a = Pixels.Clamp8(f * 255);
                    Pixels.Put(px, (y * d + x) * 4, pr, pg, pb, a);
                }
            return Cache[(rgb, kind)] = SKImage.FromBitmap(bmp);
        }
    }

    private static int Cycle(int rgb, double t)
    {
        // Quantise the cycle so the sprite cache has at most 36 animated colours.
        float h = (float)(Math.Floor(t * 10) % 36 * 10);
        var hsv = SKColor.FromHsv(h, 85, 100);
        return (hsv.Red << 16) | (hsv.Green << 8) | hsv.Blue;
    }

    /// <summary>Elliptical underglow under the car. Mode: 0 steady, 1 pulse, 2 strobe, 3 colour cycle.</summary>
    public static void Underglow(SKCanvas cv, double cx, double cy, double rx, double ry, int rgb, double t, int mode, bool additive, float strength = 1)
    {
        if (rx <= 0 || ry <= 0) return;
        double a = strength;
        switch (mode)
        {
            case 1: a *= .62 + .38 * Math.Sin(t * 5); break;
            case 2: a *= (t * 3 % 1) < .55 ? 1 : .32; break;
            case 3: rgb = Cycle(rgb, t); break;
        }
        using var paint = new SKPaint { IsAntialias = false, BlendMode = additive ? SKBlendMode.Plus : SKBlendMode.SrcOver };
        paint.Color = new SKColor(255, 255, 255, (byte)Pixels.Clamp8(a * .70 * 255));
        var soft = Sprite(rgb, 0);
        cv.DrawImage(soft, SKRect.Create((float)(cx - rx), (float)(cy - ry), (float)(rx * 2), (float)(ry * 2)), Pixels.Linear, paint);
        paint.Color = new SKColor(255, 255, 255, (byte)Pixels.Clamp8(a * .42 * 255));
        var core = Sprite(rgb, 1);
        cv.DrawImage(core, SKRect.Create((float)(cx - rx * .52), (float)(cy - ry * .52), (float)(rx * 1.04), (float)(ry * 1.04)), Pixels.Linear, paint);
    }

    /// <summary>A tyre smoke puff in the chosen colour.</summary>
    public static void SmokePuff(SKCanvas cv, double cx, double cy, double r, int rgb, double alpha)
    {
        if (r <= 0 || alpha <= 0) return;
        using var paint = new SKPaint { IsAntialias = false, Color = new SKColor(255, 255, 255, (byte)Pixels.Clamp8(alpha * 255)) };
        cv.DrawImage(Sprite(rgb, 2), SKRect.Create((float)(cx - r), (float)(cy - r), (float)(r * 2), (float)(r * 2)), Pixels.Linear, paint);
    }

    /// <summary>A hot additive flame puff.</summary>
    public static void Flame(SKCanvas cv, double cx, double cy, double r, int rgb, double alpha)
    {
        if (r <= 0 || alpha <= 0) return;
        using var paint = new SKPaint { IsAntialias = false, BlendMode = SKBlendMode.Plus, Color = new SKColor(255, 255, 255, (byte)Pixels.Clamp8(alpha * 255)) };
        cv.DrawImage(Sprite(rgb, 1), SKRect.Create((float)(cx - r), (float)(cy - r), (float)(r * 2), (float)(r * 2)), Pixels.Linear, paint);
    }

    public static double PreviewUnderglowWidth(CarModel stock, double scale) => Math.Max(4, stock.Sx * scale * .62);

    /// <summary>Turntable effects: underglow and exhaust flames from the car's shade and look.</summary>
    public static void PreviewBefore(SKCanvas cv, CarModel stock, CarModel model, CarLook? look, double x, double y, double scale, double ang, CarFit? fit, double elevation, double clock = 0)
    {
        var style = Mods.ResolveStyle(look);
        if (model.Shade is { Neon: >= 0 } shade)
        {
            // Two light sources follow the sills on the ground plane. Keep
            // the reflected colour on the body weaker than the light below.
            double cx = x, cy = y;
            double rx = fit != null ? fit.L * .45 : stock.Sx * .46;
            double ry = fit != null ? Math.Max(fit.Hw, fit.W / 2) : stock.Sy * .46;
            cv.Save();
            cv.Translate((float)cx, (float)cy);
            cv.Scale(1f, (float)elevation);
            cv.RotateRadians((float)ang);
            cv.Scale((float)scale, (float)scale);
            for (int side = -1; side <= 1; side += 2)
                Underglow(cv, 0, side * ry * .69, rx * .93, ry * .78, shade.Neon, clock, style.NeonMode, true, .52f);
            cv.Restore();
        }
        // Exhaust / nitrous flames: drawn on the ground layer behind the car so overlaps are occluded by the body.
        if (style.FlameOption > 0 && style.FlameRgb >= 0 && fit != null && !fit.IsBike)
        {
            int rgb = style.FlameRgb;
            if (look?.Build is { } sheet && sheet.At("exhaust") == null) return;
            if (model.Outlets.Length > 0)
            {
                foreach (var outlet in model.Outlets) Jet(outlet);
            }
            else
            {
                // Factory meshes don't supply pipe sockets. Use the measured lower valance.
                double z = Math.Max(2.8, fit.TailZ + 1.6) - Stance.For(fit, look!).Drop;
                Jet(new V3(fit.X0, fit.Yc - .20 * fit.Hw, z));
                Jet(new V3(fit.X0, fit.Yc + .20 * fit.Hw, z));
            }
            void Jet(V3 outlet)
            {
                for (int i = 5; i >= 0; i--)
                {
                    double bx = outlet.X - (1.0 + 2.05 * i);
                    var (px, py) = Project(stock, x, y, scale, ang, elevation, bx, outlet.Y, outlet.Z - .10 * i);
                    double r = (2.1 + .52 * i) * scale;
                    Flame(cv, px, py, r, rgb, .78 - .11 * i);
                    if (i < 2) Flame(cv, px, py, r * .42, 0xfff4d6, .5 - .12 * i);
                }
            }
        }
    }

    private static (double X, double Y) Project(CarModel stock, double cx, double cy, double scale, double ang, double elevation, double vx, double vy, double vz)
    {
        double rx = vx - stock.Sx / 2.0, ry = vy - stock.Sy / 2.0;
        double c = Math.Cos(ang), s = Math.Sin(ang), up = Math.Sqrt(Math.Max(.05, 1 - elevation * elevation));
        return (cx + (rx * c - ry * s) * scale, cy + (rx * s + ry * c) * scale * elevation - vz * scale * up);
    }
}
