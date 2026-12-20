using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    // Grille -----------------------------------------------------------------------------------------------------------

    private static void DetailGrille(Builder b, CarFit f, int style)
    {
        double c = f.Yc;
        double zLo = Math.Max(2.4, f.Nz + 0.7);
        double band = Math.Max(4, f.Hz - f.Nz);
        double h = Math.Max(3.8, Math.Min(9.0, 0.26 * band + 1.0));
        double zHi = Math.Min(f.Hz - 1.2, zLo + h);
        if (zHi < zLo + 2.2)
        {
            zLo = Math.Max(2.2, f.Nz - 0.5);
            zHi = Math.Min(Math.Max(zLo + 2.8, f.H - 1.0), zLo + 3.6);
        }
        double half = Math.Min(f.Hw * 0.44, Math.Max(4.4, f.Hw * 0.34));
        double mid = (zLo + zHi) * 0.5, zh = zHi - zLo;
        double topW = zHi + 0.25, botW = zLo - 0.25;

        void Backing() => FrontPatch(b, f, c - half, c + half, _ => zLo + 0.4, _ => zHi - 0.3, 0.55, 1.15, Mouth, 35, 0, 7);
        void Frame(int rgb, int gloss, double bar, double proud)
        {
            FrontPatch(b, f, c - half - bar, c + half + bar, _ => zHi - bar * 0.55, _ => zHi + bar * 0.45, proud, 1.4, rgb, gloss, 0, 7);
            FrontPatch(b, f, c - half - bar, c + half + bar, _ => zLo - bar * 0.55, _ => zLo + bar * 0.45, proud, 1.4, rgb, gloss, 0, 7);
            FrontPatch(b, f, c - half - bar, c - half + bar * 0.55, _ => zLo + bar * 0.45, _ => zHi - bar * 0.55, proud, 1.3, rgb, gloss, 0, 4);
            FrontPatch(b, f, c + half - bar * 0.55, c + half + bar, _ => zLo + bar * 0.45, _ => zHi - bar * 0.55, proud, 1.3, rgb, gloss, 0, 4);
        }
        void Slat(double xLo, double xHi, double z0, double z1, int rgb, int gloss, double proud, int stations)
        {
            if (xHi - xLo < 0.5 || z1 - z0 < 0.25) return;
            FrontPatch(b, f, xLo, xHi, _ => z0, _ => z1, proud, 0.95, rgb, gloss, 0, stations);
        }

        switch (style)
        {
            case 1: // Slatted grille: dark recess, bright surround and four satin horizontal slats.
            {
                Backing();
                Frame(Steel, 85, 0.55, 1.3);
                for (int i = 0; i < 4; i++)
                {
                    double zc = zLo + zh * (0.22 + 0.19 * i);
                    Slat(c - half + 0.55, c + half - 0.55, zc - 0.38, zc + 0.38, i % 2 == 0 ? CarbonHi : Dark, 75, 1.32, 8);
                }
                Slat(c - 0.45, c + 0.45, zLo + 0.45, zHi - 0.35, Carbon, 80, 1.55, 4);
                break;
            }
            case 2: // Honeycomb grille: deep dark opening with a staggered mesh of staggered bars.
            {
                Backing();
                Frame(Dark, 45, 0.62, 1.25);
                int rows = 4;
                for (int r = 0; r < rows; r++)
                {
                    double zc = zLo + zh * (0.16 + 0.225 * r);
                    Slat(c - half + 0.45, c + half - 0.45, zc - 0.23, zc + 0.23, Carbon, 65, 1.22, 7);
                }
                for (int r = 0; r <= rows; r++)
                {
                    int cols = r % 2 == 0 ? 5 : 4;
                    for (int k = 0; k < cols; k++)
                    {
                        double yc = c - half + 1.35 + (2 * half - 2.7) * (cols == 1 ? 0.5 : k / (double)(cols - 1));
                        double z0 = zLo + 0.62 + zh * (r / (double)(rows + 1));
                        double z1 = z0 + zh / (rows + 1) - 0.35;
                        Slat(yc - 0.34, yc + 0.34, z0, z1, Steel, 70, 1.38, 3);
                    }
                }
                FrontPatch(b, f, c - 0.7, c + 0.7, _ => mid - 0.7, _ => mid + 0.7, 1.72, 0.95, PlateGold, 105, 0, 3);
                break;
            }
            case 3: // Chrome bar grille: polished surround, five thick chrome bars and a central spine.
            {
                Backing();
                Frame(Chrome, 125, 0.5, 1.42);
                for (int i = 0; i < 5; i++)
                {
                    double zc = zLo + zh * (0.15 + 0.175 * i);
                    Slat(c - half + 0.42, c + half - 0.42, zc - 0.28, zc + 0.28, Chrome, 130, 1.46, 9);
                }
                Slat(c - 0.42, c + 0.42, zLo + 0.45, zHi - 0.35, Chrome, 130, 1.7, 5);
                FrontPatch(b, f, c - 1.05, c + 1.05, _ => mid - 0.85, _ => mid + 0.85, 1.82, 1.0, Dark, 60, 0, 4);
                FrontPatch(b, f, c - 0.52, c + 0.52, _ => mid - 0.42, _ => mid + 0.42, 2.02, 0.8, AnodisedRed, 105, 0, 3);
                break;
            }
            case 4: // Intercooler: silver core with horizontal fins and cast end tanks below a slim upper slat bar.
            {
                Backing();
                Frame(Steel, 85, 0.52, 1.3);
                double coreHalf = half * 0.80;
                double coreLo = zLo + 0.5, coreHi = zHi - zh * 0.23;
                Slat(c - half + 0.55, c + half - 0.55, zHi - zh * 0.17, zHi - zh * 0.17 + 0.6, CarbonHi, 80, 1.38, 7);
                FrontPatch(b, f, c - coreHalf, c + coreHalf, _ => coreLo, _ => coreHi, 1.18, 1.25, AlloyBright, 95, 0, 6);
                foreach (var (ya, yb) in new[] { (c - half + 0.48, c - coreHalf), (c + coreHalf, c + half - 0.48) })
                    FrontPatch(b, f, ya, yb, _ => coreLo, _ => coreHi, 1.32, 1.3, Dark, 55, 0, 3);
                for (int i = 0; i < 6; i++)
                {
                    double zc = coreLo + (coreHi - coreLo) * (0.12 + 0.155 * i);
                    Slat(c - coreHalf + 0.35, c + coreHalf - 0.35, zc - 0.16, zc + 0.16, Dark, 65, 1.52, 6);
                }
                break;
            }
            default: // Race intercooler: tall core, eight fins, end tanks and twin polished charge pipes.
            {
                Backing();
                Frame(CarbonHi, 95, 0.58, 1.38);
                double coreHalf = half * 0.76;
                double coreLo = zLo + 0.4, coreHi = zHi - 0.35;
                FrontPatch(b, f, c - coreHalf, c + coreHalf, _ => coreLo, _ => coreHi, 1.26, 1.3, Chrome, 105, 0, 8);
                foreach (var (ya, yb) in new[] { (c - half + 0.35, c - coreHalf), (c + coreHalf, c + half - 0.35) })
                    FrontPatch(b, f, ya, yb, _ => coreLo - 0.15, _ => coreHi + 0.15, 1.42, 1.35, Dark, 55, 0, 4);
                for (int i = 0; i < 8; i++)
                {
                    double zc = coreLo + (coreHi - coreLo) * (0.08 + 0.12 * i);
                    Slat(c - coreHalf + 0.3, c + coreHalf - 0.3, zc - 0.16, zc + 0.16, Dark, 75, 1.65, 8);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    double yPipe = c + s * (coreHalf + 1.15);
                    var path = new List<V3>();
                    for (int i = 0; i < 4; i++)
                    {
                        double zc = zHi - 0.45 - (zHi - zLo - 1.0) * i / 3.0;
                        double yc = yPipe - s * (0.25 * i);
                        path.Add(new V3(FrontSurf(f, yc, zc) + 2.35, yc, zc));
                    }
                    b.With(Chrome, () => b.Tube(path, 0.5, 6), 125, 0);
                    b.With(AnodisedRed, () => b.Tube([path[0] with { Z = path[0].Z + 0.05 }, path[0] with { Z = path[0].Z + 0.55 }], 0.72, 6), 105, 0);
                }
                FrontPatch(b, f, c - 1.35, c + 1.35, _ => zLo + 0.52, _ => zLo + 1.1, 1.8, 0.95, PlateGold, 110, 0, 4);
                break;
            }
        }
    }

    // Headlight covers ------------------------------------------------------------------------------------------------

    private static void DetailHeadlightCovers(Builder b, CarFit f, int style)
    {
        double c = f.Yc;
        double safeTop = f.Nz + 21.2;
        double zLo = Math.Max(f.Nz + 2.0, f.Nz + 0.46 * Math.Max(1, f.Hz - f.Nz));
        double zHi = Math.Min(f.Hz - 1.4, zLo + Math.Max(2.2, 0.17 * (f.Hz - f.Nz)));
        if (zHi > safeTop) zHi = safeTop;
        if (zHi < zLo + 1.6) zLo = Math.Max(f.Nz + 1.0, zHi - 2.8);
        if (zHi < zLo + 1.2) { zLo = Math.Max(2.2, f.Nz + 0.4); zHi = Math.Min(safeTop, zLo + 2.6); }
        double mid = (zLo + zHi) * 0.5, zh = zHi - zLo;
        double yIn = f.Hw * 0.40, yOut = f.Hw * 0.88;
        for (int s = -1; s <= 1; s += 2)
        {
            double ya = c + s * yIn, yb = c + s * yOut;
            var (y0, y1) = Sorted(ya, yb);
            void Lens(double lo, double hi, int rgb, int gloss, double proud, double thick, int stations) =>
                FrontPatch(b, f, y0, y1, _ => lo, _ => hi, proud, thick, rgb, gloss, 0, stations);
            void Trim(double lo, double hi, int rgb, int gloss, double proud, int stations) =>
                FrontPatch(b, f, y0 + 0.25, y1 - 0.25, _ => lo, _ => hi, proud, 0.9, rgb, gloss, 0, stations);

            switch (style)
            {
                case 1: // Clear covers: pale lenses with a chrome horizontal split.
                {
                    Lens(zLo, zHi, LensIce, 125, 1.35, 0.9, 6);
                    Trim(mid - 0.15, mid + 0.15, Chrome, 120, 1.58, 4);
                    FrontPatch(b, f, y0 + (y1 - y0) * 0.12, y0 + (y1 - y0) * 0.3, _ => zHi - 0.42, _ => zHi - 0.1, 1.52, 0.8, White, 95, 0, 3);
                    break;
                }
                case 2: // Yellow covers: amber lenses with an outer marker extension.
                {
                    Lens(zLo + 0.2, zHi - 0.1, LensYellow, 120, 1.42, 0.95, 5);
                    Trim(zLo + 0.55, zLo + 0.82, PlateInk, 40, 1.64, 3);
                    double yo0 = c + s * (f.Hw * 0.78), yo1 = c + s * (f.Hw * 0.90);
                    var (oa, ob) = Sorted(yo0, yo1);
                    FrontPatch(b, f, oa, ob, _ => zLo + 0.1, _ => zLo + 1.35, 1.62, 0.95, AnodisedRed, 105, 0, 4);
                    break;
                }
                case 3: // Smoked covers: dark lenses with a dark eyebrow.
                {
                    Lens(zLo, zHi, LensSmoke, 120, 1.55, 1.0, 7);
                    Trim(zHi - 0.48, zHi + 0.08, Deeper, 60, 1.7, 5);
                    break;
                }
                case 4: // Blackout covers: near-opaque black lens with three crisp louver slats.
                {
                    Lens(zLo, zHi, LensBlack, 105, 1.52, 1.08, 4);
                    for (int k = 0; k < 3; k++)
                    {
                        double zc = zLo + zh * (0.26 + 0.25 * k);
                        Trim(zc - 0.19, zc + 0.19, Dark, 55, 1.74, 5);
                    }
                    break;
                }
                default: // Carbon eyelids: carbon brow covering the upper lens with a body-colour outer tab.
                {
                    double browLo = zLo + zh * 0.42;
                    Lens(browLo, zHi + 0.35, Carbon, 90, 1.68, 1.1, 8);
                    Trim(browLo + 0.28, browLo + 0.52, CarbonHi, 100, 1.88, 6);
                    double yo0 = c + s * (f.Hw * 0.74), yo1 = c + s * (f.Hw * 0.88);
                    var (oa, ob) = Sorted(yo0, yo1);
                    FrontPatch(b, f, oa, ob, _ => browLo + 0.25, _ => zHi - 0.1, 1.56, 1.0, b.Skin, 105, 0, 4);
                    break;
                }
            }
        }
    }
}
