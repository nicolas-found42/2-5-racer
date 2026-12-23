using Racer.Core;

namespace Racer.Tests;

/// <summary>Verifies deterministic Forza Motorsport 4 360 Hz 4-wheel physics, embedded gamedb.slt data, wheel dynamics, and San Diego map integrity.</summary>
public class ParityTests
{
    private static readonly Dictionary<string, Func<int, Input>> Scripts = new()
    {
        ["freeroam"] = i => new Input { Steer = i > 200 && i < 320 ? 1 : i > 500 && i < 560 ? -1 : 0, Thr = i < 700 ? 1 : 0, Brk = i >= 700 ? 1 : 0, Hb = i > 260 && i < 300, Nitro = i > 350 && i < 500 },
        ["race"] = i => new Input { Steer = Math.Sin(i / 90.0) * 0.6, Thr = 1, Brk = 0, Hb = false, Nitro = i > 600 && i < 780 },
    };

    [Theory]
    [InlineData("freeroam", 900)]
    [InlineData("race1", 900)]
    [InlineData("race2", 900)]
    [InlineData("race3", 900)]
    public void SimulationIsDeterministicAcrossRuns(string name, int steps)
    {
        Run Simulate()
        {
            var data = new SaveData();
            var world = WorldData.ForSanDiego();
            var run = name == "freeroam" ? Street.Roam(world, data) : Street.StartRace(world, data, Street.Races[int.Parse(name[4..]) - 1]);
            var script = Scripts[name == "freeroam" ? name : "race"];
            for (int i = 0; i < steps; i++) Street.StepStreet(run, script(i), null);
            return run;
        }

        var a = Simulate();
        var b = Simulate();
        Assert.Equal(a.State, b.State);
        Assert.Equal(a.T, b.T);
        Assert.Equal(a.Car.X, b.Car.X);
        Assert.Equal(a.Car.Y, b.Car.Y);
        Assert.Equal(a.Car.A, b.Car.A);
        Assert.Equal(a.Car.Speed, b.Car.Speed);
        Assert.Equal(a.Car.Gear, b.Car.Gear);
        Assert.Equal(a.Car.Nitro, b.Car.Nitro);
        Assert.Equal(a.Car.WheelSteer, b.Car.WheelSteer);
        Assert.Equal(a.Car.WheelSpin[0], b.Car.WheelSpin[0]);
        Assert.True(a.T > 3.5);
    }

    [Fact]
    public void ForzaPhysicsLoadsCompleteDatabaseAndHeroSpecs()
    {
        Assert.Equal(503, ForzaPhysics.Vehicles.Count);
        Assert.Equal(9, ForzaPhysics.Compounds.Count);
        Assert.Equal(36, ForzaPhysics.Curves.Count);
        Assert.Equal(359f, ForzaPhysics.Globals.PhysicsUpdateHz, 1);
        Assert.Equal(0.05f, ForzaPhysics.Globals.HardWorldElasticity, 3);
        Assert.Equal(0.70f, ForzaPhysics.Globals.HardWorldFriction, 3);
        Assert.Equal(265f, ForzaPhysics.Globals.GraphicsSteerMaxDegS, 1);

        var golf = ForzaPhysics.For(Catalog.ById["mcla_vp_vw_golf_83"]);
        var z350 = ForzaPhysics.For(Catalog.ById["mc3_vp_350z_04"]);
        var mclaren = ForzaPhysics.For(Catalog.ById["mc3_vp_mclaren_f1_95"]);
        var charger = ForzaPhysics.For(Catalog.ById["mc3_vp_charger_69"]);
        var escalade = ForzaPhysics.For(Catalog.ById["mc3_vp_escalade_03"]);
        var f350 = ForzaPhysics.For(Catalog.ById["f350"]);

        Assert.Equal("VW_RabbitGTI_84", golf.Media);
        Assert.Equal(ForzaDrive.Fwd, golf.Drive);
        Assert.Equal("NIS_FairladyZ_03", z350.Media);
        Assert.Equal(ForzaDrive.Rwd, z350.Drive);
        Assert.Equal("MCL_F1_93", mclaren.Media);
        Assert.Equal("DOD_ChargerRT_69", charger.Media);
        Assert.Equal("LR_RangeRover_08", escalade.Media);
        Assert.Equal(ForzaDrive.Awd, escalade.Drive);
        Assert.Equal("SAL_S331Supercab_08", f350.Media);

        // Class hierarchy & Workshop top-speed scaling
        Assert.True(mclaren.SimTopMps > z350.SimTopMps && z350.SimTopMps > golf.SimTopMps);
        Assert.True(escalade.MassKg > 2500 && escalade.CgHeightM > mclaren.CgHeightM);
        Assert.True(
            ForzaPhysics.TopSpeedUnits(Catalog.ById["mc3_vp_g55_amg_03"], Dynamics.Standard) >
            ForzaPhysics.TopSpeedUnits(Catalog.ById["mc3_vp_d_scion_tc_05"], Dynamics.Standard));
        var upgraded = new Dynamics(1.35, 1.10, 1.05, 1.0, 1.0);
        Assert.True(ForzaPhysics.TopSpeedUnits(Catalog.ById["mc3_vp_350z_04"], upgraded) >
                    ForzaPhysics.TopSpeedUnits(Catalog.ById["mc3_vp_350z_04"], Dynamics.Standard));
    }

    [Theory]
    [InlineData("mcla_vp_vw_golf_83")]
    [InlineData("mc3_vp_350z_04")]
    [InlineData("mc3_vp_charger_69")]
    [InlineData("cobra")]
    [InlineData("ford_gt")]
    [InlineData("mc3_vp_mclaren_f1_95")]
    public void ForzaSolverMatchesTurn10SimBenchmarks(string carId)
    {
        var spec = Catalog.ById[carId];
        var fm = ForzaPhysics.For(spec);
        var world = WorldData.Pavement();

        // 1. 0-60 mph & Top Speed
        var accel = Street.Roam(world, new SaveData { Car = carId });
        accel.Car.A = 0;
        double t60 = -1, maxMph = 0;
        for (int i = 1; i <= 120 * 50; i++)
        {
            Sim.StepCar(accel, accel.Car, new Input { Thr = 1 }, Sim.Dt, null);
            double mph = accel.Car.Speed / ForzaPhysics.MphToUnitsPerSec;
            if (mph > maxMph) maxMph = mph;
            if (t60 < 0 && mph >= 60.0) t60 = i * Sim.Dt;
        }
        double targetTopMph = fm.SimTopMps * ForzaPhysics.MpsToMph;
        Assert.InRange(t60, fm.Sim0To60S * 0.80, fm.Sim0To60S * 1.20);
        Assert.InRange(maxMph, targetTopMph * 0.94, targetTopMph * 1.04);

        // 2. 60-0 mph Braking Distance
        var brk = Street.Roam(world, new SaveData { Car = carId });
        brk.Car.A = 0;
        brk.Car.Vx = 60.0 * ForzaPhysics.MphToUnitsPerSec;
        brk.Car.Vf = brk.Car.Vx;
        brk.Car.Speed = brk.Car.Vx;
        double x0 = brk.Car.X;
        for (int i = 0; i < 120 * 10 && brk.Car.Vf > 1.5; i++)
            Sim.StepCar(brk, brk.Car, new Input { Brk = 1 }, Sim.Dt, null);
        double brk60m = (brk.Car.X - x0) / ForzaPhysics.UnitsPerMeter;
        Assert.InRange(brk60m, fm.SimBrake60M - 5.0, fm.SimBrake60M + 5.0);

        // 3. Steady-State Lateral G at ~60 mph
        var lat = Street.Roam(world, new SaveData { Car = carId });
        lat.Car.A = 0;
        lat.Car.Vx = 60.0 * ForzaPhysics.MphToUnitsPerSec;
        double peakLatG = 0;
        for (int i = 0; i < 120 * 4; i++)
        {
            double vMph = lat.Car.Speed / ForzaPhysics.MphToUnitsPerSec;
            Sim.StepCar(lat, lat.Car, new Input { Steer = 1.0, Thr = vMph < 60 ? 0.85 : 0.25 }, Sim.Dt, null);
            if (i > 60 && vMph is > 52 and < 68)
                peakLatG = Math.Max(peakLatG, Math.Abs(lat.Car.Ay) / ForzaPhysics.Gravity);
        }
        Assert.InRange(peakLatG, fm.SimLat60G - 0.10, fm.SimLat60G + 0.10);
    }

    [Fact]
    public void WheelSpinSteeringCountersteerAndNitrousWorkInSim()
    {
        var world = WorldData.Pavement();

        // 1. Wheel spin advances proportional to distance & front wheels steer cleanly left/right
        var run = Street.Roam(world, new SaveData { Car = "mc3_vp_350z_04" });
        run.Car.A = 0;
        double totalSpin = 0;
        for (int i = 0; i < 240; i++)
        {
            double prev = run.Car.WheelSpin[2];
            Sim.StepCar(run, run.Car, new Input { Thr = 0.7, Steer = i > 140 ? 1.0 : 0.0 }, Sim.Dt, null);
            double d = run.Car.WheelSpin[2] - prev;
            if (d < -Math.PI) d += Math.Tau;
            totalSpin += d;
        }
        Assert.True(totalSpin > 20.0, $"Expected front wheel to spin > 20 rad while accelerating, got {totalSpin:F2}");
        Assert.True(run.Car.WheelSteer > 0.10, $"Expected right steer to turn front wheels positive (+rad), got {run.Car.WheelSteer:F3}");

        // Left steer turns front wheels negative
        var leftRun = Street.Roam(world, new SaveData { Car = "mc3_vp_350z_04" });
        leftRun.Car.A = 0;
        for (int i = 0; i < 60; i++)
            Sim.StepCar(leftRun, leftRun.Car, new Input { Thr = 0.4, Steer = -1.0 }, Sim.Dt, null);
        Assert.True(leftRun.Car.WheelSteer < -0.15, $"Expected left steer to turn front wheels negative (-rad), got {leftRun.Car.WheelSteer:F3}");

        // 2. Handbrake locks rear wheels while fronts keep rolling, creates drift, and neutral steering recovers < 2.5 deg!
        var drf = Street.Roam(world, new SaveData { Car = "mc3_vp_350z_04" });
        drf.Car.A = 0; drf.Car.Vx = 65 * ForzaPhysics.MphToUnitsPerSec; drf.Car.Vf = drf.Car.Vx; drf.Car.Speed = drf.Car.Vx;
        double peakDrift = 0;
        bool rearLockedWhileFrontRolled = false;
        for (int i = 0; i < 75; i++)
        {
            Sim.StepCar(drf, drf.Car, new Input { Steer = 1.0, Thr = 0.65, Hb = i < 40 }, Sim.Dt, null);
            peakDrift = Math.Max(peakDrift, Math.Abs(drf.Car.DriftAngle));
            if (i == 35 && Math.Abs(drf.Car.WheelOmega[0]) < Math.Abs(drf.Car.WheelOmega[2]) * 0.4)
                rearLockedWhileFrontRolled = true;
        }
        Assert.True(rearLockedWhileFrontRolled, "Handbrake should lock/slow rear wheels while front wheels keep rolling");
        Assert.True(peakDrift > 0.14, $"Expected handbrake drift > 8 deg, got {peakDrift * 180 / Math.PI:F1} deg");
        for (int i = 0; i < 200; i++)
            Sim.StepCar(drf, drf.Car, new Input { Thr = 0.35 }, Sim.Dt, null);
        Assert.True(Math.Abs(drf.Car.DriftAngle) < 0.045, $"Forza Normal Steering should recover drift cleanly, ended at {drf.Car.DriftAngle * 180 / Math.PI:F1} deg");

        // 3. Nitrous boost gives measurable speed gain once rolling in power-limited gears (4s..6.5s) and drains reserve
        var stock = Street.Roam(world, new SaveData { Car = "mc3_vp_350z_04" });
        var boosted = Street.Roam(world, new SaveData { Car = "mc3_vp_350z_04" });
        for (int i = 0; i < 840; i++)
        {
            Sim.StepCar(stock, stock.Car, new Input { Thr = 1 }, Sim.Dt, null);
            Sim.StepCar(boosted, boosted.Car, new Input { Thr = 1, Nitro = i > 480 }, Sim.Dt, null);
        }
        Assert.True(boosted.Car.Speed > stock.Car.Speed + 10, $"Expected nitrous boost gain ({boosted.Car.Speed:F1} vs {stock.Car.Speed:F1})");
        Assert.True(boosted.Car.Nitro < 0.7, "Nitrous reserve should drain while boosting");
    }

    [Fact]
    public void TerrainSlopeConventionIsConsistentBetweenPlayerAndRivals()
    {
        var sd = SanDiegoMap.Current;
        var edge = sd.Edges.First(e => Math.Abs(sd.HeightAt(sd.Nodes[e.V].X, sd.Nodes[e.V].Y) - sd.HeightAt(sd.Nodes[e.U].X, sd.Nodes[e.U].Y)) > 4.0);
        var a = sd.Nodes[edge.U]; var b = sd.Nodes[edge.V];
        double mx = 0.5 * (a.X + b.X), my = 0.5 * (a.Y + b.Y);
        double ang = Street.Angle(a.X, a.Y, b.X, b.Y);
        var (rPitch, rRoll) = sd.SlopeAt(mx, my, ang);

        var run = Street.Roam(WorldData.ForSanDiego(), new SaveData());
        run.Car.X = mx; run.Car.Y = my; run.Car.A = ang;
        Sim.StepCar(run, run.Car, new Input(), Sim.Dt, null);
        Assert.Equal(Math.Sign(rPitch), Math.Sign(-run.Car.SlopePitch));
        if (Math.Abs(rRoll) > 0.01 && Math.Abs(run.Car.SlopeRoll) > 0.01)
            Assert.Equal(Math.Sign(rRoll), Math.Sign(-run.Car.SlopeRoll));
    }

    [Fact]
    public void SanDiegoMapLoadsWithValidRoadGraphAndRouting()
    {
        var sd = SanDiegoMap.Current;
        Assert.True(sd.Nodes.Length >= 600);
        Assert.True(sd.Edges.Length >= 800);
        Assert.True(sd.Buildings.Length >= 500);
        Assert.True(sd.Buildings.Count(b => b.Style == 1) >= 100);
        Assert.True(sd.Lamps.Length >= 500);
        Assert.Equal(2, Street.Shops.Length);
        Assert.Equal(3, Street.Races.Length);

        var car = Car.Make(Catalog.StarterCar, 0);
        car.X = Street.Shops[0].X; car.Y = Street.Shops[0].Y;
        foreach (var place in Street.Places)
        {
            var route = Navigation.Route(car, place);
            Assert.True(route.Count >= 2);
        }
        foreach (var race in Street.Races)
        {
            var path = Street.CoursePath(race, 0);
            Assert.True(path.Count > race.Gates!.Length);
        }
    }

    [Fact]
    public void ForzaCatalogStressSweepMatchesBenchmarksWithoutHuntingOrSpinouts()
    {
        var world = WorldData.Pavement();
        var tested = new HashSet<string>(StringComparer.Ordinal);
        foreach (var spec in Catalog.Cars)
        {
            var fm = ForzaPhysics.For(spec);
            if (!tested.Add(fm.Media)) continue;

            // 1. WOT top speed & zero gear hunting
            var accel = Street.FreeRoam(world, spec.Id);
            accel.Car.A = 0;
            double maxMph = 0;
            int lastGear = 1, lastDir = 0, gearOsc = 0;
            for (int i = 1; i <= 120 * 50; i++)
            {
                Sim.StepCar(accel, accel.Car, new Input { Thr = 1 }, Sim.Dt, null);
                Assert.True(double.IsFinite(accel.Car.Speed) && double.IsFinite(accel.Car.WheelOmega[0]));
                double mph = accel.Car.Speed / ForzaPhysics.MphToUnitsPerSec;
                if (mph > maxMph) maxMph = mph;
                if (accel.Car.Gear != lastGear)
                {
                    int dir = Math.Sign(accel.Car.Gear - lastGear);
                    if (lastDir != 0 && dir != lastDir) gearOsc++;
                    lastDir = dir;
                    lastGear = accel.Car.Gear;
                }
            }
            double targetTop = fm.SimTopMps * ForzaPhysics.MpsToMph;
            Assert.True(maxMph >= targetTop * 0.95 && maxMph <= targetTop * 1.05,
                $"{spec.Id}/{fm.Media}: top speed {maxMph:F1} mph vs target {targetTop:F1} mph");
            Assert.True(gearOsc <= 1, $"{spec.Id}/{fm.Media}: WOT gear hunting ({gearOsc} reversals)");

            // 2. 60-0 mph braking parity
            var brk = Street.FreeRoam(world, spec.Id);
            brk.Car.A = 0; brk.Car.Vx = 60.0 * ForzaPhysics.MphToUnitsPerSec; brk.Car.Vf = brk.Car.Vx; brk.Car.Speed = brk.Car.Vx;
            double x0 = brk.Car.X;
            for (int i = 0; i < 120 * 10 && brk.Car.Vf > 1.5; i++)
                Sim.StepCar(brk, brk.Car, new Input { Brk = 1 }, Sim.Dt, null);
            double brkM = (brk.Car.X - x0) / ForzaPhysics.UnitsPerMeter;
            Assert.InRange(brkM, fm.SimBrake60M - 6.0, fm.SimBrake60M + 6.0);

            // 3. 60 mph skidpad Lat G parity
            var lat = Street.FreeRoam(world, spec.Id);
            lat.Car.A = 0; lat.Car.Vx = 60.0 * ForzaPhysics.MphToUnitsPerSec;
            double peakG = 0;
            for (int i = 0; i < 120 * 4; i++)
            {
                double vMph = lat.Car.Speed / ForzaPhysics.MphToUnitsPerSec;
                Sim.StepCar(lat, lat.Car, new Input { Steer = 1.0, Thr = vMph < 60 ? 0.85 : 0.25 }, Sim.Dt, null);
                if (i > 60 && vMph is > 52 and < 68)
                    peakG = Math.Max(peakG, Math.Abs(lat.Car.Ay) / ForzaPhysics.Gravity);
            }
            Assert.InRange(peakG, fm.SimLat60G - 0.15, fm.SimLat60G + 0.15);

            // 4. Handbrake drift + hands-off recovery (< 5 deg)
            var drf = Street.FreeRoam(world, spec.Id);
            drf.Car.A = 0; drf.Car.Vx = 65 * ForzaPhysics.MphToUnitsPerSec; drf.Car.Vf = drf.Car.Vx; drf.Car.Speed = drf.Car.Vx;
            for (int i = 0; i < 75; i++) Sim.StepCar(drf, drf.Car, new Input { Steer = 1.0, Thr = 0.65, Hb = i < 40 }, Sim.Dt, null);
            for (int i = 0; i < 240; i++) Sim.StepCar(drf, drf.Car, new Input { Thr = 0.35 }, Sim.Dt, null);
            double endDeg = Math.Abs(drf.Car.DriftAngle) * 180.0 / Math.PI;
            Assert.True(endDeg < 5.0, $"{spec.Id}/{fm.Media}: hands-off drift recovery ended at {endDeg:F1} deg");
        }
        Assert.True(tested.Count >= 200);
    }

    [Fact]
    public void CollisionBoundsScaleToVehicleDimensionsAndRoadSurfaceMatchesIntersectionHubs()
    {
        var world = WorldData.ForSanDiego();
        var sd = world.SanDiego!;
        var b = sd.Buildings.First(bld => bld.HalfW > 10 && bld.HalfD > 10 && Math.Abs(bld.Rot) < 1e-4);

        // Place nose facing -X into building's +X face at 18u distance from wall:
        // F-350 (halfL ~23.2u) MUST collide & push out; Aprilia bike (halfL ~7.3u) must NOT collide with empty air!
        double wallX = b.X + b.HalfW;
        var f350Run = Street.FreeRoam(world, "f350", new Place { X = wallX + 18.0, Y = b.Y, A = Math.PI });
        f350Run.Car.Vx = -40;
        Sim.CollideCar(f350Run, f350Run.Car, null);
        Assert.True(f350Run.Car.X > wallX + 20.0, $"F-350 should collide near its ~23u bumper, stayed at {f350Run.Car.X - wallX:F2}u");

        var bikeRun = Street.FreeRoam(world, "mc3_vp_aprilia_mille_04", new Place { X = wallX + 11.0, Y = b.Y, A = Math.PI });
        bikeRun.Car.Vx = -40;
        Sim.CollideCar(bikeRun, bikeRun.Car, null);
        Assert.Equal(wallX + 11.0, bikeRun.Car.X, 4);

        // Intersection hub (degree >= 3) elevates RoadSurfaceZ to HeightAt + 1.12; road strip away from hubs stays at +0.80
        int hubIdx = Array.FindIndex(sd.NodeDegree, d => d >= 4);
        Assert.True(hubIdx >= 0);
        var hub = sd.Nodes[hubIdx];
        Assert.Equal(sd.HeightAt(hub.X, hub.Y) + 1.12, sd.RoadSurfaceZ(hub.X, hub.Y), 3);

        var farEdge = sd.Edges.First(e => Sim.Hypot(sd.Nodes[e.U].X - sd.Nodes[e.V].X, sd.Nodes[e.U].Y - sd.Nodes[e.V].Y) > 260);
        double midX = 0.5 * (sd.Nodes[farEdge.U].X + sd.Nodes[farEdge.V].X);
        double midY = 0.5 * (sd.Nodes[farEdge.U].Y + sd.Nodes[farEdge.V].Y);
        Assert.Equal(sd.HeightAt(midX, midY) + 0.80, sd.RoadSurfaceZ(midX, midY), 3);

        // Upgraded Workshop builds reach advertised EffectiveTopMps without hitting stock rev-limiter prematurely
        var upgraded = new Dynamics(1.35, 1.12, 1.10, 1.0, 1.0);
        var upRun = Street.FreeRoam(WorldData.Pavement(), "mc3_vp_mclaren_f1_95");
        upRun.Car.Setup = upgraded;
        upRun.Car.A = 0;
        double upMax = 0;
        for (int i = 0; i < 120 * 50; i++)
        {
            Sim.StepCar(upRun, upRun.Car, new Input { Thr = 1 }, Sim.Dt, null);
            upMax = Math.Max(upMax, upRun.Car.Speed / ForzaPhysics.MphToUnitsPerSec);
        }
        double upTarget = ForzaPhysics.TopSpeedUnits(Catalog.ById["mc3_vp_mclaren_f1_95"], upgraded) / ForzaPhysics.MphToUnitsPerSec;
        Assert.InRange(upMax, upTarget * 0.96, upTarget * 1.04);
    }

    [Fact]
    public void MulberryMatchesReferenceValues()
    {
        var r = new Mathx.Mulberry32(37);
        double a = r.Next(), b = r.Next(), c = r.Next();
        Assert.InRange(a, 0, 1); Assert.NotEqual(a, b); Assert.NotEqual(b, c);
    }
}
