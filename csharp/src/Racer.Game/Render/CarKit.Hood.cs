using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private const int CarbonHi = 0x565d6b, CarbonDark = 0x20242d, Mouth = 0x0a0b0f;

    private static void Hood(Builder b, CarFit f, int style, int color)
    {
        switch (style)
        {
            case 1: HoodScoop(b, f); break;
            case 2: HoodTwinVents(b, f); break;
            case 3: HoodDome(b, f); break;
            case 4: HoodCarbon(b, f); break;
            default: HoodGills(b, f); break;
        }
    }

    private static (double Xa, double Xb, double Len, double Half) HoodArea(CarFit f)
    {
        double xa = f.Hx + 1.5, xb = f.X1 - Math.Max(2.2, 0.035 * f.L);
        if (xb - xa < 12) { xa = f.Hx + 0.7; xb = f.X1 - 1.8; }
        if (xb - xa < 7) { xa = f.Hx + 0.3; xb = Math.Min(f.X1 - 1.0, xa + 7); }
        double half = Math.Max(4.0, f.Hw * 0.72);
        return (xa, xb, Math.Max(3, xb - xa), half);
    }

    /// <summary>Raised conforming hood mound: fitted feather rings follow the measured hood top surface.</summary>
    private static void HoodMound(Builder b, CarFit f, double xa, double xb, Func<double, double> halfWidth,
        Func<double, double, double> relief, int rgb, int gloss = 90, int nx = 7, int ny = 5, double zBase = -0.8, int flags = 0)
    {
        if (xb <= xa) return;
        var rings = new List<V3[]>();
        for (int i = 0; i < nx; i++)
        {
            double t = i / (double)(nx - 1), x = xa + (xb - xa) * t;
            double hw = Math.Max(1.2, halfWidth(t));
            var ring = new List<V3>(ny * 2);
            for (int j = 0; j < ny; j++)
            {
                double s = -1 + 2.0 * j / (ny - 1), y = f.Yc + s * hw;
                double top = TopSurf(f, x, y) + Math.Max(0.08, relief(t, s));
                ring.Add(new V3(x, y, top));
            }
            for (int j = ny - 1; j >= 0; j--)
            {
                double s = -1 + 2.0 * j / (ny - 1), y = f.Yc + s * (hw + 0.55);
                ring.Add(new V3(x, y, TopSurf(f, x, y) + zBase));
            }
            rings.Add([.. ring]);
        }
        b.With(rgb, () => b.Loft(rings), gloss, flags);
    }

    /// <summary>A flat-topped strip following the hood surface between y = Y0(t) and Y1(t).</summary>
    private static void HoodStrip(Builder b, CarFit f, double xa, double xb, Func<double, (double Y0, double Y1)> range,
        double zBase, double zTop, int rgb, int gloss = 60, int nx = 4, int ny = 2, int flags = 0)
    {
        if (xb <= xa) return;
        ny = Math.Max(2, ny);
        var rings = new List<V3[]>();
        for (int i = 0; i < nx; i++)
        {
            double t = i / (double)(nx - 1), x = xa + (xb - xa) * t;
            var (y0, y1) = range(t);
            if (y1 < y0) (y0, y1) = (y1, y0);
            if (y1 - y0 < 0.35) y1 = y0 + 0.35;
            var ring = new List<V3>(ny * 2);
            for (int j = 0; j < ny; j++)
            {
                double y = y0 + (y1 - y0) * j / (ny - 1);
                ring.Add(new V3(x, y, TopSurf(f, x, y) + zTop));
            }
            for (int j = ny - 1; j >= 0; j--)
            {
                double y = y0 + (y1 - y0) * j / (ny - 1);
                ring.Add(new V3(x, y, TopSurf(f, x, y) + zBase));
            }
            rings.Add([.. ring]);
        }
        b.With(rgb, () => b.Loft(rings), gloss, flags);
    }

    /// <summary>Dark floor, carbon picture frame and working louvers for a vent opening on the hood.</summary>
    private static void HoodLouverVent(Builder b, CarFit f, double xa, double xb, double yCenter, double halfW,
        double frameW, double lift, int slats, int frameRgb = Carbon, int slatRgb = Carbon, int nx = 5)
    {
        if (xb <= xa || halfW < 1.8) return;
        double fw = Math.Min(frameW, Math.Max(0.5, halfW * 0.32));
        double x0 = xa, x1 = xb, yc = yCenter;
        HoodStrip(b, f, x0 + fw, x1 - fw, _ => (yc - halfW + fw, yc + halfW - fw), lift + 0.06, lift + 0.26, Deeper, 140, nx, 3, 127);
        // side rails
        HoodStrip(b, f, x0, x1, _ => (yc - halfW, yc - halfW + fw), lift - 0.08, lift + 0.62, frameRgb, 65, nx, 2);
        HoodStrip(b, f, x0, x1, _ => (yc + halfW - fw, yc + halfW), lift - 0.08, lift + 0.62, frameRgb, 65, nx, 2);
        // front and rear bars
        HoodStrip(b, f, x0, x0 + fw, _ => (yc - halfW, yc + halfW), lift - 0.08, lift + 0.62, frameRgb, 65, 2, 3);
        HoodStrip(b, f, x1 - fw, x1, _ => (yc - halfW, yc + halfW), lift - 0.08, lift + 0.62, frameRgb, 65, 2, 3);
        HoodStrip(b, f, x0 + 0.12, x0 + Math.Min(fw, 0.75), _ => (yc - halfW + fw, yc + halfW - fw), lift + 0.60, lift + 0.76, CarbonHi, 85, 2, 3);
        int n = Math.Clamp(slats, 2, 7);
        double inner0 = x0 + fw + 0.75, inner1 = x1 - fw - 0.75;
        if (inner1 - inner0 < 3.0) { n = Math.Clamp((int)Math.Round((inner1 - inner0 + 1.2) / 1.7), 2, 3); inner0 = x0 + fw + 0.45; inner1 = x1 - fw - 0.45; }
        if (inner1 <= inner0) return;
        for (int k = 0; k < n; k++)
        {
            double xc = inner0 + (inner1 - inner0) * (n == 1 ? 0.5 : k / (double)(n - 1));
            double half = Math.Min(0.55, (inner1 - inner0) / Math.Max(3.0, n * 2.2));
            var (ylo, yhi) = (yc - halfW + fw + 0.15, yc + halfW - fw - 0.15);
            HoodStrip(b, f, xc - half, xc + half, _ => (ylo, yhi), lift + 0.24, lift + 0.58, slatRgb, 70, 2, 3);
            HoodStrip(b, f, xc + half * 0.2, xc + half, _ => (ylo, yhi), lift + 0.56, lift + 0.74, CarbonHi, 85, 2, 3);
        }
    }

    private static void HoodScoop(Builder b, CarFit f)
    {
        var (xa, xb, hl, hHalf) = HoodArea(f);
        double sw = Math.Clamp(0.40 * hHalf, 5.5, 11.5);
        double len = Math.Clamp(0.40 * hl, 14, 23) * Math.Min(1.0, hl / 24.0);
        len = Math.Max(9, len);
        double xf = xb - Math.Min(0.10 * hl, 5.0);
        double xr = Math.Max(xa + 2.5, xf - len);
        xf = Math.Max(xf, xr + 7.5);
        double hs = Math.Clamp(0.085 * f.H, 2.8, Muscle(f) || Utility(f) ? 5.4 : 3.6);
        double rearRatio = 0.42;
        double Half(double t) => sw * (rearRatio + (1 - rearRatio) * Smooth(t));
        double Relief(double t, double s)
        {
            double along = 0.10 + 0.90 * Smooth(t);
            double crown = 0.20 + 0.80 * (1 - Math.Pow(Math.Abs(s), 1.8));
            return 0.40 + hs * along * crown;
        }
        HoodMound(b, f, xr, xf, Half, Relief, b.Skin, 105, 8, 5);
        // Recessed dark mouth under a carbon brow, sized down so it blends into the hood.
        double baseZ = TopSurf(f, xf, f.Yc) + 0.65;
        double topZ = TopSurf(f, xf, f.Yc) + 0.42 + hs * 0.98;
        double mouthHalf = Math.Max(2.2, sw * 0.60);
        double mouthH = Math.Max(1.2, (topZ - baseZ) * 0.42);
        double mz0 = baseZ + 0.18, mz1 = Math.Min(topZ - 0.55, mz0 + mouthH);
        if (mz1 < mz0 + 0.9) mz1 = Math.Min(topZ - 0.35, mz0 + 0.9);
        b.With(Deeper, () => b.Box(xf - 0.05, xf + 0.55, f.Yc - mouthHalf, f.Yc + mouthHalf, mz0, mz1), 140, 127);
        b.With(Carbon, () => b.Box(xf + 0.02, xf + 0.70, f.Yc - mouthHalf - 0.55, f.Yc + mouthHalf + 0.55, mz1 - 0.10, mz1 + 0.22), 70, 0);
        if (mouthHalf >= 3.4)
            b.With(Steel, () => b.Box(xf + 0.48, xf + 0.76, f.Yc - mouthHalf + 0.45, f.Yc + mouthHalf - 0.45, (mz0 + mz1) * 0.5 - 0.17, (mz0 + mz1) * 0.5 + 0.17), 95, 0);
    }

    private static void HoodTwinVents(Builder b, CarFit f)
    {
        var (xa, xb, hl, hHalf) = HoodArea(f);
        bool big = Utility(f) || Muscle(f);
        double len = Math.Clamp((big ? 0.35 : 0.32) * hl, 11, big ? 19 : 17) * Math.Min(1.0, hl / 26.0);
        len = Math.Max(9, len);
        double xf = xa + 0.79 * hl;
        xf = Math.Min(xf, xb - 1.8);
        double xr = Math.Max(xa + 2.5, xf - len);
        double frame = Math.Clamp(0.060 * hHalf, 0.85, 1.55);
        double wv = Math.Clamp((big ? 0.172 : 0.135) * hHalf, 2.2, big ? 5.2 : 4.0);
        double sep = Math.Max(wv + 1.6, (big ? 0.33 : 0.31) * hHalf);
        if (sep + wv > 0.84 * hHalf) sep = Math.Max(wv + 1.1, 0.84 * hHalf - wv);
        int slats = len < 11 ? 4 : 5;
        foreach (int s in new[] { -1, 1 })
            HoodLouverVent(b, f, xr, xf, f.Yc + s * sep, wv, frame, 0, slats, b.Skin, CarbonHi, 5);
        // Inner frame top highlights along the two front bars.
        foreach (int s in new[] { -1, 1 })
            HoodStrip(b, f, xf - frame, xf - frame * 0.25, _ => (f.Yc + s * sep - wv + frame, f.Yc + s * sep + wv - frame),
                0.60, 0.76, CarbonHi, 85, 2, 3);
    }

    private static void HoodDome(Builder b, CarFit f)
    {
        var (xa, xb, hl, hHalf) = HoodArea(f);
        bool muscle = Muscle(f);
        double len = Math.Clamp((muscle ? 0.52 : 0.48) * hl, 15, 31) * Math.Min(1.0, hl / 28.0);
        len = Math.Max(11, len);
        double xr = xa + 0.16 * hl;
        double xf = Math.Min(xb - 2.2, xr + len);
        xr = Math.Max(xa + 2.0, xf - len);
        double maxHalf = hHalf * (muscle ? 0.58 : Utility(f) ? 0.52 : 0.56);
        double amp = Math.Clamp(muscle ? 0.125 * f.H : Utility(f) ? 0.11 * f.H : 0.10 * f.H, 4.2, 6.0);
        if (Exotic(f)) amp = Math.Min(amp, 3.6);
        double ShapeX(double t) => Smooth(Math.Min(t, 1 - t) / 0.22 + 0.12);
        double ShapeY(double s) => Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(s), 2.2)), 0.9);
        double Relief(double t, double s) => 0.20 + amp * 0.80 * ShapeX(t) * ShapeY(s);
        double Half(double t) => maxHalf * (0.72 + 0.28 * ShapeX(t));
        HoodMound(b, f, xr, xf, Half, Relief, b.Skin, 110, 9, 7);
        // Long twin extractor vents with body-colour bezels and dark interiors.
        double slotHalf = Math.Max(1.6, maxHalf * 0.20);
        double sy = Math.Max(slotHalf + 0.7, maxHalf * 0.36);
        double sl0 = xr + len * 0.30, sl1 = xr + len * 0.56;
        foreach (int s in new[] { -1, 1 })
        {
            double y = f.Yc + s * sy;
            HoodStrip(b, f, sl0 - 0.35, sl1 + 0.35, _ => (y - slotHalf - 0.7, y + slotHalf + 0.7),
                0.20 + amp * 0.72, 0.20 + amp * 0.80, Shade(b.Skin, 0.82), 100, 4, 3);
            HoodStrip(b, f, sl0, sl1, _ => (y - slotHalf, y + slotHalf),
                0.20 + amp * 0.80, 0.20 + amp * 0.855, Deeper, 140, 4, 3, 127);
            HoodStrip(b, f, sl0 + 0.25, sl0 + 0.85, _ => (y - slotHalf + 0.45, y + slotHalf - 0.45),
                0.20 + amp * 0.855, 0.20 + amp * 0.885, CarbonHi, 85, 2, 2);
        }
    }

    private static void HoodCarbon(Builder b, CarFit f)
    {
        var (xa, xb, hl, hHalf) = HoodArea(f);
        double pa = xa + 0.9, pb = Math.Min(xb - 0.9, xa + 0.86 * hl);
        if (pb - pa < 10) { pa = xa + 0.5; pb = Math.Max(pa + 8, xb - 0.8); }
        double wmax = hHalf * (Muscle(f) ? 0.74 : Utility(f) ? 0.72 : 0.70);
        double Half(double t) => wmax * (1 - 0.14 * t);
        double Thickness(double t) => 1.05 + 0.18 * Math.Sin(Math.PI * Clamp(t, 0, 1));
        double Relief(double t, double s)
        {
            double feather = 0.45 + 0.55 * Smooth(Math.Min(t, 1 - t) / 0.07);
            double spine = 0.0;
            if (s > -0.22 && s < 0.22) spine = 0.42 * Smooth(1 - Math.Abs(s) / 0.22) * Smooth(Math.Min(t - 0.22, 0.58 - t) / 0.12 + 0.5);
            return (Thickness(t) * (1 - 0.12 * Math.Abs(s)) + spine) * feather;
        }
        HoodMound(b, f, pa, pb, Half, Relief, Carbon, 95, 9, 7);
        // Raised centre spine highlight.
        HoodStrip(b, f, pa + (pb - pa) * 0.18, pa + (pb - pa) * 0.68, _ => (f.Yc - 0.95, f.Yc + 0.95), 1.25, 1.72, CarbonHi, 85, 6, 2);
        // Dark perimeter seam along the two long edges.
        foreach (int s in new[] { -1, 1 })
            HoodStrip(b, f, pa + 0.6, pb - 0.6, t =>
            {
                double hw = Half(Clamp((t * (pb - pa - 1.2) + 0.6) / Math.Max(1, pb - pa), 0, 1));
                return (f.Yc + s * (hw - 0.28), f.Yc + s * hw + s * 0.18);
            }, 0.05, 0.48, Deeper, 80, 6, 2);
        // Two extractor vents cut visually into the front of the carbon overlay.
        double vLen = Math.Clamp(0.24 * (pb - pa), 7.5, 11.5);
        double vf = pb - 1.0;
        double vr = Math.Max(pa + 2.0, vf - vLen);
        double vHalf = Math.Clamp(0.105 * hHalf, 1.65, 3.0);
        double vSep = Math.Max(vHalf + 1.1, 0.27 * hHalf);
        if (vSep + vHalf > 0.78 * wmax) vSep = Math.Max(vHalf + 0.9, 0.78 * wmax - vHalf);
        int n = vLen < 8.5 ? 3 : 4;
        foreach (int s in new[] { -1, 1 })
            HoodLouverVent(b, f, vr, vf, f.Yc + s * vSep, vHalf, 0.9, 1.08, n, Carbon, CarbonHi, 4);
    }

    private static void HoodGills(Builder b, CarFit f)
    {
        var (xa, xb, hl, hHalf) = HoodArea(f);
        if (Utility(f) || (Muscle(f) && hl >= 30))
        {
            // Wide single gill panel: one recess with a row of transverse carbon blades.
            double len = Math.Clamp(0.32 * hl, 11, 19) * Math.Min(1.0, hl / 26.0);
            len = Math.Max(9, len);
            double xf = xb - Math.Min(0.14 * hl, 6);
            double xr = Math.Max(xa + 2.5, xf - len);
            double wv = Math.Max(4.8, Math.Min(hHalf * 0.50, 12.5));
            int slats = len < 11 ? 4 : 6;
            HoodLouverVent(b, f, xr, xf, f.Yc, wv, 1.35, 0, slats, Carbon, CarbonHi, 6);
        }
        else
        {
            // Three chevron gill slots: centre slot plus two outer slots swept back.
            double len = Math.Clamp(0.23 * hl, 8.5, 13.0) * Math.Min(1.0, hl / 24.0);
            len = Math.Max(7, len);
            double wv = Math.Clamp(0.15 * hHalf, 2.1, 3.8);
            double sep = Math.Max(wv + 1.05, 0.36 * hHalf);
            if (sep + wv > 0.82 * hHalf) sep = Math.Max(wv + 0.8, 0.82 * hHalf - wv);
            double xf0 = xb - Math.Min(0.19 * hl, 8.5);
            double shift = Math.Min(2.6, len * 0.22);
            HoodLouverVent(b, f, Math.Max(xa + 2.0, xf0 - shift * 1.7 - len), xf0 - shift * 1.7, f.Yc, wv, 0.9, 0, 3, CarbonDark, CarbonHi, 4);
            foreach (int s in new[] { -1, 1 })
                HoodLouverVent(b, f, Math.Max(xa + 2.5, xf0 - shift - len), xf0 - shift, f.Yc + s * sep, wv, 0.9, 0, 3, Carbon, Carbon, 4);
            // Slim centre spine between the three gills.
            HoodStrip(b, f, xa + 0.35 * hl, xa + 0.72 * hl, _ => (f.Yc - 0.45, f.Yc + 0.45), 0.12, 0.62, CarbonHi, 80, 5, 2);
        }
    }
}
