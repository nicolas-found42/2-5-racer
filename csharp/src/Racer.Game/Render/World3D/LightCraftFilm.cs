using System.Reflection;
using SkiaSharp;

namespace Racer.Game.Render.World3D;

/// <summary>
/// Display-space film look &amp; midpoint-preserving blended logistic tone curve adapted from
/// storytold/lightcraft (crates/film/src/{preset.rs,look.rs,tone.rs}, MIT), paired with CC0
/// blue-noise dithering from storytold/materialcraft (assets/sbs/resources/bluenoise_256.png).
/// Runs strictly on the 3D world buffer before HUD compositing (zero allocations per frame).
/// </summary>
public sealed class LightCraftFilm
{
    public sealed record Preset(
        string Id, string Label, string ShortLabel,
        float KLo, float KHi, float Lift, float Ceiling, float Gamma,
        float Saturation, float Temp, float Tint,
        float ShadowR, float ShadowG, float ShadowB,
        float HighR, float HighG, float HighB,
        bool Mono = false);

    public static readonly Preset[] Presets =
    [
        new("off",       "Off",            "Off",     0.0f, 0.0f, 0.00f, 1.00f, 1.00f, 1.00f,  0.00f,  0.00f,  0.00f,  0.00f,  0.00f,  0.00f,  0.00f,  0.00f),
        // Verified LightCraft Cinematic tone profile (k_lo=1.5, k_hi=3.5, lift=0.03, ceiling=1.0, gamma=0.95)
        new("cinematic", "Cinematic",      "Cine",    1.5f, 3.5f, 0.03f, 1.00f, 0.95f, 1.04f,  0.00f,  0.00f, -0.01f,  0.00f,  0.02f,  0.02f,  0.01f, -0.01f),
        // CineStill 800T: tungsten teal shadows + warm sodium streetlamp highlights
        new("cinestill", "CineStill 800T", "800T",    1.6f, 3.6f, 0.02f, 1.00f, 0.94f, 1.12f, -0.06f,  0.02f, -0.03f,  0.02f,  0.05f,  0.05f,  0.02f, -0.04f),
        // Portra 400: warm natural film print with gentle highlight roll-off
        new("portra",    "Portra 400",     "Portra",  1.3f, 2.8f, 0.03f, 0.99f, 0.97f, 0.96f,  0.05f,  0.01f,  0.01f,  0.01f, -0.01f,  0.03f,  0.02f, -0.02f),
        // Ektar 100: vivid saturated color negative with crisp contrast
        new("ektar",     "Ektar 100",      "Ektar",   1.8f, 3.8f, 0.01f, 1.00f, 0.92f, 1.24f,  0.03f, -0.01f, -0.01f,  0.00f,  0.01f,  0.04f,  0.01f, -0.02f),
        // Superia 400: Fuji emerald shadows + clean cool midtones
        new("superia",   "Superia 400",    "Superia", 1.4f, 3.2f, 0.02f, 1.00f, 0.96f, 1.06f, -0.03f,  0.04f, -0.02f,  0.03f,  0.01f,  0.01f,  0.00f,  0.02f),
        // Gold 200: warm California coastal dusk
        new("gold",      "Gold 200",       "Gold",    1.4f, 3.1f, 0.02f, 1.00f, 0.95f, 1.10f,  0.09f,  0.01f,  0.02f,  0.01f, -0.02f,  0.05f,  0.03f, -0.03f),
        // Monochrome: Rec. 709 silver-gelatin B&W print
        new("mono",      "Monochrome",     "Mono",    1.7f, 3.7f, 0.02f, 1.00f, 0.94f, 0.00f,  0.00f,  0.00f,  0.00f,  0.00f,  0.00f,  0.00f,  0.00f,  0.00f, Mono: true),
    ];

    private static readonly byte[] BlueNoise = LoadBlueNoise(out _blueNoiseFromResource);
    private static bool _blueNoiseFromResource;
    private Preset _preset = Presets[0];
    private readonly byte[] _toneLut = new byte[256];

    public LightCraftFilm() => SetPreset("off");

    public string CurrentId => _preset.Id;
    public string CurrentLabel => _preset.Label;
    public bool IsActive => _preset.Id != "off";

    public static byte[] BlueNoiseTile => BlueNoise;
    public static bool BlueNoiseFromResource => _blueNoiseFromResource;

    public void SetPreset(string? id)
    {
        var next = Presets.FirstOrDefault(p => p.Id == id) ?? Presets[0];
        _preset = next;
        for (int i = 0; i < 256; i++)
            _toneLut[i] = (byte)Math.Clamp((int)MathF.Round(ApplyTone(i / 255f, next) * 255f), 0, 255);
    }

    private static float Sigmoid(float x) => 1f / (1f + MathF.Exp(-x));

    /// <summary>Symmetric logistic pinned at (0, 0), (0.5, 0.5), and (1, 1) (storytold/lightcraft tone.rs).</summary>
    private static float SCurve(float y, float k)
    {
        if (k <= 1e-6f) return y;
        float half = Sigmoid(k * 0.5f) - 0.5f;
        return Math.Clamp(0.5f + 0.5f * (Sigmoid(k * (y - 0.5f)) - 0.5f) / half, 0f, 1f);
    }

    private static float Smoothstep(float x)
    {
        float t = Math.Clamp(x, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>LightCraft midpoint-preserving blended logistic display tone curve (monotone on [0, 1] with exact lift &amp; ceiling).</summary>
    public static float ApplyTone(float x, Preset p)
    {
        x = Math.Clamp(x, 0f, 1f);
        if (p.Id == "off") return x;
        float y = MathF.Pow(x, p.Gamma);
        if (MathF.Abs(p.KLo - p.KHi) <= 1e-6f) y = SCurve(y, p.KLo);
        else
        {
            float w = Smoothstep((y - 0.3f) / 0.4f);
            y = SCurve(y, p.KLo) * (1f - w) + SCurve(y, p.KHi) * w;
        }
        return Math.Clamp(p.Lift + y * (p.Ceiling - p.Lift), 0f, 1f);
    }

    /// <summary>Copy BGRA buffer from software rasterizer to SKBitmap, applying active LightCraft grade + blue-noise dither.</summary>
    public void CopyAndGrade(ReadOnlySpan<uint> src, Span<uint> dst, int w, int h)
    {
        var p = _preset;
        if (p.Id == "off")
        {
            src.CopyTo(dst);
            return;
        }

        var bn = BlueNoise;
        var lut = _toneLut;
        float sat = p.Saturation;
        float wbR = 1f + p.Temp * 0.85f + p.Tint * 0.15f;
        float wbG = 1f - p.Tint * 0.25f;
        float wbB = 1f - p.Temp * 0.85f + p.Tint * 0.20f;
        bool mono = p.Mono;
        float shR = p.ShadowR, shG = p.ShadowG, shB = p.ShadowB;
        float hiR = p.HighR, hiG = p.HighG, hiB = p.HighB;

        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            int bnRow = (y & 255) << 8;
            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                uint px = src[idx];
                uint alpha = px & 0xFF000000u;
                int b0 = (int)(px & 255u);
                int g0 = (int)((px >> 8) & 255u);
                int r0 = (int)((px >> 16) & 255u);

                // 1. LightCraft logistic tone curve via precomputed LUT
                float r = lut[r0] * (1f / 255f);
                float g = lut[g0] * (1f / 255f);
                float b = lut[b0] * (1f / 255f);

                // 2. White balance + Rec. 709 luminance saturation + shadow/highlight split toning
                r *= wbR; g *= wbG; b *= wbB;
                float lum = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                if (mono) { r = lum; g = lum; b = lum; }
                else
                {
                    r = lum + (r - lum) * sat;
                    g = lum + (g - lum) * sat;
                    b = lum + (b - lum) * sat;
                    float shW = (1f - lum) * (1f - lum);
                    float hiW = lum * lum;
                    r += shR * shW + hiR * hiW;
                    g += shG * shW + hiG * hiW;
                    b += shB * shW + hiB * hiW;
                }

                // 3. CC0 MaterialCraft blue-noise dither (+/- 0.7 LSB) eliminating 8-bit gradient banding
                float d = (bn[bnRow | (x & 255)] * (1f / 255f) - 0.5f) * 1.4f;
                uint rb = (uint)Math.Clamp((int)(r * 255f + d + 0.5f), 0, 255);
                uint gb = (uint)Math.Clamp((int)(g * 255f + d + 0.5f), 0, 255);
                uint bb = (uint)Math.Clamp((int)(b * 255f + d + 0.5f), 0, 255);
                dst[idx] = alpha | (rb << 16) | (gb << 8) | bb;
            }
        }
    }

    private static byte[] LoadBlueNoise(out bool loadedFromResource)
    {
        var arr = new byte[256 * 256];
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("textures/bluenoise_256.png");
        if (stream != null)
        {
            using var bmp = SKBitmap.Decode(stream);
            if (bmp != null && bmp.Width == 256 && bmp.Height == 256)
            {
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                        arr[(y << 8) | x] = bmp.GetPixel(x, y).Red;
                loadedFromResource = true;
                return arr;
            }
        }
        loadedFromResource = false;
        // Deterministic fallback if resource unavailable
        for (int i = 0; i < arr.Length; i++)
            arr[i] = (byte)(MaterialNoise.PcgHash((uint)(i & 255), (uint)(i >> 8), 17u) >> 24);
        return arr;
    }
}
