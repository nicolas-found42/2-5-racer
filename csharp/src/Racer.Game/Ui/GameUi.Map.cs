using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

/// <summary>The city from above: the small map while driving and the full one for choosing where to go.</summary>
public sealed partial class GameUi
{
    private static readonly SKColor MapLand = new(0x1d, 0x20, 0x24), MapRoad = new(0x4d, 0x53, 0x5b), MapSea = new(0x14, 0x2a, 0x38);

    private static Glyph PlaceIcon(Place p) => p == Street.Shops[0] ? Glyph.Garage : p == Street.Shops[1] ? Glyph.Dealer : Glyph.Flag;
    /// <summary>Yellow for where you are heading, white for the other races, and each shop's own colour.</summary>
    public static SKColor PlaceColor(Place p, Place target) => p == target || p.Color.Length == 0 ? Col.Lane : p.IsRace ? Col.Paint : Pixels.Color(p.Color);

    /// <summary>Streets, sea and lines in world units. The canvas already maps the world to the screen; `k` is screen units per world unit.</summary>
    private void Streets(SKCanvas c, float k, List<Pt> route, IEnumerable<Pt>? course, SKColor road)
    {
        const int s = Street.Size, half = 28;
        using var ink = new SKPaint { IsAntialias = true, Color = MapSea };
        c.DrawRect(-9000, -9000, s + 18000, s + 18000, ink); // the city is an island
        ink.Color = MapLand; c.DrawRect(-72, -72, s + 144, s + 144, ink);
        ink.Color = road;
        for (int i = 0; i <= s; i += Street.Block) { c.DrawRect(-half, i - half, s + 2 * half, 2 * half, ink); c.DrawRect(i - half, -half, 2 * half, s + 2 * half, ink); }
        ink.Style = SKPaintStyle.Stroke; ink.StrokeJoin = SKStrokeJoin.Miter;
        void Line(IEnumerable<Pt> points, float width, SKColor col)
        {
            using var path = new SKPath();
            bool first = true;
            foreach (var q in points) { if (first) path.MoveTo((float)q.X, (float)q.Y); else path.LineTo((float)q.X, (float)q.Y); first = false; }
            ink.Color = col; ink.StrokeWidth = width / k; c.DrawPath(path, ink);
        }
        if (course != null) Line(course, 4, Col.Paint);
        Line(route, 6, Col.Lane);
    }

    /// <summary>A place marker: its icon, or its number in a race list, dark on its own colour.</summary>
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
        const float k = .15f;
        // it turns with the camera, so up on the map is up the road; with the fixed camera north stays up
        double phi = cam.Fixed ? 0 : cam.Phi;
        float cx = box.MidX, cy = cam.Fixed ? box.MidY : box.Top + box.Height * .64f;
        double cs = Math.Cos(phi), sn = Math.Sin(phi);
        (float X, float Y) At(double x, double y) => (cx + (float)((cs * (x - car.X) - sn * (y - car.Y)) * k), cy + (float)((sn * (x - car.X) + cs * (y - car.Y)) * k));
        c.Save();
        c.ClipRect(box);
        p.Box(box, Col.Rail);
        c.Save();
        c.Translate(cx, cy); c.RotateRadians((float)phi); c.Scale(k); c.Translate(-(float)car.X, -(float)car.Y);
        var route = Navigation.Route(car, run.Target);
        if (run.Event is { } ev) route.AddRange(ev.Gates!.Skip(run.Gate + 1));
        Streets(c, k, route, null, MapRoad);
        c.Restore();
        // markers stay upright, and the target waits at the edge when it is off the map
        const float inset = 16;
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
        float y = Panel("City map", $"{Wins()} of {Street.Races.Length} races won");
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

        // the city, with the way to the highlighted place and the course if it is a race
        var area = new SKRect(Unit.Panel, 0, p.W, Bottom);
        p.Box(area, Col.Night);
        var shown = p.FocusKey is { } key && key.StartsWith("nav|") ? places[int.Parse(key[4..])] : run.Target;
        const float margin = 170;
        float k = Math.Min(area.Width, area.Height) / (Street.Size + 2 * margin);
        float ox = area.MidX - Street.Size * k / 2, oy = area.MidY - Street.Size * k / 2;
        c.Save(); c.ClipRect(area);
        c.Save(); c.Translate(ox, oy); c.Scale(k);
        IEnumerable<Pt>? course = shown.IsRace ? [new Pt(shown.X, shown.Y), .. shown.Gates!] : null;
        Streets(c, k, Navigation.Route(run.Car, shown), course, MapRoad.A(.7));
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
        Foot(Hint(Cue.Select, "Set destination", "focus"), Hint(Cue.Back, "Back to the road", "resume"));
    }
}
