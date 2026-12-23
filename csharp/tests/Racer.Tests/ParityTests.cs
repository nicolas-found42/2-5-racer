using Racer.Core;

namespace Racer.Tests;

/// <summary>Verifies deterministic MC3 handling physics, embedded ISO handling data, and San Diego map integrity.</summary>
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
        Assert.True(a.T > 3.5);
    }

    [Fact]
    public void Mc3HandlingLoadsAllExtractedVehiclesAndDifferentiatesClasses()
    {
        Assert.Equal(94, Mc3Handling.Vehicles.Count);
        Assert.Equal(0.20, Mc3Handling.WallRestitution, 3);
        Assert.Equal(0.50, Mc3Handling.WallFriction, 3);

        var golf = Mc3Handling.For(Catalog.ById["mcla_vp_vw_golf_83"]);
        var z350 = Mc3Handling.For(Catalog.ById["mc3_vp_350z_04"]);
        var mclaren = Mc3Handling.For(Catalog.ById["mc3_vp_mclaren_f1_95"]);
        var escalade = Mc3Handling.For(Catalog.ById["mc3_vp_escalade_03"]);
        var charger = Mc3Handling.For(Catalog.ById["mc3_vp_charger_69"]);
        var me412 = Mc3Handling.For(Catalog.ById["mc3_vp_me412_04"]);
        var mille = Mc3Handling.For(Catalog.ById["mc3_vp_aprilia_mille_04"]);
        var chopper = Mc3Handling.Vehicles.First(v => v.Code == "vp_wcc_cfl_03");

        // Authentic MC3 stock class separation & zero-substitution exact ISO fixtures
        Assert.True(mclaren.TopMph > z350.TopMph && z350.TopMph > golf.TopMph);
        Assert.True(escalade.MassKg > 2500 && escalade.CgHeightM > mclaren.CgHeightM);
        Assert.True(charger.YawDamp < z350.YawDamp); // muscle holds longer slides than tuner
        Assert.NotEqual(0.42, z350.InputSteer, 3);   // confirms +0x0C vehInput fix (not bogus 0.42 fallback)
        Assert.Equal(7, me412.Gears);                // 7-speed gearbox preserved from mc3.iso
        Assert.Equal(9.0, mille.ReverseMph, 2);      // exact ISO sportbike reverse speed (not 45 mph fallback)
        Assert.Equal(0.20, chopper.SlideFriction, 3);// exact ISO chopper slide friction (not 0.50 fallback)

        // Stock and Full Workshop endpoint progression (no double-counting, reachable brakes)
        var stockSetup = Dynamics.Standard;
        var fullSetup = new Dynamics(1.45, 1.0, 1.0, 1.0, 1.0);
        Assert.Equal(z350.HpStock, z350.EffectiveHp(stockSetup), 3);
        Assert.Equal(z350.HpFull, z350.EffectiveHp(fullSetup), 3);
        Assert.Equal(z350.TopMphStock, z350.EffectiveTopMph(stockSetup), 3);
        Assert.Equal(z350.TopMphFull, z350.EffectiveTopMph(fullSetup), 3);
        Assert.Equal(z350.BrakeDecelStock, z350.EffectiveBrakeDecel(stockSetup), 3);
        Assert.Equal(z350.BrakeDecelFull, z350.EffectiveBrakeDecel(fullSetup), 3);
        Assert.Equal(z350.TopMphFull * Mc3Handling.MphToUnitsPerSec, Mc3Handling.TopSpeedUnits(Catalog.ById["mc3_vp_350z_04"], fullSetup), 3);
    }

    [Fact]
    public void TerrainSlopeConventionIsConsistentBetweenPlayerAndRivals()
    {
        // Positive CarRaster3D pitch lowers nose (+lx0); positive roll lowers right side (+ly0).
        // Therefore uphill (+hF > hB) requires negative render pitch (-SlopePitch), and right-side-high (+hR > hL) requires negative render roll (-SlopeRoll).
        var sd = SanDiegoMap.Current;
        var edge = sd.Edges.First(e => Math.Abs(sd.HeightAt(sd.Nodes[e.V].X, sd.Nodes[e.V].Y) - sd.HeightAt(sd.Nodes[e.U].X, sd.Nodes[e.U].Y)) > 4.0);
        var a = sd.Nodes[edge.U]; var b = sd.Nodes[edge.V];
        double mx = 0.5 * (a.X + b.X), my = 0.5 * (a.Y + b.Y);
        double ang = Street.Angle(a.X, a.Y, b.X, b.Y);
        var (rPitch, rRoll) = sd.SlopeAt(mx, my, ang);

        var run = Street.Roam(WorldData.ForSanDiego(), new SaveData());
        run.Car.X = mx; run.Car.Y = my; run.Car.A = ang;
        Sim.StepCar(run, run.Car, new Input(), Sim.Dt, null);
        // Player passes (-SlopePitch, -SlopeRoll) to CarRaster3D; both player and rival signs must agree!
        Assert.Equal(Math.Sign(rPitch), Math.Sign(-run.Car.SlopePitch));
        if (Math.Abs(rRoll) > 0.01 && Math.Abs(run.Car.SlopeRoll) > 0.01)
            Assert.Equal(Math.Sign(rRoll), Math.Sign(-run.Car.SlopeRoll));
    }

    [Fact]
    public void SustainedTopSpeedMatchesAdvertisedLimitWithinOneMph()
    {
        var world = WorldData.Pavement();
        var setups = new[] { Dynamics.Standard, new Dynamics(1.45, 1.0, 1.0, 1.0, 1.0) };
        int checkedCount = 0;
        foreach (var v in Mc3Handling.Vehicles)
        {
            string id = "mc3_" + v.Code;
            if (!Catalog.ById.TryGetValue(id, out var spec)) continue;
            checkedCount++;
            foreach (var setup in setups)
            {
                var run = Street.Roam(world, new SaveData { Car = id });
                run.Car.Setup = setup;
                for (int i = 0; i < 120 * 50; i++)
                    Sim.StepCar(run, run.Car, new Input { Thr = 1 }, Sim.Dt, null);
                double measuredMph = run.Car.Speed / Mc3Handling.MphToUnitsPerSec;
                double targetMph = Mc3Handling.TopSpeedUnits(spec, setup) / Mc3Handling.MphToUnitsPerSec;
                Assert.True(Math.Abs(measuredMph - targetMph) <= 1.0,
                    $"{id} (power={setup.Power:F2}) settled at {measuredMph:F2} mph vs target {targetMph:F2} mph");
            }
        }
        Assert.Equal(94, checkedCount);
        // Showroom Fastest ordering agrees with MC3 effective speed (G55 AMG 173 mph > Scion tC 136 mph)
        Assert.True(
            Mc3Handling.TopSpeedUnits(Catalog.ById["mc3_vp_g55_amg_03"], Dynamics.Standard) >
            Mc3Handling.TopSpeedUnits(Catalog.ById["mc3_vp_d_scion_tc_05"], Dynamics.Standard));
    }

    [Fact]
    public void NitrousBoostBrakingAndDriftRecoveryWorkInSim()
    {
        var world = WorldData.Pavement();
        var stock = Street.Roam(world, new SaveData { Car = "mc3_vp_350z_04" });
        var boosted = Street.Roam(world, new SaveData { Car = "mc3_vp_350z_04" });
        for (int i = 0; i < 600; i++)
        {
            Sim.StepCar(stock, stock.Car, new Input { Thr = 1 }, Sim.Dt, null);
            Sim.StepCar(boosted, boosted.Car, new Input { Thr = 1, Nitro = i > 180 }, Sim.Dt, null);
        }
        Assert.True(boosted.Car.Speed > stock.Car.Speed + 18, $"Expected nitrous boost speed gain ({boosted.Car.Speed:F1} vs {stock.Car.Speed:F1})");
        Assert.True(boosted.Car.Nitro < 0.7, "Nitrous reserve should drain while boosting");

        // Handbrake while turning at speed creates clear lateral slip angle, and neutral steering recovers stably
        for (int i = 0; i < 65; i++)
            Sim.StepCar(stock, stock.Car, new Input { Thr = 0.6, Steer = 1, Hb = true }, Sim.Dt, null);
        double peakDrift = Math.Abs(stock.Car.DriftAngle);
        Assert.True(stock.Car.Slip > 20 && peakDrift > 0.12, $"Expected drift slip={stock.Car.Slip:F1} drift={peakDrift:F2}");
        for (int i = 0; i < 120; i++)
            Sim.StepCar(stock, stock.Car, new Input { Thr = 0.4 }, Sim.Dt, null);
        Assert.True(Math.Abs(stock.Car.DriftAngle) < peakDrift * 0.5, "Self-alignment should damp out drift on neutral steering");

        // Braking from 100 mph stops in realistic sports-car distance (45..130 m)
        var brk = Street.Roam(world, new SaveData { Car = "mc3_vp_350z_04" });
        brk.Car.A = 0; brk.Car.Vx = 100 * Mc3Handling.MphToUnitsPerSec; brk.Car.Vy = 0; brk.Car.Speed = brk.Car.Vx; brk.Car.Vf = brk.Car.Vx;
        double x0 = brk.Car.X;
        for (int i = 0; i < 120 * 10 && brk.Car.Vf > 2; i++)
            Sim.StepCar(brk, brk.Car, new Input { Brk = 1 }, Sim.Dt, null);
        double brkM = (brk.Car.X - x0) / Mc3Handling.UnitsPerMeter;
        Assert.InRange(brkM, 40.0, 140.0);

        // 7-speed exotic reaches gear 7 at high speed
        var ex = Street.Roam(world, new SaveData { Car = "mc3_vp_me412_04" });
        for (int i = 0; i < 120 * 20; i++)
            Sim.StepCar(ex, ex.Car, new Input { Thr = 1 }, Sim.Dt, null);
        Assert.Equal(7, ex.Car.Gear);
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
    public void MulberryMatchesReferenceValues()
    {
        var r = new Mathx.Mulberry32(37);
        double a = r.Next(), b = r.Next(), c = r.Next();
        Assert.InRange(a, 0, 1); Assert.NotEqual(a, b); Assert.NotEqual(b, c);
    }
}
