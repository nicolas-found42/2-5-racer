using Clipper2Lib;

namespace Racer.Core;

/// <summary>One continuous road between two junctions, as a smooth centre line in metres.</summary>
public sealed class CityStreet
{
    public PathD Line = [];
    public double Half;
    public int Lanes;
    public byte District;
    /// <summary>Whether each end meets other streets (rather than being a dead end).</summary>
    public bool JoinA, JoinB;
    public double X0, Y0, X1, Y1;
}

/// <summary>A painted road mark: a strip of constant width along a path, in metres.</summary>
public readonly record struct RoadMark(PathD Path, double Width, RoadPaint Paint);

public enum RoadPaint : byte { White, Yellow }

/// <summary>
/// The street plan drawn from San Diego's road graph, in metres. The graph is a loose net of straight, overlapping strips;
/// the plan joins them into smooth streets, merges their surfaces into one carriageway with rounded kerb returns at every
/// corner, and lays lane lines, stop lines and crosswalks that end where junctions begin.
/// </summary>
public sealed class CityPlan
{
    public const double UnitsPerMetre = 7.5;
    /// <summary>California standards: 6 in kerb face, and a 6 in wide kerb top.</summary>
    public const double KerbHeight = 0.15, KerbWidth = 0.15;
    /// <summary>Pavement from the kerb to the property line.</summary>
    public const double SidewalkWidth = 3.6;
    /// <summary>Radius of the kerb where two streets meet.</summary>
    private const double CornerRadius = 7.0;
    private const int Precision = 3;

    public static CityPlan Current => SanDiegoMap.Current.Plan;

    public readonly List<CityStreet> Streets = [];
    /// <summary>Everything cars drive on, out to the face of the kerb.</summary>
    public readonly PathsD Carriageway;
    /// <summary>The carriageway plus its kerbs, and plus its sidewalks.</summary>
    public readonly PathsD KerbOuter, SidewalkOuter;
    /// <summary>The bay, and the parks: grid cells joined and rounded into smooth shapes. Neither covers a street.</summary>
    public readonly PathsD Water, Park;
    public readonly List<RoadMark> Marks = [];
    public readonly SanDiegoMap Map;

    private const double IndexCell = 64;
    private readonly Dictionary<(int, int), List<CityStreet>> _index = [];

    public CityPlan(SanDiegoMap map)
    {
        Map = map;
        BuildStreets();
        (Water, Park) = Shores();
        foreach (var s in Streets)
            for (int gx = (int)Math.Floor(s.X0 / IndexCell); gx <= (int)Math.Floor(s.X1 / IndexCell); gx++)
                for (int gy = (int)Math.Floor(s.Y0 / IndexCell); gy <= (int)Math.Floor(s.Y1 / IndexCell); gy++)
                    (_index.TryGetValue((gx, gy), out var list) ? list : _index[(gx, gy)] = []).Add(s);

        var strips = new PathsD();
        foreach (var s in Streets) strips.AddRange(Strip(s, s.Half));
        var road = Clipper.Union(strips, FillRule.NonZero);
        // Growing then shrinking rounds the inside corners and closes slits too narrow to be a median.
        road = Offset(Offset(road, CornerRadius), -CornerRadius);
        road.RemoveAll(p => Clipper.Area(p) is < 0 and > -90); // small leftover islands
        Carriageway = Clipper.SimplifyPaths(road, 0.02);
        // Bucket polygon edges by northing. Point tests use the actual rounded kerbs, including junctions.
        foreach (var ring in Carriageway)
        {
            var a = ring[^1];
            foreach (var b in ring)
            {
                for (int y = Band(Math.Min(a.y, b.y)); y <= Band(Math.Max(a.y, b.y)); y++)
                    (_edges.TryGetValue(y, out var row) ? row : _edges[y] = []).Add((a, b));
                a = b;
            }
        }
        KerbOuter = Offset(Carriageway, KerbWidth);
        SidewalkOuter = Offset(Carriageway, SidewalkWidth);
        foreach (var s in Streets) Paint(s);
    }

    private static PathsD Offset(PathsD p, double d) => Clipper.InflatePaths(p, d, JoinType.Round, EndType.Polygon, 2, Precision, 0.03);

    private static PathsD Strip(CityStreet s, double half) =>
        Clipper.InflatePaths([s.Line], half, JoinType.Round, EndType.Round, 2, Precision, 0.03);

    // ----- streets -----
    private void BuildStreets()
    {
        var sd = Map;
        var at = new List<int>[sd.Nodes.Length];
        for (int i = 0; i < at.Length; i++) at[i] = [];
        for (int i = 0; i < sd.Edges.Length; i++) { at[sd.Edges[i].U].Add(i); at[sd.Edges[i].V].Add(i); }
        var used = new bool[sd.Edges.Length];

        // A street runs on through a node where exactly two edges of the same width meet without a sharp turn.
        bool Through(int node, int e0, out int e1)
        {
            e1 = -1;
            if (at[node].Count != 2) return false;
            e1 = at[node][0] == e0 ? at[node][1] : at[node][0];
            if (used[e1] || Math.Abs(sd.Edges[e0].Width - sd.Edges[e1].Width) > 1) return false;
            var (ax, ay) = Dir(e0, node); var (bx, by) = Dir(e1, node);
            return ax * bx + ay * by < 0.2;
        }
        (double, double) Dir(int e, int from)
        {
            var a = sd.Nodes[from]; var b = sd.Nodes[sd.Edges[e].U == from ? sd.Edges[e].V : sd.Edges[e].U];
            double l = Math.Max(1e-6, Sim.Hypot(b.X - a.X, b.Y - a.Y));
            return ((b.X - a.X) / l, (b.Y - a.Y) / l);
        }
        for (int i = 0; i < used.Length; i++)
        {
            if (used[i]) continue;
            used[i] = true;
            var e = sd.Edges[i];
            var chain = new LinkedList<int>([e.U, e.V]);
            for (int cur = i; Through(chain.Last!.Value, cur, out int next); cur = next)
            { used[next] = true; chain.AddLast(sd.Edges[next].U == chain.Last!.Value ? sd.Edges[next].V : sd.Edges[next].U); }
            for (int cur = i; Through(chain.First!.Value, cur, out int next); cur = next)
            { used[next] = true; chain.AddFirst(sd.Edges[next].U == chain.First!.Value ? sd.Edges[next].V : sd.Edges[next].U); }
            var line = new PathD(chain.Select(n => new PointD(sd.Nodes[n].X / UnitsPerMetre, sd.Nodes[n].Y / UnitsPerMetre)));
            Streets.Add(Measure(new CityStreet
            {
                Line = Clipper.SimplifyPath(Smooth(line), 0.01, false), Half = e.Width / UnitsPerMetre / 2, Lanes = e.Lanes, District = e.District,
                JoinA = at[chain.First!.Value].Count > 1, JoinB = at[chain.Last!.Value].Count > 1,
            }));
        }
    }

    // ----- water and parks -----
    private (PathsD Water, PathsD Park) Shores()
    {
        int w = Map.GridW, h = Map.GridH;
        double cell = Map.CellU / UnitsPerMetre;
        // Low ground far inland is marked as water too. Only the largest body, the bay, really is.
        var body = new int[w * h];
        int best = 0, bestCount = 0, bodies = 0;
        var queue = new Queue<int>();
        for (int i = 0; i < body.Length; i++)
        {
            if (body[i] != 0 || Map.Surface[i] != (byte)SanDiegoSurface.Water) continue;
            int count = 0; body[i] = ++bodies; queue.Enqueue(i);
            while (queue.TryDequeue(out int c))
            {
                count++;
                foreach (int n in (int[])[c % w > 0 ? c - 1 : c, c % w < w - 1 ? c + 1 : c, c >= w ? c - w : c, c < w * (h - 1) ? c + w : c])
                    if (body[n] == 0 && Map.Surface[n] == (byte)SanDiegoSurface.Water) { body[n] = bodies; queue.Enqueue(n); }
            }
            if (count > bestCount) { bestCount = count; best = bodies; }
        }
        PathsD Merge(Func<int, bool> pick, double round)
        {
            var cells = new PathsD();
            for (int i = 0; i < body.Length; i++)
            {
                if (!pick(i)) continue;
                double x = i % w * cell, y = i / w * cell;
                cells.Add([new(x, y), new(x + cell, y), new(x + cell, y + cell), new(x, y + cell)]);
            }
            var merged = Clipper.Union(cells, FillRule.NonZero);
            // Closing then opening turns the staircase of cells into a soft outline.
            return Offset(Offset(Offset(merged, round), -2 * round), round);
        }
        return (Merge(i => body[i] == best, 14), Merge(i => Map.Surface[i] == (byte)SanDiegoSurface.Park || (body[i] != 0 && body[i] != best), 12));
    }

    private static CityStreet Measure(CityStreet s)
    {
        s.X0 = s.Line.Min(p => p.x) - s.Half; s.X1 = s.Line.Max(p => p.x) + s.Half;
        s.Y0 = s.Line.Min(p => p.y) - s.Half; s.Y1 = s.Line.Max(p => p.y) + s.Half;
        return s;
    }

    /// <summary>How far a bend may leave the map's own corner, which routes, rivals and barriers still go by.</summary>
    private const double BendCut = 1.5;

    /// <summary>Replaces every corner with a parabola between points on its two sides. The ends stay where they are.</summary>
    private static PathD Smooth(PathD p)
    {
        if (p.Count < 3) return p;
        var o = new PathD { p[0] };
        for (int i = 1; i + 1 < p.Count; i++)
        {
            PointD a = p[i - 1], c = p[i], b = p[i + 1];
            double la = Math.Max(1e-6, Sim.Hypot(a.x - c.x, a.y - c.y)), lb = Math.Max(1e-6, Sim.Hypot(b.x - c.x, b.y - c.y));
            double ax = (a.x - c.x) / la, ay = (a.y - c.y) / la, bx = (b.x - c.x) / lb, by = (b.y - c.y) / lb;
            // A parabola that starts t from the corner passes it at a quarter of the sum of both arms.
            double t = Math.Min(Math.Min(la, lb) / 2, 4 * BendCut / Math.Max(1e-6, Sim.Hypot(ax + bx, ay + by)));
            const int steps = 10;
            for (int k = 0; k <= steps; k++)
            {
                double u = k / (double)steps, wa = (1 - u) * (1 - u) * t, wb = u * u * t;
                o.Add(new PointD(c.x + ax * wa + bx * wb, c.y + ay * wa + by * wb));
            }
        }
        o.Add(p[^1]);
        return o;
    }

    public IEnumerable<CityStreet> Near(double x0, double y0, double x1, double y1)
    {
        var seen = new HashSet<CityStreet>();
        for (int gx = (int)Math.Floor(x0 / IndexCell); gx <= (int)Math.Floor(x1 / IndexCell); gx++)
            for (int gy = (int)Math.Floor(y0 / IndexCell); gy <= (int)Math.Floor(y1 / IndexCell); gy++)
                if (_index.TryGetValue((gx, gy), out var list))
                    foreach (var s in list)
                        if (s.X1 >= x0 && s.X0 <= x1 && s.Y1 >= y0 && s.Y0 <= y1 && seen.Add(s)) yield return s;
    }

    /// <summary>Distance in metres from a point to the nearest kerb face: negative on the carriageway.</summary>
    public double KerbDistance(double x, double y, double reach = 40)
    {
        double best = reach;
        foreach (var s in Near(x - reach, y - reach, x + reach, y + reach)) best = Math.Min(best, Distance(s.Line, x, y) - s.Half);
        return best;
    }

    public static double Distance(PathD line, double x, double y)
    {
        double best = double.MaxValue;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            double ax = line[i].x, ay = line[i].y, dx = line[i + 1].x - ax, dy = line[i + 1].y - ay;
            double t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / Math.Max(1e-9, dx * dx + dy * dy), 0, 1);
            best = Math.Min(best, Sim.Hypot(ax + dx * t - x, ay + dy * t - y));
        }
        return best;
    }

    /// <summary>Height of the drawn road surface in metres. Sidewalks and lots stand a kerb higher.</summary>
    public double RoadZ(double x, double y) => (Map.HeightAt(x * UnitsPerMetre, y * UnitsPerMetre) + 0.80) / UnitsPerMetre;

    private readonly Dictionary<int, List<(PointD, PointD)>> _edges = [];
    private static int Band(double y) => (int)Math.Floor(y / 4);
    public double KerbLift(double x, double y)
    {
        bool road = false;
        if (_edges.TryGetValue(Band(y), out var edges))
            foreach (var (a, b) in edges)
                if ((a.y > y) != (b.y > y) && x < a.x + (b.x - a.x) * (y - a.y) / (b.y - a.y)) road = !road;
        return road ? 0 : KerbHeight;
    }

    // ----- paint -----
    private const double Line = 0.10, StopLine = 0.30, CrossingDepth = 3.0, CrossingBar = 0.60;

    private void Paint(CityStreet s)
    {
        var others = new PathsD();
        foreach (var o in Near(s.X0, s.Y0, s.X1, s.Y1)) if (o != s) others.AddRange(Strip(o, o.Half));
        var free = new List<PathD>();
        if (others.Count == 0) free.Add(s.Line);
        else
        {
            var clip = new ClipperD(Precision);
            clip.AddOpenSubject(s.Line);
            clip.AddClip(Clipper.Union(others, FillRule.NonZero));
            var closed = new PathsD(); var open = new PathsD();
            clip.Execute(ClipType.Difference, FillRule.NonZero, closed, open);
            free.AddRange(open);
        }
        foreach (var raw in free)
        {
            var piece = raw;
            if (Sim.Hypot(piece[0].x - s.Line[0].x, piece[0].y - s.Line[0].y) > Sim.Hypot(piece[^1].x - s.Line[0].x, piece[^1].y - s.Line[0].y) && s.Line.Count == 2)
                piece = new PathD(Enumerable.Reverse(piece));
            double len = Length(piece);
            if (len < 14) continue;
            bool endA = s.JoinA || Sim.Hypot(piece[0].x - s.Line[0].x, piece[0].y - s.Line[0].y) > 1;
            bool endB = s.JoinB || Sim.Hypot(piece[^1].x - s.Line[^1].x, piece[^1].y - s.Line[^1].y) > 1;
            // Two streets side by side only touch; a real junction leaves room for a crossing before the lanes start.
            double a = endA ? Crossing(s, piece, false) : 0, b = endB ? Crossing(s, piece, true) : 0;
            var lanes = Cut(piece, a, len - b);
            if (Length(lanes) < 25) continue; // stubs inside a wide junction stay unpainted, as on real streets
            LaneLines(s, lanes);
        }
    }

    /// <summary>Paint a ladder crosswalk and stop line at one end of a block, and return how much of the block they take up.</summary>
    private double Crossing(CityStreet s, PathD piece, bool atEnd)
    {
        var p = atEnd ? new PathD(Enumerable.Reverse(piece)) : piece;
        double len = Length(p);
        if (len < 45) return 2.0;
        const double gap = 1.6;
        var mid = Cut(p, gap, gap + CrossingDepth);
        for (double off = -s.Half + 0.9; off <= s.Half - 0.85; off += CrossingBar * 2)
            Marks.Add(new RoadMark(Shift(mid, off), CrossingBar, RoadPaint.White));
        double at = gap + CrossingDepth + 1.2;
        // Traffic keeps right, so the stop line crosses only the lanes that arrive here.
        var bar = Cut(p, at, at + StopLine);
        for (double off = 0.35; off < s.Half - 0.4; off += 0.9)
            Marks.Add(new RoadMark(Shift(bar, -Math.Min(off + 0.45, s.Half - 0.45)), 0.92, RoadPaint.White));
        return at + StopLine + 0.4;
    }

    private void LaneLines(CityStreet s, PathD p)
    {
        // Double yellow down the middle.
        foreach (double off in (double[])[-0.12, 0.12]) Marks.Add(new RoadMark(Shift(p, off), Line, RoadPaint.Yellow));
        double lane = s.Half > 6.4 ? 3.35 : 3.05;
        // Lane lines (10 ft dashes, 30 ft gaps) with a solid line at the outside where cars may stop.
        double shoulder = s.Lanes >= 3 ? s.Half - 0.45 : s.Half - 2.45;
        foreach (int side in (int[])[-1, 1])
        {
            if (s.Lanes >= 3) Dashes(p, side * lane, 3.05, 9.15);
            Marks.Add(new RoadMark(Shift(p, side * shoulder), Line, RoadPaint.White));
        }
    }

    private void Dashes(PathD p, double off, double on, double gap)
    {
        double len = Length(p);
        for (double d = 1; d + on < len; d += on + gap) Marks.Add(new RoadMark(Shift(Cut(p, d, d + on), off), Line, RoadPaint.White));
    }

    // ----- paths -----
    public static double Length(PathD p)
    {
        double l = 0;
        for (int i = 0; i + 1 < p.Count; i++) l += Sim.Hypot(p[i + 1].x - p[i].x, p[i + 1].y - p[i].y);
        return l;
    }

    /// <summary>The part of a path between two distances along it.</summary>
    public static PathD Cut(PathD p, double from, double to)
    {
        var o = new PathD();
        double d = 0;
        for (int i = 0; i + 1 < p.Count; i++)
        {
            double l = Sim.Hypot(p[i + 1].x - p[i].x, p[i + 1].y - p[i].y);
            if (l < 1e-9) continue;
            PointD At(double t) => new(p[i].x + (p[i + 1].x - p[i].x) * t, p[i].y + (p[i + 1].y - p[i].y) * t);
            if (d + l > from && d < to)
            {
                if (o.Count == 0) o.Add(At(Math.Max(0, (from - d) / l)));
                o.Add(At(Math.Min(1, (to - d) / l)));
            }
            d += l;
        }
        return o;
    }

    /// <summary>A path moved sideways: positive is to the right of its direction, as the driver sees it.</summary>
    public static PathD Shift(PathD p, double off)
    {
        var o = new PathD(p.Count);
        for (int i = 0; i < p.Count; i++)
        {
            var (nx, ny, k) = Normal(p, i);
            o.Add(new PointD(p[i].x + nx * off * k, p[i].y + ny * off * k));
        }
        return o;
    }

    /// <summary>The sideways direction at a point of a path, and how far a mitred corner must stretch.</summary>
    public static (double X, double Y, double Stretch) Normal(PathD p, int i)
    {
        static (double, double) Dir(PointD a, PointD b) { double l = Math.Max(1e-9, Sim.Hypot(b.x - a.x, b.y - a.y)); return ((b.x - a.x) / l, (b.y - a.y) / l); }
        var (ax, ay) = i > 0 ? Dir(p[i - 1], p[i]) : Dir(p[i], p[i + 1]);
        var (bx, by) = i + 1 < p.Count ? Dir(p[i], p[i + 1]) : (ax, ay);
        double tx = ax + bx, ty = ay + by, l = Sim.Hypot(tx, ty);
        if (l < 1e-6) return (-ay, ax, 1);
        tx /= l; ty /= l;
        return (-ty, tx, Math.Min(2, 1 / Math.Max(0.5, tx * ax + ty * ay)));
    }
}
