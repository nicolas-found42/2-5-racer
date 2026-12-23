using Racer.Core;

namespace Racer.Game.Render;

public static partial class CarKit
{
    // CAR3 imports are single meshes. Cull the stock wheel faces by the measured axle
    // envelopes, before appending any replacement faces. Shared source indices stay intact.
    private static void HideDetachedWheels(int[] indices, CarMeshData source, CarFit f, BuildSheet sheet)
    {
        for (int axle = 0; axle < 2; axle++)
        {
            string prefix = axle == 0 ? "r" : "f";
            bool noRim = sheet.At(prefix + "w") == null;
            if (!noRim && sheet.At(prefix + "t") != null) continue;
            var w = f.WheelAt(axle)!.Value;
            var v = source.Vertices;
            for (int i = 0; i < source.Indices.Length; i += 3)
            {
                int a = indices[i] * 13, b = indices[i + 1] * 13, c = indices[i + 2] * 13;
                double y = (v[a + 1] + v[b + 1] + v[c + 1]) / 3;
                if (Math.Abs(y - w.CenterY) < w.Inner - .5) continue;
                double dx = (v[a] + v[b] + v[c]) / 3 - w.X, dz = (v[a + 2] + v[b + 2] + v[c + 2]) / 3 - w.Z;
                double r2 = dx * dx + dz * dz;
                if (r2 < w.R * w.R * 1.05 && (noRim || r2 > w.Rim * w.Rim))
                    indices[i + 1] = indices[i + 2] = indices[i];
            }
        }
    }

    // Cull stock inner-rim triangles when an aftermarket rim replaces them so stock spokes never poke
    // through the recessed aftermarket barrel/rotor while preserving 100% of the stock tyre and inner backing.
    private static void HideReplacedStockRims(int[] indices, float[] vertices, CarMeshData source, CarFit f, CarLook look, Stance stance)
    {
        if (!f.HasWheels || f.IsBike) return;
        int frontFamily = Pick(look, "rims");
        int rearFamily = Pick(look, "rearrims") is int rf && rf > 0 ? rf : frontFamily;
        int size = Pick(look, "rimsize"), rearSize = Pick(look, "rearsize");
        var v = source.Vertices;
        for (int axle = 0; axle < 2; axle++)
        {
            int fam = axle == 0 ? rearFamily : frontFamily;
            string prefix = axle == 0 ? "r" : "f";
            var assembly = look.Build?.At(prefix + "w");
            if (look.Build != null && assembly == null) continue;
            var brake = look.Build?.At(prefix + "b");
            if ((assembly is { Diameter: > 0 } || brake is { Color: > 0 }) && fam == 0) fam = 1;
            if (fam == 0) continue;

            var w = f.WheelAt(axle)!.Value;
            var mw = MeasureWheel(source, w);
            double wx = mw.X, wz = mw.Z;
            double wheelR = mw.FromTire ? Math.Min(w.R, mw.R) : w.R;
            int axleSize = Math.Clamp(axle == 0 && rearSize > 0 ? rearSize : size, 0, 4);
            double rim0 = Math.Clamp(w.Rim, wheelR * 0.55, wheelR * 0.77);
            double rim = rim0 + (wheelR * 0.83 - rim0) * axleSize / 4;
            if (assembly is { Diameter: > 0 }) rim = assembly.Diameter * .0254 * 18;
            double maxSafeR = Math.Min(wheelR * 0.995, Math.Max(rim, wz - 0.42));
            double cover = Math.Clamp(Math.Max(w.Rim * 1.05, rim), rim, maxSafeR);
            double cullR2 = cover * cover * 1.01;
            double midY = w.Inner + Math.Max(0.8, (w.Face - w.Inner) * 0.36);
            double flange = Math.Clamp(.18 * rim, .84, 1.9);
            double recess = Math.Min(flange * 0.94, Math.Max(0.4, (w.Face - w.Inner) * 0.42));
            double faceY = w.Face + stance.Push + AxleOffset(look.Build, axle, w) + stance.Width;
            double backY = Math.Max(midY, faceY - recess - 0.05);
            double tuckR2 = (rim * 0.92) * (rim * 0.92);

            for (int i = 0; i < source.Indices.Length; i += 3)
            {
                int ia = indices[i], ib = indices[i + 1], ic = indices[i + 2];
                if (ia == ib || ib == ic) continue;
                int a = ia * 13, b = ib * 13, c = ic * 13;
                if ((((int)v[a + 9] | (int)v[b + 9] | (int)v[c + 9]) & 128) != 0) continue;
                double ay = Math.Abs((v[a + 1] + v[b + 1] + v[c + 1]) / 3 - w.CenterY);
                if (ay <= midY || ay > w.Face + 0.5) continue;
                // Require all 3 vertices inside the replacement rim coverage so stock tyre sidewall triangles
                // extending beyond the aftermarket rim/shoulder are never deleted.
                double dxa = v[a] - wx, dza = v[a + 2] - wz;
                double dxb = v[b] - wx, dzb = v[b + 2] - wz;
                double dxc = v[c] - wx, dzc = v[c + 2] - wz;
                if (dxa * dxa + dza * dza < cullR2 && dxb * dxb + dzb * dzb < cullR2 && dxc * dxc + dzc * dzc < cullR2)
                    indices[i + 1] = indices[i + 2] = indices[i];
            }

            // Tuck any remaining stock inner-sidewall vertices inside the open rim window (e.g. flat GT4
            // sidewall rings spanning r_inner < rim to r_outer > cover) behind the recessed aftermarket bowl
            // so they never occlude the rotor or painted brake caliper.
            for (int i = 0; i < v.Length; i += 13)
            {
                if (((int)v[i + 9] & 128) != 0) continue;
                double dx = v[i] - wx, dz = v[i + 2] - wz;
                if (dx * dx + dz * dz >= tuckR2) continue;
                double dy = vertices[i + 1] - w.CenterY;
                double ay = Math.Abs(dy);
                if (ay > backY && ay <= faceY + 0.5)
                    vertices[i + 1] = (float)(w.CenterY + Math.Sign(dy) * backY);
            }
        }
    }

    // Socket locations are fractions of the measured sill, front contour and cabin.
    private static void Hardware(Builder b, CarFit f, BuildSheet sheet)
    {
        void Bar(string slot, double x, double y, double z, double dx, double dy, double dz)
        {
            if (sheet.At(slot) is { Color: > 0 } p)
                Detail(b, p.Color, 90, () => b.Box(x - dx, x + dx, y - dy, y + dy, z - dz, z + dz));
        }
        double cx = (f.SkirtX0 + f.SkirtX1) / 2, s = Math.Max(f.SillZ, 2), h = f.Hw;
        double lip = sheet.At("front") is { Color: > 0 } ? 2.5 : 0;
        double plateZ = f.TailZ - (sheet.At("rear") is { Color: > 0 } ? 2 : 0);
        Bar("nf", f.NoseX(f.Yc, s + lip) + .6, f.Yc, s + lip, 1, .61 * h, .62);
        Bar("ne", f.NoseX(f.Yc, f.NoseZ) + .7, f.Yc, f.NoseZ, 1, .43 * h, .9);
        Bar("plate", f.RearX(f.Yc, plateZ) - .7, f.Yc, plateZ, .6, h * .24, 2.4);
        Bar("front", f.NoseX(f.Yc, s + 2), f.Yc, s + 2, 1, .76 * h, .8);
        Bar("rear", f.RearX(f.Yc, s + 2), f.Yc, s + 2, 1, .76 * h, .8);
        foreach (int side in new[] { 1, -1 })
        {
            string suffix = side > 0 ? "L" : "R";
            double y = f.Yc + side * h * .64, z = Math.Max(f.NoseZ, f.HoodZ * .72);
            Bar("light" + suffix, f.NoseX(y, z) + .4, y, z, .85, h * .17, 1.4);
            Bar("tail" + suffix, f.RearX(y, f.TailZ) - .4, y, f.TailZ, .85, h * .17, 1.4);
            Bar("sill" + suffix, cx, f.Yc + side * f.SillHalf, s + 1.6, (f.SkirtX1 - f.SkirtX0) * .46, 1, 1);
            Bar(side > 0 ? "nl" : "nr", cx, f.Yc + side * f.SillHalf, s, (f.SkirtX1 - f.SkirtX0) * .46, .85, .65);
            Bar(side > 0 ? "lm" : "rm", f.HoodX - 4, f.Yc + side * h, f.HoodZ + 2, 2, 3, 1.6);
        }
    }
}
