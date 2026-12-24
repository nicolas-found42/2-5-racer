using Clipper2Lib;

namespace Racer.Core;

public sealed partial class SanDiegoMap
{
    private CityPlan? _plan;
    public CityPlan Plan => _plan ?? LazyInitializer.EnsureInitialized(ref _plan, () => new CityPlan(this));
    private RoadMask? _addedRoads, _removedRoads;

    /// <summary>Apply a scene before boot, before creating any worlds, routes or cars.</summary>
    public static void UseLayout(SanDiegoMap map) => Current = map;

    /// <summary>Rebuild from the embedded map every time. Handles use stable source indices and absolute ground positions in metres.</summary>
    public static SanDiegoMap FromLayout(IReadOnlyDictionary<int, Pt> junctions, IReadOnlyDictionary<int, Pt> buildings)
    {
        var map = Load();
        (float X, float Y, float Z) PlaceAt(Pt point)
        {
            float x = (float)(point.X * map.Scale), y = (float)(point.Y * map.Scale);
            if (!(x >= 0 && x <= map.MapW && y >= 0 && y <= map.MapH))
                throw new ArgumentOutOfRangeException(nameof(point), "City handle outside the map");
            return (x, y, (float)map.HeightAt(x, y));
        }
        foreach (var (id, position) in junctions)
        {
            var (x, y, z) = PlaceAt(position);
            map.Nodes[id] = map.Nodes[id] with { X = x, Y = y, Z = z };
        }
        foreach (var (id, position) in buildings)
        {
            var (x, y, z) = PlaceAt(position);
            map.Buildings[id] = map.Buildings[id] with { X = x, Y = y, BaseZ = z };
        }
        foreach (var e in map.Edges)
        {
            if (!junctions.ContainsKey(e.U) && !junctions.ContainsKey(e.V)) continue;
            var a = map.Nodes[e.U]; var b = map.Nodes[e.V];
            if (Sim.Hypot(a.X - b.X, a.Y - b.Y) < map.Scale)
                throw new ArgumentException("Keep adjacent road handles at least one metre apart");
        }
        map.BuildIndices();
        // Preserve the original surface grid everywhere the road footprint did not change.
        if (junctions.Count > 0)
        {
            var before = Original.Plan.Carriageway;
            var after = map.Plan.Carriageway;
            map._addedRoads = new RoadMask(Clipper.Difference(after, before, FillRule.NonZero, 3), map.Scale, map.SpH);
            map._removedRoads = new RoadMask(Clipper.Difference(before, after, FillRule.NonZero, 3), map.Scale, map.SpH);
        }
        return map;
    }

    // The source surface grid cannot represent the new kerbs. Bucket polygon edges by row for
    // allocation-free, even-odd containment on the very polygons used to draw the asphalt.
    private sealed class RoadMask
    {
        private readonly List<(double X, double Y, double EndY, double Slope)>[] _rows;

        public RoadMask(PathsD roads, double scale, int height)
        {
            _rows = new List<(double, double, double, double)>[height];
            for (int i = 0; i < height; i++) _rows[i] = [];
            foreach (var ring in roads)
            {
                var a = ring[^1];
                foreach (var b in ring)
                {
                    if (a.y != b.y)
                    {
                        int start = Math.Max(0, (int)(Math.Min(a.y, b.y) * scale / SpatialCell));
                        int end = Math.Min(height - 1, (int)(Math.Max(a.y, b.y) * scale / SpatialCell));
                        var edge = (a.x * scale, a.y * scale, b.y * scale, (b.x - a.x) / (b.y - a.y));
                        for (int i = start; i <= end; i++) _rows[i].Add(edge);
                    }
                    a = b;
                }
            }
        }

        public bool Contains(double x, double y)
        {
            bool inside = false;
            foreach (var e in _rows[Math.Clamp((int)(y / SpatialCell), 0, _rows.Length - 1)])
                if ((e.Y > y) != (e.EndY > y) && x < e.X + (y - e.Y) * e.Slope) inside = !inside;
            return inside;
        }
    }
}
