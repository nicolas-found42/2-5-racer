using Racer.Core;
using Racer.Game.Ui;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Render;

/// <summary>Route markers and storefront signs, drawn into the world.</summary>
public static class NavDraw
{
    private static SKPaint Fill(SKColor color) => new() { Color = color, IsAntialias = true, Style = SKPaintStyle.Fill };
    private static SKPaint Stroke(SKColor color, float w) => new() { Color = color, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w };

    /// <summary>The circles on the road and the arrow that points the way. The canvas is in world space.</summary>
    public static void Markers(SKCanvas ctx, Run run)
    {
        var car = run.Car; var target = run.Target; var ev = run.Event;
        ctx.Save();
        foreach (var p in ev != null ? new[] { target } : Street.Places)
        {
            if (Street.Distance(car, p) > 900 || Array.IndexOf(Street.Shops, p) >= 0) continue;
            ctx.Save();
            ctx.Translate((float)p.X, (float)p.Y);
            var c = GameUi.PlaceColor(p, target);
            using (var stroke = Stroke(c, 4)) ctx.DrawCircle(0, 0, 78, stroke);
            using (var fill = Fill(c)) { fill.Color = fill.Color.WithAlpha(Pixels.Clamp8(.14 * 255)); ctx.DrawCircle(0, 0, 78, fill); }
            Pt? next = ev != null && run.Gate + 1 < ev.Gates!.Length ? ev.Gates[run.Gate + 1] : null;
            if (next is { } n)
            {
                ctx.RotateRadians((float)Street.Angle(p.X, p.Y, n.X, n.Y));
                foreach (int x in new[] { -13, 9 })
                {
                    using var path = new SKPath();
                    path.MoveTo(x - 9, -22); path.LineTo(x + 12, 0); path.LineTo(x - 9, 22);
                    using var st = Stroke(c, 9);
                    ctx.DrawPath(path, st);
                }
            }
            else if (ev != null)
            {
                Text.Draw(ctx, "FINISH", 0, Text.CapBaseline(Face.Disp900, 40, 0), Face.Disp900, 40, c, 0, Align.Center);
            }
            ctx.Restore();
        }
        var aim = Navigation.Route(car, target)[1];
        if (Street.Distance(car, target) > 80)
        {
            ctx.Translate((float)car.X, (float)car.Y);
            ctx.RotateRadians((float)Street.Angle(car.X, car.Y, aim.X, aim.Y));
            using var f = Fill(Col.Lane);
            using var path = new SKPath();
            path.MoveTo(64, 0); path.LineTo(43, -12); path.LineTo(48, 0); path.LineTo(43, 12); path.Close();
            ctx.DrawPath(path, f);
        }
        ctx.Restore();
    }

    /// <summary>Signs stay upright when the chase camera rotates past a storefront. One that would touch a taken pixel area is left out.</summary>
    public static void Signs(SKCanvas ctx, Run run, Func<double, double, double> scrX, Func<double, double, double> scrY, List<SKRect> taken)
    {
        if (run.Event != null) return;
        ctx.Save();
        foreach (var p in Street.Places)
        {
            if (Street.Distance(run.Car, p) > 800) continue;
            double y = p.Y - (p.IsRace ? 0 : 83);
            float u = (float)RoundHalfUp(scrX(p.X, y)), v = (float)RoundHalfUp(scrY(p.X, y)) - 18;
            const float size = 15;
            float half = Text.Measure(p.Name, Face.Body700, size) / 2 + 7;
            var sign = ctx.TotalMatrix.MapRect(new SKRect(u - half, v - 14, u + half, v + 9));
            if (taken.Exists(sign.IntersectsWith)) continue;
            using (var bg = Fill(Col.Night)) ctx.DrawRect(u - half, v - 14, half * 2, 20, bg);
            using (var tint = Fill(GameUi.PlaceColor(p, run.Target))) ctx.DrawRect(u - half, v + 6, half * 2, 3, tint);
            Text.Draw(ctx, p.Name, u, Text.CapBaseline(Face.Body700, size, v - 4), Face.Body700, size, Col.Paint, 0, Align.Center);
        }
        ctx.Restore();
    }
}
