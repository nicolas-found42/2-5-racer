using Racer.Core;
using Xunit;

namespace Racer.Tests;

public class CoreTests
{
    [Fact]
    public void MulberryMatchesReferenceSequence()
    {
        var r = new Mathx.Mulberry32(12345);
        double[] expect = [0.9797282677609473, 0.3067522644996643, 0.484205421525985, 0.817934412509203, 0.5094283693470061];
        foreach (var e in expect) Assert.Equal(e, r.Next(), 15);
        var r2 = new Mathx.Mulberry32(0xdeadbeef);
        double[] expect2 = [0.9413696140982211, 0.26719574979506433, 0.772033357527107];
        foreach (var e in expect2) Assert.Equal(e, r2.Next(), 15);
    }

    [Fact]
    public void HashMatchesReferenceValues()
    {
        Assert.Equal(330535044u, Mathx.Hash2(3, -7, 11));
        Assert.Equal(0.3797727196943015, Mathx.Hashf(1.5, 2.5, 3), 15);
    }

    [Fact]
    public void RoundHalfUpRoundsHalvesTowardPositiveInfinity()
    {
        Assert.Equal(3, Mathx.RoundHalfUp(2.5)); Assert.Equal(-2, Mathx.RoundHalfUp(-2.5)); Assert.Equal(-3, Mathx.RoundHalfUp(-2.6));
    }

    [Fact]
    public void CatalogHasEveryCarAndTheStarter()
    {
        Assert.Equal(1262, Catalog.Cars.Count);
        Assert.Contains(Catalog.ById[Catalog.StarterCar].Paints, p => p.Name == "Factory");
        Assert.All(Catalog.Cars, c => Assert.NotEmpty(c.Paints));
    }

    [Fact]
    public void SaveRoundTripsWithExpectedFields()
    {
        string dir = Path.Combine(Path.GetTempPath(), "racer-save-" + Guid.NewGuid());
        try
        {
            var save = new Save(Path.Combine(dir, "street.v1.json"));
            save.D.Credits = 4200.5; save.D.Intro = true; save.D.Set.Cam = "tight"; save.D.Street["1"] = new StreetRecord { Place = 1, Time = 83.4 };
            save.Store();
            Assert.True(save.Ok);
            var json = File.ReadAllText(save.Path);
            foreach (var key in new[] { "\"v\":1", "\"credits\":4200.5", "\"owned\"", "\"paint\"", "\"street\"", "\"intro\":true", "\"set\"", "\"vol\"", "\"cam\":\"tight\"" }) Assert.Contains(key, json);
            Assert.False(File.Exists(save.Path + ".tmp"));
            var again = new Save(save.Path); again.Load();
            Assert.Equal(4200.5, again.D.Credits); Assert.Equal("tight", again.D.Set.Cam); Assert.Equal(83.4, again.D.Street["1"].Time);
            again.Reset();
            Assert.Equal(0, again.D.Credits); Assert.Equal("tight", again.D.Set.Cam); // erasing progress keeps settings
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void CorruptSaveFallsBackToDefaults()
    {
        string dir = Path.Combine(Path.GetTempPath(), "racer-save-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "street.v1.json");
            File.WriteAllText(path, "{ not json");
            var save = new Save(path); save.Load();
            Assert.Equal(0, save.D.Credits); Assert.Equal(Catalog.StarterCar, save.D.Car);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void BuyAndSellMoveMoneyAndGarage()
    {
        var d = new SaveData { Credits = 100000 };
        var car = Catalog.Cars.First(c => c.Id != Catalog.StarterCar && c.Price < 90000);
        Assert.True(Street.Buy(d, car));
        Assert.Equal(100000 - car.Price, d.Credits, 6);
        Assert.False(Street.Buy(d, car)); // already owned
        Assert.True(Street.Sell(d, car));
        Assert.Equal(100000 - car.Price + Street.Resale(car), d.Credits, 6);
        Assert.False(Street.Sell(d, Catalog.ById[Catalog.StarterCar])); // the last car cannot be sold
    }

    [Fact]
    public void EveryCarHasAFitAndBikesTakeNoParts()
    {
        foreach (var car in Catalog.Cars)
        {
            var fit = CarFit.For(car.Id);
            Assert.NotNull(fit);
            bool dressable = fit!.Slots.Count > 0;
            if (dressable) Assert.Equal([.. Enum.GetNames<PartSlot>().Select(n => n.ToLowerInvariant())], fit.Slots);
            if (car.Category == "bike") Assert.False(dressable);
            for (int slot = 0; slot < Mods.BodySlots.Length; slot++)
                Assert.Equal(dressable, Mods.Fits(car.Id, Mods.Get(Mods.BodySlots[slot])));
            Assert.InRange(fit.HoodZ, 1, fit.H); Assert.InRange(fit.DeckZ, 1, fit.H);
            Assert.True(Mods.Fits(car.Id, Mods.Get("paint")), car.Id); // every vehicle can be painted
            Assert.Equal(!fit.IsBike, fit.HasWheels);
            if (fit.IsBike) Assert.DoesNotContain(Mods.All, c => c.Group == ModGroup.Wheels && Mods.Fits(car.Id, c));
        }
    }

    [Fact]
    public void EveryMeasuredWheelSitsInsideTheCar()
    {
        int cars = 0;
        foreach (var car in Catalog.Cars)
        {
            var fit = CarFit.For(car.Id)!;
            if (!fit.HasWheels) continue;
            cars++;
            for (int axle = 0; axle < 2; axle++)
            {
                var w = fit.WheelAt(axle)!.Value;
                Assert.InRange(w.X, fit.X0, fit.X1);
                Assert.InRange(w.R, 2, fit.H);
                Assert.True(w.Z >= w.R * .6 && w.Z <= w.R * 1.6, $"{car.Id} axle {axle} z {w.Z} r {w.R}");
                Assert.InRange(w.Rim, w.R * .4, w.R * .95);
                Assert.True(w.Inner < w.Face && w.Face <= fit.Hw + 2, $"{car.Id} axle {axle} faces {w.Inner}/{w.Face} hw {fit.Hw}");
            }
        }
        Assert.True(cars >= 1200, $"only {cars} cars have wheels");
    }

    [Fact]
    public void TheCatalogCoversEveryDepartmentWithDistinctOptions()
    {
        Assert.True(Mods.All.Length >= 25);
        Assert.Equal(Mods.All.Length, Mods.ById.Count);
        foreach (var g in Enum.GetValues<ModGroup>()) Assert.NotEmpty(Mods.In(g));
        foreach (var c in Mods.All)
        {
            Assert.InRange(c.Options.Length, 2, 63);
            Assert.Equal(c.Options.Length, c.Options.Select(o => o.Name).Distinct().Count());
            Assert.Equal(c, Mods.All[c.Index]);
        }
        Assert.True(Mods.Get("rims").Options.Length >= 15 && Mods.Get("vinyl").Options.Length >= 15 && Mods.Get("paint").Options.Length >= 30);
    }

    [Fact]
    public void BuyingAModChargesOnceAndSwappingBackIsFree()
    {
        var d = new SaveData { Credits = 50000 };
        var car = Catalog.ById[Catalog.StarterCar];
        var spoiler = Mods.Get("spoiler");
        int price = Mods.Price(car, spoiler, 3);
        Assert.True(price >= 100 && price % 50 == 0);
        Assert.False(Street.InstallMod(d, car, spoiler, 3)); // not bought yet
        Assert.True(Street.BuyMod(d, car, spoiler, 3));
        Assert.Equal(50000 - price, d.Credits, 6);
        Assert.Equal(3, Mods.Installed(d, car.Id, spoiler));
        Assert.True(Street.InstallMod(d, car, spoiler, 0));
        Assert.Null(Mods.Look(d, car.Id));
        Assert.True(Street.BuyMod(d, car, spoiler, 3)); // owned: free
        Assert.Equal(50000 - price, d.Credits, 6);
        Assert.False(Street.BuyMod(new SaveData { Credits = 10 }, car, Mods.Get("hood"), 1)); // too poor
        var bike = Catalog.Cars.First(c => c.Category == "bike");
        d.Owned[bike.Id] = 1;
        Assert.False(Street.BuyMod(d, bike, Mods.Get("rims"), 1)); // does not fit a bike
        Assert.True(Street.BuyMod(d, bike, Mods.Get("paint"), 4)); // but a bike can be painted
        Assert.Equal(0, Mods.Price(car, Mods.Get("kitcolor"), 1)); // the v1 kit colours stay free
        Assert.False(Street.BuyMod(d, car, spoiler, 99));
    }

    [Fact]
    public void ModsSurviveASaveRoundTripAndComeBackWithTheSaleOfTheCar()
    {
        string dir = Path.Combine(Path.GetTempPath(), "racer-parts-" + Guid.NewGuid());
        try
        {
            var other = Catalog.Cars.First(c => c.Id != Catalog.StarterCar && c.Category != "bike");
            var save = new Save(Path.Combine(dir, "street.v1.json"));
            save.D.Credits = 100000; save.D.Owned[other.Id] = 1;
            Assert.True(Street.BuyMod(save.D, other, Mods.Get("hood"), 2));
            Assert.True(Street.BuyMod(save.D, other, Mods.Get("rims"), 7));
            save.Store();
            Assert.DoesNotContain("\"parts\"", File.ReadAllText(save.Path));
            var again = new Save(save.Path); again.Load();
            Assert.Equal(2, Mods.Installed(again.D, other.Id, Mods.Get("hood")));
            Assert.Equal(7, Mods.Look(again.D, other.Id)!["rims"]);
            double before = again.D.Credits;
            Assert.True(Street.Sell(again.D, other));
            double spent = Mods.Price(other, Mods.Get("hood"), 2) + Mods.Price(other, Mods.Get("rims"), 7);
            Assert.Equal(before + Street.Resale(other) + spent * .6, again.D.Credits, 6);
            Assert.False(again.D.Mods.ContainsKey(other.Id) || again.D.ModsOwned.ContainsKey(other.Id));
            // an old save without any part fields still loads as all-stock
            File.WriteAllText(save.Path, "{\"v\":1,\"credits\":5}");
            var old = new Save(save.Path); old.Load();
            Assert.Null(Mods.Look(old.D, Catalog.StarterCar));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void AVersionOneSaveWithFiveSlotPartsMigratesToTheRegistry()
    {
        string dir = Path.Combine(Path.GetTempPath(), "racer-migrate-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        try
        {
            string car = Catalog.StarterCar, path = Path.Combine(dir, "street.v1.json");
            // front style 2 and spoiler style 4 installed; front 2, front 3 and spoiler 4 owned; kit colour "White"
            File.WriteAllText(path, "{\"v\":1,\"credits\":5,\"car\":\"" + car + "\",\"owned\":{\"" + car + "\":1}," +
                "\"parts\":{\"" + car + "\":[2,0,0,0,4]},\"partsOwned\":{\"" + car + "\":[12,0,0,0,16]},\"partColor\":{\"" + car + "\":2}}");
            var save = new Save(path); save.Load();
            var d = save.D;
            Assert.Equal(2, Mods.Installed(d, car, Mods.Get("front")));
            Assert.Equal(4, Mods.Installed(d, car, Mods.Get("spoiler")));
            Assert.True(Mods.Owns(d, car, Mods.Get("front"), 3));
            Assert.False(Mods.Owns(d, car, Mods.Get("front"), 4));
            Assert.Equal(2, Mods.Installed(d, car, Mods.Get("kitcolor")));
            Assert.Null(d.Parts);
            save.Store();
            string json = File.ReadAllText(path);
            Assert.DoesNotContain("\"parts\"", json); Assert.DoesNotContain("partColor", json);
            var again = new Save(path); again.Load();
            Assert.Equal(Mods.Look(d, car)!.Key, Mods.Look(again.D, car)!.Key);
            Mods.Migrate(again.D); // idempotent
            Assert.Equal(Mods.Look(d, car)!.Key, Mods.Look(again.D, car)!.Key);
        }
        finally { Directory.Delete(dir, true); }
    }
}
