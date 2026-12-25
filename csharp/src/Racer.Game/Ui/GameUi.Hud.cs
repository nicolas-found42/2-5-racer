using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

/// <summary>
/// The driving display. Each corner answers one question: how am I doing, how long has it been, where am I, how fast am I going.
/// The next thing to do is at the top centre, in the line of sight up the road.
/// </summary>
public sealed partial class GameUi
{
    private const float Rim = 24, MapSide = 196;
    private int _place;
    private double _placeT, _stuck;
    private bool _gained;

    /// <summary>Notices a change of place and a car that is trying to move and cannot.</summary>
    private void UpdateHud(double dt)
    {
        if (_screen != "" || Run is not { } run) return;
        _placeT -= dt;
        int place = run.Event != null ? Street.Position(run) : 0;
        if (place != _place)
        {
            if (_place != 0 && place != 0 && run.T > 3) // the grid sorts itself out first
            { _gained = place < _place; _placeT = 1.5; }
            _place = place;
        }
        bool trying = _app.Inp.Thr > .5 || _app.Inp.Brk > .5;
        _stuck = run.State != RunState.Count && trying && run.Car.Speed < 6 ? _stuck + dt : 0;
    }

    private void Plate(SKRect r)
    {
        _p.Box(r, Col.Plate);
        _app.R.Plates.Add(new SKRect(r.Left / _p.W, r.Top / _p.H, r.Right / _p.W, r.Bottom / _p.H));
    }

    private void DrawHud()
    {
        _app.R.Plates.Clear();
        var p = _p; var run = Run!; var ev = run.Event; var car = run.Car;
        if (ev?.Mode is EventMode.TimeTrial or EventMode.Drift)
        {
            bool drift = ev.Mode == EventMode.Drift;
            Plate(SKRect.Create(Rim, Rim, 208, 80));
            string metric = drift ? $"{(int)run.Points} / {ev.Goal}" : FmtTime(ev.Goal);
            string label = drift ? $"Drift points   ×{1 + run.Combo / 3:0.0}" : "Time to beat";
            p.Figures(metric, Rim + 15, Rim + 42, Face.Disp800, 36, Col.Lane);
            p.Label(label, Rim + 15, Rim + 66, Face.Body600, Unit.Body, Col.Paint);
        }
        else if (ev != null) DrawPlace(run);
        if (!run.FreeRoam) DrawGuide(run);
        else DrawTelemetry(run);

        // top right: the clock in a race, stock car badge in Free Roam, your cash in career city
        if (ev != null)
        {
            D.Street.TryGetValue(ev.Id, out var best);
            string time = FmtTime(run.T), under = best != null ? "Best " + FmtTime(best.Time) : "No best time yet";
            bool ahead = false;
            if (run.Splits.Count > 0 && run.T - run.Splits[^1] < 3)
            {
                int i = run.Splits.Count - 1;
                under = $"Gate {i + 1}    {FmtTime(run.Splits[i])}";
                if (best?.Splits is { } splits && i < splits.Length)
                {
                    double delta = run.Splits[i] - splits[i];
                    ahead = delta < 0;
                    under = $"Gate {i + 1}    {delta:+0.00;-0.00;0.00} s";
                }
            }
            float w = Math.Max(Text.MeasureFigures(time, Face.Disp800, 42), Text.Measure(under, Face.Body600, Unit.Body)) + 32;
            Plate(new SKRect(p.W - Rim - w, Rim, p.W - Rim, Rim + 80));
            p.Figures(time, p.W - Rim - 16, Rim + 43, Face.Disp800, 42, Col.Paint, Align.Right);
            p.Label(under, p.W - Rim - 16, Rim + 66, Face.Body600, Unit.Body, ahead ? Col.Good : Col.Dim, Align.Right);
        }
        else if (run.FreeRoam)
        {
            string name = Text.Fit(car.Spec.Name, Face.Body700, Unit.Lead, 340);
            const string tag = "Free roam · Stock";
            float w = Math.Max(Text.Measure(name, Face.Body700, Unit.Lead), Text.Measure(tag, Face.Body600, Unit.Small + 1)) + 32;
            Plate(new SKRect(p.W - Rim - w, Rim, p.W - Rim, Rim + 64));
            p.Label(name, p.W - Rim - 16, Rim + 28, Face.Body700, Unit.Lead, Col.Paint, Align.Right);
            p.Label(tag, p.W - Rim - 16, Rim + 50, Face.Body600, Unit.Small + 1, Col.Dim, Align.Right);
        }
        else
        {
            string cash = Cash(D.Credits);
            float w = Text.MeasureFigures(cash, Face.Disp800, 34) + 32;
            Plate(new SKRect(p.W - Rim - w, Rim, p.W - Rim, Rim + 52));
            p.Figures(cash, p.W - Rim - 16, Rim + 38, Face.Disp800, 34, Col.Paint, Align.Right);
        }

        // bottom left: the streets around you, with quick keys
        var map = SKRect.Create(Rim, p.H - Rim - MapSide - 40, MapSide, MapSide);
        // controller button names are longer than keys, so the strip may need more room than the map
        float leftPrompt = run.FreeRoam ? p.PromptWidth(Cue.Use, "Cars") + 22 : (ev == null ? p.PromptWidth(Cue.Map, "Map") + 22 : 0);
        float strip = p.PromptWidth(Cue.Menu, "Menu") + leftPrompt + 28;
        map.Right = map.Left + Math.Max(MapSide, strip);
        Plate(new SKRect(map.Left, map.Top, map.Right, map.Bottom + 40));
        DrawMinimap(map, run);
        float x = map.Left + 14, cy = map.Bottom + 20;
        if (run.FreeRoam) x += p.Prompt(x, cy, Cue.Use, "Cars", "hud-freeroam") + 22;
        else if (ev == null) x += p.Prompt(x, cy, Cue.Map, "Map", "hud-map") + 22;
        p.Prompt(x, cy, Cue.Menu, "Menu", "hud-pause");

        DrawSpeed(car);
        DrawOffer(run);
        DrawCount(run);
    }

    private void DrawPlace(Run run)
    {
        var p = _p;
        int place = Street.Position(run);
        string text = Ordinal(place), of = "of " + (run.Rivals.Count + 1);
        float w = Math.Max(Text.Measure("2nd", Face.Disp900, 78), Text.Measure(text, Face.Disp900, 78)), all = w + Text.Measure(of, Face.Body600, Unit.Lead) + 42;
        Plate(SKRect.Create(Rim, Rim, all, 80));
        p.Label(text, Rim + 16, Rim + 66, Face.Disp900, 78, _placeT > 0 ? _gained ? Col.Good : Col.Bad : Col.Paint);
        p.Label(of, Rim + 26 + w, Rim + 66, Face.Body600, Unit.Lead, Col.Dim);
    }

    /// <summary>Which way to go and how far: the next gate and the turn after it in a race, the destination in the city.</summary>
    private void DrawGuide(Run run)
    {
        var p = _p; var ev = run.Event; var target = run.Target;
        var route = Navigation.Route(run.Car, target);
        double routeDist = 0;
        for (int i = 1; i < route.Count; i++) routeDist += Street.Distance(route[i - 1].X, route[i - 1].Y, route[i].X, route[i].Y);
        if (routeDist <= 1) routeDist = Street.Distance(run.Car, target);
        string distance = ev == null && Street.Nearby(run.Car) == target ? "Here" : $"{RoundHalfUp(routeDist / 7.5)} m", under;
        Glyph icon;
        if (ev != null)
        {
            int left = ev.Gates!.Length - run.Gate;
            if (left <= 1) { icon = Glyph.Flag; under = "Finish"; }
            else
            {
                // Compute upcoming turn from actual road-route tangents entering & leaving the gate (never straight gate-to-gate chords!)
                var legs = Street.RaceLegs(ev);
                var legIn = legs[run.Gate];
                var legOut = legs[run.Gate + 1];
                var pIn = legIn.Count >= 2 ? legIn[^2] : new Pt(ev.X, ev.Y);
                var pOut = legOut.Count >= 2 ? legOut[1] : ev.Gates[run.Gate + 1];
                double angIn = Street.Angle(pIn.X, pIn.Y, target.X, target.Y);
                double angOut = Street.Angle(target.X, target.Y, pOut.X, pOut.Y);
                double turn = AngDiff(angOut, angIn);
                icon = turn > 0.42 ? Glyph.Right : turn < -0.42 ? Glyph.Left : Glyph.Straight;
                under = $"Gate {run.Gate + 1} of {ev.Gates.Length}";
            }
        }
        else { icon = PlaceIcon(target); under = target.Name; }
        // facing away from where the road route leads: always worth saying in a race, unless backing up that way
        var aim = route.Count > 2 && Street.Distance(run.Car.X, run.Car.Y, route[1].X, route[1].Y) < 40 ? route[2] : route[1];
        double off = Math.Abs(Math.IEEERemainder(Street.Angle(run.Car.X, run.Car.Y, aim.X, aim.Y) - run.Car.A, Math.Tau));
        if (run.Car.Vf > (ev != null ? -6 : 30) && off > 2.1 && Street.Distance(run.Car, target) > 80) { icon = Glyph.Around; under = "Turn around"; }
        float text = Math.Max(Text.MeasureFigures("0000 m", Face.Disp800, 42), Text.Measure(under, Face.Body600, Unit.Body)), w = 78 + text + 20, x = (p.W - w) / 2;
        Plate(SKRect.Create(x, Rim, w, 80));
        p.Icon(icon, x + 42, Rim + 40, 46, Col.Lane);
        p.Figures(distance, x + 78, Rim + 43, Face.Disp800, 42, Col.Paint);
        p.Label(under, x + 78, Rim + 66, Face.Body600, Unit.Body, Col.Dim);
        if (ev == null) return;
        // one pip a gate, filled as you pass them
        int count = ev.Gates!.Length;
        float gap = 4, pip = (w - gap * (count - 1)) / count;
        for (int i = 0; i < count; i++) p.Box(SKRect.Create(x + i * (pip + gap), Rim + 84, pip, 6), i < run.Gate ? Col.Lane : i == run.Gate ? Col.Paint : Col.Plate);
    }

    private void DrawSpeed(Car car)
    {
        var p = _p;
        const float w = 248, h = 136;
        var r = SKRect.Create(p.W - Rim - w, p.H - Rim - h, w, h);
        Plate(r);
        // engine speed: thin upright bars, the last of them red
        const int bars = 24;
        float pitch = (w - 32 + 2) / bars;
        int lit = (int)Math.Round(Clamp((car.Rpm - .2) / .8, 0, 1) * bars);
        for (int i = 0; i < bars; i++)
            p.Box(SKRect.Create(r.Left + 16 + i * pitch, r.Top + 14, pitch - 2, 16), i >= lit ? Col.Line : i >= bars - 3 ? Col.Bad : Col.Paint);
        // Nitrous bar in career; clean stock throttle/load bar in pure stock Free Roam
        float nw = w - 32;
        p.Box(SKRect.Create(r.Left + 16, r.Top + 36, nw, 6), Col.Line);
        if (Run?.FreeRoam == true)
        {
            double load = car.Brk > 0.05 ? car.Brk : car.Thr;
            var loadCol = car.Brk > 0.05 ? Col.Bad : Col.Instrument;
            p.Box(SKRect.Create(r.Left + 16, r.Top + 36, (float)(nw * Clamp(load, 0, 1)), 6), loadCol);
        }
        else
        {
            var nitroCol = car.NitroOn ? new SKColor(0x52, 0xe4, 0xff) : new SKColor(0x3a, 0x9c, 0xf6);
            p.Box(SKRect.Create(r.Left + 16, r.Top + 36, (float)(nw * Clamp(car.Nitro, 0, 1)), 6), nitroCol);
        }
        string gear = car.Vf < -1 ? "R" : car.Gear.ToString();
        p.Label("Gear", r.Left + 16, r.Bottom - 56, Face.Body600, Unit.Small, Col.Dim);
        p.Figures(gear, r.Left + 16, r.Bottom - 16, Face.Disp800, 44, Col.Paint);
        string unit = Set.Mph != 0 ? "mph" : "km/h";
        float uw = Text.Measure("km/h", Face.Body600, Unit.Body);
        p.Label(unit, r.Right - 16, r.Bottom - 16, Face.Body600, Unit.Body, Col.Dim, Align.Right);
        p.Figures(Speed(car.Speed).ToString(), r.Right - 16 - uw - 8, r.Bottom - 16, Face.Disp800, 88, Col.Paint, Align.Right);
    }

    /// <summary>The one thing you can do right here: start a race, enter a shop, or put a stuck car back on the road.</summary>
    private void DrawOffer(Run run)
    {
        var p = _p;
        var near = !run.FreeRoam && run.Event == null ? Street.Nearby(run.Car) : null;
        Cue cue = Cue.Use; string text, more = "", action = "hud-action"; bool open = true;
        if (_stuck > 1.5) { cue = Cue.Reset; text = "Put the car back on the road"; action = "hud-reset"; more = run.Event != null ? "+1 s" : run.FreeRoam ? "Boulevard" : "At the garage"; }
        else if (near == null) return;
        else if (!Street.Unlocked(D, near)) { open = false; text = $"Win {Street.Races[Array.IndexOf(Street.Races, near) - 1].Name} to open {near.Name}"; }
        else if (near.IsRace) { text = "Start " + near.Name; more = Cash(near.Prize) + " to win"; }
        else text = "Enter " + near.Name;
        float main = open ? p.PromptWidth(cue, text) : 30 + Text.Measure(text, Face.Body600, Unit.Body), extra = more.Length > 0 ? Text.Measure(more, Face.Body600, Unit.Body) + 18 : 0;
        float w = main + extra + 40, x = (p.W - w) / 2, y = Rim + 98;
        Plate(SKRect.Create(x, y, w, 52));
        if (open) p.Prompt(x + 20, y + 26, cue, text, action);
        else { p.Icon(Glyph.Lock, x + 30, y + 26, 20, Col.Dim); p.Mid(text, x + 50, y + 26, Face.Body600, Unit.Body, Col.Paint); }
        if (extra > 0) p.Mid(more, x + w - 20, y + 26, Face.Body600, Unit.Body, Col.Dim, Align.Right);
    }

    private void DrawCount(Run run)
    {
        bool go = run.Event != null && run.State == RunState.Run && run.T < .65;
        if (run.State != RunState.Count && !go) return;
        var p = _p;
        if (run.Event == Street.Races[0])
        {
            float cx = p.W * .5f, y = Rim + 113;
            const float span = 372;
            var box = SKRect.Create(cx - span / 2, y, span, 76);
            p.Box(box, Col.Plate);
            p.Box(SKRect.Create(box.Left, y, 6, 76), go ? Col.Good : Col.Lane);
            p.Mid(run.Event.Name.ToUpperInvariant(), box.Left + 22, y + 25, Face.Body700, 18, Col.Paint, Align.Left, 250);
            int lamps = (int)Math.Ceiling(run.Count);
            for (int i = 0; i < 3; i++)
                p.Box(SKRect.Create(box.Left + 22 + i * 84, y + 46, 78, 10), go ? Col.Good : i < lamps ? Col.Bad : Col.Raised);
            p.Mid(go ? "GO" : lamps.ToString(), box.Right - 46, y + 38, Face.Disp900, go ? 48 : 62, go ? Col.Good : Col.Paint, Align.Center);
            return;
        }
        const float side = 172;
        var r = SKRect.Create((p.W - side) / 2, p.H * .22f, side, side);
        int n = (int)Math.Ceiling(run.Count);
        p.Box(r, go ? Col.Lane : Col.Plate);
        p.Label(go ? "GO" : n.ToString(), r.MidX, Text.CapBaseline(Face.Disp900, go ? 128 : 168, r.MidY), Face.Disp900, go ? 128 : 168, go ? Col.OnLane : Col.Paint, Align.Center);
        // three lamps go out one by one
        for (int i = 0; i < 3 && !go; i++) p.Box(SKRect.Create(r.Left + i * (side + 6) / 3, r.Bottom + 6, (side - 12) / 3, 8), i < n ? Col.Bad : Col.Plate);
    }
}
