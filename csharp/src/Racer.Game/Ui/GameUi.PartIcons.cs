using Racer.Core;
using SkiaSharp;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    // Compact silhouettes stay legible at controller distance, even at the 800 × 520 layout.
    private static void PartIcon(SKCanvas c, float x, float y, float radius, string slot, int option, bool selected)
    {
        c.Save();
        c.Translate(x, y); c.Scale(radius / 24);
        var main = selected ? Tar : Paper;
        var edge = selected ? Paper : Violet;
        using var ink = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
        void Line(float x0, float y0, float x1, float y1, float width, SKColor color)
        {
            ink.Color = color; ink.StrokeWidth = width;
            c.DrawLine(x0, y0, x1, y1, ink);
        }
        if (slot is "rims" or "rearrims")
        {
            int[] counts = [4, 5, 6, 10, 5, 5, 9, 14, 12, 5, 6, 3, 8, 9, 16, 6, 3];
            ink.Color = Tar; c.DrawCircle(0, 0, 23, ink);
            ink.Style = SKPaintStyle.Stroke;
            ink.Color = selected ? Paper : Violet; ink.StrokeWidth = option is 9 or 10 ? 5 : 2.5f;
            c.DrawCircle(0, 0, 19, ink);
            int n = counts[option % counts.Length];
            float width = option is 11 or 13 ? 7 : n > 8 ? 2 : 3.5f;
            for (int i = 0; i < n; i++)
            {
                float bend = option is 8 or 12 ? 6 : 0;
                if (option is 4 or 5 or 6 or 14)
                {
                    float split = option == 5 ? 11 : 5;
                    Line(0, -4, 0, -split, 3, Paper);
                    Line(0, -split, -4, -17, 2, Paper);
                    Line(0, -split, 4, -17, 2, Paper);
                }
                else Line(0, -4, bend, -16, width, Paper);
                c.RotateDegrees(360f / n);
            }
            ink.Color = Paper; ink.StrokeWidth = 2; c.DrawCircle(0, 0, 4, ink);
        }
        else
        {
            // A rear-quarter view. The wing uprights and blade angle identify the style.
            Line(-29, 11, 12, 16, 5, main);
            Line(12, 16, 29, 8, 5, main);
            Line(-28, 7, 12, 12, 2, edge);
            Line(12, 12, 28, 5, 2, edge);
            if (option is 1 or 2)
            {
                Line(-27, 9, -31, option == 1 ? 5 : -5, 4, main);
                Line(-31, option == 1 ? 5 : -5, 12, option == 1 ? 9 : -1, 5, main);
                Line(12, option == 1 ? 9 : -1, 14, 15, 4, main);
            }
            if (option >= 3)
            {
                float z = option == 4 ? -18 : option == 3 ? -9 : -14;
                foreach (int k in new[] { -18, 6 })
                {
                    Line(k, 12, k + (option == 4 ? 8 : -4), z + 3, 4, main);
                    if (option == 4) Line(k + 8, z + 3, k + 2, z, 3, main);
                }
                Line(-34, z, 21, z + 5, 5, main);
                Line(21, z + 5, 34, z, 5, main);
                if (option == 5) Line(-31, z + 7, 22, z + 12, 3, main);
                else { Line(-34, z - 4, -34, z + 6, 4, main); Line(20, z, 20, z + 10, 4, main); }
            }
        }
        c.Restore();
    }
}
