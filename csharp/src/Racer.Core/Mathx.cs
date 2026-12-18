namespace Racer.Core;

/// <summary>Maths, seeded noise and colour helpers shared by the sim and the renderer (js/util.js).</summary>
public static class Mathx
{
    public const double Tau = Math.PI * 2;

    public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
    public static double Lerp(double a, double b, double t) => a + (b - a) * t;
    public static double Sign(double v) => v < 0 ? -1 : v > 0 ? 1 : 0;
    public static double Smooth(double t) => t * t * (3 - 2 * t);

    /// <summary>Signed shortest angle from b to a, in (-pi, pi].</summary>
    public static double AngDiff(double a, double b)
    {
        double d = (a - b) % Tau;
        if (d > Math.PI) d -= Tau; else if (d < -Math.PI) d += Tau;
        return d;
    }

    /// <summary>JavaScript's `x | 0`: wrap a double to a signed 32 bit integer.</summary>
    public static int ToInt32(double x) => double.IsFinite(x) ? unchecked((int)(long)Math.Truncate(x)) : 0;

    /// <summary>JavaScript's Math.round: halves go toward positive infinity.</summary>
    public static double JsRound(double x) => Math.Floor(x + 0.5);

    /// <summary>Seeded random numbers in [0, 1), identical to the browser's mulberry32.</summary>
    public sealed class Mulberry32(uint seed)
    {
        private uint _a = seed;
        public double Next()
        {
            unchecked
            {
                _a += 0x6D2B79F5;
                uint t = _a;
                t = (uint)(Mul(t ^ (t >> 15), t | 1));
                t ^= t + (uint)Mul(t ^ (t >> 7), t | 61);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
    }

    private static int Mul(uint a, uint b) => unchecked((int)(a * b));

    public static uint Hash2(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(Mul((uint)x, 0x27d4eb2d) ^ Mul((uint)y, 0x165667b1) ^ Mul((uint)s, 0x9e3779b1));
            h = (uint)Mul(h ^ (h >> 15), 0x85ebca6b);
            h = (uint)Mul(h ^ (h >> 13), 0xc2b2ae35);
            return h ^ (h >> 16);
        }
    }

    public static double Hashf(double x, double y, double s) => Hash2(ToInt32(x), ToInt32(y), ToInt32(s)) / 4294967296.0;

    public static int ShadeCol(int c, double f)
    {
        double r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
        if (f <= 1) { r *= f; g *= f; b *= f; }
        else { double t = f - 1; r += (255 - r) * t; g += (255 - g) * t; b += (255 - b) * t; }
        return (ClampByte(r) << 16) | (ClampByte(g) << 8) | ClampByte(b);
    }

    private static int ClampByte(double v) => (int)Clamp(ToInt32(v), 0, 255);

    public static string FmtTime(double? t)
    {
        if (t is not double v || !double.IsFinite(v)) return "--:--.--";
        int m = (int)Math.Floor(v / 60);
        double s = v - m * 60;
        return m + ":" + (s < 10 ? "0" : "") + s.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }
}
