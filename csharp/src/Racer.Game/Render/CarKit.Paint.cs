using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    // Imported textures often bake shadows into the lower panels. A flat
    // showroom swatch then looks much brighter than the door it meets.
    private static double DoorExposure(CarMeshData mesh, CarModel model, CarFit f)
    {
        var v = mesh.Vertices;
        var tint = model.Tint;
        int rgb = model.Spec.Factory;
        int peak = Math.Max(rgb >> 16, Math.Max(rgb >> 8 & 255, rgb & 255));
        if (peak < 32 || mesh.Atlas.Length == 0) return 1;

        Span<int> levels = stackalloc int[256];
        levels.Clear();
        int count = 0;
        for (int i = 0; i < v.Length; i += 13)
        {
            if (v[i] < f.SkirtX0 || v[i] > f.SkirtX1 || Math.Abs(v[i + 11]) < .7 ||
                v[i + 2] < f.SillZ || v[i + 2] > Math.Min(f.HoodZ, f.DeckZ)) continue;
            int flags = (int)v[i + 9], mode = flags & 127;
            if ((flags & 128) == 0 || mode is 0 or 127) continue;
            int texel = mesh.Atlas[((int)v[i + 4] & 1023) * 1024 + ((int)v[i + 3] & 1023)] * 4;
            var p = mesh.Palette;
            if (p[texel + 3] < mode - 1) continue;
            int max = Math.Max(p[texel], Math.Max(p[texel + 1], p[texel + 2]));
            if (max <= tint[3] || Math.Abs(p[texel] - max * tint[0]) > .22 * max ||
                Math.Abs(p[texel + 1] - max * tint[1]) > .22 * max ||
                Math.Abs(p[texel + 2] - max * tint[2]) > .22 * max) continue;

            double value = Math.Max(p[texel] * v[i + 5], Math.Max(p[texel + 1] * v[i + 6], p[texel + 2] * v[i + 7])) / 255;
            levels[Math.Clamp((int)Math.Round(value), 0, 255)]++;
            count++;
        }
        if (count < 12) return 1;
        int rank = (count + 1) / 2;
        for (int i = 0; i < levels.Length; i++)
            if ((rank -= levels[i]) <= 0) return Math.Clamp((double)i / peak, .65, 1.15);
        return 1;
    }
}
