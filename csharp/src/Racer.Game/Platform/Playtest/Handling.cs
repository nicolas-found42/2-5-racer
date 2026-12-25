using System.Text.Json;
using Racer.Core;

namespace Racer.Game.Platform.Playtest;

/// <summary>Fast, renderer-independent benchmarks. Each trial gets a fresh car and the same warmup.</summary>
public static class Handling
{
    public static int Report(string? ids)
    {
        var cars = ids?.Split(',') ?? [Catalog.StarterCar, "cobra", "gt_simulation_sipsn", "gt_simulation_tsoon"];
        var world = WorldData.Pavement();
        foreach (var id in cars)
        {
            if (!Catalog.ById.TryGetValue(id, out var spec)) { Console.Error.WriteLine($"Unknown car {id}"); return 2; }
            var model = ForzaPhysics.For(spec);
            foreach (var assist in Enum.GetValues<SteerAssist>())
                foreach (int mph in new[] { 30, 60, 100 })
                    foreach (double steer in new[] { -1, 1, .5 })
                    {
                        double speed = Math.Min(mph * ForzaPhysics.MphToMps, model.SimTopMps * .85);
                        var car = Car.Make(id, 0);
                        car.ResetPhysicsState();
                        car.Speed = car.Vx = car.Vf = speed * ForzaPhysics.UnitsPerMeter;
                        car.Gear = model.AutoWotGearIndex(speed, Dynamics.Standard) + 1;
                        var run = new Run { World = world, Car = car, FreeRoam = true };
                        double steady = 0, peak = 0, reverse = 0, settle = 0, slip = 0, entry = 0, exit = 0;
                        // 1.5 s warmup, 3.5 s constant steering, 2.5 s released. Count only the final second for reference.
                        for (int tick = -180; tick < 720; tick++)
                        {
                            double v = car.Speed / ForzaPhysics.MphToUnitsPerSec;
                            if (tick == 0) entry = v;
                            if (tick == 420) exit = v;
                            double throttle = Math.Clamp((speed - car.Vf / ForzaPhysics.UnitsPerMeter) * .8 + .12, 0, 1);
                            var input = new Input { Steer = tick is >= 0 and < 420 ? steer : 0, Thr = throttle, Assist = assist };
                            Sim.StepCar(run, car, input, Sim.Dt, null);
                            if (tick < 0) continue;
                            double yaw = Math.Sign(steer) * car.W * 180 / Math.PI;
                            if (tick < 420)
                            {
                                if (tick >= 300) steady += Math.Abs(yaw) / 120;
                                peak = Math.Max(peak, yaw);
                                slip = Math.Max(slip, Math.Abs(car.DriftAngle) * 180 / Math.PI);
                            }
                            else
                            {
                                reverse = Math.Max(reverse, -yaw);
                                if (Math.Abs(yaw) > steady * .1) settle = (tick - 419) * Sim.Dt;
                            }
                        }
                        double Percent(double n) => 100 * n / Math.Max(.001, steady);
                        Console.WriteLine(JsonSerializer.Serialize(new
                        {
                            id, model = model.Media, drive = model.Drive.ToString(), assist = assist.ToString(),
                            mph, steer, entryMph = entry, exitMph = exit, steadyDegS = steady, peakSlipDeg = slip,
                            overshootPct = Percent(peak) - 100, swingbackPct = Percent(reverse), settleSeconds = settle,
                            inspect = Percent(reverse) > 25 || Percent(peak) > 135 || settle > .8
                        }));
                    }
        }
        return 0;
    }
}
