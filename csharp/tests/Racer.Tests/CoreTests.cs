using Racer.Core;
using Xunit;

namespace Racer.Tests;

public class CoreTests
{
    // Values printed by the browser's own js/util.js: node -e "import('./js/util.js').then(m => { const r = m.mulberry32(12345); ... })"
    [Fact]
    public void MulberryMatchesTheBrowserValueForValue()
    {
        var r = new Mathx.Mulberry32(12345);
        double[] expect = [0.9797282677609473, 0.3067522644996643, 0.484205421525985, 0.817934412509203, 0.5094283693470061];
        foreach (var e in expect) Assert.Equal(e, r.Next(), 15);
        var r2 = new Mathx.Mulberry32(0xdeadbeef);
        double[] expect2 = [0.9413696140982211, 0.26719574979506433, 0.772033357527107];
        foreach (var e in expect2) Assert.Equal(e, r2.Next(), 15);
    }

    [Fact]
    public void HashMatchesTheBrowser()
    {
        Assert.Equal(330535044u, Mathx.Hash2(3, -7, 11));
        Assert.Equal(0.3797727196943015, Mathx.Hashf(1.5, 2.5, 3), 15);
    }

    [Fact]
    public void JsRoundRoundsHalvesUp()
    {
        Assert.Equal(3, Mathx.JsRound(2.5)); Assert.Equal(-2, Mathx.JsRound(-2.5)); Assert.Equal(-3, Mathx.JsRound(-2.6));
    }

    [Fact]
    public void CatalogHasEveryCarAndTheStarter()
    {
        Assert.Equal(1262, Catalog.Cars.Count);
        Assert.Contains(Catalog.ById[Catalog.StarterCar].Paints, p => p.Name == "Factory");
        Assert.All(Catalog.Cars, c => Assert.NotEmpty(c.Paints));
    }

    [Fact]
    public void SaveRoundTripsAndKeepsTheBrowserShape()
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
}
