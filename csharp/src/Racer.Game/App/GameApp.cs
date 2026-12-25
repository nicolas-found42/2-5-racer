using System.Text.RegularExpressions;
using Racer.Audio;
using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Ui;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.App;

public enum GameState { Boot, Loading, Attract, Race, Paused, Results }

/// <summary>The game loop and what ties the sim, the renderer, the sound and the menus together.</summary>
public sealed partial class GameApp : IEffects
{
    public readonly Save Save;
    public readonly Renderer R;
    public readonly MeshStore Meshes;
    public readonly Synth Audio;
    public readonly InputState Keys = new();
    public readonly GameUi Ui;
    public WorldData World = null!;
    public Run? Run;
    public GameState State = GameState.Boot;
    public double Time, Acc, Fps = 60, Last;
    public Input Inp;
    /// <summary>Optional fixed-step observer. Runs before the display interpolates the car pose.</summary>
    public Action<Run, Input>? StepRecorded;
    public Action<Run, Input>? BeforeStep;
    public double SimulationMs { get; private set; }
    private (Place? Ev, Place? Location, bool Title, Task Ready)? _pending;

    public GameApp(Save save, MeshStore meshes, Synth audio)
    {
        Save = save; Meshes = meshes; Audio = audio;
        R = new Renderer(meshes);
        Ui = new GameUi(this);
    }

    public void Boot(double width, double height, double dpr)
    {
        R.ResizeView(width, height, dpr);
        Save.Load();
        Ui.Boot();
        Ui.Loading(true);
        World = WorldData.ForSanDiego();
        R.BakeWorld(World);
        Drive(null, null, true);
    }

    /// <summary>Start a race, or free roam at a location. The picture appears once the cars' meshes have loaded.</summary>
    public void Drive(Place? ev, Place? location, bool title = false, Action<Run>? then = null)
    {
        if (!title && Save.D.Shop.Cars.GetValueOrDefault(Save.D.Car)?.Blocker() is string missing)
        {
            Ui.Enter(Street.Shops[0]);
            Ui.Toast("Workbench · missing " + missing);
            return;
        }
        // The build cannot change on the road. Resolve it once, outside the physics and render loops.
        var look = Mods.Look(Save.D, Save.D.Car);
        R.PlayerLook = _ => look;
        _then = then;
        State = GameState.Loading;
        Ui.Loading(true);
        var run = ev != null ? Street.StartRace(World, Save.D, ev) : Street.Roam(World, Save.D, location);
        var ids = new[] { run.Car.Spec.Id }.Concat(run.Rivals.Select(r => r.CarId)).Distinct().ToList();
        Meshes.Pin(ids);
        _pending = (ev, location, title, Task.WhenAll(ids.Select(Meshes.Ensure)));
        _run0 = run;
    }
    /// <summary>Start pure stock free roam with any catalog car (no modifications, no races, never touches career save).</summary>
    public void DriveFreeRoam(string carId, Place? location = null)
    {
        R.PlayerLook = _ => null;
        _then = null;
        State = GameState.Loading;
        Ui.Loading(true);
        var run = Street.FreeRoam(World, carId, location);
        string[] ids = [run.Car.Spec.Id];
        Meshes.Pin(ids);
        _pending = (null, location, false, Task.WhenAll(ids.Select(Meshes.Ensure)));
        _run0 = run;
    }

    private Run? _run0;
    private Action<Run>? _then;

    private void FinishDrive()
    {
        var (_, _, title, _) = _pending!.Value;
        _pending = null;
        Run = _run0;
        if (StepRecorded != null) Run!.Sensors = new DriveSensors();
        _then?.Invoke(Run!); _then = null;
        R.P.N = 0; Acc = 0; R.Debris.Clear(); R.Cam.Shake = 0; R.World3D.Reset();
        State = title ? GameState.Attract : GameState.Race;
        Last = Now();
        R.UpdateCam(Run!, .016, true);
        Ui.Loading(false);
        Ui.Show(title ? "title" : "");
    }

    public static double Now() => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;

    // ----- effects the sim triggers -----
    private static readonly Regex Leafy = new("pine|spruce|birch|oak|sitka|cedar|sakura|maple|olive|cypress|acacia|palm|bush|hedge|poplar|bamboo", RegexOptions.Compiled);

    public void Knock(Run run, int o, Car car)
    {
        var w = run.World;
        double a = R.Rng.NextDouble() * Tau;
        R.Debris.Add(new Debris { Model = w.Om[o], X = w.Ox[o], Y = w.Oy[o], Z = 1, Vx = car.Vx * 0.9 + Math.Cos(a) * 40, Vy = car.Vy * 0.9 + Math.Sin(a) * 40, Vz = 90 + R.Rng.NextDouble() * 80, Rot = w.Orot[o], W = (R.Rng.NextDouble() - 0.5) * 14, Life = 2.2 });
        if (R.Debris.Count > 24) R.Debris.RemoveAt(0);
        Audio.Knock(); R.Cam.Shake = Math.Min(1, R.Cam.Shake + 0.15);
    }

    public void Crash(Car car, double imp, double x, double y, int mi)
    {
        R.Cam.Shake = Math.Min(1, R.Cam.Shake + imp / 200);
        string? name = mi >= 0 ? World.Models[mi].Name : null;
        bool leafy = name != null && Leafy.IsMatch(name);
        for (int k = 0; k < 8; k++)
        {
            double a = R.Rng.NextDouble() * Tau, s = 30 + R.Rng.NextDouble() * 70;
            var col = leafy ? (name!.StartsWith("sakura") ? new SKColor(0xf5, 0xb5, 0xcc) : name.StartsWith("snow") ? SKColors.White : new SKColor(0x4f, 0x8a, 0x45))
                : (k % 2 != 0 ? new SKColor(0xf6, 0xc6, 0x2c) : new SKColor(0xd8, 0xd8, 0xd8));
            R.SpawnP(1, x, y, 4 + R.Rng.NextDouble() * 8, Math.Cos(a) * s, Math.Sin(a) * s, 60 + R.Rng.NextDouble() * 60, 0.7, 1, 0, col);
        }
        Audio.Crash(Math.Min(1, imp / 180)); Ui.Haptic(40);
    }

    public void Beep(int n) => Audio.Beep(n);
    public void Split() => Audio.Chime();
    public void Finish() => Audio.Finish();

    // ----- the loop -----
    public void StepGame(double dt)
    {
        var run = Run!; var car0 = run.Car;
        Time += dt;
        Acc += Math.Min(dt, 0.1);
        // the physics runs in fixed steps; the picture shows a blend of the last two steps so it never stutters against the screen's own rhythm
        if (car0.Lerp)
        {
            if (car0.X == car0.LX && car0.Y == car0.LY) { car0.X = car0.RX; car0.Y = car0.RY; car0.A = car0.RA; } // untouched since the last picture: put the true position back
            car0.Lerp = false;
        }
        while (Acc >= Sim.Dt)
        {
            Acc -= Sim.Dt;
            car0.PX = car0.X; car0.PY = car0.Y; car0.PA = car0.A; car0.HasPrev = true;
            Ui.ReadInput(ref Inp);
            BeforeStep?.Invoke(run, Inp);
            Street.StepStreet(run, Inp, this);
            StepRecorded?.Invoke(run, Inp);
            if (run.FreeRoam) Ui.UpdateTelemetry(run);
            if (run.State == RunState.Done) { Ui.Finish(run); return; }
            var bay = !run.FreeRoam && run.Event == null ? Street.InBay(car0) : null;
            if (bay != null) { Ui.Enter(bay); return; }
        }
        if (Run == run && car0.HasPrev)
        {
            double al = Acc / Sim.Dt, jump = Sim.Hypot(car0.X - car0.PX, car0.Y - car0.PY);
            if (!(jump > 20))
            {
                car0.RX = car0.X; car0.RY = car0.Y; car0.RA = car0.A; car0.Lerp = true;
                car0.X = Lerp(car0.PX, car0.X, al); car0.Y = Lerp(car0.PY, car0.Y, al); car0.A = car0.PA + AngDiff(car0.A, car0.PA) * al;
                car0.LX = car0.X; car0.LY = car0.Y;
            }
        }
        R.CarEffects(World, run);
        R.StepParticles(dt); R.StepDebris(dt);
        R.UpdateCam(run, dt, false);
        double near = run.Event != null ? Clamp(1 - Sim.Hypot(car0.X - run.Target.X, car0.Y - run.Target.Y) / 200, 0, 1) : 0;
        var feedback = DriverFeedback.Read(car0);
        Ui.Feel(car0, feedback, dt);
        Audio.Update(feedback, GameMode.Race, near, dt);
    }

    /// <summary>One display frame: advance the game and draw the world, unless nobody would see it. `now` is in seconds.</summary>
    public void Frame(double now, bool draw = true)
    {
        double dt = Math.Min(0.1, now - Last > 0 ? now - Last : 0.016); Last = now;
        Fps += (1 / Math.Max(dt, 0.001) - Fps) * 0.05;
        if (_pending is { Ready.IsCompleted: true }) FinishDrive();
        Ui.Update(dt);
        if (World == null || Run == null || State == GameState.Loading) return;
        SimulationMs = 0;
        if (State == GameState.Race)
        {
            double start = Now();
            StepGame(dt);
            SimulationMs = (Now() - start) * 1000;
        }
        if (State == GameState.Attract)
        {
            R.Cam.Ang = -.55 + .15 * Math.Sin(now * 1000 / 5200);
            R.Cam.X = Run.Car.X;
            R.Cam.Y = Run.Car.Y;
        }
        if (draw && !Ui.CoversWorld) R.RenderFrame(World, Run, State == GameState.Attract, dt);
    }

    public bool IsLoading => State == GameState.Loading;
}
