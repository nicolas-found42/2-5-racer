using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

/// <summary>San Diego from above: the rotating GPS minimap while driving and the full city map for choosing destinations.</summary>
public sealed partial class GameUi
{
    private static readonly SKColor MapLand = new(0x1b, 0x1f, 0x28), MapRoad = new(0x52, 0x5b, 0x6b), MapSea = new(0x11, 0x26, 0x3a), MapPark = new(0x1b, 0x31, 0x26);
    private static SKPath? _sdRoadPath;
    private static SKPath? _sdWaterPath;
    private static SKPath? _sdParkPath;

    private static Glyph PlaceIcon(Place p) => p == Street.Shops[0] ? Glyph.Garage : p == Street.Shops[1] ? Glyph.Dealer : Glyph.Flag;
    public static SKColor PlaceColor(Place p, Place target) => p == target || p.Color.Length == 0 ? Col.Lane : p.IsRace ? Col.Paint : Pixels.Color(p.Color);

    /// <summary>Shared city map projection for both DrawMap and UI tests.</summary>
    public static (float K, float Ox, float Oy) MapTransform(SKRect area)
    {
        var sd = SanDiegoMap.Current;
        const float pad = 28;
        float k = Math.Min((area.Width - 2 * pad) / sd.MapW, (area.Height - 2 * pad) / sd.MapH);
        float ox = area.MidX - sd.MapW * k * 0.5f;
        float oy = area.MidY - sd.MapH * k * 0.5f;
        return (k, ox, oy);
    }

    private static void EnsureMapPaths()
    {
        if (_sdRoadPath != null) return;
        var sd = SanDiegoMap.Current;
        var roads = new SKPath();
        for (int i = 0; i < sd.Edges.Length; i++)
        {
            var e = sd.Edges[i];
            var a = sd.Nodes[e.U]; var b = sd.Nodes[e.V];
            roads.MoveTo(a.X, a.Y);
            roads.LineTo(b.X, b.Y);
        }
        var water = new SKPath();
        var park = new SKPath();
        float cu = sd.CellU;
        for (int gy = 0; gy < sd.GridH; gy++)
            for (int gx = 0; gx < sd.GridW; gx++)
            {
                var sf = (SanDiegoSurface)sd.Surface[gy * sd.GridW + gx];
                if (sf == SanDiegoSurface.Water) water.AddRect(SKRect.Create(gx * cu, gy * cu, cu + 1, cu + 1));
                else if (sf == SanDiegoSurface.Park) park.AddRect(SKRect.Create(gx * cu, gy * cu, cu + 1, cu + 1));
            }
        _sdRoadPath = roads;
        _sdWaterPath = water;
        _sdParkPath = park;
    }

    /// <summary>Draws San Diego's real streets, bay water, parks, race course, and active GPS route in world units.</summary>
    private void Streets(SKCanvas c, float k, List<Pt> route, IEnumerable<Pt>? course, SKColor road)
    {
        EnsureMapPaths();
        var sd = SanDiegoMap.Current;
        using var ink = new SKPaint { IsAntialias = true, Color = MapSea };
        c.DrawRect(-4000, -4000, sd.MapW + 8000, sd.MapH + 8000, ink);
        ink.Color = MapLand;
        c.DrawRect(0, 0, sd.MapW, sd.MapH, ink);
        ink.Color = MapSea;
        c.DrawPath(_sdWaterPath!, ink);
        ink.Color = MapPark;
        c.DrawPath(_sdParkPath!, ink);

        ink.Style = SKPaintStyle.Stroke;
        ink.StrokeCap = SKStrokeCap.Round;
        ink.StrokeJoin = SKStrokeJoin.Round;
        ink.Color = road;
        ink.StrokeWidth = Math.Max(75f, 1.8f / k);
        c.DrawPath(_sdRoadPath!, ink);

        void Line(IEnumerable<Pt> points, float width, SKColor col)
        {
            using var path = new SKPath();
            bool first = true;
            foreach (var q in points)
            {
                if (first) path.MoveTo((float)q.X, (float)q.Y);
                else path.LineTo((float)q.X, (float)q.Y);
                first = false;
            }
            ink.Color = col; ink.StrokeWidth = width / k; c.DrawPath(path, ink);
        }
        if (course != null) Line(course, 4, Col.Paint);
        Line(route, 6, Col.Lane);
    }

    private void Marker(Place place, float x, float y, float size, bool dim = false, bool number = false)
    {
        var p = _p;
        p.Box(SKRect.Create(x - size / 2 - 2, y - size / 2 - 2, size + 4, size + 4), Col.Night);
        p.Box(SKRect.Create(x - size / 2, y - size / 2, size, size), dim ? Col.Faint : PlaceColor(place, Run!.Target));
        if (number && place.IsRace) p.Mid(place.Id, x, y, Face.Disp800, size * .85f, Col.OnLane, Align.Center);
        else p.Icon(PlaceIcon(place), x, y, size * .78f, Col.OnLane);
    }

    private void You(float x, float y, float size, double angle)
    {
        var c = _p.C;
        c.Save(); c.Translate(x, y); c.RotateRadians((float)angle);
        using var arrow = new SKPath();
        arrow.MoveTo(size, 0); arrow.LineTo(-size * .75f, size * .72f); arrow.LineTo(-size * .4f, 0); arrow.LineTo(-size * .75f, -size * .72f); arrow.Close();
        using var ink = new SKPaint { IsAntialias = true, Color = Col.Night, Style = SKPaintStyle.Stroke, StrokeWidth = 4 };
        c.DrawPath(arrow, ink);
        ink.Color = SKColors.White; ink.Style = SKPaintStyle.Fill; c.DrawPath(arrow, ink);
        c.Restore();
    }

    private void DrawMinimap(SKRect box, Run run)
    {
        var p = _p; var c = p.C; var car = run.Car; var cam = _app.R.Cam;
        const float k = .045f; // ~400m visible across the MC3-style corner GPS minimap
        double phi = cam.Phi;
        float cx = box.MidX, cy = box.Top + box.Height * .64f;
        double cs = Math.Cos(phi), sn = Math.Sin(phi);
        (float X, float Y) At(double x, double y) => (cx + (float)((cs * (x - car.X) - sn * (y - car.Y)) * k), cy + (float)((sn * (x - car.X) + cs * (y - car.Y)) * k));
        c.Save();
        c.ClipRect(box);
        p.Box(box, Col.Rail);
        c.Save();
        c.Translate(cx, cy); c.RotateRadians((float)phi); c.Scale(k); c.Translate(-(float)car.X, -(float)car.Y);
        var route = run.FreeRoam ? [] : Navigation.Route(car, run.Target);
        IEnumerable<Pt>? upcoming = run.Event is { } ev ? Street.CoursePath(ev, run.Gate + 1) : null;
        Streets(c, k, route, upcoming, MapRoad);
        c.Restore();
        const float inset = 16;
        if (!run.FreeRoam)
        {
            if (run.Event == null)
                foreach (var place in Street.Places)
                {
                    if (place == run.Target) continue;
                    var (x, y) = At(place.X, place.Y);
                    if (box.Contains(x, y)) Marker(place, x, y, 18, !Street.Unlocked(D, place));
                }
            var (tx, ty) = At(run.Target.X, run.Target.Y);
            tx = Math.Clamp(tx, box.Left + inset, box.Right - inset); ty = Math.Clamp(ty, box.Top + inset, box.Bottom - inset);
            if (run.Event == null || run.Gate == run.Event.Gates!.Length - 1) Marker(run.Target, tx, ty, 22);
            else { p.Box(SKRect.Create(tx - 9, ty - 9, 18, 18), Col.Night); p.Box(SKRect.Create(tx - 7, ty - 7, 14, 14), Col.Lane); }
        }
        using (var ink = new SKPaint { IsAntialias = true })
            foreach (var r in run.Rivals)
            {
                var (x, y) = At(r.X, r.Y);
                if (!box.Contains(x, y)) continue;
                ink.Color = Col.Night; c.DrawCircle(x, y, 8, ink);
                ink.Color = Col.Bad; c.DrawCircle(x, y, 6, ink);
            }
        You(cx, cy, 13, car.A + phi);
        c.Restore();
    }

    private void DrawMap()
    {
        var p = _p; var c = p.C; var run = Run!;
        float y = Panel("San Diego", $"{Wins()} of {Street.Races.Length} races won");
        var places = Street.Places;
        p.DefaultFocusOn("nav", Array.IndexOf(places, run.Target).ToString());
        const float rowH = 64;
        for (int i = 0; i < places.Length; i++)
        {
            var place = places[i];
            bool open = Street.Unlocked(D, place);
            D.Street.TryGetValue(place.Id, out var best);
            string under = !open ? "Win " + places[i - 1].Name + " first"
                : place.IsRace ? best != null ? $"Best {Ordinal(best.Place)}, {FmtTime(best.Time)}" : $"{place.Gates!.Length} gates, not raced yet"
                : place == Street.Shops[0] ? "Switch, tune, paint and sell cars" : "Buy a car";
            var r = RowAt(y, h: rowH - 4);
            var (ink, soft) = p.RowFill(r, p.Focused("nav", i.ToString()), false, open);
            if (open) Marker(place, r.Left + 30, r.MidY, 28, number: true);
            else p.Icon(Glyph.Lock, r.Left + 30, r.MidY, 24, Col.Faint);
            p.Mid(place.Name, r.Left + 62, r.MidY - 11, Face.Body700, Unit.Lead, ink);
            p.Mid(under, r.Left + 62, r.MidY + 13, Face.Body500, Unit.Small + 1, soft);
            if (place.IsRace) p.Mid(Cash(place.Prize), r.Right - Unit.Pad, r.MidY - 11, Face.Body700, Unit.Lead, ink, Align.Right);
            if (run.Target == place) p.Mid("Destination", r.Right - Unit.Pad, r.MidY + 13, Face.Body600, Unit.Small + 1, soft, Align.Right);
            if (open) p.AddHit(r, "nav", i.ToString(), true);
            y += rowH;
        }

        p.Row(RowAt(y + 8, h: 54), "Challenge series", "series", null, $"{Street.SeriesWins(D)} / 3", large: true);
        var area = new SKRect(Unit.Panel, 0, p.W, Bottom);
        p.Box(area, Col.Night);
        var shown = p.FocusKey is { } key && key.StartsWith("nav|") ? places[int.Parse(key[4..])] : run.Target;
        var (k, ox, oy) = MapTransform(area);
        c.Save(); c.ClipRect(area);
        c.Save(); c.Translate(ox, oy); c.Scale(k);
        IEnumerable<Pt>? course = shown.IsRace ? Street.CoursePath(shown, 0) : null;
        Streets(c, k, Navigation.Route(run.Car, shown), course, MapRoad.A(.85));
        c.Restore();
        if (shown.IsRace)
        {
            var end = shown.Gates![^1];
            p.Box(SKRect.Create(ox + (float)end.X * k - 13, oy + (float)end.Y * k - 13, 26, 26), Col.Paint);
            p.Icon(Glyph.Flag, ox + (float)end.X * k + 1, oy + (float)end.Y * k, 20, Col.OnLane);
        }
        for (int i = 0; i < places.Length; i++)
        {
            var place = places[i];
            bool open = Street.Unlocked(D, place);
            float mx = ox + (float)place.X * k, my = oy + (float)place.Y * k;
            Marker(place, mx, my, place == shown ? 34 : 26, !open, true);
            if (open) p.AddHit(SKRect.Create(mx - 20, my - 20, 40, 40), "nav", i.ToString());
        }
        You(ox + (float)run.Car.X * k, oy + (float)run.Car.Y * k, 16, run.Car.A);
        c.Restore();
        Foot(Hint(Cue.Select, p.Focused("series", null) ? "Open series" : "Set destination", "focus"), Hint(Cue.Back, "Back to the road", "resume"));
    }
}
