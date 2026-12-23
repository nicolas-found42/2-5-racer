using System.Runtime.InteropServices;
using Racer.Core;
using SkiaSharp;

namespace Racer.Game.Render.World3D;

/// <summary>
/// Orchestrates the Midnight Club 3D perspective world pass:
/// ChaseCam3D -> frustum-culled San Diego WorldMesh3D -> multi-threaded Raster3D ->
/// true 3D perspective CarRaster3D (player + rivals) -> Skia upscale -> Overlay3D beacons/lamps/smoke/nitro.
/// </summary>
public sealed class WorldRenderer3D : IDisposable
{
    public readonly ChaseCam3D Cam = new();
    public readonly Raster3D Raster = new();
    public readonly WorldMesh3D Mesh3D = new();
    public readonly CarRaster3D Car3D = new();
    public readonly Overlay3D Overlay = new();
    public readonly LightCraftFilm Film = new();

    private SKBitmap? _bufBmp;
    private int _bufW, _bufH;
    private readonly SKPaint _blitPaint = new() { IsAntialias = false };
    private readonly SKPaint _vignette = new() { IsAntialias = false };

    public void Reset() => Cam.Reset();

    /// <summary>Choose a crisp capped internal 3D buffer size (~0.46 MP default so software 3D holds 60 FPS p95 even on dense skylines).</summary>
    private (int W, int H) TargetBufferSize(int pixelW, int pixelH, double quality)
    {
        int maxPixels = quality > 0.5 ? 460_000 : 300_000;
        double cur = (double)pixelW * pixelH;
        double s = cur > maxPixels ? Math.Sqrt(maxPixels / cur) : 1.0;
        int w = Math.Max(320, ((int)Math.Round(pixelW * s)) & ~1);
        int h = Math.Max(200, ((int)Math.Round(pixelH * s)) & ~1);
        return (w, h);
    }

    public void UpdateCamera(WorldData world, Run run, Cam legacyCam, double dt, bool attract, bool snap, int pixelW, int pixelH)
    {
        Cam.Update(world, run, legacyCam, dt, attract, snap, Math.Max(1, pixelW), Math.Max(1, pixelH));
    }

    public void Render(
        SKCanvas targetCtx, int pixelW, int pixelH,
        WorldData world, Run run, Cam legacyCam, View view,
        MeshStore meshes, Func<string, CarLook?>? playerLook,
        Particles particles, bool attract, double dt)
    {
        var (bw, bh) = TargetBufferSize(pixelW, pixelH, view.Quality);
        if (_bufBmp == null || _bufW != bw || _bufH != bh)
        {
            _bufBmp?.Dispose();
            _bufBmp = Pixels.Make(bw, bh);
            _bufW = bw; _bufH = bh;
            Raster.Resize(bw, bh);
        }

        // Update 3D camera if attract mode (race mode calls UpdateCamera from Renderer.UpdateCam)
        if (attract)
            Cam.Update(world, run, legacyCam, dt, true, false, bw, bh);

        Raster.BeginFrame();

        // 1. Submit frustum-culled San Diego 3D world geometry (terrain, bay, multi-lane roads, skyscrapers, lamps, palms)
        if (world.SanDiego is { } sd)
            Mesh3D.SubmitSanDiego(Raster, Cam, sd, run.Car);

        // 2. Multi-threaded sky dome + world triangle rasterization (cap workers cleanly for CI --shots)
        int workers = Math.Clamp(Environment.ProcessorCount, 1, 8);
        Raster.RasterizeWorld(Cam, workers);

        // 3. Render player car & rivals directly into the same unified 3D Z-buffer!
        var car = run.Car;
        var carMesh = meshes.Get(car.Spec.Id);
        var carModel = CarModel.Get(car.Spec.Id, car.PaintIndex);
        var look = playerLook?.Invoke(car.Spec.Id);
        if (carMesh != null) (carMesh, carModel) = CarKit.Resolve(carMesh, carModel, look);
        double time = view.Frame / 60.0;

        // Draw rivals first, then player car (unified road/hub surface Z, terrain pitch/roll sign convention + 3D animated wheels!)
        Span<double> rivalSpin = stackalloc double[4];
        for (int i = 0; i < run.Rivals.Count; i++)
        {
            var rv = run.Rivals[i];
            var rm = meshes.Get(rv.CarId);
            if (rm == null) continue;
            var rModel = CarModel.Get(rv.CarId, rv.Paint);
            double rZ = world.SanDiego is { } sdR ? sdR.RoadSurfaceZ(rv.X, rv.Y) : 0.80;
            var (rPitch, rRoll) = world.SanDiego is { } sdS ? sdS.SlopeAt(rv.X, rv.Y, rv.A) : (0.0, 0.0);
            rivalSpin[0] = rivalSpin[1] = rivalSpin[2] = rivalSpin[3] = rv.WheelSpin;
            Car3D.DrawCar(Raster, Cam, rModel, rm, rv.X, rv.Y, rZ, rv.A, rPitch, rRoll, rPitch, rRoll, false, 0, time,
                dark: 0.22, streetSheen: 0.50, wheelSpin: rivalSpin, wheelSteer: rv.WheelSteer);
        }

        if (carMesh != null && car.Sink < 0.2)
        {
            int neon = carModel.Shade is { } sh && sh.Neon >= 0 ? sh.Neon : -1;
            double roadZ = world.SanDiego is { } sdP ? sdP.RoadSurfaceZ(car.X, car.Y) : car.GroundZ + 0.80;
            // Sim.SlopePitch is +uphill and Sim.SlopeRoll is +right-side-high; negate to match CarRaster3D's +nose-down / +right-down rotation!
            // Keep ground shadow aligned purely to road slope while chassis also tilts with brake dive & body roll.
            Car3D.DrawCar(
                Raster, Cam, carModel, carMesh,
                car.X, car.Y, roadZ + car.Z,
                car.A, car.Pitch - car.SlopePitch, car.Roll - car.SlopeRoll,
                -car.SlopePitch, -car.SlopeRoll,
                neon >= 0, neon >= 0 ? neon : 0, time,
                dark: 0.20, streetSheen: 0.62,
                wheelSpin: car.WheelSpin, wheelSteer: car.WheelSteer);
        }

        // 4. Copy software color buffer into SKBitmap (applying active LightCraft film grade + MaterialCraft blue-noise dither)
        var dstSpan = MemoryMarshal.Cast<byte, uint>(_bufBmp.GetPixelSpan());
        Film.CopyAndGrade(Raster.Color, dstSpan, _bufW, _bufH);

        targetCtx.ResetMatrix();
        using (var img = SKImage.FromPixels(_bufBmp.PeekPixels(), (_, _) => { }))
            targetCtx.DrawImage(img, new SKRect(0, 0, pixelW, pixelH), Pixels.Linear, _blitPaint);

        // 5. Native-resolution Skia post-FX overlay (streetlamp halos, 35m checkpoint flares, depth-tested smoke, nitro jets & speed lines)
        Overlay.Draw(targetCtx, pixelW, pixelH, Raster, Cam, Mesh3D, run, particles, attract, time);

        // Subtle Midnight Club cinematic edge vignette & warm dusk horizon bloom
        using (var vsh = SKShader.CreateRadialGradient(
            new SKPoint(pixelW * 0.5f, pixelH * 0.52f), MathF.Max(pixelW, pixelH) * 0.78f,
            [new SKColor(0, 0, 0, 0), new SKColor(10, 8, 18, 92)], [0.58f, 1f], SKShaderTileMode.Clamp))
        {
            _vignette.Shader = vsh;
            targetCtx.DrawRect(0, 0, pixelW, pixelH, _vignette);
            _vignette.Shader = null;
        }
    }

    public void Dispose()
    {
        _bufBmp?.Dispose();
        _blitPaint.Dispose();
        _vignette.Dispose();
    }
}
