using Racer.Core;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Render;

/// <summary>Atlas of one prop or building turned through N angles, plus its shadow atlas.</summary>
public sealed class Baked
{
    public required SKImage Atlas;
    public int Cw, Ch, Ax, Ay, Cols, N;
    public SKImage? ShadowAtlas;
    public int ShCw, ShCh, ShAx, ShAy, ShCols;
}

/// <summary>Sprite stacking: every slice is turned by the same angle, squashed by the camera tilt, then lifted by its height.</summary>
public static class Stack
{
    public const double Sq = 0.72, ShDx = 0.55, ShDy = 0.3;
    public static readonly int[] Outline = [22, 20, 34];
    public static readonly SKColor OutlineColor = new(22, 20, 34);

    private static SKPaint Plain() => new() { IsAntialias = false };

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<SceneryModel, Baked> Bakes = new();
    /// <summary>A model drawn at every angle. The scenery never changes, so each model is baked once.</summary>
    public static Baked Bake(SceneryModel m) => Bakes.GetValue(m, Draw);

    private static Baked Draw(SceneryModel m)
    {
        var strip = m.Strip!;
        int N = m.Angles, sw = strip.SliceWidth, sh = strip.SliceHeight, n = strip.Slices;
        int R = (int)Math.Ceiling(Math.Sqrt((double)sw * sw + (double)sh * sh) / 2) + 1;
        int cw = 2 * R + 2, ch = (int)Math.Ceiling(2 * R * Sq) + n + 3;
        int ax = R + 1, ay = ch - 2 - (int)Math.Ceiling(R * Sq);
        int cols = Math.Max(1, Math.Min(N, 1024 / cw)), rows = (int)Math.Ceiling(N / (double)cols);
        using var stripBmp = Pixels.Make(strip.Width, strip.Height);
        var sp = stripBmp.GetPixelSpan();
        for (int i = 0; i < strip.Width * strip.Height; i++)
            if (strip.Rgba[i * 4 + 3] != 0) Pixels.Put(sp, i * 4, strip.Rgba[i * 4], strip.Rgba[i * 4 + 1], strip.Rgba[i * 4 + 2], 255);
        using var stripImg = SKImage.FromBitmap(stripBmp);
        var atlas = Pixels.Make(cols * cw, rows * ch);
        using (var cv = new SKCanvas(atlas))
        using (var paint = Plain())
        {
            for (int i = 0; i < N; i++)
            {
                double a = (double)i / N * Tau, c = Math.Cos(a), s = Math.Sin(a);
                double ox = (i % cols) * cw + ax, oy = i / cols * ch + ay;
                for (int k = 0; k < n; k++)
                {
                    cv.SetMatrix(new SKMatrix((float)c, (float)-s, (float)ox, (float)(s * Sq), (float)(c * Sq), (float)(oy - k), 0, 0, 1));
                    cv.DrawImage(stripImg, new SKRect(k * sw, 0, k * sw + sw, sh), new SKRect(-sw / 2f, -sh / 2f, sw / 2f, sh / 2f), Pixels.Nearest, paint);
                }
            }
        }
        // harden alpha and outline the finished stack once
        int W = atlas.Width, H = atlas.Height;
        var d = atlas.GetPixelSpan();
        var solid = new bool[W * H];
        for (int i = 0; i < W * H; i++)
        {
            int p = i * 4;
            if (d[p + 3] > 110)
            {
                solid[i] = true;
                if (d[p + 3] != 255) { int a = d[p + 3]; for (int q = 0; q < 3; q++) d[p + q] = (byte)Math.Min(255, (d[p + q] * 255 + a / 2) / a); d[p + 3] = 255; }
            }
            else { d[p] = d[p + 1] = d[p + 2] = d[p + 3] = 0; }
        }
        if (!m.NoOutline)
        {
            int oa = m.SoftOutline ? 120 : 215;
            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    int i = y * W + x;
                    if (!solid[i] && (solid[i - 1] || solid[i + 1] || solid[i - W] || solid[i + W]))
                        Pixels.Put(d, i * 4, Outline[0], Outline[1], Outline[2], oa);
                }
        }
        atlas.SetImmutable();
        var baked = new Baked { Atlas = SKImage.FromBitmap(atlas), Cw = cw, Ch = ch, Ax = ax, Ay = ay, Cols = cols, N = N };
        if (!m.NoShadow) BakeShadow(m, baked, stripBmp, R, n, sw, sh);
        atlas.Dispose();
        return baked;
    }

    private static void BakeShadow(SceneryModel m, Baked b, SKBitmap stripBmp, int R, int n, int sw, int sh)
    {
        int N = b.N;
        using var sil = Pixels.Make(stripBmp.Width, stripBmp.Height);
        var src = stripBmp.GetPixelSpan(); var dst = sil.GetPixelSpan();
        for (int i = 0; i < stripBmp.Width * stripBmp.Height; i++) if (src[i * 4 + 3] != 0) dst[i * 4 + 3] = 255;
        using var silImg = SKImage.FromBitmap(sil);
        int ext = (int)Math.Ceiling(n * ShDx) + 1, exty = (int)Math.Ceiling(n * ShDy) + 1;
        int scw = 2 * R + 2 + ext, sch = (int)Math.Ceiling(2 * R * Sq) + 2 + exty;
        int sax = R + 1, say = (int)Math.Ceiling(R * Sq) + 1;
        int scols = Math.Max(1, Math.Min(N, 1024 / scw)), srows = (int)Math.Ceiling(N / (double)scols);
        using var sat = Pixels.Make(scols * scw, srows * sch);
        using (var cv = new SKCanvas(sat))
        using (var paint = Plain())
        {
            int step = n > 14 ? 2 : 1;
            for (int i = 0; i < N; i++)
            {
                double a = (double)i / N * Tau, c = Math.Cos(a), s = Math.Sin(a);
                double ox = (i % scols) * scw + sax, oy = i / scols * sch + say;
                for (int k = 0; k < n; k += step)
                {
                    cv.SetMatrix(new SKMatrix((float)c, (float)-s, (float)(ox + RoundHalfUp(k * ShDx)), (float)(s * Sq), (float)(c * Sq), (float)(oy + RoundHalfUp(k * ShDy)), 0, 0, 1));
                    cv.DrawImage(silImg, new SKRect(k * sw, 0, k * sw + sw, sh), new SKRect(-sw / 2f, -sh / 2f, sw / 2f, sh / 2f), Pixels.Nearest, paint);
                }
            }
        }
        sat.SetImmutable();
        b.ShadowAtlas = SKImage.FromBitmap(sat);
        b.ShCw = scw; b.ShCh = sch; b.ShAx = sax; b.ShAy = say; b.ShCols = scols;
    }

    public static int BakeIndex(Baked b, double ang)
    {
        int i = (int)RoundHalfUp(ang / Tau * b.N) % b.N;
        return i < 0 ? i + b.N : i;
    }

    public static void DrawBaked(SKCanvas cv, Baked b, double sx, double sy, double ang, SKPaint paint)
    {
        int i = BakeIndex(b, ang);
        float x = (float)(RoundHalfUp(sx) - b.Ax), y = (float)(RoundHalfUp(sy) - b.Ay);
        cv.DrawImage(b.Atlas, new SKRect(i % b.Cols * b.Cw, i / b.Cols * b.Ch, i % b.Cols * b.Cw + b.Cw, i / b.Cols * b.Ch + b.Ch), new SKRect(x, y, x + b.Cw, y + b.Ch), Pixels.Nearest, paint);
    }

    public static void DrawBakedShadow(SKCanvas cv, Baked b, double sx, double sy, double ang, SKPaint paint)
    {
        if (b.ShadowAtlas == null) return;
        int i = BakeIndex(b, ang);
        float x = (float)(RoundHalfUp(sx) - b.ShAx), y = (float)(RoundHalfUp(sy) - b.ShAy);
        cv.DrawImage(b.ShadowAtlas, new SKRect(i % b.ShCols * b.ShCw, i / b.ShCols * b.ShCh, i % b.ShCols * b.ShCw + b.ShCw, i / b.ShCols * b.ShCh + b.ShCh), new SKRect(x, y, x + b.ShCw, y + b.ShCh), Pixels.Nearest, paint);
    }

    /// <summary>Where a live car sprite landed, for the see-through pass.</summary>
    public readonly record struct Placed(double X, double Y, double Size);

    private static SKBitmap? _outline;
    /// <summary>A plain copy of the last sprite drawn with capture on, for the see-through pass.</summary>
    public static SKBitmap? Captured;
    private static readonly SKPaint Smooth = new() { IsAntialias = false };

    /// <summary>Draws a car projected live. Smoothing is on, so the sprite is filtered when scaled up to the screen.</summary>
    public static Placed? DrawLive(SKCanvas cv, CarModel m, CarMeshData mesh, double sx, double sy, double ang, ProjectOptions o, bool outline = true, bool capture = false, double elevation = Sq)
    {
        var sprite = CarProjector.Project(m, mesh, ang, o, elevation);
        int size = sprite.Width;
        float x = (float)(RoundHalfUp(sx) - size / 2), y = (float)(RoundHalfUp(sy) - size / 2);
        if (outline)
        {
            if (_outline == null || _outline.Width != size) { _outline?.Dispose(); _outline = Pixels.Make(size, size); }
            var s = sprite.GetPixelSpan(); var d = _outline.GetPixelSpan();
            for (int i = 0; i < size * size; i++)
                Pixels.Put(d, i * 4, Outline[0], Outline[1], Outline[2], s[i * 4 + 3]);
            using var img = SKImage.FromBitmap(_outline);
            foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                cv.DrawImage(img, SKRect.Create(x + dx, y + dy, size, size), Pixels.Linear, Smooth);
        }
        using (var img = SKImage.FromBitmap(sprite))
            cv.DrawImage(img, SKRect.Create(x, y, size, size), Pixels.Linear, Smooth);
        if (!capture) return null;
        if (Captured == null || Captured.Width != size) { Captured?.Dispose(); Captured = Pixels.Make(size, size); }
        sprite.GetPixelSpan().CopyTo(Captured.GetPixelSpan());
        return new Placed(x, y, size);
    }

    /// <summary>The car's shadow, drawn scaled down by `scale` so one voxel is one shadow pixel.</summary>
    public static void DrawShadowLive(SKCanvas cv, CarModel m, CarMeshData mesh, double sx, double sy, double ang, double lift, double scale, SKPaint paint)
    {
        var sprite = CarProjector.ProjectShadow(m, mesh, ang);
        double size = sprite.Width * scale;
        float x = (float)(RoundHalfUp(sx + lift * ShDx) - size / 2), y = (float)(RoundHalfUp(sy + lift * ShDy) - size / 2);
        using var img = SKImage.FromBitmap(sprite);
        cv.DrawImage(img, SKRect.Create(x, y, (float)size, (float)size), Pixels.Nearest, paint);
    }
}
