using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Ui;

/// <summary>The garage, where your cars are, and the dealer, where the rest are. Both show the car on the right and the choice on the left.</summary>
public sealed partial class GameUi
{
    private string CategoryLabel(string cat) => Categories.FirstOrDefault(c => c.Cat == cat).Label ?? "Street";
    private string SpeedUnit => Set.Mph != 0 ? "mph" : "km/h";

    /// <summary>How the car compares with every other in the game. With `other`, a tick on each bar marks that car.</summary>
    private float Bars(CarSpec car, CarSpec? other, float x, float y, float width)
    {
        var p = _p;
        Dynamics Setup(CarSpec c) => _screen != "freeroam" && D.Owned.GetValueOrDefault(c.Id) != 0 && Workshop.Supported(c.Id) ? D.Shop.Read(c.Id).Profile() : Dynamics.Standard;
        var a = Setup(car); var b = other == null ? a : Setup(other);
        (string, Func<CarSpec, Dynamics, double>, double, double)[] rows =
        [
            ("Top speed", (c, s) => ForzaPhysics.TopSpeedUnits(c, s) / ForzaPhysics.MphToUnitsPerSec, 110, 255),
            ("Power", (c, s) => ForzaPhysics.For(c).EffectivePeakKw(s) * 1.341022, 90, 850),
            ("Grip", (c, s) => ForzaPhysics.For(c).SimLat60G * s.Grip, .72, 1.35),
            ("Steering", (c, _) => ForzaPhysics.For(c).SteerFiltDeg, 12, 35),
        ];
        const float name = 92; float value = 84, track = width - name - value;
        foreach (var (label, get, lo, hi) in rows)
        {
            float At(CarSpec c, Dynamics s) => (float)(.12 + .88 * Math.Clamp((get(c, s) - lo) / (hi - lo), 0, 1)) * track;
            float cy = y + 14;
            p.Mid(label, x, cy, Face.Body500, Unit.Body, Col.Dim);
            p.Box(SKRect.Create(x + name, cy - 4, track, 8), Col.Line);
            p.Box(SKRect.Create(x + name, cy - 4, At(car, a), 8), Col.Paint);
            if (other != null)
            {
                float tick = x + name + At(other, b);
                p.Box(SKRect.Create(tick - 3, cy - 10, 6, 20), Col.Rail); p.Box(SKRect.Create(tick - 1.5f, cy - 9, 3, 18), Col.Good);
            }
            string figure = label switch
            {
                "Top speed" => $"{Speed(ForzaPhysics.TopSpeedUnits(car, a))} {SpeedUnit}",
                "Power" => $"{get(car, a):0} hp",
                "Grip" => $"{get(car, a):0.00} g",
                _ => $"{get(car, a):0}\u00b0",
            };
            p.Mid(figure, x + width, cy, Face.Body600, Unit.Body, Col.Paint, Align.Right);
            y += 30;
        }
        return y;
    }

    // ----- garage -----
    private void NextCar(int by)
    {
        var list = Owned();
        if (list.Count == 0 || _selected == null) return;
        _selected = list[Wrap(list.IndexOf(_selected) + by, list.Count)];
    }

    private void StepPaint(int by)
    {
        var car = _selected!;
        bool custom = Mods.Installed(D, car.Id, Mods.Get("paint")) > 0;
        int next = custom ? 0 : Wrap(D.Paint.GetValueOrDefault(car.Id) + by, 5 + Street.SeriesWins(D));
        Street.InstallMod(D, car, Mods.Get("paint"), 0);
        D.Paint[car.Id] = next;
        _app.Save.Store();
    }

    private void AskSell()
    {
        var car = _selected!;
        double price = Street.Resale(D, car);
        Confirm(new Ask("Sell this car?", $"Your {car.Name} and every part fitted to it will be sold.", () => [("You get", Cash(price)), ("Cash after", Cash(D.Credits + price))], "Sell", () =>
        {
            if (!Street.Sell(D, car)) return;
            _app.Save.Store(); Enter(Street.Shops[0]); Toast("Car sold");
        }, true));
    }

    private void DrawGarage()
    {
        var p = _p;
        var cars = Owned();
        if (_selected == null || !cars.Contains(_selected)) _selected = Catalog.ById[D.Car];
        var car = _selected;
        Studio();
        DrawShopCar(car, null, Stage);
        bool active = D.Car == car.Id;
        float y = Panel(car.Name, $"Garage, car {cars.IndexOf(car) + 1} of {cars.Count}", dimWorld: false);
        Money();
        p.Mid($"{CategoryLabel(car.Category)}, {Drive(car)}", Unit.Edge, y + 4, Face.Body600, Unit.Body, Col.Dim);
        y = Bars(car, null, Unit.Edge, y + 26, Unit.Panel - 2 * Unit.Edge) + 18;

        bool parts = CanCustomize(car);
        p.Row(RowAt(y, h: 48), "Customize", "custom", null, parts ? null : "No parts for this car", parts); y += 52;
        bool custom = Mods.Installed(D, car.Id, Mods.Get("paint")) > 0;
        int paint = Math.Clamp(D.Paint.GetValueOrDefault(car.Id), 0, car.Paints.Count - 1);
        var row = RowAt(y, h: 48); y += 52;
        bool on = p.Focused("paint", "1");
        p.Row(row, paint >= 5 ? "Series paint" : "Factory paint", "paint", "1", step: StepPaint);
        Stepper(row, custom ? "Custom" : car.Paints[paint].Name, on, "paint", custom ? null : Pixels.Color(car.Paints[paint].Body));
        p.Row(RowAt(y, h: 48), active ? "Drive" : "Drive this car", "switch", null, active ? "Your current car" : null); y += 52;
        p.Row(RowAt(y, h: 48), "Sell", "askSell", null, cars.Count > 1 ? Cash(Street.Resale(D, car)) : "Your only car", cars.Count > 1);
        p.DefaultFocus("custom", "switch");
        if (cars.Count > 1) Foot(Hint(Cue.Select, "Select", "focus"), Hint(Cue.Back, "Leave", "leave"), Hint(Cue.Prev, "Previous car", "prev"), Hint(Cue.Next, "Next car", "next"));
        else Foot(Hint(Cue.Select, "Select", "focus"), Hint(Cue.Back, "Leave", "leave"));
    }

    private static string Drive(CarSpec car) => ForzaPhysics.For(car).Drive switch
    {
        ForzaDrive.Rwd => "rear-wheel drive",
        ForzaDrive.Fwd => "front-wheel drive",
        ForzaDrive.Awd => "all-wheel drive",
        _ => "rear-wheel drive",
    };

    /// <summary>A value between two arrows at the right end of a row. Clicking an arrow is the same as pressing left or right.</summary>
    private void Stepper(SKRect r, string value, bool on, string action, SKColor? swatch = null, string? back = null)
    {
        var p = _p;
        var ink = on ? Col.OnLane : Col.Paint;
        float right = r.Right - Unit.Pad;
        if (on)
        {
            p.Icon(Glyph.Next, right - 6, r.MidY, 18, ink);
            p.AddHit(new SKRect(right - 22, r.Top, r.Right, r.Bottom), action, "1");
            right -= 24;
        }
        value = Text.Fit(value, Face.Body600, Unit.Body, r.Width * .5f);
        p.Mid(value, right, r.MidY, Face.Body600, Unit.Body, on ? Col.OnLane : Col.Dim, Align.Right);
        right -= Text.Measure(value, Face.Body600, Unit.Body) + 10;
        if (swatch is { } s)
        {
            p.Box(SKRect.Create(right - 20, r.MidY - 10, 20, 20), on ? Col.OnLane : Col.Faint);
            p.Box(SKRect.Create(right - 18.5f, r.MidY - 8.5f, 17, 17), s);
            right -= 28;
        }
        if (!on) return;
        p.Icon(Glyph.Back, right - 8, r.MidY, 18, ink);
        p.AddHit(new SKRect(right - 22, r.Top, right + 4, r.Bottom), back ?? action, "-1");
    }

    // ----- dealer & free roam catalog helpers -----
    private static readonly (string Id, string Label)[] Sorts = [("price", "Price, low first"), ("high", "Price, high first"), ("fast", "Fastest"), ("name", "Name")];
    private static readonly (string Id, string Label)[] FrSorts = [("name", "Name"), ("fast", "Fastest"), ("power", "Power"), ("grip", "Grip")];
    private int _sort, _frSort;
    private (bool StockOnly, int CareerSig, string Cat, string Query, string SortId)? _dealerKey;
    private List<CarSpec> _dealerList = [];

    private (string Id, string Label) ActiveSort => _screen == "freeroam" ? FrSorts[_frSort] : Sorts[_sort];

    private int CareerSortSignature()
    {
        var h = new HashCode();
        h.Add(D.Owned.Count);
        h.Add(D.Shop.Labor);
        foreach (var (id, sheet) in D.Shop.Cars)
        {
            if (D.Owned.GetValueOrDefault(id) == 0 || !Workshop.Supported(id)) continue;
            h.Add(id, StringComparer.Ordinal);
            h.Add(sheet.Profile());
        }
        return h.ToHashCode();
    }

    internal List<CarSpec> DealerCars()
    {
        bool stockOnly = _screen == "freeroam";
        int careerSig = stockOnly ? 0 : CareerSortSignature();
        string q = _dealerQuery.Trim();
        string sortId = ActiveSort.Id;
        var key = (stockOnly, careerSig, _dealerCat, q, sortId);
        if (_dealerKey == key) return _dealerList;
        _dealerList = RebuildDealerCars(stockOnly, q, sortId);
        _dealerKey = key;
        return _dealerList;
    }

    private List<CarSpec> RebuildDealerCars(bool stockOnly, string q, string sortId)
    {
        var found = Cars.Where(c => (_dealerCat == "" || c.Category == _dealerCat) && CraftSearch.Matches(c, q));
        Dynamics SortSetup(CarSpec c) => !stockOnly && D.Owned.GetValueOrDefault(c.Id) != 0 && Workshop.Supported(c.Id) ? D.Shop.Read(c.Id).Profile() : Dynamics.Standard;
        return [.. (sortId switch
        {
            "high" => found.OrderByDescending(Street.Price),
            "fast" => found.OrderByDescending(c => ForzaPhysics.TopSpeedUnits(c, SortSetup(c))),
            "power" => found.OrderByDescending(c => ForzaPhysics.For(c).EffectivePeakKw(SortSetup(c))),
            "grip" => found.OrderByDescending(c => ForzaPhysics.For(c).SimLat60G * SortSetup(c).Grip),
            "name" => found.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase),
            _ => found.OrderBy(Street.Price),
        }).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)];
    }

    private CarSpec FirstForSale() => DealerCars().FirstOrDefault(c => D.Owned.GetValueOrDefault(c.Id) == 0) ?? Cars[0];

    private void DealerAction(string a, string? v)
    {
        switch (a)
        {
            case "dcat": _dealerCat = v ?? ""; break;
            case "dtab": _dealerCat = Categories[Wrap(Array.FindIndex(Categories, c => c.Cat == _dealerCat) + int.Parse(v!), Categories.Length)].Cat; break;
            case "dsort":
                if (_screen == "freeroam") _frSort = (_frSort + 1) % FrSorts.Length;
                else _sort = (_sort + 1) % Sorts.Length;
                _selected = DealerCars().FirstOrDefault();
                return;
            case "dclear": _dealerCat = ""; _dealerQuery = ""; _selected = _screen == "freeroam" ? DealerCars().FirstOrDefault() : FirstForSale(); return;
        }
        var list = DealerCars();
        if (list.Count == 0) return;
        int at = Math.Max(0, _selected == null ? 0 : list.IndexOf(_selected));
        if (a == "drow")
        {
            if (int.Parse(v!) == at) { if (_screen == "freeroam") Act("fr-drive", null); else AskBuy(); }
            else _selected = list[int.Parse(v!)];
        }
        else if (a == "dskip") { int by = int.Parse(v!); _selected = list[Math.Abs(by) == 1 ? Wrap(at + by, list.Count) : Math.Clamp(at + by, 0, list.Count - 1)]; }
        else if (_selected == null || !list.Contains(_selected)) _selected = list[0];
    }

    private void AskBuy()
    {
        if (_selected is not { } car || D.Owned.GetValueOrDefault(car.Id) != 0) return;
        double price = Street.Price(car);
        if (D.Credits < price) { Toast($"You need {Cash(price - D.Credits)} more"); return; }
        Confirm(new Ask("Buy this car?", car.Name, () => [("Price", Cash(price)), ("Cash after", Cash(D.Credits - price))], "Buy", () =>
        {
            if (!Street.Buy(D, car)) return;
            _app.Save.Store(); _app.Audio.Buy(); Toast("Delivered to your garage");
        }));
    }

    private void DrawDealer()
    {
        var p = _p;
        var cars = DealerCars();
        if (cars.Count > 0 && (_selected == null || !cars.Contains(_selected))) _selected = cars[0];
        var car = cars.Count == 0 ? null : _selected;
        Studio();
        if (car != null) DrawShopCar(car, null, Stage, true);
        float y = Panel("Dealer", null, dimWorld: false) - 10, cash = Money();

        // search, categories, order
        const float left = Unit.Edge - Unit.Pad, right = Unit.Panel - Unit.Edge + Unit.Pad;
        var input = new SKRect(left, y, right, y + 42);
        p.Box(input, _searchFocus ? Col.Paint : Col.Raised);
        var ink = _searchFocus ? Col.OnLane : Col.Paint;
        p.Icon(Glyph.Search, input.Left + 22, input.MidY, 18, _searchFocus ? ink : Col.Dim);
        bool empty = _dealerQuery.Length == 0;
        string typed = empty && !_searchFocus ? $"Search {Cars.Count:N0} cars" : _dealerQuery;
        while (Text.Measure(typed, Face.Body600, Unit.Body) > input.Width - 100) typed = typed[(char.IsHighSurrogate(typed[0]) ? 2 : 1)..];
        p.Mid(typed, input.Left + 42, input.MidY, Face.Body600, Unit.Body, empty && !_searchFocus ? Col.Dim : ink);
        if (_searchFocus && (int)(_clock * 2) % 2 == 0) p.Box(SKRect.Create(input.Left + 44 + Text.Measure(typed, Face.Body600, Unit.Body), input.MidY - 11, 2, 22), ink);
        p.AddHit(input, "search");
        if (!_searchFocus) p.Cues.Add((Cue.Find, "search", null));
        if (!p.PadPrompts && !_searchFocus && empty) Glyphs.Caps(p.C, Cue.Find.Key, false, input.Right - 36, input.MidY, Col.Dim);
        else if (!empty && car != null) p.Button(new SKRect(input.Right - 66, input.Top + 5, input.Right - 5, input.Bottom - 5), "Clear", "dclear", nav: false);
        y += 50;
        Tabs(y, Categories, _dealerCat, "dcat", "dtab");
        y += 52;
        var area = new SKRect(left, y, right, Bottom - 10);
        if (car == null)
        {
            p.Mid("No cars match", Unit.Edge, y + 26, Face.Body700, Unit.Lead, Col.Paint);
            p.Button(SKRect.Create(Unit.Edge, y + 52, 180, 46), "Clear search", "dclear");
            p.DefaultFocus("dclear");
            Foot(Hint(Cue.Select, "Clear search", "dclear"), Hint(Cue.Back, "Leave", "leave"));
            return;
        }
        int at = cars.IndexOf(car);
        List(area, "dealer", cars.Count, at, 40, (i, r) =>
        {
            var c = cars[i];
            bool owned = D.Owned.GetValueOrDefault(c.Id) != 0, afford = D.Credits >= Street.Price(c);
            r.Bottom -= 2;
            var (main, soft) = p.RowFill(r, i == at, p.Hovered("drow", i.ToString()));
            p.Mid(owned ? "Owned" : Cash(Street.Price(c)), r.Right - Unit.Pad, r.MidY, Face.Body600, Unit.Body, i == at ? main : owned ? Col.Good : afford ? main : Col.Faint, Align.Right);
            p.Mid(c.Name, r.Left + Unit.Pad, r.MidY, Face.Body600, Unit.Body, i == at || afford || owned ? main : Col.Dim, Align.Left, r.Width - 112);
            p.AddHit(r, "drow", i.ToString());
        });

        // the car: its name, how it compares, and the one button
        var mine = Catalog.ById[D.Car];
        bool own = D.Owned.GetValueOrDefault(car.Id) != 0;
        double price = Street.Price(car);
        var stage = Stage;
        float x = stage.Left + Unit.Edge;
        Heading(car.Name, x, 74, stage.Width - 2 * Unit.Edge - cash - 24);
        p.Label($"{CategoryLabel(car.Category)}, {Drive(car)}", x, 102, Face.Body600, Unit.Body, Col.Dim);
        float button = own ? Primary("Route to garage", "home") : D.Credits < price ? Primary($"Need {Cash(price - D.Credits)} more", "buy", false) : Primary("Buy " + Cash(price), "buy");
        var plate = new SKRect(stage.Left + 24, Bottom - 24 - (car == mine ? 138 : 164), stage.Left + 24 + Math.Min(390, stage.Width - button - Unit.Edge - 24 - 16), Bottom - 24);
        p.Box(plate, Col.Rail.A(.92));
        float under = Bars(car, car == mine ? null : mine, plate.Left + 16, plate.Top + 10, plate.Width - 32);
        if (car != mine)
        {
            p.Box(SKRect.Create(plate.Left + 16, under + 5, 3, 18), Col.Good);
            p.Mid("Your " + mine.Name, plate.Left + 28, under + 14, Face.Body500, Unit.Body, Col.Dim, Align.Left, plate.Width - 44);
        }
        Foot(Hint(Cue.Back, "Leave", "leave"), Hint(Cue.Turn, "Skip 10", ""), Hint(Cue.Alt, "Sort: " + Sorts[_sort].Label, "dsort"));
    }

    // ----- free roam car picker (pure stock test drive, all 1,262 cars, no mods or races) -----
    private void DrawFreeRoam()
    {
        var p = _p;
        var cars = DealerCars();
        if (cars.Count > 0 && (_selected == null || !cars.Contains(_selected))) _selected = cars[0];
        var car = cars.Count == 0 ? null : _selected;
        Studio();
        if (car != null) DrawShopCar(car, null, Stage, true);
        float y = Panel("Free roam", "Pick any stock car · no mods or races", dimWorld: false) - 4;

        const float left = Unit.Edge - Unit.Pad, right = Unit.Panel - Unit.Edge + Unit.Pad;
        var input = new SKRect(left, y, right, y + 42);
        p.Box(input, _searchFocus ? Col.Paint : Col.Raised);
        var ink = _searchFocus ? Col.OnLane : Col.Paint;
        p.Icon(Glyph.Search, input.Left + 22, input.MidY, 18, _searchFocus ? ink : Col.Dim);
        bool empty = _dealerQuery.Length == 0;
        string typed = empty && !_searchFocus ? $"Search {Cars.Count:N0} cars" : _dealerQuery;
        while (Text.Measure(typed, Face.Body600, Unit.Body) > input.Width - 100) typed = typed[(char.IsHighSurrogate(typed[0]) ? 2 : 1)..];
        p.Mid(typed, input.Left + 42, input.MidY, Face.Body600, Unit.Body, empty && !_searchFocus ? Col.Dim : ink);
        if (_searchFocus && (int)(_clock * 2) % 2 == 0) p.Box(SKRect.Create(input.Left + 44 + Text.Measure(typed, Face.Body600, Unit.Body), input.MidY - 11, 2, 22), ink);
        p.AddHit(input, "search");
        if (!_searchFocus) p.Cues.Add((Cue.Find, "search", null));
        if (!p.PadPrompts && !_searchFocus && empty) Glyphs.Caps(p.C, Cue.Find.Key, false, input.Right - 36, input.MidY, Col.Dim);
        else if (!empty && car != null) p.Button(new SKRect(input.Right - 66, input.Top + 5, input.Right - 5, input.Bottom - 5), "Clear", "dclear", nav: false);
        y += 50;
        Tabs(y, Categories, _dealerCat, "dcat", "dtab");
        y += 52;
        var area = new SKRect(left, y, right, Bottom - 10);
        if (car == null)
        {
            p.Mid("No cars match", Unit.Edge, y + 26, Face.Body700, Unit.Lead, Col.Paint);
            p.Button(SKRect.Create(Unit.Edge, y + 52, 180, 46), "Clear search", "dclear");
            p.DefaultFocus("dclear");
            Foot(Hint(Cue.Select, "Clear search", "dclear"), Hint(Cue.Back, "Back", "fr-back"));
            return;
        }
        int at = cars.IndexOf(car);
        List(area, "freeroam", cars.Count, at, 40, (i, r) =>
        {
            var c = cars[i];
            r.Bottom -= 2;
            var (main, soft) = p.RowFill(r, i == at, p.Hovered("drow", i.ToString()));
            p.Mid(CategoryLabel(c.Category), r.Right - Unit.Pad, r.MidY, Face.Body600, Unit.Small + 1, i == at ? main : soft, Align.Right);
            p.Mid(c.Name, r.Left + Unit.Pad, r.MidY, Face.Body600, Unit.Body, main, Align.Left, r.Width - 96);
            p.AddHit(r, "drow", i.ToString());
        });

        var stage = Stage;
        float x = stage.Left + Unit.Edge;
        Heading(car.Name, x, 74, stage.Width - 2 * Unit.Edge);
        var fm = ForzaPhysics.For(car);
        p.Label($"{CategoryLabel(car.Category)}, {Drive(car)} · {fm.MassKg:0} kg · Stock", x, 102, Face.Body600, Unit.Body, Col.Dim);
        float button = Primary("Drive", "fr-drive");
        var current = Run is { FreeRoam: true } fr && fr.Car.Spec != car ? fr.Car.Spec : null;
        var plate = new SKRect(stage.Left + 24, Bottom - 24 - (current == null ? 138 : 164), stage.Left + 24 + Math.Min(390, stage.Width - button - Unit.Edge - 24 - 16), Bottom - 24);
        p.Box(plate, Col.Rail.A(.92));
        float under = Bars(car, current, plate.Left + 16, plate.Top + 10, plate.Width - 32);
        if (current != null)
        {
            p.Box(SKRect.Create(plate.Left + 16, under + 5, 3, 18), Col.Good);
            p.Mid("Current: " + current.Name, plate.Left + 28, under + 14, Face.Body500, Unit.Body, Col.Dim, Align.Left, plate.Width - 44);
        }
        Foot(Hint(Cue.Back, "Back", "fr-back"), Hint(Cue.Turn, "Skip 10", ""), Hint(Cue.Alt, "Sort: " + ActiveSort.Label, "dsort"));
    }
}
