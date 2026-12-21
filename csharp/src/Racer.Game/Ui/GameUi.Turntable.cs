using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Ui;

public sealed partial class GameUi
{
    // Keep the selected view while browsing. The projector shares its render target with the world.
    private SKImage? _shopSprite;
    private double _shopMin, _shopMax;
    private (string Name, double Angle, double Elevation) _shopView;

    private void DrawShopCar(CarSpec car, ModCategory? cat, float top, float bottom, bool dealer = false)
    {
        var p = _p;
        if (_app.Meshes.Get(car.Id) is not { } source)
        {
            p.LabelMid("Loading vehicle…", p.W / 2, top, bottom - top, Face.Body600, 20, Alloy, 0, Align.Center);
            return;
        }
        var stock = CarModel.Get(car.Id, D.Paint.GetValueOrDefault(car.Id));
        var look = dealer ? null : ShownLook(car);
        var (mesh, model) = CarKit.Resolve(source, stock, look);
        var focus = cat?.Focus ?? ModFocus.Three;
        double elevation = focus == ModFocus.Top ? .61 : focus == ModFocus.Wheel ? .14 : .24;
        double angle = Math.Round(_ang, 2);
        double scale = 510.0 / Sim.Hypot(car.Sx, car.Sy);
        var key = (model.Name, angle, elevation);
        if (_shopSprite == null || key != _shopView)
        {
            var sprite = CarProjector.Project(model, mesh, angle, new ProjectOptions { Scale = scale }, elevation, 2);
            _shopSprite?.Dispose();
            _shopSprite = SKImage.FromBitmap(sprite);
            _shopView = key;
            // Frame the stock silhouette, leaving room for the roof and aero. Adding parts
            // must never make the car shrink while comparing options at a fixed angle.
            _shopMin = _shopMax = 0;
            double sn = Math.Sin(angle), cs = Math.Cos(angle), up = Math.Sqrt(1 - elevation * elevation);
            for (int i = 0; i < source.Vertices.Length; i += 13)
            {
                var v = source.Vertices;
                double y = ((v[i] - car.Sx * .5) * sn + (v[i + 1] - car.Sy * .5) * cs) * elevation - v[i + 2] * up;
                _shopMin = Math.Min(_shopMin, y);
                _shopMax = Math.Max(_shopMax, y);
            }
        }
        var c = p.C;
        float h = bottom - top;
        float upper = top, lower = bottom - Math.Min(33, h * .085f);

        double zoom = Math.Min(p.W * .735 / Sim.Hypot(car.Sx, car.Sy), (lower - upper) / (_shopMax - _shopMin + 5));
        float cx = p.W / 2, cy = (upper + lower) / 2 - (float)((_shopMin + _shopMax) * .5 * zoom);
        if (focus == ModFocus.Wheel && CarFit.For(car.Id) is { } fit)
        {
            int axle = cat!.Id.StartsWith("rear", StringComparison.Ordinal) ? 0 : 1;
            var wheel = fit.WheelAt(axle)!.Value;
            zoom = Math.Min(h * .24 / wheel.R, p.W * .22 / wheel.R);
            double x = wheel.X - car.Sx * .5, y = wheel.Face + wheel.CenterY - car.Sy * .5;
            cx -= (float)((x * Math.Cos(angle) - y * Math.Sin(angle)) * zoom);
            cy = top + h * .62f - (float)(((x * Math.Sin(angle) + y * Math.Cos(angle)) * elevation - wheel.Z * Math.Sqrt(1 - elevation * elevation)) * zoom);
        }
        c.Save();
        c.ClipRect(new SKRect(0, focus == ModFocus.Wheel ? 58 : top, p.W, bottom));
        if (focus != ModFocus.Wheel)
            Plinth(c, p.W * .5f, cy, Math.Min(p.W * .428f, h * 1.23f), Math.Min((bottom - cy) * .90f, (float)(Sim.Hypot(car.Sx, car.Sy) * zoom * elevation * .68)));
        else
            Plinth(c, p.W * .5f, top + h * .83f, p.W * .7f, h * .24f);
        using var shadow = new SKPaint { IsAntialias = true, Color = SKColors.Black.A(.68) };
        using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 9);
        shadow.MaskFilter = blur;
        float length = (float)(car.Sx * zoom * .48), half = (float)(car.Sy * zoom * .51);
        c.Save(); c.Translate(cx, cy); c.Scale(1, (float)elevation); c.RotateRadians((float)angle);
        c.DrawRoundRect(-length, -half, length * 2, half * 2, half * .58f, half * .58f, shadow);
        if (model.Shade is { Neon: >= 0 } shade)
            EffectFx.Underglow(c, 0, 0, length * 1.42, half * 2, shade.Neon, _clock, look!["neonmode"], true);
        c.Restore();
        float extent = (float)(_shopSprite.Width * zoom / scale * .5);
        var spriteRect = new SKRect(cx - extent, cy - extent, cx + extent, cy + extent);
        c.DrawImage(_shopSprite, spriteRect, Pixels.Linear);
        EffectFx.PreviewAfter(c, stock, model, look, cx, cy, zoom, angle, (int)p.W, (int)h, elevation, CarFit.For(car.Id));
        c.Restore();
    }
}
