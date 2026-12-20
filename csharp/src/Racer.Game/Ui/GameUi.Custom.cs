using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private enum ShopLevel { Department, Category, Option }
    private ShopLevel _level;
    private int _department, _category, _option;
    private double _railKick;
    private bool _confirmPart, _inspect;
    private static readonly SKColor Ice = new(105, 230, 255), Alloy = new(204, 198, 226);
    private static readonly SKColor Glass = new(21, 16, 39, 242);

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
        if (Mods.HardwareConflict(installed.Build, id) is string conflict) return conflict;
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
        _railKick *= Math.Exp(-dt * 22);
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
        float w = p.W, h = p.H, mid = w / 2;
        float foot = h - Math.Clamp(h * .099f, 58, 85), rail = foot - Math.Clamp(h * .146f, 76, 128);
        Workshop(p, rail * .61f);
        ShopBar("Customize", null, car.Name);
        float edge = Math.Max(26, w * .037f), size = Math.Clamp(h * .081f, 36, 72);
        string selected = Name(index).ToUpperInvariant();
        size = Math.Min(size, size * (w * .6f) / Math.Max(1, Text.Measure(selected, Face.Disp900, size, .25f)));
        DrawShopCar(car, _inspect ? null : cat, 99 + size, rail);
        float title = 71;
        string section = cat == null ? "Department" : path.ToUpperInvariant();
        float length = Math.Min(w * .69f, Text.Measure(section, Face.Body700, 16, .65f) + 54);
        Slab(SKRect.Create(edge - 6, title, length, 26), Flare, 7);
        p.LabelMid(Text.Fit(section.ToUpperInvariant(), Face.Body700, 16, length - 36), edge + 10, title, 26, Face.Body700, 16, Paper, .65f);
        SpeedText(selected, edge + 3, title + 31, size, size, Tar);
        SpeedText(selected, edge, title + 27, size, size, Paper);
        float sw = Math.Clamp(Text.Measure(status.ToUpperInvariant(), Face.Body700, 19) + 51, 120, w * .35f);
        Slab(SKRect.Create(w - sw - edge, 76, sw, 40), Tar.A(.93));
        SpeedText(Text.Fit(status.ToUpperInvariant(), Face.Disp900, 24, sw - 24), w - edge - sw / 2, 76, 40, 24, need != null ? Paper : fitted ? Ice : Fuel, Align.Center);

        p.Box(new SKRect(0, rail, w, h), Tar);
        p.Box(new SKRect(0, rail, w, rail + 2), Violet.A(.5));
        float lane = (w - 108) / 5, rh = foot - rail - 17;
        for (int d = -Math.Min(2, (n - 1) / 2); d <= Math.Min(2, n / 2); d++)
        {
            int i = (index + n + d) % n;
            float x = mid + lane * d + (float)(_railKick * lane * .2);
            bool on = d == 0;
            var hit = SKRect.Create(x - lane / 2 + 2, rail + (on ? 0 : 10), lane - 4, rh + (on ? 10 : 0));
            string command = options ? "copt" : "crow";
            var active = p.HoverKey == command + "|" + i;
            Slab(hit, on ? Fuel : active ? new SKColor(73, 54, 105) : Pit, Math.Min(19, lane * .11f));
            int rgb = options ? cat!.Options[i].Rgb : -1;
            if (rgb == -2) rgb = CarKit.BodyRgb(CarModel.Get(car.Id, D.Paint.GetValueOrDefault(car.Id)), installed);
            float radius = Math.Clamp((hit.Height - 29) / 2.4f, 11, 26);
            float badgeY = hit.Top + (hit.Height - 23) * .5f;
            if (cat == null || rgb >= 0) ShopBadge(p.C, x, badgeY, radius, cat == null ? groups[i] : group, rgb, on);
            else if (options && cat.Id is "rims" or "rearrims" or "spoiler")
                PartIcon(p.C, x, badgeY, radius, cat.Id, i, on);
            else
            {
                SpeedText((i + 1).ToString("00"), x, badgeY - radius, radius * 2, radius * 1.95f, on ? Tar : Violet, Align.Center);
                if (options && Mods.Owns(D, car.Id, cat, i))
                    Slab(SKRect.Create(hit.Right - 27, hit.Top + 6, 13, 5), on ? Flare : Ice, 3);
            }
            var face = Face.Body700;
            float fs = w < 960 ? 14 : 17;
            p.LabelMid(Text.Fit(Name(i).ToUpperInvariant(), face, fs, hit.Width - 26), x - 3, hit.Bottom - 27, 24, face, fs, on ? Tar : Paper, 0, Align.Center);
            p.AddHit(hit, command, i.ToString());
        }
        PitButton(SKRect.Create(4, rail + 11, 48, rh), "‹", "cprev", size: 31);
        PitButton(SKRect.Create(w - 52, rail + 11, 48, rh), "›", "cnext", size: 31);
        float by = foot + 7, bh = h - foot - 14;
        if (Racer.Core.Workshop.Supported(car.Id)) PitButton(SKRect.Create(12, by, w * .192f, bh), "B   Workbench", "bench", size: 20);
        p.LabelMid($"{index + 1:00}  /  {n:00}", w * .22f, by, bh, Face.Pix, 14, Alloy);
        string action = need != null ? "Locked" : !options ? "Open" : fitted ? "Installed" : owned ? "Fit" : price > D.Credits ? "Low cash" : "Buy";
        PitButton(SKRect.Create(w * .36f, by, w * .16f, bh), "Esc   Back", "cback", size: 20);
        PitButton(SKRect.Create(w * .525f, by, w * .185f, bh), _inspect ? "Q / E   Orbit" : "V   View", "cview", size: 20);
        PitButton(SKRect.Create(w * .715f, by, w * .285f - 14, bh), "Enter   " + action, "cbuy", null, true, 23,
            need == null && (!options || (!fitted && (owned || price <= D.Credits))));
        if (_confirmPart)
        {
            p.Hits.Clear();
            p.Box(new SKRect(0, 0, w, h), Tar.A(.81));
            DrawCustomConfirm(car, cat!);
        }
    }

    private void DrawCustomConfirm(CarSpec car, ModCategory cat)
    {
        var p = _p;
        int price = Mods.Price(car, cat, _option);
        float w = Math.Min(478, p.W - 48), x = (p.W - w) / 2, y = (p.H - 242) / 2;
        p.Box(SKRect.Create(x, y, w, 242), Tar);
        p.Box(SKRect.Create(x, y, w, 4), Fuel);
        Stripes(x + 23, y + 25, 30);
        SpeedText("Buy part?", x + 70, y + 17, 46, 38, Paper);
        p.LabelMid(Text.Fit(cat.Name + "   /   " + cat.Options[_option].Name, Face.Body700, 21, w - 52), x + 26, y + 71, 31, Face.Body700, 21, Ice);
        p.LabelMid("Owned for this car. Refit free.", x + 26, y + 106, 26, Face.Body600, 17, Paper);
        p.LabelMid("Balance after purchase   " + Cash(D.Credits - price), x + 26, y + 135, 25, Face.Body600, 17, Alloy);
        PitButton(SKRect.Create(x + 20, y + 175, w * .4f - 16, 46), "Cancel", "cno");
        PitButton(SKRect.Create(x + w * .4f + 10, y + 175, w * .6f - 30, 46), "Buy   " + Cash(price), "cyes", primary: true);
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
                _railKick = (i - current + count) % count <= count / 2 ? 1 : -1;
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
