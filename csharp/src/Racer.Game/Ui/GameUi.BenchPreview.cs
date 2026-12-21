using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    // Plot the same full-throttle force the sim applies up to each setup's speed limit.
    private void DrawDyno(CarSpec car, BuildSheet current, BuildSheet preview, SKRect area)
    {
        var c = _p.C;
        var a = current.Profile(); var b = preview.Profile();
        float x = area.Left + 40, y = area.Bottom - 39, w = area.Width - 70, h = area.Height - 82;
        _p.Box(area, Glass.A(.95), 8);
        using var ink = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = Alloy.A(.21) };
        for (int i = 0; i <= 6; i++) c.DrawLine(x + w * i / 6, y, x + w * i / 6, y - h, ink);
        for (int i = 0; i <= 4; i++) c.DrawLine(x, y - h * i / 4, x + w, y - h * i / 4, ink);
        double vmax = car.TopSpeed * Math.Max(1, Math.Max(a.Limit, b.Limit));
        // Maximum of v * (1 - .7 v / limit) occurs at limit / 1.4.
        double Peak(Dynamics setup) => Sim.DriveForce(car, setup, 0) * car.TopSpeed * setup.Limit / 2.8;
        double peak = Math.Max(Peak(a), Peak(b)) * 1.12;
        void Curve(Dynamics setup, SKColor color)
        {
            using var path = new SKPath();
            path.MoveTo(x, y);
            for (int i = 1; i <= 100; i++)
            {
                double v = car.TopSpeed * setup.Limit * i / 100;
                path.LineTo(x + w * (float)(v / vmax), y - h * (float)(v * Sim.DriveForce(car, setup, v) / peak));
            }
            ink.Color = color; ink.StrokeWidth = 3; c.DrawPath(path, ink);
        }
        Curve(a, Alloy); Curve(b, Ice);
        _p.LabelMid("POWER  /  SIM", x, area.Top, 40, Face.Body700, 16, SKColors.White);
        _p.LabelMid("● Installed", area.Right - 205, area.Top, 40, Face.Body700, 15, Alloy);
        _p.LabelMid("● Preview", area.Right - 105, area.Top, 40, Face.Body700, 15, Ice);
        _p.LabelMid("0", x, y, 34, Face.Body700, 14, Alloy);
        _p.LabelMid("ROAD SPEED", area.MidX, y, 34, Face.Body700, 14, Alloy, 1, Align.Center);
        _p.LabelMid($"{vmax / car.TopSpeed:P0}", x + w, y, 34, Face.Body700, 14, Alloy, 0, Align.Right);
    }

    private void BenchCar(CarSpec car, BuildSheet sheet, SKRect area, bool painting)
    {
        if (_app.Meshes.Get(car.Id) is not { } source) return;
        var stock = CarModel.Get(car.Id, D.Paint.GetValueOrDefault(car.Id));
        var look = (Mods.Look(D, car.Id) ?? CarLook.Stock).WithBuild(sheet);
        var (mesh, model) = CarKit.Resolve(source, stock, look);
        double angle = painting ? Panel == "right" ? Math.PI : 0 : _ang;
        double elevation = painting ? _brush[0] < 2 ? .09 : .94 : .26;
        double scale = 480.0 / Sim.Hypot(car.Sx, car.Sy);
        var key = ("bench" + model.Name, angle, elevation);
        if (_shopSprite == null || key != _shopView || painting && _pick == null)
        {
            int width = (int)(Math.Ceiling(((Sim.Hypot(model.Sx, model.Sy) / 2 + model.Sz) * scale + 1) / 16) * 32);
            if (!painting) _pick = null;
            else if (_pick?.Length != width * width) _pick = new PanelPoint?[width * width];
            var sprite = CarProjector.Project(model, mesh, angle, new ProjectOptions { Scale = scale, Studio = true, Pick = _pick }, elevation, 2);
            _shopSprite?.Dispose();
            _shopSprite = SKImage.FromBitmap(sprite);
            _shopView = key;
        }
        double zoom = Math.Min(area.Width * .94 / Sim.Hypot(car.Sx, car.Sy), area.Height * .92 / (car.Sz + elevation * (car.Sy + Math.Abs(Math.Sin(angle)) * car.Sx)));
        float cy = area.MidY + (float)(zoom * car.Sz * .5 * Math.Sqrt(1 - elevation * elevation));
        float side = (float)(_shopSprite.Width * zoom / scale);
        _preview = SKRect.Create(area.MidX - side / 2, cy - side / 2, side, side);
        _p.C.Save();
        _p.C.ClipRect(area);
        if (elevation < .5)
        {
            float rx = (float)(Sim.Hypot(car.Sx, car.Sy) * zoom * .53);
            Plinth(_p.C, area.MidX, cy, rx, Math.Min((area.Bottom - cy) * .95f, rx * .23f));
            using var shade = new SKPaint { Color = SKColors.Black.A(.58), IsAntialias = true };
            using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5);
            shade.MaskFilter = blur;
            _p.C.DrawOval(area.MidX, cy, rx * .79f, Math.Min(22, rx * .08f), shade);
        }
        _p.C.DrawImage(_shopSprite, _preview, Pixels.Linear);
        _p.C.Restore();
        if (painting) _p.AddHit(area, "bpick");
    }

    // The imported cars have opaque windows. Show the installed parts in a top-down cabin cutaway.
    private void Cabin(BuildSheet b, SKRect area)
    {
        var c = _p.C;
        float k = Math.Min(area.Width / 420, area.Height / 284);
        c.Save(); c.Translate(area.MidX, area.MidY); c.Scale(k);
        using var ink = new SKPaint { IsAntialias = true };
        void Part(string id, float x, float y, float w, float h, float r = 6)
        {
            if (b.At(id) is not { } part) return;
            ink.Color = part.Color == 0 ? new SKColor(77, 97, 117) : new SKColor(0xff000000u | (uint)part.Color);
            c.DrawRoundRect(x, y, w, h, r, r, ink);
            ink.Color = Glass.A(.55); c.DrawRoundRect(x + 5, y + 5, w - 10, h - 10, r, r, ink);
        }
        ink.Color = Violet; c.DrawRoundRect(-186, -139, 372, 278, 44, 44, ink);
        ink.Color = Tar; c.DrawRoundRect(-184, -137, 368, 274, 42, 42, ink);
        void Stroke(float x0, float y0, float x1, float y1, float width, SKColor color)
        {
            ink.Color = color; ink.StrokeWidth = width; c.DrawLine(x0, y0, x1, y1, ink);
        }
        for (int j = -4; j <= 4; j++) Stroke(-150, 20 * j, 150, 20 * j, 1, Pit);
        foreach (int side in new[] { -1, 1 })
        {
            for (int j = 0; j < 5; j++) Stroke(159 * side, -45 + 8 * j, 171 * side, -38 + 8 * j, 4, Violet);
            Stroke(160 * side, 14, 160 * side, 84, 5, Pit);
            Stroke(158 * side, 14, 158 * side, 84, 1, Fuel);
            Stroke(150 * side, -94, 150 * side, 101, 2, Pit);
        }
        ink.Color = Pit; c.DrawRoundRect(-15, -41, 30, 112, 7, 7, ink);
        ink.Color = Alloy; c.DrawCircle(0, -21, 8, ink);
        Stroke(0, -21, 0, 8, 4, Alloy);
        for (int j = 0; j < 4; j++) Stroke(-9, 27 + 9 * j, 9, 27 + 9 * j, 4, Violet);
        Part("dash", -145, -127, 290, 41, 15); Part("gauge", -103, -122, 65, 23);
        Part("steer", -99, -96, 56, 56, b.At("steer")?.Name == "Yoke" ? 6 : 28);
        if (b.At("steer") != null)
        {
            for (int i = 0; i < 3; i++)
            {
                double a = Math.PI * .5 + i * Math.Tau / 3;
                Stroke(-71, -68, -71 + (float)Math.Cos(a) * 23, -68 + (float)Math.Sin(a) * 23, 4, Alloy);
            }
            ink.Color = Fuel; c.DrawCircle(-71, -68, 6, ink);
        }
        if (b.At("gauge") != null)
            for (int j = 0; j < 3; j++)
            {
                ink.Color = Tar; c.DrawCircle(-87 + 17 * j, -111, 7, ink);
                Stroke(-87 + 17 * j, -111, -84 + 17 * j, -115, 2, Flare);
            }
        Part("charm", -9, -82, 18, 25);
        for (int i = 0; i < 2; i++)
        {
            int x = i == 0 ? -73 : 73;
            string seat = i == 0 ? "driver" : "passenger";
            Part(seat, x - 50, -36, 100, 102, 17); Part(seat, x - 33, 52, 66, 21);
            if (b.At(seat) is { } cushion)
            {
                for (int j = 0; j < 6; j++) Stroke(x - 23, -21 + j * 11, x + 23, -21 + j * 11, 2, Alloy.A(.44));
                foreach (int side in new[] { -1, 1 })
                {
                    Stroke(x + side * 34, -26, x + side * 34, 48, 9, Tar.A(.55));
                    if (cushion.Name == "Bucket") Stroke(x + side * 37, -28, x + side * 37, 45, 3, Ice);
                }
                Stroke(x - 14, 60, x + 14, 60, 3, Paper);
            }
            if (b.At(seat)?.Name == "Harness") { Part(seat, x - 24, -26, 13, 80); Part(seat, x + 11, -26, 13, 80); }
            string bay = i == 0 ? "box1" : "box2";
            Part(bay, x - 42, 83, 84, 42, b.At(bay)?.Name == "Nitrous" ? 20 : 5);
        }
        c.Restore();
    }
}
