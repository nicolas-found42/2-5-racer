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
        area.Inflate(-24, 0);
        area.Top = Math.Max(area.Top, area.Bottom - area.Width);
        _p.Box(area, Col.Rail.A(.96));
        // what the change does, in numbers (matching Sim.StepCar effective Forza 4 top speed & wheel pull!)
        double topNow = ForzaPhysics.TopSpeedUnits(car, a), topNew = ForzaPhysics.TopSpeedUnits(car, b);
        double pullNow = a.Power * a.FinalDriveScale, pullNew = b.Power * b.FinalDriveScale;
        (string, string, double)[] facts = [("Pull", $"{pullNew * 100:0}%", pullNew - pullNow), ("Grip", $"{b.Grip * 100:0}%", b.Grip - a.Grip), ("Top speed", $"{Speed(topNew)} {SpeedUnit}", topNew - topNow)];
        for (int i = 0; i < 3; i++)
        {
            float fx = area.Left + 24 + i * (area.Width - 48) / 3;
            _p.Mid(facts[i].Item1, fx, area.Top + 28, Face.Body500, Unit.Body, Col.Dim);
            _p.Mid(facts[i].Item2, fx, area.Top + 58, Face.Disp800, Unit.Head + 4, facts[i].Item3 > 1e-6 ? Col.Good : facts[i].Item3 < -1e-6 ? Col.Bad : Col.Paint);
        }
        float x = area.Left + 24, y = area.Bottom - 40, w = area.Width - 48, h = area.Height - 160;
        using var ink = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = Col.Line };
        for (int i = 0; i <= 4; i++) c.DrawLine(x, y - h * i / 4, x + w, y - h * i / 4, ink);
        double vmax = Math.Max(topNow, topNew);
        double SamplePeak(Dynamics setup)
        {
            double lim = ForzaPhysics.TopSpeedUnits(car, setup);
            double best = 1.0;
            for (int i = 1; i <= 100; i++)
            {
                double v = lim * i / 100;
                double p = v * Sim.DriveForce(car, setup, v);
                if (p > best) best = p;
            }
            return best;
        }
        double peak = Math.Max(SamplePeak(a), SamplePeak(b)) * 1.12;
        void Curve(Dynamics setup, SKColor color)
        {
            double lim = ForzaPhysics.TopSpeedUnits(car, setup);
            using var path = new SKPath();
            path.MoveTo(x, y);
            for (int i = 1; i <= 100; i++)
            {
                double v = lim * i / 100;
                path.LineTo(x + w * (float)(v / vmax), y - h * (float)(v * Sim.DriveForce(car, setup, v) / peak));
            }
            ink.Color = color; ink.StrokeWidth = 3; c.DrawPath(path, ink);
        }
        Curve(a, Col.Faint); Curve(b, Col.Paint);
        float cy = area.Top + 98;
        _p.Mid("Wheel power", x, cy, Face.Body700, Unit.Body, Col.Paint);
        void Key(string text, float right, SKColor col)
        {
            _p.Mid(text, right, cy, Face.Body600, Unit.Body, Col.Dim, Align.Right);
            _p.Box(SKRect.Create(right - Text.Measure(text, Face.Body600, Unit.Body) - 26, cy - 1.5f, 18, 3), col);
        }
        Key("This setup", x + w, Col.Paint); Key("Now", x + w - 124, Col.Faint);
        for (int i = 0; i <= 4; i++)
            _p.Mid(Speed(vmax * i / 4) + (i == 4 ? " " + SpeedUnit : ""), x + w * i / 4, y + 18, Face.Body600, Unit.Small, Col.Dim, i == 0 ? Align.Left : i == 4 ? Align.Right : Align.Center);
    }

    private void BenchCar(CarSpec car, BuildSheet sheet, SKRect area, bool painting)
    {
        if (_app.Meshes.Get(car.Id) is not { } source) { _p.Mid("Loading", area.MidX, area.MidY, Face.Body600, Unit.Lead, Col.Dim, Align.Center); return; }
        var stock = CarModel.Get(car.Id, D.Paint.GetValueOrDefault(car.Id));
        var look = (Mods.Look(D, car.Id) ?? CarLook.Stock).WithBuild(sheet);
        var (mesh, model) = CarKit.Resolve(source, stock, look);
        double angle = painting ? PanelId == "right" ? Math.PI : 0 : _ang;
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
        double zoom = Math.Min(area.Width * .86 / Sim.Hypot(car.Sx, car.Sy), area.Height * .92 / (car.Sz + elevation * (car.Sy + Math.Abs(Math.Sin(angle)) * car.Sx)));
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
            ink.Color = part.Color == 0 ? new SKColor(0x5c, 0x61, 0x69) : new SKColor(0xff000000u | (uint)part.Color);
            c.DrawRoundRect(x, y, w, h, r, r, ink);
            ink.Color = Col.Night.A(.5); c.DrawRoundRect(x + 5, y + 5, w - 10, h - 10, r, r, ink);
        }
        ink.Color = Col.Faint; c.DrawRoundRect(-186, -139, 372, 278, 44, 44, ink);
        ink.Color = Col.Rail; c.DrawRoundRect(-184, -137, 368, 274, 42, 42, ink);
        void Stroke(float x0, float y0, float x1, float y1, float width, SKColor color)
        {
            ink.Color = color; ink.StrokeWidth = width; c.DrawLine(x0, y0, x1, y1, ink);
        }
        for (int j = -4; j <= 4; j++) Stroke(-150, 20 * j, 150, 20 * j, 1, Col.Raised);
        foreach (int side in new[] { -1, 1 })
        {
            for (int j = 0; j < 5; j++) Stroke(159 * side, -45 + 8 * j, 171 * side, -38 + 8 * j, 4, Col.Line);
            Stroke(160 * side, 14, 160 * side, 84, 5, Col.Raised);
            Stroke(158 * side, 14, 158 * side, 84, 1, Col.Faint);
            Stroke(150 * side, -94, 150 * side, 101, 2, Col.Raised);
        }
        ink.Color = Col.Raised; c.DrawRoundRect(-15, -41, 30, 112, 7, 7, ink);
        ink.Color = Col.Dim; c.DrawCircle(0, -21, 8, ink);
        Stroke(0, -21, 0, 8, 4, Col.Dim);
        for (int j = 0; j < 4; j++) Stroke(-9, 27 + 9 * j, 9, 27 + 9 * j, 4, Col.Line);
        Part("dash", -145, -127, 290, 41, 15); Part("gauge", -103, -122, 65, 23);
        Part("steer", -99, -96, 56, 56, b.At("steer")?.Name == "Yoke" ? 6 : 28);
        if (b.At("steer") != null)
        {
            for (int i = 0; i < 3; i++)
            {
                double a = Math.PI * .5 + i * Math.Tau / 3;
                Stroke(-71, -68, -71 + (float)Math.Cos(a) * 23, -68 + (float)Math.Sin(a) * 23, 4, Col.Dim);
            }
            ink.Color = Col.Paint; c.DrawCircle(-71, -68, 6, ink);
        }
        if (b.At("gauge") != null)
            for (int j = 0; j < 3; j++)
            {
                ink.Color = Col.Night; c.DrawCircle(-87 + 17 * j, -111, 7, ink);
                Stroke(-87 + 17 * j, -111, -84 + 17 * j, -115, 2, Col.Paint);
            }
        Part("charm", -9, -82, 18, 25);
        for (int i = 0; i < 2; i++)
        {
            int x = i == 0 ? -73 : 73;
            string seat = i == 0 ? "driver" : "passenger";
            Part(seat, x - 50, -36, 100, 102, 17); Part(seat, x - 33, 52, 66, 21);
            if (b.At(seat) is { } cushion)
            {
                for (int j = 0; j < 6; j++) Stroke(x - 23, -21 + j * 11, x + 23, -21 + j * 11, 2, Col.Dim.A(.44));
                foreach (int side in new[] { -1, 1 })
                {
                    Stroke(x + side * 34, -26, x + side * 34, 48, 9, Col.Night.A(.55));
                    if (cushion.Name == "Bucket") Stroke(x + side * 37, -28, x + side * 37, 45, 3, Col.Paint);
                }
                Stroke(x - 14, 60, x + 14, 60, 3, Col.Paint);
            }
            if (b.At(seat)?.Name == "Harness") { Part(seat, x - 24, -26, 13, 80); Part(seat, x + 11, -26, 13, 80); }
            string bay = i == 0 ? "box1" : "box2";
            Part(bay, x - 42, 83, 84, 42, b.At(bay)?.Name == "Nitrous" ? 20 : 5);
        }
        c.Restore();
    }
}
