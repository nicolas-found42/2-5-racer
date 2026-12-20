using Racer.Core;
using Racer.Game.Render;

namespace Racer.Game.Tests;

/// <summary>Extras are offered on every non-bike car, so each style must build real, distinct geometry on all of them.</summary>
public class ExtrasTests
{
    [Fact]
    public void EveryExtraStyleBuildsDistinctGeometryOnEveryNonBike()
    {
        string[] ids = ["fenders", "roof", "canards", "exhaust"];
        int checkedOptions = 0;
        foreach (var car in Catalog.Cars)
        {
            var fit = CarFit.For(car.Id)!;
            if (fit.IsBike)
            {
                Assert.Empty(CarKit.Build(fit, CarLook.Stock.With(Mods.Get("roof"), 1).With(Mods.Get("canards"), 1).With(Mods.Get("exhaust"), 1), 0x2a6f97).Vertices);
                continue;
            }
            foreach (string id in ids)
            {
                var c = Mods.Get(id);
                if (!c.Fits(fit)) continue;
                var seen = new HashSet<string>();
                for (int option = 1; option < c.Options.Length; option++)
                {
                    var b = CarKit.Build(fit, CarLook.Stock.With(c, option), 0x2a6f97);
                    Assert.True(b.Indices.Count > 0, $"{car.Id} {id} {option} is empty");
                    Assert.True(b.Vertices.TrueForAll(float.IsFinite));
                    Assert.True(b.Boxes.Count <= 80, $"{car.Id} {id} {option} boxes {b.Boxes.Count}");
                    string sig = $"{b.Vertices.Count}:{b.Indices.Count}:{b.Boxes.Count}:{b.MinX:0.0}:{b.MaxX:0.0}:{b.MinY:0.0}:{b.MaxY:0.0}:{b.MaxZ:0.0}";
                    Assert.True(seen.Add(sig), $"{car.Id} {id} option {option} repeats another style");
                    checkedOptions++;
                }
            }
        }
        Assert.True(checkedOptions >= 12000, $"checked {checkedOptions}");
    }
}
