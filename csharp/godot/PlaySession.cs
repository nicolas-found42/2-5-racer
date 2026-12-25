using System.Diagnostics;
using System.Text.Json;
using Godot;
using Racer.Core;
using Racer.Game.App;

namespace RacerGodot;

internal sealed class PlaySession : IDisposable
{
    private sealed record Script(string Mode, string Car, int Race, int Frames, bool Physics, bool Video,
        double[]? At, double[][]? Route, string[] Views, float Hour, string Weather);
    private readonly Script _script;
    private readonly string _dir;
    private readonly RouteDriver? _driver;
    private const double U = CityPlan.UnitsPerMetre;
    private readonly List<double> _elapsed = [], _steps = [];
    private readonly List<string> _samples = ["frame,x_m,z_m,heading_deg,kmh,rpm,drift_deg,hits,gates,steer,throttle,brake,handbrake"];
    private double _peakSlip, _peakSpeed;
    private int _frame;
    private long _last, _peakBytes;
    private readonly Process _process = Process.GetCurrentProcess();
    private bool _done;
    public void Dispose() => _process.Dispose();
    public bool Physics => _script.Physics;

    public PlaySession(GameApp app, string directory)
    {
        _dir = directory;
        _script = JsonSerializer.Deserialize<Script>(File.ReadAllText(Path.Combine(_dir, "script.json")))!;
        var s = _script;
        if (s.Frames is < 2 or > 72000 || s.Views.Length == 0 || s.Race < 1 || s.Race > Street.Races.Length)
            throw new ArgumentException("Invalid play script");
        if (!Catalog.ById.ContainsKey(s.Car)) throw new ArgumentException($"Unknown car {s.Car}");
        if (s.Mode is "race" or "challenge")
        {
            var race = (s.Mode == "challenge" ? Street.Challenges : Street.Races)[s.Race - 1];
            _driver = new(Street.CoursePath(race));
            app.Save.D.Car = s.Car;
            app.Save.D.Owned[s.Car] = 1;
            app.Drive(race, null);
            return;
        }
        var p = s.At ?? [1236, 1587, 90];
        var start = new Place { X = p[0] * U, Y = p[1] * U, A = p[2] * Math.PI / 180 };
        if (s.Mode == "route")
        {
            var path = s.Route?.Select(point => new Pt(point[0] * U, point[1] * U)).ToList() ?? Street.CoursePath(Street.Races[s.Race - 1]);
            _driver = new(path);
            start = new Place { X = path[0].X, Y = path[0].Y, A = Street.Angle(path[0].X, path[0].Y, path[1].X, path[1].Y) };
        }
        if (s.Mode == "crash" && s.At == null)
        {
            var b = SanDiegoMap.Current.Buildings.MinBy(b => Sim.Hypot(b.X - start.X, b.Y - start.Y));
            start = new Place { X = b.X - (b.HalfW + 12 * U) * Math.Cos(b.Rot), Y = b.Y - (b.HalfW + 12 * U) * Math.Sin(b.Rot), A = b.Rot };
        }
        if (start.X < 0 || start.X > Street.MapW || start.Y < 0 || start.Y > Street.MapH)
            throw new ArgumentException("Spawn outside the city");
        app.DriveFreeRoam(s.Car, start);
    }

    public void Setup(Atmosphere sky) => sky.SetSky(_script.Hour, _script.Weather);

    public void Input(GameApp app)
    {
        var k = app.Keys;
        k.PadOn = true;
        if (_driver != null && app.Run != null)
        {
            _driver.Steer(app.Run.Car, k);
            if (app.Run.Event?.Mode == EventMode.Drift)
            {
                // Initiate short slides on the first approach, then let the route driver catch them.
                int beat = _frame % 195;
                k.PadHb = _frame is >= 390 and < 1000 && beat < 36;
                if (k.PadHb) k.PadSteer = 1;
            }
        }
        else
        {
            k.PadThr = 1;
            k.PadHb = _script.Mode == "drift" && _frame is >= 190 and < 232;
            k.PadSteer = _script.Mode == "drift" && _frame is >= 168 and < 237 ? 1 : 0;
        }
    }

    public void View(Camera3D camera, Vector3 at, Car car)
    {
        string view = ViewName(_frame);
        if (view == "chase") return;
        Vector3 f = new((float)Math.Cos(car.A), 0, (float)Math.Sin(car.A));
        Vector3 offset = view switch
        {
            "front" => f * 7 + Vector3.Up * 1.9f,
            "side" => f.Cross(Vector3.Up) * 7 + Vector3.Up * 1.8f,
            "top" => Vector3.Up * 14,
            _ => throw new ArgumentException(view)
        };
        camera.Fov = 48;
        camera.LookAtFromPosition(at + offset, at + Vector3.Up * .7f, view == "top" ? f : Vector3.Up);
    }

    private string ViewName(int frame) => _script.Views[(frame - 1) * _script.Views.Length / _script.Frames];

    // Called before stepping again so readback shows the frame that was actually measured.
    public bool Readback(Viewport viewport, Run run)
    {
        if (_frame == 0) return false;
        long now = Stopwatch.GetTimestamp();
        if (_frame > Math.Min(10, _script.Frames / 2) || (_done && _elapsed.Count == 0 && _frame > 1)) _elapsed.Add(Stopwatch.GetElapsedTime(_last, now).TotalMilliseconds);
        _last = now;
        bool still = _done || ViewName(_frame) != ViewName(_frame + 1);
        bool record = _script.Video && _frame % 2 == 1;
        if (!Physics && (still || record))
        {
            using var image = viewport.GetTexture().GetImage();
            void Save(string name)
            {
                if (image.IsEmpty() || image.SavePng(Path.Combine(_dir, name)) != Error.Ok) throw new IOException(name);
            }
            if (still) Save($"{_frame:D5}-{ViewName(_frame)}.png");
            if (record) Save($"video/{_frame / 2:D6}.png");
        }
        if (!_done) return false;
        if (_elapsed.Count == 0) _elapsed.Add(0);
        File.WriteAllLines(Path.Combine(_dir, "drive.csv"), _samples);
        var mode = _script.Mode;
        bool passed = mode switch
        {
            "race" or "challenge" => run.State == RunState.Done && run.Reward != null,
            "route" => _driver!.Finished,
            "crash" => run.Hits > 0,
            "drift" => _peakSlip > 12,
            _ => _peakSpeed > 0
        };
        var result = new
        {
            passed, frames = _frame, hits = run.Hits, gates = run.Gate, points = (int)run.Points, splits = run.Splits, place = run.Reward?.Place, finished = run.State == RunState.Done,
            peakKmh = _peakSpeed, peakDriftDegrees = _peakSlip, simulationMs = _steps.Average(),
            fps = 1000 / Math.Max(.00001, _elapsed.Average()), frameMs = _elapsed.Average(), p95Ms = _elapsed.Order().ElementAt((int)((_elapsed.Count - 1) * .95)),
            peakMiB = _peakBytes / 1048576.0, driver = DisplayServer.GetName()
        };
        string report = JsonSerializer.Serialize(result);
        File.WriteAllText(Path.Combine(_dir, "result.json"), report);
        GD.Print(report);
        if (!passed) throw new InvalidOperationException($"Failed {mode} objective. See drive.csv");
        return true;
    }

    public void Sample(Run run, double simulationMs)
    {
        _steps.Add(simulationMs);
        if (_frame % 30 == 0)
        {
            _process.Refresh();
            _peakBytes = Math.Max(_peakBytes, _process.WorkingSet64);
        }
        var c = run.Car;
        _frame++;
        double drift = c.DriftAngle * 180 / Math.PI, speed = c.Speed * 3.6 / U;
        _peakSlip = Math.Max(_peakSlip, Math.Abs(drift));
        _peakSpeed = Math.Max(_peakSpeed, speed);
        _samples.Add(FormattableString.Invariant($"{_frame},{c.X / U:F4},{c.Y / U:F4},{c.A * 180 / Math.PI:F3},{speed:F3},{c.EngineRpm:F0},{drift:F3},{run.Hits},{run.Gate},{c.Steer:F4},{c.Thr:F4},{c.Brk:F4},{c.Hb}"));
        _done = _frame == _script.Frames || run.State == RunState.Done || (_script.Mode == "route" && _driver!.Finished);
    }
}
