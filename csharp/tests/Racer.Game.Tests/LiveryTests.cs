using Racer.Core;
using Racer.Game.Render;

namespace Racer.Game.Tests;

/// <summary>Layered livery: independent layer colours, transforms, fitted panel masks, old vinyl fallback and allocation-free pixels.</summary>
public class LiveryTests
{
    private const int BasePaint = 0x28384a;
    private static readonly string[] NewIds =
    [
        "vinyl2", "vinyl2color", "vinyl2scale", "vinyl2rotate", "vinyl2x", "vinyl2y", "vinyl2mirror", "vinyl2opacity",
        "decal", "decalcolor", "decalscale", "decalrotate", "decalx", "decaly", "decalmirror", "decalopacity",
        "number", "numbercolor", "numberscale", "numberrotate", "numberx", "numbery", "numbermirror", "numberopacity",
        "panelhood", "panelroof", "paneltrunk",
    ];

    private static CarFit Fit => CarFit.For(Catalog.StarterCar)!;
    private static CarSpec Spec => Catalog.ById[Catalog.StarterCar];

    private static CarShade Shade(CarLook look, out CarFit fit, int paint = BasePaint)
    {
        fit = Fit;
        var s = new CarShade
        {
            Paint = paint, Factory = paint, X0 = fit.X0, X1 = fit.X1, Yc = fit.Yc, Hw = Math.Max(1, fit.Hw),
            H = Math.Max(1, fit.H), Belt = Math.Max(fit.HoodZ, fit.DeckZ) - 1,
            Vinyl = look["vinyl"], VinylRgb = Mods.Get("vinylcolor").Options[look["vinylcolor"]].Rgb,
        };
        s.ApplyLivery(fit, look);
        return s;
    }

    private static CarLook Look(params (string Id, int Option)[] picks)
    {
        var look = CarLook.Stock;
        foreach (var (id, option) in picks) look = look.With(Mods.Get(id), option);
        return look;
    }

    private static int Color(string id, int option) => Mods.Get(id).Options[option].Rgb;

    private static (int Hits, long Sig) SideScan(CarShade s, CarFit fit, int paint, int overlay)
    {
        int hits = 0; long sig = 17;
        double y = fit.Yc + Math.Max(1, fit.Hw) * .9;
        for (double x = fit.X0 + 1; x < fit.X1 - 1; x += 1.5)
            for (double z = .12 * fit.H + 1; z < .88 * fit.H; z += 1.5)
            {
                int rgb = s.LiveryRgb(x, y, z, 0, 1, 0);
                if (rgb != paint) hits++;
                sig = unchecked(sig * 31 + rgb);
            }
        return (hits, sig);
    }

    private static int SideHits(CarShade s, CarFit fit, int paint)
    {
        int hits = 0;
        double y = fit.Yc - Math.Max(1, fit.Hw) * .9;
        for (double x = fit.X0 + 1; x < fit.X1 - 1; x += 1.5)
            for (double z = .12 * fit.H + 1; z < .88 * fit.H; z += 1.5)
                if (s.LiveryRgb(x, y, z, 0, -1, 0) != paint) hits++;
        return hits;
    }

    [Fact]
    public void LiveryCatalogRegistersEveryLayerAndFitsCars()
    {
        var fit = Fit;
        Assert.False(fit.IsBike);
        foreach (string id in NewIds)
        {
            Assert.True(Mods.ById.TryGetValue(id, out var c), id);
            Assert.Equal(ModGroup.Paint, c!.Group);
            Assert.Equal(ModKind.Shading, c.Kind);
            Assert.True(c.Fits(fit), id);
            Assert.InRange(c.Options.Length, 2, 63);
            Assert.Equal(0, c.Options[0].Tier);
        }
        Assert.True(Mods.Get("number").IsColor == false);
        Assert.True(Mods.Get("vinyl2color").IsColor);
        Assert.True(Mods.Get("panelhood").IsColor);
        Assert.Equal("27", Mods.NumberText(17));
    }

    [Fact]
    public void StockPaintAndOriginalVinylKeepTheirExactPixels()
    {
        var fit = Fit;
        var stock = Shade(CarLook.Stock, out _);
        var oldLook = Look(("vinyl", 3), ("vinylcolor", 4));
        var s = Shade(oldLook, out _);
        int vinyl = Color("vinylcolor", 4);
        int covered = 0;
        for (double x = fit.X0 + 1; x < fit.X1 - 1; x += 2)
            for (double z = .12 * fit.H + 1; z < .88 * fit.H; z += 2)
            {
                double y = fit.Yc + fit.Hw * .9;
                Assert.Equal(BasePaint, stock.LiveryRgb(x, y, z, 0, 1, 0));
                bool expectedPattern = s.Pattern(x, y, z, 0, 1, 0);
                int expected = expectedPattern ? vinyl : BasePaint;
                Assert.Equal(expected, s.LiveryRgb(x, y, z, 0, 1, 0));
                if (expectedPattern) covered++;
            }
        Assert.True(covered > 5);
    }

    [Fact]
    public void PanelColorsUseFittedMasksAndStayIndependent()
    {
        var fit = Fit;
        int hood = Color("panelhood", 5), roof = Color("panelroof", 12), trunk = Color("paneltrunk", 18);
        var s = Shade(Look(("panelhood", 5), ("panelroof", 12), ("paneltrunk", 18)), out fit);
        double xh = (fit.Hx + fit.X1) * .5, xr = (fit.RoofX + fit.Hx) * .5, xt = (fit.X0 + fit.Dx) * .5;
        Assert.Equal(hood, s.LiveryRgb(xh, fit.Yc, fit.Dz, 0, 0, 1));
        Assert.Equal(roof, s.LiveryRgb(xr, fit.Yc, fit.H, 0, 0, 1));
        Assert.Equal(trunk, s.LiveryRgb(xt, fit.Yc, fit.Tz, 0, 0, 1));
        // Side faces are not panel-coloured, and the three masks differ from one another.
        Assert.NotEqual(hood, s.LiveryRgb(xh, fit.Yc + fit.Hw * .9, fit.H * .5, 0, 1, 0));
        Assert.True(hood != roof && roof != trunk && hood != trunk);
        // Each panel option is independently selectable.
        var onlyHood = Shade(Look(("panelhood", 5)), out _);
        Assert.Equal(hood, onlyHood.LiveryRgb(xh, fit.Yc, fit.Dz, 0, 0, 1));
        Assert.Equal(BasePaint, onlyHood.LiveryRgb(xr, fit.Yc, fit.H, 0, 0, 1));
        Assert.Equal(BasePaint, onlyHood.LiveryRgb(xt, fit.Yc, fit.Tz, 0, 0, 1));
    }

    [Fact]
    public void SecondVinylHasDistinctPatternsAndIndependentColors()
    {
        var count = Mods.Get("vinyl2").Options.Length;
        var sigs = new HashSet<long>();
        int red = Color("vinyl2color", 4), blue = Color("vinyl2color", 11);
        for (int option = 1; option < count; option++)
        {
            var redLook = Look(("vinyl2", option), ("vinyl2color", 4));
            var blueLook = Look(("vinyl2", option), ("vinyl2color", 11));
            var sRed = Shade(redLook, out var fit);
            var sBlue = Shade(blueLook, out _);
            int redHits = SideHits(sRed, fit, BasePaint);
            int blueHits = SideHits(sBlue, fit, BasePaint);
            Assert.True(redHits > 4, $"vinyl2 {option} covers {redHits}");
            Assert.Equal(redHits, blueHits);
            Assert.True(sigs.Add(SideScan(sRed, fit, BasePaint, red).Sig), $"vinyl2 pattern {option} repeats");
            Assert.NotEqual(red, blue);
        }
    }

    [Fact]
    public void SecondVinylTransformControlsAllChangeTheResult()
    {
        var baseLook = Look(("vinyl2", 4), ("vinyl2color", 4));
        var s0 = Shade(baseLook, out var fit);
        var baseline = SideScan(s0, fit, BasePaint, Color("vinyl2color", 4));
        Assert.True(baseline.Hits > 4);
        foreach (var (id, option) in new[] { ("vinyl2scale", 4), ("vinyl2rotate", 3), ("vinyl2x", 1), ("vinyl2y", 1), ("vinyl2mirror", 1), ("vinyl2opacity", 2) })
        {
            var s = Shade(Look(("vinyl2", 4), ("vinyl2color", 4), (id, option)), out _);
            var scan = SideScan(s, fit, BasePaint, Color("vinyl2color", 4));
            Assert.True(scan.Sig != baseline.Sig, $"{id} option {option} does not change the livery");
            Assert.True(scan.Hits > 0, $"{id} option {option} hides the layer");
        }
        // Opacity produces a blend between the body paint and the layer colour.
        var op = Shade(Look(("vinyl2", 4), ("vinyl2color", 4), ("vinyl2opacity", 2)), out _);
        bool blended = false;
        double y = fit.Yc + fit.Hw * .9;
        for (double x = fit.X0 + 1; x < fit.X1 - 1 && !blended; x += 1.5)
            for (double z = .12 * fit.H + 1; z < .88 * fit.H; z += 1.5)
            {
                int rgb = op.LiveryRgb(x, y, z, 0, 1, 0);
                if (rgb != BasePaint && rgb != Color("vinyl2color", 4)) { blended = true; break; }
            }
        Assert.True(blended);
    }

    [Fact]
    public void DecalsAndNumbersRecolorTransformAndBlendIndependently()
    {
        var fit = Fit;
        int decalOptions = Mods.Get("decal").Options.Length;
        var decalSigs = new HashSet<long>();
        for (int option = 1; option < decalOptions; option++)
        {
            var s = Shade(Look(("decal", option), ("decalcolor", 5)), out _);
            Assert.True(SideHits(s, fit, BasePaint) > 2, $"decal {option} is invisible");
            Assert.True(decalSigs.Add(SideScan(s, fit, BasePaint, 0).Sig), $"decal {option} repeats");
        }
        var d0 = Shade(Look(("decal", 4), ("decalcolor", 5)), out fit);
        var db = SideScan(d0, fit, BasePaint, 0);
        foreach (var (id, option) in new[] { ("decalscale", 2), ("decalrotate", 4), ("decalx", 2), ("decaly", 2), ("decalmirror", 1), ("decalopacity", 3) })
        {
            var s = Shade(Look(("decal", 4), ("decalcolor", 5), (id, option)), out _);
            Assert.NotEqual(db.Sig, SideScan(s, fit, BasePaint, 0).Sig);
        }
        var redDecal = Shade(Look(("decal", 1), ("decalcolor", 4)), out _);
        var blueDecal = Shade(Look(("decal", 1), ("decalcolor", 11)), out _);
        Assert.NotEqual(SideScan(redDecal, fit, BasePaint, 0).Sig, SideScan(blueDecal, fit, BasePaint, 0).Sig);

        int numberOptions = Mods.Get("number").Options.Length;
        var numberSigs = new HashSet<long>();
        for (int option = 1; option < numberOptions; option++)
        {
            var s = Shade(Look(("number", option), ("numbercolor", 5), ("numberscale", 4)), out _);
            Assert.True(SideHits(s, fit, BasePaint) > 2, $"number {option} is invisible");
            Assert.True(numberSigs.Add(SideScan(s, fit, BasePaint, 0).Sig), $"number {option} repeats");
        }
        var n0 = Shade(Look(("number", 2), ("numbercolor", 5), ("numberscale", 3)), out fit);
        var nb = SideScan(n0, fit, BasePaint, 0);
        foreach (var (id, option) in new[] { ("numberscale", 4), ("numberrotate", 3), ("numberx", 1), ("numbery", 2), ("numbermirror", 1), ("numberopacity", 2) })
        {
            var s = Shade(Look(("number", 2), ("numbercolor", 5), ("numberscale", 3), (id, option)), out _);
            Assert.NotEqual(nb.Sig, SideScan(s, fit, BasePaint, 0).Sig);
        }
        // Number colour is independent from the decal and vinyl colours.
        var sNum = Shade(Look(("number", 1), ("numbercolor", 4), ("decal", 1), ("decalcolor", 11), ("vinyl2", 1), ("vinyl2color", 7)), out _);
        var nums = SideScan(sNum, fit, BasePaint, 0);
        Assert.True(nums.Hits > 4);
    }

    [Theory]
    [InlineData("mcla_vpd_lr_hse_08")]
    [InlineData("gt4_niss0090")]
    [InlineData("mc3_vp_montecarlo_78")]
    [InlineData("gt4_daih0015")]
    public void LoweredAndPaddedCarsKeepGraphicsOffBrightAndTaggedWindows(string id)
    {
        var fit = CarFit.For(id)!;
        var look = Look(("vinyl", 1), ("vinyl2", 2), ("vinyl2scale", 5),
            ("decal", 2), ("decalscale", 4), ("decalrotate", 3), ("decaly", 3),
            ("number", 11), ("numberscale", 4), ("numbery", 3), ("height", 4));
        var shade = CarShade.Apply(CarModel.Get(id), fit, look, BasePaint, CarKit.Pad).Shade!;
        int hits = 0;
        foreach (int side in new[] { -1, 1 })
            for (double x = fit.SkirtX0 + CarKit.Pad; x <= fit.SkirtX1 + CarKit.Pad; x++)
                for (double z = 1; z < shade.H; z++)
                {
                    double y = shade.Yc + side * .85 * shade.Hw;
                    var rgb = shade.LiveryRgb(x, y, z, 0, side, 0);
                    if (z > shade.Belt)
                    {
                        Assert.Equal(BasePaint, rgb);
                        Assert.Null(shade.Locate(x, y, z, side, 0));
                    }
                    else if (rgb != BasePaint) hits++;
                    byte[] pixel = [184, 187, 192, 255];
                    shade.Pixel(pixel, 0, true, true, x, y, z, 0, side, 0, .9);
                    Assert.True(pixel.AsSpan().SequenceEqual(new byte[] { 184, 187, 192, 255 }));
                }
        Assert.True(hits > 0);
    }

    [Fact]
    public void RaceNumberClearsTheAstraRaisedSideSkirt()
    {
        const string id = "gt4_opel0002";
        var spec = Catalog.ById[id];
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), id, spec.Version);
        var fit = CarFit.For(id)!;
        var look = Look(("number", 8), ("numbercolor", 5), ("numberscale", 4));
        var shade = CarShade.Apply(CarModel.Get(id), fit, look, BasePaint, 0, mesh).Shade!;
        foreach (int side in new[] { -1, 1 })
        {
            int hits = 0;
            for (double x = fit.SkirtX0; x < fit.SkirtX1; x += .5)
                for (double z = 1; z < shade.H; z += .5)
                {
                    if (shade.LiveryRgb(x, fit.Yc + side * 30, z, 0, side, 0) == BasePaint) continue;
                    // This mesh's protruding sill ends at row 12 on both sides.
                    Assert.InRange(z, 13, shade.Belt);
                    hits++;
                }
            Assert.True(hits > 20);
        }
    }

    [Fact]
    public void LiveryPixelsDoNotAllocate()
    {
        var fit = Fit;
        var look = Look(("vinyl", 5), ("vinylcolor", 4), ("vinyl2", 11), ("vinyl2color", 6), ("vinyl2scale", 2),
            ("decal", 3), ("decalcolor", 4), ("decalrotate", 2), ("number", 17), ("numbercolor", 0),
            ("panelhood", 3), ("panelroof", 8), ("paneltrunk", 12), ("vinyl2opacity", 1));
        var s = Shade(look, out fit);
        double y = fit.Yc + fit.Hw * .9;
        for (int i = 0; i < 200; i++) _ = s.LiveryRgb(fit.X0 + 10 + i, y, 20, 0, 1, 0);
        long before = GC.GetAllocatedBytesForCurrentThread();
        int acc = 0;
        for (int iter = 0; iter < 20; iter++)
            for (double x = fit.X0 + 1; x < fit.X1 - 1; x += 2)
                for (double z = .12 * fit.H + 1; z < .88 * fit.H; z += 2)
                    acc += s.LiveryRgb(x, y, z, 0, 1, 0);
        long after = GC.GetAllocatedBytesForCurrentThread();
        Assert.True(acc != 0);
        Assert.True(after - before < 1024, $"livery allocated {after - before} bytes");
    }
}
