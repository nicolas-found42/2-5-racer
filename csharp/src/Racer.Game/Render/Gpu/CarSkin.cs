using System.Numerics;
using System.Runtime.InteropServices;
using Racer.Core;

namespace Racer.Game.Render.Gpu;

/// <summary>A corner of a car's skin: position in the mesh's own units, normal with the wheel it turns with, and its place in the baked pictures.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct CarVertex
{
    public Vector3 Pos;
    public uint Normal;
    public Vector2 Uv;
    public const int Size = 24;
}

/// <summary>
/// One car, painted and ready for the graphics card. Every triangle gets its own patch of two pictures: colour with cut-outs, and
/// what it is made of. They are painted by the same code as the garage's cars, so paint, vinyl, tint, numbers and lamps match.
/// </summary>
public sealed class CarSkin
{
    /// <summary>What each part of the material picture's alpha means: 0 plain, low half tail lamp, high half headlamp.</summary>
    private const byte TailBase = 20, HeadBase = 140;
    private const int Pad = 2;

    public readonly CarVertex[] Vertices;
    /// <summary>RGBA colour, and roughness, metal, clear coat and lamp at half that size.</summary>
    public readonly byte[] Color, Material;
    public readonly int Size;

    private readonly CarModel _m;
    private readonly CarMeshData _mesh;
    private readonly CarShade? _shade, _lamps;
    private readonly Wheel? _rear, _front;
    private readonly double _pad, _floor, _neutralCeiling;

    /// <summary>A triangle to paint and where it goes. Well patches hold the dark wheel-arch backing behind a cut-out.</summary>
    private struct Patch
    {
        public int A, B, C;
        public bool Well;
        public float W, H, Bx, Cx; // laid flat: a at the origin, b on the x axis, c above it
        public int X, Y;
    }

    public CarSkin(CarModel model, CarMeshData mesh, byte[] corners, int size)
    {
        (_m, _mesh, _shade, Size) = (model, mesh, model.Shade, size);
        var fit = CarFit.For(model.Spec.Id);
        _rear = fit?.WheelAt(0); _front = fit?.WheelAt(1);
        _pad = (model.Sx - model.Spec.Sx) * 0.5;
        _lamps = _shade ?? (fit == null ? null : CarShade.Apply(model, fit, CarLook.Stock, model.Spec.Factory, (int)_pad).Shade);
        double neutral = Math.Min(model.Tint[0], Math.Min(model.Tint[1], model.Tint[2]));
        bool pale = model.Tint[3] > 55 && neutral > 0.7;
        _floor = _shade == null || pale ? model.Tint[3] : mesh.HasGlass ? 10 : model.Tint[3] * 0.55;
        _neutralCeiling = _shade != null && model.Tint[3] < 36 && neutral > 0.8 ? model.Tint[3] * 3.9 : 255;

        var patches = Layout();
        // However small, a patch needs six pixels each way with its border. A car of very many triangles gets bigger pictures, or they would never fit.
        while (patches.Length * 64L > (long)Size * Size) Size *= 2;
        size = Size;
        Arrange(patches);
        Vertices = new CarVertex[patches.Length * 3];
        Color = new byte[size * size * 4]; Material = new byte[size / 2 * (size / 2) * 4];
        var full = new byte[size * size * 4];
        Parallel.For(0, patches.Length, i => { Place(patches[i], i, corners); Paint(patches[i], full); });
        for (int y = 0; y < size / 2; y++)
            for (int x = 0; x < size / 2; x++)
                for (int k = 0; k < 4; k++)
                {
                    int a = (2 * y * size + 2 * x) * 4 + k, b = a + size * 4;
                    Material[(y * size / 2 + x) * 4 + k] = (byte)((full[a] + full[a + 4] + full[b] + full[b + 4] + 2) / 4);
                }
    }

    private Vector3 At(int vertex) => new(_mesh.Vertices[vertex * 13], _mesh.Vertices[vertex * 13 + 1], _mesh.Vertices[vertex * 13 + 2]);

    private Patch[] Layout()
    {
        var ix = _mesh.Indices; var v = _mesh.Vertices;
        var list = new List<Patch>(ix.Length / 3 + 256);
        bool wells = _m.Spec.Id.StartsWith("gt_simulation_", StringComparison.Ordinal);
        for (int t = 0; t < ix.Length; t += 3)
        {
            Vector3 a = At(ix[t]), b = At(ix[t + 1]), c = At(ix[t + 2]);
            // Turn the triangle so its longest side is its base.
            int k = Vector3.DistanceSquared(a, b) >= Math.Max(Vector3.DistanceSquared(b, c), Vector3.DistanceSquared(c, a)) ? 0 : Vector3.DistanceSquared(b, c) >= Vector3.DistanceSquared(c, a) ? 1 : 2;
            var p = new Patch { A = ix[t + k], B = ix[t + (k + 1) % 3], C = ix[t + (k + 2) % 3] };
            a = At(p.A); b = At(p.B); c = At(p.C);
            float w = Vector3.Distance(a, b);
            if (w < 1e-5f) continue;
            var x = (b - a) / w; float cx = Math.Clamp(Vector3.Dot(c - a, x), 0, w), h = Vector3.Distance(c, a + x * cx);
            if (h < 1e-5f) continue;
            (p.W, p.H, p.Bx, p.Cx) = (w, h, w, cx);
            list.Add(p);
            int flags = (int)v[p.A * 13 + 9];
            // GT1 cars cut their wheel arches out of a single skin with nothing behind it.
            if (wells && (flags & 127) == 124 && (flags & 128) != 0 && _rear != null && _front != null && NearWheel((a + b + c) / 3, 2.6)) { p.Well = true; list.Add(p); }
        }
        return [.. list];
    }

    /// <summary>Give every patch its place in the pictures.</summary>
    private void Arrange(Patch[] patches)
    {
        // Pack the patches on shelves, tallest first, at the finest scale that fits.
        var order = new int[patches.Length]; var tall = new float[patches.Length];
        double area = 0;
        for (int i = 0; i < patches.Length; i++) { order[i] = i; tall[i] = -patches[i].H; area += patches[i].W * patches[i].H; }
        Array.Sort(tall, order);
        for (double scale = Math.Sqrt(Size * (double)Size / area); ; scale *= 0.96)
            if (Pack(patches, order, (float)scale)) return;
    }

    private bool Pack(Patch[] p, int[] order, float scale)
    {
        int x = 0, y = 0, shelf = 0;
        foreach (int i in order)
        {
            ref var q = ref p[i];
            int w = Math.Min(Size, (int)MathF.Ceiling(q.W * scale) + 1 + 2 * Pad), h = Math.Min(Size, (int)MathF.Ceiling(q.H * scale) + 1 + 2 * Pad);
            if (x + w > Size) { x = 0; y += shelf; shelf = 0; }
            if (y + h > Size) return false;
            shelf = Math.Max(shelf, h);
            (q.X, q.Y) = (x, y); x += w;
        }
        foreach (int i in order)
        {
            ref var q = ref p[i];
            float w = Math.Min(Size - 1 - 2 * Pad, q.W * scale), h = Math.Min(Size - 1 - 2 * Pad, q.H * scale);
            (q.Bx, q.Cx, q.W, q.H) = (w, q.Cx / q.W * w, w, h);
        }
        return true;
    }

    private bool NearWheel(Vector3 p, double times)
    {
        var w = WheelOf(p.X); double dx = p.X - _pad - w.X, dz = p.Z - w.Z;
        return dx * dx + dz * dz <= w.R * w.R * times;
    }

    private Wheel WheelOf(double x) => x - _pad < (_rear!.Value.X + _front!.Value.X) * 0.5 ? _rear.Value : _front.Value;

    private void Place(in Patch p, int i, byte[] corners)
    {
        float x0 = p.X + Pad + 0.5f, y0 = p.Y + Pad + 0.5f;
        Set(ref Vertices[i * 3], p.A, 0, 0, p.Well); Set(ref Vertices[i * 3 + 1], p.B, p.Bx, 0, p.Well); Set(ref Vertices[i * 3 + 2], p.C, p.Cx, p.H, p.Well);
        void Set(ref CarVertex o, int vertex, float x, float y, bool well)
        {
            var v = _mesh.Vertices; int k = vertex * 13;
            var pos = At(vertex); var n = new Vector3(v[k + 10], v[k + 11], v[k + 12]);
            if (well)
            {
                // The backing stands inboard of the tyre, facing out.
                var w = WheelOf(pos.X); float yc = (float)(w.CenterY + _pad), side = pos.Y >= yc ? 1 : -1;
                pos.Y = yc + side * (float)Math.Max(1, w.Inner - 0.5);
            }
            o.Pos = pos; o.Normal = MeshBuilder.Pack(n) | (uint)(well ? 0 : corners[vertex]) << 24;
            o.Uv = new((x0 + x) / Size, (y0 + y) / Size);
        }
    }

    private void Paint(in Patch p, byte[] material)
    {
        int w = (int)MathF.Ceiling(p.W) + 1 + 2 * Pad, h = (int)MathF.Ceiling(p.H) + 1 + 2 * Pad;
        Span<double> s = stackalloc double[13]; var px = new byte[4];
        var v = _mesh.Vertices; int a = p.A * 13, b = p.B * 13, c = p.C * 13;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // Texels just outside the triangle repeat its edge, so filtering never picks up a neighbour.
                double fx = x - Pad, fy = y - Pad, wc = Math.Clamp(fy / p.H, 0, 1), wb = Math.Clamp((fx - wc * p.Cx) / p.Bx, 0, 1 - wc), wa = 1 - wb - wc;
                for (int k = 0; k < 13; k++) s[k] = v[a + k] * wa + v[b + k] * wb + v[c + k] * wc;
                int o = ((p.Y + y) * Size + p.X + x) * 4;
                if (o + 3 >= Color.Length) continue;
                Texel(s, (int)v[a + 9], p.Well, px, Color.AsSpan(o, 4), material.AsSpan(o, 4));
            }
    }

    /// <summary>The atlas colour at a point, smoothed between texels, and how much of it is there. Cut-out texels lend no colour.</summary>
    private double Sample(double u, double v, int mode, out double r, out double g, out double b)
    {
        var palette = _mesh.Palette; var atlas = _mesh.Atlas;
        double fu = Math.Floor(u - 0.5), fv = Math.Floor(v - 0.5), tu = u - 0.5 - fu, tv = v - 0.5 - fv;
        double there = 0; r = g = b = 0;
        for (int k = 0; k < 4; k++)
        {
            int e = atlas[(((int)fv + (k >> 1)) & 1023) * 1024 + (((int)fu + (k & 1)) & 1023)] * 4;
            if (palette[e + 3] < mode - 1) continue;
            double w = ((k & 1) == 0 ? 1 - tu : tu) * ((k >> 1) == 0 ? 1 - tv : tv);
            there += w; r += palette[e] * w; g += palette[e + 1] * w; b += palette[e + 2] * w;
        }
        if (there > 0) { r /= there; g /= there; b /= there; }
        return there;
    }

    private void Texel(ReadOnlySpan<double> s, int flags, bool well, byte[] px, Span<byte> color, Span<byte> material)
    {
        int mode = flags & 127;
        bool part = (flags & 256) != 0, glass = mode == 127, paintable = (flags & 128) != 0, textured = mode is > 0 and < 127;
        double tr = 255, tg = 255, tb = 255, there = textured ? Sample(s[3], s[4], mode, out tr, out tg, out tb) : 1;
        double x = s[0], y = s[1], z = s[2], coat = s[8] / 255;
        if (well)
        {
            bool dark = there < 0.5 && NearWheel(new((float)x, 0, (float)z), 2.25);
            Put(color, 0x0E, 0x0F, 0x12, dark ? 255 : 0); Put(material, 235, 0, 0, 0);
            return;
        }
        px[0] = Pixels.Clamp8(s[5] * tr / 255); px[1] = Pixels.Clamp8(s[6] * tg / 255); px[2] = Pixels.Clamp8(s[7] * tb / 255); px[3] = 255;
        double r0 = px[0], g0 = px[1], b0 = px[2], lum = .3 * r0 + .59 * g0 + .11 * b0;

        // The paint test and the repaint, as CarRaster3D has them.
        var tint = _m.Tint; bool body = false;
        bool secondary = _shade != null && textured && Math.Min(tint[0], Math.Min(tint[1], tint[2])) < 0.65;
        if (!glass && (paintable || secondary))
        {
            double mr = textured ? tr : r0, mg = textured ? tg : g0, mb = textured ? tb : b0, max = Math.Max(1, Math.Max(mr, Math.Max(mg, mb)));
            body = part ? paintable : max > _floor && (!textured || max <= _neutralCeiling) &&
                Math.Max(Math.Abs(mr / max - tint[0]), Math.Max(Math.Abs(mg / max - tint[1]), Math.Abs(mb / max - tint[2]))) < (paintable ? 0.36 : 0.26);
            if (body && _shade == null && _m.Paint != 0)
            {
                double lt = 0.38 + lum / 255.0;
                px[0] = Pixels.Clamp8((_m.Paint >> 16) * lt); px[1] = Pixels.Clamp8(((_m.Paint >> 8) & 255) * lt); px[2] = Pixels.Clamp8((_m.Paint & 255) * lt);
            }
        }
        _shade?.Pixel(px, 0, body, glass, x, y, z, s[10], s[11], s[12], 1, part);

        // What it is made of.
        double rough = 0.72 - 0.45 * coat, metal = 0, clear = 0; int lamp = 0;
        bool window = glass || _lamps != null && !part && !body && _lamps.PaintedGlass(x, y, z, s[10], s[11], s[12], lum);
        var (head, tail) = _lamps != null && !part ? _lamps.Lamps(r0, g0, b0, body, glass, x, y, z, s[10], s[12]) : (false, false);
        if (head || tail)
        {
            (rough, clear) = (0.25, 1);
            if (head) lamp = HeadBase + (int)(lum * 0.45);
            else if (r0 > 1.3 * g0 && r0 > 1.3 * b0) lamp = TailBase + (int)(r0 * 0.4);
        }
        else if (window) { rough = 0.05; for (int k = 0; k < 3; k++) px[k] = (byte)(px[k] * 0.42); }
        else if ((flags & CarKit.WheelMaterial) != 0) (rough, metal) = lum > 60 ? (0.28, 0.85) : (0.75, 0);
        else if (_rear != null && _front != null && !part && OnWheel(x, y, z, out bool rim)) (rough, metal) = rim && lum > 70 ? (0.32, 0.7) : (0.86, 0);
        else if (body || part && paintable)
        {
            (rough, metal, clear) = (_shade?.Finish ?? 0) switch
            {
                1 => (0.34, 0.45, 1.0),
                2 => (0.38, 0.30, 1.0),
                3 => (0.62, 0.0, 0.0),
                4 => (0.36, 0.0, 0.25),
                5 => (0.05, 1.0, 0.0),
                6 => (0.26, 0.55, 1.0),
                7 => (0.32, 0.45, 1.0),
                _ => (0.40, 0.10, 1.0),
            };
        }
        Put(color, px[0], px[1], px[2], (int)(there * 255));
        Put(material, (int)(rough * 255), (int)(metal * 255), (int)(clear * 255), Math.Min(255, lamp));
    }

    private bool OnWheel(double x, double y, double z, out bool rim)
    {
        var w = WheelOf(x); double dx = x - _pad - w.X, dz = z - w.Z, d2 = dx * dx + dz * dz, lat = Math.Abs(y - _pad - w.CenterY);
        rim = d2 < w.Rim * w.Rim;
        return d2 < w.R * w.R * 1.03 && lat > w.Inner - 0.6 && lat < w.Face + 0.6;
    }

    private static void Put(Span<byte> o, int a, int b, int c, int d) => (o[0], o[1], o[2], o[3]) = ((byte)a, (byte)b, (byte)c, (byte)d);
}
