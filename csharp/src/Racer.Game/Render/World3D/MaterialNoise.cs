using SkiaSharp;

namespace Racer.Game.Render.World3D;

/// <summary>
/// Deterministic PCG3D integer-hash noise & procedural surface generators adapted from
/// storytold/texturecraft (crates/texel/src/noise.rs, MIT) and storytold/materialcraft
/// asphalt/concrete layering. Bakes tileable micro-grain LUTs once at startup (zero per-frame allocs).
/// </summary>
public static class MaterialNoise
{
    public const int TileSize = 128;
    public const int TileMask = TileSize - 1;

    /// <summary>Precomputed tileable asphalt aggregate & micro-wear offset in [-14..+14] RGB units.</summary>
    public static readonly sbyte[] AsphaltGrain = BakeAsphaltTile();

    /// <summary>TextureCraft PCG3D integer hash (deterministic across all CPUs/OSes via unchecked uint math).</summary>
    public static uint PcgHash(uint x, uint y, uint z)
    {
        unchecked
        {
            x = x * 1664525u + 1013904223u;
            y = y * 1664525u + 1013904223u;
            z = z * 1664525u + 1013904223u;
            x += y * z; y += z * x; z += x * y;
            x ^= x >> 16; y ^= y >> 16; z ^= z >> 16;
            x += y * z; y += z * x; z += x * y;
            return x ^ y ^ z;
        }
    }

    public static float Value2D(float x, float y, int period, uint seed)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float fx = x - x0, fy = y - y0;
        float ux = fx * fx * (3f - 2f * fx);
        float uy = fy * fy * (3f - 2f * fy);
        uint Mod(int v) => (uint)(((v % period) + period) % period);
        uint ax = Mod(x0), bx = Mod(x0 + 1), ay = Mod(y0), by = Mod(y0 + 1);
        float h00 = (PcgHash(ax, ay, seed) & 0xFFFFu) * (1f / 65535f);
        float h10 = (PcgHash(bx, ay, seed) & 0xFFFFu) * (1f / 65535f);
        float h01 = (PcgHash(ax, by, seed) & 0xFFFFu) * (1f / 65535f);
        float h11 = (PcgHash(bx, by, seed) & 0xFFFFu) * (1f / 65535f);
        float top = h00 + (h10 - h00) * ux;
        float bot = h01 + (h11 - h01) * ux;
        return top + (bot - top) * uy;
    }

    public static float FbmPeriodic(float u, float v, int baseFreq, int octaves, uint seed)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        int freq = baseFreq;
        for (int o = 0; o < octaves; o++)
        {
            sum += amp * Value2D(u * freq, v * freq, freq, seed + (uint)o * 31u);
            norm += amp;
            amp *= 0.5f;
            freq *= 2;
        }
        return sum / MathF.Max(1e-5f, norm);
    }

    private static sbyte[] BakeAsphaltTile()
    {
        var tile = new sbyte[TileSize * TileSize];
        for (int y = 0; y < TileSize; y++)
            for (int x = 0; x < TileSize; x++)
            {
                float u = x / (float)TileSize, v = y / (float)TileSize;
                // Layered MaterialCraft asphalt: coarse patch variation + medium aggregate + fine stone flecks
                float macro = FbmPeriodic(u, v, 4, 3, 101u) - 0.5f;
                float fine = ((PcgHash((uint)x, (uint)y, 409u) & 0xFFu) * (1f / 255f)) - 0.5f;
                float val = macro * 13f + fine * 10f;
                tile[(y << 7) | x] = (sbyte)Math.Clamp((int)MathF.Round(val), -14, 14);
            }
        return tile;
    }

    /// <summary>
    /// Bake a restrained TextureCraft procedural concrete finish onto the cached Showroom/Free Roam studio floor.
    /// Runs once per window resize inside GameUi.Studio (zero per-frame driving cost).
    /// </summary>
    public static void DrawStudioConcrete(SKCanvas c, SKRect floorRect)
    {
        const int tw = 128, th = 128;
        using var tile = new SKBitmap(tw, th, SKColorType.Bgra8888, SKAlphaType.Premul);
        var span = tile.GetPixelSpan();
        for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                float u = x / (float)tw, v = y / (float)th;
                float blotch = FbmPeriodic(u, v, 4, 3, 73u) - 0.5f;
                float pores = ((PcgHash((uint)x, (uint)y, 991u) & 0xFFu) * (1f / 255f)) - 0.5f;
                float delta = blotch * 22f + pores * 11f;
                byte lum = (byte)Math.Clamp((int)MathF.Round(128f + delta), 98, 158);
                int idx = (y * tw + x) * 4;
                // Subtle alpha overlay so existing gradient & bay lines show cleanly through
                byte a = 32;
                byte pm = (byte)((lum * a) / 255);
                span[idx] = pm; span[idx + 1] = pm; span[idx + 2] = pm; span[idx + 3] = a;
            }
        using var shader = SKShader.CreateBitmap(tile, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat);
        using var paint = new SKPaint { Shader = shader, BlendMode = SKBlendMode.Overlay };
        c.DrawRect(floorRect, paint);
    }
}
