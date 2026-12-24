using Racer.Core;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Render.World3D;

/// <summary>
/// Native-resolution SkiaSharp post-pass over the 3D raster buffer:
/// depth-tested streetlamp bloom, nitrous exhaust jets & radial speed lines,
/// iconic 35m golden-yellow checkpoint light flares, and 3D tire smoke/sparks.
/// </summary>
public sealed class Overlay3D
{
    /// <summary>The street plan the road was drawn from, when the graphics card drew it: effects then sit on that road.</summary>
    public CityPlan? Plan { get; set; }

    private readonly SKPaint _add = new() { IsAntialias = true, BlendMode = SKBlendMode.Plus };
    private readonly SKPaint _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Butt, StrokeJoin = SKStrokeJoin.Round, BlendMode = SKBlendMode.Plus };
    private readonly SKPaint _fill = new() { IsAntialias = true };

    public void Draw(
        SKCanvas ctx, int pixelW, int pixelH,
        Raster3D raster, ChaseCam3D cam, WorldMesh3D mesh3d,
        Run run, Particles particles, bool attract, double time)
    {
        ctx.ResetMatrix();

        // 1. Depth-tested San Diego streetlamp bloom halos (warm sodium + cool harbor halide)
        DrawStreetlampHalos(ctx, pixelW, pixelH, raster, cam, mesh3d.VisibleLamps);

        // 2. Iconic MC3 35m tall golden-yellow checkpoint light columns & shop street beacons (hidden in pure Free Roam)
        if (!attract && !run.FreeRoam) DrawBeacons(ctx, pixelW, pixelH, raster, cam, run, time);

        // 3. Depth-tested 3D tire smoke & wall-scrape spark particles
        DrawParticles3D(ctx, pixelW, pixelH, raster, cam, particles);

        // 4. Depth-tested nitrous exhaust jets & high-speed peripheral sense-of-speed lines
        DrawSpeedAndNitroFx(ctx, pixelW, pixelH, raster, cam, run, attract, time);
    }

    private static bool DepthVisible(Raster3D r, float sx, float sy, float cz, int pixelW, int pixelH, float bias = 24f)
    {
        int rx = (int)(sx * r.W / Math.Max(1, pixelW));
        int ry = (int)(sy * r.H / Math.Max(1, pixelH));
        if (rx < 0 || rx >= r.W || ry < 0 || ry >= r.H) return false;
        float bufIz = r.InvDepth[ry * r.W + rx];
        if (bufIz <= 0) return true;
        float bufZ = 1f / bufIz;
        return cz <= bufZ + bias;
    }

    private void DrawStreetlampHalos(SKCanvas ctx, int pw, int ph, Raster3D r, ChaseCam3D cam, List<SdLamp> lamps)
    {
        for (int i = 0; i < lamps.Count; i++)
        {
            var l = lamps[i];
            if (!cam.Project(l.X, l.Y, l.Z + 49.0, pw, ph, out float sx, out float sy, out float cz)) continue;
            if (sx < -60 || sx > pw + 60 || sy < -60 || sy > ph + 60) continue;
            if (!DepthVisible(r, sx, sy, cz, pw, ph, 38f)) continue;

            float scale = Math.Clamp(950f / MathF.Max(85f, cz), 0.22f, 1.85f);
            float rad = 18f * scale * (pw / 1280f);
            byte a = (byte)Math.Clamp(118f * Math.Min(1f, 900f / MathF.Max(100f, cz)), 18, 125);
            SKColor c0 = l.Kind == 0 ? new SKColor(255, 206, 120, a) : new SKColor(150, 226, 255, a);
            SKColor c1 = l.Kind == 0 ? new SKColor(255, 140, 48, 0) : new SKColor(60, 160, 255, 0);
            using var sh = SKShader.CreateRadialGradient(new SKPoint(sx, sy), rad, [c0, c1], SKShaderTileMode.Clamp);
            _add.Shader = sh;
            ctx.DrawCircle(sx, sy, rad, _add);
            _add.Shader = null;
        }
    }

    private void DrawBeacons(SKCanvas ctx, int pw, int ph, Raster3D r, ChaseCam3D cam, Run run, double time)
    {
        DrawBeaconColumn(ctx, pw, ph, r, cam, run.Car, run.Target.X, run.Target.Y,
            run.Event != null ? new SKColor(255, 224, 72) : Pixels.Color(run.Target.Color),
            isPrimary: true, time);

        if (run.Event is { } ev && run.Gate + 1 < ev.Gates!.Length)
        {
            var nxt = ev.Gates[run.Gate + 1];
            DrawBeaconColumn(ctx, pw, ph, r, cam, run.Car, nxt.X, nxt.Y, new SKColor(255, 148, 42), isPrimary: false, time);
        }

        if (run.Event == null)
        {
            foreach (var pl in Street.Places)
            {
                if (pl == run.Target) continue;
                if (Street.Distance(run.Car, pl) > 2800) continue;
                DrawBeaconColumn(ctx, pw, ph, r, cam, run.Car, pl.X, pl.Y, Pixels.Color(pl.Color), isPrimary: false, time);
            }
        }
    }

    private void DrawBeaconColumn(SKCanvas ctx, int pw, int ph, Raster3D r, ChaseCam3D cam, Car car, double wx, double wy, SKColor col, bool isPrimary, double time)
    {
        double carDist = Sim.Hypot(wx - car.X, wy - car.Y);
        if (carDist < 85.0) return;
        float nearFade = (float)Clamp((carDist - 85.0) / 95.0, 0, 1);

        double baseZ = SanDiegoMap.Current.HeightAt(wx, wy);
        double topZ = baseZ + (isPrimary ? 260.0 : 175.0); // ~35 m tall MC3 flare column
        if (!cam.Project(wx, wy, baseZ + 3.0, pw, ph, out float bx, out float by, out float cz)) return;
        if (cz > 4600f) return;
        if (!cam.Project(wx, wy, topZ, pw, ph, out float tx, out float ty, out _)) return;

        bool baseVis = DepthVisible(r, bx, by, cz, pw, ph, 48f);
        float midY = by * 0.45f + ty * 0.55f;
        bool midVis = DepthVisible(r, bx, midY, cz, pw, ph, 65f);
        if (!baseVis && !midVis) return;

        float colW = Math.Clamp((isPrimary ? 4600f : 3100f) / MathF.Max(90f, cz), 5f, 105f) * (pw / 1280f);
        float pulse = (float)(0.86 + 0.14 * Math.Sin(time * 5.2)) * nearFade;
        byte alpha = (byte)((isPrimary ? 150 : 80) * pulse * (baseVis ? 1f : 0.65f));
        if (alpha < 4) return;
        float drawBot = baseVis ? by : midY;

        using (var sh = SKShader.CreateLinearGradient(
            new SKPoint(bx, drawBot), new SKPoint(tx, ty),
            [col.WithAlpha(alpha), col.WithAlpha((byte)(alpha * 0.45f)), col.WithAlpha(0)],
            [0f, 0.48f, 1f], SKShaderTileMode.Clamp))
        {
            _add.Shader = sh;
            ctx.DrawRect(SKRect.Create(bx - colW * 0.5f, ty, colW, MathF.Max(8f, drawBot - ty)), _add);
            ctx.DrawRect(SKRect.Create(bx - colW * 0.16f, ty, colW * 0.32f, MathF.Max(8f, drawBot - ty)), _add);
            _add.Shader = null;
        }

        if (baseVis)
        {
            float baseRad = colW * 1.45f;
            using (var gsh = SKShader.CreateRadialGradient(new SKPoint(bx, by), baseRad, [col.WithAlpha((byte)(alpha * 1.15f)), col.WithAlpha(0)], SKShaderTileMode.Clamp))
            {
                _add.Shader = gsh;
                ctx.DrawOval(bx, by, baseRad, baseRad * 0.32f, _add);
                _add.Shader = null;
            }
        }
    }

    private void DrawParticles3D(SKCanvas ctx, int pw, int ph, Raster3D r, ChaseCam3D cam, Particles p)
    {
        for (int i = 0; i < p.N; i++)
        {
            double pz = SanDiegoMap.Current.HeightAt(p.X[i], p.Y[i]) + p.Z[i] + 2.0;
            if (!cam.Project(p.X[i], p.Y[i], pz, pw, ph, out float sx, out float sy, out float cz)) continue;
            if (cz > 1600f) continue;
            // Depth-test against car & buildings so rear tire smoke never draws on top of the car bodywork!
            if (!DepthVisible(r, sx, sy, cz, pw, ph, 6f)) continue;
            float t = Math.Clamp(p.Life[i] / MathF.Max(0.01f, p.MaxLife[i]), 0f, 1f);
            float rad = Math.Clamp((p.Size[i] * 340f) / MathF.Max(32f, cz), 2f, 28f) * (pw / 1280f);
            var c = p.Col[i];
            if (p.Kind[i] == 1)
            {
                _add.Color = c.WithAlpha((byte)(235 * t));
                ctx.DrawCircle(sx, sy, MathF.Max(1.8f, rad * 0.42f), _add);
            }
            else if (p.Kind[i] == 2)
            {
                // Customization exhaust flame particles: crisp additive amber/orange glow
                using var sh = SKShader.CreateRadialGradient(new SKPoint(sx, sy), MathF.Max(3f, rad * 0.65f),
                    [c.WithAlpha((byte)(210 * t)), new SKColor(255, 110, 24, 0)], SKShaderTileMode.Clamp);
                _add.Shader = sh;
                ctx.DrawCircle(sx, sy, MathF.Max(3f, rad * 0.65f), _add);
                _add.Shader = null;
            }
            else
            {
                // Soft radial tire-smoke puff instead of a flat translucent disc
                using var sh = SKShader.CreateRadialGradient(new SKPoint(sx, sy), rad,
                    [c.WithAlpha((byte)(74 * t)), c.WithAlpha(0)], SKShaderTileMode.Clamp);
                _fill.Shader = sh;
                ctx.DrawCircle(sx, sy, rad, _fill);
                _fill.Shader = null;
            }
        }
    }

    private void DrawSpeedAndNitroFx(SKCanvas ctx, int pw, int ph, Raster3D r, ChaseCam3D cam, Run run, bool attract, double time)
    {
        var car = run.Car;
        double ws = Catalog.WorldScale;
        double halfLen = car.Spec.Sx * ws * 0.48;
        double halfWid = car.Spec.Sy * ws * 0.34;
        double ca = Math.Cos(car.A), sa = Math.Sin(car.A);

        if (car.NitroT > 0.04)
        {
            double roadZ = Plan != null ? Plan.RoadZ(car.X / CityPlan.UnitsPerMetre, car.Y / CityPlan.UnitsPerMetre) * CityPlan.UnitsPerMetre
                : run.World.SanDiego is { } sdN ? sdN.RoadSurfaceZ(car.X, car.Y) : car.GroundZ + 0.80;
            double exZ = roadZ + car.Z + car.Spec.Sz * ws * 0.16;
            double exLen = halfLen + 1.4;
            bool singlePipe = car.Spec.Sy < 14.5;
            if (singlePipe)
            {
                double off = -halfWid * 0.56;
                DrawNitroFlame(ctx, pw, ph, r, cam, car.X - ca * exLen - sa * off, car.Y - sa * exLen + ca * off, exZ, (float)car.NitroT, time);
            }
            else
            {
                double exOff = halfWid * 0.54;
                DrawNitroFlame(ctx, pw, ph, r, cam, car.X - ca * exLen - sa * exOff, car.Y - sa * exLen + ca * exOff, exZ, (float)car.NitroT, time);
                DrawNitroFlame(ctx, pw, ph, r, cam, car.X - ca * exLen + sa * exOff, car.Y - sa * exLen - ca * exOff, exZ, (float)car.NitroT, time + 1.3);
            }
        }

        double speedMph = car.Speed / ForzaPhysics.MphToUnitsPerSec;
        float streakAmt = attract ? 0f : (float)Clamp((speedMph - 115.0) / 85.0 + car.NitroT * 0.75, 0, 1);
        if (streakAmt > 0.04f) DrawSpeedLines(ctx, pw, ph, streakAmt, car.NitroOn, time);
    }

    private void DrawNitroFlame(SKCanvas ctx, int pw, int ph, Raster3D r, ChaseCam3D cam, double wx, double wy, double wz, float intensity, double time)
    {
        if (!cam.Project(wx, wy, wz, pw, ph, out float sx, out float sy, out float cz)) return;
        if (!DepthVisible(r, sx, sy, cz, pw, ph, 10f)) return;
        float flicker = (float)(0.84 + 0.28 * Math.Sin(time * 58.0));
        float rad = Math.Clamp((380f / MathF.Max(24f, cz)) * intensity * flicker, 3.5f, 20f) * (pw / 1280f);
        using var sh = SKShader.CreateRadialGradient(new SKPoint(sx, sy), rad,
            [new SKColor(230, 250, 255, 240), new SKColor(68, 175, 255, 175), new SKColor(255, 128, 36, 0)],
            [0f, 0.42f, 1f], SKShaderTileMode.Clamp);
        _add.Shader = sh;
        ctx.DrawOval(sx, sy, rad * 0.72f, rad * 0.92f, _add);
        _add.Shader = null;
    }

    private void DrawSpeedLines(SKCanvas ctx, int pw, int ph, float amount, bool nitro, double time)
    {
        float cx = pw * 0.5f, cy = ph * 0.46f;
        float maxR = MathF.Sqrt(cx * cx + cy * cy);
        int lines = 26;
        for (int i = 0; i < lines; i++)
        {
            float ang = (float)(i * (Math.Tau / lines) + Math.Sin(i * 12.7) * 0.08);
            float phase = (float)((time * (nitro ? 5.5 : 3.2) + i * 0.37) % 1.0);
            float r0 = maxR * (0.58f + phase * 0.24f);
            float r1 = maxR * (0.76f + phase * 0.30f);
            float ca = MathF.Cos(ang), sa = MathF.Sin(ang);
            byte a = (byte)(amount * (nitro ? 96f : 56f) * (1f - MathF.Abs(phase - 0.5f) * 1.8f));
            if (a < 6) continue;
            _stroke.Color = nitro ? new SKColor(120, 210, 255, a) : new SKColor(255, 224, 180, a);
            _stroke.StrokeWidth = (nitro ? 2.4f : 1.5f) * (pw / 1280f);
            ctx.DrawLine(cx + ca * r0, cy + sa * r0, cx + ca * r1, cy + sa * r1, _stroke);
        }
    }
}
