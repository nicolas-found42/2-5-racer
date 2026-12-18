using SkiaSharp;

namespace Racer.Game.Render;

/// <summary>Helpers for the premultiplied BGRA bitmaps every canvas in the game uses.</summary>
public static class Pixels
{
    public static SKBitmap Make(int w, int h) => new(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul));

    /// <summary>Round half to even and clamp to a byte, like a canvas Uint8ClampedArray.</summary>
    public static byte Clamp8(double v) => v <= 0 ? (byte)0 : v >= 255 ? (byte)255 : (byte)Math.Round(v);

    public static void Put(Span<byte> px, int i, int r, int g, int b, int a)
    {
        px[i] = (byte)((b * a + 127) / 255); px[i + 1] = (byte)((g * a + 127) / 255); px[i + 2] = (byte)((r * a + 127) / 255); px[i + 3] = (byte)a;
    }

    public static SKSamplingOptions Nearest => new(SKFilterMode.Nearest, SKMipmapMode.None);
    public static SKSamplingOptions Linear => new(SKFilterMode.Linear, SKMipmapMode.None);

    public static SKColor Css(int rgb, byte a = 255) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, a);

    /// <summary>Parse "#rgb", "#rrggbb", "#rrggbbaa" or "rgba(r,g,b,a)".</summary>
    public static SKColor Css(string s)
    {
        if (s.StartsWith('#'))
        {
            string h = s[1..];
            if (h.Length == 3) h = string.Concat(h.Select(c => "" + c + c));
            byte r = Convert.ToByte(h[..2], 16), g = Convert.ToByte(h[2..4], 16), b = Convert.ToByte(h[4..6], 16);
            return new SKColor(r, g, b, h.Length >= 8 ? Convert.ToByte(h[6..8], 16) : (byte)255);
        }
        var parts = s[(s.IndexOf('(') + 1)..s.IndexOf(')')].Split(',');
        double a = parts.Length > 3 ? double.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture) : 1;
        return new SKColor(byte.Parse(parts[0].Trim()), byte.Parse(parts[1].Trim()), byte.Parse(parts[2].Trim()), Clamp8(a * 255));
    }
}
