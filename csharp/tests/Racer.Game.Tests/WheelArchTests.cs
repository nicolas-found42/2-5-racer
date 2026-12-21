using Racer.Core;
using Racer.Game.App;
using Racer.Game.Platform;
using Racer.Game.Render;

namespace Racer.Game.Tests;

/// <summary>GT1 body cutouts leave the wheel-arch ring open unless dark backing covers it.</summary>
public class WheelArchTests
{
    // Unfixed counts for these six ids: 2428, 1169, 963, 70, 817, 466.
    // With backing the first four reach 0; c_30n and d_pgr retain 166 and 188
    // residual pixels, so their caps leave ~20% headroom and stay well below baseline.
    [Theory]
    [InlineData("gt_simulation_hacsn", 0)]
    [InlineData("gt_simulation_a_a7r", 0)]
    [InlineData("gt_simulation_an16n", 0)]
    [InlineData("gt_simulation_n_15r", 0)]
    [InlineData("gt_simulation_c_30n", 200)]
    [InlineData("gt_simulation_d_pgr", 224)]
    public void GT1WheelArchesHaveDarkBacking(string id, int maxBackgroundPixels)
    {
        var spec = Catalog.ById[id];
        var mesh = CarMeshData.Load(Paths.DataDir(), id, spec.Version);
        var model = CarModel.Get(id, 0);
        var fit = CarFit.For(id)!;
        Assert.True(fit.HasWheels, $"{id} has fitted wheels");

        var bmp = CarProjector.Project(model, mesh, 0, new ProjectOptions { Scale = 4 }, 0, 1);
        // Project returns the shared target bitmap; read it before any other projection.
        var pixels = bmp.Pixels;
        int width = bmp.Width, height = bmp.Height, transparent = 0;
        for (int axle = 0; axle < 2; axle++)
        {
            var w = fit.WheelAt(axle)!.Value;
            double cx = width / 2.0 + 4 * (w.X - spec.Sx / 2.0), cy = width / 2.0 - 4 * w.Z, r = 4 * w.R;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    double dx = (x - cx) / r, dy = (y - cy) / r, d = Math.Sqrt(dx * dx + dy * dy);
                    if (d >= 1.02 && d <= 1.42 && y - cy < .05 * r && pixels[y * width + x].Alpha == 0)
                        transparent++;
                }
        }
        Assert.True(transparent <= maxBackgroundPixels,
            $"{id}: {transparent} transparent wheel-arch pixels (limit {maxBackgroundPixels})");
    }

    [Fact]
    public void GT1WheelArchBackingIsNotPaintable()
    {
        var (mesh, model) = Workshopped("gt_simulation_c_30n");
        var options = new ProjectOptions { Scale = 4 };
        int width = CarProjector.Project(model, mesh, 0, options, 0, 1).Width;
        options.Pick = new PanelPoint?[width * width];
        var pixels = CarProjector.Project(model, mesh, 0, options, 0, 1).Pixels;
        Assert.Contains(options.Pick, p => p != null);
        Assert.Contains(pixels, Backing);
        Assert.DoesNotContain(pixels.Where((p, i) => Backing(p) && options.Pick[i] != null), Backing);
    }

    [Fact]
    public void OtherGamesKeepTheirAlphaCutOpenings()
    {
        var (mesh, model) = Workshopped("gt4_toyt0030");
        Assert.DoesNotContain(CarProjector.Project(model, mesh, 0, new ProjectOptions { Scale = 4 }, 0, 1).Pixels, Backing);
    }

    private static bool Backing(SkiaSharp.SKColor c) => c is { Red: 24, Green: 24, Blue: 28, Alpha: 255 };

    private static (CarMeshData, CarModel) Workshopped(string id)
    {
        var source = CarMeshData.Load(Paths.DataDir(), id, Catalog.ById[id].Version);
        return CarKit.Resolve(source, CarModel.Get(id), CarLook.Stock.WithBuild(Workshop.Factory()));
    }
}
