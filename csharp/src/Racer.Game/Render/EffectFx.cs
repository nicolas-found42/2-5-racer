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
        paint.Color = new SKColor(255, 255, 255, (byte)Pixels.Clamp8(a * .85 * 255));
        var soft = Sprite(rgb, 0);
        cv.DrawImage(soft, SKRect.Create((float)(cx - rx), (float)(cy - ry), (float)(rx * 2), (float)(ry * 2)), Pixels.Linear, paint);
        paint.Color = new SKColor(255, 255, 255, (byte)Pixels.Clamp8(a * .75 * 255));
        var core = Sprite(rgb, 1);
        cv.DrawImage(core, SKRect.Create((float)(cx - rx * .62), (float)(cy - ry * .62), (float)(rx * 1.24), (float)(ry * 1.24)), Pixels.Linear, paint);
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

    /// <summary>Turntable effects: underglow, coloured tyre smoke and exhaust flames from the car's shade and look.</summary>
    public static void PreviewBefore(SKCanvas cv, CarModel stock, CarModel model, CarLook? look, double x, double y, double scale, double ang, int w, int h)
    {
        if (model.Shade is not { } shade || shade.Neon < 0) return;
        var style = Mods.ResolveStyle(look);
        double cx = x, cy = y + stock.Sz * scale * .18;
        double rx = PreviewUnderglowWidth(stock, scale), ry = Math.Max(2, rx * .42);
        Underglow(cv, cx, cy, rx, ry, shade.Neon, 0, style.NeonMode, false);
    }

    public static void PreviewAfter(SKCanvas cv, CarModel stock, CarModel model, CarLook? look, double x, double y, double scale, double ang, int w, int h, double elevation = Stack.Sq)
    {
        if (model.Shade is not { } shade) return;
        double cs = Math.Cos(ang), sn = Math.Sin(ang);
        double cy = y + stock.Sz * scale * .18;
        // Coloured tyre smoke curls out behind the rear wheels.
        bool smoke = false;
        if (look != null && Mods.ById.TryGetValue("smoke", out var sc)) smoke = look[sc] > 0;
        if (smoke)
        {
            for (int i = 0; i < 6; i++)
            {
                double side = (i % 2 == 0 ? -1 : 1) * stock.Sy * .42;
                double along = -stock.Sx * (.34 + .08 * (i / 2));
                double px = x + (along * cs - side * sn) * scale;
                double py = y + (along * sn + side * cs) * scale * elevation + stock.Sz * scale * .10 + (i / 2) * 2 * scale * .4;
                double r = (4.2 + (i / 2) * 1.1) * scale;
                SmokePuff(cv, px, py, r, shade.Smoke, .62 - .09 * (i / 2));
            }
        }
        // Exhaust / nitrous flames at the tail.
        var style = Mods.ResolveStyle(look);
        if (style.FlameOption > 0 && style.FlameRgb >= 0)
        {
            int rgb = style.FlameRgb;
            for (int i = 0; i < 3; i++)
            {
                double side = (i - 1) * stock.Sy * .22;
                double along = -stock.Sx * (.46 + .06 * i);
                double px = x + (along * cs - side * sn) * scale;
                double py = y + (along * sn + side * cs) * scale * elevation - stock.Sz * scale * .22;
                double r = (3.4 + i * .8) * scale;
                Flame(cv, px, py, r, rgb, .85 - i * .16);
                Flame(cv, px, py, r * .45, 0xfff4d6, .7 - i * .12);
            }
        }
    }
}
