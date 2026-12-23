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
    private (double Scale, (int Width, double X, double Y) Crop) _shopProjection;

    private string _shopCar = "";
    private double _shopSince;

    /// <summary>The car on its turntable, filling the space between the title and the captions.</summary>
    private void DrawShopCar(CarSpec car, ModCategory? cat, SKRect stage, bool dealer = false)
    {
        var p = _p;
        float top = stage.Top + 112, bottom = stage.Bottom - (dealer ? 150 : 40);
        if (_shopCar != car.Id) { _shopCar = car.Id; _shopSince = _clock; }
        // running through the dealer's list should not load every car on the way
        bool wanted = _app.Meshes.Has(car.Id) || _clock - _shopSince > .15;
        if (!wanted || _app.Meshes.Get(car.Id) is not { } source)
        {
            if (_clock - _shopSince > .4) p.Mid("Loading", stage.MidX, (top + bottom) / 2, Face.Body600, Unit.Lead, Col.Dim, Align.Center);
            return;
        }
        int paint = _screen == "freeroam" ? 0 : D.Paint.GetValueOrDefault(car.Id);
        var stock = CarModel.Get(car.Id, paint);
        var look = dealer ? null : ShownLook(car);
        var (mesh, model) = CarKit.Resolve(source, stock, look);
        var focus = cat?.Focus ?? ModFocus.Three;
        double elevation = focus == ModFocus.Top ? .61 : focus == ModFocus.Wheel ? .14 : .24;
        double angle = Math.Round(_ang, 2);
        var key = (model.Name, angle, elevation);
        if (_shopSprite == null || key != _shopView)
        {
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

        double zoom = Math.Min(stage.Width * .88 / Sim.Hypot(car.Sx, car.Sy), (lower - upper) / (_shopMax - _shopMin + 5));
        float cx = stage.MidX, cy = (upper + lower) / 2 - (float)((_shopMin + _shopMax) * .5 * zoom);
        var options = new ProjectOptions { Scale = (focus == ModFocus.Top ? 768 : 510) / Sim.Hypot(car.Sx, car.Sy), Studio = true };
        float spriteX = cx, spriteY = cy;
        if (focus == ModFocus.Wheel && CarFit.For(car.Id) is { } fit)
        {
            int axle = cat!.Id.StartsWith("rear", StringComparison.Ordinal) ? 0 : 1;
            var wheel = fit.WheelAt(axle)!.Value;
            zoom = Math.Min(h * .24 / wheel.R, stage.Width * .3 / wheel.R);
            double x = wheel.X - car.Sx * .5, y = wheel.Face + wheel.CenterY - car.Sy * .5;
            cx -= (float)((x * Math.Cos(angle) - y * Math.Sin(angle)) * zoom);
            cy = top + h * .62f - (float)(((x * Math.Sin(angle) + y * Math.Cos(angle)) * elevation - wheel.Z * Math.Sqrt(1 - elevation * elevation)) * zoom);
            // Render the selected axle at display resolution. Cropping here
            // avoids allocating a full zoomed car for a single visible wheel.
            spriteX = stage.MidX;
            spriteY = stage.MidY;
            double density = Math.Min(p.Scale, 1280 / Math.Max(stage.Width, stage.Height));
            options.Scale = zoom * density;
            options.Crop = ((int)Math.Ceiling(Math.Max(stage.Width, stage.Height) * density) + 4,
                (spriteX - cx) / zoom, (spriteY - cy) / zoom);
        }
        var projection = (options.Scale, options.Crop);
        if (_shopSprite == null || key != _shopView || projection != _shopProjection)
        {
            var sprite = CarProjector.Project(model, mesh, angle, options, elevation, 2);
            _shopSprite?.Dispose();
            _shopSprite = SKImage.FromBitmap(sprite);
            _shopView = key;
            _shopProjection = projection;
        }
        c.Save();
        c.ClipRect(stage);
        if (focus != ModFocus.Wheel)
            Plinth(c, stage.MidX, cy, Math.Min(stage.Width * .47f, h * 1.23f), Math.Min((stage.Bottom - cy) * .90f, (float)(Sim.Hypot(car.Sx, car.Sy) * zoom * elevation * .68)));
        else
            Plinth(c, stage.MidX, top + h * .83f, stage.Width * .8f, h * .24f);
        CarPreview.DrawFootprint(c, car, cx, cy, zoom, angle, elevation);
        if (look != null) EffectFx.PreviewBefore(c, stock, model, look, cx, cy, zoom, angle, CarFit.For(car.Id), elevation, _clock);
        float extent = (float)(_shopSprite.Width * zoom / options.Scale * .5);
        var spriteRect = new SKRect(spriteX - extent, spriteY - extent, spriteX + extent, spriteY + extent);
        c.DrawImage(_shopSprite, spriteRect, Pixels.Linear);
        c.Restore();
    }
}
