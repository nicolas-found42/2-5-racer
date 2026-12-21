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
        // Taper the outer corners of the frame and its inserts together.
        // The standard bumper patch is thicker than the gaps between fins.
        void Trim(double left, double right, double low, double high, double proud, int rgb, int gloss, int stations)
        {
            double Edge(double y) => Smooth((Math.Abs(y - c) / half - .64) / .42);
            double Contour(double y, double z) => z + Edge(y) * (.17 + .31 * (mid - z));
            FrontPatch(b, f, left, right, y => Contour(y, low), y => Contour(y, high),
                proud * .84, .6, rgb, gloss, 0, Math.Max(stations, right - left > half ? 13 : 3), minHeight: .1);
        }
        void Backing() => Trim(c - half, c + half, zLo + .1, zHi - .1, .12, Mouth, 35, 7);
        void Frame(int rgb, int gloss, double bar, double proud)
        {
            double pr = proud * 0.78;
            Trim(c - half - bar, c + half + bar, zHi - bar * 0.55, zHi + bar * 0.45, pr, rgb, gloss, 7);
            Trim(c - half - bar, c + half + bar, zLo - bar * 0.55, zLo + bar * 0.45, pr, rgb, gloss, 7);
            Trim(c - half - bar, c - half + bar * 0.55, zLo + bar * 0.45, zHi - bar * 0.55, pr, rgb, gloss, 4);
            Trim(c + half - bar * 0.55, c + half + bar, zLo + bar * 0.45, zHi - bar * 0.55, pr, rgb, gloss, 4);
        }
        void Slat(double xLo, double xHi, double z0, double z1, int rgb, int gloss, double proud, int stations)
        {
            if (xHi - xLo < 0.5 || z1 - z0 < .12) return;
            Trim(xLo, xHi, z0, z1, proud * 0.82, rgb, gloss, stations);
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
                    Slat(c - half + 0.45, c + half - 0.45, zc - .105, zc + .105, i % 2 == 0 ? 0x505861 : 0x646c78, 50, 0.60, 8);
                }
                Slat(c - 0.34, c + 0.34, zLo + 0.4, zHi - 0.3, Carbon, 80, 0.66, 4);
                break;
            }
            case 2: // Honeycomb grille: deep dark opening with staggered lattice bars.
            {
                Backing();
                Frame(Dark, 45, 0.48, 0.54);
                int rows = 4;
                for (int r = 0; r < rows; r++)
                {
                    double zc = zLo + zh * (0.16 + 0.225 * r);
                    Slat(c - half + 0.38, c + half - 0.38, zc - .09, zc + .09, Carbon, 65, 0.54, 7);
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
                Trim(c - 0.44, c + 0.44, mid - 0.44, mid + 0.44, 0.64, 0x6d7682, 60, 3);
                break;
            }
            case 3: // Satin bar grille: dark surround, four slim bars and a central badge.
            {
                Backing();
                Frame(0x4b5460, 65, 0.42, 0.58);
                for (int i = 0; i < 4; i++)
                {
                    double zc = zLo + zh * (0.18 + 0.21 * i);
                    Slat(c - half + 0.36, c + half - 0.36, zc - .115, zc + .115, 0x9da6ae, 65, 0.62, 8);
                }
                Slat(c - 0.34, c + 0.34, zLo + 0.4, zHi - 0.3, 0x6b7480, 65, 0.68, 4);
                Trim(c - 0.75, c + 0.75, mid - 0.62, mid + 0.62, 0.70, Dark, 60, 4);
                Trim(c - 0.36, c + 0.36, mid - 0.30, mid + 0.30, 0.78, AnodisedRed, 100, 3);
                break;
            }
            case 4: // Intercooler: silver core with horizontal fins and cast end tanks below a slim upper slat bar.
            {
                Backing();
                Frame(0x404852, 55, 0.42, 0.54);
                double coreHalf = half * 0.78;
                double coreLo = zLo + 0.40, coreHi = zHi - zh * 0.22;
                Slat(c - half + 0.45, c + half - 0.45, zHi - zh * 0.18, zHi - zh * 0.18 + 0.48, CarbonHi, 75, 0.58, 7);
                Trim(c - coreHalf, c + coreHalf, coreLo, coreHi, 0.48, 0x69727e, 55, 6);
                foreach (var (ya, yb) in new[] { (c - half + 0.4, c - coreHalf), (c + coreHalf, c + half - 0.4) })
                    Trim(ya, yb, coreLo, coreHi, 0.54, Dark, 55, 3);
                for (int i = 0; i < 5; i++)
                {
                    double zc = coreLo + (coreHi - coreLo) * (0.14 + 0.18 * i);
                    Slat(c - coreHalf + 0.28, c + coreHalf - 0.28, zc - .065, zc + .065, Dark, 65, 0.60, 6);
                }
                break;
            }
            default: // Race intercooler: tall core, eight fins, end tanks and twin polished charge pipes.
            {
                Backing();
                Frame(CarbonHi, 95, 0.46, 0.58);
                double coreHalf = half * 0.75;
                double coreLo = zLo + 0.32, coreHi = zHi - 0.28;
                Trim(c - coreHalf, c + coreHalf, coreLo, coreHi, 0.50, 0x68717d, 60, 8);
                foreach (var (ya, yb) in new[] { (c - half + 0.3, c - coreHalf), (c + coreHalf, c + half - 0.3) })
                    Trim(ya, yb, coreLo - 0.10, coreHi + 0.10, 0.56, Dark, 55, 4);
                for (int i = 0; i < 8; i++)
                {
                    double zc = coreLo + (coreHi - coreLo) * (0.08 + 0.12 * i);
                    Slat(c - coreHalf + 0.26, c + coreHalf - 0.26, zc - .065, zc + .065, Dark, 75, 0.60, 8);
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
                Trim(c - 1.1, c + 1.1, zLo + 0.48, zLo + 0.94, 0.74, PlateGold, 110, 4);
                break;
            }
        }
    }
}
