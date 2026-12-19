using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private const int VentDark = 0x14151a;

    private static void Rear(Builder b, CarFit f, int style, int color)
    {
        switch (style)
        {
            case 1: RearSpatLip(b, f); break;
            case 2: RearSharkFins(b, f); break;
            case 3: RearGt3Diffuser(b, f); break;
            case 4: RearVented(b, f); break;
            default: RearBar(b, f); break;
        }
    }

    private static double TailW(CarFit f) => Math.Min(f.Hw * 0.92, Math.Max(f.Tw + 2.5, f.Hw * 0.82));
    private static double TailLow(CarFit f) => Math.Max(2.2, f.Tz - 0.3);
    private static double TailCap(CarFit f)
    {
        double lo = TailLow(f);
        return Math.Max(lo + 3.2, Math.Min(f.Dz - 1.5, f.Tz + Math.Max(4.0, 0.36 * (f.Hz - f.Tz))));
    }

    private static void RearSpatLip(Builder b, CarFit f)
    {
        double c = f.Yc, w = TailW(f), z0 = TailLow(f);
        bool utility = Utility(f);
        double h = utility ? 2.9 : Muscle(f) ? 3.1 : 2.3;
        double z1 = Math.Min(TailCap(f), z0 + h);
        double liftAt(double y)
        {
            double u = Math.Abs(y - c) / Math.Max(1e-6, w);
            return (utility ? 0.35 : 0.9) * Smooth((u - 0.72) / 0.28);
        }
        double ZLo(double y) => z0 + liftAt(y) * 0.45;
        double ZHi(double y) => Math.Min(z1 + 0.7, z0 + h + liftAt(y));
        RearPatch(b, f, c - w, c + w, ZLo, ZHi, 1.7, 2.4, Carbon, 65, 0, 15);
        // Painted upper brow / accent strip.
        RearPatch(b, f, c - w * 0.95, c + w * 0.95, y => ZHi(y) - 0.45, y => ZHi(y) + 0.16, 1.95, 2.0, b.Skin, 110, 0, 13);
        // Dark gasket along the lower edge (sells the seam against the bumper).
        RearPatch(b, f, c - w * 0.97, c + w * 0.97, y => ZLo(y) - 0.25, y => ZLo(y) + 0.28, 1.85, 2.2, Deeper, 50, 0, 11);

        if (utility)
        {
            // Corner pods / bumper guards in place of spats.
            foreach (int s in new[] { -1, 1 })
            {
                double y = c + s * w * 0.83;
                RearPatch(b, f, y - 1.6, y + 1.6, _ => z0 - 0.2, _ => Math.Min(TailCap(f), z0 + 4.8), 2.5, 2.8, Dark, 55, 0, 3);
                RearPatch(b, f, y - 1.15, y + 1.15, _ => z0 + 0.55, _ => z0 + 1.25, 3.0, 2.4, Steel, 90, 0, 2);
            }
            return;
        }

        // Two-tier corner spats sweeping forward along the quarter panel.
        double zCap = TailCap(f);
        foreach (int s in new[] { -1, 1 })
        {
            double zBase = z0;
            for (int tier = 0; tier < 2; tier++)
            {
                double y0 = c + s * (w * (tier == 0 ? 0.76 : 0.80));
                double y1 = c + s * Math.Min(f.Hw + 2.0, w * (tier == 0 ? 1.04 : 1.07));
                double zm = Math.Min(zCap - 0.8, zBase + (tier == 0 ? 2.2 : 2.7));
                double xs0 = RearSurf(f, y0, zm), xs1 = RearSurf(f, Math.Min(y1, c + s * Math.Min(f.Hw * 0.84, Math.Abs(y1 - c))), zm);
                double xClamp = Math.Min(f.Wr - f.R - 1.6, f.X1 - 2);
                double xRear = Math.Max(f.X0 - 2.6 + tier * 0.2, Math.Min(xs0, xs1) - 2.3 - tier * 0.25);
                double xLead = Math.Min(xClamp, Math.Max(xs0, xs1) + 4.8 - tier * 1.1);
                if (xLead < xRear + 2.5) xLead = xRear + 2.5;
                var top = new[]
                {
                    new V3(xRear, y0, zBase + (tier == 0 ? 2.3 : 2.8)),
                    new V3(xRear - 0.35, y1, zBase + (tier == 0 ? 2.8 : 3.1)),
                    new V3(xLead, y1, zBase + (tier == 0 ? 1.4 : 1.9)),
                    new V3(xLead + 0.4, y0, zBase + (tier == 0 ? 0.8 : 1.2)),
                };
                b.With(tier == 0 ? Dark : Carbon, () => b.Slab(top, new V3(0, 0, 1.0), V3.Up), 65, 0);
            }
        }
    }

    private static void RearSharkFins(Builder b, CarFit f)
    {
        double c = f.Yc, w = TailW(f), zB = Math.Max(2.2, f.Tz - 0.4);
        bool utility = Utility(f);
        bool compact = f.IsHatch || f.L < 140;
        double zCap = TailCap(f);
        double inner = utility ? Math.Max(0.24 * f.Hw, 0.26 * w) : Math.Max(0.30 * f.Hw, 0.24 * w);
        double outer = utility ? Math.Min(w * 0.94, f.Hw * 0.90) : Math.Min(w * 0.88, f.Hw * 0.86);
        if (outer < inner + 6.0) outer = inner + 6.0;
        int perSide = utility || compact ? 2 : 3;
        double xExit = f.X0 - (utility ? 1.4 : 1.9);
        double xRootMax = Math.Min(f.Wr - f.R - 1.8, f.X0 + 0.12 * f.L);
        for (int s = -1; s <= 1; s += 2)
        {
            for (int i = 0; i < perSide; i++)
            {
                double u = perSide == 1 ? 0.52 : 0.18 + 0.64 * i / (perSide - 1);
                double y = c + s * (inner + (outer - inner) * u);
                double zTop = Math.Min(zCap, zB + (utility ? 4.2 : 4.8) + i * 0.35);
                double zBotExit = zB + (i == 0 ? 0.25 : 0.0);
                double zBotRoot = Math.Min(zTop - 1.6, zB + (utility ? 3.6 : 4.0));
                double xLead = Math.Min(xRootMax, xExit + 6.0 + i * 1.5 + (utility ? 2.0 : 0));
                if (xLead < xExit + 3.5) xLead = xExit + 3.5;
                double yEdge = y + s * 0.75; // slight outward yaw toward the exit
                double yFace = y + s * 0.42;
                var plate = new[]
                {
                    new V3(xExit, yFace, zTop),
                    new V3(xLead, y, zTop + 0.2),
                    new V3(xLead, y, zBotRoot),
                    new V3(xExit, yFace, zBotExit),
                };
                var down = new V3(0, s * 1.05, 0);
                b.With(i % 2 == 0 ? Carbon : Dark, () => b.Slab(plate, down, new V3(0, s, 0)), 70, 0);
            }
        }
        // Horizontal connector blade hugging the lower corners and leaving the plate corridor open.
        foreach (int s in new[] { -1, 1 })
        {
            double y0 = c + s * inner, y1 = c + s * outer;
            double lo = y0 < y1 ? y0 : y1, hi = y0 < y1 ? y1 : y0;
            RearPatch(b, f, lo, hi, _ => zB, _ => zB + 1.55, 1.8, 2.3, Carbon, 70, 0, 6);
            RearPatch(b, f, lo + 0.4, hi - 0.4, _ => zB + 1.55, _ => zB + 1.95, 2.0, 2.0, b.Skin, 105, 0, 5);
        }
    }

    private static void RearGt3Diffuser(Builder b, CarFit f)
    {
        double c = f.Yc, w = TailW(f);
        bool utility = Utility(f);
        double zCap = TailCap(f);
        if (utility)
        {
            // Compact carbon diffuser tucked under the high truck tail, with a narrow steel skid strip.
            double zLo = Math.Max(4.0, f.Tz + 0.8);
            double yh = Math.Min(w * 0.60, f.Hw * 0.64);
            double xE = f.X0 - 1.0, xT = Math.Min(f.Wr - f.R - 1.5, f.X0 + Math.Clamp(0.05 * f.L, 3.5, 6.0));
            if (xT < xE + 3.5) xT = xE + 3.5;
            double riseU = Math.Clamp(0.028 * f.L, 2.2, 3.6);
            var rings = new List<V3[]>();
            var skid = new List<V3[]>();
            for (int i = 0; i < 5; i++)
            {
                double t = i / 4.0, x = xE + (xT - xE) * t;
                double zTop = zLo + riseU * t, zBot = Math.Max(2.2, zLo + 0.9 * t - 1.2);
                if (zBot > zTop - 0.45) zBot = zTop - 0.45;
                double hw = yh * (0.84 + 0.16 * t);
                rings.Add([new V3(x, c - hw, zTop), new V3(x, c + hw, zTop), new V3(x, c + hw, zBot), new V3(x, c - hw, zBot)]);
                skid.Add([new V3(x, c - 1.0, zBot - 0.28), new V3(x, c + 1.0, zBot - 0.28), new V3(x, c + 1.0, zBot + 0.10), new V3(x, c - 1.0, zBot + 0.10)]);
            }
            b.With(Carbon, () => b.Loft(rings), 75, 0);
            b.With(Steel, () => b.Loft(skid), 95, 0);
            foreach (int s in new[] { -1, 1 })
            {
                double y = c + s * yh * 0.82;
                double zTopF = Math.Min(zCap, zLo + riseU + 0.9);
                var plate = new[]
                {
                    new V3(xE, y, zTopF), new V3(xT, y, Math.Min(zCap, zLo + riseU + 0.1)),
                    new V3(xT, y, zLo + 0.9), new V3(xE, y, zLo - 0.1),
                };
                b.With(Dark, () => b.Slab(plate, new V3(0, s * 1.3, 0), new V3(0, s, 0)), 55, 0);
            }
            return;
        }

        double exitX = f.X0 - 1.8;
        double maxThroat = Math.Min(f.Wr - f.R - 1.2, f.X0 + 0.13 * f.L);
        double len = Math.Min(Math.Clamp(0.085 * f.L, 9, 15), Math.Max(5, maxThroat - exitX));
        double throatX = Math.Min(maxThroat, exitX + len);
        if (throatX < exitX + 5) throatX = exitX + 5;
        double fw = Math.Min(f.Hw * 0.88, Math.Max(f.Tw + 2.0, f.Hw * 0.76));
        double throatHalf = fw * 0.74, exitHalf = fw * 0.95;
        double zT = Math.Max(4.2, f.Tz + 0.2);
        double rise = Math.Clamp(len * 0.155, 1.8, 3.2);
        double zExitTop = Math.Min(zCap - 0.5, zT + rise);
        double TrayTop(double x) => zT + (zExitTop - zT) * Clamp((throatX - x) / Math.Max(1, throatX - exitX), 0, 1);
        double Half(double x) => throatHalf + (exitHalf - throatHalf) * Clamp((throatX - x) / Math.Max(1, throatX - exitX), 0, 1);
        double thick = 1.25;
        // Ramp tray.
        var tray = new List<V3[]>();
        int tn = 8;
        for (int i = 0; i < tn; i++)
        {
            double t = i / (double)(tn - 1), x = throatX + (exitX - throatX) * t;
            double hw = Half(x), top = TrayTop(x), bot = Math.Max(2.2, top - thick);
            tray.Add([new V3(x, c - hw, bot), new V3(x, c + hw, bot), new V3(x, c + hw, top), new V3(x, c - hw, top)]);
        }
        int trayRgb = Exotic(f) ? Carbon : Dark;
        b.With(trayRgb, () => b.Loft(tray), 65, 0);
        // Strakes and fences.
        int perSide = f.Tw < 23 || f.L < 145 ? 1 : 2;
        double[] fr = perSide == 1 ? [0.58] : [0.43, 0.78];
        foreach (int s in new[] { -1, 1 })
        {
            foreach (double frac in fr)
            {
                var strake = new List<V3[]>();
                double depthExit = Math.Clamp(0.10 * f.H, 3.8, 5.6);
                for (int i = 0; i < 5; i++)
                {
                    double t = i / 4.0, x = throatX + (exitX - throatX) * t;
                    double y = c + s * Half(x) * frac;
                    double top = TrayTop(x) - 0.15;
                    double dep = 2.0 + (depthExit - 2.0) * Math.Pow(t, 0.85);
                    double bot = Math.Max(2.2, top - dep);
                    strake.Add([new V3(x, y - 0.55, bot), new V3(x, y + 0.55, bot), new V3(x, y + 0.55, top), new V3(x, y - 0.55, top)]);
                }
                b.With(Carbon, () => b.Loft(strake), 75, 0);
            }
            // Outer fence wrapping the tray edge.
            var fence = new List<V3[]>();
            for (int i = 0; i < 5; i++)
            {
                double t = i / 4.0, x = throatX + (exitX - throatX) * t;
                double y = c + s * (Half(x) - 0.55);
                double top = TrayTop(x) + 0.85;
                double depth = 2.7 + 3.8 * Math.Pow(t, 0.8);
                double bot = Math.Max(2.2, TrayTop(x) - depth);
                fence.Add([new V3(x, y - 0.6, bot), new V3(x, y + 0.6, bot), new V3(x, y + 0.6, top), new V3(x, y - 0.6, top)]);
            }
            b.With(Dark, () => b.Loft(fence), 60, 0);
            // Highlight strip on the fence top at the exit.
            double xt = exitX + 1.4, yt = c + s * (Half(xt) - 0.55);
            b.With(b.Skin, () => b.Box(exitX - 0.2, exitX + 2.6, Math.Min(yt - 0.65, yt + 0.65), Math.Max(yt - 0.65, yt + 0.65), TrayTop(exitX) + 0.35, TrayTop(exitX) + 0.95), 105, 0);
        }
        // Centre channel divider / gurney lip along the exit (interrupted at the plate corridor).
        double gurneyZ = TrayTop(exitX) + 0.2;
        b.With(CarbonHi, () => b.Box(exitX - 0.1, exitX + 0.85, c - exitHalf * 0.92, c + exitHalf * 0.92, gurneyZ, gurneyZ + 0.65), 85, 0);
    }

    private static void RearVented(Builder b, CarFit f)
    {
        double c = f.Yc, w = TailW(f);
        bool utility = Utility(f);
        double z0 = Math.Max(2.3, f.Tz - 0.1);
        double height = Clamp(0.12 * f.H, 4.3, 5.8);
        if (Muscle(f)) height = Math.Min(6.2, height + 0.7);
        double z1 = Math.Min(TailCap(f), z0 + height);
        double inner = Math.Max(0.26 * f.Hw, 0.21 * w);
        if (Muscle(f)) inner = Math.Max(0.20 * f.Hw, 0.15 * w);
        double outer = Math.Min(w * 0.96, f.Hw * 0.90);
        if (outer < inner + 5.0) outer = inner + 5.0;
        int frameRgb = utility ? Steel : Carbon;
        for (int s = -1; s <= 1; s += 2)
        {
            double ya = c + s * inner, yb = c + s * outer;
            double lo = Math.Min(ya, yb), hi = Math.Max(ya, yb);
            // Dark recessed look panel.
            RearPatch(b, f, lo + 0.8, hi - 0.8, _ => z0 + 0.55, _ => z1 - 0.45, 1.45, 2.0, Deeper, 140, 127, 6);
            // Frame rails: top, bottom, inner and outer uprights.
            RearPatch(b, f, lo, hi, _ => z1 - 0.75, _ => z1 + 0.1, 2.0, 2.2, frameRgb, 70, 0, 6);
            RearPatch(b, f, lo, hi, _ => z0 - 0.15, _ => z0 + 0.72, 2.0, 2.2, frameRgb, 70, 0, 6);
            RearPatch(b, f, lo, lo + 0.9, _ => z0, _ => z1, 2.0, 2.2, frameRgb, 70, 0, 2);
            RearPatch(b, f, hi - 0.9, hi, _ => z0, _ => z1, 2.0, 2.2, frameRgb, 70, 0, 2);
            // Horizontal slats / exhaust vent bars.
            double span = z1 - z0;
            foreach (double fz in new[] { 0.38, 0.67 })
            {
                double z = z0 + span * fz;
                RearPatch(b, f, lo + 1.0, hi - 1.0, _ => z - 0.38, _ => z + 0.38, 2.05, 1.8, utility ? Dark : Steel, 95, 0, 5);
            }
            // Body-colour / skin brow across the top.
            RearPatch(b, f, lo + 0.35, hi - 0.35, _ => z1 + 0.08, _ => z1 + 0.78, 1.75, 2.0, b.Skin, 110, 0, 5);
            if (utility)
            {
                RearPatch(b, f, c + s * (inner + 1.6) - 0.65, c + s * (inner + 1.6) + 0.65, _ => z0 + 0.65, _ => z1 - 0.65, 2.15, 1.6, Red, 95, 0, 2);
            }
        }
        if (Muscle(f))
        {
            // Twin rectangular exhaust cutout finishers flanking the plate.
            foreach (int s in new[] { -1, 1 })
            {
                double y = c + s * Math.Max(inner + 1.9, 0.17 * w);
                RearPatch(b, f, y - 2.1, y + 2.1, _ => z0 + 0.2, _ => z0 + 2.9, 2.25, 2.0, Chrome, 120, 0, 3);
                RearPatch(b, f, y - 1.25, y + 1.25, _ => z0 + 0.9, _ => z0 + 2.25, 2.45, 1.8, Deeper, 140, 127, 2);
            }
        }
    }

    private static void RearBar(Builder b, CarFit f)
    {
        double c = f.Yc, w = TailW(f);
        bool utility = Utility(f);
        if (utility)
        {
            double z0 = Math.Max(4.2, f.Tz + 0.3);
            double z1 = Math.Min(TailCap(f) + 1.0, z0 + 5.0);
            double bw = Math.Min(w * 0.97, f.Hw * 0.94);
            RearPatch(b, f, c - bw, c + bw, y =>
            {
                double t = Math.Abs(y - c) / Math.Max(1e-6, bw);
                return z0 + 0.9 * Smooth((t - 0.86) / 0.14);
            }, y =>
            {
                double t = Math.Abs(y - c) / Math.Max(1e-6, bw);
                return z1 - 0.8 * Smooth((t - 0.86) / 0.14);
            }, 2.3, 3.2, Dark, 55, 0, 13);
            RearPatch(b, f, c - bw * 0.94, c + bw * 0.94, _ => z1 - 1.0, _ => z1 + 0.25, 2.75, 2.6, Steel, 95, 0, 11);
            foreach (int s in new[] { -1, 1 })
            {
                double yp = c + s * bw * 0.82;
                RearPatch(b, f, yp - 1.9, yp + 1.9, _ => z0 - 0.4, _ => z1 + 0.9, 3.0, 3.2, Dark, 50, 0, 3);
                RearPatch(b, f, yp - 1.15, yp + 1.15, _ => z0 + 0.85, _ => z0 + 1.25, 3.35, 2.6, Deeper, 60, 0, 2);
                // D-ring shackle tabs.
                double yd = c + s * bw * 0.48;
                RearPatch(b, f, yd - 0.7, yd + 0.7, _ => z0 + 1.15, _ => z0 + 2.8, 3.25, 2.9, Chrome, 120, 0, 2);
                // Light pockets.
                double yl = c + s * bw * 0.63;
                RearPatch(b, f, yl - 1.0, yl + 1.0, _ => z0 + 1.75, _ => z0 + 3.35, 3.15, 2.9, Dark, 60, 0, 2);
                RearPatch(b, f, yl - 0.55, yl + 0.55, _ => z0 + 2.15, _ => z0 + 2.95, 3.5, 2.6, Lamp, 120, 0, 2);
            }
            // Step pad on the centre of the beam.
            RearPatch(b, f, c - bw * 0.18, c + bw * 0.18, _ => z0 + 1.6, _ => z1 - 0.2, 3.15, 2.9, Steel, 85, 0, 4);
            RearPatch(b, f, c - bw * 0.12, c + bw * 0.12, _ => z0 + 2.0, _ => z0 + 2.6, 3.45, 2.6, Deeper, 45, 0, 2);
            return;
        }

        double zb0 = Math.Max(2.3, f.Tz - 0.1);
        double barH = 2.25;
        double zBotBar = zb0 + 1.0;
        double fw = Math.Min(w * 0.93, f.Hw * 0.90);
        double reach = Muscle(f) ? 0.80 : Exotic(f) ? 0.68 : 0.72;
        // Horizontal guard bar, chamfered by shrinking at the tips.
        RearPatch(b, f, c - fw * reach, c + fw * reach, y =>
        {
            double t = Math.Abs(y - c) / Math.Max(1e-6, fw * reach);
            return zBotBar + 0.7 * Smooth((t - 0.78) / 0.22);
        }, y =>
        {
            double t = Math.Abs(y - c) / Math.Max(1e-6, fw * reach);
            return zBotBar + barH - 0.7 * Smooth((t - 0.78) / 0.22);
        }, 2.1, 2.8, Exotic(f) ? Carbon : Dark, 65, 0, 11);
        RearPatch(b, f, c - fw * reach * 0.93, c + fw * reach * 0.93, _ => zBotBar + barH - 0.38, _ => zBotBar + barH + 0.15, 2.5, 2.3, b.Skin, 110, 0, 9);
        foreach (int s in new[] { -1, 1 })
        {
            double yR = c + s * Math.Min(fw * 0.47, f.Hw * 0.42);
            double zTopR = Math.Min(f.Hz - 2.8 + (f.Dz < f.Tz + 12 ? 0 : 0), zBotBar + 5.2);
            if (zTopR < zBotBar + 2.2) zTopR = zBotBar + 2.2;
            RearPatch(b, f, yR - 1.15, yR + 1.15, _ => zb0, _ => zTopR, 1.55, 2.6, Dark, 55, 0, 3);
            RearPatch(b, f, yR - 0.7, yR + 0.7, _ => zTopR - 0.6, _ => zTopR + 0.05, 1.9, 2.1, b.Skin, 105, 0, 2);
            // Small billet end caps at the bar ends.
            RearPatch(b, f, c + s * (fw * reach - 1.2) - 0.55, c + s * (fw * reach - 1.2) + 0.55, _ => zBotBar + 0.5, _ => zBotBar + barH - 0.2, 2.45, 2.3, Steel, 100, 0, 2);
        }
    }
}
