using System.Reflection;
using System.Text;
using static Racer.Core.Mathx;

namespace Racer.Core;

public enum SanDiegoSurface : byte { CityBlock, Road, Sidewalk, Park, Water, Beach }

public readonly record struct SdNode(float X, float Y, float Z, byte District, byte Flags);
public readonly record struct SdEdge(ushort U, ushort V, float Width, byte Lanes, byte District, byte Flags);
public readonly record struct SdBuilding(float X, float Y, float BaseZ, float HalfW, float HalfD, float Height, float Rot, byte District, byte Style, ushort Seed);
public readonly record struct SdLamp(float X, float Y, float Z, byte Kind);
public readonly record struct SdPalm(float X, float Y, float Z, float Height);

/// <summary>
/// San Diego reconstruction built from Midnight Club 3 source data (AIB unified carriageway road graph,
/// collision wall footprints + supplemental urban blocks, streetlamps, and .rac race circuits).
/// Includes spatial-grid NearestNode lookup, node degrees for junction rendering, and zero-alloc A* route caching.
/// </summary>
public sealed partial class SanDiegoMap
{
    private static readonly SanDiegoMap Original = Load();
    public static SanDiegoMap Current { get; private set; } = Original;

    public float MapW { get; private set; }
    public float MapH { get; private set; }
    public float Scale { get; private set; } = 7.5f;
    public float OriginXMeters { get; private set; }
    public float OriginZMeters { get; private set; }

    public int GridW { get; private set; }
    public int GridH { get; private set; }
    public float CellU { get; private set; }
    public short[] HeightCm { get; private set; } = [];
    public byte[] Surface { get; private set; } = [];

    public SdNode[] Nodes { get; private set; } = [];
    public SdEdge[] Edges { get; private set; } = [];
    public byte[] NodeDegree { get; private set; } = [];
    public float[] NodeMaxWidth { get; private set; } = [];
    public SdBuilding[] Buildings { get; private set; } = [];
    public SdLamp[] Lamps { get; private set; } = [];
    public SdPalm[] Palms { get; private set; } = [];
    public Place[] Spawns { get; set; } = [];
    public Place[] Shops { get; private set; } = [];
    public Place[] Races { get; private set; } = [];

    private int[] _adjStart = [];
    private (int To, float Cost)[] _adjItems = [];
    public const float SpatialCell = 240f;
    public int SpW { get; private set; }
    public int SpH { get; private set; }
    public int[] BldStart { get; private set; } = [];
    public int[] BldItems { get; private set; } = [];
    public int[] EdgeStart { get; private set; } = [];
    public int[] EdgeItems { get; private set; } = [];
    public int[] NodeStart { get; private set; } = [];
    public int[] NodeItems { get; private set; } = [];
    public int[] LampStart { get; private set; } = [];
    public int[] LampItems { get; private set; } = [];
    public int[] PalmStart { get; private set; } = [];
    public int[] PalmItems { get; private set; } = [];

    // Per-thread reusable A* scratch buffers + edge-snapped route cache (eliminates per-frame allocs & mid-block detours!)
    [ThreadStatic] private static float[]? _gScore;
    [ThreadStatic] private static int[]? _prev;
    [ThreadStatic] private static int[]? _stamp;
    [ThreadStatic] private static int _gen;
    [ThreadStatic] private static PriorityQueue<int, float>? _pq;
    [ThreadStatic] private static (SanDiegoMap Map, int U, int V, int Dst, List<Pt> ChainU, float CostU, List<Pt> ChainV, float CostV)? _routeCache;

    private static SanDiegoMap Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("sandiego.bin")
            ?? throw new InvalidOperationException("sandiego.bin is not embedded");
        using var r = new BinaryReader(stream, Encoding.UTF8);
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "SDMG") throw new InvalidDataException("Bad sandiego.bin magic");
        if (r.ReadUInt32() != 1) throw new InvalidDataException("Unsupported sandiego.bin version");

        var m = new SanDiegoMap
        {
            MapW = r.ReadSingle(),
            MapH = r.ReadSingle(),
            Scale = r.ReadSingle(),
            OriginXMeters = r.ReadSingle(),
            OriginZMeters = r.ReadSingle(),
            GridW = r.ReadUInt16(),
            GridH = r.ReadUInt16(),
            CellU = r.ReadSingle(),
        };
        int gn = m.GridW * m.GridH;
        m.HeightCm = new short[gn];
        for (int i = 0; i < gn; i++) m.HeightCm[i] = r.ReadInt16();
        m.Surface = r.ReadBytes(gn);

        int nn = (int)r.ReadUInt32();
        m.Nodes = new SdNode[nn];
        for (int i = 0; i < nn; i++) m.Nodes[i] = new SdNode(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadByte(), r.ReadByte());

        int ne = (int)r.ReadUInt32();
        m.Edges = new SdEdge[ne];
        for (int i = 0; i < ne; i++) m.Edges[i] = new SdEdge(r.ReadUInt16(), r.ReadUInt16(), r.ReadSingle(), r.ReadByte(), r.ReadByte(), r.ReadByte());

        int nb = (int)r.ReadUInt32();
        m.Buildings = new SdBuilding[nb];
        for (int i = 0; i < nb; i++)
            m.Buildings[i] = new SdBuilding(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadByte(), r.ReadByte(), r.ReadUInt16());

        int nl = (int)r.ReadUInt32();
        m.Lamps = new SdLamp[nl];
        for (int i = 0; i < nl; i++) m.Lamps[i] = new SdLamp(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadByte());

        int np = (int)r.ReadUInt32();
        m.Palms = new SdPalm[np];
        for (int i = 0; i < np; i++) m.Palms[i] = new SdPalm(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        static string Str(BinaryReader br) => Encoding.UTF8.GetString(br.ReadBytes(br.ReadByte()));

        int ns = (int)r.ReadUInt32();
        m.Shops = new Place[ns];
        for (int i = 0; i < ns; i++)
        {
            string id = Str(r), name = Str(r), color = Str(r);
            float sx = r.ReadSingle(), sy = r.ReadSingle(), sa = r.ReadSingle();
            m.Shops[i] = new Place { Id = id, Name = name, Color = color, X = sx, Y = sy, A = sa };
        }

        int nr = (int)r.ReadUInt32();
        m.Races = new Place[nr];
        for (int i = 0; i < nr; i++)
        {
            string id = Str(r), name = Str(r);
            int prize = r.ReadInt32();
            float pace = r.ReadSingle(), rx = r.ReadSingle(), ry = r.ReadSingle();
            int ng = (int)r.ReadUInt32();
            var gates = new Pt[ng];
            for (int g = 0; g < ng; g++) gates[g] = new Pt(r.ReadSingle(), r.ReadSingle());
            m.Races[i] = new Place { Id = id, Name = name, Color = "#ffd23f", X = rx, Y = ry, Gates = gates, Speed = pace, Prize = prize };
        }

        m.BuildIndices();
        return m;
    }

    private void BuildIndices()
    {
        int nn = Nodes.Length;
        NodeDegree = new byte[nn];
        NodeMaxWidth = new float[nn];
        var lists = new List<(int To, float Cost)>[nn];
        for (int i = 0; i < nn; i++) lists[i] = [];
        for (int i = 0; i < Edges.Length; i++)
        {
            var e = Edges[i];
            var a = Nodes[e.U]; var b = Nodes[e.V];
            float d = (float)Sim.Hypot(b.X - a.X, b.Y - a.Y);
            lists[e.U].Add((e.V, d));
            lists[e.V].Add((e.U, d));
            if (NodeDegree[e.U] < 255) NodeDegree[e.U]++;
            if (NodeDegree[e.V] < 255) NodeDegree[e.V]++;
            if (e.Width > NodeMaxWidth[e.U]) NodeMaxWidth[e.U] = e.Width;
            if (e.Width > NodeMaxWidth[e.V]) NodeMaxWidth[e.V] = e.Width;
        }
        _adjStart = new int[nn + 1];
        int total = 0;
        for (int i = 0; i < nn; i++) { _adjStart[i] = total; total += lists[i].Count; }
        _adjStart[nn] = total;
        _adjItems = new (int, float)[total];
        for (int i = 0; i < nn; i++) lists[i].CopyTo(_adjItems, _adjStart[i]);

        SpW = (int)Math.Ceiling(MapW / SpatialCell) + 1;
        SpH = (int)Math.Ceiling(MapH / SpatialCell) + 1;
        int cells = SpW * SpH;

        (int[] start, int[] items) IndexBoxes(int count, Func<int, (float x0, float y0, float x1, float y1)> bounds)
        {
            var cnt = new int[cells + 1];
            for (int i = 0; i < count; i++)
            {
                var (x0, y0, x1, y1) = bounds(i);
                int gx0 = Math.Clamp((int)Math.Floor(x0 / SpatialCell), 0, SpW - 1);
                int gx1 = Math.Clamp((int)Math.Floor(x1 / SpatialCell), 0, SpW - 1);
                int gy0 = Math.Clamp((int)Math.Floor(y0 / SpatialCell), 0, SpH - 1);
                int gy1 = Math.Clamp((int)Math.Floor(y1 / SpatialCell), 0, SpH - 1);
                for (int gy = gy0; gy <= gy1; gy++)
                    for (int gx = gx0; gx <= gx1; gx++) cnt[gy * SpW + gx + 1]++;
            }
            for (int i = 0; i < cells; i++) cnt[i + 1] += cnt[i];
            var it = new int[cnt[cells]];
            var fill = new int[cells];
            for (int i = 0; i < count; i++)
            {
                var (x0, y0, x1, y1) = bounds(i);
                int gx0 = Math.Clamp((int)Math.Floor(x0 / SpatialCell), 0, SpW - 1);
                int gx1 = Math.Clamp((int)Math.Floor(x1 / SpatialCell), 0, SpW - 1);
                int gy0 = Math.Clamp((int)Math.Floor(y0 / SpatialCell), 0, SpH - 1);
                int gy1 = Math.Clamp((int)Math.Floor(y1 / SpatialCell), 0, SpH - 1);
                for (int gy = gy0; gy <= gy1; gy++)
                    for (int gx = gx0; gx <= gx1; gx++) { int c = gy * SpW + gx; it[cnt[c] + fill[c]++] = i; }
            }
            return (cnt, it);
        }

        (BldStart, BldItems) = IndexBoxes(Buildings.Length, i => { var b = Buildings[i]; return (b.X - b.HalfW, b.Y - b.HalfD, b.X + b.HalfW, b.Y + b.HalfD); });
        (EdgeStart, EdgeItems) = IndexBoxes(Edges.Length, i =>
        {
            var e = Edges[i]; var a = Nodes[e.U]; var b = Nodes[e.V]; float pad = e.Width * 0.5f;
            return (Math.Min(a.X, b.X) - pad, Math.Min(a.Y, b.Y) - pad, Math.Max(a.X, b.X) + pad, Math.Max(a.Y, b.Y) + pad);
        });
        (NodeStart, NodeItems) = IndexBoxes(Nodes.Length, i => { var n = Nodes[i]; return (n.X, n.Y, n.X, n.Y); });
        (LampStart, LampItems) = IndexBoxes(Lamps.Length, i => { var l = Lamps[i]; return (l.X, l.Y, l.X, l.Y); });
        (PalmStart, PalmItems) = IndexBoxes(Palms.Length, i => { var p = Palms[i]; return (p.X, p.Y, p.X, p.Y); });
    }

    public double HeightAt(double x, double y)
    {
        double fx = Clamp(x / CellU, 0, GridW - 1.001);
        double fy = Clamp(y / CellU, 0, GridH - 1.001);
        int ix = (int)fx, iy = (int)fy;
        double tx = fx - ix, ty = fy - iy;
        double h00 = HeightCm[iy * GridW + ix] * (Scale / 100.0);
        double h10 = HeightCm[iy * GridW + ix + 1] * (Scale / 100.0);
        double h01 = HeightCm[(iy + 1) * GridW + ix] * (Scale / 100.0);
        double h11 = HeightCm[(iy + 1) * GridW + ix + 1] * (Scale / 100.0);
        return (h00 * (1 - tx) + h10 * tx) * (1 - ty) + (h01 * (1 - tx) + h11 * tx) * ty;
    }

    /// <summary>
    /// Exact visual road-surface elevation at (x, y): +1.12u on elevated octagonal intersection hubs
    /// (degree &gt;= 3 junctions in WorldMesh3D) smoothly blending to +0.80u on road strips so car tires
    /// and grounded contact shadows sit flush everywhere without sinking at intersections.
    /// </summary>
    public double RoadSurfaceZ(double x, double y)
    {
        double baseZ = HeightAt(x, y);
        int cgx = Math.Clamp((int)Math.Floor(x / SpatialCell), 0, SpW - 1);
        int cgy = Math.Clamp((int)Math.Floor(y / SpatialCell), 0, SpH - 1);
        double bestLift = 0.0;
        int gx0 = Math.Max(0, cgx - 1), gx1 = Math.Min(SpW - 1, cgx + 1);
        int gy0 = Math.Max(0, cgy - 1), gy1 = Math.Min(SpH - 1, cgy + 1);
        for (int gy = gy0; gy <= gy1; gy++)
            for (int gx = gx0; gx <= gx1; gx++)
            {
                int cell = gy * SpW + gx;
                for (int j = NodeStart[cell]; j < NodeStart[cell + 1]; j++)
                {
                    int ni = NodeItems[j];
                    if (NodeDegree[ni] < 3) continue;
                    var n = Nodes[ni];
                    double rad = Math.Clamp(NodeMaxWidth[ni] * 0.56, 36.0, 115.0);
                    double dx = x - n.X, dy = y - n.Y;
                    double d2 = dx * dx + dy * dy;
                    if (d2 >= rad * rad) continue;
                    double d = Math.Sqrt(d2);
                    // Octagon apothem is cos(pi/8) = 0.9239 * rad; keep full +0.32u lift across hub interior and blend cleanly at apron edge
                    double inner = rad * 0.88;
                    double t = d <= inner ? 1.0 : Clamp((rad - d) / Math.Max(1.0, rad - inner), 0.0, 1.0);
                    if (t > bestLift) bestLift = t;
                }
            }
        return baseZ + 0.80 + 0.32 * bestLift;
    }

    /// <summary>Terrain pitch &amp; roll in CarRaster3D sign convention (+pitch tilts nose down, +roll tilts right side down).</summary>
    public (double Pitch, double Roll) SlopeAt(double x, double y, double heading)
    {
        double ca = Math.Cos(heading), sa = Math.Sin(heading);
        double hF = HeightAt(x + ca * 14.0, y + sa * 14.0);
        double hB = HeightAt(x - ca * 14.0, y - sa * 14.0);
        double hR = HeightAt(x - sa * 9.0, y + ca * 9.0);
        double hL = HeightAt(x + sa * 9.0, y - ca * 9.0);
        double pitch = Clamp((hB - hF) / 28.0, -0.18, 0.18);
        double roll = Clamp((hL - hR) / 18.0, -0.15, 0.15);
        return (pitch, roll);
    }

    public SanDiegoSurface SurfaceAt(double x, double y)
    {
        int ix = Math.Clamp((int)(x / CellU), 0, GridW - 1);
        int iy = Math.Clamp((int)(y / CellU), 0, GridH - 1);
        var surface = (SanDiegoSurface)Surface[iy * GridW + ix];
        if (_addedRoads?.Contains(x, y) == true) return SanDiegoSurface.Road;
        if (surface == SanDiegoSurface.Road && _removedRoads?.Contains(x, y) == true) return SanDiegoSurface.CityBlock;
        return surface;
    }

    /// <summary>O(1) spatial-grid nearest road node lookup with expanding ring fallback.</summary>
    public int NearestNode(double x, double y)
    {
        int cgx = Math.Clamp((int)Math.Floor(x / SpatialCell), 0, SpW - 1);
        int cgy = Math.Clamp((int)Math.Floor(y / SpatialCell), 0, SpH - 1);
        int best = -1; double bestD = double.PositiveInfinity;
        for (int rad = 1; rad <= 4 && best < 0; rad++)
        {
            int gx0 = Math.Max(0, cgx - rad), gx1 = Math.Min(SpW - 1, cgx + rad);
            int gy0 = Math.Max(0, cgy - rad), gy1 = Math.Min(SpH - 1, cgy + rad);
            for (int gy = gy0; gy <= gy1; gy++)
                for (int gx = gx0; gx <= gx1; gx++)
                {
                    int cell = gy * SpW + gx;
                    for (int k = NodeStart[cell]; k < NodeStart[cell + 1]; k++)
                    {
                        int i = NodeItems[k];
                        double dx = Nodes[i].X - x, dy = Nodes[i].Y - y, d2 = dx * dx + dy * dy;
                        if (d2 < bestD) { bestD = d2; best = i; }
                    }
                }
        }
        if (best >= 0) return best;
        for (int i = 0; i < Nodes.Length; i++)
        {
            double dx = Nodes[i].X - x, dy = Nodes[i].Y - y, d2 = dx * dx + dy * dy;
            if (d2 < bestD) { bestD = d2; best = i; }
        }
        return Math.Max(0, best);
    }

    /// <summary>Find the nearest unified road edge (U, V) so cars mid-block never snap to parallel side streets.</summary>
    private (int U, int V) NearestEdge(double x, double y)
    {
        int cgx = Math.Clamp((int)Math.Floor(x / SpatialCell), 0, SpW - 1);
        int cgy = Math.Clamp((int)Math.Floor(y / SpatialCell), 0, SpH - 1);
        int bestE = -1;
        double bestD2 = double.PositiveInfinity;
        for (int rad = 1; rad <= 3 && bestE < 0; rad++)
        {
            int gx0 = Math.Max(0, cgx - rad), gx1 = Math.Min(SpW - 1, cgx + rad);
            int gy0 = Math.Max(0, cgy - rad), gy1 = Math.Min(SpH - 1, cgy + rad);
            for (int gy = gy0; gy <= gy1; gy++)
                for (int gx = gx0; gx <= gx1; gx++)
                {
                    int cell = gy * SpW + gx;
                    for (int k = EdgeStart[cell]; k < EdgeStart[cell + 1]; k++)
                    {
                        int ei = EdgeItems[k];
                        var e = Edges[ei];
                        var a = Nodes[e.U]; var b = Nodes[e.V];
                        double dx = b.X - a.X, dy = b.Y - a.Y;
                        double len2 = dx * dx + dy * dy;
                        double t = len2 > 1e-4 ? Clamp(((x - a.X) * dx + (y - a.Y) * dy) / len2, 0, 1) : 0;
                        double px = a.X + dx * t - x, py = a.Y + dy * t - y;
                        double d2 = px * px + py * py;
                        if (d2 < bestD2) { bestD2 = d2; bestE = ei; }
                    }
                }
        }
        if (bestE >= 0) return (Edges[bestE].U, Edges[bestE].V);
        int n = NearestNode(x, y);
        return (n, n);
    }

    /// <summary>Cached edge-snapped A* street route through San Diego's unified carriageway road graph.</summary>
    public List<Pt> FindRoute(double ax, double ay, double bx, double by)
    {
        var startPt = new Pt(ax, ay);
        var endPt = new Pt(bx, by);
        if (Sim.Hypot(bx - ax, by - ay) < 160) return [startPt, endPt];

        var (u, v) = NearestEdge(ax, ay);
        int dst = NearestNode(bx, by);
        if (u == dst && v == dst) return [startPt, endPt];

        List<Pt> chainU, chainV;
        float costU, costV;
        if (_routeCache is { } hit && hit.Map == this && hit.U == u && hit.V == v && hit.Dst == dst)
        {
            chainU = hit.ChainU; costU = hit.CostU;
            chainV = hit.ChainV; costV = hit.CostV;
        }
        else
        {
            (chainU, costU) = ComputeNodeChain(u, dst);
            (chainV, costV) = v == u ? (chainU, costU) : ComputeNodeChain(v, dst);
            _routeCache = (this, u, v, dst, chainU, costU, chainV, costV);
        }

        double dU = Sim.Hypot(Nodes[u].X - ax, Nodes[u].Y - ay) + costU;
        double dV = Sim.Hypot(Nodes[v].X - ax, Nodes[v].Y - ay) + costV;
        var chain = dV < dU ? chainV : chainU;
        if (chain.Count == 0) return [startPt, endPt];

        int firstIdx = 0;
        while (firstIdx + 1 < chain.Count)
        {
            var p0 = chain[firstIdx];
            var p1 = chain[firstIdx + 1];
            double vx = p1.X - p0.X, vy = p1.Y - p0.Y;
            double dot = (ax - p0.X) * vx + (ay - p0.Y) * vy;
            if (dot > 0 || Street.Distance(p0, startPt) < 65) firstIdx++;
            else break;
        }

        var result = new List<Pt>(chain.Count - firstIdx + 2) { startPt };
        for (int i = firstIdx; i < chain.Count; i++)
        {
            var pt = chain[i];
            if (Street.Distance(pt, result[^1]) < 45) continue;
            if (Street.Distance(pt, endPt) < 45) continue;
            result.Add(pt);
        }
        result.Add(endPt);
        return result;
    }

    private (List<Pt> Chain, float Cost) ComputeNodeChain(int src, int dst)
    {
        if (src == dst) return ([new Pt(Nodes[dst].X, Nodes[dst].Y)], 0f);
        int nn = Nodes.Length;
        var gScore = _gScore ??= new float[nn];
        var prev = _prev ??= new int[nn];
        var stamp = _stamp ??= new int[nn];
        if (gScore.Length < nn)
        {
            _gScore = gScore = new float[nn];
            _prev = prev = new int[nn];
            _stamp = stamp = new int[nn];
        }
        int gen = ++_gen;
        if (gen == 0) { Array.Clear(stamp); gen = ++_gen; }
        var pq = _pq ??= new PriorityQueue<int, float>(256);
        pq.Clear();

        var dstN = Nodes[dst];
        float H(int idx) => (float)Sim.Hypot(Nodes[idx].X - dstN.X, Nodes[idx].Y - dstN.Y);
        stamp[src] = gen;
        gScore[src] = 0;
        prev[src] = -1;
        pq.Enqueue(src, H(src));

        bool found = false;
        while (pq.TryDequeue(out int u, out float f))
        {
            if (u == dst) { found = true; break; }
            if (f > gScore[u] + H(u) + 1f) continue;
            int s0 = _adjStart[u], s1 = _adjStart[u + 1];
            for (int k = s0; k < s1; k++)
            {
                var (v, cost) = _adjItems[k];
                float ng = gScore[u] + cost;
                if (stamp[v] != gen || ng < gScore[v])
                {
                    stamp[v] = gen;
                    gScore[v] = ng;
                    prev[v] = u;
                    pq.Enqueue(v, ng + H(v));
                }
            }
        }
        if (!found) return ([], 1e9f);
        var chain = new List<Pt>();
        for (int cur = dst; cur != -1; cur = prev[cur])
            chain.Add(new Pt(Nodes[cur].X, Nodes[cur].Y));
        chain.Reverse();
        return (chain, gScore[dst]);
    }
}
