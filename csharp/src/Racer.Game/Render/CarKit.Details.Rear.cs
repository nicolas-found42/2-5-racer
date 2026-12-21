using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private static void DetailTailcovers(Builder b, CarFit f, int style)
    {
        double c = f.Yc;
        double safeTop = f.Tz + 21.0;
        double spanR = Math.Max(1, f.Tt - f.Tz);
        double zLo = Math.Max(f.Tz + 2.0, f.Tz + 0.44 * spanR);
        double zHi = Math.Min(f.Tt + 1.0, f.Tz + 0.80 * spanR);
        if (zHi > safeTop) zHi = safeTop;
        if (zHi < zLo + 1.6) zLo = Math.Max(f.Tz + 1.0, zHi - 2.8);
        if (zHi < zLo + 1.2) { zLo = Math.Max(2.2, f.Tz + 0.5 * spanR); zHi = Math.Min(safeTop, zLo + Math.Max(2.2, 0.22 * spanR)); }
        double mid = (zLo + zHi) * 0.5, zh = zHi - zLo;
        double yIn = f.Hw * 0.46, yOut = Math.Min(f.Hw * 0.86, Math.Max(f.Tw + 1.2, f.Hw * 0.72));
        if (yOut < yIn + 1.4) yOut = Math.Min(f.Hw * 0.92, yIn + 1.4);
        for (int s = -1; s <= 1; s += 2)
        {
            double ya = c + s * yIn, yb = c + s * yOut;
            var (y0, y1) = Sorted(ya, yb);
            void Lens(double lo, double hi, int rgb, int gloss, double proud, double thick, int stations) =>
                RearPatch(b, f, y0, y1, _ => lo, _ => hi, proud, thick, rgb, gloss, 0, stations);
            void Trim(double lo, double hi, int rgb, int gloss, double proud, int stations) =>
                RearPatch(b, f, y0 + 0.22, y1 - 0.22, _ => lo, _ => hi, proud, 0.45, rgb, gloss, 0, stations);

            switch (style)
            {
                case 1: // Clear covers: pale lenses with chrome divider strips.
                {
                    Lens(zLo, zHi, 0xa86a6a, 95, 0.20, 0.32, 8);
                    Trim(mid - 0.10, mid + 0.10, Chrome, 110, 0.26, 4);
                    RearPatch(b, f, y0 + 0.15, y1 - 0.15, _ => zLo + 0.35, _ => zLo + 0.58, 0.28, 0.26, Deeper, 50, 0, 4);
                    break;
                }
                case 2: // Smoked covers: dark lenses with a carbon outer trim bar.
                {
                    Lens(zLo, zHi, LensSmoke, 105, 0.23, 0.34, 8);
                    Trim(zHi - 0.34, zHi + 0.04, CarbonHi, 90, 0.29, 3);
                    break;
                }
                case 3: // Red covers: deep red lenses with three bright LED bars.
                {
                    Lens(zLo, zHi, LensRed, 108, 0.23, 0.34, 8);
                    for (int k = 0; k < 3; k++)
                    {
                        double zc = zLo + zh * (0.24 + 0.25 * k);
                        Trim(zc - 0.10, zc + 0.10, LensRedHot, 110, 0.29, 5);
                    }
                    break;
                }
                case 4: // Blackout covers: dark lenses with two horizontal louver ribs.
                {
                    Lens(zLo, zHi, LensBlack, 95, 0.24, 0.35, 6);
                    for (int k = 0; k < 2; k++)
                    {
                        double zc = zLo + zh * (0.34 + 0.32 * k);
                        Trim(zc - 0.15, zc + 0.15, Dark, 50, 0.31, 4);
                    }
                    break;
                }
                default: // Carbon eyelids: upper carbon brow with a body-colour end tab.
                {
                    double browLo = zLo + zh * 0.46;
                    Lens(browLo, zHi + 0.12, Carbon, 85, 0.27, 0.36, 8);
                    Trim(browLo + 0.20, browLo + 0.38, CarbonHi, 90, 0.33, 6);
                    double yaTab = c + s * (f.Hw * 0.74), ybTab = c + s * (f.Hw * 0.85);
                    var (ta, tb) = Sorted(yaTab, ybTab);
                    RearPatch(b, f, ta, tb, _ => browLo + 0.22, _ => zHi - 0.15, 0.26, 0.32, b.Skin, 100, 0, 4);
                    break;
                }
            }
        }
    }
}
