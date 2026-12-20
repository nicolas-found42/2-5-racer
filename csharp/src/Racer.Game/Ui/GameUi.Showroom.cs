using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private SKBitmap? RenderCar(CarSpec car, int paint, double ang, int w, int h, SKBitmap? into, CarLook? look = null)
        => CarPreview.Render(_app.Meshes, car, paint, ang, w, h, into, look);

    private string CategoryLabel(string cat) => Categories.FirstOrDefault(c => c.Cat == cat).Label ?? "Street";

    private void DrawShowroom(bool dealer)
    {
        var p = _p;
        float w = p.W, h = p.H;
        var cars = dealer ? DealerCars() : Owned();
        if (cars.Count > 0 && (_selected == null || !cars.Contains(_selected))) _selected = cars[0];
        var car = cars.Count == 0 ? null : _selected;
        _scrollMax = 0;
        Workshop(p, h * .56f);
        ShopBar(dealer ? "Dealer" : "Garage", "leave");
        if (dealer) DrawFilters();
        float y = dealer ? 122 : 77, footer = h - Math.Clamp(h * .138f, 72, 106);
        if (car == null)
        {
            Slab(SKRect.Create(w / 2 - 201, h / 2 - 71, 402, 134), Tar);
            SpeedText("No cars found", w / 2, h / 2 - 63, 56, 38, Paper, Align.Center);
            PitButton(SKRect.Create(w / 2 - 114, h / 2 + 3, 228, 48), "Clear search", "dclear", primary: true);
            return;
        }
        int paint = D.Paint.GetValueOrDefault(car.Id);
        int index = cars.IndexOf(car);
        bool owned = D.Owned.GetValueOrDefault(car.Id) != 0;
        float edge = Math.Clamp(w * .042f, 25, 90);
        float size = Math.Clamp(h * .089f, 40, 82);
        string name = car.Name.ToUpperInvariant();
        size = Math.Min(size, (w * .81f - 50) * size / Math.Max(1, Text.Measure(name, Face.Disp900, size, .25f)));
        float labelW = Math.Max(190, Math.Min(w * .55f, 310));
        Slab(SKRect.Create(edge - 5, y, labelW, 26), Flare, 8);
        string type = dealer ? "Showroom" : D.Car == car.Id ? "Active car" : "Owned";
        p.LabelMid($"{index + 1:00}  /  {cars.Count:00}     {type.ToUpperInvariant()}", edge + 12, y, 26, Face.Pix, 13, Paper, .4f);
        float titleY = y + 27;
        SpeedText(name, edge + 3, titleY + 4, size, size, Tar);
        SpeedText(name, edge, titleY, size, size, Paper);
        string specs = $"{Speed(car.TopSpeed)} {(Set.Mph != 0 ? "mph" : "km/h")}    /    {car.Drive}    /    {CategoryLabel(car.Category)}";
        float band = titleY + size + 7;
        Slab(SKRect.Create(edge - 6, band, Text.Measure(specs.ToUpperInvariant(), Face.Body700, 16) + 54, 29), Tar.A(.86), 8);
        p.LabelMid(specs.ToUpperInvariant(), edge + 8, band, 29, Face.Body700, 16, Ice, .4f);
        float upper = Math.Max(titleY + size + 6, h * .26f);
        float lower = footer - 22;
        DrawShopCar(car, null, upper, lower, dealer);
        if (cars.Count > 1)
        {
            float center = (upper + lower) / 2;
            PitButton(SKRect.Create(12, center - 33, 63, 66), "‹", "prev", size: 38);
            PitButton(SKRect.Create(w - 75, center - 33, 63, 66), "›", "next", size: 38);
        }
        p.Box(new SKRect(0, footer, w, h), Tar);
        p.Box(new SKRect(0, footer, w, footer + 2), Violet.A(.5));
        float bh = Math.Min(58, h - footer - 22), by = footer + (h - footer - bh) / 2;
        if (dealer)
        {
            double price = Street.Price(car);
            string status = owned ? "In garage" : D.Credits < price ? $"Need {Cash(price - D.Credits)} more" : "Available";
            SpeedText(status, edge, by, bh, 25, owned ? Ice : Paper);
            if (owned) PitButton(SKRect.Create(w * .61f, by, w * .39f - edge, bh), "GPS to garage", "home", primary: true);
            else PitButton(SKRect.Create(w * .61f, by, w * .39f - edge, bh), "Buy   " + Cash(price), "buy", primary: true, enabled: D.Credits >= price);
        }
        else if (_selling)
        {
            SpeedText("Sell for " + Cash(Street.Resale(D, car)) + "?", edge, by, bh, 26, Paper);
            PitButton(SKRect.Create(w * .44f, by, w * .25f, bh), "Confirm sale", "sell");
            PitButton(SKRect.Create(w * .70f, by, w * .30f - edge, bh), "Keep car", "cancel", primary: true);
        }
        else
        {
            float sw = Math.Min(w * .051f, 59);
            string paintName = Mods.Installed(D, car.Id, Mods.Get("paint")) > 0 ? "Custom" : car.Paints[Math.Clamp(paint, 0, car.Paints.Count - 1)].Name;
            p.LabelMid("PAINT  /  " + paintName.ToUpperInvariant(), edge, by - 6, 20, Face.Pix, 12, Alloy);
            for (int i = 0; i < car.Paints.Count; i++)
            {
                var rect = SKRect.Create(edge + i * sw, by + 17, sw - 2, bh - 12);
                bool selected = i == paint && paintName != "Custom";
                Slab(rect, selected ? Paper : Alloy.A(.35), 8);
                var inside = rect; inside.Inflate(selected ? -3 : -1, selected ? -3 : -1);
                Slab(inside, Pixels.Color(car.Paints[i].Body), 7);
                Slab(SKRect.Create(inside.Left + 6, inside.Top, inside.Width - 6, inside.Height * .28f), Paper.A(.19), 2);
                p.AddHit(rect, "paint", i.ToString());
                if (p.FocusVisible && p.FocusKey == "paint|" + i) p.FocusRing(rect);
            }
            float start = w * .35f, step = (w - start - edge) / 3;
            PitButton(SKRect.Create(start, by, step - 5, bh), cars.Count > 1 ? "Sell " + Cash(Street.Resale(D, car)) : "Keep one car", "askSell", size: 20, enabled: cars.Count > 1);
            PitButton(SKRect.Create(start + step, by, step - 5, bh), D.Car == car.Id ? "Drive out" : "Switch & drive", "switch", size: 22);
            PitButton(SKRect.Create(start + 2 * step, by, step, bh), "Customize  ›", "custom", primary: true, size: 25, enabled: CanCustomize(car));
        }
    }

    private void DrawFilters()
    {
        var p = _p;
        float w = p.W, sw = Math.Max(170, w * .26f);
        p.Box(SKRect.Create(0, 58, w, 52), Tar.A(.93));
        var input = SKRect.Create(13, 64, sw - 22, 39);
        Slab(input, _searchFocus ? Paper : Pit);
        string hint = _dealerQuery.Length == 0 ? $"Search {Cars.Count:N0} vehicles" : _dealerQuery;
        if (_searchFocus && (int)(_clock * 2) % 2 == 0) hint += "|";
        p.LabelMid(Text.Fit(hint, Face.Body600, 16, input.Width - 33), input.Left + 16, input.Top, input.Height, Face.Body600, 16, _searchFocus ? Tar : Paper);
        p.AddHit(input, "search");
        if (p.FocusVisible && p.FocusKey == "search|") p.FocusRing(input);
        float step = (w - sw - 12) / Categories.Length;
        for (int i = 0; i < Categories.Length; i++)
        {
            var (cat, label) = Categories[i];
            PitButton(SKRect.Create(sw + i * step, 64, step - 2, 39), label, "dcat", cat, _dealerCat == cat, w < 900 ? 16 : 20);
        }
    }
}
