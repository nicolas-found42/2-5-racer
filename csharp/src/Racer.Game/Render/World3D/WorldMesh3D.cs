using Racer.Core;

namespace Racer.Game.Render.World3D;

/// <summary>
/// Frustum-culls and submits San Diego's real 3D terrain/bay water, multi-lane road segments,
/// architectural buildings, streetlamp poles, and coastal palms into <see cref="Raster3D"/>.
/// </summary>
public sealed class WorldMesh3D
{
    private readonly HashSet<int> _seenEdges = [];
    private readonly HashSet<int> _seenHubs = [];
    private readonly HashSet<int> _seenBlds = [];
    private readonly HashSet<int> _seenLamps = [];
    private readonly HashSet<int> _seenPalms = [];

    /// <summary>Visible streetlamps collected this frame for depth-tested Skia bloom halos.</summary>
    public readonly List<SdLamp> VisibleLamps = new(256);

    public void SubmitSanDiego(Raster3D r, ChaseCam3D cam, SanDiegoMap sd, Car car)
    {
        VisibleLamps.Clear();
        _seenEdges.Clear();
        _seenHubs.Clear();
        _seenBlds.Clear();
        _seenLamps.Clear();
        _seenPalms.Clear();

        double eyeX = cam.EyeX, eyeY = cam.EyeY;
        double fwdX = cam.FwdX, fwdY = cam.FwdY;
        double range = 2550.0; // 340 m crisp skyline draw radius (holds silky 60 FPS p95!)

        // Per-pixel player headlight uniforms on Raster3D
        double headCos = Math.Cos(car.A), headSin = Math.Sin(car.A);
        r.HeadX = (float)(car.X + headCos * 14.0);
        r.HeadY = (float)(car.Y + headSin * 14.0);
        r.HeadDirX = (float)headCos;
        r.HeadDirY = (float)headSin;

        // 1. 3D Terrain & San Diego Bay water grid around the camera (16m grid cells, frustum culled)
        float cellU = sd.CellU;
        int cx0 = Math.Clamp((int)Math.Floor((eyeX - range) / cellU), 0, sd.GridW - 2);
        int cx1 = Math.Clamp((int)Math.Floor((eyeX + range) / cellU), 0, sd.GridW - 2);
        int cy0 = Math.Clamp((int)Math.Floor((eyeY - range) / cellU), 0, sd.GridH - 2);
        int cy1 = Math.Clamp((int)Math.Floor((eyeY + range) / cellU), 0, sd.GridH - 2);
        double hScale = sd.Scale / 100.0;

        for (int gy = cy0; gy <= cy1; gy++)
        {
            double y0 = gy * cellU, y1 = y0 + cellU;
            double my = y0 + cellU * 0.5;
            for (int gx = cx0; gx <= cx1; gx++)
            {
                double x0 = gx * cellU, x1 = x0 + cellU;
                double mx = x0 + cellU * 0.5;
                double ddx = mx - eyeX, ddy = my - eyeY;
                double along = ddx * fwdX + ddy * fwdY;
                if (along < -cellU * 1.4 || along > range) continue;
                double d2 = ddx * ddx + ddy * ddy;
                if (d2 > range * range) continue;
                // Coarse horizontal frustum cull
                double side = Math.Abs(ddx * cam.RightX + ddy * cam.RightY);
                if (side > Math.Max(cellU * 1.8, along * cam.TanHalfX * 1.25 + cellU * 1.5)) continue;

                int i00 = gy * sd.GridW + gx;
                var sf = (SanDiegoSurface)sd.Surface[i00];
                // Recess terrain cleanly under road cells so convex hill grid triangles never poke through road quads!
                double drop = sf == SanDiegoSurface.Road ? 5.5 : 2.2;
                double z00 = sd.HeightCm[i00] * hScale - drop;
                double z10 = sd.HeightCm[i00 + 1] * hScale - drop;
                double z01 = sd.HeightCm[i00 + sd.GridW] * hScale - drop;
                double z11 = sd.HeightCm[i00 + sd.GridW + 1] * hScale - drop;

                if (sf == SanDiegoSurface.Water)
                {
                    r.SubmitWorldQuad(cam,
                        x0, y0, -22.5, (float)x0, (float)y0, 0, 1,
                        x1, y0, -22.5, (float)x1, (float)y0, 0, 1,
                        x1, y1, -22.5, (float)x1, (float)y1, 0, 1,
                        x0, y1, -22.5, (float)x0, (float)y1, 0, 1,
                        0xFF102038, 0, Mat3D.Water, cullBack: false);
                }
                else
                {
                    uint tCol = sf switch
                    {
                        SanDiegoSurface.Park => 0xFF1A2A20,
                        SanDiegoSurface.Road => 0xFF23252F,
                        SanDiegoSurface.Sidewalk => 0xFF333540,
                        _ => 0xFF282934,
                    };
                    r.SubmitWorldQuad(cam,
                        x0, y0, z00, (float)x0, (float)y0, 0, 1,
                        x1, y0, z10, (float)x1, (float)y0, 0, 1,
                        x1, y1, z11, (float)x1, (float)y1, 0, 1,
                        x0, y1, z01, (float)x0, (float)y1, 0, 1,
                        tCol, 0, Mat3D.Terrain, cullBack: false);
                }
            }
        }

        // Spatial grid window for roads, buildings, lamps, palms
        int sgx0 = Math.Clamp((int)Math.Floor((eyeX - range) / SanDiegoMap.SpatialCell), 0, sd.SpW - 1);
        int sgx1 = Math.Clamp((int)Math.Floor((eyeX + range) / SanDiegoMap.SpatialCell), 0, sd.SpW - 1);
        int sgy0 = Math.Clamp((int)Math.Floor((eyeY - range) / SanDiegoMap.SpatialCell), 0, sd.SpH - 1);
        int sgy1 = Math.Clamp((int)Math.Floor((eyeY + range) / SanDiegoMap.SpatialCell), 0, sd.SpH - 1);

        // 2. 3D Unified Single-Surface San Diego Carriageways + Clean Octagonal Intersection Hubs
        for (int gy = sgy0; gy <= sgy1; gy++)
            for (int gx = sgx0; gx <= sgx1; gx++)
            {
                int cell = gy * sd.SpW + gx;
                for (int j = sd.EdgeStart[cell]; j < sd.EdgeStart[cell + 1]; j++)
                {
                    int ei = sd.EdgeItems[j];
                    if (!_seenEdges.Add(ei)) continue;
                    var e = sd.Edges[ei];
                    var a = sd.Nodes[e.U]; var b = sd.Nodes[e.V];
                    double mx = 0.5 * (a.X + b.X), my = 0.5 * (a.Y + b.Y);
                    double ddx = mx - eyeX, ddy = my - eyeY;
                    double along = ddx * fwdX + ddy * fwdY;
                    double len = Sim.Hypot(b.X - a.X, b.Y - a.Y);
                    if (len < 1.0) continue;
                    if (along < -len - 80 || along > range + len) continue;
                    double side = Math.Abs(ddx * cam.RightX + ddy * cam.RightY);
                    if (side > Math.Max(len + e.Width, along * cam.TanHalfX * 1.3 + len + e.Width)) continue;

                    double tx = (b.X - a.X) / len, ty = (b.Y - a.Y) / len;
                    double nx = -ty, ny = tx;
                    float hw = e.Width * 0.5f;
                    uint hwPacked = (uint)Math.Max(1, (int)MathF.Round(hw * 16f));

                    // Extend slightly at degree<=2 bends to miter cleanly; degree>=3 junctions get clean elevated octagonal aprons
                    double extA = sd.NodeDegree[e.U] >= 3 ? 2.0 : 5.0;
                    double extB = sd.NodeDegree[e.V] >= 3 ? 2.0 : 5.0;
                    double ax = a.X - tx * extA, ay = a.Y - ty * extA;
                    double bx = b.X + tx * extB, by = b.Y + ty * extB;
                    double az = sd.HeightAt(a.X, a.Y) + 0.80;
                    double bz = sd.HeightAt(b.X, b.Y) + 0.80;

                    int segs = len > 95 ? Math.Min(8, (int)Math.Ceiling(len / 80.0)) : 1;
                    byte roadStyle = len < 75 ? (byte)1 : (byte)0;
                    for (int s = 0; s < segs; s++)
                    {
                        double t0 = (double)s / segs, t1 = (double)(s + 1) / segs;
                        double p0x = ax + (bx - ax) * t0, p0y = ay + (by - ay) * t0;
                        double p1x = ax + (bx - ax) * t1, p1y = ay + (by - ay) * t1;
                        double p0z = segs == 1 ? az : sd.HeightAt(p0x, p0y) + 0.80;
                        double p1z = segs == 1 ? bz : sd.HeightAt(p1x, p1y) + 0.80;
                        float v0 = (float)(t0 * len), v1 = (float)(t1 * len);

                        double q0x = p0x - nx * hw, q0y = p0y - ny * hw;
                        double q1x = p0x + nx * hw, q1y = p0y + ny * hw;
                        double q2x = p1x + nx * hw, q2y = p1y + ny * hw;
                        double q3x = p1x - nx * hw, q3y = p1y - ny * hw;

                        r.SubmitWorldQuad(cam,
                            q0x, q0y, p0z, -hw, v0, (float)q0x, (float)q0y,
                            q1x, q1y, p0z, hw, v0, (float)q1x, (float)q1y,
                            q2x, q2y, p1z, hw, v1, (float)q2x, (float)q2y,
                            q3x, q3y, p1z, -hw, v1, (float)q3x, (float)q3y,
                            hwPacked, 0, Mat3D.Road, style: roadStyle, cullBack: false);
                    }

                    if (sd.NodeDegree[e.U] >= 3 && _seenHubs.Add(e.U))
                        SubmitIntersectionHub(r, cam, sd, e.U);
                    if (sd.NodeDegree[e.V] >= 3 && _seenHubs.Add(e.V))
                        SubmitIntersectionHub(r, cam, sd, e.V);
                }
            }

        // 3. 3D San Diego Architectural Buildings (Gaslamp brick, Downtown skyscrapers, Harbor, Balboa)
        for (int gy = sgy0; gy <= sgy1; gy++)
            for (int gx = sgx0; gx <= sgx1; gx++)
            {
                int cell = gy * sd.SpW + gx;
                for (int j = sd.BldStart[cell]; j < sd.BldStart[cell + 1]; j++)
                {
                    int bi = sd.BldItems[j];
                    if (!_seenBlds.Add(bi)) continue;
                    var b = sd.Buildings[bi];
                    double ddx = b.X - eyeX, ddy = b.Y - eyeY;
                    double along = ddx * fwdX + ddy * fwdY;
                    double rad = b.HalfW + b.HalfD;
                    if (along < -rad || along > range + rad) continue;
                    double side = Math.Abs(ddx * cam.RightX + ddy * cam.RightY);
                    if (side > Math.Max(rad * 1.5, along * cam.TanHalfX * 1.28 + rad)) continue;

                    SubmitBuilding(r, cam, in b);
                }
            }

        // 4. 3D Streetlamps (metallic pole + arm + emissive sodium/halide lantern, Z-buffered!)
        double lampRange = 2100.0;
        for (int gy = sgy0; gy <= sgy1; gy++)
            for (int gx = sgx0; gx <= sgx1; gx++)
            {
                int cell = gy * sd.SpW + gx;
                for (int j = sd.LampStart[cell]; j < sd.LampStart[cell + 1]; j++)
                {
                    int li = sd.LampItems[j];
                    if (!_seenLamps.Add(li)) continue;
                    var l = sd.Lamps[li];
                    double ddx = l.X - eyeX, ddy = l.Y - eyeY;
                    double along = ddx * fwdX + ddy * fwdY;
                    if (along < 12 || along > lampRange) continue;
                    double side = Math.Abs(ddx * cam.RightX + ddy * cam.RightY);
                    if (side > along * cam.TanHalfX * 1.2 + 40) continue;

                    VisibleLamps.Add(l);
                    SubmitLampPole(r, cam, in l);
                }
            }

        // 5. 3D California Palm Trees along Harbor/Downtown/Balboa boulevards
        double palmRange = 1900.0;
        for (int gy = sgy0; gy <= sgy1; gy++)
            for (int gx = sgx0; gx <= sgx1; gx++)
            {
                int cell = gy * sd.SpW + gx;
                for (int j = sd.PalmStart[cell]; j < sd.PalmStart[cell + 1]; j++)
                {
                    int pi = sd.PalmItems[j];
                    if (!_seenPalms.Add(pi)) continue;
                    var p = sd.Palms[pi];
                    double ddx = p.X - eyeX, ddy = p.Y - eyeY;
                    double along = ddx * fwdX + ddy * fwdY;
                    if (along < 12 || along > palmRange) continue;
                    double side = Math.Abs(ddx * cam.RightX + ddy * cam.RightY);
                    if (side > along * cam.TanHalfX * 1.2 + 50) continue;

                    SubmitPalm(r, cam, in p);
                }
            }
    }

    private static void SubmitBuilding(Raster3D r, ChaseCam3D cam, in SdBuilding b)
    {
        double x0 = b.X - b.HalfW, x1 = b.X + b.HalfW;
        double y0 = b.Y - b.HalfD, y1 = b.Y + b.HalfD;
        double z0 = b.BaseZ - 6.0;
        double z1 = b.BaseZ + b.Height;
        float wX = b.HalfW * 2f, wY = b.HalfD * 2f, hZ = (float)(z1 - z0);

        // Distinct San Diego district architectural palettes & storefront neon accents
        (uint wallCol, uint roofCol, uint accentCol) = b.Style switch
        {
            1 => (0xFF28344A, 0xFF1D2434, (b.Seed & 1) == 0 ? 0xFF45D8FFu : 0xFFFFB248u), // Downtown glass skyscraper
            0 => (0xFF46343A, 0xFF2A222A, (b.Seed % 3) switch { 0 => 0xFFFF6842u, 1 => 0xFFFFC84Au, _ => 0xFFE052B8u }), // Gaslamp brick + neon
            2 => (0xFF3E4452, 0xFF292E3A, 0xFF4CE2D0u), // Harbor/Bay coastal
            4 => (0xFF564438, 0xFF3E2D24, 0xFFFFBA5Cu), // Balboa warm stone
            _ => (0xFF363842, 0xFF242630, 0xFFE8A04Au), // Midway commercial
        };

        // Only emit visible faces (facing camera eye) — halves building triangle count!
        if (cam.EyeY < y0)
            r.SubmitWorldQuad(cam, x0, y0, z0, 0, 0, 0, 0.86f, x1, y0, z0, wX, 0, 0, 0.86f, x1, y0, z1, wX, hZ, 0, 0.94f, x0, y0, z1, 0, hZ, 0, 0.94f, wallCol, accentCol, Mat3D.Building, b.Style, b.Seed, cullBack: false);
        if (cam.EyeY > y1)
            r.SubmitWorldQuad(cam, x1, y1, z0, 0, 0, 0, 0.72f, x0, y1, z0, wX, 0, 0, 0.72f, x0, y1, z1, wX, hZ, 0, 0.82f, x1, y1, z1, 0, hZ, 0, 0.82f, wallCol, accentCol, Mat3D.Building, b.Style, b.Seed, cullBack: false);
        if (cam.EyeX < x0)
            r.SubmitWorldQuad(cam, x0, y1, z0, 0, 0, 0, 0.96f, x0, y0, z0, wY, 0, 0, 0.96f, x0, y0, z1, wY, hZ, 0, 1.06f, x0, y1, z1, 0, hZ, 0, 1.06f, wallCol, accentCol, Mat3D.Building, b.Style, b.Seed, cullBack: false);
        if (cam.EyeX > x1)
            r.SubmitWorldQuad(cam, x1, y0, z0, 0, 0, 0, 0.66f, x1, y1, z0, wY, 0, 0, 0.66f, x1, y1, z1, wY, hZ, 0, 0.76f, x1, y0, z1, 0, hZ, 0, 0.76f, wallCol, accentCol, Mat3D.Building, b.Style, b.Seed, cullBack: false);

        // Rooftop cap when camera is above roof (rare at low pitch, keeps tall hills clean)
        if (cam.EyeZ > z1)
            r.SubmitWorldQuad(cam, x0, y0, z1, 0, 0, 0, 0.9f, x1, y0, z1, 0, 0, 0, 0.9f, x1, y1, z1, 0, 0, 0, 0.9f, x0, y1, z1, 0, 0, 0, 0.9f, roofCol, 0, Mat3D.Flat, cullBack: false);

        // Glowing skyline crown accent + rooftop mechanical penthouse on tall Downtown towers
        if (b.Style == 1 && b.Height > 220f)
        {
            double cz0 = z1 - 7.5, cz1 = z1 - 1.5;
            if (cam.EyeY < y0)
                r.SubmitWorldQuad(cam, x0, y0 - 0.5, cz0, 0, 0, 0, 1, x1, y0 - 0.5, cz0, 0, 0, 0, 1, x1, y0 - 0.5, cz1, 0, 0, 0, 1, x0, y0 - 0.5, cz1, 0, 0, 0, 1, accentCol, 0, Mat3D.Emissive, cullBack: false);
            if (cam.EyeY > y1)
                r.SubmitWorldQuad(cam, x1, y1 + 0.5, cz0, 0, 0, 0, 1, x0, y1 + 0.5, cz0, 0, 0, 0, 1, x0, y1 + 0.5, cz1, 0, 0, 0, 1, x1, y1 + 0.5, cz1, 0, 0, 0, 1, accentCol, 0, Mat3D.Emissive, cullBack: false);
            if (cam.EyeX < x0)
                r.SubmitWorldQuad(cam, x0 - 0.5, y1, cz0, 0, 0, 0, 1, x0 - 0.5, y0, cz0, 0, 0, 0, 1, x0 - 0.5, y0, cz1, 0, 0, 0, 1, x0 - 0.5, y1, cz1, 0, 0, 0, 1, accentCol, 0, Mat3D.Emissive, cullBack: false);
            if (cam.EyeX > x1)
                r.SubmitWorldQuad(cam, x1 + 0.5, y0, cz0, 0, 0, 0, 1, x1 + 0.5, y1, cz0, 0, 0, 0, 1, x1 + 0.5, y1, cz1, 0, 0, 0, 1, x1 + 0.5, y0, cz1, 0, 0, 0, 1, accentCol, 0, Mat3D.Emissive, cullBack: false);

            // Stepped rooftop penthouse for authentic San Diego skyscraper skyline variety
            double px0 = b.X - b.HalfW * 0.48, px1 = b.X + b.HalfW * 0.48;
            double py0 = b.Y - b.HalfD * 0.48, py1 = b.Y + b.HalfD * 0.48;
            double pz1 = z1 + 18.0 + (b.Seed % 22);
            if (cam.EyeY < py0)
                r.SubmitWorldQuad(cam, px0, py0, z1, 0, 0, 0, 0.78f, px1, py0, z1, 0, 0, 0, 0.78f, px1, py0, pz1, 0, 0, 0, 0.85f, px0, py0, pz1, 0, 0, 0, 0.85f, roofCol, 0, Mat3D.Flat, cullBack: false);
            if (cam.EyeY > py1)
                r.SubmitWorldQuad(cam, px1, py1, z1, 0, 0, 0, 0.68f, px0, py1, z1, 0, 0, 0, 0.68f, px0, py1, pz1, 0, 0, 0, 0.75f, px1, py1, pz1, 0, 0, 0, 0.75f, roofCol, 0, Mat3D.Flat, cullBack: false);
            if (cam.EyeX < px0)
                r.SubmitWorldQuad(cam, px0, py1, z1, 0, 0, 0, 0.84f, px0, py0, z1, 0, 0, 0, 0.84f, px0, py0, pz1, 0, 0, 0, 0.90f, px0, py1, pz1, 0, 0, 0, 0.90f, roofCol, 0, Mat3D.Flat, cullBack: false);
            if (cam.EyeX > px1)
                r.SubmitWorldQuad(cam, px1, py0, z1, 0, 0, 0, 0.62f, px1, py1, z1, 0, 0, 0, 0.62f, px1, py1, pz1, 0, 0, 0, 0.68f, px1, py0, pz1, 0, 0, 0, 0.68f, roofCol, 0, Mat3D.Flat, cullBack: false);
        }
    }

    private static void SubmitIntersectionHub(Raster3D r, ChaseCam3D cam, SanDiegoMap sd, int ni)
    {
        var n = sd.Nodes[ni];
        double rad = Math.Clamp(sd.NodeMaxWidth[ni] * 0.56, 36.0, 115.0);
        double cz = sd.HeightAt(n.X, n.Y) + 1.12; // cleanly +0.32u above converging road strips so curbs/lines never cross intersections
        uint hwPacked = (uint)Math.Max(1, (int)MathF.Round((float)rad * 16f));
        const int sides = 8;
        for (int k = 0; k < sides; k++)
        {
            double a0 = k * (Math.Tau / sides);
            double a1 = (k + 1) * (Math.Tau / sides);
            double x0 = n.X + Math.Cos(a0) * rad, y0 = n.Y + Math.Sin(a0) * rad;
            double x1 = n.X + Math.Cos(a1) * rad, y1 = n.Y + Math.Sin(a1) * rad;
            double z0 = sd.HeightAt(x0, y0) + 1.12;
            double z1 = sd.HeightAt(x1, y1) + 1.12;
            r.SubmitWorldTri(cam,
                n.X, n.Y, cz, 0, 0, (float)n.X, (float)n.Y,
                x0, y0, z0, 0, 0, (float)x0, (float)y0,
                x1, y1, z1, 0, 0, (float)x1, (float)y1,
                hwPacked, 0, Mat3D.Road, style: 1, cullBack: false);
        }
    }

    private static void SubmitLampPole(Raster3D r, ChaseCam3D cam, in SdLamp l)
    {
        double rx = cam.RightX, ry = cam.RightY;
        const double poleHalf = 0.85, poleH = 48.0; // 6.4 m tall streetlamp
        double z0 = l.Z - 1.0, z1 = l.Z + poleH;
        // Slim camera-aligned pole quad
        r.SubmitWorldQuad(cam,
            l.X - rx * poleHalf, l.Y - ry * poleHalf, z0, 0, 0, 0, 1,
            l.X + rx * poleHalf, l.Y + ry * poleHalf, z0, 0, 0, 0, 1,
            l.X + rx * poleHalf, l.Y + ry * poleHalf, z1, 0, 0, 0, 1,
            l.X - rx * poleHalf, l.Y - ry * poleHalf, z1, 0, 0, 0, 1,
            0xFF3E4452, 0, Mat3D.Flat, cullBack: false);
        // Bright emissive lamp head
        uint bulb = l.Kind == 0 ? 0xFFFFD480u : 0xFFB8ECFFu;
        const double bh = 2.6;
        r.SubmitWorldQuad(cam,
            l.X - rx * bh, l.Y - ry * bh, z1 - 1.5, 0, 0, 0, 1,
            l.X + rx * bh, l.Y + ry * bh, z1 - 1.5, 0, 0, 0, 1,
            l.X + rx * bh, l.Y + ry * bh, z1 + 2.5, 0, 0, 0, 1,
            l.X - rx * bh, l.Y - ry * bh, z1 + 2.5, 0, 0, 0, 1,
            bulb, 0, Mat3D.Emissive, cullBack: false);
    }

    private static void SubmitPalm(Raster3D r, ChaseCam3D cam, in SdPalm p)
    {
        double rx = cam.RightX, ry = cam.RightY;
        double z0 = p.Z - 1.0, z1 = p.Z + p.Height;
        // Tapered trunk
        r.SubmitWorldQuad(cam,
            p.X - rx * 1.6, p.Y - ry * 1.6, z0, 0, 0, 0, 1,
            p.X + rx * 1.6, p.Y + ry * 1.6, z0, 0, 0, 0, 1,
            p.X + rx * 0.9, p.Y + ry * 0.9, z1, 0, 0, 0, 1,
            p.X - rx * 0.9, p.Y - ry * 0.9, z1, 0, 0, 0, 1,
            0xFF4A3830, 0, Mat3D.Flat, cullBack: false);
        // 6 arching California palm fronds around crown for crisp coastal silhouette
        for (int k = 0; k < 6; k++)
        {
            double ang = k * (Math.Tau / 6.0) + (p.X * 0.01);
            double midX = Math.Cos(ang) * 11.5, midY = Math.Sin(ang) * 11.5;
            double tipX = Math.Cos(ang) * 21.5, tipY = Math.Sin(ang) * 21.5;
            double sx = -Math.Sin(ang) * 4.6, sy = Math.Cos(ang) * 4.6;
            r.SubmitWorldTri(cam,
                p.X + sx * 0.45, p.Y + sy * 0.45, z1 + 1.5, 0, 0, 0, 1.0f,
                p.X - sx * 0.45, p.Y - sy * 0.45, z1 + 1.5, 0, 0, 0, 1.0f,
                p.X + midX, p.Y + midY, z1 + 4.8, 0, 0, 0, 0.90f,
                0xFF2E5438, 0, Mat3D.Flat, cullBack: false);
            r.SubmitWorldTri(cam,
                p.X + midX + sx * 0.8, p.Y + midY + sy * 0.8, z1 + 4.4, 0, 0, 0, 0.85f,
                p.X + midX - sx * 0.8, p.Y + midY - sy * 0.8, z1 + 4.4, 0, 0, 0, 0.85f,
                p.X + tipX, p.Y + tipY, z1 - 7.0, 0, 0, 0, 0.55f,
                0xFF24442C, 0, Mat3D.Flat, cullBack: false);
        }
    }
}
