using Racer.Core;
using Racer.Game.App;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

/// <summary>What every menu shares: the panel, the prompt bar, scrolling lists, the confirm dialog, the toast and the loading screen.</summary>
public sealed partial class GameUi
{
    private float _k = 1;

    /// <summary>Window points per layout unit. Menus keep the same proportions on a laptop and a television, with a floor for small windows.</summary>
    public static float UiScale(float w, float h) => Math.Clamp(Math.Min(w / 1280, h / 800), .8f, 3);

    /// <summary>Draw the whole UI layer for this frame. `w` and `h` are in points; the canvas is already scaled to points.</summary>
    public void Draw(SKCanvas c, float w, float h, float scale = 1)
    {
        _k = UiScale(w, h);
        c.Save();
        c.Scale(_k);
        _p.Scale = scale * _k;
        // a screen picks its first focus from the controls it has just drawn, so show it with a second pass
        for (int pass = 0; pass < 2; pass++)
        {
            string? focus = _p.FocusKey;
            _p.Begin(c, w / _k, h / _k);
            _p.Locked = _ask != null;
            if (_loading) DrawLoading();
            else if (_screen != "") DrawScreen();
            else if (_app.State == GameState.Race && Run != null) DrawHud();
            _p.Locked = false;
            if (!_loading && _ask != null) DrawAsk(_ask);
            DrawToast();
            _p.End();
            if (_screen == "" || _p.FocusKey == focus) break;
            if (pass == 0) c.Clear(SKColors.Transparent);
        }
        c.Restore();
    }

    private void DrawScreen()
    {
        switch (_screen)
        {
            case "title": DrawTitle(); break;
            case "help": DrawHelp(); break;
            case "pause": DrawPause(); break;
            case "map": DrawMap(); break;
            case "series": DrawSeries(); break;
            case "results": DrawResults(); break;
            case "garage": DrawGarage(); break;
            case "dealer": DrawDealer(); break;
            case "freeroam": DrawFreeRoam(); break;
            case "custom": DrawCustom(); break;
            case "settings": DrawSettings(); break;
        }
    }

    // ----- shared pieces -----
    private float Bottom => _p.H - Unit.Foot;
    private static SKRect RowAt(float y, float width = Unit.Panel, float h = Unit.Row) => new(Unit.Edge - Unit.Pad, y, width - Unit.Edge + Unit.Pad, y + h);

    /// <summary>The panel down the left side with its title. Returns the top of the space below the title.</summary>
    private float Panel(string title, string? over = null, float width = Unit.Panel, bool dimWorld = true)
    {
        var p = _p;
        if (dimWorld) p.Box(new SKRect(width, 0, p.W, p.H), Col.Night.A(.5));
        p.Box(new SKRect(0, 0, width, p.H), Col.Rail.A(dimWorld ? .96 : 1));
        if (over != null) p.Label(Text.Fit(over, Face.Body600, Unit.Body, width - 2 * Unit.Edge), Unit.Edge, 42, Face.Body600, Unit.Body, Col.Dim);
        Heading(title, Unit.Edge, over != null ? 86 : 74, width - 2 * Unit.Edge);
        return 112;
    }

    /// <summary>A title in capitals. A long one gets smaller before it is cut.</summary>
    private void Heading(string title, float x, float baseline, float room)
    {
        title = title.ToUpperInvariant();
        float size = Math.Clamp(Unit.Title * room / Math.Max(1, Text.Measure(title, Face.Disp800, Unit.Title)), Unit.Head, Unit.Title);
        _p.Label(Text.Fit(title, Face.Disp800, size, room), x, baseline, Face.Disp800, size, Col.Paint);
    }

    /// <summary>Your cash, top right. Returns the width it takes.</summary>
    private float Money()
    {
        string cash = Cash(D.Credits);
        _p.Label("Your cash", _p.W - Unit.Edge, 42, Face.Body600, Unit.Body, Col.Dim, Align.Right);
        _p.Figures(cash, _p.W - Unit.Edge, 78, Face.Disp800, Unit.Head + 4, Col.Paint, Align.Right);
        return Math.Max(Text.Measure("Your cash", Face.Body600, Unit.Body), Text.MeasureFigures(cash, Face.Disp800, Unit.Head + 4));
    }

    /// <summary>The prompt bar along the bottom: every key that does something here, and what it does.</summary>
    private void Foot(params (Cue Cue, string Label, string Action, string? Val, bool On)[] prompts)
    {
        var p = _p;
        p.Box(new SKRect(0, Bottom, p.W, p.H), Col.Night);
        float gap = 30, room = p.W - 2 * Unit.Edge, all = prompts.Sum(q => p.PromptWidth(q.Cue, q.Label));
        gap = Math.Min(gap, (room - all) / Math.Max(1, prompts.Length - 1));
        float x = Unit.Edge;
        foreach (var q in prompts)
        {
            float w = p.Prompt(x, Bottom + Unit.Foot / 2, q.Cue, q.Label, q.Action, q.Val, q.On);
            if (w > 0) x += w + gap;
        }
    }
    private static (Cue, string, string, string?, bool) Hint(Cue cue, string label, string action, string? val = null, bool on = true) => (cue, label, action, val, on);

    private (string Where, int At, int Count) _listAt;

    private float _rowH = Unit.Row;

    /// <summary>A scrolling list of whole rows. The chosen row is brought into view when it changes; the wheel moves the view without changing it.</summary>
    private void List(SKRect area, string where, int count, int at, float rowH, Action<int, SKRect> row)
    {
        var p = _p;
        _rowH = rowH;
        area.Bottom = area.Top + MathF.Floor(area.Height / rowH) * rowH;
        _scrollMax = Math.Max(0, count * rowH - area.Height);
        if (_listAt != (where, at, count))
        {
            _scroll = _listAt.Where != where || _listAt.Count != count ? (at + .5f) * rowH - area.Height / 2
                : Math.Min(Math.Max(_scroll, (at + 2) * rowH - area.Height), Math.Max(0, at - 1) * rowH);
            _listAt = (where, at, count);
        }
        _scroll = Math.Clamp(_scroll, 0, _scrollMax);
        float at0 = MathF.Round(_scroll / rowH) * rowH;
        p.C.Save(); p.C.ClipRect(area); p.Clip = area;
        for (int i = Math.Max(0, (int)(at0 / rowH)); i < count && i * rowH - at0 < area.Height; i++)
            row(i, SKRect.Create(area.Left, area.Top + i * rowH - at0, area.Width, rowH));
        p.C.Restore(); p.Clip = null;
        if (_scrollMax <= 0) return;
        float track = area.Height, thumb = Math.Max(28, track * track / (count * rowH)), y = area.Top + (track - thumb) * at0 / _scrollMax;
        p.Box(new SKRect(area.Right + 6, area.Top, area.Right + 10, area.Bottom), Col.Raised);
        p.Box(new SKRect(area.Right + 6, y, area.Right + 10, y + thumb), Col.Faint);
    }

    // ----- confirm -----
    /// <summary>A question that must be answered before anything is spent or lost.</summary>
    private sealed record Ask(string Title, string Line, Func<(string Label, string Value)[]> Rows, string Yes, Action Do, bool Risky = false);
    private Ask? _ask;

    private void DrawAsk(Ask a)
    {
        var p = _p;
        p.Cover();
        p.Box(new SKRect(0, 0, p.W, p.H), Col.Night.A(.72));
        const float w = 480;
        var rows = a.Rows();
        var lines = Text.Wrap(a.Line, Face.Body500, Unit.Lead, w - 2 * 28);
        float h = 92 + lines.Count * 26 + rows.Length * 34 + 28 + 52 + 28, x = (p.W - w) / 2, y = (p.H - h) / 2;
        p.Box(SKRect.Create(x, y, w, h), Col.Rail);
        p.Label(a.Title.ToUpperInvariant(), x + 28, y + 56, Face.Disp800, 38, Col.Paint);
        float at = y + 92;
        foreach (string line in lines) { p.Label(line, x + 28, at, Face.Body500, Unit.Lead, Col.Paint); at += 26; }
        foreach (var (label, value) in rows)
        {
            p.Mid(label, x + 28, at + 12, Face.Body500, Unit.Body, Col.Dim);
            p.Mid(value, x + w - 28, at + 12, Face.Body700, Unit.Lead, Col.Paint, Align.Right);
            at += 34;
        }
        float half = (w - 56 - 12) / 2, by = y + h - 28 - 52;
        p.Button(SKRect.Create(x + 28, by, half, 52), "Cancel", "no");
        p.Button(SKRect.Create(x + 28 + half + 12, by, half, 52), a.Yes, "yes");
        p.Cues.Add((Cue.Back, "no", null));
        p.DefaultFocus(a.Risky ? "no" : "yes");
    }

    private void Answer(bool yes)
    {
        var a = _ask;
        _ask = null; _p.FocusKey = _beforeAsk;
        if (yes) a?.Do(); else _quote = null;
    }
    private string? _beforeAsk;
    private void Confirm(Ask a) { _beforeAsk = _p.FocusKey; _p.FocusKey = null; _ask = a; }

    // ----- loading and toast -----
    private void DrawLoading()
    {
        var p = _p;
        p.Box(new SKRect(0, 0, p.W, p.H), Col.Night);
        p.Label("LOADING", Unit.Edge, p.H - 78, Face.Disp800, Unit.Title, Col.Paint);
        // lane dashes passing under the word
        p.C.Save(); p.C.ClipRect(new SKRect(Unit.Edge, 0, p.W - Unit.Edge, p.H));
        float slide = (float)(_clock * 260 % 120);
        for (float x = Unit.Edge - slide; x < p.W; x += 120) p.Box(SKRect.Create(x, p.H - 52, 72, 8), Col.Lane);
        p.C.Restore();
    }

    private void DrawToast()
    {
        if (_toastA <= 0 || _toast.Length == 0) return;
        var p = _p;
        bool shop = _screen is "garage" or "dealer" or "custom" or "freeroam";
        float w = Text.Measure(_toast, Face.Body700, Unit.Lead) + 48, mid = shop ? Stage.MidX : p.W / 2, x = mid - w / 2;
        p.Alpha = (float)_toastA;
        p.Box(SKRect.Create(x, 128, w, 48), Col.Paint);
        p.Mid(_toast, mid, 152, Face.Body700, Unit.Lead, Col.OnLane, Align.Center);
        p.Alpha = 1;
    }

    // ----- title -----
    /// <summary>The name, upright, with its hyphen painted as a lane dash. Returns the width.</summary>
    public static float Wordmark(SKCanvas c, float x, float baseline, float size, string tail = "RACER")
    {
        using var lane = new SKPaint { Color = Col.Lane, IsAntialias = true };
        float cap = Text.Font(Face.Disp900, size).Metrics.CapHeight, start = x;
        Text.Draw(c, "2", x, baseline, Face.Disp900, size, Col.Paint);
        x += Text.Measure("2", Face.Disp900, size) + size * .05f;
        c.DrawRect(x, baseline - cap / 2 - size * .055f, size * .24f, size * .11f, lane);
        x += size * .29f;
        Text.Draw(c, "5", x, baseline, Face.Disp900, size, Col.Paint);
        x += Text.Measure("5", Face.Disp900, size);
        if (tail.Length == 0) return x - start;
        x += size * .2f;
        Text.Draw(c, tail, x, baseline, Face.Disp900, size, Col.Paint);
        return x + Text.Measure(tail, Face.Disp900, size) - start;
    }

    private void DrawTitle()
    {
        var p = _p;
        // the city shows through; the left side darkens so the menu reads over any street
        using (var shade = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(p.W * .72f, 0), [Col.Night.A(.95), Col.Night.A(.82), Col.Night.A(0)], [0, .5f, 1], SKShaderTileMode.Clamp))
        using (var paint = new SKPaint { Shader = shade }) p.C.DrawRect(0, 0, p.W, p.H, paint);
        float size = Math.Min(136, p.H * .19f), top = 56 + size * .72f;
        Wordmark(p.C, Unit.Edge, top, size);

        const float rowH = 52;
        (string Label, string Action, string? Value)[] rows =
        [
            (D.Intro ? "Drive" : "Start", "drive", null), ("Free roam", "freeroam", null), ("Controls", "help", null), ("Settings", "settings", null), ("Quit", "exit", null),
        ];
        float y = Bottom - 20 - rows.Length * rowH, facts = y - 112;
        var next = Street.NextRace(D);
        (string, string)[] lines = [("Car", Catalog.ById[D.Car].Name), ("Cash", Cash(D.Credits)), ("Races won", $"{Wins()} of {Street.Races.Length}" + (next.IsRace ? "  ·  next " + next.Name : ""))];
        for (int i = 0; i < lines.Length; i++)
        {
            p.Mid(lines[i].Item1, Unit.Edge, facts + 14 + i * 28, Face.Body500, Unit.Body, Col.Dim);
            p.Mid(lines[i].Item2, Unit.Edge + 100, facts + 14 + i * 28, Face.Body600, Unit.Body, Col.Paint, Align.Left, 420);
        }
        for (int i = 0; i < rows.Length; i++)
            p.Row(RowAt(y + i * rowH, 380, rowH - 4), rows[i].Label, rows[i].Action, null, rows[i].Value, large: true);
        p.DefaultFocus("drive");
        p.Prompt(Unit.Edge, Bottom + Unit.Foot / 2, Cue.Select, "Select", "focus");
    }

    /// <summary>Controls and Settings go back to the menu that opened them.</summary>
    private string BackTo => _openedFrom == "pause" ? "pause" : "title-menu";

    // ----- controls -----
    private static readonly (string What, string Keys, string Pad)[] Controls =
    [
        ("Steer", "A D ← →", "Left stick"), ("Accelerate", "W ↑", "RT A"), ("Brake and reverse", "S ↓", "LT X"), ("Handbrake", "Space", "B"),
        ("Nitrous boost", "Shift N", "RB"), ("Start a race, enter a shop", "E", "LB"), ("Put the car back on the road", "R", "Y"), ("City map", "M", "Back"), ("Change camera", "C", ""), ("Menu", "Esc", "Start"),
    ];

    private static readonly (string What, string Keys, string Pad)[] FreeRoamControls =
    [
        ("Steer", "A D ← →", "Left stick"), ("Accelerate", "W ↑", "RT A"), ("Brake and reverse", "S ↓", "LT X"), ("Handbrake", "Space", "B"),
        ("Switch car", "E", "LB"), ("Put the car back on the road", "R", "Y"), ("Change camera", "C", ""), ("Film look", "F", ""), ("Telemetry HUD", "T", "—"), ("Menu", "Esc", "Start"),
    ];

    private void DrawHelp()
    {
        var p = _p;
        bool inFreeRoam = Run?.FreeRoam == true && _openedFrom == "pause";
        bool first = !D.Intro && !inFreeRoam && _openedFrom == "title";
        var list = inFreeRoam ? FreeRoamControls : Controls;
        float y = Panel(first ? "How to play" : "Controls", inFreeRoam ? "Free roam · Stock test drive" : null, Unit.Wide), left = Unit.Edge, col1 = 360, col2 = 530;
        if (first)
        {
            foreach (string line in Text.Wrap("Follow the yellow arrow to a race. Finish first to open the next one. Every finish pays, and the money buys cars and parts.", Face.Body500, Unit.Lead, Unit.Wide - 2 * Unit.Edge))
            { p.Label(line, left, y + 8, Face.Body500, Unit.Lead, Col.Paint); y += 26; }
            y += 12;
        }
        p.Mid("Keyboard", col1, y + 8, Face.Body600, Unit.Small, Col.Dim);
        p.Mid("Controller", col2, y + 8, Face.Body600, Unit.Small, Col.Dim);
        y += 24;
        float pitch = Math.Min(42, (Bottom - 20 - y) / list.Length);
        foreach (var (what, keys, pad) in list)
        {
            p.Rule(left, y, Unit.Wide - Unit.Edge, y, Col.Line);
            p.Mid(what, left, y + pitch / 2, Face.Body600, Unit.Body, Col.Paint);
            Glyphs.Caps(p.C, keys, false, col1, y + pitch / 2, Col.Paint);
            if (pad.Contains("stick")) p.Mid(pad, col2, y + pitch / 2, Face.Body600, Unit.Body, Col.Paint);
            else if (pad == "—") p.Mid("Keyboard only", col2, y + pitch / 2, Face.Body500, Unit.Body, Col.Dim);
            else if (pad.Length > 0) Glyphs.Caps(p.C, pad, true, col2, y + pitch / 2, Col.Paint);
            else p.Mid("In settings", col2, y + pitch / 2, Face.Body500, Unit.Body, Col.Dim);
            y += pitch;
        }
        if (first) Foot(Hint(Cue.Select, "Drive", "go"), Hint(Cue.Back, "Back", "title-menu"));
        else Foot(Hint(Cue.Back, "Back", BackTo));
    }

    // ----- pause -----
    private void DrawPause()
    {
        var p = _p; var run = Run!;
        float y = Panel("Paused", run.Event?.Name ?? (run.FreeRoam ? "Free roam · " + run.Car.Spec.Name : "Free roam"));
        var rows = new List<(string, string, string?)> { ("Resume", "resume", null) };
        if (run.Event != null) { rows.Add(("Restart race", "restart", null)); rows.Add(("Leave race", "quit", null)); }
        else if (run.FreeRoam) rows.Add(("Switch car", "freeroam", null));
        else rows.Add(("City map", "map", null));
        rows.Add(("Controls", "help", null)); rows.Add(("Settings", "settings", null)); rows.Add(("Main menu", "title", null));
        foreach (var (label, action, value) in rows) { p.Row(RowAt(y, h: 50), label, action, null, value, large: true); y += 54; }
        if (run.Event is { } ev)
        {
            y += 24;
            (string, string)[] facts = [("Position", $"{Ordinal(Street.Position(run))} of {run.Rivals.Count + 1}"), ("Gate", $"{run.Gate} of {ev.Gates!.Length} passed"), ("Time", FmtTime(run.T))];
            foreach (var (label, value) in facts) { Fact(label, value, y); y += 34; }
        }
        p.DefaultFocus("resume");
        Foot(Hint(Cue.Select, "Select", "focus"), Hint(Cue.Back, "Resume", "resume"));
    }

    private void Fact(string label, string value, float y, float width = Unit.Panel, SKColor? ink = null)
    {
        _p.Mid(label, Unit.Edge, y + 14, Face.Body500, Unit.Body, Col.Dim);
        _p.Mid(value, width - Unit.Edge, y + 14, Face.Body700, Unit.Lead, ink ?? Col.Paint, Align.Right);
    }

    private static string Ordinal(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => n + "th" };

    // ----- results -----
    private double _oldBest;

    private void DrawResults()
    {
        var p = _p; var run = Run!; var ev = run.Event!; var reward = run.Reward!;
        const float width = 560;
        p.Box(new SKRect(width, 0, p.W, p.H), Col.Night.A(.5));
        p.Box(new SKRect(0, 0, width, p.H), Col.Rail.A(.96));
        p.Label(ev.Name, Unit.Edge, 42, Face.Body600, Unit.Body, Col.Dim);
        bool solo = ev.Mode is EventMode.TimeTrial or EventMode.Drift;
        string title = solo ? reward.Place == 1 ? "Cleared" : "Retry" : Ordinal(reward.Place);
        p.Label(title, Unit.Edge, 146, Face.Disp900, solo ? 76 : 124, Col.Paint);
        bool best = run.T < _oldBest;
        p.Figures(FmtTime(run.T), width - Unit.Edge, 108, Face.Disp800, Unit.Title, Col.Paint, Align.Right);
        string note = !double.IsFinite(_oldBest) ? "First time set" : best ? $"New best, {_oldBest - run.T:0.00} s faster" : "Best " + FmtTime(_oldBest);
        p.Label(note, width - Unit.Edge, 138, Face.Body600, Unit.Body, best && double.IsFinite(_oldBest) ? Col.Good : Col.Dim, Align.Right);

        // everyone who finished, in order; the rest were still driving
        var rows = run.Rivals.Select(r => (Name: Catalog.ById[r.CarId].Name, Time: r.Finished ? r.Time : double.PositiveInfinity, You: false)).ToList();
        rows.Add(("You", run.T, true));
        rows = [.. rows.OrderBy(r => r.Time)];
        float y = 176;
        for (int i = 0; i < rows.Count; i++, y += 46)
        {
            var r = RowAt(y, width, 42);
            if (rows[i].You) p.Box(r, Col.Raised);
            p.Mid((i + 1).ToString(), Unit.Edge, r.MidY, Face.Disp800, 24, rows[i].You ? Col.Paint : Col.Dim);
            p.Mid(rows[i].Name, Unit.Edge + 36, r.MidY, Face.Body600, Unit.Lead, Col.Paint, Align.Left, 280);
            bool done = double.IsFinite(rows[i].Time);
            string time = !done ? "Behind you" : rows[i].You ? FmtTime(rows[i].Time) : (rows[i].Time < run.T ? "−" : "+") + Math.Abs(rows[i].Time - run.T).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " s";
            p.Mid(time, width - Unit.Edge, r.MidY, Face.Body600, Unit.Body, rows[i].You ? Col.Paint : Col.Dim, Align.Right);
        }
        if (solo)
        {
            Fact("Target", Objective(ev), y + 8, width);
            if (ev.Mode == EventMode.Drift) Fact("Score", $"{(int)run.Points} pts", y + 42, width);
            y += 80;
        }
        y += 18;
        Fact("Prize", "+" + Cash(reward.Pay), y, width, Col.Good); y += 34;
        Fact("Cash", Cash(D.Credits), y, width); y += 44;
        int at = Array.IndexOf(Street.Races, ev);
        string news = reward.FirstWin ? at + 1 < Street.Races.Length ? Street.Races[at + 1].Name + " is open" : "You won every race in San Diego"
            : reward.Place == 1 ? "" : "Finish 1st to win this race";
        if (ev.Mode != EventMode.Race)
            news = reward.FirstWin ? $"{run.Car.Spec.Paints[ev.RewardPaint].Name} paint unlocked in Garage"
                : reward.Place == 1 ? "Challenge cleared" : Objective(ev);
        if (news.Length > 0) p.Mid(news, Unit.Edge, y + 12, Face.Body700, Unit.Lead, reward.FirstWin ? Col.Good : Col.Paint);
        y = Bottom - 24 - 2 * 54;
        if (ev.Mode == EventMode.Race) p.Row(RowAt(y, width, 50), "Continue", "quit", large: true);
        else p.Row(RowAt(y, width, 50), "Challenge series", "series", large: true);
        p.Row(RowAt(y + 54, width, 50), "Race again", "restart", large: true);
        p.DefaultFocus(ev.Mode == EventMode.Race ? "quit" : "series");
        Foot(Hint(Cue.Select, "Select", "focus"), Hint(Cue.Back, "Continue", "quit"));
    }

    // ----- settings -----
    private static readonly (string Name, string Title, string About, (string, string)[] Options)[] Options_ =
    [
        ("vol", "Volume", "All sound in the game.", []),
        ("music", "Menu music", "Plays on the title screen and in settings.", [("1", "On"), ("0", "Off")]),
        ("cam", "Camera", "Wide pulls back for traffic. Chase is the classic Midnight Club angle. Close sits low behind the bumper.", [("fixed", "Wide"), ("chase", "Chase"), ("tight", "Close")]),
        ("auto", "Auto accelerate", "The car drives itself forward. You steer and brake.", [("1", "On"), ("0", "Off")]),
        ("assist", "Steering assist", "Light helps you catch a slide. Full steers out of it for you, even against you. Off never helps.", [("off", "Off"), ("light", "Light"), ("full", "Full")]),
        ("mph", "Speed", "Units on the speedometer and in the shops.", [("0", "km/h"), ("1", "mph")]),
        ("vib", "Vibration", "Feel impacts, kerbs, brake lock and tyre slip.", [("1", "On"), ("0", "Off")]),
        ("gfx", "Shadows", "Turn these off if the game runs slowly.", [("1", "On"), ("0", "Off")]),
        ("full", "Full screen", "F11 does the same.", [("1", "On"), ("0", "Off")]),
        ("theme", "Theme", "Craft UI palette tokens verified to WCAG AA contrast.", [("classic", "Classic"), ("artcraft", "ArtCraft"), ("soundcraft", "Sound"), ("tokyo-night", "Tokyo"), ("nord", "Nord")]),
        ("film", "Film look", "LightCraft display tone curve & color grade (press F on the road).", [.. Racer.Game.Render.World3D.LightCraftFilm.Presets.Select(pr => (pr.Id, pr.ShortLabel))]),
    ];

    private string SettingValue(string name) => name switch
    {
        "music" => Set.Music.ToString(),
        "cam" => Set.Cam,
        "auto" => Set.Auto.ToString(),
        "assist" => Set.Assist,
        "mph" => Set.Mph.ToString(),
        "vib" => Set.Vib.ToString(),
        "gfx" => Set.Gfx.ToString(),
        "full" => IsFullscreen?.Invoke() == true ? "1" : "0",
        "theme" => Set.Theme,
        "film" => Set.Film,
        _ => "",
    };

    /// <summary>Left and right stop at the ends, so holding one never flips a switch back and forth. A click or Enter goes round.</summary>
    private void StepSetting(string name, int by, bool round = false)
    {
        if (name == "vol") { NudgeVolume(by * .05); return; }
        var options = Options_.First(o => o.Name == name).Options;
        int i = Array.FindIndex(options, o => o.Item1 == SettingValue(name));
        int to = round ? Wrap(i + by, options.Length) : Math.Clamp(i + by, 0, options.Length - 1);
        if (to != i) Act("set", name + "=" + options[to].Item1);
    }

    private void DrawSettings()
    {
        var p = _p;
        float y = Panel("Settings", null, Unit.Wide);
        bool erase = _openedFrom != "pause";
        float pitch = Math.Min(50, (Bottom - 64 - y) / (Options_.Length + (erase ? 1 : 0)));
        foreach (var o in Options_)
        {
            var r = RowAt(y, Unit.Wide, pitch - 4);
            bool on = p.Focused("opt", o.Name);
            p.Row(r, o.Title, "opt", o.Name, step: by => StepSetting(o.Name, by));
            if (o.Name == "vol")
            {
                p.Slider(new SKRect(r.Right - 330, r.Top, r.Right - 86, r.Bottom), Set.Vol, "vol", on);
                p.Mid($"{Set.Vol * 100:0}%", r.Right - Unit.Pad, r.MidY, Face.Body600, Unit.Body, on ? Col.OnLane : Col.Paint, Align.Right);
            }
            else p.Segments(r.Right - Unit.Pad, r, o.Options, SettingValue(o.Name), "set", o.Name, on);
            y += pitch;
        }
        if (erase) p.Row(RowAt(y, Unit.Wide, pitch - 4), "Erase progress", "askerase", null, "Cars, cash and results");
        p.DefaultFocus("opt");
        string? about = p.FocusKey == "askerase|" ? "Start again from the beginning. Settings are kept." : Options_.FirstOrDefault(o => p.Focused("opt", o.Name)).About;
        if (about != null) p.Mid(about, Unit.Edge, Math.Min(y + (erase ? pitch : 0) + 28, Bottom - 24), Face.Body500, Unit.Body, Col.Dim);
        Foot(Hint(Cue.Turn, "Change", ""), Hint(Cue.Back, "Back", BackTo));
    }
}
