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
            for (int slot = 0; slot < Parts.Slots; slot++)
                Assert.Equal(dressable, Parts.Fits(car.Id, slot));
            Assert.InRange(fit.HoodZ, 1, fit.H); Assert.InRange(fit.DeckZ, 1, fit.H);
        }
    }

    [Fact]
    public void BuyingAPartChargesOnceAndSwappingBackIsFree()
    {
        var d = new SaveData { Credits = 50000 };
        var car = Catalog.ById[Catalog.StarterCar];
        int price = Parts.Price(car, (int)PartSlot.Spoiler, 3);
        Assert.True(price >= 150 && price % 50 == 0);
        Assert.False(Street.InstallPart(d, car, (int)PartSlot.Spoiler, 3)); // not bought yet
        Assert.True(Street.BuyPart(d, car, (int)PartSlot.Spoiler, 3));
        Assert.Equal(50000 - price, d.Credits, 6);
        Assert.Equal(3, Parts.Installed(d, car.Id)[(int)PartSlot.Spoiler]);
        Assert.True(Street.InstallPart(d, car, (int)PartSlot.Spoiler, 0));
        Assert.Null(Parts.Loadout(d, car.Id));
        Assert.True(Street.BuyPart(d, car, (int)PartSlot.Spoiler, 3)); // owned: free
        Assert.Equal(50000 - price, d.Credits, 6);
        Assert.False(Street.BuyPart(new SaveData { Credits = 10 }, car, (int)PartSlot.Hood, 1)); // too poor
        Assert.False(Street.BuyPart(d, Catalog.Cars.First(c => c.Category == "bike"), 0, 1)); // not owned and not fitted
    }

    [Fact]
    public void PartsSurviveASaveRoundTripAndComeBackWithTheSaleOfTheCar()
    {
        string dir = Path.Combine(Path.GetTempPath(), "racer-parts-" + Guid.NewGuid());
        try
        {
            var other = Catalog.Cars.First(c => c.Id != Catalog.StarterCar && c.Category != "bike");
            var save = new Save(Path.Combine(dir, "street.v1.json"));
            save.D.Credits = 100000; save.D.Owned[other.Id] = 1;
            Assert.True(Street.BuyPart(save.D, other, (int)PartSlot.Hood, 2));
            Assert.True(Street.SetPartColor(save.D, other, 1));
            save.Store();
            var again = new Save(save.Path); again.Load();
            Assert.Equal(2, Parts.Installed(again.D, other.Id)[(int)PartSlot.Hood]);
            Assert.Equal(1, Parts.Color(again.D, other.Id));
            double before = again.D.Credits;
            Assert.True(Street.Sell(again.D, other));
            Assert.Equal(before + Street.Resale(other) + Parts.Price(other, (int)PartSlot.Hood, 2) * .6, again.D.Credits, 6);
            Assert.False(again.D.Parts.ContainsKey(other.Id) || again.D.PartsOwned.ContainsKey(other.Id));
            // an old save without any part fields still loads as all-stock
            File.WriteAllText(save.Path, "{\"v\":1,\"credits\":5}");
            var old = new Save(save.Path); old.Load();
            Assert.Null(Parts.Loadout(old.D, Catalog.StarterCar));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
