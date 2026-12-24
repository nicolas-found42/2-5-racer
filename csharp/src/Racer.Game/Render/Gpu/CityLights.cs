using System.Numerics;
using System.Runtime.InteropServices;
using Racer.Core;

namespace Racer.Game.Render.Gpu;

/// <summary>A lamp as the shaders read it. Colour is in candela.</summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct GpuLight
{
    public Vector3 Pos; public float Reach;
    public Vector3 Color; public float Radius;
    public Vector3 Dir; public float Cone;
}

/// <summary>Where the street lamps stand, and which lamps reach each patch of the city.</summary>
public sealed class CityLights
{
    public const float Cell = 8;
    public readonly List<GpuLight> Lights = [];
    public readonly record struct Pole(Vector3 Foot, Vector2 ToRoad, Vector3 Color);
    public readonly List<Pole> Poles = [];
    public int Columns, Rows;

    /// <summary>The white LEDs San Diego now fits, and the sodium lamps it still has.</summary>
    private static readonly Vector3 Led = new(1.0f, 0.82f, 0.62f), Sodium = new(1.0f, 0.55f, 0.18f);

    public CityLights(CityPlan plan)
    {
        const double spacing = 33, back = 0.75;
        foreach (var s in plan.Streets)
        {
            double len = CityPlan.Length(s.Line);
            var color = (s.District * 7 + (int)(s.X0 / 400) + (int)(s.Y0 / 500)) % 4 == 0 ? Sodium : Led;
            int i = 0;
            for (double d = spacing * 0.4; d < len; d += spacing / 2, i++)
            {
                double side = (i & 1) == 0 ? 1 : -1; // staggered from one side to the other
                var at = CityPlan.Cut(s.Line, d, d + 0.5);
                if (at.Count < 2) continue;
                var (nx, ny, _) = CityPlan.Normal(at, 0);
                double off = (s.Half + back) * side, x = at[0].x + nx * off, y = at[0].y + ny * off;
                if (plan.KerbDistance(x, y, 6) < back - 0.25) continue; // that would stand on another street
                float z = (float)(plan.RoadZ(x, y) + CityPlan.KerbHeight);
                var toRoad = new Vector2((float)(-nx * side), (float)(-ny * side));
                Poles.Add(new Pole(new((float)x, (float)y, z), toRoad, color));
                Lights.Add(new GpuLight
                {
                    Pos = new((float)x + toRoad.X * 2.3f, (float)y + toRoad.Y * 2.3f, z + 8.75f), Reach = 28, Color = color * 2300, Radius = 0.16f,
                    Dir = Vector3.Normalize(new(toRoad.X * 0.22f, toRoad.Y * 0.22f, -1)), Cone = 0.20f,
                });
            }
        }
    }

    /// <summary>What a shop window or lobby spills on the pavement: one soft light in front of every few bays.</summary>
    public void AddWindow(Vector3 at, Vector3 outward, Vector3 color) => Lights.Add(new GpuLight
    {
        Pos = at, Reach = 9, Color = color, Radius = 0.9f, Dir = Vector3.Normalize(outward + new Vector3(0, 0, -0.55f)), Cone = -0.1f,
    });

    /// <summary>For each cell, the lamps that reach it: a table of where each cell's list starts, then the lists.</summary>
    public uint[] Grid(SanDiegoMap map)
    {
        Columns = (int)Math.Ceiling(map.MapW / 7.5 / Cell); Rows = (int)Math.Ceiling(map.MapH / 7.5 / Cell);
        var lists = new List<uint>[Columns * Rows];
        for (int i = 0; i < Lights.Count; i++)
        {
            var l = Lights[i]; float reach = l.Reach;
            for (int y = Math.Max(0, (int)((l.Pos.Y - reach) / Cell)); y <= Math.Min(Rows - 1, (int)((l.Pos.Y + reach) / Cell)); y++)
                for (int x = Math.Max(0, (int)((l.Pos.X - reach) / Cell)); x <= Math.Min(Columns - 1, (int)((l.Pos.X + reach) / Cell)); x++)
                {
                    float dx = Math.Max(0, Math.Max(x * Cell - l.Pos.X, l.Pos.X - (x + 1) * Cell)), dy = Math.Max(0, Math.Max(y * Cell - l.Pos.Y, l.Pos.Y - (y + 1) * Cell));
                    if (dx * dx + dy * dy < reach * reach) (lists[y * Columns + x] ??= []).Add((uint)i);
                }
        }
        var grid = new List<uint>(lists.Length * 4);
        uint at = (uint)lists.Length + 1;
        foreach (var l in lists) { grid.Add(at); at += (uint)(l?.Count ?? 0); }
        grid.Add(at);
        foreach (var l in lists) if (l != null) grid.AddRange(l);
        return [.. grid];
    }

    /// <summary>A tapered pole with a mast arm and a flat LED head.</summary>
    public static void Draw(MeshBuilder m, in Pole p)
    {
        uint metal = MeshBuilder.Material(Layer.Metal, Face.Textured, 0, 1), grey = MeshBuilder.Rgb(0x6F7476);
        var road = new Vector3(p.ToRoad, 0); float turn = MathF.Atan2(p.ToRoad.Y, p.ToRoad.X);
        m.Box(p.Foot + new Vector3(0, 0, 0.35f), new(0.19f, 0.19f, 0.35f), turn, metal, grey);
        Tube(m, p.Foot, p.Foot + new Vector3(0, 0, 8.6f), 0.105f, 0.065f, metal, grey);
        Tube(m, p.Foot + new Vector3(0, 0, 8.3f), p.Foot + road * 2.0f + new Vector3(0, 0, 8.85f), 0.045f, 0.035f, metal, grey);
        m.Box(p.Foot + road * 2.3f + new Vector3(0, 0, 8.87f), new(0.38f, 0.16f, 0.055f), turn, metal, grey);
        var c = Vector3.Clamp(p.Color, Vector3.Zero, Vector3.One) * 255; uint lamp = MeshBuilder.Rgb((int)c.X << 16 | (int)c.Y << 8 | (int)c.Z);
        var side = new Vector3(-road.Y, road.X, 0);
        m.Quad(p.Foot + road * 1.99f - side * 0.13f + new Vector3(0, 0, 8.81f), road * 0.62f, side * 0.26f, default, Vector2.One, MeshBuilder.Material(Layer.Metal, Face.Glow, 0, 255), lamp);
    }

    public static void Tube(MeshBuilder m, Vector3 a, Vector3 b, float ra, float rb, uint mat, uint color, int sides = 8)
    {
        var dir = Vector3.Normalize(b - a); var x = Vector3.Normalize(Vector3.Cross(dir, MathF.Abs(dir.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX)); var y = Vector3.Cross(dir, x);
        uint i = (uint)m.Vertices.Count; float len = Vector3.Distance(a, b);
        for (int k = 0; k <= sides; k++)
        {
            float t = k * MathF.Tau / sides; var n = x * MathF.Cos(t) + y * MathF.Sin(t);
            m.Add(a + n * ra, n, new(t * ra, 0), mat, color); m.Add(b + n * rb, n, new(t * ra, len), mat, color);
            if (k == 0) continue;
            uint q = i + (uint)(k - 1) * 2;
            m.Indices.AddRange([q, q + 2, q + 3, q, q + 3, q + 1]);
        }
    }
}
