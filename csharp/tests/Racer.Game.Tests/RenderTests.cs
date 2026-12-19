using Racer.Core;
using Racer.Game.App;
using Racer.Game.Render;
using Racer.Game.Ui;
using SkiaSharp;

namespace Racer.Game.Tests;

public class RenderTests
{
    [Fact]
    public void StarterCarMeshLoadsAndPassesItsChecksum()
    {
        var spec = Catalog.ById[Catalog.StarterCar];
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), spec.Id, spec.Version);
        Assert.True(mesh.Vertices.Length > 0); Assert.True(mesh.Indices.Length > 0); Assert.True(mesh.Cells.Length > 0);
    }

    [Fact]
    public void ATamperedMeshIsRejected()
    {
        var spec = Catalog.ById[Catalog.StarterCar];
        Assert.Throws<InvalidDataException>(() => CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), spec.Id, "0000000000000000"));
    }

    [Fact]
    public void EveryScreenDrawsAtSmallAndRetinaSizes()
    {
        foreach (var (w, h, dpr) in new[] { (800f, 520f, 1f), (1440f, 900f, 2f) })
        {
            using var g = new Scripted(w, h, dpr);
            Assert.True(g.Host.UiBitmap.Width == (int)(w * dpr));
            var seen = new List<string> { g.Screen };
            g.Click("help"); seen.Add(g.Screen); g.Key("Escape");
            g.Click("settings"); seen.Add(g.Screen); g.Key("Escape");
            g.StartRoam(); seen.Add("hud");
            g.Key("Escape"); seen.Add(g.Screen);
            g.Click("map"); seen.Add(g.Screen); g.Key("KeyM");
            g.App.Ui.Enter(Street.Shops[0]); g.Frames(10); seen.Add(g.Screen);
            g.App.Ui.Enter(Street.Shops[1]); g.Frames(10); seen.Add(g.Screen);
            Assert.Equal(["title", "help", "settings", "hud", "pause", "map", "garage", "dealer"], seen);
            // something was actually drawn: the menu layer is not blank
            Assert.Contains(g.Host.UiBitmap.Pixels, p => p.Alpha > 0);
        }
    }

    [Fact]
    public void TheWorldFrameIsNotBlank()
    {
        using var g = new Scripted();
        g.StartRoam(); g.Frames(10);
        var px = g.App.R.Frame.Pixels;
        Assert.True(px.Select(p => (p.Red, p.Green, p.Blue)).Distinct().Count() > 50);
    }

    [Fact]
    public void ToastShowsAndFades()
    {
        using var g = new Scripted();
        g.App.Ui.Toast("Car sold");
        g.Frames(30);
        Assert.Contains(g.Host.UiBitmap.Pixels, p => p.Alpha > 200);
        g.Frames(200);
        g.Frames(2);
        // faded away: the title still draws, but the toast box (paper colour near 44 % of the height) is gone
        var bmp = g.Host.UiBitmap;
        Assert.NotEqual(new SKColor(0xf3, 0xf0, 0xe6), bmp.GetPixel(bmp.Width / 2, (int)(bmp.Height * .44) + 8));
    }

    [Fact]
    public void VeilStripFadesTheWayTheStylesheetDoes()
    {
        using var plain = GameUi.VeilStrip(1); using var title = GameUi.VeilStrip(2);
        Assert.InRange(plain.GetPixel(0, 0).Alpha, 196, 202); Assert.InRange(plain.GetPixel(0, 255).Alpha, 227, 233);
        Assert.InRange(title.GetPixel(0, 0).Alpha, 62, 66); Assert.InRange(title.GetPixel(0, 87).Alpha, 11, 15); Assert.InRange(title.GetPixel(0, 255).Alpha, 207, 211);
    }

    [Fact]
    public void TextMeasuresWithLetterSpacingAndFallback()
    {
        float plain = Text.Measure("RACER", Face.Disp900, 40), spaced = Text.Measure("RACER", Face.Disp900, 40, 4);
        Assert.Equal(plain + 5 * 4, spaced, 2);
        Assert.True(Text.Measure("↑↓←→", Face.Pix, 12) > 20); // arrows come from a system face
        Assert.Equal(["one two", "three"], Text.Wrap("one two three", Face.Body500, 16, Text.Measure("one two", Face.Body500, 16) + 1));
    }

    [Fact]
    public void GeneratedPartsStayInsideThePaddedBoundsOnEveryCar()
    {
        foreach (var car in Catalog.Cars)
        {
            var fit = CarFit.For(car.Id)!;
            var styles = Enumerable.Range(0, Parts.Slots).Select(s => Parts.Styles(s) - 1).ToArray();
            var b = CarKit.Build(fit, styles, 0xc02020);
            if (fit.Slots.Count == 0) { Assert.Empty(b.Vertices); continue; }
            Assert.NotEmpty(b.Indices);
            Assert.All(b.Vertices, v => Assert.True(float.IsFinite(v)));
            Assert.True(b.MinX >= -CarKit.Pad + 1 && b.MaxX <= car.Sx + CarKit.Pad - 1, car.Id);
            Assert.True(b.MinY >= -CarKit.Pad + 1 && b.MaxY <= car.Sy + CarKit.Pad - 1, car.Id);
            Assert.True(b.MaxZ + 1 < 256 && b.Boxes.All(x => x.Z0 >= 0), car.Id);
            Assert.True(car.Sx + 2 * CarKit.Pad < 256 && car.Sy + 2 * CarKit.Pad < 256, car.Id);
        }
    }

    [Fact]
    public void AComposedCarKeepsItsBodyAndGainsParts()
    {
        var spec = Catalog.ById[Catalog.StarterCar];
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), spec.Id, spec.Version);
        var model = CarModel.Get(spec.Id, 1);
        var kit = new Loadout([1, 1, 1, 1, 3], 0);
        var (composed, cm) = CarKit.Resolve(mesh, model, kit);
        Assert.Same(composed, CarKit.Resolve(mesh, model, kit).Mesh); // cached
        Assert.Same(mesh, CarKit.Resolve(mesh, model, null).Mesh);    // stock stays untouched
        Assert.True(composed.Indices.Length > mesh.Indices.Length && composed.Cells.Length > mesh.Cells.Length);
        Assert.Equal(model.Sx + 2 * CarKit.Pad, cm.Sx); Assert.Equal(model.Sy + 2 * CarKit.Pad, cm.Sy); Assert.True(cm.Sz >= model.Sz);
        for (int i = 0; i < mesh.Vertices.Length; i += 13) Assert.Equal(mesh.Vertices[i] + CarKit.Pad, composed.Vertices[i]);
        Assert.All(composed.Indices, ix => Assert.InRange(ix, 0, composed.Vertices.Length / 13 - 1));
        using var stock = CarPreview.Render(new MeshStore(Racer.Game.Platform.Paths.DataDir()), spec, 1, 2.6, 160, 120);
        Assert.Null(stock); // not loaded yet: the preview waits for the mesh instead of drawing a half car
    }

    [Fact]
    public void BrowsingManyLoadoutsKeepsOnlyAFewComposites()
    {
        var spec = Catalog.ById[Catalog.StarterCar];
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), spec.Id, spec.Version);
        var model = CarModel.Get(spec.Id, 0);
        var first = new Loadout([1, 0, 0, 0, 0], 0);
        var built = CarKit.Resolve(mesh, model, first).Mesh;
        Assert.Same(built, CarKit.Resolve(mesh, model, first).Mesh);
        for (int style = 1; style <= CarKit.Keep + 2; style++) CarKit.Resolve(mesh, model, new Loadout([0, 0, 0, style % 3 + 1, 0], style % 4));
        Assert.NotSame(built, CarKit.Resolve(mesh, model, first).Mesh); // the oldest was dropped, so memory stays bounded
    }

    [Fact]
    public void TheTitleImageIsRedrawnWhenThePartsChange()
    {
        var d = new SaveData { Credits = 1e6 };
        var car = Catalog.ById[Catalog.StarterCar];
        string stock = Parts.Loadout(d, car.Id)?.Key ?? "stock";
        Assert.True(Street.BuyPart(d, car, (int)PartSlot.Spoiler, 1));
        Assert.NotEqual(stock, Parts.Loadout(d, car.Id)!.Key);
        Street.SetPartColor(d, car, 2);
        Assert.Contains(":2", Parts.Loadout(d, car.Id)!.Key);
    }
}
