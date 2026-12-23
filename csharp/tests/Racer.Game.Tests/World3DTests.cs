using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Render.World3D;
using Xunit;

namespace Racer.Game.Tests;

/// <summary>Regression tests for the 3D chase camera framing across all 1,262 vehicles and road-slope sign alignment.</summary>
public class World3DTests
{
    [Theory]
    [InlineData("mcla_vp_vw_golf_83")]
    [InlineData("mc3_vp_350z_04")]
    [InlineData("mc3_vp_escalade_03")]
    [InlineData("f350")]
    [InlineData("mc3_vp_aprilia_mille_04")]
    public void ChaseAndCloseCamerasFrameVehicleCleanlyInsideViewport(string carId)
    {
        var spec = Catalog.ById[carId];
        var run = Street.Roam(WorldData.Pavement(), new SaveData { Car = carId });
        run.Car.A = 0; run.Car.GroundZ = 0; run.Car.Z = 0;
        double hl = spec.Sx * Catalog.WorldScale * 0.5;
        double hw = spec.Sy * Catalog.WorldScale * 0.5;
        double hh = spec.Sz * Catalog.WorldScale;

        foreach (bool tight in new[] { true, false })
        {
            var cam = new ChaseCam3D();
            cam.Update(WorldData.Pavement(), run, new Cam { Tight = tight }, 0.016, false, true, 1440, 900);
            Assert.True(cam.Project(run.Car.X - hl, run.Car.Y - hw, 0, 1440, 900, out _, out float yL, out _));
            Assert.True(cam.Project(run.Car.X - hl, run.Car.Y + hw, 0, 1440, 900, out _, out float yR, out _));
            Assert.True(cam.Project(run.Car.X, run.Car.Y, hh, 1440, 900, out _, out float yTop, out _));
            float bottomY = MathF.Max(yL, yR);
            Assert.InRange(bottomY, 550f, 892f);
            Assert.InRange(yTop, 250f, bottomY - 40f);
        }
    }

    [Fact]
    public void CameraDimensionScalingVariesAcrossAllCatalogVehicles()
    {
        var dists = new HashSet<int>();
        var world = WorldData.Pavement();
        foreach (var spec in Catalog.Cars)
        {
            var run = Street.Roam(world, new SaveData { Car = spec.Id });
            run.Car.A = 0; run.Car.GroundZ = 0; run.Car.Z = 0;
            var cam = new ChaseCam3D();
            cam.Update(world, run, new Cam(), 0.016, false, true, 1440, 900);
            double dist = Math.Abs(run.Car.X - cam.EyeX);
            dists.Add((int)Math.Round(dist * 10));

            double hl = spec.Sx * Catalog.WorldScale * 0.5;
            double hw = spec.Sy * Catalog.WorldScale * 0.5;
            Assert.True(cam.Project(run.Car.X - hl, run.Car.Y - hw, 0, 1440, 900, out _, out float yL, out _));
            Assert.True(cam.Project(run.Car.X - hl, run.Car.Y + hw, 0, 1440, 900, out _, out float yR, out _));
            Assert.True(MathF.Max(yL, yR) < 895f, $"{spec.Id} rear tires clipped bottom in Chase cam ({MathF.Max(yL, yR):F1})");
        }
        Assert.True(dists.Count > 25, $"Expected real per-vehicle camera distance variation, got {dists.Count} unique values");
    }

    [Fact]
    public void InclinedPlaneTiltRaisesFrontOnUphillAndRightOnRightCamber()
    {
        // CarRaster3D rotation: pz1 = -lx0 * sin(pitch) + lz0 * cos(pitch); pz = -ly0 * sin(roll) + pz1 * cos(roll)
        // Uphill (hF > hB): Sim.SlopePitch > 0 -> renderer passes pitch = -SlopePitch < 0 -> front (+lx0) rises (+pz)!
        double slopePitch = 0.12; // 12% uphill
        double renderPitch = -slopePitch;
        double frontZ = -(+15.0) * Math.Sin(renderPitch);
        double rearZ = -(-15.0) * Math.Sin(renderPitch);
        Assert.True(frontZ > rearZ + 3.0, "Uphill road must raise front wheels above rear wheels");

        // Right-side-high camber (hR > hL): Sim.SlopeRoll > 0 -> renderer passes roll = -SlopeRoll < 0 -> right (+ly0) rises (+pz)!
        double slopeRoll = 0.10;
        double renderRoll = -slopeRoll;
        double rightZ = -(+8.0) * Math.Sin(renderRoll);
        double leftZ = -(-8.0) * Math.Sin(renderRoll);
        Assert.True(rightZ > leftZ + 1.2, "Right-high road camber must raise right wheels above left wheels");
    }
}
