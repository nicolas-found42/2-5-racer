using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    // Grille -----------------------------------------------------------------------------------------------------------

    private static void DetailGrille(Builder b, CarFit f, int style)
    {
        double c = f.Yc;
        double band = Math.Max(4, f.Hz - f.Nz);
        // Leave the lower bumper and its centre plate clear. Stop below the
        // hood break on a sloping nose, even if the hood station sits far aft.
        double rise = Math.Min(.57 * band, 16);
        while (rise > 4 && f.X1 - f.NoseX(c, f.Nz + rise) > f.L * .045) rise -= .5;
        double zHi = Math.Min(f.H - 1, f.Nz + rise);
        double zh = Clamp(.20 * rise, 2.6, 3.2);
        double zLo = Math.Max(2.2, zHi - zh);
        double half = Clamp(f.Hw * .26, 3, 9.4);
        double mid = (zLo + zHi) * .5;

        foreach (int side in new[] { -1, 1 })
        {
            double y = c + side * half * .72;
            Bracket(b, new V3(FrontSurf(f, y, mid) - .5, y, mid), .68);
        }
        void Backing() => FrontPatch(b, f, c - half, c + half, _ => zLo + 0.35, _ => zHi - 0.28, 0.24, 0.65, Mouth, 35, 0, 7);
        void Frame(int rgb, int gloss, double bar, double proud)
        {
            double pr = proud * 0.78;
            FrontPatch(b, f, c - half - bar, c + half + bar, _ => zHi - bar * 0.55, _ => zHi + bar * 0.45, pr, 0.75, rgb, gloss, 0, 7);
            FrontPatch(b, f, c - half - bar, c + half + bar, _ => zLo - bar * 0.55, _ => zLo + bar * 0.45, pr, 0.75, rgb, gloss, 0, 7);
            FrontPatch(b, f, c - half - bar, c - half + bar * 0.55, _ => zLo + bar * 0.45, _ => zHi - bar * 0.55, pr, 0.7, rgb, gloss, 0, 4);
            FrontPatch(b, f, c + half - bar * 0.55, c + half + bar, _ => zLo + bar * 0.45, _ => zHi - bar * 0.55, pr, 0.7, rgb, gloss, 0, 4);
        }
        void Slat(double xLo, double xHi, double z0, double z1, int rgb, int gloss, double proud, int stations)
        {
            if (xHi - xLo < 0.5 || z1 - z0 < 0.25) return;
            FrontPatch(b, f, xLo, xHi, _ => z0, _ => z1, proud * 0.82, 0.45, rgb, gloss, 0, stations);
        }

        switch (style)
        {
            case 1: // Slatted grille: dark recess, graphite surround and four satin horizontal slats.
            {
                Backing();
                Frame(Dark, 75, 0.42, 0.48);
                for (int i = 0; i < 4; i++)
                {
                    double zc = zLo + zh * (0.22 + 0.19 * i);
                    Slat(c - half + 0.45, c + half - 0.45, zc - 0.15, zc + 0.15, i % 2 == 0 ? 0x282d34 : 0x363b44, 50, 0.60, 8);
                }
                Slat(c - 0.34, c + 0.34, zLo + 0.4, zHi - 0.3, Carbon, 80, 0.66, 4);
                break;
            }
            case 2: // Honeycomb grille: deep dark opening with a staggered mesh of staggered bars.
            {
                Backing();
                Frame(Dark, 45, 0.48, 0.54);
                int rows = 4;
                for (int r = 0; r < rows; r++)
                {
                    double zc = zLo + zh * (0.16 + 0.225 * r);
                    Slat(c - half + 0.38, c + half - 0.38, zc - 0.18, zc + 0.18, Carbon, 65, 0.54, 7);
                }
                for (int r = 0; r <= rows; r++)
                {
                    int cols = r % 2 == 0 ? 4 : 3;
                    for (int k = 0; k < cols; k++)
                    {
                        double yc = c - half + 1.05 + (2 * half - 2.1) * (cols == 1 ? 0.5 : k / (double)(cols - 1));
                        double z0 = zLo + 0.50 + zh * (r / (double)(rows + 1));
                        double z1 = z0 + zh / (rows + 1) - 0.30;
                        Slat(yc - 0.26, yc + 0.26, z0, z1, 0x3f4752, 50, 0.58, 3);
                    }
                }
                FrontPatch(b, f, c - 0.44, c + 0.44, _ => mid - 0.44, _ => mid + 0.44, 0.64, 0.42, 0x6d7682, 60, 0, 3);
                break;
            }
            case 3: // Satin bar grille: dark surround, four slim bars and a central badge.
            {
                Backing();
                Frame(0x4b5460, 65, 0.42, 0.58);
                for (int i = 0; i < 4; i++)
                {
                    double zc = zLo + zh * (0.18 + 0.21 * i);
                    Slat(c - half + 0.36, c + half - 0.36, zc - 0.20, zc + 0.20, 0x6b7480, 65, 0.62, 8);
                }
                Slat(c - 0.34, c + 0.34, zLo + 0.4, zHi - 0.3, 0x6b7480, 65, 0.68, 4);
                FrontPatch(b, f, c - 0.75, c + 0.75, _ => mid - 0.62, _ => mid + 0.62, 0.70, 0.45, Dark, 60, 0, 4);
                FrontPatch(b, f, c - 0.36, c + 0.36, _ => mid - 0.30, _ => mid + 0.30, 0.78, 0.36, AnodisedRed, 100, 0, 3);
                break;
            }
            case 4: // Intercooler: silver core with horizontal fins and cast end tanks below a slim upper slat bar.
            {
                Backing();
                Frame(0x404852, 55, 0.42, 0.54);
                double coreHalf = half * 0.78;
                double coreLo = zLo + 0.40, coreHi = zHi - zh * 0.22;
                Slat(c - half + 0.45, c + half - 0.45, zHi - zh * 0.18, zHi - zh * 0.18 + 0.48, CarbonHi, 75, 0.58, 7);
                FrontPatch(b, f, c - coreHalf, c + coreHalf, _ => coreLo, _ => coreHi, 0.48, 0.58, 0x69727e, 55, 0, 6);
                foreach (var (ya, yb) in new[] { (c - half + 0.4, c - coreHalf), (c + coreHalf, c + half - 0.4) })
                    FrontPatch(b, f, ya, yb, _ => coreLo, _ => coreHi, 0.54, 0.60, Dark, 55, 0, 3);
                for (int i = 0; i < 5; i++)
                {
                    double zc = coreLo + (coreHi - coreLo) * (0.14 + 0.18 * i);
                    Slat(c - coreHalf + 0.28, c + coreHalf - 0.28, zc - 0.13, zc + 0.13, Dark, 65, 0.60, 6);
                }
                break;
            }
            default: // Race intercooler: tall core, eight fins, end tanks and twin polished charge pipes.
            {
                Backing();
                Frame(CarbonHi, 95, 0.46, 0.58);
                double coreHalf = half * 0.75;
                double coreLo = zLo + 0.32, coreHi = zHi - 0.28;
                FrontPatch(b, f, c - coreHalf, c + coreHalf, _ => coreLo, _ => coreHi, 0.50, 0.60, 0x68717d, 60, 0, 8);
                foreach (var (ya, yb) in new[] { (c - half + 0.3, c - coreHalf), (c + coreHalf, c + half - 0.3) })
                    FrontPatch(b, f, ya, yb, _ => coreLo - 0.10, _ => coreHi + 0.10, 0.56, 0.62, Dark, 55, 0, 4);
                for (int i = 0; i < 8; i++)
                {
                    double zc = coreLo + (coreHi - coreLo) * (0.08 + 0.12 * i);
                    Slat(c - coreHalf + 0.26, c + coreHalf - 0.26, zc - 0.13, zc + 0.13, Dark, 75, 0.60, 8);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    double yPipe = c + s * (coreHalf + 0.95);
                    var path = new List<V3>();
                    for (int i = 0; i < 4; i++)
                    {
                        double zc = zHi - 0.40 - (zHi - zLo - 0.9) * i / 3.0;
                        double yc = yPipe - s * (0.20 * i);
                        path.Add(new V3(FrontSurf(f, yc, zc) + 0.95, yc, zc));
                    }
                    b.With(0x8a94a0, () => b.Tube(path, 0.30, 6), 90, 0);
                    b.With(AnodisedRed, () => b.Tube([path[0] with { Z = path[0].Z + 0.04 }, path[0] with { Z = path[0].Z + 0.34 }], 0.38, 6), 100, 0);
                }
                FrontPatch(b, f, c - 1.1, c + 1.1, _ => zLo + 0.48, _ => zLo + 0.94, 0.74, 0.6, PlateGold, 110, 0, 4);
                break;
            }
        }
    }
}
