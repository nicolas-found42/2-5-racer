using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    /// <summary>Roof add-ons on the measured roof plateau (the cab on pickups), or on a roll hoop when the car is open.</summary>
    private static void RoofKit(Builder b, CarFit f, int style)
    {
        var m = RoofOf(f);
        if (m.Open) { OpenRoofKit(b, f, m, style); return; }
        double k = Scale(f), len = m.Front - m.Rear;
        double Surf(double x, double y) => MeshTopOf(b, f, x, y);
        switch (style)
        {
            case 1:
                RoofScoop(b, f, m, Surf, k);
                break;
            case 2:
                Fins(b, f, m.Rear + 1.0, Math.Min(Clamp(0.045 * f.L, 4.0, 6.5), Math.Max(3.0, len - 2)), m.Half * 0.86, Surf, k);
                break;
            case 3:
            {
                double xR = m.Rear + Clamp(0.06 * len, 1.2, 3), xF = m.Front - Clamp(0.06 * len, 1.2, 3);
                Rack(b, f, xR, xF, m.Half - 1.4 * k, Surf, k, true);
                break;
            }
            case 4:
                double mount = m.Front - Clamp(len * .17, 2.0, 6.0);
                LightBar(b, f, mount, m.Half * .85, Surf(mount, f.Yc) + .55 * k, k, y => Surf(mount, y));
                break;
            default:
            {
                double xFoot = m.Rear + Clamp(0.12 * len, 2.0, 5.0);
                double chord = Clamp(0.042 * f.L, 4.6, 6.6);
                double half = Clamp(m.Half + 0.8, 5.2, f.Hw * 0.74);
                double off = half * 0.48;
                double baseZ = Math.Max(Surf(xFoot, f.Yc - off), Surf(xFoot, f.Yc + off));
                RoofWing(b, f, xFoot, m.Rear - chord * 0.1, baseZ, chord, half, off, y => Surf(xFoot, y), k);
                break;
            }
        }
    }

    /// <summary>Low, wide roof scoop: a shallow dome that starts right on the roof skin, widens to a flat mouth at the
    /// windscreen header and fades back into the roof without a raised box silhouette from behind.</summary>
    private static void RoofScoop(Builder b, CarFit f, RoofMount m, Func<double, double, double> surf, double k)
    {
        double len = Clamp(0.30 * (m.Front - m.Rear), 8.5, 14.5 * k);
        double halfW = Clamp(0.27 * m.Half, 4.0, 7.2 * k);
        double hgt = Clamp(0.036 * f.H, 1.25, 1.85);
        double xF = m.Front - Clamp(0.055 * (m.Front - m.Rear), 0.9, 2.6);
        double xR = xF - len;
        double[] us = [-1, -0.94, -0.8, -0.52, -0.2, 0.2, 0.52, 0.8, 0.94, 1];
        double[] sh = [0, 0.36, 0.74, 0.93, 1, 1, 0.93, 0.74, 0.36, 0];
        int n = 11;
        var rings = new List<V3[]>();
        double mouthW = 0, mouthZ0 = 0, mouthZ1 = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)(n - 1), x = xR + (xF - xR) * t;
            double profile = Smooth(t / 0.78) * (0.16 + 0.84 * Smooth(t / 0.86));
            if (i == n - 1) profile = 1.0;
            double wt = halfW * (0.48 + 0.52 * Smooth(t / 0.72));
            var top = new List<V3>();
            for (int j = 0; j < us.Length; j++)
            {
                double y = f.Yc + us[j] * wt;
                top.Add(new V3(x, y, surf(x, y) + 0.06 + sh[j] * hgt * profile));
            }
            foreach (double u in new[] { 1.0, 0.0, -1.0 })
            {
                double y = f.Yc + u * wt;
                top.Add(new V3(x, y, surf(x, y) - 0.75));
            }
            rings.Add([.. top]);
            if (i == n - 1)
            {
                double zc = surf(xF, f.Yc) + 0.06;
                mouthW = wt; mouthZ0 = zc + 0.18 * hgt; mouthZ1 = zc + 0.72 * hgt;
            }
        }
        Painted(b, 110, () => b.Loft(rings));
        // Slim dark mouth just proud of the front face.
        if (mouthZ1 > mouthZ0 + 0.2)
            b.With(Deeper, () => b.Box(xF - 0.15, xF + 0.26, f.Yc - mouthW * 0.44, f.Yc + mouthW * 0.44, mouthZ0, mouthZ1), 35, 0);
    }

    /// <summary>Open cars: a roll hoop behind the seats carries the airbox, fins, light bar or wing; the rack becomes a boot rack.</summary>
    private static void OpenRoofKit(Builder b, CarFit f, RoofMount m, int style)
    {
        double k = Scale(f), xh = m.HoopX, zt = m.HoopZ, hh = m.HoopHalf, tr = 0.85 * k;
        double Surf(double x, double y) => MeshTopOf(b, f, x, y);
        double deckRear = Math.Max(f.X0 + 0.1 * f.L, xh - Clamp(0.22 * f.L, 14, 32));
        if (style == 3)
        {
            // Chrome boot rack on the rear deck.
            Rack(b, f, deckRear, xh - 3.0 * k, Math.Min(0.42 * f.Hw, hh - 2), Surf, k, false);
            return;
        }
        var path = new List<V3>();
        foreach (int s in new[] { -1, 1 })
        {
            double yf = f.Yc + s * hh, zf = Surf(xh, yf) - 0.6;
            var leg = new[] { new V3(xh, yf, zf), new V3(xh, f.Yc + s * hh * 0.97, zt - 2.4 * k), new V3(xh, f.Yc + s * hh * 0.86, zt) };
            if (s < 0) path.AddRange(leg); else path.AddRange(leg.Reverse());
        }
        Detail(b, Dark, 70, () => b.Tube(path, tr, 8));
        double top = zt + tr;
        double Flat(double x, double y) => top;
        switch (style)
        {
            case 1:
            {
                // Speedster fairing: from the hoop top down onto the deck behind it, mouth facing forward.
                double xF = xh + 1.2 * k, sw = Clamp(0.24 * hh, 3.0, 6.0 * k);
                double frontH = Math.Max(2.0, top + 0.6 - Surf(xF, f.Yc) - 0.4);
                Hump(b, f, deckRear, xF, sw, Surf, t => 0.6 + (frontH - 0.6) * Smooth(t / 0.85));
                break;
            }
            case 2:
            {
                double xr = xh - 2.6 * k, xf = xh + 2.6 * k, ph = hh * 0.9;
                Detail(b, Carbon, 85, () => b.Box(xr, xf, f.Yc - ph, f.Yc + ph, top - 0.5, top + 0.2));
                double Plate(double x, double y) => top + 0.2 - 0.9;
                Fins(b, f, xr + 0.3, xf - xr - 0.6, ph * 0.94, Plate, k * 0.9);
                break;
            }
            case 4:
                LightBar(b, f, xh, hh * 0.86, top + 1.0 * k, k, y => Flat(xh, y));
                break;
            default:
            {
                double chord = Clamp(0.042 * f.L, 4.6, 6.4);
                double half = Clamp(hh + 0.5, 5.2, f.Hw * 0.76);
                RoofWing(b, f, xh, xh - chord * 0.3, top - 0.4, chord, half, hh * 0.52, y => top - 0.4, k);
                break;
            }
        }
    }

    /// <summary>A smooth lofted hump from xR to xF sitting on base(x, y); height(t) runs from the tail end (0) to the mouth (1).</summary>
    private static void Hump(Builder b, CarFit f, double xR, double xF, double halfW, Func<double, double, double> baseZ, Func<double, double> height)
    {
        double[] us = [-1, -0.94, -0.78, -0.5, -0.18, 0.18, 0.5, 0.78, 0.94, 1], sh = [0, 0.42, 0.78, 0.95, 1, 1, 0.95, 0.78, 0.42, 0];
        var rings = new List<V3[]>();
        int n = 9;
        double wF = 0, hF = 0, zF = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)(n - 1), x = xR + (xF - xR) * t;
            double wt = halfW * (0.5 + 0.5 * Smooth(t / 0.6)), ht = height(t);
            var ring = new List<V3>();
            for (int j = 0; j < us.Length; j++)
            {
                double y = f.Yc + us[j] * wt;
                ring.Add(new V3(x, y, baseZ(x, y) + 0.3 + sh[j] * ht));
            }
            foreach (double u in new[] { 1.0, 0.0, -1.0 })
            {
                double y = f.Yc + u * wt;
                ring.Add(new V3(x, y, baseZ(x, y) - 0.7));
            }
            rings.Add([.. ring]);
            if (i == n - 1) { wF = wt; hF = ht; zF = baseZ(x, f.Yc) + 0.3; }
        }
        Painted(b, 110, () => b.Loft(rings));
        // Compact dark intake inset into the painted front face.
        V3[] mouth = [new V3(xF + 0.10, f.Yc - 0.48 * wF, zF + 0.26 * hF), new V3(xF + 0.10, f.Yc + 0.48 * wF, zF + 0.26 * hF),
            new V3(xF + 0.10, f.Yc + 0.38 * wF, zF + 0.68 * hF), new V3(xF + 0.10, f.Yc - 0.38 * wF, zF + 0.68 * hF)];
        Detail(b, Mouth, 20, () => b.Poly(mouth, V3.Forward));
        V3[] lip = [new V3(xF + 0.08, f.Yc - 0.56 * wF, zF + 0.20 * hF), new V3(xF + 0.08, f.Yc + 0.56 * wF, zF + 0.20 * hF),
            new V3(xF + 0.08, f.Yc + 0.44 * wF, zF + 0.74 * hF), new V3(xF + 0.08, f.Yc - 0.44 * wF, zF + 0.74 * hF)];
        Detail(b, Carbon, 55, () => b.Poly(lip, V3.Forward));
    }

    /// <summary>Vortex generators: a row of small fins on a thin base strip, tallest at their trailing ends.</summary>
    private static void Fins(Builder b, CarFit f, double xT, double lf, double half, Func<double, double, double> surf, double k)
    {
        int ny = 9;
        var strip = new List<V3[]>();
        for (int i = 0; i < ny; i++)
        {
            double y = f.Yc - half - 0.8 + (2 * half + 1.6) * i / (ny - 1);
            double xa = xT - 0.6, xb = xT + lf + 0.6;
            strip.Add([new V3(xa, y, surf(xa, y) - 0.5), new V3(xb, y, surf(xb, y) - 0.5), new V3(xb, y, surf(xb, y) + 0.2), new V3(xa, y, surf(xa, y) + 0.3)]);
        }
        Detail(b, Carbon, 70, () => b.Loft(strip));
        int count = (int)Clamp(Math.Round(2 * half / (3.2 * k)) + 1, 5, 13);
        double hf = Clamp(2.4 * k, 1.8, 2.9), zMax = 0;
        for (int i = 0; i < count; i++)
        {
            double y = f.Yc - half + 2 * half * i / (count - 1);
            double zr = surf(xT, y) + 0.1, zf = surf(xT + lf, y) + 0.1;
            V3[] fin = [new V3(xT + lf, y - 0.25, zf), new V3(xT, y - 0.25, zr), new V3(xT, y - 0.25, zr + hf), new V3(xT + 0.9 * k, y - 0.25, zr + hf)];
            Detail(b, CarbonDark, 85, () => b.Slab(fin, new V3(0, -0.5, 0), V3.Left, false));
            zMax = Math.Max(zMax, zr + hf);
        }
        b.AddBox(xT, xT + lf, f.Yc - half - 0.3, f.Yc + half + 0.3, surf(xT, f.Yc) - 1, zMax);
    }

    /// <summary>Two rails on end feet with square crossbars; <paramref name="flush"/> rails sit low like factory rails.</summary>
    private static void Rack(Builder b, CarFit f, double xR, double xF, double yRail, Func<double, double, double> surf, double k, bool flush)
    {
        if (xF - xR < 8) { double m = (xR + xF) * 0.5; xR = m - 4; xF = m + 4; }
        double hr = (flush ? 2.0 : 1.6) * k, tr = 0.62 * k;
        foreach (int s in new[] { -1, 1 })
        {
            double y = f.Yc + s * yRail;
            var rail = new List<V3> { new(xR - 0.4, y, surf(xR, y) - 0.2) };
            for (int i = 0; i <= 4; i++)
            {
                double x = xR + 1.4 * k + (xF - xR - 2.8 * k) * i / 4.0;
                rail.Add(new V3(x, y, surf(x, y) + hr));
            }
            rail.Add(new V3(xF + 0.4, y, surf(xF, y) - 0.2));
            Detail(b, flush ? Steel : Chrome, flush ? 80 : 120, () => b.Tube(rail, tr, 6));
            foreach (double x in new[] { xR + 0.6, xF - 0.6 })
                Detail(b, Dark, 40, () => b.Box(x - 1.0 * k, x + 1.0 * k, y - 0.7 * k, y + 0.7 * k, surf(x, y) - 0.5, surf(x, y) + 0.6));
        }
        int bars = (int)Clamp(Math.Round((xF - xR) / (flush ? 10.0 : 5.5)), flush ? 2 : 3, flush ? 4 : 7);
        for (int i = 0; i < bars; i++)
        {
            double x = xR + 2.4 * k + (xF - xR - 4.8 * k) * i / Math.Max(1, bars - 1);
            double z = Math.Max(surf(x, f.Yc - yRail), surf(x, f.Yc + yRail)) + hr + tr * 0.9;
            z = Math.Max(z, surf(x, f.Yc) + 0.9 * tr + 0.3);
            // Captive clamps bridge the rail-to-crossbar gap over a crowned roof.
            foreach (int side in new[] { -1, 1 })
            {
                double y = f.Yc + side * yRail;
                double foot = surf(x, y) + hr - tr;
                if (z > foot + tr)
                    Detail(b, Dark, 40, () => b.Box(x - tr, x + tr, y - tr, y + tr, foot, z));
            }
            var bar = new List<V3> { new(x, f.Yc - yRail - 0.8, z), new(x, f.Yc + yRail + 0.8, z) };
            Detail(b, flush ? Dark : Chrome, flush ? 50 : 120, () => b.Tube(bar, tr * (flush ? 1.05 : 0.7), 4, false));
            if (flush)
                foreach (int s in new[] { -1, 1 })
                {
                    double y = f.Yc + s * yRail;
                    Detail(b, Carbon, 45, () => b.Box(x - 0.9 * k, x + 0.9 * k, y - 0.8 * k, y + 0.8 * k, surf(x, y) + hr - 0.2, z + 0.3));
                }
        }
        b.AddBox(xR, xF, f.Yc - yRail - 1, f.Yc + yRail + 1, surf(xR, f.Yc) - 0.5, surf((xR + xF) * 0.5, f.Yc) + hr + 2);
    }

    /// <summary>A dark lamp bar on two short mounts, lamps facing forward.</summary>
    private static void LightBar(Builder b, CarFit f, double xC, double half, double zBot, double k, Func<double, double> surf)
    {
        double depth = 2.2 * k, hb = Clamp(1.65 * k, 1.4, 2.2), yM = half * 0.6;
        zBot = Math.Max(zBot, Math.Max(surf(f.Yc - yM), surf(f.Yc + yM)) + .55 * k);
        foreach (int s in new[] { -1, 1 })
        {
            double y = f.Yc + s * yM;
            Detail(b, Dark, 40, () => b.Box(xC - 1.3 * k, xC + 0.9 * k, y - 0.55 * k, y + 0.55 * k, surf(y) - 0.6, zBot + 0.3));
            Detail(b, Dark, 40, () => b.Box(xC - 1.6 * k, xC + 1.2 * k, y - 1.1 * k, y + 1.1 * k, surf(y) - 0.6, surf(y) + 0.35));
        }
        Detail(b, Dark, 60, () => b.Box(xC - depth * 0.5, xC + depth * 0.5, f.Yc - half, f.Yc + half, zBot, zBot + hb));
        int lamps = (int)Clamp(Math.Floor(2 * half / (3.4 * k)), 4, 12);
        double pitch = 2 * half / lamps;
        for (int i = 0; i < lamps; i++)
        {
            double y = f.Yc - half + pitch * (i + 0.5);
            Detail(b, Lamp, 125, () => b.Box(xC + depth * 0.5 - 0.1, xC + depth * 0.5 + 0.35, y - pitch * 0.4, y + pitch * 0.4, zBot + 0.35, zBot + hb - 0.35));
        }
        Detail(b, Steel, 90, () => b.Box(xC + depth * 0.5 - 0.2, xC + depth * 0.5 + 0.2, f.Yc - half - 0.3, f.Yc + half + 0.3, zBot - 0.05, zBot + 0.35));
    }

    /// <summary>A small carbon wing on two pylons; the blade's centre is at xBlade and its pylons stand at xFoot.</summary>
    private static void RoofWing(Builder b, CarFit f, double xFoot, double xBlade, double baseZ, double chord, double half, double off,
        Func<double, double> surf, double k)
    {
        double thick = 1.15, tanA = 0.11;
        double bladeBottom = baseZ + Clamp(1.25 * k, 1.0, 1.65);
        double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
        foreach (int s in new[] { -1, 1 })
        {
            double y = f.Yc + s * off;
            Pylon(b, xFoot, xBlade + 0.35, y, surf(y) - 0.85, bladeBottom + 0.08, 3.2, 2.2, 1.15, Dark, 45);
        }
        WingAssembly(b, f.Yc, xBlade, zC, half, chord, thick, tanA, Carbon, Dark, Clamp(chord * 0.20, 1.0, 1.5), Clamp(chord * 0.26, 1.3, 1.9),
            false, true, 0.6, 0.25, 0.94, 0.22);
    }
}
