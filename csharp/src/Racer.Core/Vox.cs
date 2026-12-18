using static Racer.Core.Mathx;

namespace Racer.Core;

/// <summary>
/// A small 3D grid of coloured voxels that becomes a sprite stack (js/vox.js). The grid itself is exported from the
/// browser builders; this class cuts it into slices and shades the visible faces.
/// </summary>
public sealed class Vox(int sx, int sy, int sz)
{
    public int Sx = sx, Sy = sy, Sz = sz;
    public int[] C = new int[sx * sy * sz];
    /// <summary>0 empty, 1 solid, 2 emissive (no shading), 3 flat (no side shading).</summary>
    public byte[] F = new byte[sx * sy * sz];

    public bool In(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < Sx && y < Sy && z < Sz;
    public int Index(int x, int y, int z) => x + Sx * (y + Sy * z);
    public byte Get(int x, int y, int z) => In(x, y, z) ? F[Index(x, y, z)] : (byte)0;

    /// <summary>Slices laid side by side: ground slice on the left, top slice on the right. RGBA, 4 bytes a pixel.</summary>
    public sealed record Strip(byte[] Rgba, int Width, int Height, int SliceWidth, int SliceHeight, int Slices);

    public Strip ToStrip(double grain)
    {
        int sw = Sx + 2, sh = Sy + 2, width = sw * Sz;
        var d = new byte[width * sh * 4];
        const double lx = -0.55, ly = -0.83;
        int top = 0;
        for (int z = 0; z < Sz; z++)
            for (int y = 0; y < Sy; y++)
                for (int x = 0; x < Sx; x++)
                {
                    int i = Index(x, y, z), fl = F[i];
                    if (fl == 0) continue;
                    if (z > top) top = z;
                    int c = C[i];
                    if (fl != 2)
                    {
                        bool up = Get(x, y, z + 1) == 0;
                        int nx = 0, ny = 0;
                        if (Get(x - 1, y, z) == 0) nx -= 1;
                        if (Get(x + 1, y, z) == 0) nx += 1;
                        if (Get(x, y - 1, z) == 0) ny -= 1;
                        if (Get(x, y + 1, z) == 0) ny += 1;
                        double f;
                        if (up)
                        {
                            f = 1.0;
                            int tall = 0;
                            if (Get(x - 1, y, z + 1) != 0) tall++;
                            if (Get(x + 1, y, z + 1) != 0) tall++;
                            if (Get(x, y - 1, z + 1) != 0) tall++;
                            if (Get(x, y + 1, z + 1) != 0) tall++;
                            if (tall != 0) f = 0.86;
                            if (fl != 3 && (nx != 0 || ny != 0))
                            {
                                double l = Math.Sqrt((double)nx * nx + (double)ny * ny);
                                if (l == 0) l = 1;
                                f += 0.07 * (nx * lx + ny * ly) / l;
                            }
                        }
                        else if (fl == 3) f = 0.9;
                        else
                        {
                            double l = Math.Sqrt((double)nx * nx + (double)ny * ny);
                            if (l == 0) l = 1;
                            f = 0.74 + 0.15 * (nx * lx + ny * ly) / l;
                        }
                        if (z < 2 && !up) f *= 0.9;
                        if (grain != 0) f *= 1 + (Hashf(x, y, z * 31 + 5) - 0.5) * grain;
                        c = ShadeCol(c, f);
                    }
                    int p = ((y + 1) * width + z * sw + x + 1) * 4;
                    d[p] = (byte)((c >> 16) & 255); d[p + 1] = (byte)((c >> 8) & 255); d[p + 2] = (byte)(c & 255); d[p + 3] = 255;
                }
        return new Strip(d, width, sh, sw, sh, top + 1);
    }
}
