using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private static void Workshop(Pane p, float top, float foot)
    {
        var c = p.C;
        float w = p.W, h = foot - top;
        c.Clear(new SKColor(5, 7, 11));
        using var ink = new SKPaint { IsAntialias = true };
        float block = Math.Max(18, w / 46);
        for (int i = 0; i < 46; i++)
            for (int j = 0; j <= 4; j++)
            {
                int a = (i * 113 + 57 * j + 35 * i * j) % 67;
                ink.Color = new SKColor(142, 151, 164, (byte)a);
                c.DrawRect(i * block, j * block, block - 2, block - 2, ink);
                c.DrawRect(i * block, p.H - (j + 1) * block, block - 2, block - 2, ink);
            }
        c.Save();
        c.Translate(0, top);
        c.ClipRect(new SKRect(0, 0, w, h));
        void Gradient(float start, float end, SKColor a, SKColor b)
        {
            using var g = SKShader.CreateLinearGradient(new SKPoint(0, start), new SKPoint(0, end), [a, b], null, SKShaderTileMode.Clamp);
            ink.Shader = g; ink.Color = SKColors.White;
            c.DrawRect(0, start, w, end - start, ink);
            ink.Shader = null;
        }
        float horizon = h * .62f;
        Gradient(0, horizon, new SKColor(10, 17, 25), new SKColor(64, 77, 89));
        Gradient(horizon, h, new SKColor(95, 99, 101), new SKColor(30, 38, 48));
        void Rect(float x, float y, float dx, float dy, int rgb) => p.Box(SKRect.Create(x, y, dx, dy), Pixels.Color(rgb));
        for (int i = -6; i <= 6; i++)
        {
            ink.Color = new SKColor(14, 23, 31, 95);
            c.DrawLine(w * (.5f + .083f * i), horizon, w * (.5f + .17f * i), h, ink);
        }
        for (int i = 1; i < 5; i++)
        {
            float y = horizon + h * .015f * i * i;
            c.DrawLine(0, y, w, y, ink);
        }
        // Shutter, rails and the pair of service lifts that frame the turntable.
        Rect(.217f * w, 0, .566f * w, horizon, 0x141f28);
        for (float y = 0; y < horizon - 12; y += 12)
        {
            Rect(.232f * w, y, .536f * w, 10, 0x394550);
            Rect(.232f * w, y, .536f * w, 1, 0x54616b);
        }
        for (int side = 0; side < 2; side++)
        {
            c.Save();
            if (side == 1) { c.Translate(w, 0); c.Scale(-1, 1); }
            Rect(0, h * .4f, w * .22f, h * .044f, 0x9c372c);
            Rect(0, h * .444f, w * .22f, 3, 0xd68e57);
            Rect(.176f * w, 0, .034f * w, horizon + 5, 0x162737);
            Rect(.178f * w, 0, .012f * w, horizon + 5, 0x31506a);
            Rect(.167f * w, horizon - 6, .052f * w, 13, 0x101922);
            Rect(.185f * w, horizon - 14, .112f * w, 8, 0xe49b3e);
            Rect(.017f * w, horizon - h * .19f, .128f * w, h * .19f, 0x391b1c);
            for (int j = 0; j < 6; j++)
            {
                float y = horizon - h * (.181f - .029f * j);
                Rect(.02f * w, y, .122f * w, .025f * h, 0x852e27);
                Rect(.032f * w, y, .098f * w, 2, 0xb69e8f);
            }
            Rect(.012f * w, horizon - h * .2f, .14f * w, 6, 0x14191d);
            for (int j = 0; j < 4; j++)
                Rect((.024f + .012f * j) * w, horizon - h * .2f - 18, .008f * w, 18, j == 0 ? 0xe39440 : 0x152333);
            for (int j = 0; j < 3; j++)
            {
                Rect(.104f * w, horizon - h * .2f - (j + 1) * 10, w * .043f, 9, 0x111318);
                Rect(.106f * w, horizon - h * .2f - (j + 1) * 10 + 1, w * .039f, 1, 0x45515c);
            }
            Rect(.014f * w, .307f * h, .14f * w, 9, 0x102333);
            Rect(.02f * w, .307f * h + 5, .128f * w, 4, 0xe2f8ff);
            Rect(.221f * w, .25f * h, 4, h * .31f, 0xc4f1ff);
            c.Restore();
        }
        using var pool = SKShader.CreateRadialGradient(new SKPoint(w / 2, .7f * h), w * .57f,
            [new SKColor(226, 238, 242, 120), new SKColor(7, 11, 18, 95)], null, SKShaderTileMode.Clamp);
        ink.Shader = pool; ink.Color = SKColors.White;
        c.DrawRect(0, 0, w, h, ink);
        c.Restore();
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
