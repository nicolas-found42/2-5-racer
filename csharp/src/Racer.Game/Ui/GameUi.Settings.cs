using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private void DrawSettings()
    {
        var p = _p;
        Veil(false);
        float bar = 64;
        string back = _settingsFrom == "pause" ? "pause" : "title";
        var s = Set;
        float cw = Math.Min(620, p.W - Gl - Gr), x = (p.W - cw) / 2, top0 = bar + 6;

        p.BeginScroll(new SKRect(0, bar, p.W, p.H), _scroll);
        float cy = top0; // layout in scroll space (the pane applies the offset)

        float Opt(string title, string? sub, Func<float, float, float> right, float rightH)
        {
            float tl = Text.LineHeight(Face.Body700, 17), sl = Text.LineHeight(Face.Body500, 13);
            float rw = right(-1, 0);
            var subLines = sub == null ? [] : Text.Wrap(sub, Face.Body500, 13, cw - 30 - rw - 12);
            float leftH = tl + subLines.Count * sl;
            float h = Math.Max(52, Math.Max(leftH, rightH) + 24 + 2);
            var box = new SKRect(x, cy, x + cw, cy + h);
            p.Panel(box);
            float ty = cy + (h - leftH) / 2;
            p.Label(title, x + 15, Text.Baseline(Face.Body700, 17, ty, tl), Face.Body700, 17, Col.Paper);
            for (int i = 0; i < subLines.Count; i++)
                p.Label(subLines[i], x + 15, Text.Baseline(Face.Body500, 13, ty + tl + i * sl, sl), Face.Body500, 13, Col.Mute);
            right(x + cw - 15, cy + (h - rightH) / 2);
            cy += h + 2;
            return h;
        }

        // a measuring pass is the same call with a negative origin: widgets report their width and draw nothing
        Func<float, float, float> Seg(string key, (string, string)[] opts, string cur) => (r, t) =>
        {
            if (r < 0) return opts.Sum(o => Math.Max(48, Text.Measure(o.Item2, Face.Body700, 14) + 24)) + 4;
            return p.Segments(r, t, opts.Select(o => (o.Item1, o.Item2)).ToArray(), cur, "set", key);
        };
        (string, string)[] onOff = [("1", "On"), ("0", "Off")];

        Opt("Volume", null, (r, t) =>
        {
            if (r < 0) return 150;
            p.Slider(new SKRect(r - 150, t + 2, r, t + 34), s.Vol, "vol");
            return 150;
        }, 36);
        Opt("Menu music", null, Seg("music", onOff, s.Music.ToString()), 48);
        Opt("Camera", "Fixed keeps north up. Steady follows travel. Tight follows the nose.",
            Seg("cam", [("fixed", "Fixed"), ("chase", "Steady"), ("tight", "Tight")], s.Cam), 48);
        Opt("Auto accelerate", "The car drives itself forward. You steer and brake", Seg("auto", onOff, (AutoAccel ? 1 : 0).ToString()), 48);
        Opt("Speed in", null, Seg("mph", [("0", "km/h"), ("1", "mph")], s.Mph.ToString()), 48);
        Opt("Vibration", "Rumbles a game controller on impacts", Seg("vib", onOff, s.Vib.ToString()), 48);
        Opt("Shadows", "Turn off if the game runs slowly", Seg("gfx", onOff, s.Gfx.ToString()), 48);
        Opt("Full screen", null, (r, t) =>
        {
            float w = Text.Measure("TOGGLE", Face.Disp800, 20, .4f) + 32;
            if (r < 0) return w;
            p.Button(new SKRect(r - w, t, r, t + 44), "Toggle", "full", null, Pane.Plain, 20);
            return w;
        }, 44);
        if (_settingsFrom != "pause")
        {
            float bw(string t) => Text.Measure(t.ToUpperInvariant(), Face.Disp800, 20, .4f) + 32;
            Opt("Erase progress", _confirmReset ? "This deletes every street result, car and credit." : "Restart your street career", (r, t) =>
            {
                if (_confirmReset)
                {
                    float w1 = bw("Keep"), w2 = bw("Erase");
                    if (r < 0) return w1 + w2 + 12;
                    var erase = new Pane.Look(Col.Bad, Col.Bad, new SKColor(0x2a, 0x06, 0x06));
                    p.Button(new SKRect(r - w2, t, r, t + 44), "Erase", "erase", null, erase, 20);
                    p.Button(new SKRect(r - w2 - 12 - w1, t, r - w2 - 12, t + 44), "Keep", "noerase", null, Pane.Plain, 20);
                    return w1 + w2 + 12;
                }
                float w = bw("Erase");
                if (r < 0) return w;
                p.Button(new SKRect(r - w, t, r, t + 44), "Erase", "askerase", null, Pane.Plain, 20);
                return w;
            }, 44);
        }
        float nl = Text.LineHeight(Face.Body400, 16);
        p.Label("Progress saves on this Mac after every race or purchase.", x + 14, Text.Baseline(Face.Body400, 16, cy + 6, nl), Face.Body400, 16, Col.Paper);
        cy += nl + 12;
        p.EndScroll();

        _scrollMax = Math.Max(0, cy + 20 - p.H);
        _scroll = Math.Min(_scroll, _scrollMax);
        Bar("Settings", back, false);
    }

    // ----- map -----
    private SKBitmap? _atlas;

    private void BuildAtlas()
    {
        _atlas ??= Pixels.Make(480, 480);
        using var cv = new SKCanvas(_atlas);
        NavDraw.Map(cv, 480, Run!, true);
    }

    private void DrawMap()
    {
        var p = _p; var c = p.C;
        Veil(false);
        if (_atlas == null) BuildAtlas();
        float bar = 64, cw = Math.Min(980, p.W - Gl - Gr), x0 = (p.W - cw) / 2, colW = (cw - 30) / 2;
        float atlas = Math.Min(480, colW);

        var places = Street.Places;
        float h3 = Text.LineHeight(Face.Body700, 18.72f), bl = Text.LineHeight(Face.Body700, 16), btnH = 32 + bl;
        float col2H = 18.72f + h3 + 18.72f + places.Length * (btnH + 8);
        float rowH = Math.Max(atlas, col2H), minH = .9f * (p.H - bar - 26);
        float gridH = Math.Max(rowH, minH), top = bar + 6 + (gridH - rowH) / 2;
        _scrollMax = Math.Max(0, 6 + gridH + 20 - (p.H - bar));
        _scroll = Math.Min(_scroll, _scrollMax);

        p.BeginScroll(new SKRect(0, bar, p.W, p.H), _scroll);
        float ax = x0 + (colW - atlas) / 2, ay = top + (rowH - atlas) / 2;
        using (var img = SKImage.FromPixels(_atlas!.PeekPixels()))
            c.DrawImage(img, new SKRect(ax, ay, ax + atlas, ay + atlas), Pixels.Linear);

        float cx = x0 + colW + 30, cy = top + (rowH - col2H) / 2 + 18.72f;
        p.Label($"Set GPS · {Wins()}/3 wins", cx, Text.Baseline(Face.Body700, 18.72f, cy, h3), Face.Body700, 18.72f, Col.Sun);
        cy += h3 + 18.72f;
        for (int i = 0; i < places.Length; i++)
        {
            var pl = places[i];
            bool open = Street.Unlocked(D, pl);
            D.Street.TryGetValue(pl.Id, out var best);
            string info = !open ? "Win " + Street.Races[i - 1].Name
                : pl.IsRace ? Cash(pl.Prize) + (best != null ? $" · Best P{best.Place} · {FmtTime(best.Time)}" : $" · {pl.Gates!.Length} gates")
                : pl == Street.Shops[0] ? "Switch, sell or paint" : "Buy a car";
            var r = new SKRect(cx, cy, cx + colW, cy + btnH);
            float save = p.Alpha; if (!open) p.Alpha *= .65f;
            p.Box(r, Col.Ink3);
            p.Box(new SKRect(r.Left, r.Top, r.Left + 4, r.Bottom), Pixels.Color(pl.Color));
            p.LabelMid((pl.IsRace ? pl.Id + " · " : "") + pl.Name, r.Left + 16, r.Top, btnH, Face.Body700, 16, Col.Paper);
            p.LabelMid(info, r.Right - 12, r.Top, btnH, Face.Body400, 14, new SKColor(0xc6, 0xcc, 0xd8), 0, Align.Right);
            p.Alpha = save;
            if (open)
            {
                p.AddHit(r, "nav", i.ToString());
                if (p.FocusVisible && p.FocusKey == "nav|" + i) p.FocusRing(r);
            }
            cy += btnH + 8;
        }
        p.EndScroll();
        Bar("City map", "resume");
    }
}
