using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private static void Spoiler(Builder b, CarFit f, int style, int color)
    {
        // Size at construction time. Scaling the completed assembly around
        // a central pivot also moves its measured feet away from the deck.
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
        // Follow the supporting panel. Across a factory wing the top hit can
        // jump between the blade and the boot lid in a single step.
        double mount = xRear + chord * .36;
        double anchor = baseZ ?? MeshTopOf(b, f, mount, f.Yc);
        double slope = 0, camber = 0;
        if (!baseZ.HasValue)
        {
            // Fit a smooth crown through the centre mounting station.
            // Bound both gradients when a ray misses the supporting panel.
            double front = MeshTopOf(b, f, xRear + chord, f.Yc);
            double rear = MeshTopOf(b, f, xRear, f.Yc);
            slope = Clamp((front - rear) / chord, -.18, .18);
            double left = MeshTopOf(b, f, mount, f.Yc - .8 * w);
            double right = MeshTopOf(b, f, mount, f.Yc + .8 * w);
            camber = Clamp(((left + right) * .5 - anchor) / .64, -.09 * w, .04 * w);
            // A centre ray can pass through an opening. Shift the whole
            // profile to its nearest seat, preserving the smooth upper face.
            var seat = Seat(b, new V3(mount, f.Yc, anchor));
            anchor = seat.Z - slope * (seat.X - mount) - camber * Math.Pow((seat.Y - f.Yc) / w, 2);
        }
        double Z(double x, double y) => anchor + slope * (x - mount) + camber * Math.Pow((y - f.Yc) / w, 2);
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
        b.With(rgb, () => b.Loft(rings), gloss, rgb == b.Skin ? b.Flags : 0);
    }

    private static void TrunkSpoiler(Builder b, CarFit f, int style)
    {
        double w = DeckHalf(f);
        double xAnchor = f.X0 + Math.Max(2.4, Math.Min(0.045 * f.L, 7.2));
        // A raised factory wing can be the first hit over the boot. Fit a
        // short trailing lip on its blade instead of a second deck across it.
        if (style is 1 or 2 && b.Source != null)
        {
            double mount = xAnchor + 1;
            double deck = MeshTopOf(b, f, mount + .075 * f.L, f.Yc);
            double top = MeshTopOf(b, f, mount, f.Yc);
            if (top - deck > .09 * f.H &&
                Math.Abs(MeshTopOf(b, f, mount, f.Yc - .72 * w) - top) < 1.5 &&
                Math.Abs(MeshTopOf(b, f, mount, f.Yc + .72 * w) - top) < 1.5)
            {
                double chord = style == 1 ? 2.4 : 3.6;
                double rise = style == 1 ? .85 : 1.55;
                SpanWedge(b, f, w * .8, mount - chord * .36, chord, t => rise * (1 - t),
                    Carbon, 75, edgeShift: .2, embed: .35);
                return;
            }
        }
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
                double ht = Clamp(0.092 * f.H, 3.8, 6.5);
                SpanWedge(b, f, w, xAnchor + 0.4, chord, t => 0.85 + (ht - 0.85) * Math.Pow(1 - t, 1.45), b.Skin, 110, 13, 0.35, 2.0);
                break;
            }
            case 3:
            {
                double half = Math.Min(f.Hw * 0.82, f.Hw - 1.0);
                double chord = Clamp(0.050 * f.L, 6.0, 8.4);
                double thick = Clamp(0.22 * chord, 1.6, 2.1);
                double tanA = 0.145;
                double xFoot = Math.Max(xAnchor + chord * 0.55, xAnchor + 4.0);
                xFoot = Math.Min(xFoot, Math.Max(xAnchor + 3.5, f.Dx - 2.0));
                double off = half * 0.42;
                double zDeckL = MeshTopOf(b, f, xFoot, f.Yc - off), zDeckR = MeshTopOf(b, f, xFoot, f.Yc + off);
                double deckTop = Math.Max(zDeckL, zDeckR);
                double gap = Clamp(0.050 * f.H, 2.4, 3.8);
                double maxBottom = f.H - 0.5 - chord * tanA - thick * 0.85;
                gap = Math.Max(2.0, Math.Min(gap, maxBottom - deckTop));
                double bladeBottom = deckTop + gap;
                double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
                double xBlade = xFoot - chord * 0.12;
                foreach (int s in new[] { -1, 1 })
                {
                    double yP = f.Yc + s * off;
                    double zDeck = MeshTopOf(b, f, xFoot, yP);
                    Pylon(b, xFoot, xBlade - 0.8, yP, zDeck - 0.9, bladeBottom + 0.12, 4.6, 3.4, 1.8, Dark, 45);
                    Pylon(b, xFoot + 0.15, xFoot + 0.15, yP, zDeck - 0.55, zDeck + 0.22, 4.4, 3.8, 2.5, Dark, 45);
                }
                WingAssembly(b, f.Yc, xBlade, zC, half, chord, thick, tanA, b.Skin, b.Skin, Clamp(chord * 0.28, 2.0, 2.8), Clamp(chord * 0.28, 1.8, 2.6), true, false, 0.8, 0.30, 0.92, 0.26);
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
                double deckTop = Math.Max(MeshTopOf(b, f, xFoot, f.Yc - off), MeshTopOf(b, f, xFoot, f.Yc + off));
                double maxTop = f.H + (Exotic(f) ? 2.0 : -1.0);
                double maxBottom = maxTop - chord * tanA - thick * 0.82;
                double gap = Clamp(0.125 * f.H, 4.8, 7.4);
                gap = Math.Max(3.6, Math.Min(gap, maxBottom - deckTop));
                double bladeBottom = deckTop + gap;
                double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
                double xBlade = xFoot - chord * 0.06;
                double bladeTop = zC + chord * tanA * 0.5 + thick * 0.45;
                foreach (int s in new[] { -1, 1 })
                {
                    double yP = f.Yc + s * off;
                    double zBase = MeshTopOf(b, f, xFoot, yP);
                    Pylon(b, xFoot + 0.2, xFoot + 0.2, yP, zBase - 0.9, zBase + 0.7, 4.8, 4.2, 2.8, Dark, 45);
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

    // RoofX may be on the sloping hatch glass. Reserve enough flat roof
    // ahead of the break for the rear half of the mounting pad.
    private static double HatchEdge(CarFit f)
    {
        var roof = RoofOf(f);
        double x = roof.Open ? f.RoofX + 1.2 : roof.Rear + Math.Min(4, .38 * (roof.Front - roof.Rear));
        return Math.Clamp(x, f.X0 + 3.5, f.X1 - 1.2);
    }

    private static void HatchSpoiler(Builder b, CarFit f, int style)
    {
        double roofEdge = HatchEdge(f);
        switch (style)
        {
            case 1:
                RoofVisor(b, f, Math.Clamp(0.040 * f.L, 4.6, 7.0), 1.35, 0.72, 0.78, 0.85);
                break;
            case 2:
                RoofVisor(b, f, Math.Clamp(0.056 * f.L, 7.0, 10.0), Math.Clamp(0.066 * f.H, 2.7, 4.2), 0.52, 0.82, 1.0);
                break;
            case 3:
            {
                double half = Math.Min(f.Hw * 0.78, Math.Max(f.Hw - 2.0, 5.5));
                double chord = Clamp(0.046 * f.L, 6.2, 8.4);
                double thick = Clamp(0.24 * chord, 1.8, 2.5);
                double tanA = 0.14;
                double xFoot = Math.Min(roofEdge - 0.6, f.X1 - 3.0);
                double off = half * 0.40;
                double deckTop = Math.Max(MeshTopOf(b, f, xFoot, f.Yc - off), MeshTopOf(b, f, xFoot, f.Yc + off));
                double gap = Clamp(0.050 * f.H, 2.2, 3.4);
                double maxBottom = f.H + 1.6 - chord * tanA - thick * 0.85;
                gap = Math.Max(1.8, Math.Min(gap, maxBottom - deckTop));
                double bladeBottom = deckTop + gap;
                double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
                double xBlade = xFoot - 1.8 - chord * 0.12;
                foreach (int s in new[] { -1, 1 })
                {
                    double yP = f.Yc + s * off;
                    double zDeck = MeshTopOf(b, f, xFoot, yP);
                    Pylon(b, xFoot, xBlade + 1.0, yP, zDeck - 0.9, bladeBottom + 0.08, 4.4, 3.2, 1.7, Dark, 45);
                    Pylon(b, xFoot + 0.15, xFoot + 0.15, yP, zDeck - 0.45, zDeck + 0.20, 4.2, 3.6, 2.4, Dark, 45);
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
                double xFoot = Math.Min(roofEdge + 0.3, f.X1 - 3.2);
                double off = half * 0.39;
                double deckTop = Math.Max(MeshTopOf(b, f, xFoot, f.Yc - off), MeshTopOf(b, f, xFoot, f.Yc + off));
                double maxBottom = f.H + 2.4 - chord * tanA - thick * 0.84;
                double gap = Clamp(0.10 * f.H, 4.2, 6.2);
                gap = Math.Max(3.4, Math.Min(gap, maxBottom - deckTop));
                double bladeBottom = deckTop + gap;
                double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
                double xBlade = xFoot - chord * 0.50;
                double bladeTop = zC + chord * tanA * 0.5 + thick * 0.45;
                foreach (int s in new[] { -1, 1 })
                {
                    double yP = f.Yc + s * off;
                    double zBase = MeshTopOf(b, f, xFoot, yP);
                    Pylon(b, xFoot, xFoot, yP, zBase - 0.9, zBase + 0.6, 4.4, 4.0, 2.4, Dark, 45);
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
                RoofVisor(b, f, Math.Clamp(0.044 * f.L, 5.2, 7.8), 1.75, 0.66, 0.86, 0.9);
                break;
        }
    }

    private static void RoofVisor(Builder b, CarFit f, double chord, double ht, double power, double wFrac, double embed)
    {
        double roofEdge = HatchEdge(f);
        // Size the lip to the cabin, not the wider wheel arches. A vertical
        // ray just outside the roof can hit the door below the quarter glass.
        double w = Math.Min(f.Hw * wFrac, RoofOf(f).Half * (wFrac / .82));
        double xFront = Math.Min(f.X1 - 1.2, roofEdge + Math.Min(chord * 0.38, 2.4));
        double xRear = Math.Max(f.X0 - 2.0, xFront - chord);
        int ny = 11;
        double[] ts = [0.0, 0.14, 0.38, 0.68, 1.0];
        double crown = MeshTopOf(b, f, roofEdge, f.Yc);
        double RoofZ(double x, double y)
        {
            double station = Math.Clamp(x, roofEdge, xFront);
            double drop = Math.Max(1.3, .055 * f.H);
            return Clamp(MeshTopOf(b, f, station, y), crown - drop, crown + drop);
        }
        var rings = new List<V3[]>();
        for (int i = 0; i < ny; i++)
        {
            double s = -1 + 2.0 * i / (ny - 1), y = f.Yc + s * w;
            double edge = Smooth((Math.Abs(s) - 0.72) / 0.28);
            double xr = xRear + 1.8 * edge;
            double xf = xFront - 0.5 * edge;
            var ring = new List<V3>();
            foreach (double t in ts)
            {
                double x = xr + (xf - xr) * t;
                double rz = RoofZ(x, y);
                double lift = 0.12 + (ht * (1 - 0.70 * edge) - 0.12) * Math.Pow(1 - t, power);
                ring.Add(new V3(x, y, rz + lift));
            }
            foreach (double t in new[] { 1.0, 0.5, 0.0 })
            {
                double x = xr + (xf - xr) * t;
                ring.Add(new V3(x, y, RoofZ(x, y) - embed));
            }
            rings.Add([.. ring]);
        }
        b.With(b.Skin, () => b.Loft(rings), 110, b.Flags);
        // Dark trim lip along the trailing edge.
        var lip = new List<V3[]>();
        for (int i = 0; i < ny; i++)
        {
            double s = -1 + 2.0 * i / (ny - 1), y = f.Yc + s * w * 0.94;
            double edge = Smooth((Math.Abs(s) - 0.74) / 0.26);
            double xr = xRear + 1.6 * edge;
            double zTop = RoofZ(xr + 0.4, y) + ht * (1 - 0.70 * edge);
            lip.Add([new V3(xr - 0.15, y, zTop - 0.36), new V3(xr + 0.42, y, zTop - 0.44), new V3(xr + 0.42, y, zTop - 0.80), new V3(xr - 0.15, y, zTop - 0.70)]);
        }
        b.With(Carbon, () => b.Loft(lip), 70, 0);
    }

    private static void PickupSpoiler(Builder b, CarFit f, int style)
    {
        double wBed = Math.Min(f.Hw * 0.84, Math.Max(f.Tw - 0.5, f.Hw * 0.66));
        double xAnchor = f.X0 + Math.Max(2.2, Math.Min(0.035 * f.L, 7.0));
        switch (style)
        {
            case 1:
            {
                double chord = Clamp(0.019 * f.L, 3.0, 4.2);
                double ht = Clamp(0.022 * f.H, 1.3, 1.8);
                double wLip = Math.Min(wBed * 0.74, f.Tw + 2.0);
                double lipX = Seat(b, new V3(f.X0 + 1.2, f.Yc, f.Tt)).X;
                double lipZ = MeshTopOf(b, f, lipX, f.Yc);
                SpanWedge(b, f, wLip, lipX, chord, t => 0.35 + (ht - 0.35) * Math.Pow(1 - t, 0.9), b.Skin, 110, 11, 0.35, 0.7, baseZ: lipZ);
                // Slim dark trailing edge along the cap.
                SpanWedge(b, f, wLip * 0.96, lipX + .05, Math.Min(1.2, chord * 0.30), t => 0.3 + 0.55 * Math.Pow(1 - t, 0.9),
                    Carbon, 70, 11, 0.32, 0.3, 0.9, lipZ + ht - 0.08);
                break;
            }
            case 2:
            {
                double chord = Clamp(0.042 * f.L, 7.2, 9.6);
                double ht = Clamp(0.065 * f.H, 4.4, 6.0);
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
        double chord = low ? Clamp(0.042 * f.L, 6.4, 8.8) : swan ? Clamp(0.062 * f.L, 10.5, 13.2) : Clamp(0.050 * f.L, 7.8, 10.5);
        double thick = low ? 1.6 : swan ? 2.15 : 2.0;
        double tanA = low ? 0.065 : swan ? 0.17 : 0.125;
        double zPylL = MeshTopOf(b, f, xFoot, f.Yc - off), zPylR = MeshTopOf(b, f, xFoot, f.Yc + off);
        double footMax = Math.Max(zPylL, zPylR);
        double baseZ = Math.Max(footMax, Math.Max(f.Rz + 0.7, MeshTopOf(b, f, xFoot, f.Yc) + 0.8));
        double maxTop = f.H - (low ? 2.8 : 0.9);
        double maxBottom = maxTop - chord * tanA - thick * 0.82;
        double gap = low ? Clamp(0.030 * f.H, 1.7, 2.8) : swan ? Clamp(0.16 * f.H, 9.2, 13.5) : Clamp(0.12 * f.H, 7.4, 10.0);
        gap = Math.Max(low ? 1.5 : swan ? 6.5 : 5.8, Math.Min(gap, maxBottom - baseZ));
        double bladeBottom = baseZ + gap;
        double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
        double xBlade = xFoot - chord * (low || swan ? 0.08 : 0.10);
        double bladeTop = zC + chord * tanA * 0.5 + thick * 0.45;
        foreach (int s in new[] { -1, 1 })
        {
            double yP = f.Yc + s * off;
            double zP = MeshTopOf(b, f, xFoot, yP);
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
                Pylon(b, xFoot, xBlade - 0.8, yP, zP - 1.0, bladeBottom + 0.20, 4.6, 3.6, 2.4, Dark, 45);
                Pylon(b, xFoot + 0.15, xFoot + 0.15, yP, zP - 0.55, zP + 0.22, 4.6, 4.0, 2.6, Dark, 45);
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
        double roofEdge = roofAnchor ? HatchEdge(f) : 0;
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
                double zE = MeshTopOf(b, f, xFrontP, y) + .72;
                double xr = xRearP + 1.0 * edge, sc = 1 - 0.65 * edge;
                rings.Add([
                    new V3(xr, y, zE - 0.9), new V3(xr, y, zE + 1.15 * sc), new V3(xr + chordP * 0.4, y, zE + 0.9 * sc),
                    new V3(xFrontP, y, zE + 0.55 * sc), new V3(xFrontP, y, zE - 0.9)]);
            }
            b.With(b.Skin, () => b.Loft(rings), 110, b.Flags);
        }
        else
        {
            SpanWedge(b, f, wPanel, xRearP, chordP, t => 0.45 + 0.75 * Math.Pow(1 - t, 0.85), b.Skin, 110, 11, 0.45, 1.0);
        }
        double half = roofAnchor ? Math.Min(f.Hw * 0.80, Math.Max(wPanel + 1.0, f.Hw * 0.74)) : Math.Min(f.Hw * 0.88, Math.Max(wPanel + 1.6, f.Hw * 0.82));
        if (half > f.Hw + 0.6) half = f.Hw + 0.6;
        double chord = Clamp(0.040 * f.L, 4.8, 6.8);
        double thick = 1.15;
        double tanA = 0.04;
        double xFoot = roofAnchor ? Math.Min(roofEdge - 1.4, xFrontP - 1.0) : xFrontP - chordP * 0.55;
        double off = half * 0.37;
        double zFootL = MeshTopOf(b, f, xFoot, f.Yc - off), zFootR = MeshTopOf(b, f, xFoot, f.Yc + off);
        double footMax = Math.Max(zFootL, zFootR);
        double baseRef = roofAnchor ? footMax + 0.35 : footMax + 0.45;
        if (!roofAnchor) baseRef = Math.Max(baseRef, MeshTopOf(b, f, xFoot, f.Yc) + 0.35);
        double maxTop = f.H + (roofAnchor ? 2.0 : 0.8);
        double maxBottom = maxTop - chord * tanA - thick * 0.82;
        double gap = Clamp(0.014 * f.H, 0.85, 1.3);
        gap = Math.Max(0.8, Math.Min(gap, maxBottom - baseRef));
        double bladeBottom = baseRef + gap;
        double zC = bladeBottom + chord * tanA * 0.5 + thick * 0.36;
        double xBlade = xFoot - chord * 0.38;
        // Low inboard actuators plus a central mechanism pod.
        foreach (int s in new[] { -1, 1 })
        {
            double yP = f.Yc + s * off;
            double zP = MeshTopOf(b, f, xFoot, yP);
            Pylon(b, xFoot, xBlade + 0.4, yP, zP - 0.9, bladeBottom + 0.20, 4.0, 3.0, 2.0, Dark, 50);
        }
        double zCtr = MeshTopOf(b, f, xFoot, f.Yc);
        b.With(Dark, () => b.Box(xFoot - 1.3, xFoot + 1.6, f.Yc - 1.25, f.Yc + 1.25, zCtr - 0.75, Math.Min(bladeBottom, zCtr + 1.45)), 55, 0);
        b.With(CarbonHi, () => b.Box(xFoot - 0.8, xFoot + 1.0, f.Yc - 0.7, f.Yc + 0.7, Math.Min(bladeBottom, zCtr + 1.45), Math.Min(bladeBottom + 0.18, zCtr + 1.75)), 85, 0);
        WingAssembly(b, f.Yc, xBlade, zC, half, chord, thick, tanA, b.Skin, Dark, 0.95, 1.35, false, true, 0.45, 0.30, 0.96, 0.20);
    }

    private static void Pylon(Builder b, double xBase, double xTop, double y, double zBase, double zTop, double baseLen, double topLen, double width, int rgb, int gloss)
    {
        double dh = width * 0.5;
        if (zTop - zBase > 1.5)
            Bracket(b, new V3(xBase, y, zBase + .8), dh * .7);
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
            double xs = xBlade - sweep * Math.Pow(Math.Abs(s), 1.7) + arc * (1 - s * s);
            double zs = zC + tipRise * s * s;
            rings.Add(Airfoil(y, xs, zs, cs, thick, tanA));
            double ht = Math.Max(0.8, thick * 0.5);
            te.Add(new V3(xs - cs * 0.5, y, zs + cs * tanA * 0.5 + ht * 0.2));
        }
        b.With(bladeRgb, () => b.Loft(rings, true, true), 100, bladeRgb == b.Skin ? b.Flags : 0);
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
            b.With(endRgb, () => b.Slab(top, new V3(0, s * 1.1, 0), new V3(0, s, 0)), 90, endRgb == b.Skin ? b.Flags : 0);
            if (accent)
            {
                var stripe = new[]
                {
                    new V3(xP - chord * 0.44, yE + s * 1.2, zC + endAbove - 0.95),
                    new V3(xP + chord * 0.34, yE + s * 1.2, zC + endAbove - 0.95),
                    new V3(xP + chord * 0.43, yE + s * 1.2, zC + endAbove - 1.55),
                    new V3(xP - chord * 0.42, yE + s * 1.2, zC + endAbove - 1.55),
                };
                b.With(b.Skin, () => b.Slab(stripe, new V3(0, s * 0.18, 0), new V3(0, s, 0), false), 105, b.Flags);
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
