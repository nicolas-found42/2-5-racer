using System.Runtime.InteropServices;
using Racer.Core;
using Racer.Game.Render.Gpu;
using SkiaSharp;

namespace Racer.Game.Render.World3D;

/// <summary>
/// Orchestrates the 3D perspective world pass. On a graphics card: ChaseCam3D -> GpuView -> film grade -> Overlay3D. Without one:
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

    /// <summary>The graphics card's picture, or null where there is none and the software renderer draws instead.</summary>
    private GpuView? _gpu;

    public bool OnGraphicsCard => GpuCity.Shared != null;

    private SKBitmap? _bufBmp;
    private int _bufW, _bufH;
    private readonly SKPaint _blitPaint = new() { IsAntialias = false };
    private readonly SKPaint _vignette = new() { IsAntialias = false };

    public void Reset() { Cam.Reset(); _gpu?.Cut(); }

    /// <summary>
    /// Let a slow graphics card draw fewer pixels. Only the game's window asks for this: captures and tests must not depend on how busy the
    /// computer is.
    /// </summary>
    public bool FitToFrame { get; set; }
    private double _gpuMs = 10, _share = 1;
    private int _settle;
    private const double SlowMs = 13.0, FastMs = 7.5, LeastShare = 0.3;
    private const int SettleFrames = 45;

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
        if (_gpu == null && GpuCity.Shared is { } city) _gpu = new GpuView(city);
        if (_gpu != null) { RenderGpu(_gpu, targetCtx, pixelW, pixelH, world, run, legacyCam, view, meshes, playerLook, particles, attract, dt); return; }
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

    /// <summary>The graphics card draws at the window's own size, up to about the pixels of a 1920x1200 screen.</summary>
    private static (int W, int H) GpuSize(int w, int h, double quality, double share)
    {
        double most = (quality > 0.5 ? 2_304_000 : 1_300_000) * share, s = Math.Min(1, Math.Sqrt(most / ((double)w * h)));
        return (Math.Max(16, (int)Math.Round(w * s)), Math.Max(16, (int)Math.Round(h * s)));
    }

    /// <summary>Follow the card's own time per frame. Each change of size costs a frame of sharpness, so the steps are few and far apart.</summary>
    private void Fit(double ms)
    {
        if (!FitToFrame) return;
        if (_settle > 0) { if (--_settle == 0) _gpuMs = ms; return; } // a card that was idle starts slowly
        _gpuMs += (ms - _gpuMs) * 0.05;
        double share = _gpuMs > SlowMs ? Math.Max(LeastShare, _share * 0.85) : _gpuMs < FastMs ? Math.Min(1, _share * 1.15) : _share;
        if (share == _share) return;
        (_share, _settle, _gpuMs) = (share, SettleFrames, (SlowMs + FastMs) / 2);
    }

    private void RenderGpu(
        GpuView gpu, SKCanvas target, int pixelW, int pixelH, WorldData world, Run run, Cam legacyCam, View view,
        MeshStore meshes, Func<string, CarLook?>? playerLook, Particles particles, bool attract, double dt)
    {
        var (w, h) = GpuSize(pixelW, pixelH, view.Quality, _share);
        if (_bufBmp == null || _bufW != w || _bufH != h)
        {
            _bufBmp?.Dispose();
            _bufBmp = Pixels.Make(w, h); (_bufW, _bufH) = (w, h);
        }
        if (attract) Cam.Update(world, run, legacyCam, dt, true, false, pixelW, pixelH);

        double time = view.Frame / 60.0;
        var car = run.Car;
        gpu.BeginCars();
        if (meshes.Get(car.Spec.Id) is { } mesh && car.Sink < 0.2)
        {
            var (carMesh, model) = CarKit.Resolve(mesh, CarModel.Get(car.Spec.Id, car.PaintIndex), playerLook?.Invoke(car.Spec.Id));
            Place(gpu, carMesh, model, car.X, car.Y, car.Z, car.A, car.Pitch - car.SlopePitch, car.Roll - car.SlopeRoll, car.WheelSpin, car.WheelSteer, car.Brk, true);
        }
        Span<double> spin = stackalloc double[4];
        foreach (var rv in run.Rivals)
        {
            if (meshes.Get(rv.CarId) is not { } rivalMesh) continue;
            var (pitch, roll) = world.SanDiego is { } sd ? sd.SlopeAt(rv.X, rv.Y, rv.A) : (0.0, 0.0);
            spin.Fill(rv.WheelSpin);
            Place(gpu, rivalMesh, CarModel.Get(rv.CarId, rv.Paint), rv.X, rv.Y, 0, rv.A, pitch, roll, spin, rv.WheelSteer, 0, false);
        }

        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        gpu.Render(Cam, _bufBmp, Raster, time);
        Fit(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        if (Film.IsActive) { var px = MemoryMarshal.Cast<byte, uint>(_bufBmp.GetPixelSpan()); Film.CopyAndGrade(px, px, w, h); }
        target.ResetMatrix();
        using (var img = SKImage.FromPixels(_bufBmp.PeekPixels(), (_, _) => { }))
            target.DrawImage(img, new SKRect(0, 0, pixelW, pixelH), Pixels.Linear, _blitPaint);
        Mesh3D.VisibleLamps.Clear(); // the street lamps' glow is already in the picture
        Overlay.Plan = gpu.City.Plan;
        Overlay.Draw(target, pixelW, pixelH, Raster, Cam, Mesh3D, run, particles, attract, time);
    }

    /// <summary>Adds a car to the frame, standing on the drawn road at its place.</summary>
    private static void Place(GpuView gpu, CarMeshData mesh, CarModel model, double x, double y, double lift, double heading, double pitch, double roll, ReadOnlySpan<double> spin, double steer, double brake, bool near)
    {
        var (corners, hubX, hubY, hubZ) = CarRaster3D.InspectWheelRig(model, mesh, CarFit.For(model.Spec.Id));
        ref var pose = ref gpu.NextCar();
        pose.Skin = gpu.City.Skin(mesh, model, corners, near);
        pose.Finish = model.Shade?.Finish ?? 0; pose.Neon = model.Shade?.Neon ?? -1; pose.Brake = (float)Math.Clamp(brake, 0, 1);
        pose.Place(model, hubX, hubY, hubZ, x, y, gpu.City.Plan.RoadZ(x / 7.5, y / 7.5) * 7.5 + lift, heading, pitch, roll, spin, steer);
    }

    public void Dispose()
    {
        _gpu?.Dispose();
        _bufBmp?.Dispose();
        _blitPaint.Dispose();
        _vignette.Dispose();
    }
}
