using SkiaSharp;

namespace Racer.Game.Ui;

public static class Col
{
    public static readonly SKColor Ink = new(0x11, 0x13, 0x1a), Ink2 = new(0x1b, 0x1e, 0x28), Ink3 = new(0x27, 0x2b, 0x38);
    public static readonly SKColor Paper = new(0xf3, 0xf0, 0xe6), Hot = new(0xff, 0x5a, 0x1f), Sun = new(0xff, 0xd2, 0x3f), Mute = new(0x9b, 0xa1, 0xae);
    public static readonly SKColor Line = new(255, 255, 255, 36), Good = new(0x46, 0xd9, 0x8a), Bad = new(0xff, 0x5a, 0x5a);
    public static readonly SKColor Dark = new(0x15, 0x17, 0x1c), PanelFill = new(27, 30, 40, 230), BtnFill = new(27, 30, 40, 220);
    public static SKColor A(this SKColor c, double a) => c.WithAlpha((byte)Math.Round(c.Alpha * a));
}

/// <summary>A clickable region found while drawing the last frame.</summary>
public sealed class Hit
{
    public SKRect R;
    public string Action = "";
    public string? Val;
    public string Key => Action + "|" + Val;
}

/// <summary>
/// Immediate-mode drawing surface for the menus and HUD. Screens are drawn every frame in points; each widget that can be
/// clicked leaves a <see cref="Hit"/> behind, and pointer or keyboard input is resolved against the previous frame's hits.
/// </summary>
public sealed class Pane
{
    public SKCanvas C = null!;
    public float W, H, Scale = 1;
    public List<Hit> Hits = [], Active = [];
    public string? HoverKey, PressKey, FocusKey;
    public bool FocusVisible;
    public float Alpha = 1;
    private float _offY;
    private SKRect _clip = SKRect.Create(-1e6f, -1e6f, 2e6f, 2e6f);
    private readonly SKPaint _fill = new() { IsAntialias = true }, _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };

    public void Begin(SKCanvas c, float w, float h)
    {
        C = c; W = w; H = h; Hits = []; Alpha = 1; _offY = 0;
        _clip = SKRect.Create(-1e6f, -1e6f, 2e6f, 2e6f);
    }

    /// <summary>The frame is done: its controls are what the pointer and keys act on until the next draw.</summary>
    public void End() => Active = Hits;

    public SKColor Tint(SKColor c) => Alpha >= 1 ? c : c.A(Alpha);

    // ----- scrolling regions -----
    public void BeginScroll(SKRect view, float scroll)
    {
        C.Save(); C.ClipRect(view); C.Translate(0, -scroll);
        _offY = -scroll; _clip = view;
    }
    public void EndScroll()
    {
        C.Restore(); _offY = 0; _clip = SKRect.Create(-1e6f, -1e6f, 2e6f, 2e6f);
    }

    public void AddHit(SKRect r, string action, string? val = null)
    {
        var s = new SKRect(r.Left, r.Top + _offY, r.Right, r.Bottom + _offY);
        if (!s.IntersectsWith(_clip)) return;
        s.Intersect(_clip);
        Hits.Add(new Hit { R = s, Action = action, Val = val });
    }

    public Hit? HitAt(float x, float y)
    {
        for (int i = Active.Count - 1; i >= 0; i--) if (Active[i].R.Contains(x, y)) return Active[i];
        return null;
    }

    // ----- shapes -----
    public void Box(SKRect r, SKColor fill, float radius = 0)
    {
        _fill.Color = Tint(fill);
        if (radius > 0) C.DrawRoundRect(r, radius, radius, _fill); else C.DrawRect(r, _fill);
    }

    /// <summary>A CSS border drawn inside the box.</summary>
    public void Border(SKRect r, SKColor col, float width, float radius = 4)
    {
        _stroke.Color = Tint(col); _stroke.StrokeWidth = width;
        var i = new SKRect(r.Left + width / 2, r.Top + width / 2, r.Right - width / 2, r.Bottom - width / 2);
        C.DrawRoundRect(i, Math.Max(0, radius - width / 2), Math.Max(0, radius - width / 2), _stroke);
    }

    public void Panel(SKRect r, float radius = 4)
    {
        Box(r, Col.PanelFill, radius);
        Border(r, Col.Line, 1, radius);
    }

    public void Label(string s, float x, float baseline, Face f, float size, SKColor col, float spacing = 0, Align a = Align.Left)
        => Text.Draw(C, s, x, baseline, f, size, Tint(col), spacing, a);

    /// <summary>Text on one line centred vertically in a box of height `h` at `top`.</summary>
    public void LabelMid(string s, float x, float top, float h, Face f, float size, SKColor col, float spacing = 0, Align a = Align.Left)
        => Label(s, x, Text.BaselineCentered(f, size, top + h / 2), f, size, col, spacing, a);

    // ----- widgets -----
    private bool IsFocused(string key) => FocusVisible && FocusKey == key;

    /// <summary>The outline browsers draw around a keyboard-focused control.</summary>
    public void FocusRing(SKRect r)
    {
        _stroke.Color = Col.Sun; _stroke.StrokeWidth = 3;
        var o = new SKRect(r.Left - 3.5f, r.Top - 3.5f, r.Right + 3.5f, r.Bottom + 3.5f);
        C.DrawRoundRect(o, 6, 6, _stroke);
    }

    public sealed record Look(SKColor Fill, SKColor Border, SKColor Ink);
    public static readonly Look Plain = new(Col.BtnFill, Col.Line, Col.Paper);
    public static readonly Look Go = new(Col.Hot, Col.Hot, new SKColor(0x16, 0x11, 0x0c));
    public static readonly Look Sunny = new(Col.Sun, Col.Line, new SKColor(0x14, 0x17, 0x24));
    public static readonly Look Chip = new(Col.BtnFill, Col.Line, Col.Paper);
    public static readonly Look ChipOn = new(Col.Paper, Col.Paper, Col.Dark);

    /// <summary>The standard button: Saira caps, a 2 px border, an optional small second line.</summary>
    public void Button(SKRect r, string text, string action, string? val, Look look, float size = 26, bool enabled = true, string? sub = null, float spacing = -1)
    {
        string key = action + "|" + val;
        bool pressed = enabled && PressKey == key && HoverKey == key;
        float save = Alpha;
        if (!enabled) Alpha *= .45f;
        C.Save();
        if (pressed) C.Translate(0, 1);
        Box(r, look.Fill, 4);
        Border(r, look.Border, 2);
        if (pressed) Box(r, SKColors.White.A(.12), 4);
        float sp = (spacing < 0 ? .02f : spacing) * size;
        string t = text.ToUpperInvariant();
        if (sub == null) LabelMid(t, r.MidX, r.Top, r.Height, Face.Disp800, size, look.Ink, sp, Align.Center);
        else
        {
            float h1 = size, h2 = Text.LineHeight(Face.Body600, 13), total = h1 + 2 + h2, top = r.MidY - total / 2;
            Label(t, r.MidX, Text.Baseline(Face.Disp800, size, top, h1), Face.Disp800, size, look.Ink, sp, Align.Center);
            Label(sub, r.MidX, Text.Baseline(Face.Body600, 13, top + h1 + 2, h2), Face.Body600, 13, look.Ink.A(.8), 0, Align.Center);
        }
        C.Restore();
        Alpha = save;
        if (enabled) AddHit(r, action, val);
        if (enabled && IsFocused(key)) FocusRing(r);
    }

    /// <summary>A segmented On/Off style control. Returns its width.</summary>
    public float Segments(float right, float top, (string Val, string Label)[] opts, string current, string action, string keyName)
    {
        const float pad = 12, h = 48;
        var widths = opts.Select(o => Math.Max(48, Text.Measure(o.Label, Face.Body700, 14) + pad * 2)).ToArray();
        float total = widths.Sum() + 4, x = right - total;
        var box = new SKRect(x, top, right, top + h);
        Border(box, Col.Line, 2);
        float cx = x + 2;
        for (int i = 0; i < opts.Length; i++)
        {
            var b = new SKRect(cx, top + 2, cx + widths[i], top + h - 2);
            bool on = opts[i].Val == current;
            if (on) Box(b, Col.Paper);
            LabelMid(opts[i].Label, b.MidX, b.Top, b.Height, Face.Body700, 14, on ? Col.Dark : Col.Paper, 0, Align.Center);
            string val = keyName + "=" + opts[i].Val;
            AddHit(b, action, val);
            if (IsFocused(action + "|" + val)) FocusRing(b);
            cx += widths[i];
        }
        return total;
    }

    public void BackButton(SKRect r, string action)
    {
        Box(r, SKColors.Transparent);
        Border(r, Col.Line, 2);
        _stroke.Color = Tint(Col.Paper); _stroke.StrokeWidth = 2.4f; _stroke.StrokeCap = SKStrokeCap.Round; _stroke.StrokeJoin = SKStrokeJoin.Round;
        float cx = r.MidX, cy = r.MidY;
        using var p = new SKPath();
        p.MoveTo(cx + 10, cy); p.LineTo(cx - 10, cy); p.MoveTo(cx - 2, cy - 8); p.LineTo(cx - 10, cy); p.LineTo(cx - 2, cy + 8);
        C.DrawPath(p, _stroke);
        _stroke.StrokeCap = SKStrokeCap.Butt; _stroke.StrokeJoin = SKStrokeJoin.Miter;
        AddHit(r, action);
        if (IsFocused(action + "|")) FocusRing(r);
    }

    public void ArrowButton(SKRect r, bool left, string action)
    {
        Box(r, new SKColor(27, 30, 40, 204), 4);
        Border(r, Col.Line, 2);
        _stroke.Color = Tint(Col.Paper); _stroke.StrokeWidth = 3; _stroke.StrokeCap = SKStrokeCap.Round; _stroke.StrokeJoin = SKStrokeJoin.Round;
        float cx = r.MidX, cy = r.MidY, d = left ? -1 : 1;
        using var p = new SKPath();
        p.MoveTo(cx - 4 * d, cy - 9); p.LineTo(cx + 4 * d, cy); p.LineTo(cx - 4 * d, cy + 9);
        C.DrawPath(p, _stroke);
        _stroke.StrokeCap = SKStrokeCap.Butt; _stroke.StrokeJoin = SKStrokeJoin.Miter;
        AddHit(r, action);
        if (IsFocused(action + "|")) FocusRing(r);
    }

    public void Swatch(SKRect r, SKColor body, bool on, string val)
    {
        Box(r, body, 3);
        if (on) Border(r, Col.Paper, 3, 3); else Border(r, SKColors.Transparent, 3, 3);
        AddHit(r, "paint", val);
        if (IsFocused("paint|" + val)) FocusRing(r);
    }

    public void Slider(SKRect r, double value, string action)
    {
        float x0 = r.Left + 8, x1 = r.Right - 8, cy = r.MidY, vx = x0 + (float)value * (x1 - x0);
        Box(new SKRect(x0 - 8, cy - 3, x1 + 8, cy + 3), new SKColor(0x4b, 0x4f, 0x5a), 3);
        Box(new SKRect(x0 - 8, cy - 3, vx, cy + 3), Col.Hot, 3);
        _fill.Color = Tint(Col.Hot); C.DrawCircle(vx, cy, 8, _fill);
        AddHit(r, action);
        if (IsFocused(action + "|")) FocusRing(r);
    }
}
