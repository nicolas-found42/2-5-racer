using Racer.Core;
using Racer.Game.Platform;
using Racer.Game.Render;

namespace Racer.Game.Tests;

public class HoodAndWheelTests
{
    [Theory]
    [InlineData("gt4_daih0015")]
    [InlineData("gt4_mits0067")]
    [InlineData("mcla_vpd_lr_hse_08")]
    public void EveryHoodSeatsOnTheOriginalMesh(string id)
    {
        var spec = Catalog.ById[id];
        var mesh = CarMeshData.Load(Paths.DataDir(), id, spec.Version);
        var fit = CarFit.For(id)!;
        var hoods = Mods.Get("hood");
        for (int style = 1; style < hoods.Options.Length; style++)
        {
            var look = CarLook.Stock.With(hoods, style);
            var panel = CarKit.Build(fit, look, spec.Factory, spec.Factory, mesh);
            Assert.NotEmpty(panel.Indices);
            Assert.Equal(0, AttachmentAudit.Detached(panel, mesh));
            if (style == 3 && id == "gt4_daih0015")
            {
                // The old block crowded the windscreen and ended halfway down the bonnet.
                double length = fit.X1 - fit.Hx;
                Assert.True(panel.MinX > fit.Hx + .2 * length);
                Assert.True(panel.MaxX > fit.Hx + .7 * length);
                Assert.InRange(panel.MaxZ, fit.Hz, fit.Hz + 2);
            }
        }
    }

    [Theory]
    [InlineData("gt4_daih0015")]
    [InlineData("mcla_vpd_lr_hse_08")]
    public void EveryRimHasSlopedSpokesAndDepthAboveTheBrakeDisc(string id)
    {
        var fit = CarFit.For(id)!;
        var w = fit.WheelAt(1)!.Value;
        var rims = Mods.Get("rims");
        for (int style = 1; style < rims.Options.Length; style++)
        {
            var look = CarLook.Stock.With(rims, style).With(Mods.Get("rimsize"), 3);
            var v = CarKit.BuildWheels(fit, look, Catalog.ById[id].Factory, default).Vertices;
            double min = double.PositiveInfinity, max = double.NegativeInfinity, outerMax = double.NegativeInfinity;
            int slopes = 0;
            for (int i = 0; i < v.Count; i += 13)
            {
                if (v[i] < (fit.WheelAt(0)!.Value.X + w.X) * 0.5 || v[i + 1] < w.CenterY) continue;
                double depth = v[i + 1] - w.CenterY - w.Face;
                outerMax = Math.Max(outerMax, depth);
                double dx = v[i] - w.X, dz = v[i + 2] - w.Z;
                double radius = Math.Sqrt(dx * dx + dz * dz) / w.R;
                if (radius is < .30 or > .59) continue; // Exclude the hub and polished lip.
                min = Math.Min(min, depth);
                max = Math.Max(max, depth);
                if (Math.Abs(v[i + 11]) is > .18f and < .92f) slopes++;
            }
            Assert.True(max - min > .09 * w.R, $"{id} rim {style} lacks relief above the brake ({max - min:F2})");
            Assert.True(slopes >= 12, $"{id} rim {style} has flat spoke faces ({slopes})");
            Assert.True(outerMax <= .35, $"{id} rim {style} protrudes past tyre face ({outerMax:+0.00})");
        }
    }

    [Fact]
    public void WheelCloseUpKeepsTheSamePositionAndShadingAsTheFullCar()
    {
        const string id = "gt4_daih0015";
        var source = CarMeshData.Load(Paths.DataDir(), id, Catalog.ById[id].Version);
        var look = CarLook.Stock.With(Mods.Get("rims"), 9);
        var (mesh, model) = CarKit.Resolve(source, CarModel.Get(id), look);
        var options = new ProjectOptions { Scale = 4, Studio = true };
        var full = CarProjector.Project(model, mesh, 0, options, .14, 2);
        // A new projection can evict the shared bitmap. Copy both its stride and pixels first.
        int width = full.Width, middle = width / 2;
        var pixels = full.Pixels;
        options.Crop = (128, 42, -6);
        var crop = CarProjector.Project(model, mesh, 0, options, .14, 2);
        Assert.Equal(128, crop.Width);
        var close = crop.Pixels;
        Assert.Contains(close, pixel => pixel.Alpha > 0);
        int differences = 0;
        // Skip the projector's one-pixel transparent border.
        for (int y = 1; y < 127; y++)
            for (int x = 1; x < 127; x++)
            {
                int column = middle + 42 * 4 + x - 64, row = middle - 6 * 4 + y - 64;
                if (pixels[row * width + column] != close[y * 128 + x]) differences++;
            }
        // Moving the origin before conversion to floats can round a channel differently.
        Assert.InRange(differences, 0, 126 * 126 / 100);
    }
}
