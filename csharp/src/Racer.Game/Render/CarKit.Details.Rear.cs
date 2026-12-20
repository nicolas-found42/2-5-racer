using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    private static void DetailTailcovers(Builder b, CarFit f, int style)
    {
        double c = f.Yc;
        double safeTop = f.Tz + 21.0;
        double zLo = Math.Max(f.Tz + 2.0, f.Tz + 0.45 * Math.Max(1, f.Tt - f.Tz));
        double zHi = Math.Min(f.Tt + 1.5, zLo + Math.Max(2.2, 0.17 * (f.Tt - f.Tz)));
        if (zHi > safeTop) zHi = safeTop;
        if (zHi < zLo + 1.6) zLo = Math.Max(f.Tz + 1.0, zHi - 2.8);
        if (zHi < zLo + 1.2) { zLo = Math.Max(2.2, f.Tz + 0.4); zHi = Math.Min(safeTop, zLo + 2.6); }
        double mid = (zLo + zHi) * 0.5, zh = zHi - zLo;
        double yIn = f.Hw * 0.42, yOut = Math.Min(f.Hw * 0.90, Math.Max(f.Tw + 1.5, f.Hw * 0.74));
        if (yOut < yIn + 1.4) yOut = Math.Min(f.Hw * 0.92, yIn + 1.4);
        for (int s = -1; s <= 1; s += 2)
        {
            double ya = c + s * yIn, yb = c + s * yOut;
            var (y0, y1) = Sorted(ya, yb);
            void Lens(double lo, double hi, int rgb, int gloss, double proud, double thick, int stations) =>
                RearPatch(b, f, y0, y1, _ => lo, _ => hi, proud, thick, rgb, gloss, 0, stations);
            void Trim(double lo, double hi, int rgb, int gloss, double proud, int stations) =>
                RearPatch(b, f, y0 + 0.22, y1 - 0.22, _ => lo, _ => hi, proud, 0.9, rgb, gloss, 0, stations);

            switch (style)
            {
                case 1: // Clear covers: pale lenses with chrome divider strips.
                {
                    Lens(zLo, zHi, LensIce, 122, 1.45, 0.92, 6);
                    Trim(mid - 0.14, mid + 0.14, Chrome, 120, 1.68, 4);
                    RearPatch(b, f, y0 + 0.1, y1 - 0.1, _ => zLo + 0.3, _ => zLo + 0.55, 1.66, 0.8, Deeper, 50, 0, 4);
                    break;
                }
                case 2: // Smoked covers: dark lenses with a carbon outer trim bar.
                {
                    Lens(zLo, zHi, LensSmoke, 118, 1.52, 1.0, 5);
                    Trim(zHi - 0.42, zHi + 0.08, CarbonHi, 95, 1.7, 3);
                    break;
                }
                case 3: // Red covers: deep red lenses with three bright LED bars.
                {
                    Lens(zLo, zHi, LensRed, 122, 1.46, 0.95, 7);
                    for (int k = 0; k < 3; k++)
                    {
                        double zc = zLo + zh * (0.24 + 0.25 * k);
                        Trim(zc - 0.12, zc + 0.12, LensRedHot, 125, 1.72, 5);
                    }
                    break;
                }
                case 4: // Blackout covers: dark lenses with two horizontal louver ribs.
                {
                    Lens(zLo, zHi, LensBlack, 100, 1.58, 1.12, 4);
                    for (int k = 0; k < 2; k++)
                    {
                        double zc = zLo + zh * (0.34 + 0.32 * k);
                        Trim(zc - 0.21, zc + 0.21, Dark, 55, 1.82, 4);
                    }
                    break;
                }
                default: // Carbon eyelids: upper carbon brow with a body-colour end tab.
                {
                    double browLo = zLo + zh * 0.46;
                    Lens(browLo, zHi + 0.32, Carbon, 90, 1.66, 1.1, 8);
                    Trim(browLo + 0.26, browLo + 0.5, CarbonHi, 100, 1.86, 6);
                    double yaTab = c + s * (f.Hw * 0.78), ybTab = c + s * (f.Hw * 0.88);
                    var (ta, tb) = Sorted(yaTab, ybTab);
                    RearPatch(b, f, ta, tb, _ => browLo + 0.2, _ => zHi - 0.15, 1.58, 1.0, b.Skin, 105, 0, 4);
                    break;
                }
            }
        }
    }
}
