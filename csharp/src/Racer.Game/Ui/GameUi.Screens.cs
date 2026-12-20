using Racer.Core;
using Racer.Game.App;
using Racer.Game.Render;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private const float Gl = 16, Gr = 16;

    /// <summary>Draw the whole UI layer for this frame. `w` and `h` are in points; the canvas is already scaled.</summary>
    public void Draw(SKCanvas c, float w, float h, float scale = 1)
    {
        _p.Begin(c, w, h);
        _p.Scale = scale;
        VeilMode = 0;
        if (_loading) DrawLoading();
        else if (_screen != "") DrawScreen();
        else if (_app.State == GameState.Race && Run != null) DrawHud();
        DrawToast();
        _p.End();
    }

    private void DrawScreen()
    {
        switch (_screen)
        {
            case "title": DrawTitle(); break;
            case "help": DrawHelp(); break;
            case "pause": DrawPause(); break;
            case "map": DrawMap(); break;
            case "results": DrawResults(); break;
            case "garage": DrawShowroom(false); break;
            case "dealer": DrawShowroom(true); break;
            case "custom": DrawCustom(); break;
            case "settings": DrawSettings(); break;
        }
    }

    /// <summary>The darkening gradient behind a screen. The window draws it as a stretched strip so it costs nothing per pixel here.</summary>
    private void Veil(bool clear) => VeilMode = clear ? 2 : 1;

    /// <summary>A 1 x 256 premultiplied strip holding the veil's vertical gradient: mode 1 is the plain dim, mode 2 the title's.</summary>
    public static SKBitmap VeilStrip(int mode)
    {
        var bmp = Pixels.Make(1, 256);
        var px = bmp.GetPixelSpan();
        for (int y = 0; y < 256; y++)
        {
            double t = y / 255.0, a = mode == 2
                ? t < .34 ? Mathx.Lerp(.25, .05, t / .34) : t < .72 ? Mathx.Lerp(.05, .82, (t - .34) / .38) : .82
                : Mathx.Lerp(.78, .9, t);
            Pixels.Put(px, y * 4, 13, 15, 21, Pixels.Clamp8(a * 255));
        }
        return bmp;
    }

    // ----- shared pieces -----
    /// <summary>The header with the back button, the title and optional money. Returns the bar's height.</summary>
    private float Bar(string title, string back, bool credits = true)
    {
        var p = _p;
        p.BackButton(new SKRect(Gl, 10, Gl + 44, 54), back);
        p.LabelMid(title.ToUpperInvariant(), Gl + 44 + 12, 0, 64, Face.Disp800, 34, Col.Paper, .34f);
        if (credits) p.LabelMid(Cash(D.Credits), p.W - Gr, 0, 64, Face.Disp800, 24, Col.Sun, 0, Align.Right);
        return 64;
    }

    /// <summary>A centred dialog panel (<c>.dlg</c>). `build` gets the inner x and width and returns the stack to draw.</summary>
    private void Dialog(Func<float, float, Flow> build)
    {
        var p = _p;
        Veil(false);
        float w = Math.Min(p.W * .92f, 420), inner = w - 38, x0 = (p.W - w) / 2;
        var flow = build(x0 + 19, inner);
        float full = flow.Height + 38, h = Math.Min(full, p.H * .9f), y0 = (p.H - h) / 2;
        var box = new SKRect(x0, y0, x0 + w, y0 + h);
        p.Panel(box);
        _scrollMax = Math.Max(0, full - h);
        _scroll = Math.Min(_scroll, _scrollMax);
        p.BeginScroll(new SKRect(x0, y0 + 1, x0 + w, y0 + h - 1), _scroll);
        flow.Draw(y0 + 19);
        p.EndScroll();
    }

    private void FlowButton(Flow f, float x, float w, string text, string action, string? val = null, Pane.Look? look = null, float size = 26, bool enabled = true)
    {
        float pad = size >= 26 ? 13 : 8, h = Math.Max(size >= 26 ? 52 : 44, size + 2 * pad + 4);
        f.Add(h, y => _p.Button(new SKRect(x, y, x + w, y + h), text, action, val, look ?? Pane.Plain, size, enabled));
    }

    private void FlowPix(Flow f, float x, string text, SKColor? col = null)
    {
        float h = Text.LineHeight(Face.Pix, 12);
        f.Add(h, y => _p.Label(text.ToUpperInvariant(), x, Text.Baseline(Face.Pix, 12, y, h), Face.Pix, 12, col ?? Col.Paper, .72f));
    }

    private void FlowTitle(Flow f, float x, string text)
    {
        float h = 46 * .9f;
        f.Add(h + 4, y => _p.Label(text.ToUpperInvariant(), x, Text.Baseline(Face.Disp900, 46, y, h), Face.Disp900, 46, Col.Paper));
    }

    private void FlowPara(Flow f, float x, float w, string text, SKColor? col = null, Face face = Face.Body500)
    {
        var lines = Text.Wrap(text, face, 16, w);
        float lh = Text.LineHeight(face, 16);
        f.Add(lh * lines.Count, y =>
        {
            for (int i = 0; i < lines.Count; i++) _p.Label(lines[i], x, Text.Baseline(face, 16, y + i * lh, lh), face, 16, col ?? Col.Mute);
        });
    }

    // ----- loading -----
    private void DrawLoading()
    {
        var p = _p;
        p.Box(new SKRect(0, 0, p.W, p.H), Col.Ink);
        float fs = Math.Clamp(p.W * .15f, 54, 110), lh = fs * .85f, pl = Text.LineHeight(Face.Body500, 16);
        float bottom = p.H - 34;
        float y = bottom - pl - 18; // paragraph then 18 below
        p.Label("Loading city & cars…", Gl, Text.Baseline(Face.Body500, 16, y, pl), Face.Body500, 16, Col.Mute);
        float top = y - 8 - lh;
        p.Label("PORT SOL", Gl, Text.Baseline(Face.Disp900, fs, top, lh), Face.Disp900, fs, Col.Paper);
    }

    // ----- toast -----
    private void DrawToast()
    {
        if (_toastA <= 0 || _toast.Length == 0) return;
        var p = _p;
        float lh = 20, tw = Text.Measure(_toast.ToUpperInvariant(), Face.Disp900, 20, .4f);
        float w = tw + 32, h = lh + 11, x = (p.W - w) / 2, y = p.H * .44f;
        p.Alpha = (float)_toastA;
        p.Box(new SKRect(x, y, x + w, y + h), Col.Paper, 3);
        p.Label(_toast.ToUpperInvariant(), x + 16, Text.Baseline(Face.Disp900, 20, y + 5, lh), Face.Disp900, 20, Col.Dark, .4f);
        p.Alpha = 1;
    }

    // ----- title -----
    private SKBitmap? _hero, _heroDrawn;
    private (string, float, float) _heroDrawnKey;
    private string _heroKey = "";

    private void DrawTitle()
    {
        var p = _p; var c = p.C; float W = p.W, H = p.H;
        Veil(true);

        // the car
        string key = D.Car + ":" + D.Paint.GetValueOrDefault(D.Car) + ":" + (Mods.Look(D, D.Car)?.Key ?? "stock");
        if (_hero == null || _heroKey != key)
        {
            var bmp = RenderCar(Catalog.ById[D.Car], D.Paint.GetValueOrDefault(D.Car), 2.62, 600, 450, _hero, Mods.Look(D, D.Car));
            if (bmp != null) { _hero = bmp; _heroKey = key; }
        }
        if (_hero != null)
        {
            float hw = Math.Min(W * .52f, H * .84f), hh = hw * .75f, hx = W - W * .04f - hw, hy = H / 2 - hh / 2;
            if (_heroDrawn == null || _heroDrawnKey != (key, hw, p.Scale))
            {
                // the drop shadow is a blur; bake it once at the screen's pixel size instead of every frame
                const float pad = 60;
                int bw = (int)Math.Ceiling((hw + 2 * pad) * p.Scale), bh = (int)Math.Ceiling((hh + 2 * pad) * p.Scale);
                _heroDrawn?.Dispose(); _heroDrawn = Pixels.Make(bw, bh);
                using var cv = new SKCanvas(_heroDrawn);
                cv.Scale(p.Scale);
                using var paint = new SKPaint { ImageFilter = SKImageFilter.CreateDropShadow(0, 14, 9, 9, new SKColor(0x10, 0x12, 0x1d, 0xb3)) };
                using var src = SKImage.FromPixels(_hero.PeekPixels());
                cv.DrawImage(src, new SKRect(pad, pad, pad + hw, pad + hh), Pixels.Linear, paint);
                _heroDrawnKey = (key, hw, p.Scale);
            }
            using var img = SKImage.FromPixels(_heroDrawn.PeekPixels());
            c.DrawImage(img, new SKRect(hx - 60, hy - 60, hx + hw + 60, hy + hh + 60), Pixels.Nearest);
        }

        // logo
        float fs = Math.Min(W * .15f, H * .19f), lh = fs * .78f, top = 22 + H * .03f, bottom = top + lh;
        c.Save();
        c.Translate(Gl, bottom);
        c.Concat(SKMatrix.CreateSkew((float)Math.Tan(-9 * Math.PI / 180), 0));
        float bl = Text.Baseline(Face.Disp900, fs, top, lh) - bottom, sp = -.055f * fs;
        Text.Draw(c, "2-5 RACER", 0, bl + 4, Face.Disp900, fs, new SKColor(0, 0, 0, 89), sp, Align.Left, -.25f);
        Text.Draw(c, "2-5 RACER", 0, bl, Face.Disp900, fs, Col.Paper, sp, Align.Left, -.25f);
        c.Restore();

        float plateSize = Math.Clamp(W * .07f, 26, 44), plateH = plateSize + 13, dustTop = bottom + 10;
        c.Save();
        c.Translate(Gl, dustTop);
        c.Concat(SKMatrix.CreateSkew((float)Math.Tan(-9 * Math.PI / 180), 0));
        float x = 0, cy = plateH / 2;
        foreach (var (bw, op) in new[] { (Math.Clamp(W * .25f, 60, 300), 1f), (26f, .75f), (12f, .5f), (6f, .3f) })
        {
            p.Box(new SKRect(x, cy - 5, x + bw, cy + 5), Col.Hot.A(op));
            x += bw + 10;
        }
        x += 8;
        float tw = Text.Measure("STREET", Face.Disp900, plateSize, .12f * plateSize), pw = tw + 44;
        var plate = new SKRect(x, 0, x + pw, plateH);
        p.Box(plate, Col.Paper, 3);
        foreach (var (rx, ry) in new[] { (8f, 8f), (pw - 8, 8f), (8f, plateH - 8), (pw - 8, plateH - 8) })
            using (var dot = new SKPaint { Color = new SKColor(0, 0, 0, 77), IsAntialias = true }) c.DrawCircle(x + rx, ry, 2.2f, dot);
        p.Label("STREET", x + 22, Text.Baseline(Face.Disp900, plateSize, 6, plateSize), Face.Disp900, plateSize, Col.Dark, .12f * plateSize);
        c.Restore();

        // menu
        float mw = Math.Min(520, W) - 32, mx = Gl;
        float rowH = Math.Max(44, 20 + 16 + 4), goH = Math.Max(70, 34 + 2 + 13 + 30);
        float statLh = Text.LineHeight(Face.Disp800, 17), statH = statLh + 12;
        float bottomY = H - 22, rowTop = bottomY - rowH, goTop = rowTop - 10 - goH, statTop = goTop - 10 - statH;
        string[] stats = [Catalog.ById[D.Car].Name, Cash(D.Credits), Wins() + "/3 wins"];
        float sw = stats.Sum(s => Text.Measure(s, Face.Disp800, 17)) + 16 * (stats.Length - 1) + 24;
        p.Box(new SKRect(mx, statTop, mx + sw, statTop + statH), new SKColor(0x14, 0x17, 0x25, 0xeb));
        float sx = mx + 12;
        foreach (var s in stats)
        {
            p.Label(s, sx, Text.Baseline(Face.Disp800, 17, statTop + 6, statLh), Face.Disp800, 17, Col.Paper);
            sx += Text.Measure(s, Face.Disp800, 17) + 16;
        }
        string sub = "Port Sol · " + (Wins() == 3 ? "City champion" : Street.NextRace(D).Name);
        p.Button(new SKRect(mx, goTop, mx + mw, goTop + goH), "Free roam", "drive", null, Pane.Go, 34, true, sub);
        float half = (mw - 10) / 2;
        p.Button(new SKRect(mx, rowTop, mx + half, rowTop + rowH), "Controls", "help", null, Pane.Plain, 20);
        p.Button(new SKRect(mx + half + 10, rowTop, mx + mw, rowTop + rowH), "Settings", "settings", null, Pane.Plain, 20);
    }

    // ----- help, pause, results -----
    private void DrawHelp()
    {
        (string Key, string What)[] keys =
        [
            ("WASD / ↑↓←→", "Drive and reverse"), ("Space", "Handbrake"), ("R", "Recover car"), ("C", "Camera"), ("Esc", "Pause"),
            ("M / Map", "Set a destination"), ("E / Enter", "Join a nearby race"),
        ];
        Dialog((x, w) =>
        {
            var f = new Flow(10);
            FlowTitle(f, x, "How to drive");
            float kh = Text.LineHeight(Face.Pix, 12) + 10, col1 = keys.Max(k => Text.Measure(k.Key, Face.Pix, 12) + 14);
            f.Add(keys.Length * kh + (keys.Length - 1) * 6 + 12, y =>
            {
                float ky = y + 4;
                foreach (var (key, what) in keys)
                {
                    float kw = Text.Measure(key, Face.Pix, 12) + 14;
                    _p.Box(new SKRect(x, ky, x + kw, ky + kh), Col.Paper, 3);
                    _p.LabelMid(key, x + 7, ky, kh, Face.Pix, 12, Col.Dark);
                    _p.LabelMid(what, x + col1 + 12, ky, kh, Face.Body600, 15, Col.Paper);
                    ky += kh + 6;
                }
            });
            FlowPara(f, x, w, "Follow the gold arrow. Beat both rivals through the checkpoints to open the next race. Every finish pays.");
            FlowPara(f, x, w, "Drive into the blue dealer bay to buy cars. Switch, paint or sell them at the green garage.");
            FlowButton(f, x, w, "Drive", "go", null, Pane.Go);
            return f;
        });
    }

    private void DrawPause()
    {
        var run = Run!;
        Dialog((x, w) =>
        {
            var f = new Flow(10);
            FlowPix(f, x, run.Event?.Name ?? "Free roam");
            FlowTitle(f, x, "Paused");
            FlowButton(f, x, w, "Resume", "resume", null, Pane.Go);
            if (run.Event != null) { FlowButton(f, x, w, "Restart race", "restart"); FlowButton(f, x, w, "Leave race", "quit"); }
            else FlowButton(f, x, w, "City map", "map");
            FlowButton(f, x, w, "Settings", "settings");
            FlowButton(f, x, w, "Main menu", "title");
            return f;
        });
    }

    private void DrawResults()
    {
        var run = Run!; var ev = run.Event!; var reward = run.Reward!;
        int idx = Array.IndexOf(Street.Races, ev);
        var next = idx + 1 < Street.Races.Length ? Street.Races[idx + 1] : null;
        string place = new[] { "", "1st", "2nd", "3rd" }[Math.Clamp(reward.Place, 0, 3)];
        string note = reward.FirstWin ? (next != null ? next.Name + " unlocked" : "City champion! You won all three races.")
            : reward.Place == 1 ? "Race won" : "Finish first to win this race.";
        Dialog((x, w) =>
        {
            var f = new Flow(10);
            FlowPix(f, x, ev.Name + " · " + FmtTime(run.T));
            FlowTitle(f, x, place + " place");
            float ch = Text.LineHeight(Face.Disp800, 24);
            f.Add(ch, y => _p.Label("+" + Cash(reward.Pay) + " · Balance " + Cash(D.Credits), x, Text.Baseline(Face.Disp800, 24, y, ch), Face.Disp800, 24, Col.Sun));
            FlowPara(f, x, w, note);
            FlowButton(f, x, w, "Free roam", "quit", null, Pane.Go);
            FlowButton(f, x, w, "Race again", "restart");
            return f;
        });
    }
}
