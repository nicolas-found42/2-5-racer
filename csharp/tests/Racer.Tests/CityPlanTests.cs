using Clipper2Lib;
using Racer.Core;
using Xunit;

namespace Racer.Tests;

/// <summary>The street plan must agree with the road graph the cars, rivals and routes use.</summary>
public class CityPlanTests
{
    private static readonly CityPlan Plan = CityPlan.Current;
    private static readonly SanDiegoMap Map = SanDiegoMap.Current;

    private static bool OnRoad(double x, double y)
    {
        int winding = 0;
        foreach (var ring in Plan.Carriageway)
            if (Clipper.PointInPolygon(new PointD(x, y), ring, 3) != PointInPolygonResult.IsOutside) winding += Clipper.IsPositive(ring) ? 1 : -1;
        return winding > 0;
    }

    [Fact]
    public void EveryRoadOfTheMapIsPaved()
    {
        var bad = Enumerable.Range(0, Map.Edges.Length).AsParallel().Where(i =>
        {
            var a = Map.Nodes[Map.Edges[i].U]; var b = Map.Nodes[Map.Edges[i].V];
            return new[] { .1, .5, .9 }.Any(t => !OnRoad((a.X + (b.X - a.X) * t) / 7.5, (a.Y + (b.Y - a.Y) * t) / 7.5));
        }).ToArray();
        foreach (int i in bad)
        {
            var a = Map.Nodes[Map.Edges[i].U]; var b = Map.Nodes[Map.Edges[i].V];
            Console.WriteLine($"{i} w{Map.Edges[i].Width / 7.5:F1} l{Sim.Hypot(b.X - a.X, b.Y - a.Y) / 7.5:F0} " + string.Join(" ", new[] { .1, .5, .9 }.Select(t => Plan.KerbDistance((a.X + (b.X - a.X) * t) / 7.5, (a.Y + (b.Y - a.Y) * t) / 7.5).ToString("F1"))));
        }
        foreach (var bl in Map.Buildings.Where(b => Plan.KerbDistance(b.X / 7.5, b.Y / 7.5) < 0))
            Console.WriteLine($"B {bl.X / 7.5:F0},{bl.Y / 7.5:F0} plan {Plan.KerbDistance(bl.X / 7.5, bl.Y / 7.5):F1} map " + Map.Edges.Min(e => { var a = Map.Nodes[e.U]; var b = Map.Nodes[e.V]; return CityPlan.Distance([new(a.X / 7.5, a.Y / 7.5), new(b.X / 7.5, b.Y / 7.5)], bl.X / 7.5, bl.Y / 7.5) - e.Width / 15; }).ToString("F1"));
        Assert.Empty(bad);
    }

    [Fact]
    public void PaintStaysOnTheRoad()
    {
        Assert.True(Plan.Marks.Count > 5000, $"only {Plan.Marks.Count} marks");
        var off = Plan.Marks.Where((_, i) => i % 7 == 0).AsParallel().Where(m => m.Path.Any(p => !OnRoad(p.x, p.y))).Select(m => m.Path[0]).ToArray();
        Assert.True(off.Length == 0, $"{off.Length} marks leave the road, the first at {off.FirstOrDefault()}");
    }

    [Fact]
    public void BuildingsStandClearOfTheRoad()
    {
        var hit = Map.Buildings.AsParallel().Where(b => Plan.KerbDistance(b.X / 7.5, b.Y / 7.5) < 0).ToArray();
        Assert.Empty(hit);
    }
}
