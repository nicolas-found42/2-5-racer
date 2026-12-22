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
    private static readonly string[] PaintRows = ["Panel", "Shape", "Color", "Across", "Up", "Size", "Rotation", "Mirrored"];
    private static readonly (string, string)[] Pages = [("0", "Parts"), ("1", "Shop"), ("2", "Storage"), ("3", "Tuning"), ("4", "Decals")];
    private static readonly string[] TuneNotes = ["Stiffer springs roll less and slide sooner.", "Higher settles faster after a bump.", "Lower looks better and leaves less travel.", "Higher pulls harder but lowers top speed.", "More boost, more power.", "Grip is best at 32 psi."];
    private int[] _brush = [0, 3, 0, 50, 50, 28, 0, 0];
    private static readonly (string Name, int Rgb)[] Colors = Mods.Get("paint").Options.Where(o => o.Rgb >= 0).Select(o => (o.Name, o.Rgb)).ToArray();
    private static readonly int[][] Options = Shop.Sockets.Select(s => Enumerable.Range(0, Shop.Catalog.Length)
        .Where(i => Shop.Catalog[i].Slot == s.Id).ToArray()).ToArray();
    private PanelPoint?[]? _pick;
    private SKRect _preview;
    private string PanelId => Shop.Panels[_brush[0]];
    private SurfaceMark Brush => new(Colors[_brush[2]].Rgb, _brush[1], _brush[3], _brush[4], _brush[5], _brush[6], _brush[7] != 0);

    private void OpenBench()
    {
        if (_selected == null || !Shop.Supported(_selected.Id)) return;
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
        BenchPage.Studio => PaintRows.Length,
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
    private void BenchAction(string a, string? value)
    {
        if (!_bench || _selected is not { } car) return;
        string id = car.Id;
        var b = D.Shop.Read(id);
        var fit = CarFit.For(id)!;
        int n = RowCount(b, fit);
        if (a == "bback") { _bench = false; _pick = null; _quote = null; _ang = .55; return; }
        switch (a)
        {
            case "bpage":
            case "bstep":
                var next = (BenchPage)(a == "bpage" ? int.Parse(value!) : Wrap((int)_page + int.Parse(value!), 5));
                if (!(next <= BenchPage.Catalog && _page <= BenchPage.Catalog)) _row = 0;
                _page = next; _variant = 0; return;
            case "brow" when int.Parse(value!) == _row && _page is BenchPage.Mounted or BenchPage.Bin: a = "bgo"; break; // a second click acts, like Enter
            case "brow" when int.Parse(value!) == _row: return; // it is already chosen: keep its settings
            case "bup":
            case "bdown":
            case "brow":
                _row = Wrap(a == "brow" ? int.Parse(value!) : _row + (a == "bup" ? -1 : 1), n);
                _variant = 0; return;
            case "bminus": case "bplus": case "badj": Adjust(a == "badj" ? int.Parse(value!) : a == "bplus" ? 1 : -1); return;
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
                Toast("Nothing here fits this car"); return;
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
        string target = _page == BenchPage.Studio ? PanelId : _page <= BenchPage.Catalog ? Shop.Sockets[_row].Id : "";
        var why = D.Shop.Quote(D, id, job, target, index, _clock, out _quote, _draft, Brush);
        if (why != null) { Toast(why); return; }
        AskWork(id, fit, job, target, index);
    }

    /// <summary>Every job is priced and confirmed before anything is spent or moved.</summary>
    private void AskWork(string id, CarFit fit, Job job, string target, int index)
    {
        var q = _quote!;
        string part = job switch
        {
            Job.Buy or Job.Swap => $"{Shop.Mount(Shop.Catalog[index].Slot).Name}: {Shop.Catalog[index].Name}",
            Job.Fit or Job.Sell => $"{Shop.Mount(D.Shop.Bin[index].Root.Slot).Name}: {D.Shop.Bin[index].Root.Name}",
            Job.Remove => Shop.Mount(target).Name + ", with everything attached to it. It goes to storage.",
            Job.Tune => "The new settings replace the current ones.",
            Job.Sheet => "Five more shapes to paint with.",
            Job.Undo => "The last mark on the " + Shop.Mount(target).Name.ToLowerInvariant() + " will be removed.",
            _ => $"{Tools[Brush.Shape]} in {Colors[_brush[2]].Name.ToLowerInvariant()}, on the {Shop.Mount(target).Name.ToLowerInvariant()}.",
        };
        var (title, yes) = job switch
        {
            Job.Remove => ("Remove this part?", "Remove"),
            Job.Fit => ("Fit this part?", "Fit"),
            Job.Buy => ("Buy for storage?", "Buy"),
            Job.Swap => ("Buy and fit?", "Buy and fit"),
            Job.Sell => ("Sell this part?", "Sell"),
            Job.Tune => ("Apply this setup?", "Apply"),
            Job.Paint => ("Paint this?", "Paint"),
            Job.Undo => ("Undo the last mark?", "Undo"),
            _ => ("Buy a decal sheet?", "Buy"),
        };
        Confirm(new Ask(title, part, () => q.Price == 0 ? [("Price", "Free")] : [(q.Price < 0 ? "You get" : "Price", Cash(Math.Abs(q.Price))), ("Cash after", Cash(D.Credits - q.Price))], yes, () =>
        {
            // the dialog holds everything still, so take the price again and act on it at once
            var why = D.Shop.Quote(D, id, job, target, index, _clock, out var order, [.. q.Tune], q.Mark) ?? D.Shop.Confirm(D, id, order!, _clock);
            _quote = null;
            if (why != null) { Toast(why); return; }
            _app.Save.Store(); if (q.Price > 0) _app.Audio.Buy();
            _row = Math.Min(_row, Math.Max(0, RowCount(D.Shop.Read(id), fit) - 1));
            Toast(!_app.Save.Ok ? "Progress cannot be saved" : job switch
            {
                Job.Remove => "Moved to storage",
                Job.Buy => "Added to storage",
                Job.Fit or Job.Swap => "Fitted",
                Job.Sell => "Sold for " + Cash(-q.Price),
                Job.Tune => "Setup applied",
                Job.Paint => "Painted",
                Job.Undo => "Mark removed",
                _ => "5 decals added",
            });
        }));
    }

    private void PickPaint(float x, float y)
    {
        if (_pick == null || _quote != null || !_preview.Contains(x, y)) return;
        int w = (int)Math.Sqrt(_pick.Length);
        int i = (int)((x - _preview.Left) / _preview.Width * w), j = (int)((y - _preview.Top) / _preview.Height * w);
        if ((uint)i >= w || (uint)j >= w) return;
        if (_pick[i + w * j] is not { } hit) { Toast("Click a door, the hood, the roof or the rear deck"); return; }
        _brush[0] = Array.IndexOf(Shop.Panels, hit.Panel);
        _brush[3] = Math.Clamp((int)Math.Round(hit.U * 100), 0, 100);
        _brush[4] = Math.Clamp((int)Math.Round(hit.V * 100), 0, 100);
    }

    private void DrawBench(CarSpec car)
    {
        var p = _p;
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
        if (painting && display.At(PanelId) != null && _quote?.Job is not (Job.Sheet or Job.Undo)) display.Stamp(PanelId, Brush);
        if (painting && _quote?.Job == Job.Undo && display.At(PanelId) is { } panel)
            display.Parts[PanelId] = panel with { Marks = [.. panel.Marks.SkipLast(1)] };
        Studio();
        var area = new SKRect(Stage.Left, 100, Stage.Right, Bottom - 110);
        string slot = socket?.Id ?? item?.Root.Slot ?? "";
        if (_page == BenchPage.Tune) DrawDyno(car, b, display, area);
        else if (slot is "driver" or "passenger" or "dash" or "steer" or "charm" or "box1" or "box2" or "gauge") Cabin(display, new SKRect(area.Left + 24, area.Top, area.Right - 24, area.Bottom));
        else BenchCar(car, display, area, painting);

        float y = Panel("Workbench", car.Name, dimWorld: false) - 10;
        Money();
        Tabs(y, Pages, ((int)_page).ToString(), "bpage", "bstep");
        y += 52;
        var list = new SKRect(Unit.Edge - Unit.Pad, y, Unit.Panel - Unit.Edge + Unit.Pad, Bottom - 12);
        if (n == 0)
            foreach (string line in Text.Wrap(_fitOnly ? "Nothing in storage fits an open mount on this car." : "Storage is empty. Parts you remove, and parts you buy for later, are kept here.", Face.Body500, Unit.Lead, list.Width - 28))
            { p.Label(line, Unit.Edge, y + 26, Face.Body500, Unit.Lead, Col.Dim); y += 26; }
        List(list, "bench" + _page + _fitOnly, n, _row, 40, (i, r) =>
        {
            r.Bottom -= 2;
            bool on = i == _row, steps = on && _page is BenchPage.Catalog or BenchPage.Tune or BenchPage.Studio;
            var (ink, soft) = p.RowFill(r, on, p.Hovered("brow", i.ToString()));
            string name, value; SKColor? swatch = null; float x = r.Left + Unit.Pad;
            if (_page == BenchPage.Tune) { var dial = Shop.Dials[i]; name = dial.Name; value = $"{_draft[i] / 1000.0:0.##} {dial.Unit}".TrimEnd(); }
            else if (painting)
            {
                name = PaintRows[i];
                value = i switch { 0 => Shop.Mount(PanelId).Name, 1 => Tools[_brush[1]], 2 => Colors[_brush[2]].Name, 6 => _brush[6] + "°", 7 => _brush[7] != 0 ? "Yes" : "No", _ => _brush[i] + "%" };
                if (i == 2) swatch = Pixels.Color(Brush.Color);
            }
            else
            {
                var part = _page == BenchPage.Bin ? D.Shop.Bin[tray[i]].Root : b.At(Shop.Sockets[i].Id);
                var mount = _page == BenchPage.Bin ? Shop.Mount(part!.Slot) : Shop.Sockets[i];
                name = mount.Name;
                if (mount.Parent != null && _page != BenchPage.Bin) x += Shop.Mount(mount.Parent).Parent == null ? 16 : 32;
                value = steps ? Shop.Catalog[Options[i][_variant]].Name : part?.Name ?? (mount.Required ? "Missing" : "Empty");
                if (!on && part == null) soft = mount.Required ? Col.Bad : Col.Faint;
            }
            p.AddHit(r, "brow", i.ToString());
            if (steps) Stepper(r, value, true, "badj", swatch);
            else
            {
                value = Text.Fit(value, Face.Body600, Unit.Body, r.Width * .48f);
                p.Mid(value, r.Right - Unit.Pad, r.MidY, Face.Body600, Unit.Body, soft, Align.Right);
                if (swatch is { } col) p.Box(SKRect.Create(r.Right - Unit.Pad - Text.Measure(value, Face.Body600, Unit.Body) - 28, r.MidY - 9, 18, 18), col);
            }
            p.Mid(name, x, r.MidY, Face.Body600, Unit.Body, ink, Align.Left, r.Right - x - 60 - Text.Measure(value, Face.Body600, Unit.Body) - (steps ? 30 : 0));
        });

        // what is wrong with this choice, or what it measures
        string? size = null;
        if (slot is "fw" or "ft" or "rw" or "rt")
        {
            var axle = fit.WheelAt(slot[0] == 'r' ? 0 : 1)!.Value;
            var wheel = display.At(slot[0] + "w");
            int bead = wheel is { Diameter: > 0 } ? wheel.Diameter : Shop.StockDiameter(axle), width = wheel is { Width: > 0 } ? wheel.Width : Shop.StockWidth(axle);
            size = $"{bead} in rim, {width / 10.0:g} in wide, offset {wheel?.Offset ?? 0} mm";
        }
        string? missing = display.Blocker();
        string status = fault ?? size ?? (missing != null ? "Cannot be driven without: " + missing.ToLowerInvariant() : painting ? (p.PadPrompts ? "" : "Click the car to place it. ") + $"{D.Shop.Stamps} decals left" : _page == BenchPage.Tune ? TuneNotes[_row]
            : selected != null ? "Fits this car" : _page == BenchPage.Bin && item != null ? "Fits this car" : $"Weight {display.MassDelta() / 1000.0:+0.0;-0.0;0} kg from factory");
        string title = painting ? $"{Tools[Brush.Shape]}, {Colors[_brush[2]].Name.ToLowerInvariant()}" : _page == BenchPage.Tune ? Shop.Dials[_row].Name
            : item != null ? $"{Shop.Mount(slot).Name}: {item.Root.Name}" : socket == null ? "Storage" : b.At(slot) is { } now ? $"{socket.Name}: {now.Name}" : socket.Name + ": empty";
        int extras = _page == BenchPage.Mounted && b.At(slot) != null ? Shop.Group(b, slot).Children.Count : 0;
        if (extras > 0 && fault == null && missing == null) status = extras == 1 ? "1 part is attached to it" : extras + " parts are attached to it";

        var (go, can) = _page switch
        {
            BenchPage.Mounted => (b.At(slot) != null ? "Remove" : "Nothing fitted", b.At(slot) != null),
            BenchPage.Catalog => (fault != null ? "Does not fit" : D.Credits < selected!.Cost ? $"Need {Cash(selected.Cost - D.Credits)} more" : "Buy and fit " + Cash(selected.Cost), fault == null && D.Credits >= selected!.Cost),
            BenchPage.Bin => (fault != null ? "Does not fit" : "Fit", n > 0 && fault == null),
            BenchPage.Tune => ("Apply", !_draft.SequenceEqual(b.Tune)),
            _ => (Brush.Shape == 0 ? "Paint $35" : Brush.Shape == 1 ? "Paint $5" : "Paint", true),
        };
        float taken = n > 0 ? Primary(go, "bgo", can) : 0;
        if (n > 0) Caption(title, status, fault != null || missing != null ? Col.Bad : null, taken);

        var hints = new List<(Cue, string, string, string?, bool)> { Hint(Cue.Back, "Back", "bback") };
        if (_page is BenchPage.Mounted or BenchPage.Bin) hints.Add(Hint(Cue.Turn, "Turn car", "")); else hints.Add(Hint(Cue.Turn, "Change", ""));
        hints.Add(_page switch
        {
            BenchPage.Mounted => Hint(Cue.Alt, "Shop for this", "balt"),
            BenchPage.Catalog => Hint(Cue.Alt, "Buy for storage", "balt", null, D.Credits >= selected!.Cost),
            BenchPage.Bin => Hint(Cue.Alt, "Sell", "balt", null, n > 0),
            BenchPage.Tune => Hint(Cue.Alt, "Factory settings", "balt"),
            _ => Hint(Cue.Alt, "Undo last", "balt", null, b.At(PanelId)?.Marks.Count > 0),
        });
        if (_page == BenchPage.Catalog) hints.Add(Hint(Cue.Extra, "Next that fits", "bextra"));
        else if (_page == BenchPage.Bin) hints.Add(Hint(Cue.Extra, _fitOnly ? "Show all" : "Only what fits", "bextra"));
        else if (painting) hints.Add(Hint(Cue.Extra, "Buy 5 decals, $20", "bextra", null, D.Credits >= 20));
        Foot([.. hints]);
    }
}
