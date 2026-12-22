using Racer.Core;
using Xunit;

namespace Racer.Tests;

public class WorkshopTests
{
    private readonly SaveData _data = new() { Credits = 100000 };
    private Workshop Shop => _data.Shop;
    private BuildSheet Build => Shop.Read(_data.Car);
    private WorkOrder Ask(Job job, string slot = "", int index = 0, int[]? tune = null, SurfaceMark? mark = null)
    {
        Assert.Null(Shop.Quote(_data, _data.Car, job, slot, index, 1, out var order, tune, mark));
        return order!;
    }
    private void Do(Job job, string slot = "", int index = 0, int[]? tune = null, SurfaceMark? mark = null)
    {
        var order = Ask(job, slot, index, tune, mark);
        Assert.Null(Shop.Confirm(_data, _data.Car, order, 2));
        Assert.True(Shop.Valid(_data));
    }
    private static int Find(string slot, int diameter, int width = 75, int offset = 0) =>
        Array.FindIndex(Workshop.Catalog, p => p.Slot == slot && p.Diameter == diameter && p.Width == width && p.Offset == offset);

    [Fact]
    public void PaintedAssemblyTravelsTogetherAndOrphanCannotFit()
    {
        var mark = new SurfaceMark(0x1177ff, 3, 45, 60, 20, 90, true);
        Do(Job.Paint, "left", mark: mark);
        Assert.Equal(4, Shop.Stamps);
        Do(Job.Remove, "left");
        Assert.Single(Shop.Bin);
        Assert.Equal(2, Shop.Bin[0].Children.Count);
        Assert.Null(Build.Blocker());
        Assert.Null(Build.At("lg"));
        _data.Car = "ford_gt";
        _data.Owned[_data.Car] = 1;
        Do(Job.Remove, "left");
        Do(Job.Fit);
        Assert.Equal(mark, Assert.Single(Build.At("left")!.Marks));
        Assert.Empty(Build.At("right")!.Marks);
        Do(Job.Remove, "lm");
        Do(Job.Remove, "left");
        Assert.Equal("Needs: left door", Shop.Quote(_data, _data.Car, Job.Fit, "", 1, 1, out _));
        Do(Job.Fit, index: 2);
        Do(Job.Fit, index: 1);
        Assert.Equal(100000, _data.Credits);
        Assert.True(Shop.Labor > 0);
    }

    [Fact]
    public void MismatchedTyresStayPaidForAndBlockedThroughReload()
    {
        int rim = Find("fw", 18);
        _data.Car = "ford_gt"; _data.Owned[_data.Car] = 1;
        Do(Job.Swap, index: rim);
        Do(Job.Remove, "ft");
        Do(Job.Buy, index: Find("ft", 19));
        var credits = _data.Credits;
        Assert.Equal("Front tires", Build.Blocker());
        Assert.Equal("Needs R18 tires", Shop.Quote(_data, _data.Car, Job.Fit, "", 2, 1, out _));
        Assert.Equal(credits, _data.Credits);
        Assert.Equal(3, Shop.Bin.Count);
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var save = new Save(Path.Combine(dir.FullName, "test.json")) { D = _data };
            save.Store();
            var again = new Save(save.Path); again.Load();
            Assert.True(again.Ok);
            Assert.Equal(3, again.D.Shop.Bin.Count);
            Assert.Equal("Front tires", again.D.Shop.Read(_data.Car).Blocker());
            Do(Job.Fit, index: 1);
            Assert.Null(Build.Blocker());
            save.Store();
            File.WriteAllText(save.Path, File.ReadAllText(save.Path).Replace("\"Stamps\":5", "\"Stamps\":55"));
            var recovery = new Save(save.Path); recovery.Load();
            Assert.False(recovery.Ok);
            Assert.Equal(5, recovery.D.Shop.Stamps);
            Assert.Equal("Front tires", recovery.D.Shop.Read(_data.Car).Blocker());
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void QuotesRecheckCarTimeCashAndTray()
    {
        var q = Ask(Job.Buy);
        Assert.NotNull(Shop.Confirm(_data, "ford_gt", q, 2));
        Assert.NotNull(Shop.Confirm(_data, _data.Car, q, 9.1));
        _data.Credits = 0;
        Assert.NotNull(Shop.Confirm(_data, _data.Car, q, 2));
        _data.Credits = 100000;
        Do(Job.Remove, "head");
        Assert.NotNull(Shop.Confirm(_data, _data.Car, q, 3));
        Assert.Single(Shop.Bin);
        Assert.Equal("Cylinder head", Build.Blocker());
        Assert.Equal(4, Shop.Bin[0].Children.Count);
        Assert.Equal(100000, _data.Credits);
    }

    [Fact]
    public void SetupIsProvisionalUntilAppliedAndSoldWithTheCar()
    {
        int[] tune = [88000, 750, 160000, 4030, 1300, 42000];
        var q = Ask(Job.Tune, tune: tune);
        Assert.Equal(Dynamics.Standard, Build.Profile());
        Assert.Null(Shop.Confirm(_data, _data.Car, q, 2));
        var run = Street.Roam(WorldData.Pavement(), _data);
        Assert.Equal(.9, run.Car.Setup.Grip, 6);
        Assert.True(run.Car.Setup.Power > 1);
        Assert.True(run.Car.Setup.Limit < 1);
        Assert.Equal(Build.Profile(), run.Car.Setup);
        Do(Job.Remove, "left");
        var car = Catalog.ById[_data.Car];
        _data.Owned["ford_gt"] = 1;
        Assert.True(Street.Sell(_data, car));
        Assert.False(Shop.Cars.ContainsKey(car.Id));
        Assert.Single(Shop.Bin);
        Assert.Equal(Dynamics.Standard, Build.Profile());
    }

    [Fact]
    public void StudioRefillsUndoAndBrakeConstraintsUseTheSameValidator()
    {
        var mark = new SurfaceMark(0x112233, 2, 50, 50, 25, 15, false);
        for (int i = 0; i < 5; i++) Do(Job.Paint, "hood", mark: mark);
        Assert.NotNull(Shop.Quote(_data, _data.Car, Job.Paint, "hood", 0, 1, out _, mark: mark));
        Do(Job.Sheet);
        Do(Job.Undo, "hood");
        Assert.Equal(4, Build.At("hood")!.Marks.Count);
        Assert.Equal(5, Shop.Stamps);
        Assert.Equal(99980, _data.Credits);
        var b = Workshop.Factory();
        b.Parts["fw"] = Workshop.Catalog[Find("fw", 15, 65)];
        b.Parts["fb"] = Workshop.Catalog.First(p => p.Slot == "fb" && p.Name == "Big brake");
        Assert.Equal("Big brakes need 18 in rims or larger", Workshop.Check(b, CarFit.For("ford_gt")!));
        b.Parts["fw"] = Workshop.Catalog[Find("fw", 21, 150, -100)];
        Assert.Equal("Too large for the wheel arch", Workshop.Check(b, CarFit.For("ford_gt")!));
    }

    [Fact]
    public void BoostChangesMeasuredLaunchAndRaceSetupMatchesRoam()
    {
        var pavement = WorldData.Pavement();
        var stock = Street.Roam(pavement, _data);
        var draft = Build.Tune.ToArray();
        draft[4] = 1750;
        Do(Job.Tune, tune: draft);
        var tuned = Street.Roam(pavement, _data);
        var race = Street.StartRace(pavement, _data, Street.Races[0]);
        Assert.Equal(tuned.Car.Setup, race.Car.Setup);
        var input = new Input { Thr = 1 };
        for (int i = 0; i < 120; i++)
        {
            Sim.StepCar(stock, stock.Car, input, Sim.Dt, null);
            Sim.StepCar(tuned, tuned.Car, input, Sim.Dt, null);
        }
        Assert.True(tuned.Car.Speed > stock.Car.Speed);
    }

    [Theory]
    [InlineData("fw", "rimsize", "rearsize")]
    [InlineData("rw", "rearsize", "rimsize")]
    public void FixedDiameterPreventsChargingForAnOverriddenSize(string slot, string locked, string available)
    {
        _data.Car = "ford_gt";
        _data.Owned[_data.Car] = 1;
        var car = Catalog.ById[_data.Car];
        Assert.True(Street.BuyMod(_data, car, Mods.Get("rims"), 2));
        Do(Job.Swap, index: Find(slot, 18));
        double cash = _data.Credits;
        Assert.Equal("Set in the workbench", Mods.HardwareConflict(Build, locked));
        Assert.False(Street.BuyMod(_data, car, Mods.Get(locked), 1));
        Assert.Equal(cash, _data.Credits);
        Assert.False(Mods.Owns(_data, car.Id, Mods.Get(locked), 1));
        Assert.True(Street.BuyMod(_data, car, Mods.Get(available), 1));
        Do(Job.Swap, index: Array.FindIndex(Workshop.Catalog, p => p.Slot == slot && p.Diameter == 0));
        Assert.True(Street.BuyMod(_data, car, Mods.Get(locked), 1));
    }

    [Fact]
    public void EverySupportedCarCanBeTakenApartAndRefitted()
    {
        int count = 0;
        foreach (var car in Catalog.Cars.Where(c => Workshop.Supported(c.Id)))
        {
            count++;
            var fit = CarFit.For(car.Id)!;
            var b = Workshop.Factory();
            Assert.Null(Workshop.Check(b, fit));
            foreach (var s in Workshop.Sockets.Where(s => !s.Empty))
            {
                var item = Workshop.Group(b, s.Id);
                var stripped = b.Copy();
                foreach (var p in item.Parts()) stripped.Parts.Remove(p.Slot);
                Assert.Null(Workshop.Fit(stripped, fit, item, false, out var restored));
                Assert.Null(restored.Blocker());
                Assert.Equal(b.Parts.Count, restored.Parts.Count);
            }
        }
        Assert.Equal(1241, count);
    }
}
