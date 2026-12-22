using SkiaSharp;

namespace Racer.Game.Ui;

/// <summary>One key and the gamepad button that does the same thing. An empty name means that device has none.</summary>
public readonly record struct Cue(string Key, string Code, string Pad, int Button)
{
    public static readonly Cue
        Select = new("Enter", "Enter", "A", 0), Back = new("Esc", "Escape", "B", 1), Alt = new("V", "KeyV", "X", 2), Extra = new("F", "KeyF", "Y", 3),
        Bench = new("B", "KeyB", "Y", 3), Prev = new("Q", "KeyQ", "LB", 4), Next = new("E", "KeyE", "RB", 5), Turn = new("← →", "", "← →", -1),
        Find = new("/", "Slash", "", -1),
        Use = new("E", "", "LB", -1), Map = new("M", "", "Back", -1), Menu = new("Esc", "", "Start", -1), Reset = new("R", "", "Y", -1);
}

/// <summary>A clickable region found while drawing the last frame.</summary>
public sealed class Hit
{
    public SKRect R;
    public string Action = "";
    public string? Val;
    /// <summary>Arrow keys and the D-pad stop here. The rest answer to the pointer only.</summary>
    public bool Nav;
    /// <summary>Left and right change this control's value instead of moving the focus.</summary>
    public Action<int>? Step;
    public string Key => Action + "|" + Val;
}

/// <summary>
/// Immediate-mode drawing surface for the menus and HUD. Screens are drawn every frame in layout units; each widget that can be
/// clicked leaves a <see cref="Hit"/> behind, and pointer or keyboard input is resolved against the previous frame's hits.
/// One control has the focus at a time, whichever device moved it there last, and it is the only yellow one.
/// </summary>
public sealed class Pane
{
    public SKCanvas C = null!;
    public float W, H, Scale = 1;
    public List<Hit> Hits = [], Active = [];
    /// <summary>The keys the prompts on screen promise, so a prompt can never name a key that does something else.</summary>
    public List<(Cue Cue, string Action, string? Val)> Cues = [], ActiveCues = [];
    /// <summary>Controls drawn inside this area can only be clicked inside it.</summary>
    public SKRect? Clip;
    public string? HoverKey, PressKey, FocusKey;
    /// <summary>The screen being drawn is behind a dialog and may not take the focus.</summary>
    public bool Locked;
    /// <summary>Show gamepad buttons in prompts instead of keys.</summary>
    public bool PadPrompts;
    public float Alpha = 1;
    private readonly SKPaint _fill = new() { IsAntialias = true }, _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };

    public void Begin(SKCanvas c, float w, float h) { C = c; W = w; H = h; Hits = []; Cues = []; Clip = null; Alpha = 1; }

    /// <summary>The frame is done: its controls are what the pointer and keys act on until the next draw.</summary>
    public void End() { Active = Hits; ActiveCues = Cues; }

    /// <summary>Everything drawn so far stays visible but stops answering: a dialog is on top.</summary>
    public void Cover() { Hits.Clear(); Cues.Clear(); }

    public SKColor Tint(SKColor c) => Alpha >= 1 ? c : c.A(Alpha);
    public bool Focused(string action, string? val = null) => FocusKey == action + "|" + val;
    public bool Hovered(string action, string? val = null) => HoverKey == action + "|" + val;

    public void AddHit(SKRect r, string action, string? val = null, bool nav = false, Action<int>? step = null)
    {
        if (Clip is { } c) { r.Intersect(c); if (r.IsEmpty) return; }
        Hits.Add(new Hit { R = r, Action = action, Val = val, Nav = nav, Step = step });
    }

    public Hit? HitAt(float x, float y) => Active.LastOrDefault(h => h.R.Contains(x, y));
    /// <summary>The focusable control here, even when a smaller one inside it is under the pointer.</summary>
    public Hit? NavAt(float x, float y) => Active.LastOrDefault(h => h.Nav && h.R.Contains(x, y));

    /// <summary>Give the focus to the first of these controls that was drawn, unless one already has it.</summary>
    public void DefaultFocus(params string[] actions)
    {
        if (Locked) return;
        if (Hits.Any(h => h.Nav && h.Key == FocusKey)) return;
        FocusKey = (actions.Select(a => Hits.FirstOrDefault(h => h.Nav && h.Action == a)).FirstOrDefault(h => h != null) ?? Hits.FirstOrDefault(h => h.Nav))?.Key;
    }

    /// <summary>Give the focus to a control before it is drawn, unless something already has it.</summary>
    public void DefaultFocusOn(string action, string? val) => FocusKey ??= action + "|" + val;

    /// <summary>The control to focus after pressing a direction: the nearest one that way. Up and down wrap around.</summary>
    public Hit? Toward(int dx, int dy)
    {
        var nav = Active.Where(h => h.Nav).ToList();
        if (nav.Count == 0) return null;
        int at = nav.FindIndex(h => h.Key == FocusKey);
        if (at < 0) return nav[0];
        var from = nav[at].R;
        Hit? best = null; float least = float.MaxValue;
        foreach (var h in nav)
        {
            float along = (h.R.MidX - from.MidX) * dx + (h.R.MidY - from.MidY) * dy;
            float across = Math.Abs((h.R.MidX - from.MidX) * dy) + Math.Abs((h.R.MidY - from.MidY) * dx);
            if (along < 2 || along + across * 2 >= least) continue;
            best = h; least = along + across * 2;
        }
        return best ?? (dy == 0 ? null : nav[(at + (dy > 0 ? 1 : nav.Count - 1)) % nav.Count]);
    }

    /// <summary>What is wrong with the layout on screen: a control outside the window, or two focusable ones on top of each other. Null when it is sound.</summary>
    public string? Fault()
    {
        var window = new SKRect(-1, -1, W + 1, H + 1);
        if (Active.FirstOrDefault(h => !window.Contains(h.R)) is { } lost) return $"'{lost.Key}' is outside the window";
        var nav = Active.Where(h => h.Nav).ToList();
        for (int i = 0; i < nav.Count; i++)
            for (int j = 0; j < i; j++)
            {
                var both = SKRect.Intersect(nav[i].R, nav[j].R);
                if (both.Width > 1 && both.Height > 1) return $"'{nav[j].Key}' and '{nav[i].Key}' overlap";
            }
        return null;
    }

    // ----- shapes and text -----
    public void Box(SKRect r, SKColor fill, float radius = 0)
    {
        _fill.Color = Tint(fill);
        if (radius > 0) C.DrawRoundRect(r, radius, radius, _fill); else C.DrawRect(r, _fill);
    }

    public void Rule(float x0, float y0, float x1, float y1, SKColor col, float width = 1)
    {
        _stroke.Color = Tint(col); _stroke.StrokeWidth = width;
        C.DrawLine(x0, y0, x1, y1, _stroke);
    }

    public void Frame(SKRect r, SKColor col, float width)
    {
        _stroke.Color = Tint(col); _stroke.StrokeWidth = width;
        r.Inflate(-width / 2, -width / 2);
        C.DrawRect(r, _stroke);
    }

    public void Icon(Glyph g, float cx, float cy, float size, SKColor col) => Glyphs.Draw(C, g, cx, cy, size, Tint(col));

    public void Label(string s, float x, float baseline, Face f, float size, SKColor col, Align a = Align.Left)
        => Text.Draw(C, s, x, baseline, f, size, Tint(col), 0, a);

    /// <summary>Text on one line whose capitals are centred on `cy`, cut to `max` units.</summary>
    public void Mid(string s, float x, float cy, Face f, float size, SKColor col, Align a = Align.Left, float max = float.MaxValue)
        => Label(max == float.MaxValue ? s : Text.Fit(s, f, size, max), x, Text.CapBaseline(f, size, cy), f, size, col, a);

    /// <summary>A changing number, digits in equal cells.</summary>
    public void Figures(string s, float x, float baseline, Face f, float size, SKColor col, Align a = Align.Left)
        => Text.DrawFigures(C, s, x, baseline, f, size, Tint(col), a);

    // ----- widgets -----
    /// <summary>How a list row looks: selected rows are yellow with dark ink, hovered ones slightly raised. Returns the ink.</summary>
    public (SKColor Main, SKColor Soft) RowFill(SKRect r, bool on, bool hover, bool enabled = true)
    {
        if (on) Box(r, enabled ? Col.Lane : Col.Raised);
        else if (hover) Box(r, Col.Raised);
        return !enabled ? (on ? Col.Dim : Col.Faint, Col.Faint) : on ? (Col.OnLane, Col.OnLane.A(.78)) : (Col.Paint, Col.Dim);
    }

    /// <summary>A menu row: a label on the left and an optional value on the right.</summary>
    public void Row(SKRect r, string label, string action, string? val = null, string? value = null, bool enabled = true, bool large = false, Action<int>? step = null)
    {
        var (ink, soft) = RowFill(r, enabled && Focused(action, val), enabled && Hovered(action, val), enabled);
        float room = r.Width - 2 * Unit.Pad;
        if (value != null)
        {
            Mid(value, r.Right - Unit.Pad, r.MidY, Face.Body600, Unit.Body, soft, Align.Right, room * .6f);
            room -= Math.Min(room * .6f, Text.Measure(value, Face.Body600, Unit.Body)) + 12;
        }
        Mid(label, r.Left + Unit.Pad, r.MidY, large ? Face.Disp800 : Face.Body600, large ? 34 : Unit.Lead, ink, Align.Left, room);
        if (enabled) AddHit(r, action, val, true, step);
    }

    /// <summary>A button. The focused one is yellow; the pressed one darkens.</summary>
    public void Button(SKRect r, string text, string action, string? val = null, bool enabled = true, bool nav = true)
    {
        bool on = enabled && Focused(action, val), down = PressKey == action + "|" + val && HoverKey == PressKey;
        Box(r, on ? Col.Lane : enabled && Hovered(action, val) ? Col.Line : Col.Raised);
        if (down) Box(r, SKColors.Black.A(.18));
        Mid(text, r.MidX, r.MidY, Face.Body700, Unit.Lead, on ? Col.OnLane : enabled ? Col.Paint : Col.Faint, Align.Center, r.Width - 16);
        if (enabled) AddHit(r, action, val, nav);
    }

    /// <summary>The options of a setting side by side. The chosen one is filled. Returns the width.</summary>
    public float Segments(float right, SKRect row, (string Val, string Label)[] opts, string current, string action, string name, bool on)
    {
        const float pad = 14, h = 32;
        var widths = opts.Select(o => Math.Max(48, Text.Measure(o.Label, Face.Body600, Unit.Body) + pad * 2)).ToArray();
        float x = right - widths.Sum(), start = x;
        for (int i = 0; i < opts.Length; i++)
        {
            var b = SKRect.Create(x, row.MidY - h / 2, widths[i], h);
            bool chosen = opts[i].Val == current;
            string val = name + "=" + opts[i].Val;
            if (chosen) Box(b, on ? Col.OnLane : Col.Paint);
            else if (Hovered(action, val)) Box(b, on ? Col.OnLane.A(.14) : Col.Line);
            Mid(opts[i].Label, b.MidX, b.MidY, Face.Body600, Unit.Body, chosen ? on ? Col.Lane : Col.OnLane : on ? Col.OnLane.A(.8) : Col.Dim, Align.Center);
            AddHit(b, action, val);
            x += widths[i];
        }
        return right - start;
    }

    public void Slider(SKRect r, double value, string action, bool on)
    {
        float vx = r.Left + (float)value * r.Width;
        Box(new SKRect(r.Left, r.MidY - 2, r.Right, r.MidY + 2), on ? Col.OnLane.A(.35) : Col.Line);
        Box(new SKRect(r.Left, r.MidY - 2, vx, r.MidY + 2), on ? Col.OnLane : Col.Paint);
        Box(new SKRect(vx - 4, r.MidY - 10, vx + 4, r.MidY + 10), on ? Col.OnLane : Col.Paint);
        AddHit(new SKRect(r.Left - 8, r.Top, r.Right + 8, r.Bottom), action);
    }

    /// <summary>A key or button with what it does. Clicking it does the same. Returns the width.</summary>
    public float Prompt(float x, float cy, Cue cue, string label, string action, string? val = null, bool enabled = true)
    {
        string keys = PadPrompts ? cue.Pad : cue.Key;
        if (keys.Length == 0) return 0;
        float caps = Glyphs.CapsWidth(keys, PadPrompts), w = PromptWidth(cue, label);
        var ink = enabled ? Col.Paint : Col.Faint;
        if (enabled && Hovered(action, val)) Box(new SKRect(x - 8, cy - 18, x + w + 8, cy + 18), Col.Raised);
        Glyphs.Caps(C, keys, PadPrompts, x, cy, Tint(ink));
        Mid(label, x + caps + 9, cy, Face.Body600, Unit.Body, ink);
        if (!enabled) return w;
        if (action.Length > 0) AddHit(new SKRect(x - 8, cy - 20, x + w + 8, cy + 20), action, val);
        if (cue.Code.Length > 0) Cues.Add((cue, action, val));
        return w;
    }

    public float PromptWidth(Cue cue, string label)
    {
        string keys = PadPrompts ? cue.Pad : cue.Key;
        return keys.Length == 0 ? 0 : Glyphs.CapsWidth(keys, PadPrompts) + 9 + Text.Measure(label, Face.Body600, Unit.Body);
    }
}
