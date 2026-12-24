using Racer.Core;
using Xunit;

namespace Racer.Tests;

public class CityLayoutTests
{
    [Fact]
    public void MovingAStreetAndBuildingRebuildsSurfacesRoutesAndCollisionIndex()
    {
        var original = SanDiegoMap.Current;
        int id = original.NearestNode(1236 * 7.5, 1587 * 7.5);
        var node = original.Nodes[id];
        // Move into a park so the tyre model would read grass if only the geometry moved.
        int cell = Array.FindIndex(original.Surface, v => v == (byte)SanDiegoSurface.Park);
        Assert.True(cell >= 0);
        double x = (cell % original.GridW + .5) * original.CellU;
        double y = (cell / original.GridW + .5) * original.CellU;
        Assert.Equal(SanDiegoSurface.Park, original.SurfaceAt(x, y));
        var map = SanDiegoMap.FromLayout(new Dictionary<int, Pt> { [id] = new(x / 7.5, y / 7.5) },
            new Dictionary<int, Pt> { [0] = new(1236, 1587) });
        Assert.Equal(id, map.NearestNode(x, y));
        Assert.Equal(SanDiegoSurface.Road, map.SurfaceAt(x, y));
        Assert.True(map.Plan.KerbDistance(x / 7.5, y / 7.5) < 0);
        int c = (int)(1587 * 7.5 / SanDiegoMap.SpatialCell) * map.SpW + (int)(1236 * 7.5 / SanDiegoMap.SpatialCell);
        Assert.Contains(0, map.BldItems[map.BldStart[c]..map.BldStart[c + 1]]);
        Assert.Equal(node, original.Nodes[id]);
        Assert.Equal(SanDiegoSurface.Park, original.SurfaceAt(x, y));
    }
}
