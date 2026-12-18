using Racer.Core;
using SkiaSharp;

namespace Racer.Game.Render;

/// <summary>A car drawn alone on a transparent bitmap, the way the garage, the title screen and the app icon show it.</summary>
public static class CarPreview
{
    /// <summary>Shadow at 40 %, then the car (js/ui.js drawCar). Null until the car's mesh has loaded.</summary>
    public static SKBitmap? Render(MeshStore meshes, CarSpec car, int paint, double ang, int w, int h, SKBitmap? into = null)
    {
        var mesh = meshes.Get(car.Id);
        if (mesh == null) return null;
        var m = CarModel.Get(car.Id, paint);
        var bmp = into != null && into.Width == w && into.Height == h ? into : Pixels.Make(w, h);
        bmp.Erase(SKColors.Transparent);
        using var cv = new SKCanvas(bmp);
        var (x, y, scale) = CarProjector.Preview(m, mesh, w, h);
        using (var shadow = new SKPaint { Color = SKColors.White.WithAlpha(102) })
            Stack.DrawShadowLive(cv, m, mesh, x, y, ang, 0, scale, shadow);
        Stack.DrawLive(cv, m, mesh, x, y, ang, new ProjectOptions { Scale = scale });
        return bmp;
    }
}
