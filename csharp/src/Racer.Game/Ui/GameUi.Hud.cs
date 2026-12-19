using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private SKBitmap? _mini;
    private static readonly SKColor HudBg = new(13, 15, 21, 184), HudCard = new(0x10, 0x16, 0x22, 0xed);

    private void DrawHud()
    {
        var p = _p; var c = p.C; var run = Run!; var ev = run.Event; var car = run.Car; var target = run.Target;
        float W = p.W, H = p.H;
        var near = ev == null ? Street.Nearby(car) : null;
        bool open = near != null && Street.Unlocked(D, near);

        if (ev != null)
        {
            p.Box(new SKRect(0, 0, W, 5), new SKColor(0, 0, 0, 89));
            p.Box(new SKRect(0, 0, W * run.Gate / ev.Gates!.Length, 5), Col.Hot);
        }

        // top left: where you are and the clock or your money
        string ss = (ev != null ? $"{ev.Name} · P{Street.Position(run)}/3" : $"Free roam · {Wins()}/3 wins").ToUpperInvariant();
        string time = ev != null ? FmtTime(run.T) : Cash(D.Credits);
        float pixLh = Text.LineHeight(Face.Pix, 12), timeLh = 31 * .9f, zero = Text.Measure("0", Face.Disp800, 31);
        float tlW = Math.Max(Text.Measure(ss, Face.Pix, 12, .72f), Math.Max(Text.Measure(time, Face.Disp800, 31), zero * 3.6f)) + 20;
        float tlH = 6 + pixLh + 4 + timeLh + 7;
        p.Box(new SKRect(Gl, 14, Gl + tlW, 14 + tlH), HudBg, 4);
        p.Label(ss, Gl + 10, Text.Baseline(Face.Pix, 12, 20, pixLh), Face.Pix, 12, Col.Paper, .72f);
        p.Label(time, Gl + 10, Text.Baseline(Face.Disp800, 31, 20 + pixLh + 4, timeLh), Face.Disp800, 31, Col.Paper);

        // top right: speed, gear, unit
        string speed = Speed(car.Speed).ToString(), gear = car.Vf < -1 ? "R" : car.Gear.ToString(), unit = (Set.Mph != 0 ? "mph" : "km/h").ToUpperInvariant();
        float speedW = Math.Max(Text.Measure(speed, Face.Disp800, 31), zero * 2.4f);
        float unitW = Math.Max(Text.Measure(gear, Face.Pix, 14, .84f), Text.Measure(unit, Face.Pix, 12, .72f));
        float trW = 10 + speedW + 10 + unitW + 10, gearLh = 21, unitLh = 18, trH = Math.Max(timeLh, gearLh + unitLh) + 13;
        float trX = W - Gr - trW;
        p.Box(new SKRect(trX, 14, W - Gr, 14 + trH), HudBg, 4);
        float bottom = 14 + trH - 7;
        p.Label(speed, trX + 10 + speedW, Text.Baseline(Face.Disp800, 31, bottom - timeLh, timeLh), Face.Disp800, 31, Col.Paper, 0, Align.Right);
        float ux = trX + 10 + speedW + 10;
        p.Label(gear, ux, Text.Baseline(Face.Pix, 14, bottom - gearLh - unitLh, gearLh), Face.Pix, 14, Col.Sun, .84f);
        p.Label(unit, ux, Text.Baseline(Face.Pix, 12, bottom - unitLh, unitLh), Face.Pix, 12, new SKColor(0xd5, 0xda, 0xe4), .72f);

        // pause
        var pr = new SKRect(W - Gr - 46, 70, W - Gr, 116);
        p.Box(pr, HudBg, 4);
        p.Box(new SKRect(pr.MidX - 8, pr.MidY - 8, pr.MidX - 3, pr.MidY + 8), Col.Paper);
        p.Box(new SKRect(pr.MidX + 3, pr.MidY - 8, pr.MidX + 8, pr.MidY + 8), Col.Paper);
        p.AddHit(pr, "hud-pause");

        // map
        float ms = Math.Clamp(W * .14f, 92, 162), lblLh = Math.Max(Text.LineHeight(Face.Body400, 16), pixLh);
        float gh = 8 + ms + (ev == null ? lblLh : 0), gx = W - Gr - (ms + 8), gy = 128;
        var gr = new SKRect(gx, gy, gx + ms + 8, gy + gh);
        p.Box(gr, HudCard, 4);
        _mini ??= Pixels.Make(240, 240);
        using (var cv = new SKCanvas(_mini)) NavDraw.Map(cv, 240, run, false);
        using (var img = SKImage.FromPixels(_mini.PeekPixels()))
            c.DrawImage(img, new SKRect(gx + 4, gy + 4, gx + 4 + ms, gy + 4 + ms), Pixels.Linear);
        if (ev == null)
        {
            p.Label("MAP · M", gr.MidX, Text.Baseline(Face.Pix, 12, gy + 4 + ms, lblLh), Face.Pix, 12, Col.Paper, .72f, Align.Center);
            p.AddHit(gr, "hud-map");
        }

        // next stop
        string label = target.Name;
        if (ev != null)
        {
            var next = run.Gate + 1 < ev.Gates!.Length ? ev.Gates[run.Gate + 1] : (Pt?)null;
            var prev = run.Gate - 1 >= 0 ? ev.Gates[run.Gate - 1] : new Pt(ev.X, ev.Y);
            double turn = next is { } n ? (target.X - prev.X) * (n.Y - target.Y) - (target.Y - prev.Y) * (n.X - target.X) : 0;
            string cue = next == null ? "Finish" : turn > 0 ? "Right" : turn < 0 ? "Left" : "Straight";
            label = $"{run.Gate + 1}/{ev.Gates.Length} · {cue}";
        }
        string notes = $"{label} · {RoundHalfUp(Street.Distance(car, target) / 7.5)} m";
        var noteCol = string.IsNullOrEmpty(target.Color) ? Col.Sun : Pixels.Color(target.Color);
        float nw = Text.Measure(notes, Face.Body700, 16) + 32, nlh = Text.LineHeight(Face.Body700, 16);
        var nr = new SKRect((W - nw) / 2, 14, (W + nw) / 2, 14 + nlh + 20);
        p.Box(nr, HudCard, 4);
        p.Label(notes, nr.Left + 16, Text.Baseline(Face.Body700, 16, 24, nlh), Face.Body700, 16, noteCol);

        // join / enter prompt
        if (near != null)
        {
            string t = !open ? "Win " + Street.Races[int.Parse(near.Id) - 2].Name
                : "E · " + (near.IsRace ? near.Name + " · " + Cash(near.Prize) : "Enter " + near.Name);
            t = t.ToUpperInvariant();
            float bw = Text.Measure(t, Face.Disp800, 17, .34f) + 32, bh = 44;
            var br = new SKRect((W - bw) / 2, H - H * .1f - bh, (W + bw) / 2, H - H * .1f);
            p.Button(br, t, "hud-action", null, Pane.Sunny, 17, open, null, .02f);
        }

        // 3, 2, 1
        if (run.State == RunState.Count)
        {
            string n = ((int)Math.Ceiling(run.Count)).ToString();
            float fs = Math.Clamp(W * .4f, 120, 240), top = H * .26f;
            float bl = Text.Baseline(Face.Disp900, fs, top, fs);
            p.Label(n, W / 2, bl + 6, Face.Disp900, fs, new SKColor(0, 0, 0, 89), 0, Align.Center);
            p.Label(n, W / 2, bl, Face.Disp900, fs, Col.Paper, 0, Align.Center);
        }
    }
}
