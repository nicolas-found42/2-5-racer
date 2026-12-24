using System.Numerics;
using System.Runtime.InteropServices;
using Clipper2Lib;
using Racer.Core;

namespace Racer.Game.Render.Gpu;

/// <summary>A corner of the city's surface, in metres. Mat is texture layer, kind (and wall style in the high bits), and two parameters.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct CityVertex
{
    public Vector3 Pos;
    public uint Normal;
    public Vector2 Uv;
    public uint Mat, Color;
    public const int Size = 32;
}

/// <summary>How city.frag treats a surface. The values match the shader.</summary>
public enum Face : byte { Textured, Road, Facade, Glow, Paint }

/// <summary>Wall patterns in facade.glsl.</summary>
public enum Wall : byte { Curtain, Punched, Ribbon, Homes, Shed, Shop, Lobby }

/// <summary>Collects triangles for one piece of the city.</summary>
public sealed class MeshBuilder
{
    public readonly List<CityVertex> Vertices = [];
    public readonly List<uint> Indices = [];

    public static uint Rgb(int rgb, byte a = 255) => (uint)((rgb >> 16 & 255) | (rgb & 0xFF00) | (rgb & 255) << 16 | a << 24);
    public static uint Material(Layer layer, Face face, Wall wall = 0, byte p = 0, byte q = 0) => (uint)((byte)layer | ((byte)face | (byte)wall << 4) << 8 | p << 16 | q << 24);
    public static uint Pack(Vector3 n)
    {
        static uint S(float v) => (byte)(sbyte)Math.Clamp(MathF.Round(v * 127), -127, 127);
        return S(n.X) | S(n.Y) << 8 | S(n.Z) << 16;
    }

    public void Add(Vector3 p, Vector3 n, Vector2 uv, uint mat, uint color) => Vertices.Add(new CityVertex { Pos = p, Normal = Pack(n), Uv = uv, Mat = mat, Color = color });

    /// <summary>A quad from its lower left corner, given its edges as seen from the front.</summary>
    public void Quad(Vector3 o, Vector3 across, Vector3 up, Vector2 uv0, Vector2 uv1, uint mat, uint color)
    {
        uint i = (uint)Vertices.Count;
        var n = Vector3.Normalize(Front(across, up));
        Add(o, n, uv0, mat, color); Add(o + across, n, new(uv1.X, uv0.Y), mat, color);
        Add(o + across + up, n, uv1, mat, color); Add(o + up, n, new(uv0.X, uv1.Y), mat, color);
        Indices.AddRange([i, i + 1, i + 2, i, i + 2, i + 3]);
    }

    /// <summary>The world's x and y turn clockwise seen from above, so the outward side is up x across.</summary>
    private static Vector3 Front(Vector3 across, Vector3 up) => Vector3.Cross(up, across);

    /// <summary>A box turned about the vertical axis. Its texture runs in metres.</summary>
    public void Box(Vector3 centre, Vector3 half, float turn, uint mat, uint color, bool bottom = false)
    {
        var x = new Vector3(MathF.Cos(turn), MathF.Sin(turn), 0); var y = new Vector3(-x.Y, x.X, 0); var z = Vector3.UnitZ;
        Side(-y, -x, half.X, half.Y); Side(y, x, half.X, half.Y); Side(x, -y, half.Y, half.X); Side(-x, y, half.Y, half.X);
        Quad(centre + z * half.Z - x * half.X + y * half.Y, x * 2 * half.X, -y * 2 * half.Y, default, new(2 * half.X, 2 * half.Y), mat, color);
        if (bottom) Quad(centre - z * half.Z - x * half.X - y * half.Y, x * 2 * half.X, y * 2 * half.Y, default, new(2 * half.X, 2 * half.Y), mat, color);
        void Side(Vector3 n, Vector3 a, float ha, float hn) =>
            Quad(centre + n * hn - a * ha - z * half.Z, a * 2 * ha, z * 2 * half.Z, default, new(2 * ha, 2 * half.Z), mat, color);
    }
}

/// <summary>One square of the city, drawn or skipped as a whole.</summary>
public readonly record struct CityChunk(int First, int Count, Vector3 Min, Vector3 Max);

/// <summary>Turns the street plan and the buildings into triangles, once, when the city loads.</summary>
public sealed class CityMesh
{
    /// <summary>Metres along a chunk's side: eight cells of the height grid.</summary>
    public const float ChunkSize = 128;
    public const float WaterZ = -2.6f;
    public readonly CityVertex[] Vertices;
    public readonly uint[] Indices;
    public readonly CityChunk[] Chunks;

    private readonly CityPlan _plan;
    private readonly SanDiegoMap _map;
    private readonly PathsD _kerb, _walk, _water, _park;

    public CityMesh(CityPlan plan, CityLights lights)
    {
        _plan = plan; _map = plan.Map;
        _kerb = Clipper.Difference(plan.KerbOuter, plan.Carriageway, FillRule.NonZero, 3);
        _walk = Clipper.Difference(plan.SidewalkOuter, plan.KerbOuter, FillRule.NonZero, 3);
        _water = Clipper.Difference(plan.Water, plan.SidewalkOuter, FillRule.NonZero, 3);
        _park = plan.Park;
        int nx = (int)Math.Ceiling(_map.MapW / 7.5 / ChunkSize), ny = (int)Math.Ceiling(_map.MapH / 7.5 / ChunkSize);
        var parts = new MeshBuilder[nx * ny];
        for (int i = 0; i < parts.Length; i++) parts[i] = new MeshBuilder();
        Parallel.For(0, parts.Length, i => Ground(parts[i], i % nx, i / nx));
        MeshBuilder At(double x, double y) => parts[Math.Clamp((int)(y / ChunkSize), 0, ny - 1) * nx + Math.Clamp((int)(x / ChunkSize), 0, nx - 1)];
        foreach (var m in plan.Marks) Mark(At(m.Path[0].x, m.Path[0].y), m);
        for (int i = 0; i < _map.Buildings.Length; i++) { var b = _map.Buildings[i]; BuildingMesh.Add(At(b.X / 7.5, b.Y / 7.5), _plan, b, lights); }

        foreach (var p in lights.Poles) CityLights.Draw(At(p.Foot.X, p.Foot.Y), p);

        Vertices = new CityVertex[parts.Sum(p => p.Vertices.Count)]; Indices = new uint[parts.Sum(p => p.Indices.Count)];
        var chunks = new List<CityChunk>();
        int v = 0, k = 0;
        foreach (var p in parts)
        {
            if (p.Indices.Count == 0) continue;
            Vector3 lo = new(float.MaxValue), hi = new(float.MinValue);
            foreach (var q in p.Vertices) { lo = Vector3.Min(lo, q.Pos); hi = Vector3.Max(hi, q.Pos); }
            chunks.Add(new CityChunk(k, p.Indices.Count, lo, hi));
            foreach (uint i in p.Indices) Indices[k++] = i + (uint)v;
            p.Vertices.CopyTo(Vertices, v); v += p.Vertices.Count;
        }
        Chunks = [.. chunks];
    }

    private float RoadZ(double x, double y) => (float)_plan.RoadZ(x, y);

    // ----- ground -----
    private void Ground(MeshBuilder m, int cx, int cy)
    {
        double cell = _map.CellU / CityPlan.UnitsPerMetre;
        var box = new RectD(cx * ChunkSize - 0.01, cy * ChunkSize - 0.01, (cx + 1) * ChunkSize + 0.01, (cy + 1) * ChunkSize + 0.01);
        PathsD road = Clip(box, _plan.Carriageway), kerb = Clip(box, _kerb), walk = Clip(box, _walk), water = Clip(box, _water), park = Clip(box, _park), solid = Clip(box, _plan.SidewalkOuter);
        uint white = MeshBuilder.Rgb(0xFFFFFF);
        for (int j = 0; j < ChunkSize / cell; j++)
            for (int i = 0; i < ChunkSize / cell; i++)
            {
                double x0 = cx * ChunkSize + i * cell, y0 = cy * ChunkSize + j * cell;
                if (x0 >= (_map.GridW - 1) * cell || y0 >= (_map.GridH - 1) * cell) continue;
                int n = Splits(x0, y0, cell); double part = cell / n;
                for (int k = 0; k < n * n; k++) Patch(x0 + k % n * part, y0 + k / n * part, part);
            }
        foreach (var ring in _plan.Carriageway) KerbFace(m, ring, box);
        foreach (var ring in _water) SeaWall(m, ring, box);

        void Patch(double x, double y, double cell)
        {
            var r = new RectD(x, y, x + cell, y + cell);
            PathsD square = [new PathD { new(x, y), new(x + cell, y), new(x + cell, y + cell), new(x, y + cell) }];
            PathsD ro = Clip(r, road), wa = Clip(r, water), so = Clip(r, solid), pa = Clip(r, park);
            Flat(m, ro, 0, MeshBuilder.Material(Layer.Asphalt, Face.Road), white);
            Flat(m, Clip(r, kerb), CityPlan.KerbHeight, MeshBuilder.Material(Layer.Kerb, Face.Textured), white);
            Flat(m, Clip(r, walk), CityPlan.KerbHeight, MeshBuilder.Material(Layer.Sidewalk, Face.Textured), white);
            var lot = so.Count + wa.Count == 0 ? square : Clipper.Difference(square, Clipper.Union(so, wa, FillRule.NonZero, 3), FillRule.NonZero, 3);
            if (pa.Count > 0)
            {
                Flat(m, Clipper.Intersect(lot, pa, FillRule.NonZero, 3), CityPlan.KerbHeight, MeshBuilder.Material(Layer.Grass, Face.Textured, 0, 1), white);
                lot = Clipper.Difference(lot, pa, FillRule.NonZero, 3);
            }
            Flat(m, lot, CityPlan.KerbHeight, MeshBuilder.Material(Layer.Lot, Face.Textured), white);
            foreach (var p in Triangles(wa)) Fan(m, p, _ => WaterZ, MeshBuilder.Material(Layer.Water, Face.Textured), white);
        }
    }

    /// <summary>
    /// How finely to cut a cell so flat triangles stay within 4 mm of the curved ground. The ground runs straight along a cell's edges,
    /// so cells cut differently still meet.
    /// </summary>
    private int Splits(double x, double y, double cell)
    {
        const double e = 1e-3;
        double twist = Math.Abs(RoadZ(x + e, y + e) + RoadZ(x + cell - e, y + cell - e) - RoadZ(x + cell - e, y + e) - RoadZ(x + e, y + cell - e)) / 4;
        return Math.Clamp((int)Math.Ceiling(Math.Sqrt(twist / 0.004)), 1, 8);
    }

    private static PathsD Clip(RectD r, PathsD p)
    {
        if (p.Count == 0) return p;
        var c = Clipper.RectClip(r, p, 3);
        // Inside a hole the clip leaves the outline and the hole as two equal squares: a union cancels them.
        return c.Count > 1 ? Clipper.Union(c, [], FillRule.NonZero, 3) : c;
    }

    private static PathsD Triangles(PathsD p)
    {
        if (p.Count == 0) return p;
        if (p.Count == 1 && p[0].Count == 4 && Clipper.IsPositive(p[0]) && Math.Abs(p[0][0].x - p[0][2].x) * Math.Abs(p[0][0].y - p[0][2].y) - Clipper.Area(p[0]) < 1e-3) return p; // an untouched square
        return Clipper.Triangulate(p, 3, out var t) == TriangulateResult.success ? t : [];
    }

    private void Flat(MeshBuilder m, PathsD p, double lift, uint mat, uint color)
    {
        foreach (var t in Triangles(p)) Fan(m, t, q => RoadZ(q.x, q.y) + (float)lift, mat, color);
    }

    private void Fan(MeshBuilder m, PathD p, Func<PointD, float> z, uint mat, uint color)
    {
        uint i = (uint)m.Vertices.Count;
        foreach (var q in p) m.Add(new((float)q.x, (float)q.y, z(q)), Slope(q), new((float)q.x, (float)q.y), mat, color);
        for (uint k = 2; k < p.Count; k++) m.Indices.AddRange([i, i + k - 1, i + k]);
    }

    private Vector3 Slope(PointD q)
    {
        const double e = 4;
        return Vector3.Normalize(new((float)(RoadZ(q.x - e, q.y) - RoadZ(q.x + e, q.y)), (float)(RoadZ(q.x, q.y - e) - RoadZ(q.x, q.y + e)), (float)(2 * e)));
    }

    /// <summary>The upright side of the kerb, for the part of an outline whose segments start inside a box.</summary>
    private void KerbFace(MeshBuilder m, PathD ring, RectD box)
    {
        double along = 0;
        for (int i = 0; i < ring.Count; i++)
        {
            PointD a = ring[i], b = ring[(i + 1) % ring.Count];
            double len = Sim.Hypot(b.x - a.x, b.y - a.y); int n = Math.Max(1, (int)Math.Ceiling(len / 2));
            for (int k = 0; k < n; k++)
            {
                PointD p = Lerp(a, b, (double)k / n), q = Lerp(a, b, (k + 1.0) / n);
                if (p.x < box.left || p.x >= box.right || p.y < box.top || p.y >= box.bottom) continue;
                Upright(m, p, q, RoadZ(p.x, p.y) - 0.02f, RoadZ(q.x, q.y) - 0.02f, 0.17f, 0.17f, along + len * k / n, len / n, MeshBuilder.Material(Layer.Kerb, Face.Textured), MeshBuilder.Rgb(0xD8D8D8));
            }
            along += len;
        }
    }

    private void SeaWall(MeshBuilder m, PathD ring, RectD box)
    {
        double along = 0;
        for (int i = 0; i < ring.Count; i++)
        {
            PointD a = ring[i], b = ring[(i + 1) % ring.Count];
            double len = Sim.Hypot(b.x - a.x, b.y - a.y); int n = Math.Max(1, (int)Math.Ceiling(len / 8));
            for (int k = 0; k < n; k++)
            {
                PointD p = Lerp(a, b, (double)k / n), q = Lerp(a, b, (k + 1.0) / n);
                if (p.x < box.left || p.x >= box.right || p.y < box.top || p.y >= box.bottom) continue;
                float zp = RoadZ(p.x, p.y) + 0.15f, zq = RoadZ(q.x, q.y) + 0.15f;
                Upright(m, p, q, WaterZ - 0.5f, WaterZ - 0.5f, zp - WaterZ + 0.5f, zq - WaterZ + 0.5f, along + len * k / n, len / n, MeshBuilder.Material(Layer.Concrete, Face.Textured), MeshBuilder.Rgb(0x9A9A98));
            }
            along += len;
        }
    }

    private static PointD Lerp(PointD a, PointD b, double t) => new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);

    /// <summary>A wall between two ground points that faces into the outline it belongs to.</summary>
    private static void Upright(MeshBuilder m, PointD p, PointD q, float zp, float zq, float hp, float hq, double along, double len, uint mat, uint color)
    {
        var n = new Vector3((float)-(q.y - p.y), (float)(q.x - p.x), 0); n = Vector3.Normalize(n);
        uint i = (uint)m.Vertices.Count; float u0 = (float)along, u1 = (float)(along + len);
        m.Add(new((float)p.x, (float)p.y, zp), n, new(u0, 0), mat, color); m.Add(new((float)q.x, (float)q.y, zq), n, new(u1, 0), mat, color);
        m.Add(new((float)q.x, (float)q.y, zq + hq), n, new(u1, hq), mat, color); m.Add(new((float)p.x, (float)p.y, zp + hp), n, new(u0, hp), mat, color);
        m.Indices.AddRange([i, i + 1, i + 2, i, i + 2, i + 3]);
    }

    // ----- paint -----
    private void Mark(MeshBuilder m, RoadMark mark)
    {
        uint mat = MeshBuilder.Material(Layer.Asphalt, Face.Paint), color = MeshBuilder.Rgb(mark.Paint == RoadPaint.White ? 0xC9C8C2 : 0xC98F1E);
        // Follow the ground: in short pieces.
        var path = new PathD();
        for (int i = 0; i + 1 < mark.Path.Count; i++)
        {
            PointD a = mark.Path[i], b = mark.Path[i + 1];
            int n = Math.Max(1, (int)Math.Ceiling(Sim.Hypot(b.x - a.x, b.y - a.y) / 2));
            for (int k = 0; k < n; k++) path.Add(Lerp(a, b, (double)k / n));
        }
        path.Add(mark.Path[^1]);
        uint first = (uint)m.Vertices.Count;
        for (int i = 0; i < path.Count; i++)
        {
            var (nx, ny, s) = CityPlan.Normal(path, i);
            double h = mark.Width / 2 * s;
            foreach (int side in (int[])[-1, 1])
            {
                double x = path[i].x + nx * h * side, y = path[i].y + ny * h * side;
                m.Add(new((float)x, (float)y, RoadZ(x, y) + 0.008f), Slope(path[i]), new((float)x, (float)y), mat, color);
            }
            if (i == 0) continue;
            uint k = first + (uint)(i - 1) * 2;
            m.Indices.AddRange([k, k + 1, k + 3, k, k + 3, k + 2]);
        }
    }
}
