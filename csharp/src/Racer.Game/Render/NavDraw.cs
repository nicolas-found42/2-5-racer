using Racer.Core;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Render;

/// <summary>Route markers, storefront signs and the city map (js/navigation.js drawing half).</summary>
public static class NavDraw
{
    private static readonly SKTypeface Mono = SKTypeface.FromFamilyName("Menlo", SKFontStyle.Bold) ?? SKTypeface.Default;

    private static SKPaint Fill(string css) => new() { Color = Pixels.Css(css), IsAntialias = true, Style = SKPaintStyle.Fill };
    private static SKPaint Stroke(string css, float w) => new() { Color = Pixels.Css(css), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w };

    /// <summary>The circles on the road and the arrow that points the way. The canvas is in world space.</summary>
    public static void Markers(SKCanvas ctx, Run run)
    {
        var car = run.Car; var target = run.Target; var ev = run.Event;
        string color = ev != null ? target.Color : (string.IsNullOrEmpty(target.Color) ? "#ffd23f" : target.Color);
        ctx.Save();
        foreach (var p in ev != null ? new[] { target } : Street.Places)
        {
            if (Street.Distance(car, p) > 900 || Array.IndexOf(Street.Shops, p) >= 0) continue;
            ctx.Save();
            ctx.Translate((float)p.X, (float)p.Y);
            string c = string.IsNullOrEmpty(p.Color) ? color : p.Color;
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
                using var font = new SKFont(Mono, 14);
                using var f = Fill(c);
                ctx.DrawText("FINISH", 0, 5, SKTextAlign.Center, font, f);
            }
            ctx.Restore();
        }
        var aim = Navigation.Route(car, target)[1];
        if (Street.Distance(car, target) > 80)
        {
            ctx.Translate((float)car.X, (float)car.Y);
            ctx.RotateRadians((float)Street.Angle(car.X, car.Y, aim.X, aim.Y));
            using var f = Fill(color);
            using var path = new SKPath();
            path.MoveTo(64, 0); path.LineTo(43, -12); path.LineTo(48, 0); path.LineTo(43, 12); path.Close();
            ctx.DrawPath(path, f);
        }
        ctx.Restore();
    }

    /// <summary>Keep signs upright when the chase camera rotates past a storefront.</summary>
    public static void Signs(SKCanvas ctx, Run run, Func<double, double, double> scrX, Func<double, double, double> scrY)
    {
        if (run.Event != null) return;
        ctx.Save();
        using var font = new SKFont(Mono, 11);
        foreach (var p in Street.Places)
        {
            if (Street.Distance(run.Car, p) > 800) continue;
            double y = p.Y - (p.IsRace ? 0 : 83);
            float u = (float)JsRound(scrX(p.X, y)), v = (float)JsRound(scrY(p.X, y)) - 18;
            using (var bg = Fill("#101622")) ctx.DrawRect(u - 26, v - 12, 52, 18, bg);
            using var tint = Fill(p.Color);
            ctx.DrawRect(u - 26, v + 6, 52, 2, tint);
            ctx.DrawText(p.IsRace ? "RACE " + p.Id : p.Name.ToUpperInvariant(), u, v + 1, SKTextAlign.Center, font, tint);
        }
        ctx.Restore();
    }

    /// <summary>The map, drawn square into a canvas of `size` pixels. `atlas` adds place names (the full map screen).</summary>
    public static void Map(SKCanvas ctx, int size, Run run, bool atlas)
    {
        int S = Street.Size, B = Street.Block;
        float scale = size / (float)(S + 420);
        ctx.Save();
        ctx.SetMatrix(new SKMatrix(scale, 0, 210 * scale, 0, scale, 210 * scale, 0, 0, 1));
        using (var p = Fill("#101622")) ctx.DrawRect(-210, -210, S + 420, S + 420, p);
        using (var p = Fill("#244661")) ctx.DrawRect(-210, S + 88, S + 420, 122, p);
        using (var p = Fill("#475469"))
            for (int i = 0; i <= S; i += B) { ctx.DrawRect(-28, i - 28, S + 56, 56, p); ctx.DrawRect(i - 28, -28, 56, S + 56, p); }
        var car = run.Car; var target = run.Target; var ev = run.Event;
        string color = string.IsNullOrEmpty(target.Color) ? "#ffd23f" : target.Color;
        var path = Navigation.Route(car, target);
        if (ev != null) for (int g = run.Gate + 1; g < ev.Gates!.Length; g++) path.Add(ev.Gates[g]);
        using (var line = new SKPath())
        {
            for (int i = 0; i < path.Count; i++) { if (i == 0) line.MoveTo((float)path[i].X, (float)path[i].Y); else line.LineTo((float)path[i].X, (float)path[i].Y); }
            using var st = Stroke(color, 32);
            st.StrokeJoin = SKStrokeJoin.Miter; st.StrokeCap = SKStrokeCap.Butt;
            ctx.DrawPath(line, st);
        }
        void Dot(double x, double y, float r, string fill) { using var f = Fill(fill); ctx.DrawCircle((float)x, (float)y, r, f); }
        if (ev == null) foreach (var p in Street.Places) Dot(p.X, p.Y, 62, p.Color);
        Dot(target.X, target.Y, 100, color);
        Dot(target.X, target.Y, 46, "#111827");
        if (ev == null && atlas)
        {
            using var font = new SKFont(Mono, 92);
            foreach (var p in Street.Places)
            {
                bool shop = Array.IndexOf(Street.Shops, p) >= 0;
                double y = p.Y - (shop ? 148 : 0);
                if (shop)
                {
                    using var st = Stroke(p.Color, 16);
                    ctx.DrawLine((float)p.X, (float)y, (float)p.X, (float)p.Y, st);
                }
                Dot(p.X, y, 76, p.Color);
                using var ink = Fill("#141828");
                ctx.DrawText(p.IsRace ? p.Id : p.Name[..1], (float)p.X, (float)y + 32, SKTextAlign.Center, font, ink);
            }
        }
        foreach (var r in run.Rivals) Dot(r.X, r.Y, 47, "#ff6349");
        ctx.Translate((float)car.X, (float)car.Y);
        ctx.RotateRadians((float)car.A);
        using var arrow = new SKPath();
        arrow.MoveTo(133, 0); arrow.LineTo(-90, 89); arrow.LineTo(-58, 0); arrow.LineTo(-90, -89); arrow.Close();
        using (var st = Stroke("#0a0c11", 16)) { st.StrokeJoin = SKStrokeJoin.Miter; ctx.DrawPath(arrow, st); }
        using (var f = Fill("#ffffff")) ctx.DrawPath(arrow, f);
        ctx.Restore();
    }
}
