using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private enum ShopLevel { Department, Category, Option }
    private ShopLevel _level;
    private int _department, _category, _option;
    private bool _confirmPart, _inspect;
    private static readonly SKColor Ice = new(105, 230, 255), Alloy = new(191, 204, 211);
    private static readonly SKColor Glass = new(5, 10, 16, 235);

    private static List<ModGroup> CustomGroups(CarSpec car) =>
        [.. Enum.GetValues<ModGroup>().Where(g => Mods.In(g).Any(c => Mods.Fits(car.Id, c)))];
    private static bool CanCustomize(CarSpec car) => CustomGroups(car).Count > 0;
    private List<ModCategory> CategoriesFor(CarSpec car) =>
        [.. Mods.In(CustomGroups(car)[_department]).Where(c => Mods.Fits(car.Id, c))];
    private ModCategory? CustomCat(CarSpec car) => _level == ShopLevel.Department ? null : CategoriesFor(car)[_category];

    private CarLook? ShownLook(CarSpec car)
    {
        var look = Mods.Look(D, car.Id);
        if (_screen == "custom" && _level == ShopLevel.Option && CustomCat(car) is { } cat)
            return (look ?? CarLook.Stock).With(cat, _option);
        return look;
    }

    private static string? Prerequisite(ModCategory cat, CarLook installed)
    {
        string id = cat.Id;
        if (id == "kitcolor" && !Mods.In(ModGroup.Body).Any(c => c.Id != id && installed[c] > 0))
            return "Fit a body part first";
        if (cat.Group == ModGroup.Wheels && id is not ("rims" or "tyres" or "height" or "offset" or "camber" or "width" or "rearrims") && installed["rims"] == 0)
            return "Fit aftermarket rims first";
        if (id == "neonmode" && installed["neon"] == 0) return "Fit underglow first";
        if (id == "vinylcolor" && installed["vinyl"] == 0) return "Fit a vinyl first";
        foreach (string layer in new[] { "vinyl2", "decal", "number" })
            if (id != layer && id.StartsWith(layer, StringComparison.Ordinal) && installed[layer] == 0)
                return $"Fit {Mods.Get(layer).Name.ToLowerInvariant()} first";
        return null;
    }

    private void OpenCustom()
    {
        _bench = false; _quote = null;
        _level = ShopLevel.Department;
        _department = _category = _option = 0;
        _confirmPart = _inspect = false;
        _ang = .55;
        Show("custom");
    }

    public static double FocusAngle(ModFocus f) => f switch
    {
        ModFocus.Front => 1.04,
        ModFocus.Rear => -1.04,
        ModFocus.Side => .08,
        ModFocus.Top => .56,
        ModFocus.Wheel => .16,
        _ => double.NaN,
    };

    private void UpdateCustom(double dt)
    {
        if (_bench && _quote != null && _clock > _quote.Until) { _quote = null; Toast("Quote expired"); }
        if (_bench || _selected == null || _confirmPart || _inspect) return;
        double target = CustomCat(_selected) is { } c ? FocusAngle(c.Focus) : double.NaN;
        if (double.IsNaN(target)) { _ang += dt * .24; return; }
        double diff = Math.IEEERemainder(target - _ang, Math.Tau);
        _ang += Math.Abs(diff) < .005 ? diff : diff * Math.Min(1, dt * 10);
    }

    private void DrawCustom()
    {
        var car = _selected;
        if (car == null || !CanCustomize(car)) { Show("garage"); return; }
        if (_bench) { DrawBench(car); return; }
        var p = _p;
        var groups = CustomGroups(car);
        var cats = CategoriesFor(car);
        var group = groups[_department];
        var cat = CustomCat(car);
        var installed = Mods.Look(D, car.Id) ?? CarLook.Stock;
        bool options = _level == ShopLevel.Option;
        string dept = Mods.GroupNames[(int)group];
        string path = _level == ShopLevel.Department ? "Customize" : options ? dept + "   /   " + cat!.Name : dept;
        int n = options ? cat!.Options.Length : cat == null ? groups.Count : cats.Count;
        int index = options ? _option : cat == null ? _department : _category;
        string Name(int i) => options ? cat!.Options[i].Name : cat == null ? Mods.GroupNames[(int)groups[i]] : cats[i].Name;
        string? need = cat == null ? null : Prerequisite(cat, installed);
        bool fitted = options && installed[cat!] == _option;
        bool owned = options && (Mods.Owns(D, car.Id, cat!, _option) || Mods.Price(car, cat!, _option) == 0);
        int price = options ? Mods.Price(car, cat!, _option) : 0;
        string status = need ?? (options ? fitted ? "Installed" : owned ? "Fit free" : Cash(price)
            : cat == null ? cats.Count + " categories" : "Installed  /  " + cat.Options[installed[cat]].Name);
        float w = p.W, h = p.H, mid = w / 2, top = Math.Clamp(h * .105f, 56, 82), foot = h - Math.Clamp(h * .112f, 60, 94);
        float s = Math.Clamp(h / 740, .76f, 1.3f);
        Workshop(p, top, foot);
        DrawShopCar(car, _inspect ? null : cat, top, foot);
        p.Box(new SKRect(w * .045f, top - 43, w * .955f, top + 16), Glass, 18);
        p.Border(new SKRect(w * .045f, top - 43, w * .955f, top + 16), Alloy, 2, 18);
        p.Box(new SKRect(0, top, w, top + 2), Alloy);
        p.LabelMid(path.ToUpperInvariant(), w * .045f + 20, top - 42, 42, Face.Body700, 21, SKColors.White, 1.7f);
        p.LabelMid($"{index + 1:00}   /   {n:00}", w * .955f - 20, top - 42, 42, Face.Body700, 18, Ice, 1, Align.Right);
        var title = new SKRect(mid - w * .23f, top - 2, mid + w * .23f, top + 38 * s);
        p.Box(title, Glass, 16);
        p.Border(title, Alloy, 1.5f, 16);
        p.LabelMid(Name(index).ToUpperInvariant(), mid, title.Top, title.Height, Face.Body700, 23 * s, Ice, 1.4f, Align.Center);
        using var arc = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = Alloy.A(.66) };
        using var curve = new SKPath();
        curve.MoveTo(w * .08f, top + 97 * s);
        curve.QuadTo(mid, top - 4 * s, w * .92f, top + 97 * s);
        p.C.DrawPath(curve, arc);
        for (int d = -Math.Min(2, (n - 1) / 2); d <= Math.Min(2, n / 2); d++)
        {
            int i = (index + n + d) % n;
            float x = mid + w * (.2f * d - .012f * d * Math.Abs(d)), y = top + (69 + 7 * d * d) * s;
            float r = (d == 0 ? 26 : Math.Abs(d) == 1 ? 19 : 14) * s;
            var hit = new SKRect(x - .054f * w, y - 25, x + .054f * w, y + 25);
            int rgb = options ? cat!.Options[i].Rgb : -1;
            if (rgb == -2) rgb = CarKit.BodyRgb(CarModel.Get(car.Id, D.Paint.GetValueOrDefault(car.Id)), installed);
            ShopBadge(p.C, x, y, r, cat == null ? groups[i] : group, rgb, d == 0);
            if (d != 0)
            {
                string name = Text.Fit(Name(i).ToUpperInvariant(), Face.Body700, 15, hit.Width - 6);
                p.Box(new SKRect(hit.Left, y + r + 3, hit.Right, y + r + 25), Glass.A(.83), 7);
                p.LabelMid(name, x, y + r + 3, 22, Face.Body700, 15, Alloy, 0, Align.Center);
            }
            p.AddHit(hit, options ? "copt" : "crow", i.ToString());
        }
        float cy = top + 87 * s;
        p.ArrowButton(new SKRect(12, cy - 25, 56, cy + 25), true, "cprev");
        p.ArrowButton(new SKRect(w - 56, cy - 25, w - 12, cy + 25), false, "cnext");
        float tagW = Math.Min(w * .255f, 305);
        var tag = SKRect.Create(mid - tagW / 2, top + 99 * s, tagW, 30 * s);
        p.Box(tag, Glass, 9); p.Border(tag, Alloy, 1, 9);
        p.LabelMid(Text.Fit(status.ToUpperInvariant(), Face.Body700, 17 * s, tag.Width - 20), mid, tag.Top, tag.Height, Face.Body700, 17 * s,
            need != null || !owned && price > D.Credits ? Col.Sun : fitted ? Col.Good : SKColors.White, .5f, Align.Center);
        p.Box(new SKRect(w - 232, foot - 39, w, foot), Glass.A(.76), 12);
        p.LabelMid(Cash(D.Credits), w - 30, foot - 40, 40, Face.Body700, 25, SKColors.White, 1.4f, Align.Right);
        p.Box(new SKRect(0, foot, w, foot + 2), Alloy);
        string action = !options ? "Open" : fitted ? "Installed" : owned ? "Fit" : price > D.Credits ? "Low cash" : "Buy";
        float step = Math.Min(155, w * .169f);
        string carName = Text.Fit(car.Name.ToUpperInvariant(), Face.Body700, 21, w - step * 4 - 60);
        p.LabelMid(carName, 24, foot, h - foot, Face.Body700, 21, SKColors.White);
        void Prompt(int slot, string key, string text, string? command)
        {
            float x = w - step * slot - 12;
            var box = SKRect.Create(x, foot + (h - foot - 44) / 2, step - 4, 44);
            p.Box(box, command != null && p.HoverKey == command + "|" ? Col.Ink3 : Glass.A(.8), 8);
            p.LabelMid(key, x + 10, box.Top, 44, Face.Body700, 15, Ice);
            p.LabelMid(text.ToUpperInvariant(), box.Right - 10, box.Top, 44, Face.Body700, 16, Alloy, .5f, Align.Right);
            if (command != null) p.AddHit(box, command);
        }
        if (Racer.Core.Workshop.Supported(car.Id))
        {
            var bench = SKRect.Create(12, foot - 43, 180, 39);
            p.Box(bench, Glass, 8); p.Border(bench, Ice, 1, 8);
            p.LabelMid("B    WORKBENCH", bench.MidX, bench.Top, 39, Face.Body700, 17, Ice, 1, Align.Center);
            p.AddHit(bench, "bench");
        }
        Prompt(4, "← →", "Browse", "cnext");
        Prompt(3, _inspect ? "Q / E" : "V", _inspect ? "Orbit" : "View", "cview");
        Prompt(2, "Enter", action, options && (need != null || fitted || !owned && price > D.Credits) ? null : "cbuy");
        Prompt(1, "Esc", "Back", "cback");
        if (_confirmPart)
        {
            p.Hits.Clear();
            p.Box(new SKRect(0, 0, w, h), SKColors.Black.A(.65));
            DrawCustomConfirm(car, cat!);
        }
    }
    private void DrawCustomConfirm(CarSpec car, ModCategory cat)
    {
        int price = Mods.Price(car, cat, _option);
        Dialog((x, w) =>
        {
            var f = new Flow(10);
            FlowTitle(f, x, "Buy part?");
            FlowPara(f, x, w, $"{cat.Options[_option].Name} ({cat.Name}) for {Cash(price)}. You keep it for this car and can swap back for free.");
            FlowPara(f, x, w, $"Cash after: {Cash(D.Credits - price)}", Col.Sun);
            FlowButton(f, x, w, "Buy · " + Cash(price), "cyes", null, Pane.Go, 26, D.Credits >= price);
            FlowButton(f, x, w, "Cancel", "cno");
            return f;
        });
    }

    /// <summary>Fit the browsed option, or ask to buy it.</summary>
    private void CustomCommit(bool confirmed)
    {
        var car = _selected; if (car == null || CustomCat(car) is not { } cat || _level != ShopLevel.Option) return;
        var fitted = Mods.Look(D, car.Id) ?? CarLook.Stock;
        if (fitted[cat] == _option) return;
        bool owned = Mods.Owns(D, car.Id, cat, _option) || Mods.Price(car, cat, _option) == 0;
        if (!owned && D.Credits < Mods.Price(car, cat, _option)) { Toast("Not enough cash"); return; }
        if (!owned && !confirmed) { _confirmPart = true; return; }
        _confirmPart = false;
        bool ok = Mods.Owns(D, car.Id, cat, _option) ? Street.InstallMod(D, car, cat, _option) : Street.BuyMod(D, car, cat, _option);
        if (!ok) { Toast(D.Credits < Mods.Price(car, cat, _option) ? "Not enough cash" : "Can't fit that"); return; }
        _app.Save.Store();
        if (!owned) _app.Audio.Buy();
        if (!_app.Save.Ok) Toast("Saving unavailable");
    }

    private void CustomAction(string action, string? value)
    {
        if (_selected is not { } car) return;
        if (action == "custom") { OpenCustom(); return; }
        if (_confirmPart && action is not ("cyes" or "cno" or "cback")) return;
        int count = _level switch
        {
            ShopLevel.Department => CustomGroups(car).Count,
            ShopLevel.Category => CategoriesFor(car).Count,
            _ => CustomCat(car)!.Options.Length,
        };
        int current = _level == ShopLevel.Department ? _department : _level == ShopLevel.Category ? _category : _option;
        _p.FocusKey = null;
        switch (action)
        {
            case "cback":
                if (_confirmPart) _confirmPart = false;
                else if (_level > ShopLevel.Department) { _level--; _inspect = false; }
                else Show("garage");
                break;
            case "cview": _inspect = !_inspect; break;
            case "crow":
            case "copt":
            case "cnext":
            case "cprev":
                int i = value != null ? int.Parse(value) : (current + count + (action == "cprev" ? -1 : 1)) % count;
                if (i == current) goto case "cbuy";
                if (_level == ShopLevel.Department) _department = i;
                else if (_level == ShopLevel.Category) _category = i;
                else _option = i;
                break;
            case "cbuy":
                if (_level == ShopLevel.Department) { _level++; _category = 0; }
                else if (CustomCat(car) is { } cat)
                {
                    var installed = Mods.Look(D, car.Id) ?? CarLook.Stock;
                    if (Prerequisite(cat, installed) is { } msg) { Toast(msg); break; }
                    if (_level == ShopLevel.Category) { _level++; _option = installed[cat]; }
                    else CustomCommit(false);
                }
                break;
            case "cyes": if (_confirmPart) CustomCommit(true); break;
            case "cno": _confirmPart = false; break;
        }
        Touch();
    }

    private bool CustomKey(string code)
    {
        if (_selected == null) return false;
        if (_bench) { BenchKey(code); return true; }
        if (code == "KeyB") { OpenBench(); return true; }
        if (_confirmPart)
        {
            if (code is "Escape" or "Backspace") CustomAction("cno", null);
            else if (code is "Enter" or "NumpadEnter" or "Space")
                CustomAction(_p.FocusKey == "cno|" ? "cno" : "cyes", null);
            else if (code is "Tab" or "ArrowDown" or "ArrowRight" or "ArrowUp" or "ArrowLeft")
            {
                _p.FocusVisible = true;
                _p.FocusKey = _p.FocusKey == "cno|" ? "cyes|" : "cno|";
            }
            return true;
        }
        switch (code)
        {
            case "ArrowLeft": case "ArrowUp": CustomAction("cprev", null); break;
            case "ArrowRight": case "ArrowDown": CustomAction("cnext", null); break;
            case "Enter": case "NumpadEnter": case "Space": CustomAction("cbuy", null); break;
            case "Escape": case "Backspace": CustomAction("cback", null); break;
            case "KeyV": CustomAction("cview", null); break;
            case "KeyQ": case "KeyE": _inspect = true; _ang += code == "KeyQ" ? -.26 : .26; break;
            case "Tab": CustomAction("cnext", null); break;
            default: return false;
        }
        _app.Audio.Click();
        return true;
    }
}
