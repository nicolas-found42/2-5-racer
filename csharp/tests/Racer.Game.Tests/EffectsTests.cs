using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Tests;

public class EffectsTests
{
    private static int Changed(SKBitmap a, SKBitmap b)
    {
        int n = 0;
        var pa = a.Pixels; var pb = b.Pixels;
        for (int i = 0; i < pa.Length; i++)
            if (pa[i] != pb[i]) n++;
        return n;
    }

    [Fact]
    public async Task TurntableShowsUnderglowFlamesAndColouredSmoke()
    {
        string id = Catalog.StarterCar;
        var meshes = new MeshStore(Racer.Game.Platform.Paths.DataDir());
        await meshes.Ensure(id);
        var spec = Catalog.ById[id];
        using var stock = CarPreview.Render(meshes, spec, 0, 2.6, 200, 150)!;
        Assert.NotNull(stock);

        var neon = CarLook.Stock.With(Mods.Get("neon"), 1);
        using var lit = CarPreview.Render(meshes, spec, 0, 2.6, 200, 150, null, neon)!;
        Assert.True(Changed(stock, lit) > 120, "underglow should paint pixels around the car");
        // The glow is the chosen colour: find a blue-dominant added pixel.
        var ps = lit.Pixels; var qs = stock.Pixels;
        bool blueGlow = false;
        for (int i = 0; i < ps.Length; i++)
            if (ps[i].Alpha > ps[i].Red && ps[i].Alpha > 30 && (ps[i] != qs[i]) && ps[i].Blue >= ps[i].Red) { blueGlow = true; break; }
        Assert.True(blueGlow);

        // Coloured tyre smoke in the turntable turns the puffs red rather than grey.
        using var white = CarPreview.Render(meshes, spec, 0, 2.6, 200, 150, null, CarLook.Stock.With(Mods.Get("smoke"), 1))!;
        using var red = CarPreview.Render(meshes, spec, 0, 2.6, 200, 150, null, CarLook.Stock.With(Mods.Get("smoke"), 2))!;
        Assert.True(Changed(white, red) > 20, "smoke colour should change the turntable");
        Assert.Contains(red.Pixels, p => p.Alpha > 30 && p.Red > p.Green + 20 && p.Red > p.Blue + 10);

        if (Mods.ById.TryGetValue("flame", out var flame))
        {
            using var fire = CarPreview.Render(meshes, spec, 0, 2.6, 200, 150, null, CarLook.Stock.With(flame, 3))!;
            Assert.True(Changed(stock, fire) > 10, "exhaust flames should show in the turntable");
        }
    }

    [Fact]
    public void UnderglowAndFlameSpritesDrawColouredLight()
    {
        using var bmp = Pixels.Make(120, 80);
        using var cv = new SKCanvas(bmp);
        bmp.Erase(SKColors.Transparent);
        EffectFx.Underglow(cv, 60, 40, 40, 18, 0x2a6bff, 0, 0, false, 1);
        var px = bmp.Pixels;
        Assert.Contains(px, p => p.Alpha > 40 && p.Blue > p.Red + 20);
        Assert.Contains(px, p => p.Alpha == 0); // stays local to the ellipse

        using var flame = Pixels.Make(40, 40);
        using var fcv = new SKCanvas(flame);
        flame.Erase(SKColors.Transparent);
        EffectFx.Flame(fcv, 20, 20, 14, 0xff7a1f, .9);
        Assert.True(flame.Pixels.Any(p => p.Red > 150 && p.Green > 60 && p.Blue < 80), "orange flame draws warm pixels");
    }

    [Fact]
    public async Task DrivingEffectsUseColouredTyreSmokeFromTheLook()
    {
        string id = Catalog.StarterCar;
        var meshes = new MeshStore(Racer.Game.Platform.Paths.DataDir());
        await meshes.Ensure(id);
        var look = CarLook.Stock.With(Mods.Get("smoke"), 2); // red 0xe0303a
        using var r = new Renderer(meshes) { PlayerLook = _ => look };
        var run = new Run { Car = Car.Make(id, 0) };
        run.Car.X = 100; run.Car.Y = 100; run.Car.Speed = 60; run.Car.Slip = 40; run.Car.Thr = .8;
        for (int i = 0; i < 12; i++) r.CarEffects(null!, run);
        Assert.Contains(Enumerable.Range(0, r.P.N), i => r.P.Kind[i] == 0 && r.P.Col[i].Red == 0xe0 && r.P.Col[i].Green == 0x30 && r.P.Col[i].Blue == 0x3a);
    }
}
