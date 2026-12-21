using Racer.Core;

namespace Racer.Game.Render;

public readonly record struct PanelPoint(string Panel, double U, double V);

public sealed partial class CarShade
{
    private BuildSheet? _work;
    public PanelPoint? Locate(double x, double y, double z, double ny, double nz)
    {
        if (nz > .45 && z > Belt * .65 && (z <= DoorTop || nz > .90 || x > CabinFront))
        {
            double start = Math.Clamp(FitDx, X0 + .12 * L, X0 + .42 * L);
            double end = Math.Clamp(FitHx, X0 + .58 * L, X1 - .12 * L);
            double v = .5 + (y - Yc) / (2 * Hw);
            if (x < start) return new("trunk", (x - X0) / (start - X0), v);
            if (x > end) return new("hood", (x - end) / (X1 - end), v);
            return new("roof", (x - start) / (end - start), v);
        }
        double u = (x - X0) / L;
        if (Math.Abs(ny) < .42 || u is < .29 or > .71 || z < .14 * H || z > DoorTop) return null;
        return new(y > Yc ? "left" : "right", (u - .29) / .42, (z - .14 * H) / Math.Max(1, DoorTop - .14 * H));
    }

    private int WorkshopRgb(int rgb, double x, double y, double z, double ny, double nz)
    {
        if (_work == null || Locate(x, y, z, ny, nz) is not { } hit) return rgb;
        var part = _work.At(hit.Panel);
        if (part == null) return 0x131a22;
        if (part.Color != 0) rgb = part.Name == "Carbon" ? 0x313944 : part.Color;
        foreach (var mark in part.Marks)
        {
            if (mark.Shape == 0) { rgb = mark.Color; continue; }
            double dx = (100 * hit.U - mark.U) / mark.Radius, dy = (100 * hit.V - mark.V) / mark.Radius;
            if (Math.Abs(dx) > 1.5 || Math.Abs(dy) > 1.5) continue;
            var (s, c) = Math.SinCos(mark.Angle * Math.PI / 180);
            double a = (dx * c + dy * s) * (mark.Flip ? -1 : 1), b = dy * c - dx * s, r = a * a + b * b;
            if (mark.Shape switch
            {
                1 => r <= 1,
                2 => r is > .48 and < 1,
                3 => Math.Abs(b) < 1 && Math.Abs(a + .55 * Math.Abs(b)) < .3,
                4 => Math.Abs(a) + Math.Abs(b) < 1,
                5 => Math.Abs(a) < 1 && Math.Abs(b) < 1 && ((int)((a + 1) * 3) + (int)((b + 1) * 3)) % 2 == 0,
                _ => false
            }) rgb = mark.Color;
        }
        return rgb;
    }
}
