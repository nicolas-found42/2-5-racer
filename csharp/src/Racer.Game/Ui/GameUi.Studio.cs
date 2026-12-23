using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Ui;

/// <summary>The room the cars stand in: a grey wall, a concrete floor with painted bays and a turntable. Quiet, so the car is the only colour.</summary>
public sealed partial class GameUi
{
    private SKImage? _bay;
    private (int Width, int Height) _bayKey;

    private SKRect Stage => new(Unit.Panel, 0, _p.W, Bottom);

    // Baked once per window size; it never moves.
    private void Studio()
    {
        var p = _p;
        var key = ((int)Math.Ceiling(p.W * p.Scale), (int)Math.Ceiling(p.H * p.Scale));
        if (_bay == null || _bayKey != key)
        {
            using var bitmap = Pixels.Make(key.Item1, key.Item2);
            using var canvas = new SKCanvas(bitmap);
            canvas.Scale(p.Scale);
            PaintStudio(canvas, Stage);
            _bay?.Dispose();
            _bay = SKImage.FromBitmap(bitmap);
            _bayKey = key;
        }
        p.C.DrawImage(_bay, new SKRect(0, 0, p.W, p.H), Pixels.Linear);
    }

    private static void PaintStudio(SKCanvas c, SKRect stage)
    {
        float floor = stage.Top + stage.Height * .44f, mid = stage.MidX;
        using var ink = new SKPaint { IsAntialias = true };
        void Shade(float top, float bottom, SKColor a, SKColor b)
        {
            using var g = SKShader.CreateLinearGradient(new SKPoint(0, top), new SKPoint(0, bottom), [a, b], SKShaderTileMode.Clamp);
            ink.Color = SKColors.White; ink.Shader = g; c.DrawRect(0, top, stage.Right, bottom - top, ink); ink.Shader = null;
        }
        Shade(0, floor, new SKColor(0x1b, 0x1d, 0x20), new SKColor(0x3c, 0x40, 0x46));
        Shade(floor, stage.Bottom, new SKColor(0x34, 0x37, 0x3c), new SKColor(0x4b, 0x4f, 0x55));
        // Subtle TextureCraft procedural concrete aggregate baked once per resize (zero per-frame cost)
        Racer.Game.Render.World3D.MaterialNoise.DrawStudioConcrete(c, new SKRect(0, floor, stage.Right, stage.Bottom));
        // joints between the wall panels, and the skirting
        ink.Color = new SKColor(0, 0, 0, 46);
        for (int i = -4; i <= 4; i++) c.DrawRect(mid + i * stage.Width * .19f - 1, 0, 2, floor, ink);
        ink.Color = new SKColor(0x20, 0x22, 0x26); c.DrawRect(0, floor - 10, stage.Right, 10, ink);
        // parking bays running to a vanishing point behind the wall
        ink.Color = Col.Paint.A(.2);
        float eye = floor - stage.Height * .3f, far = floor + 8, near = stage.Bottom;
        for (int i = -4; i <= 4; i++)
        {
            float x = i * stage.Width * .40f - stage.Width * .2f, w = 9;
            float X(float at, float y) => mid + at * (y - eye) / (near - eye);
            using var line = new SKPath();
            line.MoveTo(X(x - w, far), far); line.LineTo(X(x + w, far), far); line.LineTo(X(x + w, near), near); line.LineTo(X(x - w, near), near); line.Close();
            c.DrawPath(line, ink);
        }
    }

    /// <summary>A flat steel turntable set into the floor.</summary>
    private static void Plinth(SKCanvas c, float x, float y, float rx, float ry)
    {
        using var ink = new SKPaint { IsAntialias = true };
        c.Save(); c.Translate(x, y); c.Scale(rx / 400, ry / 400);
        ink.Color = new SKColor(0x1e, 0x20, 0x23); c.DrawCircle(0, 0, 408, ink);
        ink.Color = new SKColor(0x55, 0x59, 0x5f); c.DrawCircle(0, 0, 398, ink);
        ink.Color = new SKColor(0x46, 0x4a, 0x50); c.DrawCircle(0, 0, 384, ink);
        c.Restore();
    }

    /// <summary>The one thing this shop screen does, as a large button by the car. It is also what Enter does.</summary>
    private float Primary(string label, string action, bool enabled = true)
    {
        var p = _p;
        string keys = p.PadPrompts ? Cue.Select.Pad : Cue.Select.Key;
        float caps = Glyphs.CapsWidth(keys, p.PadPrompts), w = Math.Max(200, caps + 12 + Text.Measure(label, Face.Body700, Unit.Lead) + 40);
        var r = new SKRect(p.W - Unit.Edge - w, Bottom - 24 - 54, p.W - Unit.Edge, Bottom - 24);
        var ink = enabled ? Col.OnLane : Col.Dim;
        p.Box(r, enabled ? p.Hovered(action) ? SKColors.White : Col.Paint : Col.Rail.A(.92));
        if (enabled && p.PressKey == action + "|" && p.HoverKey == p.PressKey) p.Box(r, SKColors.Black.A(.18));
        float x = r.MidX - (caps + 12 + Text.Measure(label, Face.Body700, Unit.Lead)) / 2;
        if (enabled) { Glyphs.Caps(p.C, keys, p.PadPrompts, x, r.MidY, ink); x += caps + 12; }
        p.Mid(label, enabled ? x : r.MidX, r.MidY, Face.Body700, Unit.Lead, ink, enabled ? Align.Left : Align.Center);
        if (enabled) { p.AddHit(r, action); p.Cues.Add((Cue.Select, action, null)); }
        return w;
    }

    /// <summary>Text over the studio floor sits on its own plate, bottom left of the car.</summary>
    private void Caption(string title, string line, SKColor? ink = null, float room = 0)
    {
        var p = _p; var s = Stage;
        float want = Math.Max(Text.Measure(title, Face.Disp800, Unit.Head), Text.Measure(line, Face.Body600, Unit.Body)) + 40, beside = s.Width - 24 - Unit.Edge - room - 16;
        // no space next to the button: sit above it
        float bottom = room > 0 && want > beside ? Bottom - 24 - 54 - 12 : Bottom - 24, max = Math.Min(want, s.Width - 48) - 40;
        title = Text.Fit(title, Face.Disp800, Unit.Head, max + 1); line = Text.Fit(line, Face.Body600, Unit.Body, max + 1);
        var r = new SKRect(s.Left + 24, bottom - 78, s.Left + 24 + max + 40, bottom);
        p.Box(r, Col.Rail.A(.92));
        p.Label(title, r.Left + 20, r.Top + 36, Face.Disp800, Unit.Head, Col.Paint);
        p.Label(line, r.Left + 20, r.Top + 62, Face.Body600, Unit.Body, ink ?? Col.Dim);
    }

    /// <summary>A strip of pages with the keys that move through it at each end. The current one is underlined.</summary>
    private void Tabs(float y, (string Val, string Label)[] tabs, string current, string action, string step)
    {
        var p = _p;
        const float left = Unit.Edge - Unit.Pad, right = Unit.Panel - Unit.Edge + Unit.Pad;
        string prev = p.PadPrompts ? Cue.Prev.Pad : Cue.Prev.Key, next = p.PadPrompts ? Cue.Next.Pad : Cue.Next.Key;
        float a = Glyphs.CapsWidth(prev, p.PadPrompts), b = Glyphs.CapsWidth(next, p.PadPrompts), cy = y + 20;
        Glyphs.Caps(p.C, prev, p.PadPrompts, left, cy, Col.Dim); Glyphs.Caps(p.C, next, p.PadPrompts, right - b, cy, Col.Dim);
        p.AddHit(new SKRect(left - 4, y, left + a + 4, y + 40), step, "-1"); p.AddHit(new SKRect(right - b - 4, y, right + 4, y + 40), step, "1");
        p.Cues.Add((Cue.Prev, step, "-1")); p.Cues.Add((Cue.Next, step, "1"));
        float x0 = left + a + 8, room = right - b - 8 - x0, size = 17;
        while (tabs.Sum(t => Text.Measure(t.Label, Face.Body600, size)) + 8 * tabs.Length > room && size > 13) size -= .5f;
        float gap = (room - tabs.Sum(t => Text.Measure(t.Label, Face.Body600, size))) / tabs.Length, x = x0;
        foreach (var (val, label) in tabs)
        {
            float w = Text.Measure(label, Face.Body600, size) + gap;
            bool on = val == current;
            p.Mid(label, x + w / 2, cy, Face.Body600, size, on || p.Hovered(action, val) ? Col.Paint : Col.Dim, Align.Center);
            if (on) p.Box(new SKRect(x + gap / 2, y + 36, x + w - gap / 2, y + 40), Col.Paint);
            p.AddHit(new SKRect(x, y, x + w, y + 40), action, val);
            x += w;
        }
        p.Rule(left, y + 40, right, y + 40, Col.Line);
    }
}
