using Racer.Core;
using Racer.Game.Render.World3D;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Render;

/// <summary>
/// Draws one frame of the street: uses the 3D perspective San Diego renderer when driving in San Diego,
/// and preserves the classic sprite-stacking renderer for legacy worlds.
/// </summary>
public sealed partial class Renderer : IDisposable
{
    public readonly View V = new();
    public readonly Cam Cam = new();
    public readonly WorldRenderer3D World3D = new();
    public readonly Particles P = new();
    public readonly List<Debris> Debris = [];
    public readonly GroundCache Ground = new();
    public readonly MeshStore Meshes;
    public readonly Random Rng = new();
    public SKBitmap Frame = null!;
    public SKCanvas Ctx = null!;
    private SKBitmap _shadow = null!, _light = null!;
    private SKCanvas _shadowCtx = null!, _lightCtx = null!;
    private Baked[] _bakes = [];
    private WorldData? _bakedFor;
    private readonly SKPaint _plain = new() { IsAntialias = false };

    /// <summary>The boxes of the driving display, as fractions of the window. Street signs keep clear of them.</summary>
    public readonly List<SKRect> Plates = [];
    /// <summary>The cosmetic parts the player's car wears, by car id; null for a stock car.</summary>
    public Func<string, CarLook?>? PlayerLook;
    public Renderer(MeshStore meshes) { Meshes = meshes; }

    public void ResizeView(double width, double height, double dpr)
    {
        bool portrait = height >= width;
        double targetH = V.ZoomH != 0 ? V.ZoomH : portrait ? 480 : (height < 520 ? 304 : 468); // game pixels of height shown: lower is closer in
        int k = Math.Max(1, (int)RoundHalfUp(height / targetH * dpr));
        // One logical pixel of overscan on each edge allows subpixel camera motion.
        int W = (int)Math.Ceiling(width * dpr / k) + 2, H = (int)Math.Ceiling(height * dpr / k) + 2;
        while ((long)W * H > 700000) { k++; W = (int)Math.Ceiling(width * dpr / k) + 2; H = (int)Math.Ceiling(height * dpr / k) + 2; }
        V.K = k; V.W = W; V.H = H; V.Portrait = portrait;
        V.Ay = (int)RoundHalfUp(H * 0.7);
        V.PixelW = (int)RoundHalfUp(width * dpr); V.PixelH = (int)RoundHalfUp(height * dpr);
        Ctx?.Dispose(); Frame?.Dispose(); _shadowCtx?.Dispose(); _shadow?.Dispose(); _lightCtx?.Dispose(); _light?.Dispose();
        Frame = Pixels.Make(V.PixelW, V.PixelH); Ctx = new SKCanvas(Frame);
        _shadow = Pixels.Make(W, H); _shadowCtx = new SKCanvas(_shadow);
        _light = Pixels.Make(W, H); _lightCtx = new SKCanvas(_light);
        V.Scale = k / dpr;
    }

    /// <summary>Bake every prop and building into angle atlases. Call once after the world is built.</summary>
    public void BakeWorld(WorldData world)
    {
        _bakes = world.Models.Select(Stack.Bake).ToArray();
        _bakedFor = world;
    }

    public Baked BakeOf(int model) => _bakes[model];

    // ----- camera -----
    public void UpdateCam(Run run, double dt, bool snap)
    {
        if (run.World.SanDiego != null)
        {
            World3D.UpdateCamera(run.World, run, Cam, dt, false, snap, V.PixelW, V.PixelH);
            Cam.Shake = Math.Max(0, Cam.Shake - dt * 3.2);
            return;
        }
        var car = run.Car; var cam = Cam;
        double tgt, rate;
        bool moving = car.Speed > 28 && car.Vf > 0;
        double va = moving ? Math.Atan2(car.Vy, car.Vx) : car.A;
        if (cam.Fixed)
        {
            // fixed view: north stays up. When the car swings round to a new direction the picture leans into the turn,
            // up to 10 degrees, then settles back as the car holds its new line. Small steering moves do nothing.
            if (cam.Dir == null || snap) cam.Dir = va;
            cam.Dir += AngDiff(va, cam.Dir.Value) * Math.Min(1, dt * 0.75);
            double d = AngDiff(va, cam.Dir.Value), lean = Sign(d) * Clamp((Math.Abs(d) - 0.1) * 0.3, 0, 0.175);
            tgt = -Math.PI / 2 + (moving ? lean : 0); rate = 2.4;
        }
        else
        {
            tgt = car.A + AngDiff(va, car.A) * (cam.Tight ? .1 : .6);
            rate = cam.Tight ? 10 : 5;
        }
        double err = AngDiff(tgt, cam.Ang);
        cam.Ang += err * (snap ? 1 : Math.Min(1, dt * rate));
        // never look more than about a quarter turn away from where the car is going
        if (!cam.Fixed && moving)
        {
            double off = AngDiff(cam.Ang, va), lim = 1.4;
            if (Math.Abs(off) > lim) cam.Ang = va + Sign(off) * (lim + (Math.Abs(off) - lim) * Math.Max(0, 1 - dt * 5));
        }
        double tx, ty;
        if (cam.Fixed)
        {
            // the car sits on the side of the screen it is coming from, so most of the picture is road ahead
            double f = Clamp(car.Speed / 140, 0, 1) * (car.Vf < 0 ? 0 : 1), phi = -Math.PI / 2 - cam.Ang, cs = Math.Cos(phi), sn = Math.Sin(phi);
            double ux = Math.Cos(va), uy = Math.Sin(va), dsx = cs * ux - sn * uy, dsy = sn * ux + cs * uy; // travel direction on screen
            double u = dsx * f * V.W * 0.09, v = ((V.Ay - V.H / 2.0) + dsy * f * V.H * 0.08) / Stack.Sq;
            tx = cs * u + sn * v; ty = -sn * u + cs * v;
        }
        else { double la = V.Portrait ? 0.16 : 0.24; tx = car.Vx * la; ty = car.Vy * la; }
        double lr = cam.Fixed ? 1.6 : 2.2;
        cam.Lx += (tx - cam.Lx) * (snap ? 1 : Math.Min(1, dt * lr)); cam.Ly += (ty - cam.Ly) * (snap ? 1 : Math.Min(1, dt * lr));
        cam.X = car.X + cam.Lx; cam.Y = car.Y + cam.Ly;
        cam.Shake = Math.Max(0, cam.Shake - dt * 3.2);
        double bump = car.Bump * 0.9;
        double sh = cam.Shake * cam.Shake * 7 + bump;
        cam.Sx = (Rng.NextDouble() - 0.5) * sh; cam.Sy = (Rng.NextDouble() - 0.5) * sh;
    }

    private void CamMatrix()
    {
        var cam = Cam;
        double phi = -Math.PI / 2 - cam.Ang;
        if (cam.Fixed && Math.Abs(phi) < 0.004) phi = 0; // dead level: no slow shearing of the ground while the lean settles
        double cs = Math.Cos(phi), sn = Math.Sin(phi);
        cam.Cs = cs; cam.Sn = sn; cam.Phi = phi;
        cam.A = cs; cam.C = -sn; cam.B = sn * Stack.Sq; cam.D = cs * Stack.Sq;
        double e = V.W / 2.0 + cam.Sx - (cam.A * cam.X + cam.C * cam.Y), f = V.Ay + cam.Sy - (cam.B * cam.X + cam.D * cam.Y);
        // Keep world and scenery aligned, applying the remainder in physical pixels.
        cam.E = RoundHalfUp(e); cam.F = RoundHalfUp(f);
        cam.Fx = e - cam.E; cam.Fy = f - cam.F;
    }

    public double ScrX(double x, double y) => Cam.A * x + Cam.C * y + Cam.E;
    public double ScrY(double x, double y) => Cam.B * x + Cam.D * y + Cam.F;

    public void Dispose()
    {
        World3D.Dispose();
        Ctx?.Dispose(); Frame?.Dispose(); _shadowCtx?.Dispose(); _shadow?.Dispose(); _lightCtx?.Dispose(); _light?.Dispose();
    }
}
