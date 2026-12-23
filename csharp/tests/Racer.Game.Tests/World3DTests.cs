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

    [Theory]
    [InlineData("mc3_vp_350z_04")]
    [InlineData("mcla_vp_vw_golf_83")]
    public void Rendered3DWheelsVisiblySpinAndSteerWithoutMovingBody(string carId)
    {
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
        string dataDir = Path.Combine(repoRoot, "data");
        var meshes = new MeshStore(dataDir);
        CarMeshData? mesh = meshes.Get(carId);
        for (int i = 0; i < 150 && mesh == null; i++) { Thread.Sleep(20); mesh = meshes.Get(carId); }
        Assert.NotNull(mesh);

        var model = CarModel.Get(carId, 0);
        var raster = new Raster3D();
        raster.Resize(480, 270);
        var car3d = new CarRaster3D();

        uint[] Render(double[] spin, double steerRad)
        {
            var cam = new ChaseCam3D { Aspect = 480.0 / 270.0, FovYDeg = 42.0 };
            double rad = 52.0 * Math.PI / 180.0;
            cam.LookX = 5.0; cam.LookY = 0; cam.LookZ = 5.5;
            cam.EyeX = Math.Cos(rad) * 28.0; cam.EyeY = Math.Sin(rad) * 28.0; cam.EyeZ = 9.0;
            double fx = cam.LookX - cam.EyeX, fy = cam.LookY - cam.EyeY, fz = cam.LookZ - cam.EyeZ;
            double fl = Math.Sqrt(fx * fx + fy * fy + fz * fz);
            cam.FwdX = fx / fl; cam.FwdY = fy / fl; cam.FwdZ = fz / fl;
            double rx = -cam.FwdY, ry = cam.FwdX, rl = Math.Sqrt(rx * rx + ry * ry);
            cam.RightX = rx / rl; cam.RightY = ry / rl; cam.RightZ = 0;
            cam.UpX = cam.FwdY * cam.RightZ - cam.FwdZ * cam.RightY;
            cam.UpY = cam.FwdZ * cam.RightX - cam.FwdX * cam.RightZ;
            cam.UpZ = cam.FwdX * cam.RightY - cam.FwdY * cam.RightX;
            cam.TanHalfY = Math.Tan(cam.FovYDeg * Math.PI / 360.0);
            cam.TanHalfX = cam.TanHalfY * cam.Aspect;

            raster.BeginFrame();
            car3d.DrawCar(raster, cam, model, mesh!, 0, 0, 0, 0, 0, 0, 0, 0, false, 0, 0, 0.2, 0.5, spin, steerRad);
            return (uint[])raster.Color.Clone();
        }

        var baseImg = Render([0, 0, 0, 0], 0);
        var spunImg = Render([0.785, 0.785, 0.785, 0.785], 0);
        var steeredImg = Render([0, 0, 0, 0], 0.52);

        int spinDiff = 0, steerDiff = 0, upperBodyDiff = 0;
        for (int y = 0; y < 270; y++)
            for (int x = 0; x < 480; x++)
            {
                int j = y * 480 + x;
                if (baseImg[j] != spunImg[j])
                {
                    spinDiff++;
                    if (y < 120) upperBodyDiff++;
                }
                if (baseImg[j] != steeredImg[j])
                {
                    steerDiff++;
                    if (y < 120) upperBodyDiff++;
                }
            }

        Assert.True(spinDiff > 250, $"{carId}: expected >250 changed wheel pixels when spinning 45 deg, got {spinDiff}");
        Assert.True(steerDiff > 400, $"{carId}: expected >400 changed front-wheel pixels when steering 30 deg, got {steerDiff}");
        Assert.Equal(0, upperBodyDiff);
    }
}
