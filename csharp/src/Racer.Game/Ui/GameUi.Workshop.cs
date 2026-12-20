using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private static readonly SKColor Fuel = new(255, 201, 39), Flare = new(255, 76, 52);
    private static readonly SKColor Paper = new(255, 246, 222), Tar = new(17, 13, 33);
    private static readonly SKColor Pit = new(36, 29, 59), Violet = new(166, 140, 231);
    private SKImage? _bay;
    private (int Width, int Height, float Horizon) _bayKey;

    // Keep the static illustration off the software rasterizer's hot path.
    private void Workshop(Pane p, float horizon)
    {
        int w = (int)Math.Ceiling(p.W * p.Scale), h = (int)Math.Ceiling(p.H * p.Scale);
        var key = (w, h, horizon);
        if (_bay == null || _bayKey != key)
        {
            using var bitmap = Pixels.Make(w, h);
            using var canvas = new SKCanvas(bitmap);
            canvas.Scale(p.Scale);
            PaintBay(canvas, p.W, p.H, horizon);
            _bay?.Dispose();
            _bay = SKImage.FromBitmap(bitmap);
            _bayKey = key;
        }
        p.C.DrawImage(_bay, new SKRect(0, 0, p.W, p.H), Pixels.Linear);
    }

    // Open service bay at dusk, with the industrial waterfront visible across the road.
    private static void PaintBay(SKCanvas c, float w, float h, float ground)
    {
        var random = new Random(2505);
        float unit = Math.Min(w / 1280, h / 720);
        using var pen = new SKPaint { IsAntialias = true };
        void Rect(float x, float y, float width, float height, SKColor color)
        {
            pen.Color = color; c.DrawRect(x, y, width, height, pen);
        }
        void Line(float x, float y, float u, float v, float width, SKColor color)
        {
            pen.Color = color; pen.StrokeWidth = width; c.DrawLine(x, y, u, v, pen);
        }
        void Gradient(float a, float b, params SKColor[] colors)
        {
            using var g = SKShader.CreateLinearGradient(new SKPoint(0, a), new SKPoint(0, b), colors, null, SKShaderTileMode.Clamp);
            pen.Color = SKColors.White; pen.Shader = g; c.DrawRect(0, a, w, b - a, pen); pen.Shader = null;
        }
        void Glow(float x, float y, float r, SKColor col)
        {
            using var g = SKShader.CreateRadialGradient(new SKPoint(x, y), r, [col, col.WithAlpha(0)], null, SKShaderTileMode.Clamp);
            pen.Color = SKColors.White; pen.Shader = g; c.DrawRect(x - r, y - r, r * 2, r * 2, pen); pen.Shader = null;
        }
        Gradient(0, ground, Tar, new SKColor(56, 39, 97), new SKColor(149, 63, 142), new SKColor(246, 99, 113), new SKColor(255, 185, 87));
        float sx = w * .72f, sy = ground * .65f, r = ground * .205f;
        Glow(sx, sy, r * 3, new SKColor(255, 130, 45, 148));
        using (var disc = new SKPath())
        {
            disc.AddCircle(sx, sy, r); c.Save(); c.ClipPath(disc, SKClipOperation.Intersect, true);
            Gradient(sy - r, sy + r, new SKColor(255, 246, 164), new SKColor(255, 158, 66));
            for (int i = 0; i < 8; i++) Rect(sx - r, sy + r * (i * .14f - .12f), 2 * r, (1 + i * .78f) * unit, new SKColor(248, 103, 93));
            c.Restore();
        }
        for (int i = 0; i < 65; i++)
        {
            float x = random.NextSingle() * w, y = ground * (.26f + random.NextSingle() * .48f);
            Line(x, y, x + random.NextSingle() * w * .13f, y - 2, random.NextSingle() * 3 * unit, Paper.A(.09));
        }
        // Two bands of buildings, rooftop aerials and lit windows.
        for (int layer = 0; layer < 2; layer++)
        {
            for (float x = 0; x < w;)
            {
                float bw = (17 + random.Next(40)) * unit;
                float top = ground * (.6f + .31f * random.NextSingle() + layer * .08f);
                if (Math.Abs(x - sx) < r) top += ground * .12f;
                SKColor wall = layer == 0 ? new SKColor(90, 46, 103, 202) : new SKColor(42, 29, 69);
                Rect(x, top, bw + 1, ground - top, wall);
                Rect(x + bw * .3f, top - 6 * unit, bw * .53f, 7 * unit, wall);
                Rect(x + 1, top, 2, ground - top, Flare.A(.3));
                if (random.Next(3) == 1)
                {
                    float antenna = top - (12 + random.Next(38)) * unit;
                    Line(x + bw * .6f, top, x + bw * .6f, antenna, 2 * unit, wall);
                    Rect(x + bw * .6f - 1, antenna, 2, 2, Fuel);
                }
                for (float yy = top + 7 * unit; yy < ground; yy += 9 * unit)
                    for (float xx = x + 4 * unit; xx < x + bw - 5 * unit; xx += 7 * unit)
                        if (random.Next(4) == 0) Rect(xx, yy, 4 * unit, 2 * unit, (random.Next(5) == 1 ? Ice : Fuel).A(.58));
                x += bw;
            }
        }
        // Pier guardrail, suspended lines and backlit girders.
        for (int j = 0; j < 3; j++)
        {
            using var wire = new SKPath();
            wire.MoveTo(0, ground * (.19f + j * .04f));
            wire.QuadTo(w * .4f, ground * (.61f + j * .022f), w, ground * (.15f + j * .075f));
            pen.Style = SKPaintStyle.Stroke; pen.Color = Tar.A(.77); pen.StrokeWidth = 1.6f * unit;
            c.DrawPath(wire, pen); pen.Style = SKPaintStyle.Fill;
        }
        Rect(0, ground - 32 * unit, w, 32 * unit, Tar);
        Rect(0, ground - 48 * unit, w, 5 * unit, Tar);
        for (int i = 0; i <= 22; i++) Rect(i * w / 22, ground - 48 * unit, 5 * unit, 42 * unit, Tar);
        for (int side = 0; side < 2; side++)
        {
            c.Save();
            if (side == 1) { c.Translate(w, 0); c.Scale(-1, 1); }
            Rect(0, 0, w * .123f, ground, Tar);
            Rect(w * .1f, 0, w * .029f, ground, Pit);
            Rect(w * .127f, 0, 5 * unit, ground, Tar);
            Line(w * .12f, ground * .62f, w * .33f, 0, 25 * unit, Tar);
            Line(w * .13f, ground * .62f, w * .34f, 0, 4 * unit, Flare.A(.7));
            Rect(w * .04f, ground * .26f, 4 * unit, ground * .53f, Flare);
            Rect(w * .049f, ground * .26f, 2 * unit, ground * .53f, Flare);
            Rect(w * .11f, ground * .35f, 5 * unit, ground * .48f, Ice);
            for (int j = 0; j < 7; j++) Line(w * .105f, ground - (11 * j + 5) * unit, w * .128f, ground - (11 * j + 14) * unit, 5 * unit, j % 2 == 0 ? Fuel : Tar);
            Glow(w * .11f, ground * .55f, w * .095f, Ice.A(.2));
            for (int j = 0; j < 4; j++)
            {
                float y = ground - (17 + j * 21) * unit;
                Rect(0, y, w * .071f, 20 * unit, new SKColor(10, 9, 24));
                Rect(0, y, w * .071f, 2 * unit, Violet.A(.46));
                for (int k = 0; k < 8; k++) Line(k * 12 * unit, y + 4 * unit, (k * 12 + 5) * unit, y + 14 * unit, 2 * unit, Pit);
            }
            c.Restore();
        }
        Gradient(ground, h, new SKColor(63, 46, 88), new SKColor(27, 23, 52), Tar);
        Glow(sx, ground, w * .34f, Flare.A(.38));
        for (int j = -12; j <= 12; j++)
            Line(w * (.5f + j * .064f), ground, w * (.5f + j * .19f), h, 1.3f * unit, Tar.A(.62));
        for (int i = 0; i < 10; i++)
        {
            float y = ground + (h - ground) * i * i * .011f;
            Rect(0, y, w, 1.2f, Tar.A(.6));
            Rect(0, y + 1.2f, w, .8f, Violet.A(.28));
        }
        for (int j = 0; j < 120; j++)
        {
            float y = ground + random.NextSingle() * (h - ground) * .8f;
            Rect(random.NextSingle() * w, y, random.NextSingle() * w * .064f, unit, Paper.A(.09));
        }
        Rect(0, ground - 5 * unit, w, 2 * unit, Flare);
        using var vignette = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(w, 0), [Tar.A(.73), Tar.A(0), Tar.A(0), Tar.A(.4)], [0, .39f, .79f, 1], SKShaderTileMode.Clamp);
        pen.Shader = vignette; pen.Color = SKColors.White; c.DrawRect(0, 0, w, h, pen);
    }

    private static void Plinth(SKCanvas c, float x, float y, float rx, float ry)
    {
        using var ink = new SKPaint { IsAntialias = true, Color = Tar };
        c.Save(); c.Translate(x, y); c.Scale(rx / 400, ry / 400);
        c.DrawCircle(0, 25, 402, ink);
        ink.Color = Flare; c.DrawCircle(0, 14, 400, ink);
        ink.Color = Pit; c.DrawCircle(0, 0, 400, ink);
        using var metal = SKShader.CreateLinearGradient(new SKPoint(0, -400), new SKPoint(0, 400), [new SKColor(165, 120, 150), new SKColor(91, 78, 116), new SKColor(41, 36, 71)], null, SKShaderTileMode.Clamp);
        ink.Shader = metal; ink.Color = SKColors.White; c.DrawCircle(0, 0, 384, ink); ink.Shader = null;
        ink.Style = SKPaintStyle.Stroke;
        foreach (int radius in new[] { 314, 357, 380, 396 })
        {
            ink.StrokeWidth = radius == 380 ? 7 : 3;
            ink.Color = radius == 380 ? Paper.A(.82) : Tar.A(.57);
            c.DrawCircle(0, 0, radius, ink);
        }
        ink.StrokeWidth = 4;
        for (int i = 0; i < 120; i++)
        {
            ink.Color = i % 10 == 0 ? Fuel : Paper.A(.65);
            c.DrawLine(0, 361, 0, i % 10 == 0 ? 333 : 354, ink);
            c.RotateDegrees(3);
        }
        c.Restore();
    }

    private void Slab(SKRect r, SKColor color, float cut = 11)
    {
        cut = Math.Min(cut, r.Width * .3f);
        using var path = new SKPath();
        path.MoveTo(r.Left + cut, r.Top); path.LineTo(r.Right, r.Top);
        path.LineTo(r.Right - cut, r.Bottom); path.LineTo(r.Left, r.Bottom); path.Close();
        using var paint = new SKPaint { Color = color, IsAntialias = true };
        _p.C.DrawPath(path, paint);
    }

    private void SpeedText(string text, float x, float y, float h, float size, SKColor color, Align align = Align.Left)
    {
        var c = _p.C;
        c.Save(); c.Translate(x, y + h / 2); c.Skew(-.17f, 0);
        _p.LabelMid(text.ToUpperInvariant(), 0, -h / 2, h, Face.Disp900, size, color, .25f, align);
        c.Restore();
    }

    private void Stripes(float x, float y, float h)
    {
        for (int i = 0; i < 3; i++) Slab(SKRect.Create(x + 9 * i, y, 7 + h * .27f, h), i == 0 ? Flare : i == 1 ? Fuel : Paper, h * .27f);
    }

    private void ShopBar(string title, string? back, string? caption = null)
    {
        var p = _p; float w = p.W;
        p.Box(SKRect.Create(0, 0, w, 58), Tar);
        p.Box(SKRect.Create(0, 56, w, 2), Violet.A(.5));
        Slab(SKRect.Create(-20, 0, 113, 58), Fuel, 18);
        SpeedText("2/5", 39, 0, 56, 43, Tar, Align.Center);
        Stripes(86, 13, 30);
        SpeedText(title, 132, 0, 56, 35, Paper);
        if (caption != null)
            p.LabelMid(Text.Fit(caption.ToUpperInvariant(), Face.Body700, 16, w - 520), w / 2 + 43, 0, 56, Face.Body700, 16, Alloy, .2f, Align.Center);
        float money = Math.Max(158, Text.Measure(Cash(D.Credits), Face.Disp900, 30) + 64);
        Slab(SKRect.Create(w - money, 0, money + 22, 56), Pit, 18);
        SpeedText(Cash(D.Credits), w - 19, 0, 56, 30, Fuel, Align.Right);
        if (back != null)
        {
            var hit = SKRect.Create(w - money - 97, 7, 92, 40);
            PitButton(hit, "←  BACK", back, null, false, 18);
        }
    }
    private void PitButton(SKRect r, string text, string action, string? value = null, bool primary = false, float size = 23, bool enabled = true)
    {
        var p = _p;
        string key = action + "|" + value;
        bool lit = enabled && (p.HoverKey == key || p.FocusVisible && p.FocusKey == key);
        SKColor fill = lit ? Paper : primary ? Fuel : Pit;
        Slab(r, enabled ? fill : Tar.A(.74));
        if (primary && enabled) Slab(SKRect.Create(r.Left, r.Top, 17, r.Height), Flare);
        var label = Text.Fit(text.ToUpperInvariant(), Face.Disp900, size, r.Width - 25);
        SpeedText(label, r.MidX, r.Top, r.Height, size, !enabled ? Alloy.A(.62) : lit || primary ? Tar : Paper, Align.Center);
        if (enabled) p.AddHit(r, action, value);
    }

    private static void ShopBadge(SKCanvas c, float x, float y, float r, ModGroup group, int rgb, bool selected)
    {
        using var brush = new SKPaint { IsAntialias = true, Color = selected ? Ice : Alloy };
        c.DrawCircle(x, y, r + 2, brush);
        brush.Color = Glass; c.DrawCircle(x, y, r, brush);
        c.Save(); c.Translate(x, y); c.Scale(r / 24);
        if (rgb >= 0)
        {
            brush.Color = Pixels.Color(rgb);
            c.DrawCircle(0, 0, 20, brush);
            brush.Color = SKColors.White.A(.44);
            c.DrawOval(-6, -9, 7, 3, brush);
        }
        else
        {
            brush.Color = selected ? Ice : SKColors.White;
            brush.Style = SKPaintStyle.Stroke; brush.StrokeWidth = 2.5f;
            brush.StrokeCap = SKStrokeCap.Round; brush.StrokeJoin = SKStrokeJoin.Round;
            switch (group)
            {
                case ModGroup.Wheels:
                    c.DrawCircle(0, 0, 15, brush); c.DrawCircle(0, 0, 4, brush);
                    for (int i = 0; i < 5; i++) { c.DrawLine(0, -4, 0, -15, brush); c.RotateDegrees(72); }
                    break;
                case ModGroup.Paint:
                    using (var drop = new SKPath())
                    {
                        drop.MoveTo(0, -16); drop.CubicTo(3, -9, 12, -3, 12, 4);
                        drop.CubicTo(12, 19, -12, 19, -12, 4); drop.QuadTo(-12, 0, 0, -16); c.DrawPath(drop, brush);
                    }
                    c.DrawLine(-6, 5, -3, 9, brush); break;
                case ModGroup.Lights:
                    c.DrawRoundRect(-15, -9, 15, 18, 5, 5, brush);
                    for (int i = -1; i <= 1; i++) c.DrawLine(5, i * 6, 15, i * 6 - 3, brush);
                    break;
                case ModGroup.Extras:
                    c.DrawCircle(-7, 7, 6, brush); c.DrawLine(-3, 3, 10, -10, brush);
                    c.DrawLine(6, -6, 11, -1, brush); c.DrawLine(10, -10, 15, -5, brush); break;
                default:
                    c.DrawRoundRect(-16, -3, 32, 10, 3, 3, brush);
                    c.DrawLine(-12, -3, -7, -10, brush); c.DrawLine(-7, -10, 7, -10, brush);
                    c.DrawLine(7, -10, 12, -3, brush);
                    foreach (int side in new[] { -1, 1 }) { c.DrawLine(side * 12, 7, side * 12, 11, brush); c.DrawLine(side * 8, 1, side * 11, 1, brush); }
                    break;
            }
        }
        c.Restore();
    }
}
