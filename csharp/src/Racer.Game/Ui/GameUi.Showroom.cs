using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    private SKBitmap? _turn;

    private SKBitmap? RenderCar(CarSpec car, int paint, double ang, int w, int h, SKBitmap? into, CarLook? look = null)
        => CarPreview.Render(_app.Meshes, car, paint, ang, w, h, into, look);

    private string CategoryLabel(string cat) => Categories.FirstOrDefault(c => c.Cat == cat).Label ?? "Street";

    private void DrawShowroom(bool dealer)
    {
        var p = _p; var c = p.C;
        Veil(false);
        var cars = dealer ? DealerCars() : Owned();
        if (cars.Count > 0 && (_selected == null || !cars.Contains(_selected))) _selected = cars[0];
        var car = cars.Count > 0 ? _selected : null;
        float bar = 64, cw = Math.Min(980, p.W - Gl - Gr), x0 = (p.W - cw) / 2, y = bar + 6;
        p.BeginScroll(new SKRect(0, bar, p.W, p.H), _scroll);
        float top = y;
        if (dealer) top += DrawFilters(x0, top, cw) + 14;

        if (car == null)
        {
            float dw = Math.Min(p.W * .92f, 420);
            var f = new Flow(10);
            float inner = dw - 38, fx = x0 + (cw - dw) / 2 + 19;
            FlowTitle(f, fx, "No cars found");
            FlowPara(f, fx, inner, $"No cars match “{_dealerQuery}”.");
            FlowButton(f, fx, inner, "Clear search", "dclear", null, Pane.Go);
            float fh = f.Height + 38;
            var box = new SKRect(x0 + (cw - dw) / 2, top, x0 + (cw - dw) / 2 + dw, top + fh);
            p.Panel(box);
            f.Draw(top + 19);
            top += fh;
        }
        else top += DrawGarage(dealer, car, cars, x0, top, cw);

        p.EndScroll();
        _scrollMax = Math.Max(0, top + 20 - p.H);
        _scroll = Math.Min(_scroll, _scrollMax);
        Bar(dealer ? "Dealer" : "Garage", "leave");
    }

    /// <summary>Search box and category chips. Returns the height used.</summary>
    private float DrawFilters(float x0, float top, float cw)
    {
        var p = _p; var c = p.C;
        var chipW = Categories.Select(k => Text.Measure(k.Label.ToUpperInvariant(), Face.Pix, 12) + 24 + 4).ToArray();
        float chipsW = chipW.Sum() + 6 * (chipW.Length - 1);
        bool wrap = cw - chipsW - 10 < 200;
        float inputW = wrap ? cw : cw - chipsW - 10, chipX = wrap ? x0 : x0 + inputW + 10, chipY = wrap ? top + 44 + 10 : top;

        var r = new SKRect(x0, top, x0 + inputW, top + 44);
        p.Box(r, Col.PanelFill, 4);
        p.Border(r, Col.Line, 2);
        string hint = $"Search {Cars.Count} vehicles…";
        float tx = r.Left + 14;
        if (_dealerQuery.Length == 0) p.LabelMid(hint, tx, r.Top, 44, Face.Body600, 16, Col.Mute);
        else p.LabelMid(_dealerQuery, tx, r.Top, 44, Face.Body600, 16, Col.Paper);
        if (_searchFocus)
        {
            p.FocusRing(r);
            if (((long)(_clock * 1.9)) % 2 == 0)
                p.Box(new SKRect(tx + Text.Measure(_dealerQuery, Face.Body600, 16) + 1, r.Top + 12, tx + Text.Measure(_dealerQuery, Face.Body600, 16) + 2.5f, r.Bottom - 12), Col.Paper);
        }
        p.AddHit(r, "search");

        float x = chipX;
        for (int i = 0; i < Categories.Length; i++)
        {
            var (cat, label) = Categories[i];
            var cr = new SKRect(x, chipY, x + chipW[i], chipY + 44);
            bool on = _dealerCat == cat;
            var look = on ? Pane.ChipOn : Pane.Chip;
            p.Box(cr, look.Fill, 4);
            p.Border(cr, look.Border, 2);
            p.LabelMid(label.ToUpperInvariant(), cr.MidX, cr.Top, 44, Face.Pix, 12, look.Ink, 0, Align.Center);
            p.AddHit(cr, "dcat", cat);
            if (p.FocusVisible && p.FocusKey == "dcat|" + cat) p.FocusRing(cr);
            x += chipW[i] + 6;
        }
        return wrap ? 44 + 10 + 44 : 44;
    }

    /// <summary>The turntable and the car's details and actions side by side. Returns the height used.</summary>
    private float DrawGarage(bool dealer, CarSpec car, List<CarSpec> cars, float x0, float top, float cw)
    {
        var p = _p; var c = p.C;
        float colW = (cw - 30) / 2;
        int paint = D.Paint.GetValueOrDefault(car.Id);
        bool owned = D.Owned.GetValueOrDefault(car.Id) != 0;
        double price = Street.Price(car);

        // right column: text and actions, measured first because the row is as tall as its tallest column
        float h3Size = Math.Clamp(p.W * .05f, 27, 48), h3Lh = h3Size * .9f, pixH = Text.LineHeight(Face.Pix, 12);
        var nameLines = Text.Wrap(car.Name.ToUpperInvariant(), Face.Disp900, h3Size, colW);
        string stats = $"{Speed(car.TopSpeed)} {(Set.Mph != 0 ? "mph" : "km/h")} · {car.Drive.ToUpperInvariant()} · {CategoryLabel(car.Category)} · {car.Paints[Math.Min(paint, car.Paints.Count - 1)].Name}";
        var statLines = Text.Wrap(stats, Face.Body500, 16, colW);
        float lh16 = Text.LineHeight(Face.Body500, 16);
        var info = new Flow(0);
        string caption = $"{cars.IndexOf(car) + 1} / {cars.Count} · {(dealer ? "Showroom" : D.Car == car.Id ? "Active car" : "Owned")}";
        info.Add(pixH, y => p.Label(caption.ToUpperInvariant(), x0 + colW + 30, Text.Baseline(Face.Pix, 12, y, pixH), Face.Pix, 12, Col.Sun, .72f));
        info.Add(10 + h3Lh * nameLines.Count, y =>
        {
            for (int i = 0; i < nameLines.Count; i++)
                p.Label(nameLines[i], x0 + colW + 30, Text.Baseline(Face.Disp900, h3Size, y + 10 + i * h3Lh, h3Lh), Face.Disp900, h3Size, Col.Paper);
        });
        info.Add(6 + lh16 * statLines.Count + 12, y =>
        {
            for (int i = 0; i < statLines.Count; i++)
                p.Label(statLines[i], x0 + colW + 30, Text.Baseline(Face.Body500, 16, y + 6 + i * lh16, lh16), Face.Body500, 16, Col.Mute);
        });
        float ax = x0 + colW + 30;
        var actions = new Flow(10);
        void Note(string text)
        {
            var lines = Text.Wrap(text, Face.Body500, 16, colW);
            actions.Add(6 + lines.Count * lh16 + 12, y =>
            {
                for (int i = 0; i < lines.Count; i++) p.Label(lines[i], ax, Text.Baseline(Face.Body500, 16, y + 6 + i * lh16, lh16), Face.Body500, 16, Col.Mute);
            });
        }
        if (dealer)
        {
            FlowButton(actions, ax, colW, owned ? "In garage" : "Buy · " + Cash(price), "buy", null, Pane.Go, 26, !owned && D.Credits >= price);
            if (owned) FlowButton(actions, ax, colW, "GPS to garage", "home");
            else if (D.Credits < price) Note($"Earn {Cash(price - D.Credits)} more to buy this car.");
        }
        else if (_selling)
        {
            Note($"Sell {car.Name} for {Cash(Street.Resale(D, car))}?");
            FlowButton(actions, ax, colW, "Confirm sale", "sell");
            FlowButton(actions, ax, colW, "Keep car", "cancel", null, Pane.Go);
        }
        else
        {
            actions.Add(14 + 44 + 14, y =>
            {
                for (int i = 0; i < car.Paints.Count; i++)
                    p.Swatch(new SKRect(ax + i * 52, y + 14, ax + i * 52 + 44, y + 58), Pixels.Color(car.Paints[i].Body), i == paint, i.ToString());
            });
            if (CanCustomize(car)) FlowButton(actions, ax, colW, "Customize", "custom", null, Pane.Sunny);
            FlowButton(actions, ax, colW, D.Car == car.Id ? "Drive out" : "Switch & drive", "switch", null, Pane.Go);
            FlowButton(actions, ax, colW, cars.Count > 1 ? "Sell · " + Cash(Street.Resale(D, car)) : "Keep one car", "askSell", null, Pane.Plain, 26, cars.Count >= 2);
        }
        float infoH = info.Height, actionsH = actions.Height, rightH = infoH + actionsH;
        // the actions sit inside .ginfo, whose children stack with the .actions block last
        float canvasW = Math.Min(400, colW - 108), canvasH = canvasW * .75f;
        float leftH = Math.Max(canvasH, 64);
        float rowH = Math.Max(leftH, rightH);

        float ly = top + (rowH - leftH) / 2, cy = ly + leftH / 2, ry = top + (rowH - rightH) / 2;
        float tx0 = x0 + (colW - (canvasW + 108)) / 2, cx0 = tx0 + 48 + 6;
        var area = new SKRect(cx0, cy - canvasH / 2, cx0 + canvasW, cy + canvasH / 2);
        using (var bg = new SKPaint())
        {
            float gx = area.Left + area.Width * .5f, gy = area.Top + area.Height * .62f;
            bg.Shader = SKShader.CreateRadialGradient(new SKPoint(0, 0), 1, [SKColors.White.WithAlpha(36), SKColors.White.WithAlpha(0)], [0, 1], SKShaderTileMode.Clamp,
                SKMatrix.CreateScaleTranslation(area.Width * .7071f * .62f, area.Height * .8768f * .62f, gx, gy));
            c.DrawRect(area, bg);
            bg.Shader.Dispose();
        }
        _turn = RenderCar(car, paint, _ang, 432, 324, _turn, dealer ? null : ShownLook(car)) ?? _turn;
        if (_turn != null && _app.Meshes.Get(car.Id) != null)
        {
            using var img = SKImage.FromPixels(_turn.PeekPixels());
            c.DrawImage(img, area, Pixels.Linear);
        }
        if (cars.Count > 1)
        {
            p.ArrowButton(new SKRect(tx0, cy - 32, tx0 + 48, cy + 32), true, "prev");
            p.ArrowButton(new SKRect(cx0 + canvasW + 6, cy - 32, cx0 + canvasW + 6 + 48, cy + 32), false, "next");
        }

        info.Draw(ry);
        actions.Draw(ry + infoH);
        return rowH;
    }
}
