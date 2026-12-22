using SkiaSharp;

namespace Racer.Game.Ui;

public enum Glyph { Straight, Left, Right, Around, Flag, Garage, Dealer, Lock, Check, Search, Up, Down, Back, Next }

/// <summary>One icon set, drawn on a 24-unit grid with 2.5-unit strokes, and the key and button caps that sit in prompts.</summary>
public static class Glyphs
{
    private static readonly SKPaint Pen = new() { IsAntialias = true, StrokeCap = SKStrokeCap.Butt, StrokeJoin = SKStrokeJoin.Miter };

    /// <summary>Draws the icon centred on a point, `size` units across.</summary>
    public static void Draw(SKCanvas c, Glyph g, float cx, float cy, float size, SKColor col)
    {
        c.Save();
        c.Translate(cx, cy); c.Scale(size / 24); c.Translate(-12, -12);
        Pen.Color = col; Pen.StrokeWidth = 2.5f; Pen.Style = SKPaintStyle.Stroke;
        void Line(params float[] v)
        {
            using var path = new SKPath();
            path.MoveTo(v[0], v[1]);
            for (int i = 2; i < v.Length; i += 2) path.LineTo(v[i], v[i + 1]);
            c.DrawPath(path, Pen);
        }
        void Solid(params float[] v)
        {
            using var path = new SKPath();
            path.MoveTo(v[0], v[1]);
            for (int i = 2; i < v.Length; i += 2) path.LineTo(v[i], v[i + 1]);
            path.Close();
            Pen.Style = SKPaintStyle.Fill; c.DrawPath(path, Pen); Pen.Style = SKPaintStyle.Stroke;
        }
        void Box(float x, float y, float w, float h) { Pen.Style = SKPaintStyle.Fill; c.DrawRect(x, y, w, h, Pen); Pen.Style = SKPaintStyle.Stroke; }
        if (g == Glyph.Left) { c.Translate(24, 0); c.Scale(-1, 1); g = Glyph.Right; }
        switch (g)
        {
            case Glyph.Straight: Pen.StrokeWidth = 4; Line(12, 23, 12, 9); Solid(4, 11, 12, 1, 20, 11); break;
            case Glyph.Right: Pen.StrokeWidth = 4; Line(6, 23, 6, 10, 15, 10); Solid(13, 2, 23, 10, 13, 18); break;
            case Glyph.Around: Pen.StrokeWidth = 4; Line(19, 23, 19, 5, 8, 5, 8, 14); Solid(0, 12, 8, 23, 16, 12); break;
            case Glyph.Flag:
                Box(4, 2, 2.5f, 21);
                for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) if ((i + j) % 2 == 0) Box(7.5f + i * 3.6f, 3 + j * 3.6f, 3.6f, 3.6f);
                Pen.StrokeWidth = 1; c.DrawRect(7.5f, 3, 14.4f, 10.8f, Pen);
                break;
            case Glyph.Garage: Line(3, 22, 3, 9, 12, 3, 21, 9, 21, 22); Line(7, 22, 7, 13, 17, 13, 17, 22); Line(7, 17.5f, 17, 17.5f); break;
            case Glyph.Dealer: Line(3, 4, 12, 4, 21, 13, 13, 21, 3, 11, 3, 2.8f); Box(6.5f, 7.5f, 3, 3); break;
            case Glyph.Lock: Box(4, 11, 16, 11); Line(7.5f, 11, 7.5f, 4, 16.5f, 4, 16.5f, 11); break;
            case Glyph.Check: Pen.StrokeWidth = 3.5f; Line(4, 12.5f, 10, 18.5f, 20.5f, 6); break;
            case Glyph.Search: c.DrawCircle(10, 10, 6.5f, Pen); Line(14.6f, 14.6f, 21.5f, 21.5f); break;
            case Glyph.Up: Pen.StrokeWidth = 3; Line(5, 16, 12, 8, 19, 16); break;
            case Glyph.Down: Pen.StrokeWidth = 3; Line(5, 8, 12, 16, 19, 8); break;
            case Glyph.Back: Pen.StrokeWidth = 3; Line(16, 5, 8, 12, 16, 19); break;
            case Glyph.Next: Pen.StrokeWidth = 3; Line(8, 5, 16, 12, 8, 19); break;
        }
        c.Restore();
    }

    private const float CapH = 26, CapText = 15;

    private static bool Round(string key, bool pad) => pad && key.Length == 1 && char.IsAsciiLetter(key[0]);

    public static float CapWidth(string key, bool pad)
        => "↑→↓←".Contains(key) || Round(key, pad) ? CapH : Math.Max(CapH, Text.Measure(key, Face.Body700, CapText) + 16);

    /// <summary>Several caps in a row: "Q E" is two keys. Returns the width used.</summary>
    public static float CapsWidth(string keys, bool pad) => keys.Split(' ').Sum(k => CapWidth(k, pad) + 4) - 4;

    /// <summary>An outlined key, or a round face button when `pad` is set. Drawn from its left edge, centred on `cy`.</summary>
    public static void Caps(SKCanvas c, string keys, bool pad, float x, float cy, SKColor ink)
    {
        foreach (var key in keys.Split(' '))
        {
            float w = CapWidth(key, pad), r = Round(key, pad) ? CapH / 2 : 4;
            Pen.Style = SKPaintStyle.Stroke; Pen.StrokeWidth = 1.5f; Pen.Color = ink;
            c.DrawRoundRect(x + .75f, cy - CapH / 2 + .75f, w - 1.5f, CapH - 1.5f, r, r, Pen);
            if ("↑→↓←".IndexOf(key) is >= 0 and var turn)
            {
                c.Save(); c.Translate(x + w / 2, cy); c.RotateDegrees(90 * turn);
                Pen.StrokeWidth = 2; Pen.Color = ink;
                c.DrawLine(0, 6, 0, -5, Pen); c.DrawLine(-4.5f, -1, .7f, -6, Pen); c.DrawLine(4.5f, -1, -.7f, -6, Pen);
                c.Restore();
            }
            else Text.Draw(c, key, x + w / 2, Text.CapBaseline(Face.Body700, CapText, cy), Face.Body700, CapText, ink, 0, Align.Center);
            x += w + 4;
        }
    }
}
