using Racer.Core;
using Racer.Game.App;
using Racer.Game.Render;
using Racer.Game.Platform;

namespace Racer.Game.Tests;

public class WorkbenchTests
{
    [Fact]
    public void ConfirmCancelTransferAndRoadworthinessThroughMenus()
    {
        using var g = new Scripted(800, 520);
        g.StartRoam();
        g.Save.D.Credits = 50000;
        g.App.Ui.Enter(Street.Shops[0]); g.Frames(2);
        g.Click("custom"); g.Key("KeyB");
        g.Key("Enter");
        Assert.False(g.App.Ui.ClickAction("bpage", "1"));
        g.Key("Escape"); Assert.Empty(g.Save.D.Shop.Bin);
        g.Click("bgo"); g.Click("yes");
        Assert.Equal(2, Assert.Single(g.Save.D.Shop.Bin).Children.Count);
        g.Click("bpage", "2"); g.Click("bextra");
        g.Click("bgo"); g.Click("yes");
        Assert.Empty(g.Save.D.Shop.Bin);
        g.Click("bpage", "4");
        g.Click("bgo"); g.Click("no");
        Assert.Equal(5, g.Save.D.Shop.Stamps);
        g.Click("bgo"); g.Click("yes");
        Assert.Equal(4, g.Save.D.Shop.Stamps);
        g.Click("bpage", "3"); g.Key("ArrowRight");
        g.Click("bgo"); g.Click("yes");
        g.Click("bpage", "0");
        while (g.App.Ui.BenchSlot != "driver") g.Key("ArrowDown");
        g.Click("bgo"); g.Click("yes");
        var d = g.Save.D;
        Assert.Equal("Driver seat", d.Shop.Read(d.Car).Blocker());
        g.App.Drive(null, null); g.Frames(2);
        Assert.Equal("garage", g.Screen);
        g.Click("custom"); g.Click("bench"); g.Click("bpage", "2");
        g.Click("bgo"); g.Click("yes");
        g.App.Drive(null, null); g.Until(() => g.App.State == GameState.Race);
        Assert.True(g.App.Run!.Car.Setup.Spring > 1);
        Assert.Equal(50000, d.Credits);
        var again = new Save(g.Save.Path); again.Load();
        Assert.True(again.Ok);
        Assert.Single(again.D.Shop.Read(d.Car).At("left")!.Marks);
    }

    [Fact]
    public async Task MissingWheelsSuppressOnlyCopiedTrianglesAndRefittingRestoresThem()
    {
        var store = new MeshStore(Paths.DataDir());
        string id = Catalog.StarterCar;
        await store.Ensure(id);
        var source = store.Get(id)!;
        var original = source.Indices.ToArray();
        var sheet = Workshop.Factory();
        sheet.Parts.Remove("fw"); sheet.Parts.Remove("ft");
        var (mesh, _) = CarKit.Resolve(source, CarModel.Get(id), CarLook.Stock.WithBuild(sheet));
        Assert.False(mesh.Indices.SequenceEqual(original));
        Assert.True(source.Indices.SequenceEqual(original));
        var (restored, _) = CarKit.Resolve(source, CarModel.Get(id), CarLook.Stock.WithBuild(Workshop.Factory()));
        Assert.True(restored.Indices.SequenceEqual(original));
    }

    [Fact]
    public async Task PickingAndFillingOnlyChangeVisibleSamplesOfTheSelectedPanel()
    {
        var store = new MeshStore(Paths.DataDir());
        string id = Catalog.StarterCar;
        await store.Ensure(id);
        var source = store.Get(id)!;
        var sheet = Workshop.Factory();
        (CarMeshData, CarModel) Model() => CarKit.Resolve(source, CarModel.Get(id), CarLook.Stock.WithBuild(sheet));
        var (mesh, m) = Model();
        var options = new ProjectOptions { Scale = 3 };
        int width = CarProjector.Project(m, mesh, 0, options, .1, 1).Width;
        options.Pick = new PanelPoint?[width * width];
        var before = CarProjector.Project(m, mesh, 0, options, .1, 1).Pixels;
        var hits = options.Pick.ToArray();
        Assert.Null(hits[0]);
        sheet.Stamp("left", new SurfaceMark(0xff0000, 0, 50, 50, 20, 0, false));
        (mesh, m) = Model();
        var after = CarProjector.Project(m, mesh, 0, options, .1, 1).Pixels;
        int changed = 0;
        for (int i = 0; i < before.Length; i++)
        {
            if (before[i] == after[i]) continue;
            Assert.Equal("left", hits[i]?.Panel);
            changed++;
        }
        Assert.True(changed > 500);
    }
}
