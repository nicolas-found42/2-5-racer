using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private const int CarbonHi = 0x323944, CarbonDark = 0x12161c, Mouth = 0x050608;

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
                double top = MeshTopOf(b, f, x, y) + relief(t, s);
                ring.Add(new V3(x, y, top));
            }
            for (int j = ny - 1; j >= 0; j--)
            {
                double s = -1 + 2.0 * j / (ny - 1), y = f.Yc + s * (hw + 0.55);
                ring.Add(new V3(x, y, MeshTopOf(b, f, x, y) + zBase));
            }
            rings.Add([.. ring]);
        }
        b.With(rgb, () => b.Loft(rings, smooth: true, crownPoints: ny), gloss, flags);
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
                ring.Add(new V3(x, y, MeshTopOf(b, f, x, y) + zTop));
            }
            for (int j = ny - 1; j >= 0; j--)
            {
                double y = y0 + (y1 - y0) * j / (ny - 1);
                ring.Add(new V3(x, y, MeshTopOf(b, f, x, y) + zBase));
            }
            rings.Add([.. ring]);
        }
        b.With(rgb, () => b.Loft(rings, smooth: true), gloss, flags);
    }

    /// <summary>Dark floor, carbon picture frame and working louvers for a vent opening on the hood.</summary>
    private static void HoodLouverVent(Builder b, CarFit f, double xa, double xb, double yCenter, double halfW,
        double frameW, double lift, int slats, int frameRgb = Carbon, int slatRgb = Carbon, int nx = 5)
    {
        if (xb <= xa || halfW < 1.4) return;
        double fw = Math.Min(frameW, Math.Max(0.5, halfW * 0.32));
        double x0 = xa, x1 = xb, yc = yCenter;
        HoodStrip(b, f, x0 + fw, x1 - fw, _ => (yc - halfW + fw, yc + halfW - fw), lift + 0.05, lift + 0.22, 0x0d1015, 25, nx, 3, 0);
        // side rails
        HoodStrip(b, f, x0, x1, _ => (yc - halfW, yc - halfW + fw), lift - 0.12, lift + 0.38, Shade(frameRgb, 0.85), 35, nx, 2);
        HoodStrip(b, f, x0, x1, _ => (yc + halfW - fw, yc + halfW), lift - 0.12, lift + 0.38, Shade(frameRgb, 0.85), 35, nx, 2);
        // front and rear bars
        HoodStrip(b, f, x0, x0 + fw, _ => (yc - halfW, yc + halfW), lift - 0.12, lift + 0.38, Shade(frameRgb, 0.85), 35, 2, 3);
        HoodStrip(b, f, x1 - fw, x1, _ => (yc - halfW, yc + halfW), lift - 0.12, lift + 0.38, Shade(frameRgb, 0.85), 35, 2, 3);
        HoodStrip(b, f, x0 + 0.12, x0 + Math.Min(fw, 0.75), _ => (yc - halfW + fw, yc + halfW - fw), lift + 0.34, lift + 0.44, Shade(slatRgb, 0.9), 30, 2, 3);
        int n = Math.Clamp(slats, 2, 7);
        double inner0 = x0 + fw + 0.75, inner1 = x1 - fw - 0.75;
        if (inner1 - inner0 < 3.0) { n = Math.Clamp((int)Math.Round((inner1 - inner0 + 1.2) / 1.7), 2, 3); inner0 = x0 + fw + 0.45; inner1 = x1 - fw - 0.45; }
        if (inner1 <= inner0) return;
        for (int k = 0; k < n; k++)
        {
            double xc = inner0 + (inner1 - inner0) * (n == 1 ? 0.5 : k / (double)(n - 1));
            double half = Math.Min(0.55, (inner1 - inner0) / Math.Max(3.0, n * 2.2));
            var (ylo, yhi) = (yc - halfW + fw + 0.15, yc + halfW - fw - 0.15);
            HoodStrip(b, f, xc - half, xc + half, _ => (ylo, yhi), lift + 0.20, lift + 0.48, Shade(slatRgb, 0.8), 30, 2, 3);
            HoodStrip(b, f, xc + half * 0.2, xc + half, _ => (ylo, yhi), lift + 0.46, lift + 0.58, Shade(slatRgb, 0.95), 30, 2, 3);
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
        double hs = Clamp(.14 * len, 1.5, Muscle(f) || Utility(f) ? 3.3 : 2.6);
        double Half(double t) => sw * (.6 + .4 * Smooth(t));
        double Relief(double t, double s) =>
            hs * Smooth(t) * (1 - Smooth((Math.Abs(s) - .42) / .58)) - .19;
        HoodMound(b, f, xr, xf, Half, Relief, b.Skin, 105, 11, 11, flags: b.Flags);

        // Roll the upper brow around the opening. Sample each end at the
        // intake itself so it can't bridge a sloping nose in mid-air.
        var mouth = new List<V3[]>();
        var brow = new List<V3[]>();
        for (int i = -4; i <= 4; i++)
        {
            double u = i / 4.0, y = f.Yc + sw * .57 * u;
            double z = MeshTopOf(b, f, xf, y);
            double top = z + Relief(1, u * .57) - .15;
            double bottom = z + .07 + .15 * u * u;
            double x = xf + .12 + .14 * (1 - u * u);
            mouth.Add([new(xf - .45, y, z - .16), new(x, y, bottom), new(x + .05, y, top), new(xf - .45, y, top)]);
            brow.Add([new(xf - .38, y, top - .11), new(x + .17, y, top - .1),
                new(x + .25, y, top + .025), new(xf - .22, y, top + .17)]);
        }
        Detail(b, Mouth, 14, () => b.Loft(mouth, smooth: true));
        Detail(b, CarbonHi, 88, () => b.Loft(brow, smooth: true));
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

    // Stamp the crown and both extractor banks from the same sampled
    // panel. The perimeter sinks into the hood, leaving no vertical plinth.
    private static void HoodDome(Builder b, CarFit f)
    {
        var (xa, _, length, half) = HoodArea(f);
        double span = .65 * length;
        double rise = Clamp(span * (Muscle(f) ? .094 : .068), .7, Exotic(f) ? 1.5 : 2.6);
        const int nx = 17, ny = 17;
        var rows = new List<V3[]>();
        for (int i = 0; i < nx; i++)
        {
            double t = i / (nx - 1.0), x = xa + length * .235 + span * t;
            double envelope = Smooth(t / .32) * Smooth((1 - t) / .62);
            double width = half * (.71 - .22 * t) * (.77 + .23 * envelope);
            var row = new V3[ny * 2];
            for (int j = 0; j < ny; j++)
            {
                double s = 2.0 * j / (ny - 1) - 1, y = f.Yc + width * s;
                double z = MeshTopOf(b, f, x, y);
                double crown = 1 - Smooth((Math.Abs(s) - .27) / .69);
                double shoulder = .17 * Math.Exp(-Math.Pow((Math.Abs(s) - .38) / .13, 2));
                double h = rise * envelope * (.88 * crown + shoulder);
                double edge = Smooth(Math.Min(Math.Min(i, nx - 1 - i), Math.Min(j, ny - 1 - j)) / 3.0);
                row[j] = new V3(x, y, z + h - .42 + .27 * edge);
                row[2 * ny - j - 1] = new V3(x, y, z - .86);
            }
            rows.Add(row);
        }
        b.With(b.Skin, () => b.Loft(rows, smooth: true, crownPoints: ny), 96, b.Flags);

        // Each slat grows out of the skin. Interpolate its corners within
        // the same strip so the three lips sweep down with the panel.
        foreach (int side in new[] { -1, 1 })
        {
            for (int i = 4; i < 7; i++)
            {
                int mid = ny / 2;
                var rings = new List<V3[]>();
                for (int k = 0; k <= 3; k++)
                {
                    int j = mid + side * (2 + k);
                    var a = rows[i][j];
                    var d = rows[i + 1][j];
                    double inset = (k is 0 or 3 ? .13 : 0) + .045 * (i - 4);
                    V3 At(double u, double h) => V3.Lerp(a, d, u) + V3.Up * h;
                    rings.Add([At(.08 + inset, -.16), At(.08 + inset, .07), At(.56, .22),
                        At(.86 - inset, .07), At(.86 - inset, -.16)]);
                }
                Detail(b, 0x181f27, 42, () => b.Loft(rings, shadow: false, smooth: true));
            }
        }
    }

    private static void HoodCarbon(Builder b, CarFit f)
    {
        var (xa, xb, hl, hHalf) = HoodArea(f);
        double pa = xa + .15 * hl, pb = Math.Min(xb - 0.9, xa + 0.9 * hl);
        if (pb - pa < 10) { pa = xa + 0.5; pb = Math.Max(pa + 8, xb - 0.8); }
        double wmax = hHalf * (Muscle(f) ? .89 : Utility(f) ? .85 : .83);
        double Half(double t) => wmax * (0.94 + 0.06 * Smooth(Math.Min(t, 1 - t) / 0.12));
        double Relief(double t, double s)
        {
            double feather = 0.06 + 0.94 * Smooth(Math.Min(t, 1 - t) / 0.20);
            return (0.04 + 0.16 * (1 - 0.22 * Math.Abs(s))) * feather;
        }
        HoodMound(b, f, pa, pb, Half, Relief, Carbon, 70, 13, 9, zBase: -1.6);
        // Two extractor vents set into the front of the carbon overlay.
        double vLen = Math.Clamp(0.24 * (pb - pa), 7.5, 11.0);
        double vf = pb - 1.0;
        double vr = Math.Max(pa + 2.0, vf - vLen);
        double vHalf = Math.Clamp(0.105 * hHalf, 1.55, 2.9);
        double vSep = Math.Max(vHalf + 1.05, 0.27 * hHalf);
        if (vSep + vHalf > 0.72 * wmax) vSep = Math.Max(vHalf + 0.85, 0.72 * wmax - vHalf);
        int n = vLen < 8.5 ? 3 : 4;
        foreach (int s in new[] { -1, 1 })
            HoodLouverVent(b, f, vr, vf, f.Yc + s * vSep, vHalf, 0.78, 0.10, n, Carbon, CarbonHi, 4);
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
