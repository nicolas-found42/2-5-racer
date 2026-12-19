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
            Assert.True(b.MinX >= -CarKit.Pad + 1 && b.MaxX <= car.Sx + CarKit.Pad - 1, $"{car.Id} x[{b.MinX:0.0},{b.MaxX:0.0}] sx {car.Sx}");
            Assert.True(b.MinY >= -CarKit.Pad + 1 && b.MaxY <= car.Sy + CarKit.Pad - 1, $"{car.Id} y[{b.MinY:0.0},{b.MaxY:0.0}] sy {car.Sy}");
            Assert.True(b.MaxZ + 1 < 256 && b.Boxes.All(x => x.Z0 >= 0), car.Id);
            Assert.True(car.Sx + 2 * CarKit.Pad < 256 && car.Sy + 2 * CarKit.Pad < 256, car.Id);
        }
    }

    [Fact]
    public void EveryNonBikeCarGetsFiveDistinctStylesInEverySlot()
    {
        int checkedStyles = 0;
        foreach (var car in Catalog.Cars)
        {
            var fit = CarFit.For(car.Id)!;
            if (fit.Slots.Count == 0) continue; // bikes, carriages and concept bikes are excluded non-cars
            for (int slot = 0; slot < Parts.Slots; slot++)
            {
                Assert.Equal(6, Parts.Styles(slot));
                Assert.True(Parts.Fits(car.Id, slot), $"{car.Id} slot {slot}");
                var seen = new HashSet<string>();
                for (int style = 1; style <= 5; style++)
                {
                    var styles = new int[Parts.Slots]; styles[slot] = style;
                    var b = CarKit.Build(fit, styles, 0x2a6f97);
                    Assert.NotEmpty(b.Indices);
                    Assert.All(b.Vertices, v => Assert.True(float.IsFinite(v)));
                    Assert.True(b.Boxes.Count <= 260, $"{car.Id} slot {slot} style {style} boxes {b.Boxes.Count}");
                    Assert.True(b.Boxes.All(x => x.Z0 >= 0 && x.Z1 <= 251), $"{car.Id} boxes z");
                    string sig = $"{b.Vertices.Count}:{b.Indices.Count}:{b.Boxes.Count}:{b.MinX:0.0}:{b.MaxX:0.0}:{b.MinY:0.0}:{b.MaxY:0.0}:{b.MaxZ:0.0}";
                    Assert.True(seen.Add(sig), $"{car.Id} slot {slot} style {style} is not distinct");
                    checkedStyles++;
                }
            }
        }
        Assert.True(checkedStyles >= 5 * 5 * 1200);
    }

    [Fact]
    public async Task RepresentativeStylesChangeTheRenderedCar()
    {
        string[] ids = ["49_coupe", "f150", "mc3_vp_350z_04", "mcla_vp_vw_golf_83", "ford_gt", "gt4_daih0005", "gt4_fiat0001"];
        double[] angles = [0.62, 0.12, -2.45, 2.45, -2.45];
        var meshes = new MeshStore(Racer.Game.Platform.Paths.DataDir());
        foreach (string id in ids) await meshes.Ensure(id);
        const int w = 200, h = 150;
        foreach (string id in ids)
        {
            var car = Catalog.ById[id];
            for (int slot = 0; slot < Parts.Slots; slot++)
            {
                using var stock = CarPreview.Render(meshes, car, 0, angles[slot], w, h)!;
                Assert.NotNull(stock);
                for (int style = 1; style <= 5; style++)
                {
                    var styles = new int[Parts.Slots]; styles[slot] = style;
                    using var tuned = CarPreview.Render(meshes, car, 0, angles[slot], w, h, null, new Loadout(styles, 0))!;
                    int changed = 0;
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            var a = stock.GetPixel(x, y); var b = tuned.GetPixel(x, y);
                            if (a.Alpha != b.Alpha || Math.Abs(a.Red - b.Red) + Math.Abs(a.Green - b.Green) + Math.Abs(a.Blue - b.Blue) > 36) changed++;
                        }
                    double frac = changed / (double)(w * h);
                    Assert.True(frac >= 0.002, $"{id} slot {slot} style {style} changed only {frac:P2}");
                }
            }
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
