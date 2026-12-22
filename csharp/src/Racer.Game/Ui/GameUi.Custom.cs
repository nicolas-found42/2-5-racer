using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private enum ShopLevel { Department, Category, Option }
    private ShopLevel _level;
    private int _department, _category, _option;
    private bool _inspect;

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
        _inspect = false;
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
        if (_bench || _selected == null || _ask != null || _inspect) return;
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
        var cat = CustomCat(car);
        var installed = Mods.Look(D, car.Id) ?? CarLook.Stock;
        bool options = _level == ShopLevel.Option;
        string group = Mods.GroupNames[(int)groups[_department]];
        Studio();
        DrawShopCar(car, _inspect ? null : cat, Stage);
        float y = Panel(options ? cat!.Name : cat != null ? group : "Customize", options ? group : car.Name, dimWorld: false);
        Money();
        string? need = cat == null ? null : Prerequisite(cat, installed);
        int count = options ? cat!.Options.Length : cat == null ? groups.Count : cats.Count, at = options ? _option : cat == null ? _department : _category;
        float foot = need != null ? 56 : 12;
        List(new SKRect(Unit.Edge - Unit.Pad, y, Unit.Panel - Unit.Edge + Unit.Pad, Bottom - foot), "custom" + _level + _department + "/" + (options ? _category : 0), count, at, 44, (i, r) =>
        {
            r.Bottom -= 2;
            bool on = i == at;
            var (ink, soft) = p.RowFill(r, on, p.Hovered("crow", i.ToString()));
            string name, value; float x = r.Left + Unit.Pad, right = r.Right - Unit.Pad;
            if (options)
            {
                name = cat!.Options[i].Name;
                bool owned = Mods.Owns(D, car.Id, cat, i), fitted = installed[cat] == i;
                int price = Mods.Price(car, cat, i);
                value = fitted ? "Fitted" : owned ? "Owned" : price == 0 ? "Free" : Cash(price);
                if (!on) soft = fitted ? Col.Paint : owned ? Col.Good : price > D.Credits ? Col.Faint : Col.Dim;
                if (fitted) { p.Icon(Glyph.Check, right - 7, r.MidY, 16, ink); right -= 24; }
                int rgb = cat.Options[i].Rgb;
                if (rgb == -2) rgb = CarKit.BodyRgb(CarModel.Get(car.Id, D.Paint.GetValueOrDefault(car.Id)), installed);
                if (rgb >= 0)
                {
                    p.Box(SKRect.Create(x, r.MidY - 11, 22, 22), on ? Col.OnLane : Col.Faint);
                    p.Box(SKRect.Create(x + 1.5f, r.MidY - 9.5f, 19, 19), Pixels.Color(rgb));
                    x += 34;
                }
            }
            else if (cat == null) { name = Mods.GroupNames[(int)groups[i]]; int own = Mods.In(groups[i]).Count(c => Mods.Fits(car.Id, c) && installed[c] > 0); value = own > 0 ? own + " fitted" : ""; }
            else
            {
                name = cats[i].Name; value = cats[i].Options[installed[cats[i]]].Name;
                if (Prerequisite(cats[i], installed) != null) { p.Icon(Glyph.Lock, right - 7, r.MidY, 16, soft); right -= 26; value = ""; if (!on) ink = Col.Dim; }
            }
            value = Text.Fit(value, Face.Body600, Unit.Body, r.Width * .48f);
            p.Mid(value, right, r.MidY, Face.Body600, Unit.Body, soft, Align.Right);
            p.Mid(name, x, r.MidY, Face.Body600, Unit.Lead, ink, Align.Left, right - x - Text.Measure(value, Face.Body600, Unit.Body) - 14);
            p.AddHit(r, "crow", i.ToString());
        });
        if (need != null) p.Mid(need, Unit.Edge, Bottom - 28, Face.Body700, Unit.Lead, Col.Paint);

        var bench = Hint(Cue.Bench, "Workbench", "bench");
        var hints = new List<(Cue, string, string, string?, bool)>();
        if (!options) hints.Add(Hint(Cue.Select, "Open", "cbuy", null, need == null));
        hints.Add(Hint(Cue.Back, "Back", "cback")); hints.Add(Hint(Cue.Turn, "Turn car", ""));
        if (Workshop.Supported(car.Id)) hints.Add(bench);
        Foot([.. hints]);
        if (!options) return;
        int cost = Mods.Price(car, cat!, _option);
        bool have = Mods.Owns(D, car.Id, cat!, _option) || cost == 0;
        if (need != null) Primary(need, "cbuy", false);
        else if (installed[cat!] == _option) Primary("Fitted", "cbuy", false);
        else if (have) Primary("Fit", "cbuy");
        else if (cost > D.Credits) Primary($"Need {Cash(cost - D.Credits)} more", "cbuy", false);
        else Primary("Buy " + Cash(cost), "cbuy");
    }

    /// <summary>Fit the browsed option, or ask to buy it first.</summary>
    private void CustomCommit(CarSpec car, ModCategory cat, int option, bool confirmed)
    {
        var fitted = Mods.Look(D, car.Id) ?? CarLook.Stock;
        if (fitted[cat] == option) return;
        int price = Mods.Price(car, cat, option);
        bool owned = Mods.Owns(D, car.Id, cat, option) || price == 0;
        if (!owned && D.Credits < price) { Toast($"You need {Cash(price - D.Credits)} more"); return; }
        if (!owned && !confirmed)
        {
            Confirm(new Ask("Buy this part?", $"{cat.Options[option].Name}, {cat.Name.ToLowerInvariant()}. It stays yours for this car, and refitting it is free.",
                () => [("Price", Cash(price)), ("Cash after", Cash(D.Credits - price))], "Buy", () => CustomCommit(car, cat, option, true)));
            return;
        }
        bool ok = Mods.Owns(D, car.Id, cat, option) ? Street.InstallMod(D, car, cat, option) : Street.BuyMod(D, car, cat, option);
        if (!ok) { Toast("This part does not fit"); return; }
        _app.Save.Store();
        if (!owned) _app.Audio.Buy();
        Toast(_app.Save.Ok ? "Fitted" : "Progress cannot be saved");
    }

    private void CustomAction(string action, string? value)
    {
        if (_selected is not { } car) return;
        if (action == "custom") { OpenCustom(); return; }
        int count = _level switch
        {
            ShopLevel.Department => CustomGroups(car).Count,
            ShopLevel.Category => CategoriesFor(car).Count,
            _ => CustomCat(car)!.Options.Length,
        };
        int current = _level == ShopLevel.Department ? _department : _level == ShopLevel.Category ? _category : _option;
        void Pick(int i) { if (_level == ShopLevel.Department) _department = i; else if (_level == ShopLevel.Category) _category = i; else _option = i; }
        switch (action)
        {
            case "cback":
                if (_level > ShopLevel.Department) { _level--; _inspect = false; }
                else Show("garage");
                break;
            case "cturn": _inspect = true; _ang += int.Parse(value!) * .26; break;
            case "cnext" or "cprev": Pick(Wrap(current + (action == "cprev" ? -1 : 1), count)); break;
            case "crow":
                // a list of places to go opens on the first click; an option is tried on first
                int row = int.Parse(value!);
                Pick(row);
                if (_level != ShopLevel.Option || row == current) goto case "cbuy";
                break;
            case "cbuy":
                if (_level == ShopLevel.Department) { _level++; _category = 0; }
                else if (CustomCat(car) is { } cat)
                {
                    var installed = Mods.Look(D, car.Id) ?? CarLook.Stock;
                    if (Prerequisite(cat, installed) is { } msg) { Toast(msg); break; }
                    if (_level == ShopLevel.Category) { _level++; _option = installed[cat]; }
                    else CustomCommit(car, cat, _option, false);
                }
                break;
        }
    }
}
