using System.Numerics;
using Racer.Core;

namespace Racer.Game.Render.Gpu;

/// <summary>Dresses a building's collision box: a shop or lobby at the street, storeys of windows, ledges, a parapet and the machinery on the roof.</summary>
public static class BuildingMesh
{
    private sealed record Look(Wall Upper, Wall Street, Layer Skin, int[] Tints, float Bay, float Storey, float Street0);

    private static readonly Look
        Tower = new(Wall.Curtain, Wall.Lobby, Layer.Metal, [0x2A3A48, 0x35424A, 0x4A4438, 0x26343C], 3.0f, 3.9f, 6.0f),
        Office = new(Wall.Ribbon, Wall.Lobby, Layer.Concrete, [0xB9B2A4, 0x9FA3A6, 0xC7BBA5, 0x8C8780], 4.2f, 3.8f, 5.0f),
        BrickBlock = new(Wall.Punched, Wall.Shop, Layer.Brick, [0xFFFFFF, 0xE8D8CC, 0xD9C2B4], 2.6f, 3.6f, 4.6f),
        DarkBrickBlock = new(Wall.Punched, Wall.Shop, Layer.DarkBrick, [0xFFFFFF, 0xE6E0DA], 2.4f, 3.5f, 4.6f),
        StuccoShop = new(Wall.Punched, Wall.Shop, Layer.Stucco, [0xE9DCC3, 0xD9C6A6, 0xC9D0CC, 0xE3C9B0], 3.0f, 3.4f, 4.4f),
        Flats = new(Wall.Homes, Wall.Shop, Layer.Stucco, [0xDCD3C2, 0xC4CBC9, 0xD2B99C, 0xB7BDB4], 3.6f, 3.1f, 4.4f),
        Mission = new(Wall.Punched, Wall.Punched, Layer.Plaster, [0xE8DAC0, 0xDCC7A4, 0xEDE3D2], 3.2f, 3.9f, 4.4f),
        Works = new(Wall.Shed, Wall.Shed, Layer.Corrugated, [0xB6BDC0, 0x9AA7A6, 0xC4B79C], 6.0f, 6.0f, 6.0f);

    /// <summary>The map's styles: 0 Gaslamp brick, 1 downtown, 2 harbour, 3 Midway commercial, 4 Balboa Park.</summary>
    private static Look Choose(in SdBuilding b)
    {
        float h = b.Height / 7.5f; int r = b.Seed % 100;
        return b.Style switch
        {
            0 => r < 45 ? BrickBlock : r < 75 ? DarkBrickBlock : StuccoShop,
            1 => h > 34 ? (r < 65 ? Tower : Office) : h > 18 ? (r < 40 ? Office : r < 75 ? Flats : DarkBrickBlock) : r < 50 ? BrickBlock : StuccoShop,
            2 => h > 24 ? (r < 40 ? Flats : Office) : r < 35 ? Works : r < 70 ? StuccoShop : Flats,
            4 => Mission,
            _ => h > 22 ? (r < 50 ? Office : Flats) : r < 30 ? Works : r < 70 ? StuccoShop : BrickBlock,
        };
    }

    public static void Add(MeshBuilder m, SanDiegoMap map, in SdBuilding b, CityLights lights)
    {
        const float U = 7.5f;
        var look = Choose(b);
        var rng = new Random(b.Seed * 7919 + (int)b.X);
        float hx = b.HalfW / U, hy = b.HalfD / U, height = b.Height / U, cx = b.X / U, cy = b.Y / U;
        float cos = MathF.Cos(b.Rot), sin = MathF.Sin(b.Rot);
        // Stand on the lowest corner so no wall floats on a slope.
        float low = float.MaxValue, high = float.MinValue;
        foreach (var (sx, sy) in ((int, int)[])[(-1, -1), (1, -1), (1, 1), (-1, 1)])
        {
            float corner = (float)(map.HeightAt((cx + (sx * hx * cos - sy * hy * sin)) * U, (cy + (sx * hx * sin + sy * hy * cos)) * U) + 0.8) / U + 0.15f;
            low = Math.Min(low, corner); high = Math.Max(high, corner);
        }
        uint tint = MeshBuilder.Rgb(look.Tints[rng.Next(look.Tints.Length)], (byte)rng.Next(256));
        float street = Math.Min(look.Street0, height);
        int storeys = Math.Max(0, (int)MathF.Round((height - street) / look.Storey));
        height = street + storeys * look.Storey;
        // Towers step in above a podium; the setback stays inside the collision box.
        int podium = look.Upper == Wall.Curtain && storeys > 9 && Math.Min(hx, hy) > 5 ? 2 + rng.Next(3) : storeys;
        float setback = podium < storeys ? 1.2f + 1.3f * rng.NextSingle() : 0;
        var turn = b.Rot;
        Vector3 At(float x, float y, float z) => new(cx + x * cos - y * sin, cy + x * sin + y * cos, z);

        void Ring(float w, float d, float z0, int floors, float storey, Wall wall)
        {
            for (int side = 0; side < 4; side++)
            {
                float wide = side % 2 == 0 ? w : d; int bays = Math.Max(1, (int)MathF.Round(2 * wide / (wall == Wall.Shop ? 4.0f : look.Bay)));
                var (a, u) = side switch
                {
                    0 => (At(w, -d, z0), At(-w, -d, z0)),
                    1 => (At(w, d, z0), At(w, -d, z0)),
                    2 => (At(-w, d, z0), At(w, d, z0)),
                    _ => (At(-w, -d, z0), At(-w, d, z0)),
                };
                uint mat = MeshBuilder.Material(look.Skin, Face.Facade, wall, (byte)Math.Clamp(MathF.Round(20 * wide / bays), 1, 255), (byte)MathF.Round(storey * 10));
                m.Quad(a, u - a, new(0, 0, floors * storey), default, new(bays, floors), mat, tint);
            }
        }
        void Plain(float w, float d, float z0, float z1, uint mat, uint color, bool top) { m.Box(At(0, 0, (z0 + z1) / 2), new(w, d, (z1 - z0) / 2), turn, mat, color, !top); }

        uint trim = MeshBuilder.Material(Layer.Concrete, Face.Textured, 0, 1), trimColor = MeshBuilder.Rgb(look.Upper == Wall.Curtain ? 0x4A5052 : 0xC9BFAE);
        uint skin = MeshBuilder.Material(look.Skin, Face.Textured, 0, 1);
        // A plinth takes up the slope.
        float ground = high;
        Plain(hx + 0.03f, hy + 0.03f, low - 0.6f, ground + 0.05f, trim, MeshBuilder.Rgb(0x8E8A82), true);
        Ring(hx, hy, ground, 1, street, look.Street);
        float z = ground + street;
        if (storeys > 0)
        {
            if (look.Upper != Wall.Curtain) Plain(hx + 0.14f, hy + 0.14f, z - 0.16f, z + 0.10f, trim, trimColor, false);
            Ring(hx, hy, z, podium, look.Storey, look.Upper);
            z += podium * look.Storey;
        }
        float w1 = hx, d1 = hy;
        if (podium < storeys)
        {
            Roof(m, At(0, 0, z), w1, d1, turn, rng, 0.9f, skin, tint, trim, trimColor, false);
            w1 -= setback; d1 -= setback;
            Ring(w1, d1, z, storeys - podium, look.Storey, look.Upper);
            z += (storeys - podium) * look.Storey;
        }
        Roof(m, At(0, 0, z), w1, d1, turn, rng, look.Upper == Wall.Curtain ? 1.6f : 1.0f, skin, tint, trim, trimColor, true);
        if (look.Street is Wall.Shop or Wall.Lobby)
            for (int side = 0; side < 4; side++)
            {
                float wide = side % 2 == 0 ? hx : hy; int n = Math.Max(1, (int)MathF.Round(2 * wide / 7));
                for (int i = 0; i < n; i++)
                {
                    float a = -wide + (i + 0.5f) * 2 * wide / n; const float off = 0.25f, up = 2.6f;
                    var (p, o) = side switch
                    {
                        0 => (At(a, -hy - off, ground + up), At(0, -1, 0) - At(0, 0, 0)),
                        1 => (At(hx + off, a, ground + up), At(1, 0, 0) - At(0, 0, 0)),
                        2 => (At(a, hy + off, ground + up), At(0, 1, 0) - At(0, 0, 0)),
                        _ => (At(-hx - off, a, ground + up), At(-1, 0, 0) - At(0, 0, 0)),
                    };
                    lights.AddWindow(p, o, Vector3.Lerp(new(1.0f, 0.66f, 0.36f), new(0.95f, 0.92f, 0.9f), rng.NextSingle()) * (look.Street == Wall.Shop ? 34 : 24) * (0.4f + rng.NextSingle()));
                }
            }
        if (look.Street == Wall.Shop) Awnings(m, At, hx, hy, ground, turn, rng);
    }

    private static void Roof(MeshBuilder m, Vector3 o, float w, float d, float turn, Random rng, float parapet, uint skin, uint tint, uint trim, uint trimColor, bool machinery)
    {
        var x = new Vector3(MathF.Cos(turn), MathF.Sin(turn), 0); var y = new Vector3(-x.Y, x.X, 0); var up = Vector3.UnitZ;
        m.Quad(o - x * w + y * d, x * 2 * w, -y * 2 * d, default, new(2 * w, 2 * d), MeshBuilder.Material(Layer.Gravel, Face.Textured), MeshBuilder.Rgb(0x9A968E));
        // Parapet: four thin walls with a coping, just outside the wall below.
        const float t = 0.14f;
        for (int s = 0; s < 4; s++)
        {
            var (n, a, ha, hn) = s switch { 0 => (-y, x, w, d), 1 => (x, y, d, w), 2 => (y, -x, w, d), _ => (-x, -y, d, w) };
            float along = MathF.Atan2(a.Y, a.X);
            m.Box(o + n * (hn - t) + up * (parapet / 2), new(ha, t, parapet / 2), along, skin, tint);
            m.Box(o + n * (hn - t) + up * (parapet + 0.05f), new(ha + 0.07f, t + 0.07f, 0.06f), along, trim, trimColor, true);
        }
        if (!machinery || Math.Min(w, d) < 2.5f) return;
        uint metal = MeshBuilder.Material(Layer.Metal, Face.Textured, 0, 1);
        int units = 1 + rng.Next(4);
        for (int i = 0; i < units; i++)
        {
            float bx = 0.8f + rng.NextSingle() * 1.2f, by = 0.7f + rng.NextSingle() * 0.8f, bz = 0.6f + rng.NextSingle() * 0.7f;
            float px = (rng.NextSingle() * 2 - 1) * Math.Max(0, w - bx - 1), py = (rng.NextSingle() * 2 - 1) * Math.Max(0, d - by - 1);
            m.Box(o + x * px + y * py + up * (bz + 0.2f), new(bx, by, bz), turn, metal, MeshBuilder.Rgb(0xA9ADAE), true);
        }
        // Stair head or lift room.
        float hw = Math.Min(w * 0.45f, 3.2f), hd = Math.Min(d * 0.45f, 2.6f), hz = 1.4f + rng.NextSingle();
        m.Box(o + x * (w - hw - 1) * (rng.NextSingle() * 1.6f - 0.8f) + up * hz, new(hw, hd, hz), turn, skin, tint);
    }

    private static readonly int[] Cloth = [0x7A1F1C, 0x1D3B2C, 0x20304E, 0x8A6A2A, 0x3A3A3C, 0xA99C84];

    private static void Awnings(MeshBuilder m, Func<float, float, float, Vector3> at, float hx, float hy, float ground, float turn, Random rng)
    {
        uint mat = MeshBuilder.Material(Layer.Stucco, Face.Textured, 0, 1);
        for (int side = 0; side < 4; side++)
        {
            float wide = side % 2 == 0 ? hx : hy, off = side % 2 == 0 ? hy : hx; int bays = Math.Max(1, (int)MathF.Round(2 * wide / 4.0f)); float bay = 2 * wide / bays;
            uint color = MeshBuilder.Rgb(Cloth[rng.Next(Cloth.Length)]);
            if (rng.Next(100) < 35) continue;
            for (int i = 0; i < bays; i++)
            {
                if (rng.Next(100) < 25) continue;
                float c = -wide + (i + 0.5f) * bay, half = bay / 2 - 0.22f; const float depth = 1.15f, top = 3.45f, drop = 0.65f;
                Vector3 P(float a, float o, float z) => side switch { 0 => at(a, -off - o, ground + z), 1 => at(off + o, a, ground + z), 2 => at(-a, off + o, ground + z), _ => at(-off - o, -a, ground + z) };
                Vector3 l = P(c - half, depth, top - drop), r = P(c + half, depth, top - drop), l1 = P(c - half, 0.02f, top), r1 = P(c + half, 0.02f, top);
                m.Quad(r, l - r, r1 - r, default, new(2 * half, 1.3f), mat, color);
                m.Quad(r - new Vector3(0, 0, 0.22f), l - r, new(0, 0, 0.22f), default, new(2 * half, 0.22f), mat, color);
            }
        }
    }
}
