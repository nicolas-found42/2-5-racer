using System.Runtime.CompilerServices;
using Racer.Core;
using static Racer.Core.Mathx;

namespace Racer.Game.Render.World3D;

/// <summary>
/// True 3D perspective CAR3 triangle rasterizer writing directly into <see cref="Raster3D"/>'s unified
/// color + depth buffer. Supports real-time 3D spinning wheels (4 independent corners) and front-wheel
/// steering around each corner's measured CarFit axle hub, reusing CarMeshData vertices/normals/atlas/palette.
/// </summary>
public sealed class CarRaster3D
{
    private float[] _camVerts = [];
    private readonly byte[] _tmpPx = new byte[4];
    private const int Stride = 12;

    /// <summary>Cached per-mesh wheel vertex classification (0=body, 1=RL, 2=RR, 3=FL, 4=FR) and axle hubs.</summary>
    private sealed class WheelRig
    {
        public readonly byte[] Corner; // 0=body, 1=RL, 2=RR, 3=FL, 4=FR
        public readonly double[] HubX = new double[5];
        public readonly double[] HubY = new double[5];
        public readonly double[] HubZ = new double[5];
        public readonly bool HasWheels;

        public WheelRig(CarModel m, CarMeshData mesh, CarFit? fit)
        {
            var v = mesh.Vertices;
            int nVerts = v.Length / 13;
            Corner = new byte[nVerts];
            if (fit == null) return;

            double pad = (m.Sx - m.Spec.Sx) * 0.5;
            var cand = new byte[nVerts];
            int tagged = 0;

            if (fit.IsBike && fit.R > 0.5)
            {
                // Motorcycles: inline rear (corner 1) and steerable front (corner 3) wheels centered on fit.Yc.
                // Keep lateral band strictly inside the tire/rim center so outer fork lowers & brake calipers never spin with the tire.
                HubX[1] = fit.Wr + pad; HubY[1] = fit.Yc + pad; HubZ[1] = fit.R;
                HubX[3] = fit.Wf + pad; HubY[3] = fit.Yc + pad; HubZ[3] = fit.R;
                double rLim = fit.R + 0.15;
                double latLim = Math.Min(1.55, Math.Max(0.9, fit.Hw * 0.25));
                for (int vi = 0, i = 0; vi < nVerts; vi++, i += 13)
                {
                    int flags = (int)v[i + 9];
                    if ((flags & (128 | 256)) != 0) continue; // skip painted fairings & aftermarket parts
                    double vx = v[i] - pad, vy = v[i + 1] - pad, vz = v[i + 2];
                    if (vz > fit.R * 2.02 || Math.Abs(vy - fit.Yc) > latLim) continue;
                    double dz = vz - fit.R;
                    double drx = vx - fit.Wr, dfx = vx - fit.Wf;
                    if (drx * drx + dz * dz <= rLim * rLim) { cand[vi] = 1; tagged++; }
                    else if (dfx * dfx + dz * dz <= rLim * rLim) { cand[vi] = 3; tagged++; }
                }
            }
            else if (fit.HasWheels)
            {
                var rear = fit.WheelAt(0);
                var front = fit.WheelAt(1);
                if (rear == null || front == null) return;

                var rw = rear.Value;
                var fw = front.Value;
                var rm = CarKit.MeasureWheel(mesh, rw, pad);
                var fm = CarKit.MeasureWheel(mesh, fw, pad);
                double midX = 0.5 * (rm.X + fm.X);

                // Detect any aftermarket stance push/width offset from WheelMaterial vertices so widened builds stay 100% tagged
                Span<double> extraOutY = stackalloc double[2];
                for (int vi = 0, i = 0; vi < nVerts; vi++, i += 13)
                {
                    if (((int)v[i + 9] & CarKit.WheelMaterial) == 0) continue;
                    double vx = v[i] - pad, vy = v[i + 1] - pad;
                    int axle = vx >= midX ? 1 : 0;
                    var w = axle == 0 ? rw : fw;
                    double over = Math.Abs(vy - w.CenterY) - w.Face;
                    if (over > extraOutY[axle]) extraOutY[axle] = over;
                }
                extraOutY[0] = Math.Clamp(extraOutY[0], 0, 6.0);
                extraOutY[1] = Math.Clamp(extraOutY[1], 0, 6.0);

                // Tag all aftermarket WheelMaterial vertices immediately by quadrant
                for (int vi = 0, i = 0; vi < nVerts; vi++, i += 13)
                {
                    if (((int)v[i + 9] & CarKit.WheelMaterial) == 0) continue;
                    double vx = v[i] - pad, vy = v[i + 1] - pad;
                    bool isFront = vx >= midX;
                    var w = isFront ? fw : rw;
                    bool isRight = vy >= w.CenterY;
                    cand[vi] = (byte)(isFront ? (isRight ? 4 : 3) : (isRight ? 2 : 1));
                    tagged++;
                }

                // Step 1: Union-Find over stock mesh triangles so entire discrete tire/rim components stay 100% intact
                // (prevents partial inner-tread drops & warping when steering on slightly off-center CarFit hubs!).
                var parent = new int[nVerts];
                for (int vi = 0; vi < nVerts; vi++) parent[vi] = vi;
                static int Find(int[] p, int x)
                {
                    while (p[x] != x) { p[x] = p[p[x]]; x = p[x]; }
                    return x;
                }
                var indices0 = mesh.Indices;
                for (int tri = 0; tri < indices0.Length; tri += 3)
                {
                    int ia = indices0[tri], ib = indices0[tri + 1], id = indices0[tri + 2];
                    if ((((int)v[ia * 13 + 9] | (int)v[ib * 13 + 9] | (int)v[id * 13 + 9]) & CarKit.WheelMaterial) != 0) continue;
                    int ra = Find(parent, ia), rb = Find(parent, ib), rd = Find(parent, id);
                    if (ra != rb) parent[rb] = ra;
                    ra = Find(parent, ia);
                    if (ra != rd) parent[rd] = ra;
                }

                // Measure bounding box, circular wheel radius, and flags of each connected component
                var cMinX = new double[nVerts]; var cMaxX = new double[nVerts];
                var cMinY = new double[nVerts]; var cMaxY = new double[nVerts];
                var cMinZ = new double[nVerts]; var cMaxZ = new double[nVerts];
                var cMaxR2Front = new double[nVerts]; var cMaxR2Rear = new double[nVerts];
                var cFlags = new int[nVerts]; var cCnt = new int[nVerts];
                Array.Fill(cMinX, 1e9); Array.Fill(cMaxX, -1e9);
                Array.Fill(cMinY, 1e9); Array.Fill(cMaxY, -1e9);
                Array.Fill(cMinZ, 1e9); Array.Fill(cMaxZ, -1e9);
                for (int vi = 0, i = 0; vi < nVerts; vi++, i += 13)
                {
                    int fl = (int)v[i + 9];
                    if ((fl & CarKit.WheelMaterial) != 0) continue;
                    int root = Find(parent, vi);
                    double vx = v[i] - pad, vy = v[i + 1] - pad, vz = v[i + 2];
                    if (vx < cMinX[root]) cMinX[root] = vx;
                    if (vx > cMaxX[root]) cMaxX[root] = vx;
                    if (vy < cMinY[root]) cMinY[root] = vy;
                    if (vy > cMaxY[root]) cMaxY[root] = vy;
                    if (vz < cMinZ[root]) cMinZ[root] = vz;
                    if (vz > cMaxZ[root]) cMaxZ[root] = vz;
                    double r2f = (vx - fm.X) * (vx - fm.X) + (vz - fm.Z) * (vz - fm.Z);
                    double r2r = (vx - rm.X) * (vx - rm.X) + (vz - rm.Z) * (vz - rm.Z);
                    if (r2f > cMaxR2Front[root]) cMaxR2Front[root] = r2f;
                    if (r2r > cMaxR2Rear[root]) cMaxR2Rear[root] = r2r;
                    cFlags[root] |= fl;
                    cCnt[root]++;
                }

                // Classify any discrete component whose entire geometry fits strictly inside one corner's circular wheel cylinder
                // centered on the measured axle hub (circular check guarantees upper-corner headlight/bumper/arch pieces can NEVER be grabbed!).
                var compCorner = new byte[nVerts];
                Span<int> stockByCorner = stackalloc int[5];
                for (int root = 0; root < nVerts; root++)
                {
                    if (cCnt[root] == 0 || (cFlags[root] & 256) != 0) continue;
                    double cxm = 0.5 * (cMinX[root] + cMaxX[root]);
                    int axle = cxm >= midX ? 1 : 0;
                    var w = axle == 0 ? rw : fw;
                    var mw = axle == 0 ? rm : fm;
                    bool paintable = (cFlags[root] & 128) != 0;
                    double wheelR = mw.FromTire ? mw.R : w.R;
                    double rLimit = paintable ? Math.Max(0.5, wheelR - 0.55) : (mw.FromTire ? wheelR + 0.65 : w.R + 1.15);
                    double maxR2 = axle == 1 ? cMaxR2Front[root] : cMaxR2Rear[root];
                    if (maxR2 > rLimit * rLimit) continue;
                    if (cMinZ[root] < -0.6) continue;
                    // Reject components crossing the car centerline or extending outside the tyre's lateral band (e.g., wheel-well arch liners).
                    // Discrete stock spoke/hubcap components strictly inside the rim circle can safely extend up to Face + 1.45
                    // (e.g. deep-dish/knock-off classic wheels like mc3_vp_corvette_68 and belair_55) without ever touching fender arch liners.
                    double innerLim = w.Inner <= 1.2 ? -0.1 : Math.Min(w.Inner - 2.6, mw.Inner - 0.6);
                    double rimLim = mw.FromTire
                        ? Math.Min(wheelR * 0.94, Math.Max(w.Rim + 0.6, wheelR * 0.90))
                        : Math.Max(w.Rim + 0.6, wheelR * 0.90);
                    bool insideRim = !paintable && maxR2 <= rimLim * rimLim;
                    double outerPad = paintable ? 0.25 : insideRim ? 1.45 : 0.45;
                    double outerLim = w.Face + extraOutY[axle] + outerPad;
                    bool allRight = cMinY[root] >= w.CenterY + innerLim && cMaxY[root] <= w.CenterY + outerLim;
                    bool allLeft = cMaxY[root] <= w.CenterY - innerLim && cMinY[root] >= w.CenterY - outerLim;
                    if (!allRight && !allLeft) continue;
                    byte corner = (byte)(axle == 1 ? (allRight ? 4 : 3) : (allRight ? 2 : 1));
                    compCorner[root] = corner;
                    stockByCorner[corner] += cCnt[root];
                }

                // Apply whole-component wheel tags
                for (int vi = 0; vi < nVerts; vi++)
                {
                    if (cand[vi] != 0) continue;
                    byte c = compCorner[Find(parent, vi)];
                    if (c != 0) { cand[vi] = c; tagged++; }
                }

                // Fallback for welded-mesh cars (where tires share triangles with the body shell) on any corner without discrete wheel components
                bool anyWelded = stockByCorner[1] < 8 || stockByCorner[2] < 8 || stockByCorner[3] < 8 || stockByCorner[4] < 8;
                if (anyWelded)
                {
                    for (int vi = 0, i = 0; vi < nVerts; vi++, i += 13)
                    {
                        if (cand[vi] != 0) continue;
                        int flags = (int)v[i + 9];
                        if ((flags & (256 | CarKit.WheelMaterial)) != 0) continue;
                        double vx = v[i] - pad, vy = v[i + 1] - pad, vz = v[i + 2];
                        int axle = vx >= midX ? 1 : 0;
                        var w = axle == 0 ? rw : fw;
                        var mw = axle == 0 ? rm : fm;
                        bool isRight = vy >= w.CenterY;
                        int c = axle == 1 ? (isRight ? 4 : 3) : (isRight ? 2 : 1);
                        if (stockByCorner[c] >= 8) continue;
                        bool paintable = (flags & 128) != 0;
                        double ay = Math.Abs(vy - w.CenterY);
                        double innerLim = w.Inner <= 1.2 ? -0.1 : Math.Min(w.Inner - 2.6, mw.Inner - 0.6);
                        if (ay <= innerLim || ay > w.Face + extraOutY[axle] + 0.45) continue;
                        double dx = vx - mw.X, dz = vz - mw.Z;
                        double wheelR = mw.FromTire ? mw.R : w.R;
                        double rLimit = paintable ? Math.Max(0.5, wheelR - 0.65) : wheelR + 0.65;
                        if (dx * dx + dz * dz <= rLimit * rLimit)
                        {
                            cand[vi] = (byte)c;
                            tagged++;
                        }
                    }
                }

                // Default hubs (refined below from actual tagged stock tire bounds!)
                double rearMidY = 0.5 * (rw.Inner + rw.Face);
                double frontMidY = 0.5 * (fw.Inner + fw.Face);
                HubX[1] = rw.X + pad; HubY[1] = rw.CenterY + pad - rearMidY; HubZ[1] = rw.Z;
                HubX[2] = rw.X + pad; HubY[2] = rw.CenterY + pad + rearMidY; HubZ[2] = rw.Z;
                HubX[3] = fw.X + pad; HubY[3] = fw.CenterY + pad - frontMidY; HubZ[3] = fw.Z;
                HubX[4] = fw.X + pad; HubY[4] = fw.CenterY + pad + frontMidY; HubZ[4] = fw.Z;
            }

            if (tagged == 0) return;

            // Pass 2: strict triangle-consistency guard — any stock triangle bridging wheel & body is pinned
            // identically on all 3 vertices so zero chord-stretching artifacts can EVER occur at 90/180 deg spin!
            var indices = mesh.Indices;
            for (int pass = 0; pass < 3; pass++)
            {
                bool changed = false;
                for (int tri = 0; tri < indices.Length; tri += 3)
                {
                    int ia = indices[tri], ib = indices[tri + 1], id = indices[tri + 2];
                    int fa = (int)v[ia * 13 + 9];
                    if ((fa & CarKit.WheelMaterial) != 0) continue;
                    byte ca = cand[ia], cb = cand[ib], cd = cand[id];
                    if (ca == cb && cb == cd) continue;
                    if (ca == 0 || cb == 0 || cd == 0)
                    {
                        if (ca != 0) { cand[ia] = 0; changed = true; }
                        if (cb != 0) { cand[ib] = 0; changed = true; }
                        if (cd != 0) { cand[id] = 0; changed = true; }
                    }
                }
                if (!changed) break;
            }

            // Share the exact same concentric center between CarKit.BuildWheels and WheelRig animation:
            // use CarKit.WheelCenter for stock tyres (and exact aftermarket WheelMaterial circle bounds when fitted),
            // and refine HubY from actual tagged stock tyre lateral span so steering pivots dead-center on the contact patch.
            Span<double> tMinY = [1e9, 1e9, 1e9, 1e9, 1e9], tMaxY = [-1e9, -1e9, -1e9, -1e9, -1e9];
            Span<int> tCnt = stackalloc int[5];
            Span<double> amMinX = [1e9, 1e9, 1e9, 1e9, 1e9], amMaxX = [-1e9, -1e9, -1e9, -1e9, -1e9];
            Span<double> amMinZ = [1e9, 1e9, 1e9, 1e9, 1e9], amMaxZ = [-1e9, -1e9, -1e9, -1e9, -1e9];
            Span<int> amCnt = stackalloc int[5];
            int kept = 0;
            for (int vi = 0, i = 0; vi < nVerts; vi++, i += 13)
            {
                byte c = cand[vi];
                if (c != 0)
                {
                    Corner[vi] = c;
                    kept++;
                    if (!fit.IsBike)
                    {
                        bool isAftermarket = ((int)v[i + 9] & CarKit.WheelMaterial) != 0;
                        if (isAftermarket)
                        {
                            double x = v[i], z = v[i + 2];
                            if (x < amMinX[c]) amMinX[c] = x;
                            if (x > amMaxX[c]) amMaxX[c] = x;
                            if (z < amMinZ[c]) amMinZ[c] = z;
                            if (z > amMaxZ[c]) amMaxZ[c] = z;
                            amCnt[c]++;
                        }
                        else
                        {
                            double y = v[i + 1];
                            if (y < tMinY[c]) tMinY[c] = y;
                            if (y > tMaxY[c]) tMaxY[c] = y;
                            tCnt[c]++;
                        }
                    }
                }
            }
            if (!fit.IsBike && fit.HasWheels && fit.WheelAt(0) is { } rw0 && fit.WheelAt(1) is { } fw0)
            {
                var (rx0, rz0) = CarKit.WheelCenter(mesh, rw0, pad);
                var (fx0, fz0) = CarKit.WheelCenter(mesh, fw0, pad);
                for (int c = 1; c <= 4; c++)
                {
                    var w = c >= 3 ? fw0 : rw0;
                    if (amCnt[c] >= 24)
                    {
                        HubX[c] = 0.5 * (amMinX[c] + amMaxX[c]);
                        HubZ[c] = 0.5 * (amMinZ[c] + amMaxZ[c]);
                    }
                    else
                    {
                        HubX[c] = (c >= 3 ? fx0 : rx0) + pad;
                        HubZ[c] = c >= 3 ? fz0 : rz0;
                    }
                    if (tCnt[c] >= 16 && tMaxY[c] - tMinY[c] >= Math.Max(1.0, (w.Face - w.Inner) * 0.55))
                        HubY[c] = 0.5 * (tMinY[c] + tMaxY[c]);
                }
            }
            HasWheels = kept > 0;
        }
    }

    private static readonly ConditionalWeakTable<CarMeshData, WheelRig> RigCache = [];

    private static WheelRig GetRig(CarModel m, CarMeshData mesh, CarFit? fit)
    {
        if (RigCache.TryGetValue(mesh, out var rig)) return rig;
        rig = new WheelRig(m, mesh, fit);
        RigCache.AddOrUpdate(mesh, rig);
        return rig;
    }

    internal static (byte[] Corner, double[] HubX, double[] HubY, double[] HubZ) InspectWheelRig(CarModel m, CarMeshData mesh, CarFit? fit)
    {
        var rig = GetRig(m, mesh, fit);
        return (rig.Corner, rig.HubX, rig.HubY, rig.HubZ);
    }

    public void DrawCar(
        Raster3D r, ChaseCam3D cam,
        CarModel m, CarMeshData mesh,
        double worldX, double worldY, double worldZ,
        double heading, double pitch, double roll,
        double shadowPitch, double shadowRoll,
        bool hasUnderglow, int neonColor, double time,
        double dark = 0.22, double streetSheen = 0.55,
        ReadOnlySpan<double> wheelSpin = default, double wheelSteer = 0.0)
    {
        // Frustum/distance cull before touching 5k-19k vertices
        cam.WorldToCam(worldX, worldY, worldZ + m.Sz * m.WorldScale * 0.5, out float ccx, out _, out float ccz);
        if (ccz < 2f || ccz > 2600f) return;
        if (MathF.Abs(ccx) > ccz * (float)cam.TanHalfX + 45f) return;

        // 1. Perspective-correct terrain-aligned grounded contact shadow + neon underglow directly on road plane beneath car
        DrawGroundShadowAndUnderglow(r, cam, m, worldX, worldY, worldZ + 0.14, heading, shadowPitch, shadowRoll, hasUnderglow, neonColor, time);

        // 2. Project all CAR3 vertices into true 3D perspective screen space (with per-wheel 3D spin + front steering!)
        var v = mesh.Vertices;
        int nVerts = v.Length / 13;
        if (_camVerts.Length < nVerts * Stride) _camVerts = new float[nVerts * Stride];
        var pr = _camVerts;

        double ws = m.WorldScale;
        double ca = Math.Cos(heading), sa = Math.Sin(heading);
        double cp = Math.Cos(pitch), sp = Math.Sin(pitch);
        double cr = Math.Cos(roll), sr = Math.Sin(roll);
        double halfX = m.Sx * 0.5, halfY = m.Sy * 0.5;
        float invTx = (float)(0.5 * r.W / cam.TanHalfX);
        float invTy = (float)(0.5 * r.H / cam.TanHalfY);
        float halfW = r.W * 0.5f, halfH = r.H * 0.5f;

        var fit = CarFit.For(m.Spec.Id);
        var front = fit?.WheelAt(1);
        var rear = fit?.WheelAt(0);
        double pad = (m.Sx - m.Spec.Sx) * 0.5;

        // Precompute per-corner spin & front-steer trig for 3D wheel animation
        var rig = GetRig(m, mesh, fit);
        bool animateWheels = rig.HasWheels && (wheelSpin.Length >= 4 || Math.Abs(wheelSteer) > 1e-4);
        Span<double> spinCos = stackalloc double[5];
        Span<double> spinSin = stackalloc double[5];
        if (animateWheels)
        {
            for (int c = 1; c <= 4; c++)
            {
                double ang = wheelSpin.Length >= 4 ? wheelSpin[c - 1] : 0.0;
                spinCos[c] = Math.Cos(ang);
                spinSin[c] = Math.Sin(ang);
            }
        }
        double stCos = Math.Cos(wheelSteer), stSin = Math.Sin(wheelSteer);
        bool hasSteer = Math.Abs(wheelSteer) > 1e-4;

        // Sun/streetlamp directional light in world space (warm sunset/midnight overhead)
        const double lxDir = 0.42, lyDir = -0.36, lzDir = 0.83;

        for (int vi = 0, i = 0, p = 0; vi < nVerts; vi++, i += 13, p += Stride)
        {
            double mx = v[i], my = v[i + 1], mz = v[i + 2];
            double n0x = v[i + 10], n0y = v[i + 11], n0z = v[i + 12];

            if (animateWheels)
            {
                byte corner = rig.Corner[vi];
                if (corner != 0)
                {
                    // 1. Spin around axle Y-axis (+spin rolls top of tire forward toward +X!)
                    double hx = rig.HubX[corner], hy = rig.HubY[corner], hz = rig.HubZ[corner];
                    double rdx = mx - hx, rdy = my - hy, rdz = mz - hz;
                    double cs = spinCos[corner], sn = spinSin[corner];
                    double sx = rdx * cs + rdz * sn;
                    double sz = -rdx * sn + rdz * cs;
                    double sy = rdy;

                    double nsx = n0x * cs + n0z * sn;
                    double nsz = -n0x * sn + n0z * cs;
                    double nsy = n0y;

                    // 2. Steer front wheels (3=FL, 4=FR) around vertical kingpin Z-axis (+steer turns nose right +Y!)
                    if (corner >= 3 && hasSteer)
                    {
                        double tx = sx * stCos - sy * stSin;
                        double ty = sx * stSin + sy * stCos;
                        sx = tx; sy = ty;

                        double ntx = nsx * stCos - nsy * stSin;
                        double nty = nsx * stSin + nsy * stCos;
                        nsx = ntx; nsy = nty;
                    }

                    mx = hx + sx; my = hy + sy; mz = hz + sz;
                    n0x = nsx; n0y = nsy; n0z = nsz;
                }
            }

            double lx0 = (mx - halfX) * ws;
            double ly0 = (my - halfY) * ws;
            double lz0 = mz * ws;

            // True 3D pitch (X-Z) and roll (Y-Z) rotation before heading yaw
            double px = lx0 * cp + lz0 * sp;
            double pz1 = -lx0 * sp + lz0 * cp;
            double py = ly0 * cr + pz1 * sr;
            double pz = -ly0 * sr + pz1 * cr;

            double wx = worldX + px * ca - py * sa;
            double wy = worldY + px * sa + py * ca;
            double wz = worldZ + pz;

            cam.WorldToCam(wx, wy, wz, out float cx, out float cy, out float cz);
            pr[p + 9] = cz;
            if (cz < 2.0f) continue;

            float iz = 1f / cz;
            pr[p] = halfW + cx * iz * invTx;
            pr[p + 1] = halfH - cy * iz * invTy;
            pr[p + 2] = iz;

            // Rotate normal through the exact same 3D pitch -> roll -> heading transform
            double npx = n0x * cp + n0z * sp;
            double npz1 = -n0x * sp + n0z * cp;
            double npy = n0y * cr + npz1 * sr;
            double npz = -n0y * sr + npz1 * cr;
            double nx = npx * ca - npy * sa;
            double ny = npx * sa + npy * ca;
            double nz = npz;

            // View vector from vertex toward camera eye
            double ex = cam.EyeX - wx, ey = cam.EyeY - wy, ez = cam.EyeZ - wz;
            double el = Math.Sqrt(ex * ex + ey * ey + ez * ez);
            if (el > 1e-5) { ex /= el; ey /= el; ez /= el; }

            double ndotl = Math.Max(0, nx * lxDir + ny * lyDir + nz * lzDir);
            double eye = nx * ex + ny * ey + nz * ez;
            // Reflection vector Z for horizon & streetlamp overhead sheen
            double refZ = 2.0 * eye * nz - ez;
            double horizon = Clamp((refZ + 0.18) / 0.65, 0, 1);
            double sky = horizon * horizon * (3.0 - 2.0 * horizon);
            double halfVec = Math.Max(0, nx * (lxDir + ex) + ny * (lyDir + ey) + nz * (lzDir + ez));
            double spec = Math.Pow(Clamp(halfVec * 0.55, 0, 1), 24.0);

            double light = 0.72 + 0.38 * ndotl;
            double gloss = (v[i + 8] / 255.0) * (44.0 * spec + 10.0 * sky) * (1.0 - dark * 0.60);

            int material = (int)v[i + 9];
            bool alloy = (material & CarKit.WheelMaterial) != 0;
            bool factory = false;
            double satin = 0;
            if ((material & 256) == 0 && rear is { } back && front is { } nose)
            {
                double xLoc = v[i] - pad;
                var wheel = xLoc < (back.X + nose.X) * 0.5 ? back : nose;
                double wdx = xLoc - wheel.X, wdz = v[i + 2] - wheel.Z;
                double lat = Math.Abs(v[i + 1] - pad - wheel.CenterY);
                factory = lat > wheel.Inner && lat < wheel.Face + 0.6 && wdx * wdx + wdz * wdz < wheel.Rim * wheel.Rim;
                if (factory)
                {
                    double radial = Math.Sqrt(wdx * wdx + wdz * wdz) / wheel.Rim;
                    double edge = Math.Max(0, 1 - Math.Abs(radial - 0.91) * 9);
                    double rotDz = mz - wheel.Z;
                    satin = (4 + 8 * Math.Max(0, rotDz / wheel.Rim) + 14 * edge) * Math.Max(0, eye);
                }
            }
            if ((alloy || factory) && eye > 0.08)
            {
                double strip = Math.Max(0, 1 - Math.Abs(refZ - 0.44) * 3.5);
                double bounce = Math.Max(0, 1 - Math.Abs(refZ + 0.68) * 5);
                double metal = factory ? 0.36 : Clamp((v[i + 8] - 35) / 85.0, 0, 1);
                light *= (factory ? 1.02 : 0.96) + 0.26 * Math.Max(0, refZ);
                gloss += (1 - dark * 0.75) * (satin + metal * (72 * strip * strip + 38 * bounce * bounce));
            }

            // Glossy overhead streetlamp clearcoat sheen + vertical ambient occlusion gradient
            double heightF = Clamp(mz / Math.Max(1, m.Spec.Sz), 0, 1);
            double sStrip = Math.Max(0, 1 - Math.Abs(refZ - 0.40) * 3.2);
            double rimEdge = Math.Max(0, 1 - Math.Abs(eye)) * Math.Max(0, nz + 0.25);
            double spCoat = Math.Min(1, v[i + 8] / 115.0);
            double fill = 1.0 + streetSheen * (-0.18 + 0.30 * Math.Min(1, 2.0 * heightF) + 0.24 * ndotl);
            double refl = streetSheen * ((16 + 44 * spCoat) * sStrip * sStrip + 36 * rimEdge * rimEdge);
            double fresnel = Math.Pow(1.0 - Math.Clamp(Math.Abs(eye), 0.0, 1.0), 2.2);

            pr[p + 3] = (float)light;
            pr[p + 4] = (float)gloss;
            pr[p + 5] = (float)(sky * (0.28 + 0.72 * fresnel) * (1 - dark * 0.75));
            pr[p + 6] = (float)eye;
            pr[p + 7] = (float)fill;
            pr[p + 8] = (float)refl;
        }

        // 3. Rasterize all CAR3 triangles directly into the shared Z-buffer!
        var indices = mesh.Indices;
        var palette = mesh.Palette;
        var atlas = mesh.Atlas;
        var tint = m.Tint;
        var shade = m.Shade;
        // GT1 imports cut wheel arches out of a single outer skin with no wheel wells behind them (matches CarProjector.cs)
        bool wells = m.Spec.Id.StartsWith("gt_simulation_", StringComparison.Ordinal);
        double neutral = Math.Min(tint[0], Math.Min(tint[1], tint[2]));
        bool pale = tint[3] > 55 && neutral > 0.7;
        double floor = shade == null || pale ? tint[3] : mesh.HasGlass ? 10 : tint[3] * 0.55;
        double neutralCeiling = shade != null && tint[3] < 36 && neutral > 0.8 ? tint[3] * 3.9 : 255;

        var col = r.Color;
        var dep = r.InvDepth;
        int w = r.W, h = r.H;
        var tmpPx = _tmpPx;

        for (int tri = 0; tri < indices.Length; tri += 3)
        {
            int ia = indices[tri], ib = indices[tri + 1], id = indices[tri + 2];
            int pa = ia * Stride, pb = ib * Stride, pd = id * Stride;
            if (pr[pa + 9] < 2f || pr[pb + 9] < 2f || pr[pd + 9] < 2f) continue;

            float ax = pr[pa], ay = pr[pa + 1];
            float bx = pr[pb] - ax, by = pr[pb + 1] - ay;
            float dx = pr[pd] - ax, dy = pr[pd + 1] - ay;
            float det = bx * dy - by * dx;
            if (MathF.Abs(det) < 0.04f) continue;
            float invDet = 1f / det;

            int x0 = Math.Max(0, (int)MathF.Ceiling(ax + MathF.Min(0, MathF.Min(bx, dx)) - 0.5f));
            int y0 = Math.Max(0, (int)MathF.Ceiling(ay + MathF.Min(0, MathF.Min(by, dy)) - 0.5f));
            int x1 = Math.Min(w - 1, (int)MathF.Floor(ax + MathF.Max(0, MathF.Max(bx, dx)) - 0.5f));
            int y1 = Math.Min(h - 1, (int)MathF.Floor(ay + MathF.Max(0, MathF.Max(by, dy)) - 0.5f));
            if (x0 > x1 || y0 > y1) continue;

            int a = ia * 13, b = ib * 13, d = id * 13;
            int flags = (int)v[a + 9], mode = flags & 127;
            bool part = (flags & 256) != 0;
            bool glass = mode == 127;
            bool secondary = shade != null && mode is > 0 and < 127 && Math.Min(tint[0], Math.Min(tint[1], tint[2])) < 0.65;
            bool mayPaint = !glass && ((flags & 128) != 0 || secondary) && (m.Paint != 0 || shade != null);
            bool paintable = (flags & 128) != 0;
            bool textured = mode > 0 && mode < 127;

            float iza = pr[pa + 2], izb = pr[pb + 2], izd = pr[pd + 2];
            float ua = v[a + 3] * iza, ub = v[b + 3] * izb, ud = v[d + 3] * izd;
            float va = v[a + 4] * iza, vb = v[b + 4] * izb, vd = v[d + 4] * izd;

            for (int y = y0; y <= y1; y++)
            {
                bool entered = false;
                float py = y + 0.5f - ay;
                int row = y * w;
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f - ax;
                    float wb = (px * dy - py * dx) * invDet;
                    float wd = (py * bx - px * by) * invDet;
                    float wa = 1f - wb - wd;
                    if (wa < -1e-4f || wb < -1e-4f || wd < -1e-4f)
                    {
                        if (entered) break;
                        continue;
                    }
                    entered = true;

                    float iz = iza * wa + izb * wb + izd * wd;
                    int j = row + x;
                    if (iz <= dep[j]) continue;

                    int texel = 0;
                    if (textured)
                    {
                        float z = 1f / iz;
                        int u = (int)((ua * wa + ub * wb + ud * wd) * z);
                        int tv = (int)((va * wa + vb * wb + vd * wd) * z);
                        texel = atlas[(tv & 1023) * 1024 + (u & 1023)] * 4;
                        if (palette[texel + 3] < mode - 1)
                        {
                            // GT1 wheel-well dark backing recessed slightly inboard of the outer fender skin so arches never look hollow
                            if (wells && mode == 124 && paintable && rear is { } backW && front is { } noseW)
                            {
                                double lx = v[a] * wa + v[b] * wb + v[d] * wd - pad;
                                double lz = v[a + 2] * wa + v[b + 2] * wb + v[d + 2] * wd;
                                var wheel = lx < (backW.X + noseW.X) * 0.5 ? backW : noseW;
                                double ex = lx - wheel.X, ez = lz - wheel.Z;
                                float izWell = iz * 0.962f;
                                if (ex * ex + ez * ez <= wheel.R * wheel.R * 2.25 && izWell > dep[j])
                                {
                                    dep[j] = izWell;
                                    col[j] = 0xFF1A1B20u;
                                }
                            }
                            continue;
                        }
                    }

                    dep[j] = iz;
                    float light = pr[pa + 3] * wa + pr[pb + 3] * wb + pr[pd + 3] * wd;
                    float gloss = pr[pa + 4] * wa + pr[pb + 4] * wb + pr[pd + 4] * wd;
                    float sky = glass ? pr[pa + 5] * wa + pr[pb + 5] * wb + pr[pd + 5] * wd : 0f;
                    float glassDim = glass ? 0.54f : 1.0f;

                    for (int ch = 0; ch < 3; ch++)
                    {
                        int k = 5 + ch;
                        float tn = v[a + k] * wa + v[b + k] * wb + v[d + k] * wd;
                        float val = gloss + sky * (0.045f + 0.048f * ch) * 255f + light * glassDim * tn * (textured ? palette[texel + ch] / 255f : 1f);
                        tmpPx[ch] = Pixels.Clamp8(val);
                    }
                    tmpPx[3] = 255;

                    bool body = false;
                    if (mayPaint)
                    {
                        double mr = textured ? palette[texel] : tmpPx[0];
                        double mg = textured ? palette[texel + 1] : tmpPx[1];
                        double mb = textured ? palette[texel + 2] : tmpPx[2];
                        double max = Math.Max(mr, Math.Max(mg, mb));
                        body = part ? paintable : max > floor && (!textured || max <= neutralCeiling) &&
                            Math.Max(Math.Abs(mr / max - tint[0]), Math.Max(Math.Abs(mg / max - tint[1]),
                                Math.Abs(mb / max - tint[2]))) < (paintable ? 0.36 : 0.26);
                        if (body && shade == null)
                        {
                            double lt = 0.38 + (0.3 * tmpPx[0] + 0.59 * tmpPx[1] + 0.11 * tmpPx[2]) / 255.0;
                            tmpPx[0] = Pixels.Clamp8((m.Paint >> 16) * lt);
                            tmpPx[1] = Pixels.Clamp8(((m.Paint >> 8) & 255) * lt);
                            tmpPx[2] = Pixels.Clamp8((m.Paint & 255) * lt);
                        }
                    }

                    if (shade != null)
                    {
                        double LerpV(int k) => v[a + k] * wa + v[b + k] * wb + v[d + k] * wd;
                        shade.Pixel(tmpPx, 0, body, glass, LerpV(0), LerpV(1), LerpV(2), LerpV(10), LerpV(11), LerpV(12),
                            pr[pa + 6] * wa + pr[pb + 6] * wb + pr[pd + 6] * wd, part);
                    }

                    float fill = pr[pa + 7] * wa + pr[pb + 7] * wb + pr[pd + 7] * wd;
                    float refl = pr[pa + 8] * wa + pr[pb + 8] * wb + pr[pd + 8] * wd;
                    float fr = tmpPx[0] * fill + refl * 0.85f;
                    float fg = tmpPx[1] * fill + refl * 0.90f;
                    float fb = tmpPx[2] * fill + refl;

                    col[j] = Raster3D.PackBgra(fr, fg, fb);
                }
            }
        }
    }

    private static void DrawGroundShadowAndUnderglow(
        Raster3D r, ChaseCam3D cam, CarModel m,
        double cx, double cy, double cz, double heading, double pitch, double roll,
        bool hasUnderglow, int neonColor, double time)
    {
        double expand = hasUnderglow ? 1.44 : 1.18;
        double hw = m.Spec.Sy * m.WorldScale * 0.60 * expand;
        double hl = m.Spec.Sx * m.WorldScale * 0.55 * expand;
        double ca = Math.Cos(heading), sa = Math.Sin(heading);
        double sp = Math.Sin(pitch), sr = Math.Sin(roll);

        Span<float> sx = stackalloc float[4], sy = stackalloc float[4], iz = stackalloc float[4];
        ReadOnlySpan<float> qu = [-1f, 1f, 1f, -1f];
        ReadOnlySpan<float> qv = [-1f, -1f, 1f, 1f];
        for (int i = 0; i < 4; i++)
        {
            double lx = qu[i] * hl, ly = qv[i] * hw;
            double wx = cx + lx * ca - ly * sa;
            double wy = cy + lx * sa + ly * ca;
            // Align shadow quad cleanly with road pitch/roll plane (+pitch tilts nose down, +roll tilts right side down)
            double wz = cz - lx * sp - ly * sr;
            if (!cam.Project(wx, wy, wz, r.W, r.H, out sx[i], out sy[i], out float z)) return;
            iz[i] = 1f / z;
        }

        float nr = (neonColor >> 16) & 255, ng = (neonColor >> 8) & 255, nb = neonColor & 255;
        float pulse = hasUnderglow ? (float)(0.82 + 0.18 * Math.Sin(time * 5.0)) : 0f;
        RasterGroundTri(r, sx[0], sy[0], iz[0], qu[0], qv[0], sx[1], sy[1], iz[1], qu[1], qv[1], sx[2], sy[2], iz[2], qu[2], qv[2], hasUnderglow, nr, ng, nb, pulse);
        RasterGroundTri(r, sx[0], sy[0], iz[0], qu[0], qv[0], sx[2], sy[2], iz[2], qu[2], qv[2], sx[3], sy[3], iz[3], qu[3], qv[3], hasUnderglow, nr, ng, nb, pulse);
    }

    private static void RasterGroundTri(
        Raster3D r,
        float x0, float y0, float iz0, float u0, float v0,
        float x1, float y1, float iz1, float u1, float v1,
        float x2, float y2, float iz2, float u2, float v2,
        bool hasUnderglow, float nr, float ng, float nb, float pulse)
    {
        float bx = x1 - x0, by = y1 - y0, dx = x2 - x0, dy = y2 - y0;
        float det = bx * dy - by * dx;
        if (MathF.Abs(det) < 0.25f) return;
        float invDet = 1f / det;

        int minX = Math.Max(0, (int)MathF.Floor(MathF.Min(x0, MathF.Min(x1, x2))));
        int maxX = Math.Min(r.W - 1, (int)MathF.Ceiling(MathF.Max(x0, MathF.Max(x1, x2))));
        int minY = Math.Max(0, (int)MathF.Floor(MathF.Min(y0, MathF.Min(y1, y2))));
        int maxY = Math.Min(r.H - 1, (int)MathF.Ceiling(MathF.Max(y0, MathF.Max(y1, y2))));
        if (minX > maxX || minY > maxY) return;

        float uz0 = u0 * iz0, uz1 = u1 * iz1, uz2 = u2 * iz2;
        float vz0 = v0 * iz0, vz1 = v1 * iz1, vz2 = v2 * iz2;
        var col = r.Color; var dep = r.InvDepth; int w = r.W;

        for (int y = minY; y <= maxY; y++)
        {
            float py = y + 0.5f - y0;
            int row = y * w;
            bool entered = false;
            for (int x = minX; x <= maxX; x++)
            {
                float px = x + 0.5f - x0;
                float wb = (px * dy - py * dx) * invDet;
                float wd = (py * bx - px * by) * invDet;
                float wa = 1f - wb - wd;
                if (wa < -1e-4f || wb < -1e-4f || wd < -1e-4f) { if (entered) break; continue; }
                entered = true;

                float iz = iz0 * wa + iz1 * wb + iz2 * wd;
                int j = row + x;
                // Per-pixel depth check: reject only if a noticeably closer foreground object occludes the asphalt
                if (dep[j] > iz * 1.045f) continue;

                float z = 1f / iz;
                float u = (uz0 * wa + uz1 * wb + uz2 * wd) * z;
                float v = (vz0 * wa + vz1 * wb + vz2 * wd) * z;
                // Rounded-rectangle / chassis silhouette falloff so all 4 tires sit tightly grounded
                float ax = MathF.Max(0f, MathF.Abs(u) - 0.35f) / 0.65f;
                float ay = MathF.Max(0f, MathF.Abs(v) - 0.30f) / 0.70f;
                float d2 = ax * ax + ay * ay;
                if (d2 >= 1f) continue;

                uint bg = col[j];
                float cr = (bg >> 16) & 255, cg = (bg >> 8) & 255, cb = bg & 255;
                float core = MathF.Max(0f, 1f - d2 * (hasUnderglow ? 1.55f : 1.0f));
                float darken = 1f - core * core * 0.78f;
                cr *= darken; cg *= darken; cb *= darken;
                if (hasUnderglow)
                {
                    float glow = (1f - d2) * pulse * 0.68f;
                    cr += nr * glow; cg += ng * glow; cb += nb * glow;
                }
                col[j] = Raster3D.PackBgra(cr, cg, cb);
            }
        }
    }
}
