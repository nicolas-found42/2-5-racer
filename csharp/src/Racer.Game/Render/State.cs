using SkiaSharp;

namespace Racer.Game.Render;

/// <summary>Camera: position, heading and the affine matrix from world to screen (js/state.js cam).</summary>
public sealed class Cam
{
    public double X, Y, Ang = -Math.PI / 2, Lx, Ly, Shake, Sx, Sy;
    public bool Fixed, Tight;
    public double A = 1, B, C, D = 1, E, F, Cs = 1, Sn, Phi, Fx, Fy;
    public double? Dir;
}

/// <summary>Particles (puffs of smoke, chips of debris) in parallel arrays.</summary>
public sealed class Particles
{
    public const int Max = 420;
    public int N;
    public readonly float[] X = new float[Max], Y = new float[Max], Z = new float[Max], Vx = new float[Max], Vy = new float[Max], Vz = new float[Max];
    public readonly float[] Life = new float[Max], MaxLife = new float[Max], Size = new float[Max], Grow = new float[Max];
    public readonly SKColor[] Col = new SKColor[Max];
    public readonly byte[] Kind = new byte[Max];
}

/// <summary>A prop knocked over by the car, tumbling away.</summary>
public sealed class Debris
{
    public int Model;
    public double X, Y, Z, Vx, Vy, Vz, Rot, W, Life;
}

/// <summary>The size of the picture and the layers drawn into it (js/state.js V).</summary>
public sealed class View
{
    public int W = 320, H = 480, K = 2, Ay, PixelW, PixelH;
    public double Quality = 1, ZoomH, Scale;
    public bool Portrait;
    public long Frame;
}
