using System.Runtime.CompilerServices;

namespace Racer.Game.Render.World3D;

public enum Mat3D : byte
{
    Flat = 0,
    Road = 1,
    Building = 2,
    Water = 3,
    Terrain = 4,
    Emissive = 5,
    Palm = 6,
}

/// <summary>A pre-projected, near-clipped screen-space triangle ready for fast band rasterization.</summary>
public struct ScreenTri
{
    public float X0, Y0, InvZ0, U0, V0, W0, L0;
    public float X1, Y1, InvZ1, U1, V1, W1, L1;
    public float X2, Y2, InvZ2, U2, V2, W2, L2;
    public int MinY, MaxY;
    public uint BaseColor; // 0xAARRGGBB (pre-packed RGB + alpha/extra)
    public uint AccentColor;
    public Mat3D Mat;
    public byte Style;
    public ushort Seed;
}

/// <summary>
/// Pure C# multi-threaded software 3D perspective rasterizer with unified float Z-buffer (1/Z),
/// deterministic horizontal band parallelism, MC3 San Diego dusk/midnight sky dome, procedural
/// wet-road/lane/headlight shading, lit skyscraper/Gaslamp facade shaders, and atmospheric fog.
/// </summary>
public sealed class Raster3D
{
    public int W { get; private set; }
    public int H { get; private set; }
    public uint[] Color = [];
    public float[] InvDepth = []; // 1/cz: larger = closer, 0 = far/sky

    private ScreenTri[] _tris = new ScreenTri[16384];
    private int _triCount;
    private int[][] _bandLists = [];
    private int[] _bandCounts = [];
    private int _bands;
    private const int BandH = 32;

    // Frame lighting/headlight/fog uniforms (San Diego dusk-to-midnight from mc3.iso)
    public float HeadX, HeadY, HeadDirX, HeadDirY;
    public float LampFogR = 38f, LampFogG = 33f, LampFogB = 49f; // #262131 dusk-midnight haze
    public float FogStart = 420f, FogEnd = 3900f;
    public float SunDirX = 0.83f, SunDirY = -0.55f, SunDirZ = 0.18f;

    public void Resize(int w, int h)
    {
        if (w == W && h == H && Color.Length == w * h) return;
        W = w; H = h;
        Color = new uint[w * h];
        InvDepth = new float[w * h];
        _bands = (h + BandH - 1) / BandH;
        _bandLists = new int[_bands][];
        _bandCounts = new int[_bands];
        for (int i = 0; i < _bands; i++) _bandLists[i] = new int[2048];
    }

    public void BeginFrame()
    {
        _triCount = 0;
        Array.Clear(_bandCounts);
    }

    /// <summary>Clip a 3D world triangle against the camera near plane and enqueue screen triangles.</summary>
    public void SubmitWorldTri(
        ChaseCam3D cam,
        double x0, double y0, double z0, float u0, float v0, float w0, float l0,
        double x1, double y1, double z1, float u1, float v1, float w1, float l1,
        double x2, double y2, double z2, float u2, float v2, float w2, float l2,
        uint baseColor, uint accentColor, Mat3D mat, byte style = 0, ushort seed = 0, bool cullBack = true)
    {
        cam.WorldToCam(x0, y0, z0, out float cx0, out float cy0, out float cz0);
        cam.WorldToCam(x1, y1, z1, out float cx1, out float cy1, out float cz1);
        cam.WorldToCam(x2, y2, z2, out float cx2, out float cy2, out float cz2);

        const float near = (float)ChaseCam3D.Near;
        const float far = (float)ChaseCam3D.Far;
        if (cz0 < near && cz1 < near && cz2 < near) return;
        if (cz0 > far && cz1 > far && cz2 > far) return;

        // Fast path: all vertices in front of near plane
        if (cz0 >= near && cz1 >= near && cz2 >= near)
        {
            EmitCamTri(cam, cx0, cy0, cz0, u0, v0, w0, l0, cx1, cy1, cz1, u1, v1, w1, l1, cx2, cy2, cz2, u2, v2, w2, l2, baseColor, accentColor, mat, style, seed, cullBack);
            return;
        }

        // Sutherland-Hodgman clip against z = near (produces 1 or 2 triangles)
        Span<float> vx = stackalloc float[4], vy = stackalloc float[4], vz = stackalloc float[4];
        Span<float> vu = stackalloc float[4], vv = stackalloc float[4], vw = stackalloc float[4], vl = stackalloc float[4];
        Span<float> ix = [cx0, cx1, cx2], iy = [cy0, cy1, cy2], iz = [cz0, cz1, cz2];
        Span<float> iu = [u0, u1, u2], iv = [v0, v1, v2], iw = [w0, w1, w2], il = [l0, l1, l2];
        int n = 0;
        for (int i = 0; i < 3; i++)
        {
            int j = (i + 1) % 3;
            bool inI = iz[i] >= near, inJ = iz[j] >= near;
            if (inI)
            {
                vx[n] = ix[i]; vy[n] = iy[i]; vz[n] = iz[i];
                vu[n] = iu[i]; vv[n] = iv[i]; vw[n] = iw[i]; vl[n] = il[i]; n++;
            }
            if (inI != inJ)
            {
                float t = (near - iz[i]) / (iz[j] - iz[i]);
                vx[n] = ix[i] + (ix[j] - ix[i]) * t;
                vy[n] = iy[i] + (iy[j] - iy[i]) * t;
                vz[n] = near;
                vu[n] = iu[i] + (iu[j] - iu[i]) * t;
                vv[n] = iv[i] + (iv[j] - iv[i]) * t;
                vw[n] = iw[i] + (iw[j] - iw[i]) * t;
                vl[n] = il[i] + (il[j] - il[i]) * t; n++;
            }
        }
        if (n >= 3)
            EmitCamTri(cam, vx[0], vy[0], vz[0], vu[0], vv[0], vw[0], vl[0], vx[1], vy[1], vz[1], vu[1], vv[1], vw[1], vl[1], vx[2], vy[2], vz[2], vu[2], vv[2], vw[2], vl[2], baseColor, accentColor, mat, style, seed, cullBack);
        if (n == 4)
            EmitCamTri(cam, vx[0], vy[0], vz[0], vu[0], vv[0], vw[0], vl[0], vx[2], vy[2], vz[2], vu[2], vv[2], vw[2], vl[2], vx[3], vy[3], vz[3], vu[3], vv[3], vw[3], vl[3], baseColor, accentColor, mat, style, seed, cullBack);
    }

    public void SubmitWorldQuad(
        ChaseCam3D cam,
        double x0, double y0, double z0, float u0, float v0, float w0, float l0,
        double x1, double y1, double z1, float u1, float v1, float w1, float l1,
        double x2, double y2, double z2, float u2, float v2, float w2, float l2,
        double x3, double y3, double z3, float u3, float v3, float w3, float l3,
        uint baseColor, uint accentColor, Mat3D mat, byte style = 0, ushort seed = 0, bool cullBack = true)
    {
        SubmitWorldTri(cam, x0, y0, z0, u0, v0, w0, l0, x1, y1, z1, u1, v1, w1, l1, x2, y2, z2, u2, v2, w2, l2, baseColor, accentColor, mat, style, seed, cullBack);
        SubmitWorldTri(cam, x0, y0, z0, u0, v0, w0, l0, x2, y2, z2, u2, v2, w2, l2, x3, y3, z3, u3, v3, w3, l3, baseColor, accentColor, mat, style, seed, cullBack);
    }

    private void EmitCamTri(
        ChaseCam3D cam,
        float cx0, float cy0, float cz0, float u0, float v0, float w0, float l0,
        float cx1, float cy1, float cz1, float u1, float v1, float w1, float l1,
        float cx2, float cy2, float cz2, float u2, float v2, float w2, float l2,
        uint baseColor, uint accentColor, Mat3D mat, byte style, ushort seed, bool cullBack)
    {
        float invTx = (float)(0.5 * W / cam.TanHalfX);
        float invTy = (float)(0.5 * H / cam.TanHalfY);
        float halfW = W * 0.5f, halfH = H * 0.5f;

        float iz0 = 1f / cz0, iz1 = 1f / cz1, iz2 = 1f / cz2;
        float sx0 = halfW + cx0 * iz0 * invTx, sy0 = halfH - cy0 * iz0 * invTy;
        float sx1 = halfW + cx1 * iz1 * invTx, sy1 = halfH - cy1 * iz1 * invTy;
        float sx2 = halfW + cx2 * iz2 * invTx, sy2 = halfH - cy2 * iz2 * invTy;

        float area = (sx1 - sx0) * (sy2 - sy0) - (sy1 - sy0) * (sx2 - sx0);
        if (cullBack ? area <= 0.25f : MathF.Abs(area) < 0.25f) return;
        if (area < 0)
        {
            (sx1, sx2) = (sx2, sx1); (sy1, sy2) = (sy2, sy1); (iz1, iz2) = (iz2, iz1);
            (u1, u2) = (u2, u1); (v1, v2) = (v2, v1); (w1, w2) = (w2, w1); (l1, l2) = (l2, l1);
        }

        float minX = MathF.Min(sx0, MathF.Min(sx1, sx2));
        float maxX = MathF.Max(sx0, MathF.Max(sx1, sx2));
        float minY = MathF.Min(sy0, MathF.Min(sy1, sy2));
        float maxY = MathF.Max(sy0, MathF.Max(sy1, sy2));
        if (maxX < 0 || minX >= W || maxY < 0 || minY >= H) return;

        int y0i = Math.Max(0, (int)MathF.Floor(minY));
        int y1i = Math.Min(H - 1, (int)MathF.Ceiling(maxY));
        if (y0i > y1i) return;

        if (_triCount >= _tris.Length) Array.Resize(ref _tris, _tris.Length * 2);
        int tid = _triCount++;
        _tris[tid] = new ScreenTri
        {
            X0 = sx0, Y0 = sy0, InvZ0 = iz0, U0 = u0 * iz0, V0 = v0 * iz0, W0 = w0 * iz0, L0 = l0 * iz0,
            X1 = sx1, Y1 = sy1, InvZ1 = iz1, U1 = u1 * iz1, V1 = v1 * iz1, W1 = w1 * iz1, L1 = l1 * iz1,
            X2 = sx2, Y2 = sy2, InvZ2 = iz2, U2 = u2 * iz2, V2 = v2 * iz2, W2 = w2 * iz2, L2 = l2 * iz2,
            MinY = y0i, MaxY = y1i,
            BaseColor = baseColor, AccentColor = accentColor, Mat = mat, Style = style, Seed = seed,
        };

        int b0 = y0i / BandH, b1 = y1i / BandH;
        for (int b = b0; b <= b1; b++)
        {
            int c = _bandCounts[b];
            var list = _bandLists[b];
            if (c >= list.Length) { Array.Resize(ref list, list.Length * 2); _bandLists[b] = list; }
            list[c] = tid;
            _bandCounts[b] = c + 1;
        }
    }

    /// <summary>Fill sky dome + rasterize all submitted world triangles across parallel horizontal bands.</summary>
    public void RasterizeWorld(ChaseCam3D cam, int maxWorkers)
    {
        var opts = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, maxWorkers) };
        float horizonY = (float)(H * (0.5 + cam.FwdZ / (2.0 * cam.TanHalfY)));
        float camYaw = (float)cam.Yaw;

        Parallel.For(0, _bands, opts, band =>
        {
            int yStart = band * BandH;
            int yEnd = Math.Min(H, yStart + BandH);
            DrawSkyBand(yStart, yEnd, horizonY, camYaw);

            int cnt = _bandCounts[band];
            var list = _bandLists[band];
            for (int i = 0; i < cnt; i++)
                RasterTriInBand(in _tris[list[i]], yStart, yEnd - 1);
        });
    }

    private void DrawSkyBand(int y0, int y1, float horizonY, float camYaw)
    {
        // Authentic San Diego twilight/midnight sky gradient from mc3.iso (sd_dusk_clear + sd_midnight_clear):
        // Zenith #080B1A -> Mid #1D1E3F -> Dusk lavender #44345E -> Warm horizon glow #8C4E4B / #C46042 toward west!
        var col = Color; var dep = InvDepth; int w = W;
        float westDir = -2.35f; // Sunset glow over San Diego Bay / Pacific
        for (int y = y0; y < y1; y++)
        {
            int row = y * w;
            float t = (horizonY - y) / Math.Max(40f, H * 0.62f);
            float baseR, baseG, baseB;
            if (t <= 0)
            {
                // Below horizon (ground haze fallback)
                baseR = 26f; baseG = 23f; baseB = 34f;
            }
            else if (t < 0.22f)
            {
                float u = t / 0.22f;
                baseR = 92f + (58f - 92f) * u;
                baseG = 56f + (44f - 56f) * u;
                baseB = 78f + (84f - 78f) * u;
            }
            else if (t < 0.58f)
            {
                float u = (t - 0.22f) / 0.36f;
                baseR = 58f + (22f - 58f) * u;
                baseG = 44f + (24f - 44f) * u;
                baseB = 84f + (54f - 84f) * u;
            }
            else
            {
                float u = Math.Clamp((t - 0.58f) / 0.42f, 0f, 1f);
                baseR = 22f + (8f - 22f) * u;
                baseG = 24f + (10f - 24f) * u;
                baseB = 54f + (24f - 54f) * u;
            }

            float glowBand = t > -0.02f && t < 0.32f ? (1f - MathF.Abs(t - 0.04f) / 0.28f) : 0f;
            if (glowBand < 0) glowBand = 0;
            glowBand *= glowBand;

            for (int x = 0; x < w; x++)
            {
                float r = baseR, g = baseG, b = baseB;
                if (glowBand > 0.01f)
                {
                    float az = camYaw + ((float)x / w - 0.5f) * 1.15f;
                    float sun = MathF.Max(0f, MathF.Cos(az - westDir));
                    float s2 = sun * sun * glowBand;
                    r += 118f * s2; g += 44f * s2; b += 18f * s2;
                }
                // Crisp subtle midnight stars high in sky
                if (t > 0.36f)
                {
                    int sx = (int)(x + camYaw * 380f) & 1023;
                    int hsh = (sx * 374761393 + y * 668265263) ^ (sx * 1274126177);
                    if ((hsh & 2047) == 0)
                    {
                        float star = MathF.Min(1f, (t - 0.36f) * 2.2f) * (110f + ((hsh >> 11) & 127));
                        r += star; g += star; b += star * 1.08f;
                    }
                }
                col[row + x] = PackBgra(r, g, b);
                dep[row + x] = 0f;
            }
        }
    }

    private void RasterTriInBand(in ScreenTri t, int bandY0, int bandY1)
    {
        int y0 = Math.Max(bandY0, t.MinY);
        int y1 = Math.Min(bandY1, t.MaxY);
        if (y0 > y1) return;

        float ax = t.X0, ay = t.Y0;
        float bx = t.X1 - ax, by = t.Y1 - ay;
        float dx = t.X2 - ax, dy = t.Y2 - ay;
        float det = bx * dy - by * dx;
        if (det <= 1e-6f) return;
        float invDet = 1f / det;

        int xMin = Math.Max(0, (int)MathF.Floor(MathF.Min(t.X0, MathF.Min(t.X1, t.X2))));
        int xMax = Math.Min(W - 1, (int)MathF.Ceiling(MathF.Max(t.X0, MathF.Max(t.X1, t.X2))));
        if (xMin > xMax) return;

        var col = Color; var dep = InvDepth; int w = W;
        float fogStart = FogStart, fogSpan = MathF.Max(1f, FogEnd - FogStart);
        float fogR = LampFogR, fogG = LampFogG, fogB = LampFogB;

        float br = (t.BaseColor >> 16) & 255, bg = (t.BaseColor >> 8) & 255, bb = t.BaseColor & 255;
        float ar = (t.AccentColor >> 16) & 255, ag = (t.AccentColor >> 8) & 255, ab = t.AccentColor & 255;

        // Precompute linear increments per pixel in X
        float dwbDx = dy * invDet, dwdDx = -by * invDet;

        for (int y = y0; y <= y1; y++)
        {
            float py = y + 0.5f - ay;
            float px0 = xMin + 0.5f - ax;
            float wb = (px0 * dy - py * dx) * invDet;
            float wd = (py * bx - px0 * by) * invDet;
            int row = y * w;
            bool entered = false;

            for (int x = xMin; x <= xMax; x++, wb += dwbDx, wd += dwdDx)
            {
                float wa = 1f - wb - wd;
                if (wa < -1e-5f || wb < -1e-5f || wd < -1e-5f)
                {
                    if (entered) break;
                    continue;
                }
                entered = true;

                float iz = t.InvZ0 * wa + t.InvZ1 * wb + t.InvZ2 * wd;
                int idx = row + x;
                if (iz <= dep[idx]) continue;
                dep[idx] = iz;

                float z = 1f / iz;
                float u = (t.U0 * wa + t.U1 * wb + t.U2 * wd) * z;
                float v = (t.V0 * wa + t.V1 * wb + t.V2 * wd) * z;
                float wVal = (t.W0 * wa + t.W1 * wb + t.W2 * wd) * z;
                float light = (t.L0 * wa + t.L1 * wb + t.L2 * wd) * z;

                float r, g, b;
                switch (t.Mat)
                {
                    case Mat3D.Road:
                        ShadeRoad(u, v, wVal, light, t.BaseColor * (1f / 16f), z, t.Style, out r, out g, out b);
                        break;
                    case Mat3D.Building:
                        ShadeBuilding(u, v, light, br, bg, bb, ar, ag, ab, t.Style, t.Seed, out r, out g, out b);
                        break;
                    case Mat3D.Water:
                        ShadeWater(u, v, z, out r, out g, out b);
                        break;
                    case Mat3D.Terrain:
                        ShadeTerrain(u, v, br, bg, bb, light, out r, out g, out b);
                        break;
                    case Mat3D.Emissive:
                        col[idx] = PackBgra(br, bg, bb);
                        continue;
                    default:
                        r = br * light; g = bg * light; b = bb * light;
                        break;
                }

                // Smooth San Diego dusk/midnight atmospheric distance fog
                if (z > fogStart)
                {
                    float f = (z - fogStart) / fogSpan;
                    if (f > 0.72f) f = 0.72f;
                    r += (fogR - r) * f;
                    g += (fogG - g) * f;
                    b += (fogB - b) * f;
                }
                col[idx] = PackBgra(r, g, b);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ShadeRoad(float uAcross, float vAlong, float wx, float wy, float halfW, float z, byte tStyle, out float r, out float g, out float b)
    {
        // uAcross in [-halfW, +halfW] in world units (7.5 u = 1 m); vAlong in world units; (wx, wy) = true world pos
        float absU = MathF.Abs(uAcross);
        float edge = halfW - absU;

        // Dark damp San Diego midnight asphalt with TextureCraft PCG3D periodic micro-grain LUT (~9cm aggregate)
        int gx = ((int)MathF.Floor(wx * 1.4f)) & MaterialNoise.TileMask;
        int gy = ((int)MathF.Floor(wy * 1.4f)) & MaterialNoise.TileMask;
        float grain = MaterialNoise.AsphaltGrain[(gy << 7) | gx] * 0.42f;
        r = 28f + grain; g = 30f + grain; b = 38f + grain;

        // Wet road sheen (mc3.iso m_roadShiniess = 0.61): glossy twilight reflection along tire tracks & grazing horizon
        float track = tStyle == 0 ? MathF.Abs(absU - halfW * 0.48f) : halfW * 0.25f;
        float wet = MathF.Max(0f, 1f - track / MathF.Max(16f, halfW * 0.46f));
        float grazing = MathF.Min(1f, z / 850f);
        r += wet * (6f + 12f * grazing);
        g += wet * (8f + 12f * grazing);
        b += wet * (14f + 22f * grazing);

        if (tStyle == 0)
        {
            if (edge < 4.0f)
            {
                // Raised concrete curb lip along sidewalk edge
                r = 62f; g = 65f; b = 75f;
            }
            else if (absU < 2.2f && absU > 0.6f && halfW > 36f)
            {
                // Iconic MC3 double-yellow California centerline
                r = 224f; g = 176f; b = 50f;
            }
            else if (halfW > 54f && MathF.Abs(absU - halfW * 0.50f) < 1.15f)
            {
                // Dashed white multi-lane divider
                float dash = vAlong - MathF.Floor(vAlong / 90f) * 90f;
                if (dash < 34f) { r = 188f; g = 194f; b = 208f; }
            }
            else if (edge < 8.0f && edge > 6.4f)
            {
                // Crisp white shoulder line
                r = 148f; g = 154f; b = 168f;
            }
        }

        // Per-pixel player headlight cone illumination (smooth ramp-in from bumper, zero hard cutoff!)
        float dx = wx - HeadX, dy = wy - HeadY;
        float fwd = dx * HeadDirX + dy * HeadDirY;
        if (fwd > -2f && fwd < 360f)
        {
            float lat = MathF.Abs(-dx * HeadDirY + dy * HeadDirX);
            float coneW = 18f + fwd * 0.25f;
            if (lat < coneW)
            {
                float frontFade = fwd < 30f ? (fwd + 2f) * (1f / 32f) : 1f;
                float ff = 1f - fwd * (1f / 360f);
                float fw = 1f - lat / coneW;
                float beam = frontFade * ff * ff * fw * 1.10f;
                r += 94f * beam; g += 90f * beam; b += 82f * beam;
            }
        }

        // Fast branchless per-pixel warm sodium streetlamp pools (zero trig per pixel!)
        float px = wx * 0.0049f; px -= MathF.Floor(px); px = 1f - MathF.Abs(px * 2f - 1f);
        float py = wy * 0.0049f; py -= MathF.Floor(py); py = 1f - MathF.Abs(py * 2f - 1f);
        float pool = px * py;
        if (pool > 0.25f)
        {
            float p = (pool - 0.25f) * 0.44f;
            r += 76f * p; g += 52f * p; b += 24f * p;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ShadeBuilding(
        float uWorld, float vHeight, float faceLight,
        float br, float bg, float bb, float ar, float ag, float ab,
        byte style, ushort seed, out float r, out float g, out float b)
    {
        // Architectural facade in world units (1 floor ≈ 3.6m = 27u, window bay ≈ 2.8m = 21u)
        float floorH = style == 1 ? 26f : 24f;
        float bayW = style == 1 ? 20f : 18f;
        int flr = (int)MathF.Floor(vHeight / floorH);
        int bay = (int)MathF.Floor(uWorld / bayW);
        float fy = (vHeight - flr * floorH) / floorH;
        float fx = (uWorld - bay * bayW) / bayW;

        r = br * faceLight; g = bg * faceLight; b = bb * faceLight;

        // Ground-floor Gaslamp / Downtown storefront neon & glowing lobbies!
        if (flr == 0)
        {
            if (fy > 0.72f && fy < 0.88f)
            {
                // Vibrant storefront neon strip (Gaslamp amber/cyan/magenta)
                r = ar; g = ag; b = ab;
                return;
            }
            if (fy > 0.14f && fy < 0.66f && fx > 0.14f && fx < 0.86f)
            {
                r = ar * 0.55f + 42f; g = ag * 0.55f + 36f; b = ab * 0.55f + 40f;
                return;
            }
        }
        else
        {
            // Upper floor windows (glass curtain wall for Style 1 skyscrapers, punched windows for Style 0/2/3/4)
            bool inWin = style == 1
                ? (fy > 0.18f && fy < 0.84f && fx > 0.08f && fx < 0.92f)
                : (fy > 0.24f && fy < 0.78f && fx > 0.20f && fx < 0.80f);
            if (inWin)
            {
                int wh = ((flr * 73856093) ^ (bay * 19349663) ^ (seed * 83492791)) & 255;
                int litCutoff = style == 1 ? 118 : (style == 0 ? 96 : 78);
                if (wh < litCutoff)
                {
                    // Warm tungsten office/apartment glow or cool cyan monitor glow
                    bool cool = (wh & 7) == 0;
                    float bright = 0.68f + (wh & 15) * 0.022f;
                    if (cool) { r = 132f * bright; g = 188f * bright; b = 235f * bright; }
                    else { r = 248f * bright; g = 204f * bright; b = 128f * bright; }
                }
                else
                {
                    // Dark reflective glass catching dusk sky
                    r = br * 0.62f + 16f; g = bg * 0.68f + 22f; b = bb * 0.85f + 38f;
                }
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ShadeWater(float u, float v, float z, out float r, out float g, out float b)
    {
        float wave = MathF.Sin(u * 0.055f + v * 0.032f) * MathF.Cos(u * 0.021f - v * 0.064f);
        float sheen = MathF.Max(0f, wave) * MathF.Min(1f, z / 700f);
        r = 14f + 42f * sheen;
        g = 26f + 36f * sheen;
        b = 48f + 56f * sheen;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ShadeTerrain(float u, float v, float br, float bg, float bb, float light, out float r, out float g, out float b)
    {
        int gx = (int)MathF.Floor(u * 0.04f), gy = (int)MathF.Floor(v * 0.04f);
        float n = (((gx * 73856093 ^ gy * 19349663) & 15) - 7.5f) * 0.6f;
        r = br * light + n; g = bg * light + n; b = bb * light + n;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint PackBgra(float r, float g, float b)
    {
        uint rb = (uint)(r <= 0f ? 0 : r >= 255f ? 255 : (int)r);
        uint gb = (uint)(g <= 0f ? 0 : g >= 255f ? 255 : (int)g);
        uint bb = (uint)(b <= 0f ? 0 : b >= 255f ? 255 : (int)b);
        return 0xFF000000u | (rb << 16) | (gb << 8) | bb;
    }
}
