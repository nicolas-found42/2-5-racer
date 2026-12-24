using Racer.Audio;
using Racer.Core;

namespace Racer.Game.Platform.Playtest;

/// <summary>
/// The same set of manoeuvres for every car on endless flat asphalt, so any difference in the traces is the car and not the road.
/// Steering, brake and handbrake are all-or-nothing, as on a keyboard, except in half60. Only the cruise throttle is smoothed, to hold the entry speed.
/// </summary>
public static class Lab
{
    private const double U = ForzaPhysics.UnitsPerMeter, Mph = ForzaPhysics.MphToMps;

    private sealed record Test(string Name, double Mph, double Seconds, Func<double, Car, Input> Drive, double Settle = 1.5);

    private static double Cruise(Car c, double mph) => Math.Clamp((mph * Mph - c.Vf / U) * 0.8 + 0.12, 0, 1);

    private static IEnumerable<Test> Tests()
    {
        yield return new("launch", 0, 45, (_, _) => new Input { Thr = 1 }, 0);
        foreach (int mph in new[] { 60, 100 })
            yield return new($"brake{mph}", mph, 9, (_, _) => new Input { Brk = 1 });
        foreach (int mph in new[] { 10, 30, 60, 100 })
            foreach (int side in new[] { -1, 1 })
                yield return new($"step{mph}{(side < 0 ? "L" : "R")}", mph, 6,
                    (t, c) => new Input { Steer = t < 3.5 ? side : 0, Thr = Cruise(c, mph) });
        yield return new("half60", 60, 4, (t, c) => new Input { Steer = t < 3 ? 0.5 : 0, Thr = Cruise(c, 60) }); // half a stick
        yield return new("tap60", 60, 3, (t, c) => new Input { Steer = t < 0.15 ? 1 : 0, Thr = Cruise(c, 60) });
        yield return new("slalom50", 50, 7.2, (t, c) => new Input { Steer = (int)(t / 0.6) % 2 == 0 ? 1 : -1, Thr = Cruise(c, 50) });
        yield return new("power35", 35, 5, (t, _) => new Input { Steer = t < 3 ? 1 : 0, Thr = 1 });
        yield return new("lift60", 60, 5, (t, c) => new Input { Steer = t < 4 ? 1 : 0, Thr = t < 2 ? Cruise(c, 60) : 0 });
        yield return new("trail60", 60, 4, (t, c) => new Input { Steer = 1, Thr = t < 1 ? Cruise(c, 60) : 0, Brk = t < 1 ? 0 : 1 });
        yield return new("handbrake45", 45, 5, (t, _) => new Input { Steer = t < 1.2 ? 1 : 0, Hb = t < 0.9, Thr = t < 0.9 ? 0 : 1 });
        yield return new("coast60", 60, 6, (_, _) => default);
        yield return new("reverse", 0, 6, (t, _) => new Input { Brk = 1, Steer = t > 3 ? 1 : 0 }, 0);
    }

    public static void Run(string carId, SteerAssist assist, Telemetry log)
    {
        var world = WorldData.Pavement();
        foreach (var test in Tests())
        {
            var car = Car.Make(carId, 0);
            var fm = ForzaPhysics.For(car.Spec);
            // A car asked to enter above what it can reach is tested at 85 % of its top speed instead.
            double entry = Math.Min(test.Mph * Mph, fm.SimTopMps * 0.85);
            car.ResetPhysicsState();
            car.Vx = entry * U; car.Vf = car.Vx; car.Speed = car.Vx;
            if (entry > 0) car.Gear = fm.AutoWotGearIndex(entry, Dynamics.Standard) + 1;
            var run = new Run { World = world, Car = car, FreeRoam = true };
            for (int i = 0; i < (int)(test.Settle / Sim.Dt); i++)
                Sim.StepCar(run, car, new Input { Thr = Cruise(car, entry / Mph) }, Sim.Dt, null);
            car.X = car.Y = 0;
            // The full-throttle run is also heard, from idle to redline, to learn this car's voice.
            var synth = new Synth();
            var ear = test.Name == "launch" ? new Ear(synth) : null;
            for (int i = 0; i <= (int)(test.Seconds / Sim.Dt); i++)
            {
                double t = i * Sim.Dt;
                var inp = test.Drive(t, car);
                inp.Assist = assist;
                if (i % 2 == 0)
                {
                    double[]? sound = null;
                    if (ear != null && t < 20)
                    {
                        synth.Update(new CarAudio(car.Rpm, car.ShiftT, car.Thr, car.Slip, car.Speed, car.Spec.Drive), GameMode.Race, 0, 1.0 / 60);
                        var (db, bright, note, click) = ear.Listen();
                        sound = new double[Telemetry.SceneColumns.Length];
                        Array.Fill(sound, double.NaN);
                        (sound[Telemetry.SoundAt], sound[Telemetry.SoundAt + 1], sound[Telemetry.SoundAt + 2], sound[Telemetry.SoundAt + 3]) = (db, bright, note, click);
                    }
                    log.Row(test.Name, t, car, inp, (int)SanDiegoSurface.Road, 0, sound);
                }
                Sim.StepCar(run, car, inp, Sim.Dt, null);
            }
        }
    }
}
