using System.Runtime.CompilerServices;
using Racer.Core;

namespace Racer.Game.Render;

/// <summary>
/// Cosmetic parts. A car's mesh stays untouched; the parts are generated from its measured fit
/// (see tools/car_fit.py), appended to a copy of the mesh and drawn with the same projector.
/// Nothing here is modelled per car: every part is built from the car's own dimensions.
/// </summary>
public static class CarKit
{
    /// <summary>Voxels added around the car on x and y so parts can stick out of the body and still use byte shadow cells.</summary>
    public const int Pad = 10;
    private const int Dark = 0x1c1d22;

    /// <summary>Composites kept per car. Each holds a copy of the body mesh, so browsing styles in the garage must not pile them up.</summary>
    public const int Keep = 4;
    private sealed class Composites
    {
        public readonly Dictionary<string, (CarMeshData Mesh, CarModel Model)> ByKey = [];
        public readonly Queue<string> Order = new();
    }
    private static readonly ConditionalWeakTable<CarMeshData, Composites> Cache = new();

    /// <summary>The mesh and model to draw: the car itself when stock, otherwise a composite with its parts.</summary>
    public static (CarMeshData Mesh, CarModel Model) Resolve(CarMeshData mesh, CarModel model, Loadout? loadout)
    {
        if (loadout == null || CarFit.For(model.Spec.Id) is not { } fit) return (mesh, model);
        int body = model.Paint != 0 ? model.Paint : model.Spec.Factory;
        var (_, rgb) = Parts.Colors[Math.Clamp(loadout.Color, 0, Parts.Colors.Length - 1)];
        string key = loadout.Key + "|" + body;
        var table = Cache.GetOrCreateValue(mesh);
        lock (table)
        {
            if (table.ByKey.TryGetValue(key, out var hit)) return hit;
            var made = Compose(mesh, model, fit, loadout, rgb < 0 ? body : rgb);
            table.ByKey[key] = made; table.Order.Enqueue(key);
            while (table.Order.Count > Keep) table.ByKey.Remove(table.Order.Dequeue());
            return made;
        }
    }

    /// <summary>Builds the parts alone, for tests and the contact sheet: vertices, indices and the highest point reached.</summary>
    public static Builder Build(CarFit fit, int[] styles, int color)
    {
        var b = new Builder { Rgb = color };
        for (int slot = 0; slot < Parts.Slots; slot++)
        {
            int style = slot < styles.Length ? styles[slot] : 0;
            if (style <= 0 || !fit.Has((PartSlot)slot)) continue;
            switch ((PartSlot)slot)
            {
                case PartSlot.Front: Front(b, fit, style, color); break;
                case PartSlot.Skirts: Skirts(b, fit, style, color); break;
                case PartSlot.Rear: Rear(b, fit, style, color); break;
                case PartSlot.Hood: Hood(b, fit, style, color); break;
                case PartSlot.Spoiler: Spoiler(b, fit, style, color); break;
            }
        }
        return b;
    }

    private static (CarMeshData, CarModel) Compose(CarMeshData mesh, CarModel model, CarFit fit, Loadout loadout, int color)
    {
        var b = Build(fit, loadout.Styles, color);
        int count = mesh.Vertices.Length / 13;
        var vertices = new float[mesh.Vertices.Length + b.Vertices.Count];
        Array.Copy(mesh.Vertices, vertices, mesh.Vertices.Length);
        for (int i = 0; i < mesh.Vertices.Length; i += 13) { vertices[i] += Pad; vertices[i + 1] += Pad; }
        b.Vertices.CopyTo(vertices, mesh.Vertices.Length);
        for (int i = mesh.Vertices.Length; i < vertices.Length; i += 13) { vertices[i] += Pad; vertices[i + 1] += Pad; }
        var indices = new int[mesh.Indices.Length + b.Indices.Count];
        Array.Copy(mesh.Indices, indices, mesh.Indices.Length);
        for (int i = 0; i < b.Indices.Count; i++) indices[mesh.Indices.Length + i] = b.Indices[i] + count;

        var seen = new HashSet<int>();
        var cells = new List<byte>(mesh.Cells.Length + 3 * b.Boxes.Count * 8);
        for (int i = 0; i < mesh.Cells.Length; i += 3)
        {
            int x = mesh.Cells[i] + Pad, y = mesh.Cells[i + 1] + Pad, z = mesh.Cells[i + 2];
            seen.Add(x | y << 8 | z << 16);
            cells.Add((byte)x); cells.Add((byte)y); cells.Add((byte)z);
        }
        int top = model.Sz;
        foreach (var (x0, x1, y0, y1, z0, z1) in b.Boxes)
        {
            top = Math.Max(top, (int)Math.Ceiling(z1) + 1);
            for (int x = (int)Math.Floor(x0); x < Math.Ceiling(x1); x++)
                for (int y = (int)Math.Floor(y0); y < Math.Ceiling(y1); y++)
                    for (int z = Math.Max(0, (int)Math.Floor(z0)); z < Math.Ceiling(z1); z++)
                    {
                        int px = x + Pad, py = y + Pad;
                        if (px is < 0 or > 255 || py is < 0 or > 255 || z > 255 || !seen.Add(px | py << 8 | z << 16)) continue;
                        cells.Add((byte)px); cells.Add((byte)py); cells.Add((byte)z);
                    }
        }
        var composite = new CarMeshData
        {
            Vertices = vertices, Indices = indices, Opaque = indices.Length, Palette = mesh.Palette, Atlas = mesh.Atlas, Cells = [.. cells],
        };
        int sx = model.Sx + 2 * Pad, sy = model.Sy + 2 * Pad;
        double ws = model.WorldScale;
        var m = new CarModel
        {
            Spec = model.Spec, Name = model.Name + "+" + loadout.Key, Tint = model.Tint, Paint = model.Paint,
            Sx = sx, Sy = sy, Sz = top, WorldScale = ws,
            Sw = (int)Math.Ceiling(sx * ws), Sh = (int)Math.Ceiling(sy * ws), N = (int)Math.Ceiling(top * ws),
        };
        return (composite, m);
    }

    /// <summary>Collects boxes and ramps as flat-shaded triangles in the car mesh vertex layout.</summary>
    public sealed class Builder
    {
        public readonly List<float> Vertices = [];
        public readonly List<int> Indices = [];
        public readonly List<(double X0, double X1, double Y0, double Y1, double Z0, double Z1)> Boxes = [];
        public int Rgb;
        public double MaxZ, MinX = double.MaxValue, MaxX = double.MinValue, MinY = double.MaxValue, MaxY = double.MinValue;

        private static readonly int[][] Faces = [[0, 3, 2, 1], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]];

        public void Box(double x0, double x1, double y0, double y1, double z0, double z1) => Ramp(x0, x1, y0, y1, z0, z1, z1);

        /// <summary>A block with a flat floor whose top rises from z at x0 to zb at x1.</summary>
        public void Ramp(double x0, double x1, double y0, double y1, double floor, double topAtX0, double topAtX1)
        {
            if (x1 <= x0 || y1 <= y0) return;
            double[][] p =
            [
                [x0, y0, floor], [x1, y0, floor], [x1, y1, floor], [x0, y1, floor],
                [x0, y0, topAtX0], [x1, y0, topAtX1], [x1, y1, topAtX1], [x0, y1, topAtX0],
            ];
            double cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, cz = p.Average(q => q[2]);
            int r = Rgb >> 16 & 255, g = Rgb >> 8 & 255, bl = Rgb & 255;
            foreach (var f in Faces)
            {
                var a = p[f[0]]; var b = p[f[1]]; var d = p[f[3]];
                double ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = d[0] - a[0], vy = d[1] - a[1], vz = d[2] - a[2];
                double nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, len = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (len < 1e-9) continue;
                nx /= len; ny /= len; nz /= len;
                double fx = f.Average(k => p[k][0]) - cx, fy = f.Average(k => p[k][1]) - cy, fz = f.Average(k => p[k][2]) - cz;
                if (nx * fx + ny * fy + nz * fz < 0) { nx = -nx; ny = -ny; nz = -nz; }
                int first = Vertices.Count / 13;
                foreach (int k in f)
                    Vertices.AddRange([(float)p[k][0], (float)p[k][1], (float)p[k][2], 0, 0, r, g, bl, 0, 0, (float)(nx), (float)ny, (float)nz]);
                Indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
            }
            double hi = Math.Max(floor, Math.Max(topAtX0, topAtX1));
            Boxes.Add((x0, x1, y0, y1, floor, hi));
            MaxZ = Math.Max(MaxZ, hi);
            MinX = Math.Min(MinX, x0); MaxX = Math.Max(MaxX, x1); MinY = Math.Min(MinY, y0); MaxY = Math.Max(MaxY, y1);
        }

        /// <summary>The same shape on both sides of the car, yIn to yOut away from the centre line.</summary>
        public void Pair(double centre, double yIn, double yOut, Action<double, double> make)
        {
            make(centre - yOut, centre - yIn);
            make(centre + yIn, centre + yOut);
        }

        public void Dark(Action draw) { int keep = Rgb; Rgb = CarKit.Dark; draw(); Rgb = keep; }
    }

    private static void Front(Builder b, CarFit f, int style, int color)
    {
        double c = f.Yc, x1 = f.X1, zb = Math.Max(0, f.NoseZ), w = Math.Min(f.NoseHalf + 1, f.Hw), h = f.H;
        b.Ramp(x1 - 3, x1 + 5, c - w, c + w, zb, zb + 4, zb + 1.5);
        if (style == 2)
            b.Pair(c, w * .78, w * .78 + 1.8, (y0, y1) => b.Box(x1 - 6, x1 + 3, y0, y1, zb + 1.5, zb + h * .2 + 3));
        if (style == 3)
        {
            double bar = zb + h * .14;
            b.Box(x1 - 1, x1 + 4, c - w, c + w, bar, bar + 4);
            b.Pair(c, w * .62, w * .62 + 3, (y0, y1) => b.Box(x1 - 3, x1 + 4, y0, y1, zb, bar + 4));
        }
    }

    private static void Skirts(Builder b, CarFit f, int style, int color)
    {
        double c = f.Yc, x0 = f.SkirtX0, x1 = f.SkirtX1, zb = Math.Max(.5, f.SillZ - 2.5), s = f.SillHalf;
        switch (style)
        {
            case 1:
                b.Pair(c, s - 2, s + 4, (y0, y1) => b.Box(x0, x1, y0, y1, zb, zb + 5));
                break;
            case 2:
                b.Pair(c, s - 2, s + 3, (y0, y1) => b.Box(x0, x1, y0, y1, zb + 2.5, zb + 6.5));
                b.Pair(c, s + 2, s + 5.5, (y0, y1) => b.Box(x0, x1, y0, y1, zb, zb + 3));
                break;
            default:
                b.Pair(c, s - 2, s + 4, (y0, y1) => b.Box(x0, x1, y0, y1, zb, zb + 5));
                b.Dark(() => b.Pair(c, s + 1, s + 6, (y0, y1) =>
                {
                    b.Box(x1 - 20, x1 - 6, y0, y1, zb + 4, zb + 11);
                    b.Box(x0 + 6, x0 + 20, y0, y1, zb + 4, zb + 11);
                }));
                break;
        }
    }

    private static void Rear(Builder b, CarFit f, int style, int color)
    {
        double c = f.Yc, x0 = f.X0, zb = Math.Max(0, f.TailZ), w = Math.Min(f.TailHalf + 1, f.Hw), h = f.H;
        if (style == 3)
        {
            b.Box(x0 - 4, x0 + 2, c - w - 1.5, c + w + 1.5, zb + 3, zb + 8);
            b.Pair(c, w - 1, w + 1.5, (y0, y1) => b.Box(x0 - 4, x0 + 2, y0, y1, zb, zb + 10));
            return;
        }
        b.Ramp(x0 - 5, x0 + 3, c - w, c + w, zb, zb + 1.5, zb + 5.5);
        if (style == 2)
            b.Dark(() =>
            {
                foreach (double k in new[] { .28, .62 })
                    b.Pair(c, w * k, w * k + 1.5, (y0, y1) => b.Box(x0 - 6, x0 + 3, y0, y1, zb + 1, zb + h * .2 + 2));
            });
    }

    private static void Hood(Builder b, CarFit f, int style, int color)
    {
        double c = f.Yc, hx = f.HoodX, x1 = f.X1, hz = f.HoodZ, len = x1 - hx, w = f.Hw * .55;
        switch (style)
        {
            case 1:
                b.Ramp(hx + len * .22, hx + len * .55, c - w * .38, c + w * .38, hz - 3, hz + 1.5, hz + 7.5);
                break;
            case 2:
                b.Dark(() =>
                {
                    for (int k = 0; k < 3; k++)
                        b.Pair(c, w * .28, w * .62, (y0, y1) => b.Box(hx + len * (.3 + k * .13), hx + len * (.3 + k * .13 + .08), y0, y1, hz - 3, hz + 2.5));
                });
                break;
            default:
                b.Box(hx + len * .06, x1 - len * .04, c - w * .8, c + w * .8, hz - 6, hz + 1.5);
                b.Box(hx + len * .15, x1 - len * .15, c - w * .25, c + w * .25, hz + 1, hz + 3.5);
                break;
        }
    }

    private static void Spoiler(Builder b, CarFit f, int style, int color)
    {
        double c = f.Yc, x0 = f.X0, dz = f.DeckZ, h = f.H, w = Math.Min(f.Hw * .85, Math.Max(f.TailHalf, f.Hw * .7));
        switch (style)
        {
            case 1:
                b.Ramp(x0 - 1, x0 + 7, c - w, c + w, dz - 2, dz + 4, dz + 1);
                break;
            case 2:
                b.Ramp(x0 - 2, x0 + 11, c - w, c + w, dz - 3, dz + 5.5, dz + 1);
                break;
            case 3:
            {
                double blade = dz + h * .16;
                b.Pair(c, w * .62, w * .62 + 2.2, (y0, y1) => b.Box(x0 + 3, x0 + 7, y0, y1, dz - 3, blade + 1));
                b.Ramp(x0 - 5, x0 + 11, c - w - 1, c + w + 1, blade, blade + 4, blade + 2);
                b.Dark(() => b.Pair(c, w + 1, w + 2.5, (y0, y1) => b.Box(x0 - 6, x0 + 12, y0, y1, blade - 2, blade + 8)));
                break;
            }
            default:
            {
                double blade = dz + h * .28;
                b.Pair(c, w * .5, w * .5 + 3, (y0, y1) => b.Box(x0 + 1, x0 + 7, y0, y1, dz - 3, blade + 1));
                b.Ramp(x0 - 8, x0 + 12, c - w - 2, c + w + 2, blade, blade + 5, blade + 2.5);
                b.Dark(() => b.Pair(c, w + 2, w + 3.5, (y0, y1) => b.Box(x0 - 9, x0 + 13, y0, y1, blade - 3, blade + 11)));
                break;
            }
        }
    }
}
