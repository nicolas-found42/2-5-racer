using Racer.Core;
using SkiaSharp;

namespace Racer.Game.Render;

/// <summary>A car drawn alone on a transparent bitmap, the way the garage, the title screen and the app icon show it.</summary>
public static class CarPreview
{
    /// <summary>Shadow at 40 %, then the car. Null until the car's mesh has loaded.</summary>
    public static SKBitmap? Render(MeshStore meshes, CarSpec car, int paint, double ang, int w, int h, SKBitmap? into = null, Loadout? parts = null)
    {
        var baseMesh = meshes.Get(car.Id);
        if (baseMesh == null) return null;
        var stockModel = CarModel.Get(car.Id, paint);
        // Frame from the stock body so swapping parts never rescales or shifts the car in the turntable.
        var (x, y, scale) = CarProjector.Preview(stockModel, baseMesh, w, h);
        var (mesh, m) = CarKit.Resolve(baseMesh, stockModel, parts);
        var bmp = into != null && into.Width == w && into.Height == h ? into : Pixels.Make(w, h);
        bmp.Erase(SKColors.Transparent);
        using var cv = new SKCanvas(bmp);
        using (var shadow = new SKPaint { Color = SKColors.White.WithAlpha(102) })
            Stack.DrawShadowLive(cv, m, mesh, x, y, ang, 0, scale, shadow);
        Stack.DrawLive(cv, m, mesh, x, y, ang, new ProjectOptions { Scale = scale });
        return bmp;
    }
}
