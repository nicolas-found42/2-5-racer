using Racer.Core;
using Xunit;

namespace Racer.Tests;

/// <summary>The steering assist may help, but on Light and Off the driver decides which way the front wheels point.</summary>
public class SteerAssistTests
{
    private static readonly WorldData Ground = WorldData.Pavement();
    private static readonly string[] CarIds = ["mc3_vp_corvette_68", "ford_gt", "gt_simulation_a_ian", "mcla_vp_vw_golf_83"];

    public static TheoryData<string, SteerAssist> LedByTheDriver
    {
        get
        {
            var data = new TheoryData<string, SteerAssist>();
            foreach (string id in CarIds) { data.Add(id, SteerAssist.Light); data.Add(id, SteerAssist.Off); }
            return data;
        }
    }

    /// <summary>Drives on open flat ground from a rolling start and calls <paramref name="each"/> after every step.</summary>
    private static void Roll(string id, SteerAssist assist, double mph, double seconds, Func<double, Input> hands, Action<double, Car> each)
    {
        var car = Car.Make(id, 0);
        double v = mph * ForzaPhysics.MphToUnitsPerSec;
        car.ResetPhysicsState();
        car.Vx = v; car.Vf = v; car.Speed = v;
        car.Gear = ForzaPhysics.For(car.Spec).AutoWotGearIndex(v / ForzaPhysics.UnitsPerMeter, Dynamics.Standard) + 1;
        var run = new Run { World = Ground, Car = car, FreeRoam = true };
        for (int i = 0; i < seconds / Sim.Dt; i++)
        {
            var input = hands(i * Sim.Dt);
            input.Assist = assist;
            Sim.StepCar(run, car, input, Sim.Dt, null);
            each(i * Sim.Dt, car);
        }
    }

    private static double WorstSlide(string id, SteerAssist assist)
    {
        double worst = 0;
        Roll(id, assist, 35, 3, _ => new Input { Steer = 1, Thr = 1 },
            (_, car) => worst = Math.Max(worst, Math.Abs(Math.Atan2(car.Vl, car.Vf))));
        return worst * 180 / Math.PI;
    }

    /// <summary>Full power in a bend, a handbrake slide and a slalom, on a key and on part of a stick.</summary>
    [Theory, MemberData(nameof(LedByTheDriver))]
    public void WheelsNeverPointAgainstTheDriver(string id, SteerAssist assist)
    {
        foreach (double amount in new[] { 1, 0.4 })
        {
            void Check(string what, double mph, Func<double, Input> hands)
            {
                double side = 0, since = 0;
                Roll(id, assist, mph, 4, hands, (t, car) =>
                {
                    double now = Math.Sign(hands(t).Steer);
                    if (now != side) (side, since) = (now, t);
                    // The rack needs a moment to cross over after a change of direction.
                    if (side != 0 && t - since > 0.25)
                        Assert.True(car.SteerAngle * side >= -1e-6, $"{what} at {t:0.00} s, stick {amount}: steered {side}, wheels at {car.SteerAngle * 180 / Math.PI:0.0} degrees");
                });
            }
            Check("power", 35, _ => new Input { Steer = amount, Thr = 1 });
            Check("handbrake", 45, t => new Input { Steer = amount, Hb = t < 0.9, Thr = t < 0.9 ? 0 : 1 });
            Check("slalom", 50, t => new Input { Steer = (int)(t / 0.6) % 2 == 0 ? amount : -amount, Thr = 0.5 });
        }
    }

    [Fact]
    public void LightCatchesAPowerSlideThatOffLeavesToTheDriver()
    {
        foreach (string id in CarIds) Assert.InRange(WorstSlide(id, SteerAssist.Light), 0, 25);
        Assert.True(WorstSlide("mc3_vp_corvette_68", SteerAssist.Off) > 40);
    }

    [Theory]
    [InlineData("mcla_vp_vw_golf_83")]
    [InlineData("cobra")]
    [InlineData("gt_simulation_sipsn")]
    [InlineData("gt_simulation_tsoon")]
    public void LightDoesNotSnapBackAfterASustainedTurn(string id)
    {
        foreach (double side in new[] { -1.0, 1.0 })
        {
            double settled = 0, opposite = 0;
            Roll(id, SteerAssist.Light, 60, 5, t => new Input { Steer = t < 3 ? side : 0, Thr = .3 }, (t, car) =>
            {
                if (t >= 2 && t < 3) settled += side * car.W * Sim.Dt;
                if (t >= 3) opposite = Math.Max(opposite, -side * car.W);
            });
            Assert.True(settled > .15);
            Assert.InRange(opposite / settled, 0, .25);
        }
    }

    [Fact]
    public void LettingGoOnLightStraightensTheCar()
    {
        foreach (string id in CarIds)
            Roll(id, SteerAssist.Light, 60, 4.5, t => new Input { Steer = t < 2 ? 1 : 0, Thr = 0.3 }, (t, car) =>
            {
                if (t > 4) Assert.True(Math.Abs(car.W) < 0.05, $"{id} still turning {car.W:0.000} rad/s at {t:0.0} s");
            });
    }

    [Fact]
    public void LightLetsTheHandbrakeSwingTheCar()
    {
        double worst = 0;
        Roll("ford_gt", SteerAssist.Light, 45, 2, t => new Input { Steer = 1, Hb = t < 0.9 },
            (_, car) => worst = Math.Max(worst, Math.Abs(Math.Atan2(car.Vl, car.Vf))));
        Assert.True(worst * 180 / Math.PI > 25);
    }

    [Theory]
    [InlineData("{}", SteerAssist.Light)] // a save from before the setting existed
    [InlineData("""{"assist":"full"}""", SteerAssist.Full)]
    [InlineData("""{"assist":"off"}""", SteerAssist.Off)]
    public void SavedSettingPicksTheLevel(string json, SteerAssist expected) =>
        Assert.Equal(expected, System.Text.Json.JsonSerializer.Deserialize<Settings>(json)!.SteerAssist);
}
