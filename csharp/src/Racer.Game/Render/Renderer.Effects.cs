using Racer.Core;
using SkiaSharp;

namespace Racer.Game.Render;

public sealed partial class Renderer
{
    private string? _effectKey;
    private CarShade? _effectShade;

    /// <summary>The player's shaded model for effect colours, cached by look key so each frame costs one dictionary hit.</summary>
    private CarShade? PlayerShade(Car car, CarLook? look)
    {
        if (look == null || look.IsStock) { _effectKey = null; _effectShade = null; return null; }
        string key = car.Spec.Id + "|" + car.PaintIndex + "|" + look.Key;
        if (key == _effectKey) return _effectShade;
        var mesh = Meshes.Get(car.Spec.Id);
        if (mesh == null) return null;
        var (_, m) = CarKit.Resolve(mesh, CarModel.Get(car.Spec.Id, car.PaintIndex), look);
        _effectKey = key; _effectShade = m.Shade;
        return _effectShade;
    }

    private void DrawPlayerUnderglow(SKCanvas ctx, double csx, double csy, CarModel model, CarLook? look, int neon, double time)
    {
        if (neon < 0) return;
        var style = Mods.ResolveStyle(look);
        double rx = Math.Max(4, model.Sx * model.WorldScale * .62), ry = Math.Max(2, rx * .42);
        EffectFx.Underglow(ctx, csx, csy + 2, rx, ry, neon, time, style.NeonMode, true, .92f);
    }
}
