using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Ui;
using SkiaSharp;

namespace Racer.Game.Tests;

/// <summary>Every customization option must fit every car it is offered on, and must visibly change it.</summary>
public class CustomizeTests
{
    private static readonly string[] Representative = ["49_coupe", "f150", "mc3_vp_350z_04", "mcla_vp_vw_golf_83", "ford_gt", "gt4_daih0005", "gt4_fiat0001"];

    private static CarLook Full(CarFit fit, int pick)
    {
        var look = CarLook.Stock;
        foreach (var c in Mods.All.Where(c => c.Kind == ModKind.Geometry && c.Fits(fit)))
            look = look.With(c, pick < 0 ? c.Options.Length - 1 : Math.Min(pick, c.Options.Length - 1));
        return look;
    }

    private static void InBounds(CarSpec car, CarKit.Builder b, string what)
    {
        Assert.True(b.Vertices.TrueForAll(float.IsFinite), what);
        if (b.Vertices.Count == 0) return;
        Assert.True(b.MinX >= -CarKit.Pad + 1 && b.MaxX <= car.Sx + CarKit.Pad - 1, $"{what} x[{b.MinX:0.0},{b.MaxX:0.0}] sx {car.Sx}");
        Assert.True(b.MinY >= -CarKit.Pad + 1 && b.MaxY <= car.Sy + CarKit.Pad - 1, $"{what} y[{b.MinY:0.0},{b.MaxY:0.0}] sy {car.Sy}");
        Assert.True(b.MaxZ + 1 < 256 && b.Boxes.All(x => x.Z0 >= 0 && x.Z1 <= 251), what);
        Assert.True(b.Boxes.Count <= 600, $"{what} boxes {b.Boxes.Count}");
    }

    [Fact]
    public void EveryGeometryOptionStaysInsideThePaddedBoundsOnEveryCar()
    {
        foreach (var car in Catalog.Cars)
        {
            var fit = CarFit.For(car.Id)!;
            Assert.True(car.Sx + 2 * CarKit.Pad < 256 && car.Sy + 2 * CarKit.Pad < 256, car.Id);
            foreach (int pick in new[] { 1, 3, -1 })
            {
                var look = Full(fit, pick);
                InBounds(car, CarKit.Build(fit, look, 0xc02020), $"{car.Id} kit {pick}");
                var stance = Stance.For(fit, look);
                Assert.InRange(stance.Drop, 0, Math.Max(0, fit.Clearance - .8) + 1e-9);
                InBounds(car, CarKit.BuildWheels(fit, look, 0xc02020, stance), $"{car.Id} wheels {pick}");
            }
            if (fit.IsBike) Assert.Empty(CarKit.Build(fit, Full(fit, -1), 0xc02020).Vertices);
        }
    }

    [Fact]
    public void EveryShapeOptionIsDistinctOnEveryCar()
    {
        int checkedOptions = 0;
        var shapes = Mods.All.Where(c => c.Kind == ModKind.Geometry && (c.Group is ModGroup.Body or ModGroup.Extras) && !c.IsColor).ToList();
        foreach (var car in Catalog.Cars)
        {
            var fit = CarFit.For(car.Id)!;
            foreach (var c in shapes.Where(c => c.Fits(fit)))
            {
                var seen = new List<CarKit.Builder>();
                for (int option = 1; option < c.Options.Length; option++)
                {
                    var b = CarKit.Build(fit, CarLook.Stock.With(c, option), 0x2a6f97);
                    Assert.True(b.Indices.Count > 0, $"{car.Id} {c.Id} {option} is empty");
                    InBounds(car, b, $"{car.Id} {c.Id} {option}");
                    Assert.True(Distinct(seen, b), $"{car.Id} {c.Id} option {option} is not distinct");
                    checkedOptions++;
                }
            }
            if (!fit.IsBike)
            {
                var wheels = new List<CarKit.Builder>();
                for (int rim = 1; rim < Mods.Get("rims").Options.Length; rim++)
                {
                    var b = CarKit.BuildWheels(fit, CarLook.Stock.With(Mods.Get("rims"), rim), 0x2a6f97, default);
                    Assert.True(Distinct(wheels, b), $"{car.Id} rim {rim} is not distinct");
                }
            }
        }
        Assert.True(checkedOptions >= 1200 * 30, $"checked {checkedOptions}");
    }

    internal static bool Distinct(List<CarKit.Builder> seen, CarKit.Builder b)
    {
        foreach (var other in seen)
            if (other.Vertices.Count == b.Vertices.Count && other.Vertices.SequenceEqual(b.Vertices) && other.Indices.SequenceEqual(b.Indices))
                return false;
        seen.Add(b);
        return true;
    }

    [Fact]
    public void ContoursClampAtAndAboveTheLastRow()
    {
        foreach (var car in Catalog.Cars)
        {
            var f = CarFit.For(car.Id)!;
            if (f.IsBike) continue;
            Assert.Equal(f.X0 + f.RearGrid[^5], f.RearX(f.Yc, f.TailZ + 100), 5);
            Assert.Equal(f.X1 + f.NoseGrid[^5], f.NoseX(f.Yc, f.NoseZ + CarFit.ZOff[^1]), 5);
        }
    }

    // Fit the relevant layer first. Use asymmetrical artwork so a reflection is observable.
    private static CarLook BaseFor(ModCategory c)
    {
        var look = CarLook.Stock;
        if (c.Group == ModGroup.Wheels && c.Id is not ("rims" or "tyres" or "height" or "offset" or "rearrims"))
            return look.With(Mods.Get("rims"), 1);
        if (c.Id == "kitcolor") return look.With(Mods.Get("front"), 1).With(Mods.Get("skirts"), 1).With(Mods.Get("spoiler"), 1);
        if (c.Group != ModGroup.Paint) return look;
        if (c.Id != "paint" && !c.Id.StartsWith("panel")) look = look.With(Mods.Get("paint"), 25);
        if (c.Id == "vinylcolor") return look.With(Mods.Get("vinyl"), 1);
        foreach (var layer in new[] { "vinyl2", "decal", "number" })
            if (c.Id != layer && c.Id.StartsWith(layer, StringComparison.Ordinal))
                return look.With(Mods.Get(layer), layer == "number" ? 17 : 4);
        return look;
    }

    [Fact]
    public async Task EveryOptionVisiblyChangesRepresentativeCars()
    {
        var meshes = new MeshStore(Racer.Game.Platform.Paths.DataDir());
        var misses = new List<string>();
        foreach (string id in Representative)
        {
            await meshes.Ensure(id);
            var source = meshes.Get(id)!;
            var stock = CarModel.Get(id);
            foreach (var c in Mods.All.Where(c => c.Kind != ModKind.World && Mods.Fits(id, c)))
            {
                double angle = GameUi.FocusAngle(c.Focus);
                if (double.IsNaN(angle)) angle = .38;
                double elevation = c.Focus == ModFocus.Top ? .66 : .18;
                double scale = (c.Focus == ModFocus.Wheel ? 480.0 : 204.0) / stock.Sx;
                SKBitmap Render(CarLook look)
                {
                    var (mesh, model) = CarKit.Resolve(source, stock, look);
                    return CarProjector.Project(model, mesh, angle, new ProjectOptions { Scale = scale }, elevation, 2);
                }
                var baseLook = BaseFor(c);
                var a = Render(baseLook);
                int width = a.Width;
                var pixels = a.Pixels;
                for (int o = 1; o < c.Options.Length; o++)
                {
                    var b = Render(baseLook.With(c, o));
                    var after = b.Pixels;
                    int pad = (b.Width - width) / 2;
                    int changed = 0;
                    for (int y = 0; y < width; y++)
                        for (int x = 0; x < width; x++)
                        {
                            var p = pixels[y * width + x];
                            var q = after[(y + pad) * b.Width + x + pad];
                            if (p.Alpha != q.Alpha || Math.Abs(p.Red - q.Red) + Math.Abs(p.Green - q.Green) + Math.Abs(p.Blue - q.Blue) > 12)
                                changed++;
                        }
                    if (changed < 4) misses.Add($"{id} {c.Id}:{o}={changed}");
                }
            }
        }
        Assert.True(misses.Count == 0, string.Join(", ", misses));
    }

    [Theory]
    [InlineData("gt4_bmw_0004")]
    [InlineData("gt4_subr0017")]
    public void SlimPlateKeepsItsCarrierAgainstRecessedPanels(string id)
    {
        var spec = Catalog.ById[id];
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), id, spec.Version);
        var look = CarLook.Stock.With(Mods.Get("plate"), 3);
        var plate = CarKit.Build(CarFit.For(id)!, look, spec.Factory, spec.Factory, mesh);
        Assert.NotEmpty(plate.Indices);
        Assert.Equal(0, Racer.Game.Platform.AttachmentAudit.Detached(plate, mesh));
    }

    [Fact]
    public void StudioLightingPreservesSilhouetteAndPaintPicker()
    {
        const string id = "gt4_daih0015";
        var spec = Catalog.ById[id];
        var source = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), id, spec.Version);
        var look = CarLook.Stock.With(Mods.Get("paint"), 5).With(Mods.Get("rims"), 1);
        var (mesh, model) = CarKit.Resolve(source, CarModel.Get(id), look);
        var options = new ProjectOptions { Scale = 1.5 };
        int width = CarProjector.Project(model, mesh, .45, options, .22, 2).Width;
        var original = new PanelPoint?[width * width];
        options.Pick = original;
        var a = CarProjector.Project(model, mesh, .45, options, .22, 2).Pixels;
        options.Pick = new PanelPoint?[original.Length];
        options.Studio = true;
        var b = CarProjector.Project(model, mesh, .45, options, .22, 2).Pixels;
        Assert.Contains(original, point => point != null);
        Assert.True(original.SequenceEqual(options.Pick));
        Assert.Equal(a.Select(p => p.Alpha), b.Select(p => p.Alpha));
        Assert.False(a.SequenceEqual(b));
    }

    [Fact]
    public void BrightBakedGlassRejectsPaintWithoutTintingBrightTrim()
    {
        const string id = "gt_simulation_mmgrr";
        var look = CarLook.Stock.With(Mods.Get("paint"), 5).With(Mods.Get("tint"), 3);
        var model = CarShade.Apply(CarModel.Get(id), CarFit.For(id)!, look, 0xff0000, 0);
        byte[] original = [195, 204, 211];
        foreach (double side in new[] { -1.0, 1.0 })
        {
            byte[] pixel = [.. original];
            model.Shade!.Pixel(pixel, 0, true, false, 75, 32 + side * 28, 39, 0, side, .1, .8);
            Assert.Equal(original, pixel);
            byte[] door = [145, 20, 27];
            model.Shade.Pixel(door, 0, true, false, 75, 32 + side * 28, 39, 0, side, .1, .8);
            Assert.NotEqual(new byte[] { 145, 20, 27 }, door);
            model.Shade.Pixel(pixel, 0, true, false, 75, 32 + side * 28, 24, 0, side, .1, .8);
            Assert.NotEqual(original, pixel);
        }
    }

    [Fact]
    public void SirionGrilleClearsThePlateAndRailReachesBothArches()
    {
        const string id = "gt4_daih0015";
        var spec = Catalog.ById[id];
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), id, spec.Version);
        var fit = CarFit.For(id)!;
        V3[] Points(string category, int style)
        {
            var look = CarLook.Stock.With(Mods.Get(category), style);
            var v = CarKit.Build(fit, look, spec.Factory, spec.Factory, mesh).Vertices;
            return [.. Enumerable.Range(0, v.Count / 13).Select(i => new V3(v[13 * i], v[13 * i + 1], v[13 * i + 2]))];
        }

        // The factory X4 plate ends at z=18. The lamps start outside the centre opening.
        var grille = Points("grille", 1);
        Assert.NotEmpty(grille);
        Assert.All(grille, p => Assert.True(p.Z > 18 && Math.Abs(p.Y - fit.Yc) < 12));
        var rail = Points("skirts", 4);
        var flares = Points("fenders", 3);
        foreach (int side in new[] { -1, 1 })
            foreach (double x in new[] { rail.Min(p => p.X), rail.Max(p => p.X) })
            {
                var end = rail.Where(p => p.X == x && side * (p.Y - fit.Yc) > 0).ToArray();
                Assert.Contains(flares, p => Math.Abs(p.X - x) < 1 &&
                    p.Y >= end.Min(q => q.Y) && p.Y <= end.Max(q => q.Y) &&
                    p.Z >= end.Min(q => q.Z) && p.Z <= end.Max(q => q.Z));
            }
    }

    [Fact]
    public void DeckLipsStayOnOnePanelAcrossCurvedRoofsAndFactoryWings()
    {
        foreach (string id in new[] { "gt4_daih0015", "gt4_mits0067", "gt_simulation_acosn", "gt4_opel0002", "gt_simulation_n432r" })
        {
            var spec = Catalog.ById[id];
            var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), id, spec.Version);
            var fit = CarFit.For(id)!;
            foreach (int style in fit.IsHatch ? new[] { 1, 2, 5 } : new[] { 1, 2 })
            {
                var look = CarLook.Stock.With(Mods.Get("spoiler"), style);
                var lip = CarKit.Build(fit, look, spec.Factory, spec.Factory, mesh);
                var lowest = lip.Vertices.Where((_, i) => i % 13 == 2).Min();
                Assert.True(lip.MaxZ - lowest < fit.H * .25, $"{id} lip {style} folds down the body");
                Assert.Equal(0, Racer.Game.Platform.AttachmentAudit.Detached(lip, mesh));
            }
        }
    }

    [Fact]
    public void AComposedCarKeepsItsBodyAndGainsParts()
    {
        var spec = Catalog.ById[Catalog.StarterCar];
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), spec.Id, spec.Version);
        var model = CarModel.Get(spec.Id, 1);
        var kit = CarLook.Stock.With(Mods.Get("front"), 1).With(Mods.Get("spoiler"), 3).With(Mods.Get("rims"), 4);
        var (composed, cm) = CarKit.Resolve(mesh, model, kit);
        Assert.Same(composed, CarKit.Resolve(mesh, model, kit).Mesh); // cached
        Assert.Same(cm, CarKit.Resolve(mesh, model, kit).Model);
        Assert.Same(mesh, CarKit.Resolve(mesh, model, null).Mesh);    // stock stays untouched
        Assert.True(composed.Indices.Length > mesh.Indices.Length && composed.Cells.Length > mesh.Cells.Length);
        Assert.Equal(model.Sx + 2 * CarKit.Pad, cm.Sx); Assert.Equal(model.Sy + 2 * CarKit.Pad, cm.Sy); Assert.True(cm.Sz >= model.Sz);
        for (int i = 0; i < mesh.Vertices.Length; i += 13) Assert.Equal(mesh.Vertices[i] + CarKit.Pad, composed.Vertices[i]);
        Assert.All(composed.Indices, ix => Assert.InRange(ix, 0, composed.Vertices.Length / 13 - 1));
        Assert.NotNull(cm.Shade);
        using var stock = CarPreview.Render(new MeshStore(Racer.Game.Platform.Paths.DataDir()), spec, 1, 2.6, 160, 120);
        Assert.Null(stock); // not loaded yet: the preview waits for the mesh instead of drawing a half car
    }

    [Fact]
    public void PaintOnlyLooksReuseTheStockMesh()
    {
        var spec = Catalog.ById[Catalog.StarterCar];
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), spec.Id, spec.Version);
        var model = CarModel.Get(spec.Id, 0);
        var look = CarLook.Stock.With(Mods.Get("paint"), 5).With(Mods.Get("finish"), 2).With(Mods.Get("vinyl"), 3).With(Mods.Get("tint"), 2);
        var (m2, shaded) = CarKit.Resolve(mesh, model, look);
        Assert.Same(mesh, m2);
        Assert.NotNull(shaded.Shade);
        Assert.Equal(Mods.PaintColors[5].Rgb, shaded.Shade!.Paint);
        Assert.Same(shaded, CarKit.Resolve(mesh, model, look).Model);
    }

    [Fact]
    public void LoweringMovesTheBodyButNotTheWheels()
    {
        var spec = Catalog.Cars.First(c => CarFit.For(c.Id) is { } f && Mods.DropRoom(f) >= 3);
        var fit = CarFit.For(spec.Id)!;
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), spec.Id, spec.Version);
        var model = CarModel.Get(spec.Id, 0);
        var look = CarLook.Stock.With(Mods.Get("height"), 3);
        var stance = Stance.For(fit, look);
        Assert.True(stance.Drop > 1, $"{spec.Id} drop {stance.Drop}");
        var (low, _) = CarKit.Resolve(mesh, model, look);
        int moved = 0, kept = 0;
        for (int i = 0; i < mesh.Vertices.Length; i += 13)
        {
            float x = mesh.Vertices[i], y = mesh.Vertices[i + 1], z = mesh.Vertices[i + 2];
            bool arch = false;
            for (int axle = 0; axle < 2 && !arch; axle++)
            {
                var w = fit.WheelAt(axle)!.Value;
                double dx = x - w.X, dz = z - w.Z, ay = Math.Abs(y - w.CenterY);
                if (ay > w.Inner - 1.5 && ay <= w.Face + 0.6 && dx * dx + dz * dz <= (w.R + 0.12) * (w.R + 0.12) && !Stance.IsWheel(fit, x, y, z)) arch = true;
            }
            if (Stance.IsWheel(fit, x, y, z) || arch) { Assert.True(Math.Abs(z - low.Vertices[i + 2]) < 0.01); kept++; }
            else if (z > stance.Drop + .3) { Assert.True(Math.Abs((z - stance.Drop) - low.Vertices[i + 2]) < 0.01); moved++; }
        }
        Assert.True(moved > 100 && kept > 20, $"moved {moved} kept {kept}");
    }

    [Fact]
    public void BrowsingManyLooksKeepsOnlyAFewComposites()
    {
        var spec = Catalog.ById[Catalog.StarterCar];
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), spec.Id, spec.Version);
        var model = CarModel.Get(spec.Id, 0);
        var first = CarLook.Stock.With(Mods.Get("front"), 1);
        var built = CarKit.Resolve(mesh, model, first).Mesh;
        Assert.Same(built, CarKit.Resolve(mesh, model, first).Mesh);
        for (int rim = 1; rim <= CarKit.Keep + 2; rim++) CarKit.Resolve(mesh, model, CarLook.Stock.With(Mods.Get("rims"), rim));
        Assert.NotSame(built, CarKit.Resolve(mesh, model, first).Mesh); // the oldest was dropped, so memory stays bounded
    }

    [Fact]
    public void TheTitleImageKeyChangesWithTheLook()
    {
        var d = new SaveData { Credits = 1e6 };
        var car = Catalog.ById[Catalog.StarterCar];
        d.Owned[car.Id] = 1;
        string stock = Mods.Look(d, car.Id)?.Key ?? "stock";
        Assert.True(Street.BuyMod(d, car, Mods.Get("spoiler"), 1));
        string kit = Mods.Look(d, car.Id)!.Key;
        Assert.NotEqual(stock, kit);
        Assert.True(Street.BuyMod(d, car, Mods.Get("finish"), 3));
        Assert.NotEqual(kit, Mods.Look(d, car.Id)!.Key);
    }
}
