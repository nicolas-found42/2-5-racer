using Racer.Core;
using SkiaSharp;

namespace Racer.Game.Render;

/// <summary>A car drawn alone on a transparent bitmap, the way the garage, the title screen and the app icon show it.</summary>
public static class CarPreview
{
    /// <summary>Shadow at 40 %, then the car. Null until the car's mesh has loaded.</summary>
    public static SKBitmap? Render(MeshStore meshes, CarSpec car, int paint, double ang, int w, int h, SKBitmap? into = null, CarLook? look = null)
    {
        var baseMesh = meshes.Get(car.Id);
        if (baseMesh == null) return null;
        var stockModel = CarModel.Get(car.Id, paint);
        // Frame from the stock body so swapping parts never rescales or shifts the car in the turntable.
        var (x, y, scale) = CarProjector.Preview(stockModel, baseMesh, w, h);
        var (mesh, m) = CarKit.Resolve(baseMesh, stockModel, look);
        var bmp = into != null && into.Width == w && into.Height == h ? into : Pixels.Make(w, h);
        bmp.Erase(SKColors.Transparent);
        using var cv = new SKCanvas(bmp);
        var fit = CarFit.For(car.Id);
        using (var shadow = new SKPaint { Color = SKColors.White.WithAlpha(102) })
            Stack.DrawShadowLive(cv, m, mesh, x, y, ang, 0, scale, shadow);
        if (look != null) EffectFx.PreviewBefore(cv, stockModel, m, look, x, y, scale, ang, w, h, fit, Stack.Sq, baseMesh);
        Stack.DrawLive(cv, m, mesh, x, y, ang, new ProjectOptions { Scale = scale });
        if (look != null) EffectFx.PreviewAfter(cv, stockModel, m, look, x, y, scale, ang, w, h, Stack.Sq, fit);
        return bmp;
    }

    /// <summary>
    /// Garage-style view at a chosen orbit angle and camera elevation. Frames the stock silhouette so parts
    /// never rescale the car, and draws the custom shadow and effects the same way the showroom does.
    /// </summary>
    public static SKBitmap? RenderView(MeshStore meshes, CarSpec car, int paint, double ang, double elevation,
        int w, int h, SKBitmap? into = null, CarLook? look = null, double fill = 0.86)
    {
        var baseMesh = meshes.Get(car.Id);
        if (baseMesh == null) return null;
        var stockModel = CarModel.Get(car.Id, paint);
        var (mesh, m) = CarKit.Resolve(baseMesh, stockModel, look);
        var bmp = into != null && into.Width == w && into.Height == h ? into : Pixels.Make(w, h);
        bmp.Erase(SKColors.Transparent);
        using var cv = new SKCanvas(bmp);
        double sn = Math.Sin(ang), cs = Math.Cos(ang), up = Math.Sqrt(Math.Max(0.01, 1 - elevation * elevation));
        double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
        var sv = baseMesh.Vertices;
        for (int i = 0; i < sv.Length; i += 13)
        {
            double x = sv[i] - car.Sx * .5, y = sv[i + 1] - car.Sy * .5;
            double px = x * cs - y * sn, py = (x * sn + y * cs) * elevation - sv[i + 2] * up;
            if (px < minX) minX = px; if (px > maxX) maxX = px;
            if (py < minY) minY = py; if (py > maxY) maxY = py;
        }
        double zoom = Math.Min(w * fill / Math.Max(1, maxX - minX + 4), h * fill / Math.Max(1, maxY - minY + 4));
        double cx = w * .5 - (minX + maxX) * .5 * zoom;
        double cy = h * .5 - (minY + maxY) * .5 * zoom;
        var fit = CarFit.For(car.Id);
        using (var shadow = new SKPaint { Color = SKColors.Black.WithAlpha(90), IsAntialias = true })
        {
            float rx = (float)(car.Sx * zoom * .46), ry = (float)(car.Sy * zoom * .42 * Math.Max(.35, elevation));
            cv.Save(); cv.Translate((float)cx, (float)(cy + car.Sz * zoom * .18 * elevation * 1.15)); cv.RotateRadians((float)ang);
            cv.DrawOval(0, 0, rx, ry, shadow); cv.Restore();
        }
        if (look != null) EffectFx.PreviewBefore(cv, stockModel, m, look, cx, cy, zoom, ang, w, h, fit, elevation, baseMesh);
        Stack.DrawLive(cv, m, mesh, cx, cy, ang, new ProjectOptions { Scale = zoom }, true, false, elevation);
        if (look != null) EffectFx.PreviewAfter(cv, stockModel, m, look, cx, cy, zoom, ang, w, h, elevation, fit);
        return bmp;
    }
}
