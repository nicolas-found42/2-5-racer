using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;
using Shop = Racer.Core.Workshop;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private enum BenchPage { Mounted, Catalog, Bin, Tune, Studio }
    private bool _bench, _fitOnly;
    private BenchPage _page;
    private int _row, _variant;
    private WorkOrder? _quote;
    private int[] _draft = [];
    private static readonly string[] Tools = ["Fill", "Brush", "Ring", "Chevron", "Diamond", "Checks"];
    private static readonly string[] Studio = ["Panel", "Tool", "Colour", "Across", "Height", "Size", "Rotate", "Flip"];
    private int[] _brush = [0, 3, 0, 50, 50, 28, 0, 0];
    private static readonly int[] Colors = Mods.Get("paint").Options.Where(o => o.Rgb >= 0).Select(o => o.Rgb).ToArray();
    private static readonly int[][] Options = Shop.Sockets.Select(s => Enumerable.Range(0, Shop.Catalog.Length)
        .Where(i => Shop.Catalog[i].Slot == s.Id).ToArray()).ToArray();
    private PanelPoint?[]? _pick;
    private SKRect _preview;
    private string Panel => Shop.Panels[_brush[0]];
    private SurfaceMark Brush => new(Colors[_brush[2]], _brush[1], _brush[3], _brush[4], _brush[5], _brush[6], _brush[7] != 0);

    private void OpenBench()
    {
        if (_selected == null || !Shop.Supported(_selected.Id) || _confirmPart) return;
        _bench = true; _quote = null; _row = _variant = 0; _fitOnly = false;
        _page = BenchPage.Mounted;
        _draft = D.Shop.Read(_selected.Id).Tune.ToArray();
    }
    private int[] Tray(BuildSheet b, CarFit fit) => Enumerable.Range(0, D.Shop.Bin.Count)
        .Where(i => !_fitOnly || Shop.Fit(b, fit, D.Shop.Bin[i], false, out _) == null).ToArray();

    private int RowCount(BuildSheet b, CarFit fit) => _page switch
    {
        BenchPage.Bin => Tray(b, fit).Length,
        BenchPage.Tune => Shop.Dials.Length,
        BenchPage.Studio => Studio.Length,
        _ => Shop.Sockets.Length
    };
    private static int Wrap(int n, int count) => count == 0 ? 0 : (n % count + count) % count;
    private void Adjust(int delta)
    {
        if (_page == BenchPage.Tune)
        {
            var dial = Shop.Dials[_row];
            _draft[_row] = Math.Clamp(_draft[_row] + delta * dial.Step, dial.Min, dial.Max);
        }
        else if (_page == BenchPage.Studio)
        {
            int[] lengths = [Shop.Panels.Length, Tools.Length, Colors.Length, 101, 101, 81, 360, 2];
            int step = _row switch { 3 or 4 or 5 => 2, 6 => 15, _ => 1 };
            int v = _brush[_row] + delta * step;
            _brush[_row] = _row is 3 or 4 or 5 ? Math.Clamp(v, _row == 5 ? 2 : 0, lengths[_row] - 1) : Wrap(v, lengths[_row]);
        }
        else if (_page == BenchPage.Catalog) _variant = Wrap(_variant + delta, Options[_row].Length);
        else _ang += delta * .35;
    }
    private void BenchKey(string key)
    {
        switch (key)
        {
            case "Escape": case "Backspace": BenchAction("bback", null); break;
            case "Enter": case "NumpadEnter": case "Space": BenchAction("bgo", null); break;
            case "ArrowUp": BenchAction("bup", null); break;
            case "ArrowDown": BenchAction("bdown", null); break;
            case "ArrowLeft": BenchAction("bminus", null); break;
            case "ArrowRight": BenchAction("bplus", null); break;
            case "KeyQ": case "KeyE": case "Tab": BenchAction("bpage", Wrap((int)_page + (key == "KeyQ" ? -1 : 1), 5).ToString()); break;
            case "KeyV": BenchAction("balt", null); break;
            case "KeyF": BenchAction("bextra", null); break;
        }
    }
    private void BenchAction(string a, string? value)
    {
        if (!_bench || _selected is not { } car) return;
        string id = car.Id;
        var b = D.Shop.Read(id);
        var fit = CarFit.For(id)!;
        int n = RowCount(b, fit);
        if (a == "bback")
        {
            if (_quote != null) _quote = null;
            else { _bench = false; _pick = null; _ang = .55; }
            return;
        }
        if (_quote != null)
        {
            if (a != "bgo") return;
            string? error = D.Shop.Confirm(D, id, _quote, _clock);
            _quote = null;
            if (error != null) { Toast(error); return; }
            _app.Save.Store(); _app.Audio.Buy();
            _row = Math.Min(_row, Math.Max(0, RowCount(D.Shop.Read(id), fit) - 1));
            Toast(_app.Save.Ok ? "Work complete" : "Save failed");
            return;
        }
        switch (a)
        {
            case "bpage":
                var next = (BenchPage)int.Parse(value!);
                if (!(next <= BenchPage.Catalog && _page <= BenchPage.Catalog)) _row = 0;
                _page = next; _variant = 0; return;
            case "bup":
            case "bdown":
            case "brow":
                _row = Wrap(a == "brow" ? int.Parse(value!) : _row + (a == "bup" ? -1 : 1), n);
                _variant = 0; return;
            case "bminus": case "bplus": Adjust(a == "bplus" ? 1 : -1); return;
            case "bextra" when _page == BenchPage.Bin: _fitOnly = !_fitOnly; _row = 0; return;
            case "bextra" when _page == BenchPage.Catalog:
                for (int step = 1; step <= Options[_row].Length; step++)
                {
                    int i = Wrap(_variant + step, Options[_row].Length);
                    var candidate = Shop.Catalog[Options[_row][i]];
                    if (Shop.Fit(b, fit, new(candidate, []), true, out _) == null)
                    {
                        _variant = i; return;
                    }
                }
                Toast("No matching parts"); return;
            case "balt" when _page == BenchPage.Tune: _draft = Shop.Dials.Select(d => d.Stock).ToArray(); return;
            case "balt" when _page == BenchPage.Mounted: _page = BenchPage.Catalog; _variant = 0; return;
            case "bgo": case "balt": case "bextra": break;
            default: return;
        }
        if (n == 0) return;
        var job = _page switch
        {
            BenchPage.Mounted => Job.Remove,
            BenchPage.Catalog => a == "balt" ? Job.Buy : Job.Swap,
            BenchPage.Bin => a == "balt" ? Job.Sell : Job.Fit,
            BenchPage.Tune => Job.Tune,
            _ => a == "bextra" ? Job.Sheet : a == "balt" ? Job.Undo : Job.Paint
        };
        int index = _page == BenchPage.Bin ? Tray(b, fit)[_row] : _page == BenchPage.Catalog ? Options[_row][_variant] : 0;
        string target = _page == BenchPage.Studio ? Panel : _page <= BenchPage.Catalog ? Shop.Sockets[_row].Id : "";
        var why = D.Shop.Quote(D, id, job, target, index, _clock, out _quote, _draft, Brush);
        if (why != null) Toast(why);
    }

    private void PickPaint(float x, float y)
    {
        if (_pick == null || _quote != null || !_preview.Contains(x, y)) return;
        int w = (int)Math.Sqrt(_pick.Length);
        int i = (int)((x - _preview.Left) / _preview.Width * w), j = (int)((y - _preview.Top) / _preview.Height * w);
        if ((uint)i >= w || (uint)j >= w) return;
        if (_pick[i + w * j] is not { } hit) { Toast("Choose painted bodywork"); return; }
        _brush[0] = Array.IndexOf(Shop.Panels, hit.Panel);
        _brush[3] = Math.Clamp((int)Math.Round(hit.U * 100), 0, 100);
        _brush[4] = Math.Clamp((int)Math.Round(hit.V * 100), 0, 100);
    }

    private void DrawBench(CarSpec car)
    {
        var p = _p;
        float w = p.W, h = p.H, left = Math.Clamp(w * .32f, 262, 416), mid = (w + left) / 2;
        var b = D.Shop.Read(car.Id);
        var fit = CarFit.For(car.Id)!;
        bool painting = _page == BenchPage.Studio;
        int n = RowCount(b, fit);
        var tray = _page == BenchPage.Bin ? Tray(b, fit) : [];
        var socket = _page <= BenchPage.Catalog ? Shop.Sockets[_row] : null;
        var selected = _page == BenchPage.Catalog ? Shop.Catalog[Options[_row][_variant]] : null;
        var item = selected != null ? new AssemblyItem(selected, []) : tray.Length > 0 ? D.Shop.Bin[tray[_row]] : null;
        var display = b.Copy();
        string? fault = null;
        if (item != null) fault = Shop.Fit(b, fit, item, selected != null, out display);
        if (fault != null) display = b;
        if (_page == BenchPage.Tune) display.Tune = _draft;
        if (painting && display.At(Panel) != null && _quote?.Job is not (Job.Sheet or Job.Undo)) display.Stamp(Panel, Brush);
        if (painting && _quote?.Job == Job.Undo && display.At(Panel) is { } panel)
            display.Parts[Panel] = panel with { Marks = [.. panel.Marks.SkipLast(1)] };
        Workshop(p, 92, h - 65);
        void Label(string text, float x, float y, float width, float height, SKColor col, float size = 16, Align align = Align.Left)
        {
            p.LabelMid(Text.Fit(text, Face.Body700, size, width - 8), align == Align.Center ? x + width / 2 : align == Align.Right ? x + width - 4 : x + 4,
                y, height, Face.Body700, size, col, 0, align);
        }
        void Button(string label, float x, float y, float width, float height, string action, string? val = null, bool on = false)
        {
            var r = SKRect.Create(x, y, width, height);
            p.Box(r, on ? Ice : Glass, 7); p.Border(r, on ? Ice : Alloy.A(.45), 1, 7);
            Label(label, x, y, width, height, on ? Glass : SKColors.White, 16, Align.Center);
            p.AddHit(r, action, val);
        }
        p.Box(new SKRect(0, 0, w, 94), Glass);
        Label("WORKBENCH", 16, 2, left - 20, 42, Ice, 22);
        Label(car.Name, left, 2, w - left - 170, 42, Alloy, 18);
        Label(Cash(D.Credits), w - 165, 2, 150, 42, SKColors.White, 20, Align.Right);
        for (int i = 0; i < 5; i++)
            Button(((BenchPage)i).ToString().ToUpperInvariant(), 12 + i * (w - 20) / 5, 46, (w - 20) / 5 - 5, 40, "bpage", i.ToString(), (int)_page == i);
        p.Box(new SKRect(0, 94, left, h - 62), Glass);
        float rowH = Math.Clamp((h - 212) / 8, 32, 47);
        int rows = Math.Max(1, (int)((h - 210) / rowH)), first = Math.Clamp(_row - rows / 2, 0, Math.Max(0, n - rows));
        string[] values = [Shop.Mount(Panel).Name, Tools[_brush[1]], $"#{Brush.Color:X6}", $"{Brush.U}%", $"{Brush.V}%", $"{Brush.Radius}%", $"{Brush.Angle}°", Brush.Flip ? "Yes" : "No"];
        for (int i = first; i < Math.Min(n, first + rows); i++)
        {
            string name, detail;
            if (_page == BenchPage.Tune)
            {
                var d = Shop.Dials[i]; name = d.Name; detail = $"{_draft[i] / 1000.0:0.##} {d.Unit}";
            }
            else if (painting) { name = Studio[i]; detail = values[i]; }
            else
            {
                var part = _page == BenchPage.Bin ? D.Shop.Bin[tray[i]].Root : b.At(Shop.Sockets[i].Id);
                var mount = _page == BenchPage.Bin ? Shop.Mount(part!.Slot) : Shop.Sockets[i];
                name = (mount.Parent == null ? "" : "› ") + mount.Name;
                detail = part?.Name ?? (mount.Required ? "Missing" : "Open");
            }
            var r = SKRect.Create(9, 100 + (i - first) * rowH, left - 18, rowH - 3);
            if (i == _row) p.Box(r, Ice.A(.19), 5);
            Label(name, 13, r.Top, left * .52f, r.Height, i == _row ? Ice : SKColors.White, 16);
            Label(detail, left * .54f, r.Top, left * .46f - 14, r.Height, Alloy, 15, Align.Right);
            if (painting && i == 2) p.Box(SKRect.Create(left * .55f, r.MidY - 6, 12, 12), new SKColor(0xff000000u | (uint)Brush.Color), 3);
            p.AddHit(r, "brow", i.ToString());
        }
        if (n == 0) Label(_fitOnly ? "No open mounts match" : "Bin is empty", 12, 104, left - 24, 40, Alloy);
        Button("↑", 10, h - 104, 46, 35, "bup");
        Button("↓", left - 56, h - 104, 46, 35, "bdown");
        Label($"{(n == 0 ? 0 : _row + 1)} / {n}", 58, h - 104, left - 116, 35, Alloy, 15, Align.Center);
        var area = new SKRect(left + 8, 138, w - 8, h - 146);
        string slot = socket?.Id ?? item?.Root.Slot ?? "";
        if (_page == BenchPage.Tune) DrawDyno(car, b, display, area);
        else if (slot is "driver" or "passenger" or "dash" or "steer" or "charm" or "box1" or "box2" or "gauge")
            Cabin(display, area);
        else BenchCar(car, display, area, painting);
        var perf = display.Profile();
        string title = painting ? $"Click a panel   /   {D.Shop.Stamps} decals left" : _page == BenchPage.Tune ?
            $"Drive force {perf.Power:P0}    •    Grip {perf.Grip:P0}    •    Top speed {perf.Limit:P0}" :
            item != null ? $"{Shop.Mount(slot).Name}   /   {item.Root.Name}   {Cash(item.Root.Cost)}" :
            socket != null && b.At(slot) != null ? $"{socket.Name}    /    {Shop.Group(b, slot).Children.Count} attached" : "Parts inventory";
        p.Box(new SKRect(left, 94, w, 138), Glass.A(.9));
        Label(title, left + 4, 94, w - left - 8, 44, Ice, 18, Align.Center);
        string? measurement = null;
        if (slot is "fw" or "ft" or "rw" or "rt")
        {
            var axle = fit.WheelAt(slot[0] == 'r' ? 0 : 1)!.Value;
            var wheel = display.At(slot[0] + "w");
            int bead = wheel is { Diameter: > 0 } ? wheel.Diameter : Shop.StockDiameter(axle);
            int width = wheel is { Width: > 0 } ? wheel.Width : Shop.StockWidth(axle);
            measurement = $"R{bead}   •   {width / 10.0:g} in   •   ET {wheel?.Offset ?? 0} mm   /   arch gap {axle.Gap * 28:0} mm";
        }
        string status = fault ?? measurement ?? (display.Blocker() is string missing ? "Missing " + missing :
            $"Ready    /    {display.MassDelta() / 1000.0:+0.0;-0.0;0} kg    /    {D.Shop.Labor}s labour");
        p.Box(new SKRect(left, h - 146, w, h - 62), Glass.A(.94));
        Label(status, left + 5, h - 146, w - left - 10, 34, fault != null || display.Blocker() != null ? Col.Sun : Col.Good, 16, Align.Center);
        string adjust = _page switch
        {
            BenchPage.Tune => Shop.Dials[_row].Name,
            BenchPage.Studio => values[_row],
            BenchPage.Catalog => $"Option {_variant + 1} / {Options[_row].Length}",
            _ => "Orbit"
        };
        Button("←", left + 14, h - 108, 53, 38, "bminus"); Button("→", w - 67, h - 108, 53, 38, "bplus");
        Label(adjust, left + 72, h - 108, w - left - 144, 38, SKColors.White, 17, Align.Center);
        p.Box(new SKRect(0, h - 62, w, h), Glass);
        string[] go = ["Remove", "Buy + fit", "Fit", "Apply tune", "Paint"], alt = ["Browse", "Buy to bin", "Sell", "Reset", "Undo"];
        Button("Esc   Back", 10, h - 53, w * .16f, 43, "bback");
        Button("Tab   Next", 16 + w * .16f, h - 53, w * .16f, 43, "bpage", Wrap((int)_page + 1, 5).ToString());
        if (painting || _page is BenchPage.Bin or BenchPage.Catalog)
            Button(painting ? "F   Sheet $20" : _page == BenchPage.Bin ? (_fitOnly ? "F   Fit only ✓" : "F   Fit only") : "F   Next fit", 22 + w * .32f, h - 53, w * .2f, 43, "bextra");
        Button("V   " + alt[(int)_page], w * .54f + 16, h - 53, w * .2f, 43, "balt");
        Button("Enter   " + go[(int)_page], w * .75f + 12, h - 53, w * .25f - 22, 43, "bgo", on: true);
        if (_quote is { } q)
        {
            p.Hits.Clear();
            p.Box(new SKRect(0, 0, w, h), SKColors.Black.A(.71));
            float cw = Math.Min(440, w - 28), x = (w - cw) / 2, y = h / 2 - 105;
            p.Box(SKRect.Create(x, y, cw, 210), Glass, 15);
            p.Border(SKRect.Create(x, y, cw, 210), Ice, 1, 15);
            Label(q.Job + "   /   " + (item?.Root.Name ?? socket?.Name ?? (painting ? Shop.Mount(Panel).Name : "Setup")), x + 18, y + 8, cw - 36, 47, Ice, 22);
            Label($"{(q.Price < 0 ? "Receive" : "Cost")} {Cash(Math.Abs(q.Price))}    •    {q.Seconds}s labour", x + 18, y + 58, cw - 36, 32, SKColors.White, 18);
            Label($"Balance {Cash(D.Credits - q.Price)}    /    {Math.Max(0, Math.Ceiling(q.Until - _clock))}s left", x + 18, y + 92, cw - 36, 32, Alloy);
            Button("Esc   Cancel", x + 17, y + 145, cw / 2 - 24, 44, "bback");
            Button("Enter   Confirm", x + cw / 2 + 7, y + 145, cw / 2 - 24, 44, "bgo", on: true);
        }
    }
}
