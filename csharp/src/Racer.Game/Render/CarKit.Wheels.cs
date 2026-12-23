using System.Runtime.CompilerServices;
using Racer.Core;

namespace Racer.Game.Render;

/// <summary>How far the body drops and the wheels move out, and which copied vertices belong to the wheels.</summary>
public readonly record struct Stance(double Drop, double Push, double Camber = 0, double Width = 0)
{
    public static double CamberAngle(int style) => style switch { 1 => .06, 2 => .12, 3 => .18, 4 => .26, _ => 0 };
    public static double WidthExtra(int style) => style switch { 1 => .55, 2 => 1.0, 3 => 1.45, 4 => 1.9, _ => 0 };

    public static Stance For(CarFit fit, CarLook look)
    {
        if (!fit.HasWheels || fit.IsBike) return default;
        int h = look["height"], o = look["offset"];
        int camber = Mods.ById.TryGetValue("camber", out var cc) ? look[cc] : 0;
        int width = Mods.ById.TryGetValue("width", out var wc) ? look[wc] : 0;
        // Slammed uses all the room under the body (at most 5 voxels, 14 cm); the other drops are even steps toward it.
        double drop = Math.Min(2.4, Math.Max(0, fit.Clearance - 0.8)) * h / 4;
        if (look.Build is { } build)
            drop = Math.Clamp(drop + Math.Clamp(128 - build.Tune[2] / 1000.0, -45, 45) / 28, -1.61, Math.Min(2.4, Math.Max(0, fit.Clearance - .8)));
        double face = Math.Max(fit.WheelAt(0)!.Value.Face, fit.WheelAt(1)!.Value.Face);
        double push = o > 0 ? Math.Clamp(Math.Min(o * 0.9, fit.Hw + 3 - face), 0, 3) : 0;
        return new(drop, push, CamberAngle(camber), WidthExtra(width));
    }

    /// <summary>True for a point of the stock tyre or rim: inside the tyre circle and outboard of the tyre's inner face.</summary>
    public static bool IsWheel(CarFit fit, double x, double y, double z)
    {
        for (int axle = 0; axle < 2; axle++)
        {
            var w = fit.WheelAt(axle)!.Value;
            double dx = x - w.X, dz = z - w.Z;
            double ay = Math.Abs(y - w.CenterY), rr = w.R - 0.75;
            if (dx * dx + dz * dz <= rr * rr && ay > w.Inner - 1.5 && ay <= w.Face + 0.6) return true;
        }
        return false;
    }

    /// <summary>Lowers the body and pushes out, tilts and widens the wheels on the copied stock vertices.</summary>
    public void Move(CarFit fit, float[] v, int length, BuildSheet? sheet = null)
    {
        if (!fit.HasWheels || (Drop == 0 && Push == 0 && Camber == 0 && Width == 0 && sheet == null)) return;
        double rear = CarKit.AxleOffset(sheet, 0, fit.WheelAt(0)!.Value), front = CarKit.AxleOffset(sheet, 1, fit.WheelAt(1)!.Value);
        double cos = Math.Cos(Camber), sin = Math.Sin(Camber);
        for (int i = 0; i < length; i += 13)
        {
            double x = v[i], y = v[i + 1], z = v[i + 2];
            bool wheel = false, arch = false;
            for (int axle = 0; axle < 2 && !wheel && !arch; axle++)
            {
                var w = fit.WheelAt(axle)!.Value;
                double dx = x - w.X, dz = z - w.Z, ay = Math.Abs(y - w.CenterY);
                if (ay <= w.Inner - 1.5 || ay > w.Face + 0.6) continue;
                double r2 = dx * dx + dz * dz;
                if (r2 > (w.R + 0.12) * (w.R + 0.12)) continue;
                double inner = w.R - 0.75;
                if (r2 > inner * inner) { arch = true; continue; }
                wheel = true;
                double side = y >= w.CenterY ? 1 : -1;
                double lo = side * (y - w.CenterY) - w.Face, lz = z - w.Z;
                double outward = w.Face + (axle == 0 ? rear : front) + Push + Width + lo * cos - lz * sin;
                v[i + 1] = (float)(w.CenterY + side * outward);
                v[i + 2] = (float)Math.Max(0.3, w.Z + lz * cos + lo * sin);
            }
            // Arch-lip vertices stay at their height and are never pushed or tilted with the wheel, so the fender
            // lip keeps wrapping the tyre without spawning stray body horns or torn panels.
            if (!wheel && !arch) v[i + 2] = (float)Math.Max(0.3, z - Drop);
        }
    }
}

public static partial class CarKit
{
    internal const int WheelMaterial = 512;
    private const int Segments = 40;

    internal static double AxleOffset(BuildSheet? sheet, int axle, Wheel w)
    {
        if (sheet == null) return 0;
        string prefix = axle == 0 ? "r" : "f";
        var rim = sheet.At(prefix + "w");
        int width = Math.Max(rim?.Width ?? 0, sheet.At(prefix + "t")?.Width ?? 0);
        return width == 0 ? 0 : (width * 1.27 - (rim?.Offset ?? 0)) / 28 - (w.Face - w.Inner) / 2;
    }

    internal readonly record struct MeasuredWheel(double X, double Z, double R, double Inner, bool FromTire);

    internal readonly record struct StockComp(
        double MinX, double MaxX, double MinY, double MaxY, double MinZ, double MaxZ,
        double OwnMaxR2, int Flags, int Count, int SampleVert);

    private static readonly ConditionalWeakTable<CarMeshData, StockComp[]> StockCompCache = [];

    internal static StockComp[] GetStockComponents(CarMeshData source)
    {
        if (StockCompCache.TryGetValue(source, out var cached)) return cached;
        var v = source.Vertices;
        int nVerts = v.Length / 13;
        if (nVerts == 0) return [];

        var parent = new int[nVerts];
        for (int vi = 0; vi < nVerts; vi++) parent[vi] = vi;
        static int Find(int[] p, int x)
        {
            while (p[x] != x) { p[x] = p[p[x]]; x = p[x]; }
            return x;
        }
        var indices = source.Indices;
        for (int tri = 0; tri < indices.Length; tri += 3)
        {
            int ia = indices[tri], ib = indices[tri + 1], ic = indices[tri + 2];
            if (ia == ib || ib == ic) continue;
            if ((((int)v[ia * 13 + 9] | (int)v[ib * 13 + 9] | (int)v[ic * 13 + 9]) & WheelMaterial) != 0) continue;
            int ra = Find(parent, ia), rb = Find(parent, ib), rc = Find(parent, ic);
            if (ra != rb) parent[rb] = ra;
            ra = Find(parent, ia);
            if (ra != rc) parent[rc] = ra;
        }

        var cMinX = new double[nVerts]; var cMaxX = new double[nVerts];
        var cMinY = new double[nVerts]; var cMaxY = new double[nVerts];
        var cMinZ = new double[nVerts]; var cMaxZ = new double[nVerts];
        var cFlags = new int[nVerts]; var cCnt = new int[nVerts];
        Array.Fill(cMinX, 1e9); Array.Fill(cMaxX, -1e9);
        Array.Fill(cMinY, 1e9); Array.Fill(cMaxY, -1e9);
        Array.Fill(cMinZ, 1e9); Array.Fill(cMaxZ, -1e9);
        for (int vi = 0, i = 0; vi < nVerts; vi++, i += 13)
        {
            int fl = (int)v[i + 9];
            if ((fl & WheelMaterial) != 0) continue;
            int root = Find(parent, vi);
            double vx = v[i], vy = v[i + 1], vz = v[i + 2];
            if (vx < cMinX[root]) cMinX[root] = vx;
            if (vx > cMaxX[root]) cMaxX[root] = vx;
            if (vy < cMinY[root]) cMinY[root] = vy;
            if (vy > cMaxY[root]) cMaxY[root] = vy;
            if (vz < cMinZ[root]) cMinZ[root] = vz;
            if (vz > cMaxZ[root]) cMaxZ[root] = vz;
            cFlags[root] |= fl;
            cCnt[root]++;
        }

        var cOwnMaxR2 = new double[nVerts];
        for (int vi = 0, i = 0; vi < nVerts; vi++, i += 13)
        {
            int fl = (int)v[i + 9];
            if ((fl & WheelMaterial) != 0) continue;
            int root = Find(parent, vi);
            if (cCnt[root] < 16 || (cFlags[root] & (128 | 256)) != 0) continue;
            double dx = v[i] - 0.5 * (cMinX[root] + cMaxX[root]);
            double dz = v[i + 2] - 0.5 * (cMinZ[root] + cMaxZ[root]);
            double r2 = dx * dx + dz * dz;
            if (r2 > cOwnMaxR2[root]) cOwnMaxR2[root] = r2;
        }

        var list = new List<StockComp>();
        for (int root = 0; root < nVerts; root++)
        {
            if (cCnt[root] < 16 || (cFlags[root] & (128 | 256)) != 0) continue;
            list.Add(new StockComp(
                cMinX[root], cMaxX[root], cMinY[root], cMaxY[root], cMinZ[root], cMaxZ[root],
                cOwnMaxR2[root], cFlags[root], cCnt[root], root));
        }
        var result = list.ToArray();
        StockCompCache.AddOrUpdate(source, result);
        return result;
    }

    /// <summary>
    /// Measures a wheel axle's true concentric center, outer radius, and inner tread boundary directly from
    /// discrete circular stock tire components (falling back to vertex-annulus refinement on welded meshes).
    /// Shared by aftermarket rim construction, stock rim culling, and 3D WheelRig animation.
    /// </summary>
    internal static MeasuredWheel MeasureWheel(CarMeshData? source, Wheel w, double pad = 0)
    {
        if (source == null) return new MeasuredWheel(w.X, w.Z, w.R, w.Inner, false);
        var comps = GetStockComponents(source);
        double minSide = w.Inner <= 1.2 ? -0.1 : 1.5;
        double maxSide = w.Face + 0.55;
        double bestR = -1;

        for (int ci = 0; ci < comps.Length; ci++)
        {
            ref readonly var c = ref comps[ci];
            double minX = c.MinX - pad, maxX = c.MaxX - pad;
            double minY = c.MinY - pad, maxY = c.MaxY - pad;
            double dx = maxX - minX, dz = c.MaxZ - c.MinZ;
            double maxD = Math.Max(dx, dz);
            double compR = 0.5 * maxD;
            if (dx <= 6.0 || dz <= 6.0 || Math.Abs(dx - dz) > 0.06 * maxD) continue;
            // True inscribed-circle guard: rejects squares (sqrt(2)) and partial 270-deg arcs (~1.2-1.35)
            if (c.OwnMaxR2 > compR * compR * (1.06 * 1.06)) continue;
            if (c.MinZ < -0.6 || c.MinZ > 3.0) continue;
            double cx = 0.5 * (minX + maxX), cz = 0.5 * (c.MinZ + c.MaxZ);
            if (Math.Abs(cx - w.X) > 3.0 || Math.Abs(cz - w.Z) > 2.8) continue;
            if (compR < w.R * 0.78 || compR > w.R + 2.0) continue;
            bool allR = minY >= w.CenterY + minSide && maxY <= w.CenterY + maxSide;
            bool allL = maxY <= w.CenterY - minSide && minY >= w.CenterY - maxSide;
            if (!allR && !allL) continue;
            if (compR > bestR) bestR = compR;
        }

        if (bestR > 0)
        {
            double sx = 0, sz = 0, sw = 0, minIn = w.Inner;
            for (int ci = 0; ci < comps.Length; ci++)
            {
                ref readonly var c = ref comps[ci];
                double minX = c.MinX - pad, maxX = c.MaxX - pad;
                double minY = c.MinY - pad, maxY = c.MaxY - pad;
                double dx = maxX - minX, dz = c.MaxZ - c.MinZ;
                double maxD = Math.Max(dx, dz);
                double compR = 0.5 * maxD;
                if (compR < bestR - 0.5) continue;
                if (dx <= 6.0 || dz <= 6.0 || Math.Abs(dx - dz) > 0.06 * maxD) continue;
                if (c.OwnMaxR2 > compR * compR * (1.06 * 1.06)) continue;
                if (c.MinZ < -0.6 || c.MinZ > 3.0) continue;
                double cx = 0.5 * (minX + maxX), cz = 0.5 * (c.MinZ + c.MaxZ);
                if (Math.Abs(cx - w.X) > 3.0 || Math.Abs(cz - w.Z) > 2.8) continue;
                if (compR < w.R * 0.78 || compR > w.R + 2.0) continue;
                bool allR = minY >= w.CenterY + minSide && maxY <= w.CenterY + maxSide;
                bool allL = maxY <= w.CenterY - minSide && minY >= w.CenterY - maxSide;
                if (!allR && !allL) continue;
                double minAy = allR ? minY - w.CenterY : w.CenterY - maxY;
                if (minAy < minIn) minIn = minAy;
                double wt = c.Count;
                sx += cx * wt;
                sz += cz * wt;
                sw += wt;
            }
            if (sw > 0) return new MeasuredWheel(sx / sw, sz / sw, bestR, minIn, true);
        }

        // Welded-mesh fallback: refine (X, Z) from stock tyre annulus vertices around CarFit's nominal hub
        var v = source.Vertices;
        double vMinX = 1e9, vMaxX = -1e9, vMinZ = 1e9, vMaxZ = -1e9;
        int cnt = 0;
        double innerLim = w.Inner <= 1.2 ? -0.1 : w.Inner - 2.2;
        double outerLim = w.Face + 0.35;
        double rHi = (w.R + 1.1) * (w.R + 1.1), rLo = (w.R * 0.72) * (w.R * 0.72);
        for (int i = 0; i < v.Length; i += 13)
        {
            if (((int)v[i + 9] & (128 | 256 | WheelMaterial)) != 0) continue;
            double vx = v[i] - pad, vy = v[i + 1] - pad, vz = v[i + 2];
            double ay = Math.Abs(vy - w.CenterY);
            if (ay <= innerLim || ay > outerLim) continue;
            double dx = vx - w.X, dz = vz - w.Z;
            double r2 = dx * dx + dz * dz;
            if (r2 < rLo || r2 > rHi) continue;
            if (vx < vMinX) vMinX = vx;
            if (vx > vMaxX) vMaxX = vx;
            if (vz < vMinZ) vMinZ = vz;
            if (vz > vMaxZ) vMaxZ = vz;
            cnt++;
        }
        if (cnt >= 24)
        {
            double cx = 0.5 * (vMinX + vMaxX), cz = 0.5 * (vMinZ + vMaxZ);
            double rx = 0.5 * (vMaxX - vMinX), rz = 0.5 * (vMaxZ - vMinZ);
            if (Math.Abs(cx - w.X) <= 1.2 && Math.Abs(cz - w.Z) <= 1.2
                && Math.Abs(rx - w.R) <= 1.4 && Math.Abs(rz - w.R) <= 1.4 && Math.Abs(rx - rz) <= 1.0)
                return new MeasuredWheel(cx, cz, w.R, w.Inner, false);
        }
        return new MeasuredWheel(w.X, w.Z, w.R, w.Inner, false);
    }

    /// <summary>Refines a wheel's (X, Z) center from the stock tyre vertices when available, so aftermarket rims and 3D spin hubs share one concentric center.</summary>
    internal static (double X, double Z) WheelCenter(CarMeshData? source, Wheel w, double pad = 0)
    {
        var m = MeasureWheel(source, w, pad);
        return (m.X, m.Z);
    }

    /// <summary>Aftermarket wheels, tyre sidewalls, brakes and wheel details on all four corners. Empty for stock.</summary>
    public static Builder BuildWheels(CarFit fit, CarLook look, int body, Stance stance, CarMeshData? source = null)
    {
        var b = new Builder { Gloss = 60, Flags = WheelMaterial };
        if (!fit.HasWheels || fit.IsBike) return b;
        int family = Pick(look, "rims"), tyres = Pick(look, "tyres");
        int rearFamily = Pick(look, "rearrims"), rearSize = Pick(look, "rearsize");
        int size = Pick(look, "rimsize"), rimFinish = Pick(look, "rimcolor");
        int lip = Pick(look, "rimlip"), caps = Pick(look, "caps"), rotors = Pick(look, "rotors");
        int camber = Pick(look, "camber"), widthStyle = Pick(look, "width"), spinners = Pick(look, "spinners");
        int frontFamily = family;
        int rearRimFamily = rearFamily > 0 ? rearFamily : frontFamily;
        if (look.Build == null && frontFamily == 0 && rearRimFamily == 0 && tyres == 0) return b;

        int rimRgb = Swatch(Mods.Get("rimcolor"), rimFinish, body);
        int caliper = Mods.Get("calipers").Options[Pick(look, "calipers")].Rgb;
        bool chrome = rimFinish == 1;
        var trim = new WheelTrim(lip, caps, rotors, spinners, body, chrome);
        double camberAngle = stance.Camber != 0 ? stance.Camber : Stance.CamberAngle(camber);
        double extraWidth = stance.Width != 0 ? stance.Width : Stance.WidthExtra(widthStyle);

        for (int axle = 0; axle < 2; axle++)
        {
            var w = fit.WheelAt(axle)!.Value;
            int fam = axle == 0 ? rearRimFamily : frontFamily;
            string prefix = axle == 0 ? "r" : "f";
            var assembly = look.Build?.At(prefix + "w");
            if (look.Build != null && assembly == null) continue;
            var brake = look.Build?.At(prefix + "b");
            if ((assembly is { Diameter: > 0 } || brake is { Color: > 0 }) && fam == 0) fam = 1;
            int rubber = look.Build?.At(prefix + "t") is { Diameter: > 0 } && tyres == 0 ? 1 : tyres;
            if (look.Build != null && look.Build.At(prefix + "t") == null) rubber = 0;
            if (fam == 0 && rubber == 0) continue;
            var mw = MeasureWheel(source, w);
            double wx = mw.X, wz = mw.Z;
            double wheelR = mw.FromTire ? Math.Min(w.R, mw.R) : w.R;
            int axleSize = Math.Clamp(axle == 0 && rearSize > 0 ? rearSize : size, 0, 4);
            // Aftermarket rims start at the stock size (kept between 55 and 77 % of the tyre so sports cars keep their
            // true low-profile wheel proportion instead of shrinking into a balloon sidewall) and plus-size cleanly to 83 %.
            double rim0 = Math.Clamp(w.Rim, wheelR * 0.55, wheelR * 0.77);
            double rim = fam > 0 ? rim0 + (wheelR * 0.83 - rim0) * axleSize / 4 : Math.Min(w.Rim, wheelR * 0.92);
            double offset = AxleOffset(look.Build, axle, w);
            if (assembly is { Diameter: > 0 })
            {
                rim = assembly.Diameter * .0254 * 18;

            }
            double maxSafeR = Math.Min(wheelR * 0.995, Math.Max(rim, wz - 0.42));
            double cover = Math.Clamp(Math.Max(w.Rim * 1.05, rim), rim, maxSafeR);
            double flange = Clamp(.18 * rim, .84, 1.9);
            // Seat the aftermarket rim barrel inside the tyre so its outer lip finishes flush with the tyre sidewall
            // instead of protruding +1.7 voxels past w.Face!
            double recess = fam > 0 ? Math.Min(flange * 0.94, Math.Max(0.4, (w.Face - w.Inner) * 0.42)) : 0;
            double faceY = w.Face + stance.Push + offset + extraWidth;
            double cCos = Math.Cos(camberAngle), cSin = Math.Sin(camberAngle);
            foreach (int side in new[] { -1, 1 })
            {
                var cWall = new V3(wx, w.CenterY + side * faceY, wz);
                // Recess strictly along the cambered wheel axle (-Out) so rim and sidewall stay coaxial at any camber angle.
                var cRim = new V3(wx, cWall.Y - side * cCos * recess, cWall.Z - cSin * recess);
                var wall = new Corner(b, cWall, side, camberAngle, rim);
                var wheel = new Corner(b, cRim, side, camberAngle, rim);
                if (fam > 0 && rubber == 0 && rim < wheelR * .92)
                {
                    double shoulder = Math.Min(maxSafeR - 0.06 * wheelR, rim + (wheelR - rim) * .34);
                    if (shoulder > rim)
                    {
                        wall.Turn(rim * .98, .02, shoulder, .10, 0x191a1e, 20);
                        wall.Turn(shoulder, .10, shoulder + .06 * wheelR, .0, 0x101114, 12);
                    }
                }
                if (rubber > 0) Sidewall(wall, rubber, rim, Math.Min(wheelR, Math.Max(rim + 0.5, wz - 0.42)));
                if (fam > 0) Rim(wheel, fam, rim, cover, rimRgb, brake is { Color: > 0 } ? brake.Color : caliper, chrome, trim, extraWidth);
            }
        }
        if (b.Vertices.Count > 0) b.Constrain(fit);
        return b;
    }

    /// <summary>Drawing helpers on one wheel face: polar coordinates in the wheel plane, depth outward from the tyre face.</summary>
    private readonly struct Corner
    {
        public readonly Builder B;
        private readonly V3 _centre;
        private readonly int _side;
        private readonly double _cos, _sin;

        public readonly double Radius;
        public double Flange => Clamp(.18 * Radius, .84, 1.9);

        public Corner(Builder b, V3 centre, int side, double camber, double radius)
        {
            B = b; Radius = radius; _centre = centre; _side = side; _cos = Math.Cos(camber); _sin = Math.Sin(camber);
        }

        public V3 Out => new(0, _side * _cos, _sin);

        private V3 Vec(double lx, double depth, double lz) =>
            new(lx, _side * (depth * _cos - lz * _sin), lz * _cos + depth * _sin);

        public V3 Local(double lx, double depth, double lz) => _centre + Vec(lx, depth, lz);
        public V3 At(double angle, double radius, double depth) =>
            Local(Math.Cos(angle) * radius, depth, Math.Sin(angle) * radius);

        /// <summary>A flat ring sector facing out, split into short quads so it stays convex.</summary>
        public void Sector(double r0, double r1, double a0, double a1, double depth, int rgb, int gloss = 60)
        {
            int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(a1 - a0) / (Math.PI * 2 / Segments)));
            for (int i = 0; i < n; i++)
            {
                double s = a0 + (a1 - a0) * i / n, e = a0 + (a1 - a0) * (i + 1) / n;
                if (r0 <= 0.01)
                {
                    var (bb, p0, p1, p2, o) = (B, At(0, 0, depth), At(s, r1, depth), At(e, r1, depth), Out);
                    bb.With(rgb, gloss, () => bb.Tri(p0, p1, p2, o));
                }
                else B.Quad(At(s, r0, depth), At(s, r1, depth), At(e, r1, depth), At(e, r0, depth), Out, rgb, gloss);
            }
        }

        public void Disc(double r, double depth, int rgb, int gloss = 60) => Sector(0, r, 0, Math.PI * 2, depth, rgb, gloss);
        public void Ring(double r0, double r1, double depth, int rgb, int gloss = 60) => Sector(r0, r1, 0, Math.PI * 2, depth, rgb, gloss);

        // Revolve a sloping or cylindrical section of the rim. An inner
        // wall faces the axle, an outer wall faces away from it.
        public void Turn(double r0, double d0, double r1, double d1, int rgb, int gloss)
        {
            double dr = r1 - r0, dd = d1 - d0;
            double length = Math.Sqrt(dr * dr + dd * dd);
            if (length < 1e-6) return;
            for (int i = 0; i <= Segments; i++)
            {
                double a = Math.Tau * i / Segments;
                var radial = Vec(Math.Cos(a), 0, Math.Sin(a));
                var normal = (Out * dr - radial * dd) * (1 / length);
                B.StripPair(_centre + radial * r0 + Out * d0, _centre + radial * r1 + Out * d1,
                    normal, rgb, gloss, i == 0);
            }
        }

        /// <summary>A spoke from radius r0 to r1 centred on angle a, with angular half-widths w0 and w1, twisted by twist radians at the tip.</summary>
        public void Spoke(double a, double r0, double r1, double w0, double w1, double depth, int rgb, int gloss, double twist = 0, int steps = 1, bool bevel = true)
        {
            if (bevel) steps = Math.Max(steps, 3);
            double r = Radius, lip = Flange;
            // The spoke face rises from the recessed lug seat, crests cleanly inside
            // the outer flange lip (never protruding past it) and folds back into the barrel.
            double Face(double radius) => depth + lip * (.36 * Smooth((radius / r - .21) / .52)
                - .18 * Smooth((radius / r - .72) / .18));
            for (int i = 0; i < steps; i++)
            {
                double t0 = (double)i / steps, t1 = (double)(i + 1) / steps;
                double ra = r0 + (r1 - r0) * t0, rb = r0 + (r1 - r0) * t1;
                double ca = a + twist * t0, cb = a + twist * t1;
                double wa = (w0 + (w1 - w0) * t0) * r0 / Math.Max(.3, ra);
                double wb = (w0 + (w1 - w0) * t1) * r0 / Math.Max(.3, rb);
                if (!bevel)
                {
                    B.Quad(At(ca - wa, ra, depth), At(cb - wb, rb, depth), At(cb + wb, rb, depth), At(ca + wa, ra, depth), Out, rgb, gloss);
                    continue;
                }
                double da = Face(ra), db = Face(rb);
                double sa = Math.Min(wa * ra * .38, lip * .25), sb = Math.Min(wb * rb * .38, lip * .25);
                var ridgeA = At(ca, ra, da + sa * .62);
                var ridgeB = At(cb, rb, db + sb * .62);
                for (int side = -1; side <= 1; side += 2)
                {
                    var an = At(ca + side * wa * .58, ra, da);
                    var bn = At(cb + side * wb * .58, rb, db);
                    var edgeA = At(ca + side * wa, ra, da - sa);
                    var edgeB = At(cb + side * wb, rb, db - sb);
                    B.Quad(ridgeA, ridgeB, bn, an, Out, rgb, gloss);
                    B.Quad(an, bn, edgeB, edgeA, Out, Shade(rgb, .6), gloss);
                    var hint = Vec(-Math.Sin(ca) * side, 0, Math.Cos(ca) * side);
                    B.Quad(edgeA, edgeB, At(cb + side * wb, rb, db - lip * .32),
                        At(ca + side * wa, ra, da - lip * .32), hint, Shade(rgb, .34), 45);
                }
            }
        }

        /// <summary>A round hole: a small dark disc on a solid face.</summary>
        public void Hole(double a, double radius, double size, double depth, int rgb, int sides = 10)
        {
            var pts = new V3[sides];
            double cx = Math.Cos(a) * radius, cz = Math.Sin(a) * radius;
            for (int i = 0; i < pts.Length; i++)
            {
                double t = Math.PI * 2 * i / pts.Length;
                pts[i] = Local(cx + Math.Cos(t) * size, depth, cz + Math.Sin(t) * size);
            }
            var (bb, o) = (B, Out);
            bb.With(rgb, 20, () => bb.Poly(pts, o));
        }
    }

    private static void Sidewall(Corner w, int style, double rim, double tyre)
    {
        // Reach right out to the tyre shoulder and keep a usable band even on low-profile plus-size rims and
        // restored cars whose original rims were already large, so lettering is never buried under the rim face.
        double outer = tyre * 0.995, inner = Math.Min(rim, outer - 0.10), wall = outer - inner, d = 0.12;
        if (wall <= 0.06) return;
        double band0 = inner + wall * 0.15, band1 = inner + wall * 0.82;
        switch (style)
        {
            case 1:
            case 5: // raised letters: subtle blocks around the middle of the sidewall
                int ink = style == 1 ? 0x9fa19d : 0x8e8162;
                for (int i = 0; i < 2; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        double a = (i == 0 ? Math.PI * 0.72 : Math.PI * 1.72) + (k - 1) * 0.115;
                        w.Sector(band0, band1, a - 0.026, a + 0.026, d, ink, 20);
                    }
                break;
            case 2: w.Ring(inner + wall * 0.18, inner + wall * 0.56, d, 0xb5b3ac, 20); break;
            case 3: w.Ring(inner + wall * 0.34, inner + wall * 0.56, d, 0x932226, 20); break;
            case 4: w.Ring(inner + wall * 0.34, inner + wall * 0.56, d, 0x1d407c, 20); break;
        }
    }

    private static void Rim(Corner w, int family, double r, double cover, int rgb, int caliper, bool chrome, WheelTrim trim, double width)
    {
        int gloss = chrome ? 183 : 112, dark = 0x15171b, shade = Shade(rgb, 0.78);
        var (lip, lipGloss, lipInner) = LipLook(trim, rgb);
        double face = w.Flange, spoke = face * (family is 9 or 10 ? .36 : .44);
        // Hide the stock rim, then the brake, then the face. A dark bowl behind the spokes keeps the
        // negative space reading clearly from a distance so the wheel never flattens into a grey disc.
        w.Disc(cover, 0.06, dark, 10);
        Rotor(w, r, trim.Rotor);
        if (caliper >= 0) Caliper(w, r, caliper);
        w.Turn(r * .72, .065, r * .84, .07, 0x0c0f14, 10);
        w.Turn(r * .84, .07, r * .86, face * .74, Shade(rgb, .32), 72);
        w.Turn(r, face * .81, r, .025 - width * .9, Shade(rgb, .38), 55);
        double hub = r * 0.24;
        int bright = Shade(rgb, chrome ? 1.45 : 1.62);
        switch (family)
        {
            case 1: Spokes(w, 5, r, 0.26, 0.15, 0, spoke, bright, gloss); break;
            case 2: Spokes(w, 6, r, 0.20, 0.14, 0, spoke, bright, gloss); break;
            case 3: Spokes(w, 10, r, 0.11, 0.10, 0, spoke, bright, gloss); break;
            case 4:
                for (int i = 0; i < 5; i++)
                {
                    double a = Math.Tau * i / 5;
                    w.Spoke(a - .155, hub, r * 0.9, .15, .135, spoke, bright, gloss);
                    w.Spoke(a + .155, hub, r * 0.9, .15, .135, spoke, bright, gloss);
                }
                break;
            case 5:
                for (int i = 0; i < 5; i++)
                {
                    double a = Math.PI * 2 * i / 5;
                    w.Spoke(a, hub, r * 0.55, .35, .195, spoke, bright, gloss);
                    w.Spoke(a - 0.08, r * 0.55, r * 0.9, .092, .074, spoke, bright, gloss, -0.22);
                    w.Spoke(a + 0.08, r * 0.55, r * 0.9, .092, .074, spoke, bright, gloss, 0.22);
                }
                break;
            case 6:
                for (int i = 0; i < 12; i++)
                {
                    double a = Math.Tau * i / 12;
                    w.Spoke(a, hub, r * 0.9, .102, .091, spoke, bright, gloss, 0.5, 3);
                    w.Spoke(a, hub, r * 0.9, .102, .091, spoke + 0.02, Shade(bright, 0.82), gloss, -0.5, 3);
                }
                break;
            case 7: Spokes(w, 12, r, 0.13, 0.13, 0, spoke, bright, gloss); break;
            case 8:
                // Turbofan: dark recessed bowl with a thin bright rim and nine swept turbine vanes.
                w.Ring(r * 0.80, r * 0.92, face - 0.06, Shade(rgb, 0.82), gloss);
                Spokes(w, 9, r, 0.17, 0.10, 0.55, spoke, bright, gloss, 2);
                w.Ring(r * 0.20, r * 0.30, spoke + 0.04, bright, gloss);
                break;
            case 9:
            case 10:
                // A stepped dish with fasteners on the deeper two-piece rim.
                double seat = family == 9 ? .8 : .74;
                w.Turn(r * seat, .10, r * seat, face * .78, Shade(rgb, .55), gloss);
                w.Turn(r * seat, face * .78, r * .86, face * .74, shade, gloss);
                Spokes(w, 5, r * (seat + .035) / .9, .21, .14, 0, spoke, bright, gloss);
                if (family == 10)
                    for (int i = 0; i < 20; i++)
                        w.Hole(i * Math.Tau / 20, r * .8, r * .019, face * .8, 0xd2d6d8, 6);
                break;
            case 11:
                // Monoblock: six sculpted spokes over a dark recessed bowl.
                w.Ring(r * 0.80, r * 0.93, face - 0.05, Shade(rgb, 0.88), gloss);
                Spokes(w, 6, r * 0.92, 0.30, 0.17, 0, spoke, bright, gloss);
                break;
            case 12: Spokes(w, 8, r, 0.13, 0.10, 0.55, spoke, bright, gloss, 4); break;
            case 13:
                // Stamped steel wheel. Leave open windows between the ribs.
                w.Turn(hub, spoke, r * .39, spoke + .16 * face, bright, gloss);
                w.Turn(r * .39, spoke + .16 * face, r * .48, spoke + .11 * face, rgb, gloss);
                for (int i = 0; i < 10; i++)
                    w.Spoke(i * Math.Tau / 10, r * .45, r * .78, .175, .24, spoke - .08 * face, Shade(rgb, 1.22), gloss);
                w.Turn(r * .72, face * .94, r * .8, face * .56, shade, gloss);
                w.Turn(r * .8, face * .56, r * .86, face * .74, rgb, gloss);
                break;
            case 14:
                w.Ring(r * 0.84, r * 0.94, face - 0.04, Shade(rgb, 0.88), gloss);
                for (int i = 0; i < 18; i++)
                {
                    double a = Math.Tau * i / 18;
                    w.Spoke(a, hub * 0.7, r * 0.88, .093, .081, spoke, bright, gloss, i % 2 == 0 ? 0.35 : -0.35, 2);
                }
                w.Disc(hub * 0.9, spoke + 0.05, Shade(bright, 1.05), 130);
                break;
            case 15:
                // Rally: eight-spoke competition wheel over a dark bowl with a polished outer ring.
                w.Ring(r * 0.84, r * 0.95, face - 0.04, Shade(rgb, 0.88), gloss);
                Spokes(w, 8, r, 0.22, 0.14, 0, spoke, bright, gloss);
                w.Ring(r * 0.22, r * 0.32, spoke + 0.03, bright, gloss);
                break;
            case 16: Spokes(w, 3, r, .165, .12, .12, spoke, bright, gloss); break;
        }
        // Rolled inner shoulder, diamond-cut face and outer bead.
        w.Turn(r * .86, face * .74, r * lipInner, face, Shade(lip, 1.18), lipGloss);
        w.Turn(r * lipInner, face, r * .956, face * 1.015, Shade(lip, 1.46), lipGloss);
        w.Turn(r * .956, face * 1.015, r, face * .81, Shade(lip, .92), lipGloss);
        w.Turn(hub, .15, hub, spoke + .08, Shade(rgb, .48), 60);
        CenterCap(w, r, hub, spoke, shade, rgb, gloss, trim);
        Spinner(w, hub, spoke, rgb, trim);
    }

    private static void Spokes(Corner w, int n, double r, double rootWidth, double tipWidth, double twist, double depth, int rgb, int gloss, int steps = 1)
    {
        double hub = r * 0.24;
        for (int i = 0; i < n; i++)
            w.Spoke(Math.PI * 2 * i / n + Math.PI / 2, hub, r * 0.9, rootWidth * 12 / n, tipWidth * 12 / n, depth, rgb, gloss, twist, steps);
    }
}
