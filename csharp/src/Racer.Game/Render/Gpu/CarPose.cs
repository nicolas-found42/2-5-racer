using System.Numerics;
using System.Runtime.CompilerServices;
using Racer.Core;

namespace Racer.Game.Render.Gpu;

/// <summary>Three rows that turn a point in a mesh into metres in the world, for the body and each of the four wheels.</summary>
[InlineArray(15)]
public struct CarRows { private Vector4 _row; }

/// <summary>One car for one frame: what it looks like, where it is, and its lights.</summary>
public struct CarPose
{
    internal GpuCity.CarParts Skin;
    public CarRows Rows;
    /// <summary>The paint finish, for the shader's angle-dependent colours.</summary>
    public int Finish;
    /// <summary>Underglow colour, or -1.</summary>
    public int Neon;
    public float Brake;
    /// <summary>The car's own axes in the world, its middle at road level, and half its size, in metres.</summary>
    public Vector3 Base, Fwd, Right, Up, Half;

    /// <summary>Places a car with the same turns, in the same order, as <see cref="World3D.CarRaster3D.DrawCar"/>. World units in, metres out.</summary>
    public void Place(CarModel m, double[] hubX, double[] hubY, double[] hubZ, double x, double y, double z, double heading, double pitch, double roll, ReadOnlySpan<double> spin, double steer)
    {
        double ca = Math.Cos(heading), sa = Math.Sin(heading), cp = Math.Cos(pitch), sp = Math.Sin(pitch), cr = Math.Cos(roll), sr = Math.Sin(roll);
        double ws = m.WorldScale / 7.5, halfX = m.Sx * 0.5, halfY = m.Sy * 0.5, wx = x / 7.5, wy = y / 7.5, wz = z / 7.5;
        Vector3 Turn(double lx, double ly, double lz)
        {
            double px = lx * cp + lz * sp, up = -lx * sp + lz * cp, py = ly * cr + up * sr;
            return new((float)(px * ca - py * sa), (float)(px * sa + py * ca), (float)(-ly * sr + up * cr));
        }
        var at = new Vector3((float)wx, (float)wy, (float)wz);
        double st = Math.Sin(steer), ct = Math.Cos(steer);
        for (int c = 0; c < 5; c++)
        {
            // A wheel spins about its axle, then the front ones steer about their uprights.
            double hx = c == 0 ? 0 : hubX[c], hy = c == 0 ? 0 : hubY[c], hz = c == 0 ? 0 : hubZ[c], a = c == 0 || spin.Length < 4 ? 0 : spin[c - 1], sn = Math.Sin(a), cs = Math.Cos(a);
            Vector3 Move(double mx, double my, double mz)
            {
                double dx = mx - hx, dy = my - hy, dz = mz - hz, px = dx * cs + dz * sn, pz = -dx * sn + dz * cs, py = dy;
                if (c >= 3) (px, py) = (px * ct - py * st, px * st + py * ct);
                return at + Turn((hx + px - halfX) * ws, (hy + py - halfY) * ws, (hz + pz) * ws);
            }
            Vector3 o = Move(0, 0, 0), ex = Move(1, 0, 0) - o, ey = Move(0, 1, 0) - o, ez = Move(0, 0, 1) - o;
            Rows[c * 3] = new(ex.X, ey.X, ez.X, o.X); Rows[c * 3 + 1] = new(ex.Y, ey.Y, ez.Y, o.Y); Rows[c * 3 + 2] = new(ex.Z, ey.Z, ez.Z, o.Z);
        }
        Base = at; Fwd = Turn(1, 0, 0); Right = Turn(0, 1, 0); Up = Turn(0, 0, 1);
        Half = new((float)(m.Spec.Sx * ws * 0.5), (float)(m.Spec.Sy * ws * 0.5), (float)(m.Spec.Sz * ws * 0.5));
    }
}
