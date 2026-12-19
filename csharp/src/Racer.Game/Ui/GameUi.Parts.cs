using Racer.Core;
using SkiaSharp;

namespace Racer.Game.Ui;

/// <summary>The garage's cosmetic parts block: pick a slot, try a style on the turntable, buy it, choose its colour.</summary>
public sealed partial class GameUi
{
    private int _slot;
    private string? _pvCar;
    private int _pvSlot = -1, _pvStyle;

    private void ClearPreview() { _pvCar = null; _pvSlot = -1; }

    /// <summary>What the turntable shows: the installed parts, with the style being tried on swapped in.</summary>
    private Loadout? ShownParts(CarSpec car)
    {
        var styles = Parts.Installed(D, car.Id);
        if (_pvCar == car.Id && _pvSlot >= 0) styles[_pvSlot] = _pvStyle;
        return styles.All(s => s == 0) ? null : new Loadout(styles, Parts.Color(D, car.Id));
    }

    private static bool CanDress(CarSpec car) => Enumerable.Range(0, Parts.Slots).Any(s => Parts.Fits(car.Id, s));

    /// <summary>Chips that wrap onto as many rows as the width needs.</summary>
    private void ChipRows(Flow f, float x, float w, IReadOnlyList<(string Label, string Action, string Val, bool On, bool Try)> chips)
    {
        const float h = 36, gap = 6;
        var rows = new List<List<(string Label, string Action, string Val, bool On, bool Try, float W)>> { new() };
        float used = 0;
        foreach (var (label, action, val, on, tryOn) in chips)
        {
            float cw = Text.Measure(label.ToUpperInvariant(), Face.Pix, 12) + 24;
            if (used > 0 && used + gap + cw > w) { rows.Add([]); used = 0; }
            rows[^1].Add((label, action, val, on, tryOn, cw));
            used += cw + (used > 0 ? gap : 0);
        }
        foreach (var row in rows)
            f.Add(h, y =>
            {
                float cx = x;
                foreach (var (label, action, val, on, tryOn, cw) in row)
                {
                    var r = new SKRect(cx, y, cx + cw, y + h);
                    var look = on ? Pane.ChipOn : tryOn ? Pane.Sunny : Pane.Chip;
                    _p.Box(r, look.Fill, 4);
                    _p.Border(r, look.Border, 2);
                    _p.LabelMid(label.ToUpperInvariant(), r.MidX, r.Top, h, Face.Pix, 12, look.Ink, 0, Align.Center);
                    _p.AddHit(r, action, val);
                    if (_p.FocusVisible && _p.FocusKey == action + "|" + val) _p.FocusRing(r);
                    cx += cw + gap;
                }
            });
    }

    /// <summary>Adds the parts controls to the garage's action column.</summary>
    private void AddPartsBlock(Flow f, CarSpec car, float x, float w)
    {
        if (!CanDress(car)) return;
        if (_slot < 0 || _slot >= Parts.Slots || !Parts.Fits(car.Id, _slot)) _slot = Enumerable.Range(0, Parts.Slots).First(s => Parts.Fits(car.Id, s));
        FlowPix(f, x, "Parts", Col.Sun);
        var installed = Parts.Installed(D, car.Id);
        var slots = new List<(string, string, string, bool, bool)>();
        for (int s = 0; s < Parts.Slots; s++)
            if (Parts.Fits(car.Id, s)) slots.Add((Parts.SlotNames[s] + (installed[s] > 0 ? " •" : ""), "pslot", s.ToString(), s == _slot, false));
        ChipRows(f, x, w, slots);
        bool trying = _pvCar == car.Id && _pvSlot == _slot;
        var styles = new List<(string, string, string, bool, bool)>();
        for (int st = 0; st < Parts.Styles(_slot); st++)
            styles.Add((Parts.StyleNames[_slot][st], "pstyle", st.ToString(), trying ? st == _pvStyle && Parts.Owns(D, car.Id, _slot, st) : st == installed[_slot],
                trying && st == _pvStyle && !Parts.Owns(D, car.Id, _slot, st)));
        ChipRows(f, x, w, styles);
        if (trying && !Parts.Owns(D, car.Id, _slot, _pvStyle))
        {
            int price = Parts.Price(car, _slot, _pvStyle);
            FlowButton(f, x, w, "Buy · " + Cash(price), "pbuy", null, Pane.Go, 26, D.Credits >= price);
            if (D.Credits < price) FlowPara(f, x, w, $"Earn {Cash(price - D.Credits)} more to buy this part.");
        }
        if (installed.Any(s => s > 0) || trying)
        {
            int color = Parts.Color(D, car.Id);
            ChipRows(f, x, w, [.. Parts.Colors.Select((c, i) => (c.Name, "pcol", i.ToString(), i == color, false))]);
        }
    }

    private void PartAction(string a, string? v)
    {
        var car = _selected; if (car == null) return;
        switch (a)
        {
            case "pslot": _slot = int.Parse(v!); ClearPreview(); KeepScrollShow(_screen); break;
            case "pstyle":
            {
                int style = int.Parse(v!);
                if (Parts.Owns(D, car.Id, _slot, style))
                {
                    if (Street.InstallPart(D, car, _slot, style)) _app.Save.Store();
                    ClearPreview();
                }
                else { _pvCar = car.Id; _pvSlot = _slot; _pvStyle = style; }
                KeepScrollShow(_screen);
                break;
            }
            case "pbuy":
                if (_pvCar == car.Id && Street.BuyPart(D, car, _pvSlot, _pvStyle))
                {
                    _app.Save.Store(); _app.Audio.Buy(); Toast("Part fitted");
                    ClearPreview();
                }
                KeepScrollShow(_screen);
                break;
            case "pcol":
                if (Street.SetPartColor(D, car, int.Parse(v!))) _app.Save.Store();
                KeepScrollShow(_screen);
                break;
        }
    }
}
