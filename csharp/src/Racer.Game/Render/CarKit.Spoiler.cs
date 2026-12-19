using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private static void Spoiler(Builder b, CarFit f, int style, int color)
    {
        double k = Math.Clamp(f.L / 150.0, 0.58, 1.0);
        if (k > 0.985) { SpoilerRaw(b, f, style, color); return; }
        var tmp = new Builder { Rgb = b.Rgb, Skin = b.Skin };
        SpoilerRaw(tmp, f, style, color);
        double xp, zp;
        if (f.IsPickup) { xp = f.X0 + Math.Max(2.4, Math.Min(0.045 * f.L, 7.0)); zp = Math.Max(TopSurf(f, xp, f.Yc), f.Tt); }
        else if (f.IsHatch)
        {
            xp = Math.Clamp(f.RoofX + 1.2, f.X0 + 3.5, f.X1 - 1.5);
            zp = TopSurf(f, Math.Min(xp + 0.8, f.X1 - 1.0), f.Yc);
        }
        else { xp = f.X0 + Math.Max(2.4, Math.Min(0.045 * f.L, 7.2)); zp = TopSurf(f, xp, f.Yc); }
        b.Append(tmp, new V3(xp, f.Yc, zp), k, 0.90 + 0.10 * k, k);
    }

    private static void SpoilerRaw(Builder b, CarFit f, int style, int color)
    {
        if (f.IsPickup) { PickupSpoiler(b, f, style); return; }
        if (f.IsHatch) { HatchSpoiler(b, f, style); return; }
        TrunkSpoiler(b, f, style);
    }

    private static double DeckHalf(CarFit f) => Math.Min(f.Hw * 0.86, Math.Max(f.Tw + 3.0, f.Hw * 0.72));

    /// <summary>A chord-wise wedge lofted across the deck or tailgate, following the measured top surface.</summary>
    private static void SpanWedge(Builder b, CarFit f, double w, double xRear, double chord, Func<double, double> heightAt,
        int rgb, int gloss = 105, int ny = 11, double endTaper = 0.62, double edgeShift = 1.5, double embed = 0.9, double? baseZ = null)
    {
        if (chord < 2 || w < 2) return;
        double Z(double x, double y) => baseZ ?? TopSurf(f, x, y);
        double[] ts = [0.0, 0.10, 0.36, 0.68, 1.0];
        var rings = new List<V3[]>();
        for (int i = 0; i < ny; i++)
        {
            double s = -1 + 2.0 * i / (ny - 1);
            double y = f.Yc + s * w;
            double edge = Smooth((Math.Abs(s) - 0.72) / 0.28);
            double xr = xRear + edgeShift * edge;
            double Hscale = 1.0 - (1.0 - endTaper) * edge;
            double xf = xr + chord * (1 - 0.06 * edge);
            var ring = new List<V3>();
            foreach (double t in ts)
            {
                double x = xr + (xf - xr) * t;
                double z = Z(x, y) + embed + Math.Max(0.55, heightAt(t) * Hscale);
                ring.Add(new V3(x, y, z));
            }
            for (int k = ts.Length - 1; k >= 0; k--)
            {
                double t = ts[k], x = xr + (xf - xr) * t;
                ring.Add(new V3(x, y, Z(x, y) - embed));
            }
            rings.Add([.. ring]);
        }
        b.With(rgb, () => b.Loft(rings), gloss, 0);
    }

    private static void TrunkSpoiler(Builder b, CarFit f, int style)
    {
        double w = DeckHalf(f);
        double xAnchor = f.X0 + Math.Max(2.4, Math.Min(0.045 * f.L, 7.2));
        switch (style)
        {
            case 1:
            {
                double chord = Clamp(0.052 * f.L, 6.5, 10.5);
                double ht = Clamp(0.058 * f.H, 2.6, 3.8);
                SpanWedge(b, f, w, xAnchor, chord, t => 0.75 + (ht - 0.75) * Math.Pow(1 - t, 0.72), b.Skin, 110, 11, 0.55, 1.4);
                break;
            }
            case 2:
            {
                double chord = Clamp(0.072 * f.L, 9.5, 14.0);
                double ht = Clamp(0.125 * f.H, 5.4, 8.4);
                SpanWedge(b, f, w, xAnchor + 0.4, chord, t => 0.85 + (ht - 0.85) * Math.Pow(1 - t, 1.45), b.Skin, 110, 13, 0.35, 2.0);
                break;
            }
            case 3:
            {
                double half = Math.Min(f.Hw * 0.88, f.Hw - 0.6);
                double chord = Clamp(0.056 * f.L, 6.8, 9.4);
                double thick = Clamp(0.22 * chord, 1.8, 2.4);
                double tanA = 0.145;
                double xFoot = Math.Max(xAnchor + chord * 0.55, xAnchor + 4.0);
                xFoot = Math.Min(xFoot, Math.Max(xAnchor + 3.5, f.Dx - 2.0));
                double off = half * 0.42;
                double deckTop = Math.Max(TopSurf(f, xFoot, f.Yc - off), TopSurf(f, xFoot, f.Yc + off));
                double gap = Clamp(0.06 * f.H, 3.1, 4.9);
                double maxBottom = f.H - 0.5 - chord * tanA - thick * 0.85;
                gap = Math.Max(2.7, Math.Min(gap, maxBottom - deckTop));
                double bladeBottom = deckTop + gap;
                double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
                double xBlade = xFoot - chord * 0.12;
                foreach (int s in new[] { -1, 1 })
                {
                    double yP = f.Yc + s * off;
                    Pylon(b, xFoot, xBlade - 1.0, yP, TopSurf(f, xFoot, yP) - 1.2, bladeBottom + 0.1, 5.2, 3.8, 2.0, Dark, 45);
                    Pylon(b, xFoot + 0.2, xFoot + 0.2, yP, TopSurf(f, xFoot, yP) - 1.0, TopSurf(f, xFoot, yP) + 0.35, 5.8, 5.2, 3.0, Carbon, 60);
                }
                WingAssembly(b, f.Yc, xBlade, zC, half, chord, thick, tanA, b.Skin, Carbon, Clamp(chord * 0.38, 2.8, 4.0), Clamp(chord * 0.36, 2.5, 3.8), true, false, 1.0, 0.4, 0.92, 0.35);
                break;
            }
            case 4:
            {
                double half = Math.Min(f.Hw * 0.97, f.Hw + 1.0);
                double chord = Clamp(0.074 * f.L, 9.2, 12.0);
                double thick = 1.95;
                double tanA = 0.175;
                double xFoot = Math.Min(Math.Max(xAnchor + chord * 0.7 + 2.5, xAnchor + 6.0), Math.Max(xAnchor + 5.0, f.Dx - 2.0));
                double off = half * 0.42;
                double deckTop = Math.Max(TopSurf(f, xFoot, f.Yc - off), TopSurf(f, xFoot, f.Yc + off));
                double maxTop = f.H + (Exotic(f) ? 2.6 : -0.6);
                double maxBottom = maxTop - chord * tanA - thick * 0.82;
                double gap = Clamp(0.145 * f.H, 5.8, 8.8);
                gap = Math.Max(4.2, Math.Min(gap, maxBottom - deckTop));
                double bladeBottom = deckTop + gap;
                double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
                double xBlade = xFoot - chord * 0.06;
                double bladeTop = zC + chord * tanA * 0.5 + thick * 0.45;
                foreach (int s in new[] { -1, 1 })
                {
                    double yP = f.Yc + s * off;
                    double zBase = TopSurf(f, xFoot, yP);
                    Pylon(b, xFoot + 0.2, xFoot + 0.2, yP, zBase - 1.0, zBase + 0.95, 5.8, 5.0, 3.2, Dark, 45);
                    var path = new[]
                    {
                        new V3(xFoot, yP, zBase + 0.5),
                        new V3(xFoot - 0.8, yP, bladeTop + 1.9),
                        new V3(xBlade + 0.18 * chord, yP, bladeTop + 1.65),
                        new V3(xBlade + 0.08 * chord, yP, bladeTop + 0.15),
                    };
                    b.With(CarbonDark, () => b.Tube(path, 0.68, 4), 70, 0);
                }
                WingAssembly(b, f.Yc, xBlade, zC, half, chord, thick, tanA, Carbon, Dark, Clamp(chord * 0.30, 2.8, 3.7), Clamp(chord * 0.36, 3.6, 4.7), true, true, 1.2, 0.55, 0.94, 0.45);
                break;
            }
            default:
            {
                LowActiveWing(b, f, roofAnchor: false);
                break;
            }
        }
    }

    private static void HatchSpoiler(Builder b, CarFit f, int style)
    {
        double roofEdge = Math.Clamp(f.RoofX + 1.2, f.X0 + 3.5, f.X1 - 1.2);
        double roofHalf = Math.Min(f.Hw * 0.80, Math.Max(f.Hw - 2.4, 5.0));
        switch (style)
        {
            case 1:
                RoofVisor(b, f, Math.Clamp(0.042 * f.L, 5.0, 8.0), 2.2, 0.62, 2.1, 0.9);
                break;
            case 2:
                RoofVisor(b, f, Math.Clamp(0.060 * f.L, 8.0, 11.5), Math.Clamp(0.085 * f.H, 4.4, 6.8), 0.38, 2.5, 1.45);
                break;
            case 3:
            {
                double half = Math.Min(f.Hw * 0.78, Math.Max(f.Hw - 2.0, 5.5));
                double chord = Clamp(0.046 * f.L, 6.2, 8.4);
                double thick = Clamp(0.24 * chord, 1.8, 2.5);
                double tanA = 0.14;
                double xFoot = Math.Min(roofEdge - 0.4, f.X1 - 3.0);
                double off = half * 0.40;
                double deckTop = Math.Max(TopSurf(f, xFoot, f.Yc - off), TopSurf(f, xFoot, f.Yc + off));
                double gap = Clamp(0.055 * f.H, 2.9, 4.4);
                double maxBottom = f.H + 2.2 - chord * tanA - thick * 0.85;
                gap = Math.Max(2.3, Math.Min(gap, maxBottom - deckTop));
                double bladeBottom = deckTop + gap;
                double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
                double xBlade = xFoot - 2.2 - chord * 0.12;
                foreach (int s in new[] { -1, 1 })
                {
                    double yP = f.Yc + s * off;
                    Pylon(b, xFoot, xBlade + 1.2, yP, TopSurf(f, xFoot, yP) - 1.1, bladeBottom + 0.08, 5.0, 3.8, 2.0, Dark, 45);
                    Pylon(b, xFoot + 0.2, xFoot + 0.2, yP, TopSurf(f, xFoot, yP) - 0.9, TopSurf(f, xFoot, yP) + 0.35, 5.6, 5.0, 3.0, Carbon, 60);
                }
                WingAssembly(b, f.Yc, xBlade, zC, half, chord, thick, tanA, b.Skin, Carbon, Clamp(chord * 0.38, 2.5, 3.4), Clamp(chord * 0.42, 2.7, 3.8), true, false, 0.8, 0.3, 0.92, 0.3);
                break;
            }
            case 4:
            {
                double half = Math.Min(f.Hw * 0.86, Math.Max(f.Hw - 1.2, 6.0));
                double chord = Clamp(0.062 * f.L, 8.4, 11.2);
                double thick = 1.95;
                double tanA = 0.17;
                double xFoot = Math.Min(roofEdge + 0.6, f.X1 - 3.2);
                double off = half * 0.39;
                double deckTop = Math.Max(TopSurf(f, xFoot, f.Yc - off), TopSurf(f, xFoot, f.Yc + off));
                double maxBottom = f.H + 3.2 - chord * tanA - thick * 0.84;
                double gap = Clamp(0.12 * f.H, 5.2, 7.6);
                gap = Math.Max(4.0, Math.Min(gap, maxBottom - deckTop));
                double bladeBottom = deckTop + gap;
                double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
                double xBlade = xFoot - chord * 0.55;
                double bladeTop = zC + chord * tanA * 0.5 + thick * 0.45;
                foreach (int s in new[] { -1, 1 })
                {
                    double yP = f.Yc + s * off;
                    double zBase = TopSurf(f, xFoot, yP);
                    Pylon(b, xFoot, xFoot, yP, zBase - 1.0, zBase + 0.9, 5.2, 4.8, 2.8, Dark, 45);
                    var path = new[]
                    {
                        new V3(xFoot, yP, zBase + 0.4),
                        new V3(xFoot - 0.7, yP, bladeTop + 1.6),
                        new V3(xBlade + 0.18 * chord, yP, bladeTop + 1.4),
                        new V3(xBlade + 0.06 * chord, yP, bladeTop + 0.12),
                    };
                    b.With(CarbonDark, () => b.Tube(path, 0.64, 4), 70, 0);
                }
                WingAssembly(b, f.Yc, xBlade, zC, half, chord, thick, tanA, Carbon, Dark, Clamp(chord * 0.30, 2.8, 3.6), Clamp(chord * 0.42, 4.0, 5.2), true, true, 1.1, 0.5, 0.93, 0.4);
                break;
            }
            default:
                LowActiveWing(b, f, roofAnchor: true);
                break;
        }
    }

    private static void RoofVisor(Builder b, CarFit f, double chord, double ht, double power, double wFrac, double embed)
    {
        double roofEdge = Math.Clamp(f.RoofX + 1.2, f.X0 + 3.5, f.X1 - 1.2);
        double w = Math.Min(f.Hw * wFrac, Math.Max(f.Hw - 2.6, 4.5));
        double xFront = roofEdge;
        double xRear = Math.Max(f.X0 - 2.2, xFront - chord);
        int ny = 11;
        double[] ts = [0.0, 0.12, 0.36, 0.68, 1.0];
        var rings = new List<V3[]>();
        for (int i = 0; i < ny; i++)
        {
            double s = -1 + 2.0 * i / (ny - 1), y = f.Yc + s * w;
            double edge = Smooth((Math.Abs(s) - 0.70) / 0.30);
            double zEdge = TopSurf(f, xFront, y) + 0.95;
            double xr = xRear + 1.6 * edge;
            double scale = 1 - 0.70 * edge;
            var ring = new List<V3>();
            foreach (double t in ts)
            {
                double x = xr + (xFront - xr) * t;
                double z = zEdge + Math.Max(0.4, (0.75 + (ht - 0.75) * Math.Pow(1 - t, power)) * scale);
                ring.Add(new V3(x, y, z));
            }
            for (int k = ts.Length - 1; k >= 0; k--)
            {
                double x = xr + (xFront - xr) * ts[k];
                ring.Add(new V3(x, y, zEdge - embed));
            }
            rings.Add([.. ring]);
        }
        b.With(b.Skin, () => b.Loft(rings), 110, 0);
        // Dark glass-shadow lip under the trailing edge.
        var lip = new List<V3[]>();
        for (int i = 0; i < ny; i++)
        {
            double s = -1 + 2.0 * i / (ny - 1), y = f.Yc + s * w * 0.94;
            double edge = Smooth((Math.Abs(s) - 0.72) / 0.28);
            double xr = xRear + 1.0 + 1.5 * edge;
            double zEdge = TopSurf(f, xFront, y) + 0.95;
            double zTop = zEdge + Math.Max(0.5, (0.75 + (ht - 0.75) * 0.8) * (1 - 0.62 * edge));
            lip.Add([new V3(xr - 0.2, y, zTop - 0.55), new V3(xr + 0.7, y, zTop - 0.7), new V3(xr + 0.7, y, zTop - 1.15), new V3(xr - 0.2, y, zTop - 1.0)]);
        }
        b.With(CarbonDark, () => b.Loft(lip), 60, 0);
    }

    private static void PickupSpoiler(Builder b, CarFit f, int style)
    {
        double wBed = Math.Min(f.Hw * 0.84, Math.Max(f.Tw - 0.5, f.Hw * 0.66));
        double xAnchor = f.X0 + Math.Max(2.2, Math.Min(0.035 * f.L, 7.0));
        switch (style)
        {
            case 1:
            {
                double chord = Clamp(0.042 * f.L, 7.0, 10.0);
                double ht = Clamp(0.07 * f.H, 4.6, 5.8);
                SpanWedge(b, f, wBed, xAnchor, chord, t => 0.8 + (ht - 0.8) * Math.Pow(1 - t, 0.8), b.Skin, 110, 13, 0.5, 1.2, baseZ: f.Tt);
                // Dark trailing lip band gives the body-colour cap a visible edge against the tailgate.
                SpanWedge(b, f, wBed * 0.95, xAnchor + 0.1, Math.Min(2.5, chord * 0.34), t => 0.65 + 1.25 * Math.Pow(1 - t, 0.9),
                    Carbon, 85, 13, 0.45, 0.5, 0.9, f.Tt + ht - 0.15);
                break;
            }
            case 2:
            {
                double chord = Clamp(0.06 * f.L, 10.0, 13.0);
                double ht = Clamp(0.10 * f.H, 7.0, 9.2);
                double capH = ht * 0.62;
                SpanWedge(b, f, wBed, xAnchor + 0.3, chord, t => 0.8 + (capH - 0.8) * Math.Pow(1 - t, 1.2), b.Skin, 110, 13, 0.35, 1.9, baseZ: f.Tt);
                // Swept carbon trailing kick over the rear third of the sport cap.
                SpanWedge(b, f, wBed * 0.96, xAnchor + 0.15, chord * 0.52, t => 0.9 + 2.2 * Math.Pow(1 - t, 1.25),
                    Carbon, 85, 13, 0.35, 0.9, 0.9, f.Tt + capH - 0.1);
                break;
            }
            case 3: TruckWing(b, f, swan: false, low: false); break;
            case 4: TruckWing(b, f, swan: true, low: false); break;
            default:
            {
                // Tailgate cap plus a low raised bed blade: the active aero truck spoiler.
                double chordCap = Clamp(0.032 * f.L, 5.2, 8.2);
                SpanWedge(b, f, wBed, xAnchor, chordCap, t => 0.7 + 2.4 * Math.Pow(1 - t, 0.8), b.Skin, 110, 11, 0.5, 1.2, baseZ: f.Tt);
                TruckWing(b, f, swan: false, low: true);
                break;
            }
        }
    }

    private static void TruckWing(Builder b, CarFit f, bool swan, bool low)
    {
        double half = Math.Min(f.Hw * 0.84, Math.Max(f.Tw, f.Hw * 0.68));
        double xFoot = low || swan ? f.X0 + Math.Max(10.0, Math.Min(0.085 * f.L, 20.0)) : f.X0 + Math.Max(6.0, Math.Min(0.06 * f.L, 14.0));
        double off = half * (low || swan ? 0.37 : 0.62);
        double chord = low ? Clamp(0.050 * f.L, 7.5, 10.0) : swan ? Clamp(0.062 * f.L, 10.5, 13.2) : Clamp(0.050 * f.L, 7.8, 10.5);
        double thick = low ? 1.9 : swan ? 2.15 : 2.0;
        double tanA = low ? 0.08 : swan ? 0.17 : 0.125;
        double zPylL = TopSurf(f, xFoot, f.Yc - off), zPylR = TopSurf(f, xFoot, f.Yc + off);
        double footMax = Math.Max(zPylL, zPylR);
        double railTop = Math.Max(TopSurf(f, xFoot, f.Yc + 0.68 * f.Hw), TopSurf(f, xFoot, f.Yc - 0.68 * f.Hw));
        double baseZ = Math.Max(footMax, Math.Max(f.Rz + 0.7, TopSurf(f, xFoot, f.Yc) + 1.0));
        double maxTop = f.H - (low ? 2.8 : 0.9);
        double maxBottom = maxTop - chord * tanA - thick * 0.82;
        double gap = low ? Clamp(0.055 * f.H, 3.2, 4.6) : swan ? Clamp(0.16 * f.H, 9.2, 13.5) : Clamp(0.12 * f.H, 7.4, 10.0);
        gap = Math.Max(low ? 2.8 : swan ? 6.5 : 5.8, Math.Min(gap, maxBottom - baseZ));
        double bladeBottom = baseZ + gap;
        double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
        double xBlade = xFoot - chord * (low || swan ? 0.08 : 0.10);
        double bladeTop = zC + chord * tanA * 0.5 + thick * 0.45;
        foreach (int s in new[] { -1, 1 })
        {
            double yP = f.Yc + s * off;
            double zP = swan || low ? TopSurf(f, xFoot, yP) : Math.Max(TopSurf(f, xFoot, yP), f.Rz);
            if (swan)
            {
                Pylon(b, xFoot + 0.2, xFoot + 0.2, yP, zP - 1.0, zP + 0.95, 5.6, 4.8, 3.0, Dark, 45);
                var path = new[]
                {
                    new V3(xFoot, yP, zP + 0.5),
                    new V3(xFoot - 0.7, yP, bladeTop + 1.8),
                    new V3(xBlade + 0.18 * chord, yP, bladeTop + 1.6),
                    new V3(xBlade + 0.06 * chord, yP, bladeTop + 0.15),
                };
                b.With(CarbonDark, () => b.Tube(path, 0.66, 4), 70, 0);
            }
            else
            {
                Pylon(b, xFoot, xBlade - 0.8, yP, zP - 1.2, bladeBottom + 0.1, 5.2, 3.9, 2.3, Dark, 45);
                Pylon(b, xFoot + 0.2, xFoot + 0.2, yP, zP - 1.0, zP + 0.4, 5.8, 5.2, 3.2, Carbon, 60);
            }
        }
        int bladeRgb = swan ? Carbon : b.Skin;
        int endRgb = Dark;
        WingAssembly(b, f.Yc, xBlade, zC, half, chord, thick, tanA, bladeRgb, endRgb,
            low ? 1.2 : swan ? Clamp(chord * 0.35, 3.4, 4.4) : Clamp(chord * 0.38, 2.8, 3.6),
            low ? 3.0 : swan ? Clamp(chord * 0.42, 4.4, 5.2) : Clamp(chord * 0.36, 2.6, 3.4),
            !low, low || swan, swan ? 1.1 : 0.8, swan ? 0.5 : 0.3, 0.93, 0.32);
    }

    private static void LowActiveWing(Builder b, CarFit f, bool roofAnchor)
    {
        double roofEdge = Math.Clamp(f.RoofX + 1.2, f.X0 + 3.5, f.X1 - 1.2);
        double wPanel = roofAnchor ? Math.Min(f.Hw * 0.78, f.Hw - 2.5) : DeckHalf(f);
        double chordP = roofAnchor ? Clamp(0.046 * f.L, 6.0, 8.8) : Clamp(0.050 * f.L, 6.2, 9.2);
        double xFrontP = roofAnchor ? Math.Min(roofEdge, f.X1 - 1.2) : f.X0 + Math.Max(2.4, Math.Min(0.045 * f.L, 7.0)) + chordP;
        double xRearP = xFrontP - chordP;
        if (roofAnchor)
        {
            // Low roof-edge plinth lip (deliberately much thinner than the ducktail).
            var rings = new List<V3[]>();
            for (int i = 0; i < 11; i++)
            {
                double s = -1 + 2.0 * i / 10.0, y = f.Yc + s * wPanel;
                double edge = Smooth((Math.Abs(s) - 0.7) / 0.3);
                double zE = TopSurf(f, xFrontP, y) + 0.95;
                double xr = xRearP + 1.0 * edge, sc = 1 - 0.65 * edge;
                rings.Add([
                    new V3(xr, y, zE - 0.9), new V3(xr, y, zE + 1.15 * sc), new V3(xr + chordP * 0.4, y, zE + 0.9 * sc),
                    new V3(xFrontP, y, zE + 0.55 * sc), new V3(xFrontP, y, zE - 0.9)]);
            }
            b.With(b.Skin, () => b.Loft(rings), 110, 0);
        }
        else
        {
            SpanWedge(b, f, wPanel, xRearP, chordP, t => 0.45 + 0.75 * Math.Pow(1 - t, 0.85), b.Skin, 110, 11, 0.45, 1.0);
        }
        double half = Math.Min(f.Hw * 0.94, Math.Max(wPanel + 2.2, f.Hw * 0.90));
        if (half > f.Hw + 1.0) half = f.Hw + 1.0;
        double chord = Clamp(0.050 * f.L, 6.5, 8.5);
        double thick = 1.45;
        double tanA = 0.04;
        double xFoot = roofAnchor ? Math.Min(roofEdge - 1.4, xFrontP - 1.0) : xFrontP - chordP * 0.55;
        double off = half * 0.37;
        double zFootL = TopSurf(f, xFoot, f.Yc - off), zFootR = TopSurf(f, xFoot, f.Yc + off);
        double footMax = Math.Max(zFootL, zFootR);
        double baseRef = roofAnchor ? footMax + 0.55 : footMax + 0.75;
        if (!roofAnchor) baseRef = Math.Max(baseRef, TopSurf(f, xFoot, f.Yc) + 0.55);
        double maxTop = f.H + (roofAnchor ? 3.2 : 1.2);
        double maxBottom = maxTop - chord * tanA - thick * 0.82;
        double gap = Clamp(0.025 * f.H, 1.8, 2.6);
        gap = Math.Max(1.7, Math.Min(gap, maxBottom - baseRef));
        double bladeBottom = baseRef + gap;
        double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
        double xBlade = xFoot - chord * 0.38;
        // Low inboard actuators plus a central mechanism pod.
        foreach (int s in new[] { -1, 1 })
        {
            double yP = f.Yc + s * off;
            double zP = TopSurf(f, xFoot, yP);
            Pylon(b, xFoot, xBlade + 0.4, yP, zP - 1.0, bladeBottom + 0.06, 3.4, 2.6, 1.5, Dark, 50);
        }
        double zCtr = TopSurf(f, xFoot, f.Yc);
        b.With(Dark, () => b.Box(xFoot - 1.3, xFoot + 1.6, f.Yc - 1.25, f.Yc + 1.25, zCtr - 0.6, Math.Min(bladeBottom, zCtr + 1.45)), 55, 0);
        b.With(CarbonHi, () => b.Box(xFoot - 0.8, xFoot + 1.0, f.Yc - 0.7, f.Yc + 0.7, Math.Min(bladeBottom, zCtr + 1.45), Math.Min(bladeBottom + 0.18, zCtr + 1.75)), 85, 0);
        WingAssembly(b, f.Yc, xBlade, zC, half, chord, thick, tanA, Carbon, b.Skin, 0.95, 2.15, false, true, 0.6, 0.35, 0.95, 0.25);
    }

    private static void Pylon(Builder b, double xBase, double xTop, double y, double zBase, double zTop, double baseLen, double topLen, double width, int rgb, int gloss)
    {
        double dh = width * 0.5;
        V3[] r0 = [new V3(xBase - baseLen * 0.5, y - dh, zBase), new V3(xBase + baseLen * 0.5, y - dh, zBase),
            new V3(xBase + baseLen * 0.5, y + dh, zBase), new V3(xBase - baseLen * 0.5, y + dh, zBase)];
        V3[] r1 = [new V3(xTop - topLen * 0.5, y - dh * 0.85, zTop), new V3(xTop + topLen * 0.5, y - dh * 0.85, zTop),
            new V3(xTop + topLen * 0.5, y + dh * 0.85, zTop), new V3(xTop - topLen * 0.5, y + dh * 0.85, zTop)];
        b.With(rgb, () => b.Loft([r0, r1], true, true), gloss, 0);
    }

    /// <summary>Lofted cambered wing blade with span arc, taper, optional gurney, and chamfered endplates.</summary>
    private static void WingAssembly(Builder b, double c, double xBlade, double zC, double halfSpan, double chord, double thick,
        double tanA, int bladeRgb, int endRgb, double endAbove, double endBelow, bool accent, bool gurney,
        double sweep, double arc, double taper, double tipRise)
    {
        int nx = 9;
        var rings = new List<V3[]>();
        var te = new List<V3>();
        for (int i = 0; i < nx; i++)
        {
            double s = -1 + 2.0 * i / (nx - 1), y = c + s * halfSpan;
            double cs = chord * (taper + (1 - taper) * (1 - Math.Pow(Math.Abs(s), 1.6)));
            double xs = xBlade - sweep * Math.Pow(Math.Abs(s), 1.7) + arc * (1 - s * s) * 0.0;
            double zs = zC + tipRise * s * s;
            rings.Add(Airfoil(y, xs, zs, cs, thick, tanA));
            double ht = Math.Max(0.8, thick * 0.5);
            te.Add(new V3(xs - cs * 0.5, y, zs + cs * tanA * 0.5 + ht * 0.2));
        }
        b.With(bladeRgb, () => b.Loft(rings, true, true), 100, 0);
        if (gurney)
        {
            var gr = new List<V3[]>();
            for (int i = 0; i < nx; i++)
            {
                var p = te[i];
                gr.Add([new V3(p.X - 0.90, p.Y, p.Z - 0.20), new V3(p.X + 0.15, p.Y, p.Z - 0.20),
                    new V3(p.X + 0.15, p.Y, p.Z + 1.12), new V3(p.X - 0.55, p.Y, p.Z + 1.12)]);
            }
            b.With(CarbonHi, () => b.Loft(gr, true, true), 85, 0);
        }
        foreach (int s in new[] { -1, 1 })
        {
            double yE = c + s * halfSpan;
            double xP = xBlade - sweep * 0.72;
            var top = EndplatePoly(xP, zC, chord, endAbove, endBelow, yE + s * 1.1);
            b.With(endRgb, () => b.Slab(top, new V3(0, s * 1.1, 0), new V3(0, s, 0)), 90, 0);
            if (accent)
            {
                var stripe = new[]
                {
                    new V3(xP - chord * 0.44, yE + s * 1.2, zC + endAbove - 0.95),
                    new V3(xP + chord * 0.34, yE + s * 1.2, zC + endAbove - 0.95),
                    new V3(xP + chord * 0.43, yE + s * 1.2, zC + endAbove - 1.55),
                    new V3(xP - chord * 0.42, yE + s * 1.2, zC + endAbove - 1.55),
                };
                b.With(b.Skin, () => b.Slab(stripe, new V3(0, s * 0.18, 0), new V3(0, s, 0), false), 105, 0);
            }
        }
    }

    private static V3[] Airfoil(double y, double xC, double zC, double chord, double thick, double tanA)
    {
        double X(double t) => xC + chord * (0.5 - t);
        double Z(double t, double off) => zC + chord * tanA * (t - 0.5) + off;
        double ht = Math.Max(0.8, thick * 0.5);
        return
        [
            new V3(X(0.0), y, Z(0, 0.0)),
            new V3(X(0.16), y, Z(0.16, ht * 0.92)),
            new V3(X(0.42), y, Z(0.42, ht * 0.80)),
            new V3(X(0.74), y, Z(0.74, ht * 0.42)),
            new V3(X(1.0), y, Z(1.0, 0.15)),
            new V3(X(0.78), y, Z(0.78, -ht * 0.30)),
            new V3(X(0.45), y, Z(0.45, -ht * 0.72)),
            new V3(X(0.16), y, Z(0.16, -ht * 0.66)),
        ];
    }

    private static V3[] EndplatePoly(double xC, double zC, double chord, double above, double below, double y)
    {
        double zLo = zC - below, zHi = zC + above;
        return
        [
            new V3(xC - chord * 0.60, y, zLo),
            new V3(xC + chord * 0.50, y, zLo + chord * 0.06),
            new V3(xC + chord * 0.63, y, zC - chord * 0.05),
            new V3(xC + chord * 0.42, y, zHi),
            new V3(xC - chord * 0.40, y, zHi - chord * 0.03),
            new V3(xC - chord * 0.64, y, zHi - above * 0.38),
        ];
    }
}
