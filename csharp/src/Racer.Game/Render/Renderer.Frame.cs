using Racer.Core;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Render;

public sealed partial class Renderer
{
    // Night in Port Sol: ambient colour multiplied over the picture, with lights added to it.
    private static readonly int[] Amb = [203, 197, 232];
    private const double Dark = .32;
    private static readonly double[] GlowTint = [255, 160, 113, .08];
    private static readonly (string Name, int Radius, int Lift)[] Glows =
    [
        ("lamp", 60, 16), ("lantern", 36, 8), ("vending", 40, 7), ("cabin", 46, 6), ("cottage", 46, 6), ("sauna", 36, 5), ("villa", 50, 8),
        ("farm", 46, 6), ("church", 50, 8), ("hut", 36, 5), ("kasbah", 46, 7), ("ktower", 40, 10), ("minka", 50, 6), ("shop", 50, 8),
        ("pagoda", 50, 12), ("chapel", 46, 7), ("gazebo", 44, 8), ("service", 54, 8),
    ];

    private enum Kind { Prop, Player, Rival, Debris }
    private struct Item { public Kind Kind; public int Index; public double X, Y; public float Key; }
    private readonly List<Item> _items = new(4200);
    private readonly SKPaint _alpha = new() { IsAntialias = false };
    private readonly SKPaint _multiply = new() { IsAntialias = false, BlendMode = SKBlendMode.Multiply };
    private readonly SKPaint _plus = new() { IsAntialias = false, BlendMode = SKBlendMode.Plus };

    private SKPaint Alpha(double a) { _alpha.Color = new SKColor(255, 255, 255, (byte)Math.Round(Clamp(a, 0, 1) * 255)); return _alpha; }

    private void SetBase()
    {
        Ctx.SetMatrix(new SKMatrix(V.K, 0, (float)RoundHalfUp((Cam.Fx - 1) * V.K), 0, V.K, (float)RoundHalfUp((Cam.Fy - 1) * V.K), 0, 0, 1));
    }

    /// <summary>Draw the whole picture into <see cref="Frame"/>. Navigation overlays are drawn by the caller-supplied hooks.</summary>
    public void RenderFrame(WorldData world, Run run, bool attract, double dt)
    {
        V.Frame++;
        if (world.SanDiego != null)
        {
            World3D.Render(Ctx, V.PixelW, V.PixelH, world, run, Cam, V, Meshes, PlayerLook, P, attract, dt);
            return;
        }
        if (_bakedFor != world) BakeWorld(world);
        var ctx = Ctx; int W = V.W, H = V.H; var cam = Cam;
        CamMatrix();
        SetBase();
        using (var fill = new SKPaint { Color = Pixels.Color(0x263954), IsAntialias = false }) ctx.DrawRect(0, 0, W, H, fill);
        // --- ground ---
        double cyS = (H / 2.0 - V.Ay) / Stack.Sq;
        double wcx = cam.X + cam.Sn * cyS, wcy = cam.Y + cam.Cs * cyS;
        double vr = Sim.Hypot(W / 2.0, H / 2.0 / Stack.Sq) + 4;
        int cs = GroundCache.Cs;
        int c0x = (int)Math.Floor((wcx - vr) / cs), c1x = (int)Math.Floor((wcx + vr) / cs), c0y = (int)Math.Floor((wcy - vr) / cs), c1y = (int)Math.Floor((wcy + vr) / cs);
        ctx.Concat(new SKMatrix((float)cam.A, (float)cam.C, (float)cam.E, (float)cam.B, (float)cam.D, (float)cam.F, 0, 0, 1));
        double half = cs / 2.0, cr = cs * 0.72;
        for (int cy = c0y; cy <= c1y; cy++)
            for (int cx = c0x; cx <= c1x; cx++)
            {
                double mx = cx * cs + half, my = cy * cs + half, sx = ScrX(mx, my), sy = ScrY(mx, my);
                if (sx < -cr || sx > W + cr || sy < -cr || sy > H + cr) continue;
                var ch = Ground.Get(cx, cy);
                ch.Used = V.Frame;
                ctx.DrawImage(ch.Image, ch.X0, ch.Y0, Pixels.Nearest, _plain);
            }
        if (!attract) NavDraw.Markers(ctx, run);
        SetBase();
        if ((V.Frame & 127) == 0) Ground.Trim(260);
        // --- gather sprites ---
        int gc = world.Gc;
        int gx0 = Math.Max(0, (int)Math.Floor((wcx - vr - 40 - world.Gx0) / gc)), gx1 = Math.Min(world.Ggw - 1, (int)Math.Floor((wcx + vr + 40 - world.Gx0) / gc));
        int gy0 = Math.Max(0, (int)Math.Floor((wcy - vr - 40 - world.Gy0) / gc)), gy1 = Math.Min(world.Ggh - 1, (int)Math.Floor((wcy + vr + 40 - world.Gy0) / gc));
        _items.Clear();
        for (int gy = gy0; gy <= gy1; gy++)
            for (int gx = gx0; gx <= gx1; gx++)
            {
                int c = gy * world.Ggw + gx;
                for (int j = world.GStart[c]; j < world.GStart[c + 1]; j++)
                {
                    int o = world.GItems[j];
                    if (world.Om[o] < 0 || (world.Ofl[o] & WorldData.ObGone) != 0) continue;
                    double sx = ScrX(world.Ox[o], world.Oy[o]), sy = ScrY(world.Ox[o], world.Oy[o]);
                    var b = _bakes[world.Om[o]];
                    if (sx < -b.Ax || sx > W + b.Ax || sy < -12 || sy > H + b.Ay) continue;
                    if (_items.Count >= 4000) break;
                    _items.Add(new Item { Kind = Kind.Prop, Index = o, X = sx, Y = sy, Key = (float)sy });
                }
            }
        int nObj = _items.Count;
        // dynamic things: the car, the rivals, debris
        var car = run.Car;
        double csx = ScrX(car.X, car.Y), csy = ScrY(car.X, car.Y);
        _items.Add(new Item { Kind = Kind.Player, X = csx, Y = csy, Key = (float)(csy + 3) });
        for (int j = 0; j < run.Rivals.Count; j++)
        {
            var r = run.Rivals[j]; double x = ScrX(r.X, r.Y), y = ScrY(r.X, r.Y);
            if (x < -32 || x > W + 32 || y < -32 || y > H + 32) continue;
            _items.Add(new Item { Kind = Kind.Rival, Index = j, X = x, Y = y, Key = (float)(y + 3) });
        }
        for (int i = 0; i < Debris.Count; i++) { var d = Debris[i]; double y = ScrY(d.X, d.Y); _items.Add(new Item { Kind = Kind.Debris, Index = i, X = ScrX(d.X, d.Y), Y = y, Key = (float)y }); }
        // A stable sort keeps the draw order of things at the same depth.
        var order = Enumerable.Range(0, _items.Count).OrderBy(i => _items[i].Key).ToArray();
        // --- shadows ---
        double dark = Dark;
        var carMesh = Meshes.Get(car.Spec.Id);
        var carModel = CarModel.Get(car.Spec.Id, car.PaintIndex);
        var playerLook = PlayerLook?.Invoke(car.Spec.Id);
        if (carMesh != null) (carMesh, carModel) = CarKit.Resolve(carMesh, carModel, playerLook);
        if (V.Quality > 0)
        {
            var sh = _shadowCtx; sh.ResetMatrix(); sh.Clear(SKColors.Transparent);
            for (int i = 0; i < nObj; i++) { var it = _items[i]; Stack.DrawBakedShadow(sh, _bakes[world.Om[it.Index]], it.X, it.Y, world.Orot[it.Index] + cam.Phi, _plain); }
            foreach (var d in Debris) Stack.DrawBakedShadow(sh, _bakes[d.Model], ScrX(d.X, d.Y) + d.Z * Stack.ShDx, ScrY(d.X, d.Y) + d.Z * Stack.ShDy, d.Rot + cam.Phi, _plain);
            foreach (var r in run.Rivals)
            {
                var rm = Meshes.Get(r.CarId);
                if (rm != null) Stack.DrawShadowLive(sh, CarModel.Get(r.CarId, r.Paint), rm, ScrX(r.X, r.Y), ScrY(r.X, r.Y), r.A + cam.Phi, 0, Catalog.WorldScale, _plain);
            }
            if (car.Sink < 0.2 && carMesh != null) Stack.DrawShadowLive(sh, carModel, carMesh, csx, csy, car.A + cam.Phi, car.Z, Catalog.WorldScale, _plain);
            using var img = Wrap(_shadow);
            ctx.DrawImage(img, 0, 0, Pixels.Nearest, Alpha(dark != 0 ? .16 : .3));
        }
        // Underglow sits on the road under the car, over its shadow and before the car itself.
        if (carMesh != null && car.Sink < 0.2 && carModel.Shade is { } carShade && carShade.Neon >= 0)
            DrawPlayerUnderglow(ctx, csx, csy, carModel, playerLook, carShade.Neon, V.Frame / 60.0);
        // --- sprites back to front ---
        Stack.Placed? playerLayer = null;
        foreach (int q in order)
        {
            var it = _items[q];
            switch (it.Kind)
            {
                case Kind.Prop:
                    Stack.DrawBaked(ctx, _bakes[world.Om[it.Index]], it.X, it.Y, world.Orot[it.Index] + cam.Phi, _plain);
                    break;
                case Kind.Player:
                    if (car.Sink > 0.2 || carMesh == null) break;
                    int jig = car.Bump > 0.2 && (V.Frame & 2) != 0 ? 1 : 0;
                    var opts = new ProjectOptions { Roll = car.Roll, Pitch = car.Pitch + (car.Air ? Clamp(car.Vz / 900, -0.12, 0.12) : 0), Spread = 1 - car.Squash * 0.25, Dark = dark };
                    playerLayer = Stack.DrawLive(ctx, carModel, carMesh, it.X, it.Y - car.Z - jig, car.A + cam.Phi, opts, true, true);
                    break;
                case Kind.Rival:
                    var r = run.Rivals[it.Index]; var rm = Meshes.Get(r.CarId);
                    if (rm != null) Stack.DrawLive(ctx, CarModel.Get(r.CarId, r.Paint), rm, it.X, it.Y, r.A + cam.Phi, new ProjectOptions { Dark = dark });
                    break;
                case Kind.Debris:
                    var db = Debris[it.Index];
                    if (db.Life < 0.5 && (V.Frame & 1) != 0) break;
                    Stack.DrawBaked(ctx, _bakes[db.Model], it.X, it.Y - db.Z, db.Rot + cam.Phi, _plain);
                    break;
            }
        }
        DrawParticles(ctx);
        // the car shows faintly through whatever stands in front of it
        if (playerLayer is { } pl && car.Sink < 0.2)
        {
            using var img = SKImage.FromBitmap(Stack.Captured!);
            ctx.DrawImage(img, SKRect.Create((float)pl.X, (float)pl.Y, (float)pl.Size, (float)pl.Size), Pixels.Nearest, Alpha(0.3));
        }
        // --- light ---
        DrawLights(world, run, nObj, csx, csy);
        if (!attract) NavDraw.Signs(ctx, run, ScrX, ScrY, Plates.ConvertAll(r => new SKRect(r.Left * V.PixelW, r.Top * V.PixelH, r.Right * V.PixelW, r.Bottom * V.PixelH)));
    }

    private (string Name, int Radius, int Lift)? ModelGlow(SceneryModel m)
    {
        foreach (var g in Glows) if (m.Name.StartsWith(g.Name, StringComparison.Ordinal)) return g;
        return null;
    }

    private void DrawLights(WorldData world, Run run, int nObj, double csx, double csy)
    {
        var ctx = Ctx; var cam = Cam; var car = run.Car; int W = V.W, H = V.H;
        var lx = _lightCtx;
        lx.ResetMatrix();
        lx.Clear(new SKColor((byte)Amb[0], (byte)Amb[1], (byte)Amb[2]));
        var gs = Lights.Glow;
        for (int i = 0; i < nObj; i++)
        {
            var it = _items[i];
            var g = ModelGlow(world.Models[world.Om[it.Index]]); if (g == null) continue;
            int r = g.Value.Radius;
            lx.DrawImage(gs, SKRect.Create((float)(it.X - r), (float)(it.Y - g.Value.Lift - r * 0.8), r * 2, (float)(r * 1.6)), Pixels.Linear, PlusAlpha(0.8));
        }
        // headlights lie on the ground
        double cs = Math.Cos(car.A), sn = Math.Sin(car.A);
        lx.SetMatrix(new SKMatrix((float)(cam.A * cs + cam.C * sn), (float)(-cam.A * sn + cam.C * cs), (float)csx, (float)(cam.B * cs + cam.D * sn), (float)(-cam.B * sn + cam.D * cs), (float)csy, 0, 0, 1));
        lx.DrawImage(Lights.Cone, 8, -100, Pixels.Linear, PlusAlpha(1));
        lx.ResetMatrix();
        lx.DrawImage(gs, SKRect.Create((float)csx - 40, (float)csy - 36, 80, 64), Pixels.Linear, PlusAlpha(0.55));
        if (car.Brk > 0.1)
        {
            using var red = new SKPaint { Color = new SKColor(255, 48, 32, 128), BlendMode = SKBlendMode.Plus, IsAntialias = true };
            lx.DrawCircle((float)(csx - Math.Cos(car.A + cam.Phi) * 16), (float)(csy - Math.Sin(car.A + cam.Phi) * 16 * Stack.Sq), 14, red);
        }
        using (var img = Wrap(_light)) ctx.DrawImage(img, 0, 0, Pixels.Nearest, _multiply);
        using var glow = new SKPaint
        {
            IsAntialias = false,
            Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(W, (float)(H * 0.6)),
                [new SKColor((byte)GlowTint[0], (byte)GlowTint[1], (byte)GlowTint[2], Pixels.Clamp8(GlowTint[3] * 255)), new SKColor(255, 120, 60, 0)], SKShaderTileMode.Clamp),
        };
        ctx.DrawRect(0, 0, W, H, glow);
    }

    private SKPaint PlusAlpha(double a) { _plus.Color = new SKColor(255, 255, 255, Pixels.Clamp8(a * 255)); return _plus; }

    /// <summary>An image over a bitmap's pixels without copying them. Dispose before the bitmap changes.</summary>
    private static SKImage Wrap(SKBitmap b) => SKImage.FromPixels(b.PeekPixels(), (_, _) => { });
}
