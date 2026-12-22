using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Platform;

namespace Racer.Game.Tests;

/// <summary>Extras are offered on every non-bike car, so each style must build real, distinct geometry on all of them.</summary>
public class ExtrasTests
{
    [Fact]
    public void ContactAuditFollowsConnectedPiecesAndRejectsAnIsolatedOne()
    {
        var mesh = new CarMeshData { Cells = [10, 10, 10] };
        var kit = new CarKit.Builder();
        kit.Box(10, 11, 10, 11, 10, 16);
        kit.Box(10, 20, 10, 11, 16, 17);
        Assert.Equal(0, AttachmentAudit.Detached(kit, mesh));
        kit.Box(10, 20, 10, 11, 22, 23);
        Assert.True(AttachmentAudit.Detached(kit, mesh) > 0);
    }

    [Fact]
    public void RecessedAndOpenBodyMountsReachStockSurface()
    {
        Assert.Equal(0, AttachmentAudit.Run(["f150", "ex", "gt4_daih0017", "gt4_nike0001", "gt4_suzk0002", "mc3_vp_esprit_04"]));
    }

    [Fact]
    public void CornerFinsFaceOutwardOnBothSides()
    {
        var fit = CarFit.For(Catalog.StarterCar)!;
        var fins = CarKit.Build(fit, CarLook.Stock.With(Mods.Get("canards"), 3), 0x00ff00);
        var ys = Enumerable.Range(0, fins.Vertices.Count / 13).Select(i => fins.Vertices[13 * i + 1]).ToArray();
        Assert.True(ys.Min() < fit.Yc - .5 * fit.Hw && ys.Max() > fit.Yc + .5 * fit.Hw);
        Assert.Equal(ys.Length / 2, ys.Count(y => y > fit.Yc));
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(3, 2)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(6, 1)]
    public void ExhaustOriginsFollowTheFittedTipsAndSuspension(int option, int count)
    {
        string id = Catalog.StarterCar;
        var stock = CarModel.Get(id);
        var mesh = CarMeshData.Load(Paths.DataDir(), id, stock.Spec.Version);
        var fit = CarFit.For(id)!;
        var look = CarLook.Stock.With(Mods.Get("exhaust"), option).With(Mods.Get("height"), 4);
        var (_, model) = CarKit.Resolve(mesh, stock, look);
        var outlets = CarKit.Build(fit, look, stock.Spec.Factory).Outlets;
        Assert.Equal(count, model.Outlets.Length);
        for (int i = 0; i < count; i++)
        {
            Assert.Equal(outlets[i].X, model.Outlets[i].X);
            Assert.Equal(outlets[i].Y, model.Outlets[i].Y);
            Assert.Equal(Math.Max(.4, outlets[i].Z - Stance.For(fit, look).Drop), model.Outlets[i].Z);
        }
    }

    [Fact]
    public void EveryExtraStyleBuildsDistinctGeometryOnEveryNonBike()
    {
        string[] ids = ["fenders", "roof", "canards", "exhaust"];
        int checkedOptions = 0;
        CustomizeTests.Each(Catalog.Cars, car =>
        {
            var fit = CarFit.For(car.Id)!;
            if (fit.IsBike)
            {
                Assert.Empty(CarKit.Build(fit, CarLook.Stock.With(Mods.Get("roof"), 1).With(Mods.Get("canards"), 1).With(Mods.Get("exhaust"), 1), 0x2a6f97).Vertices);
                return;
            }
            foreach (string id in ids)
            {
                var c = Mods.Get(id);
                if (!c.Fits(fit)) continue;
                var seen = new HashSet<string>();
                for (int option = 1; option < c.Options.Length; option++)
                {
                    using var b = CarKit.Build(fit, CarLook.Stock.With(c, option), 0x2a6f97);
                    Assert.True(b.Indices.Count > 0, $"{car.Id} {id} {option} is empty");
                    Assert.True(b.Vertices.TrueForAll(float.IsFinite));
                    Assert.True(b.Boxes.Count <= 80, $"{car.Id} {id} {option} boxes {b.Boxes.Count}");
                    string sig = $"{b.Vertices.Count}:{b.Indices.Count}:{b.Boxes.Count}:{b.MinX:0.0}:{b.MaxX:0.0}:{b.MinY:0.0}:{b.MaxY:0.0}:{b.MaxZ:0.0}";
                    Assert.True(seen.Add(sig), $"{car.Id} {id} option {option} repeats another style");
                    Interlocked.Increment(ref checkedOptions);
                }
            }
        });
        Assert.True(checkedOptions >= 12000, $"checked {checkedOptions}");
    }
}
