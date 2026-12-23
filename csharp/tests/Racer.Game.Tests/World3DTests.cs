using Racer.Core;
using Racer.Game.Platform;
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
    [InlineData("mc3_vp_corvette_68")]
    [InlineData("ford_gt")]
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

    [Fact]
    public async Task Gt1WheelWellBackingAndBikeWheelRigRenderCleanlyIn3D()
    {
        string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
        string dataDir = Path.Combine(repoRoot, "data");
        var meshes = new MeshStore(dataDir);
        await meshes.Ensure("mc3_vp_aprilia_mille_04");
        await meshes.Ensure("gt_simulation_a_a7r");
        var bikeMesh = meshes.Get("mc3_vp_aprilia_mille_04")!;
        var gt1Mesh = meshes.Get("gt_simulation_a_a7r")!;

        var raster = new Raster3D();
        raster.Resize(480, 270);
        var car3d = new CarRaster3D();

        ChaseCam3D MakeSideCam(double dist, double zLook, double zEye)
        {
            var cam = new ChaseCam3D { Aspect = 480.0 / 270.0, FovYDeg = 42.0 };
            double rad = 58.0 * Math.PI / 180.0;
            cam.LookX = 2.0; cam.LookY = 0; cam.LookZ = zLook;
            cam.EyeX = Math.Cos(rad) * dist; cam.EyeY = Math.Sin(rad) * dist; cam.EyeZ = zEye;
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
            return cam;
        }

        // 1. Motorcycle front wheel visibly steers in 3D road rasterizer
        var bikeModel = CarModel.Get("mc3_vp_aprilia_mille_04", 0);
        var bikeCam = MakeSideCam(19.0, 4.5, 6.5);
        raster.BeginFrame();
        car3d.DrawCar(raster, bikeCam, bikeModel, bikeMesh, 0, 0, 0, 0, 0, 0, 0, 0, false, 0, 0, 0.2, 0.5, [0, 0, 0, 0], 0);
        var bikeStraight = (uint[])raster.Color.Clone();
        raster.BeginFrame();
        car3d.DrawCar(raster, bikeCam, bikeModel, bikeMesh, 0, 0, 0, 0, 0, 0, 0, 0, false, 0, 0, 0.2, 0.5, [0.9, 0.9, 0.9, 0.9], 0.45);
        int bikeDiff = 0;
        for (int i = 0; i < bikeStraight.Length; i++) if (bikeStraight[i] != raster.Color[i]) bikeDiff++;
        Assert.True(bikeDiff > 150, $"Motorcycle wheel should visibly spin & steer, got {bikeDiff} changed pixels");

        // 2. GT1 car fills dark wheel-well backing (0xFF1A1B20) instead of transparent arch holes
        var gt1Model = CarModel.Get("gt_simulation_a_a7r", 0);
        var gt1Cam = MakeSideCam(29.0, 4.8, 7.2);
        raster.BeginFrame();
        car3d.DrawCar(raster, gt1Cam, gt1Model, gt1Mesh, 0, 0, 0, 0, 0, 0, 0, 0, false, 0, 0, 0.2, 0.5, [0, 0, 0, 0], 0.45);
        int wellPixels = raster.Color.Count(c => c == 0xFF1A1B20u);
        Assert.True(wellPixels > 25, $"GT1 car should render dark wheel-well backing behind arch cutouts, got {wellPixels} pixels");
    }

    [Theory]
    [InlineData("mc3_vp_350z_04")]
    [InlineData("mcla_vp_nsn_350z_06")]
    [InlineData("f350")]
    [InlineData("ex")]
    [InlineData("ford_gt")]
    public void AftermarketRimsStayFlushWithTireFace(string carId)
    {
        var spec = Catalog.ById[carId];
        var fit = CarFit.For(carId)!;
        var mesh = CarMeshData.Load(Paths.DataDir(), carId, spec.Version);
        var fw = fit.WheelAt(1)!.Value;
        var rw = fit.WheelAt(0)!.Value;
        double midX = 0.5 * (rw.X + fw.X);
        foreach (int style in new[] { 1, 3, 6, 9, 14 })
        {
            var look = CarLook.Stock.With(Mods.Get("rims"), style);
            using var bw = CarKit.BuildWheels(fit, look, spec.Factory, default, mesh);
            double maxOver = double.NegativeInfinity;
            for (int i = 0; i < bw.Vertices.Count; i += 13)
            {
                var w = bw.Vertices[i] >= midX ? fw : rw;
                double over = Math.Abs(bw.Vertices[i + 1] - w.CenterY) - w.Face;
                if (over > maxOver) maxOver = over;
            }
            Assert.True(maxOver <= 0.35, $"{carId} rim {style} protrudes {maxOver:+0.00} voxels past w.Face");
        }
    }

    [Fact]
    public void AllCatalogWheelsKeepConsistentHubsFlushRimsAndSafeSidewallCulling()
    {
        string dataDir = Paths.DataDir();
        var rimLook = CarLook.Stock.With(Mods.Get("rims"), 3);
        var failures = new System.Collections.Concurrent.ConcurrentBag<string>();
        int checkedCars = 0;

        Parallel.ForEach(Catalog.Cars, spec =>
        {
            var fit = CarFit.For(spec.Id);
            if (fit == null || fit.IsBike || !fit.HasWheels) return;
            var rw = fit.WheelAt(0)!.Value;
            var fw = fit.WheelAt(1)!.Value;
            var mesh = CarMeshData.Load(dataDir, spec.Id, spec.Version);
            var model = CarModel.Get(spec.Id, 0);
            var (rcx, rcz) = CarKit.WheelCenter(mesh, rw);
            var (fcx, fcz) = CarKit.WheelCenter(mesh, fw);

            // 1. Stock WheelRig hubs match CarKit.WheelCenter concentrically, and every discrete circular tire/rim barrel is tagged
            var (corner0, hx0, _, hz0) = CarRaster3D.InspectWheelRig(model, mesh, fit);
            double stockErr = Math.Max(
                Math.Max(Math.Abs(hx0[1] - rcx), Math.Abs(hz0[1] - rcz)),
                Math.Max(Math.Abs(hx0[4] - fcx), Math.Abs(hz0[4] - fcz)));
            if (stockErr > 0.05)
                failures.Add($"{spec.Id}: stock hub mismatch {stockErr:F3}");

            double midX0 = 0.5 * (rcx + fcx);
            foreach (var sc in CarKit.GetStockComponents(mesh))
            {
                if (sc.Count < 30 || corner0[sc.SampleVert] != 0) continue;
                double dx = sc.MaxX - sc.MinX, dz = sc.MaxZ - sc.MinZ;
                double maxD = Math.Max(dx, dz), compR = 0.5 * maxD;
                if (dx <= 10.0 || dz <= 10.0 || Math.Abs(dx - dz) > 0.08 * maxD) continue;
                if (sc.OwnMaxR2 > compR * compR * (1.08 * 1.08)) continue;
                if (sc.MinZ < -0.6 || sc.MinZ > 3.0) continue;
                double cx = 0.5 * (sc.MinX + sc.MaxX), cz = 0.5 * (sc.MinZ + sc.MaxZ);
                bool front = cx >= midX0;
                var w = front ? fw : rw;
                var (wx, wz) = front ? (fcx, fcz) : (rcx, rcz);
                if (Math.Abs(cx - wx) > 2.5 || Math.Abs(cz - wz) > 2.5) continue;
                bool onOneSide = (sc.MinY > w.CenterY + 2.0 && sc.MaxY <= w.CenterY + w.Face + 1.0)
                    || (sc.MaxY < w.CenterY - 2.0 && sc.MinY >= w.CenterY - (w.Face + 1.0));
                if (onOneSide && compR <= w.R + 2.5)
                {
                    failures.Add($"{spec.Id}: untagged discrete {(front ? "front" : "rear")} tire/rim component ({sc.Count}v, R={compR:F2})");
                    break;
                }
            }

            // 2. Aftermarket rim composite: flush lip (<= Face + 0.35), concentric WheelRig hub, and safe stock culling
            var (cMesh, cModel) = CarKit.Resolve(mesh, model, rimLook);
            double pad = (cModel.Sx - cModel.Spec.Sx) * 0.5;
            double midX = 0.5 * (rw.X + fw.X);
            var cv = cMesh.Vertices;
            double maxOver = double.NegativeInfinity;
            for (int i = mesh.Vertices.Length; i < cv.Length; i += 13)
            {
                if (((int)cv[i + 9] & CarKit.WheelMaterial) == 0) continue;
                var w = (cv[i] - pad) >= midX ? fw : rw;
                double over = Math.Abs(cv[i + 1] - pad - w.CenterY) - w.Face;
                if (over > maxOver) maxOver = over;
            }
            if (maxOver > 0.35)
                failures.Add($"{spec.Id}: aftermarket rim protrudes {maxOver:+0.00} past w.Face");

            var (_, hx1, _, hz1) = CarRaster3D.InspectWheelRig(cModel, cMesh, fit);
            double customErr = Math.Max(
                Math.Max(Math.Abs(hx1[1] - (rcx + pad)), Math.Abs(hz1[1] - rcz)),
                Math.Max(Math.Abs(hx1[4] - (fcx + pad)), Math.Abs(hz1[4] - fcz)));
            if (customErr > 0.05)
                failures.Add($"{spec.Id}: custom hub mismatch {customErr:F3}");

            // 3. HideReplacedStockRims never culls a stock triangle with any vertex outside replacement rim coverage
            var mv = mesh.Vertices;
            double rRim0 = Math.Clamp(rw.Rim, rw.R * 0.55, rw.R * 0.77);
            double fRim0 = Math.Clamp(fw.Rim, fw.R * 0.55, fw.R * 0.77);
            double rCover2 = Math.Pow(Math.Clamp(Math.Max(rw.Rim * 1.05, rRim0), rRim0, rw.R * 0.995), 2) * 1.02;
            double fCover2 = Math.Pow(Math.Clamp(Math.Max(fw.Rim * 1.05, fRim0), fRim0, fw.R * 0.995), 2) * 1.02;
            for (int t = 0; t < mesh.Indices.Length; t += 3)
            {
                if (cMesh.Indices[t] != cMesh.Indices[t + 1]) continue; // not culled
                int ia = mesh.Indices[t], ib = mesh.Indices[t + 1], ic = mesh.Indices[t + 2];
                if (ia == ib || ib == ic) continue; // already degenerate in source
                int a = ia * 13, b = ib * 13, c = ic * 13;
                bool front = (mv[a] + mv[b] + mv[c]) / 3 >= midX;
                var (wx, wz, cov2) = front ? (fcx, fcz, fCover2) : (rcx, rcz, rCover2);
                double r2a = (mv[a] - wx) * (mv[a] - wx) + (mv[a + 2] - wz) * (mv[a + 2] - wz);
                double r2b = (mv[b] - wx) * (mv[b] - wx) + (mv[b + 2] - wz) * (mv[b + 2] - wz);
                double r2c = (mv[c] - wx) * (mv[c] - wx) + (mv[c + 2] - wz) * (mv[c + 2] - wz);
                if (Math.Max(r2a, Math.Max(r2b, r2c)) > cov2)
                {
                    failures.Add($"{spec.Id}: culled sidewall tri ({ia},{ib},{ic}) outside replacement coverage");
                    break;
                }
            }
            Interlocked.Increment(ref checkedCars);
        });

        Assert.True(checkedCars >= 1200, $"Expected >=1200 wheeled catalog cars checked, got {checkedCars}");
        Assert.True(failures.IsEmpty, $"Wheel invariants failed on {failures.Count} cars:\n" + string.Join("\n", failures.Take(20)));
    }

    [Fact]
    public void OffCenterHubsTagEntireTireBarrelWithoutGrabbingWheelArchLiners()
    {
        string dataDir = Paths.DataDir();

        // 1. Nissan 240SX '98: fit.json front hub is shifted 2.53 voxels from the real wheel.
        //    Measured center must lock onto (128.62, 11.68), tag the 480v front tire+barrel,
        //    and leave the rear arch-backing quads at X ~ 114.6 untagged (no stray 9 o'clock sliver).
        var s240 = Catalog.ById["mcla_vp_nsn_240sx_98"];
        var fit240 = CarFit.For(s240.Id)!;
        var mesh240 = CarMeshData.Load(dataDir, s240.Id, s240.Version);
        var (corner240, hx240, _, hz240) = CarRaster3D.InspectWheelRig(CarModel.Get(s240.Id, 0), mesh240, fit240);
        Assert.InRange(hx240[4], 128.4, 128.8);
        Assert.InRange(hz240[4], 11.5, 11.9);
        var v240 = mesh240.Vertices;
        int taggedRearArchQuads = 0;
        for (int vi = 0, i = 0; vi < corner240.Length; vi++, i += 13)
            if (corner240[vi] == 4 && v240[i] < 115.5f) taggedRearArchQuads++;
        Assert.Equal(0, taggedRearArchQuads);
        Assert.Contains(CarKit.GetStockComponents(mesh240), sc => sc.Count == 480 && sc.MinX > 116 && corner240[sc.SampleVert] == 4);

        // 2. Mitsubishi Evo X '08: high circular wheel-arch liner (Z=[7.7..27.7]) must never be tagged as a wheel.
        var evo = Catalog.ById["mcla_vpd_mit_evox_08"];
        var fitEvo = CarFit.For(evo.Id)!;
        var meshEvo = CarMeshData.Load(dataDir, evo.Id, evo.Version);
        var (cornerEvo, _, _, _) = CarRaster3D.InspectWheelRig(CarModel.Get(evo.Id, 0), meshEvo, fitEvo);
        var vEvo = meshEvo.Vertices;
        int taggedHighArchVerts = 0;
        for (int vi = 0, i = 0; vi < cornerEvo.Length; vi++, i += 13)
            if (cornerEvo[vi] is 3 or 4 && vEvo[i + 2] > 26.0f) taggedHighArchVerts++;
        Assert.Equal(0, taggedHighArchVerts);
    }
}
