using System.Diagnostics;
using System.Globalization;
using Racer.Audio;
using Racer.Core;
using Racer.Game.App;
using Racer.Game.Render;
using Racer.Game.Render.World3D;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Platform.Playtest;

/// <summary>
/// Plays the real game with key presses. Every drive is a pure function of the car and the scenario, so the first pass runs
/// without drawing and records telemetry, and later passes replay the same drive and draw only the moments worth looking at.
/// </summary>
public sealed class Drive : IDisposable
{
    public const int W = 896, H = 504, ViewW = 480, ViewH = 270;
    /// <summary>Display frames between video frames: 20 fps.</summary>
    private const int FilmStep = 3;
    public static readonly (string Name, double Seconds)[] Scenarios = [("shakedown", 9), ("street", 50), ("novice", 50), ("pad", 50)];
    /// <summary>Eye position in the car's own frame, in half car lengths forward and right, then height in car heights, and field of view.</summary>
    public static readonly (string Name, double Fwd, double Right, double Up, double Fov)[] Angles =
    [
        ("front-left", 2.5, -2.0, 1.1, 38), ("front-right", 2.5, 2.0, 1.1, 38), ("left", 0, -3.6, .55, 36), ("right", 0, 3.6, .55, 36),
        ("rear-low", -3.2, -1.1, .5, 38), ("front-low", 3.2, 0, .4, 36), ("top", -.3, 0, 7.5, 40), ("front-wheel", 1.7, -1.9, .35, 24),
    ];

    private sealed record Frame(double T, double Speed, double Ax, double Slip, double Steer, double MinTyre, double MaxTyre, int Hits, string Caption);

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "racer-playtest-" + Guid.NewGuid());
    private readonly Host _host;
    private readonly GameApp _app;
    private readonly string _car;
    private readonly List<Pt> _course;
    private readonly double[] _along;
    private readonly (WorldRenderer3D World, SKBitmap Bmp, SKCanvas Ctx)[] _views;
    private GroundProbe _probe = null!;
    private CarModel _model = null!;
    private int _tick, _leg;

    public Drive(string carId, SteerAssist assist = SteerAssist.Light)
    {
        _car = carId;
        _course = Street.CoursePath(Street.Races[0]);
        _along = new double[_course.Count];
        for (int i = 1; i < _course.Count; i++) _along[i] = _along[i - 1] + Street.Distance(_course[i - 1], _course[i]);
        _views = [.. Angles.Select(_ => { var b = Pixels.Make(ViewW, ViewH); return (new WorldRenderer3D(), b, new SKCanvas(b)); })];
        _host = new Host(Paths.DataDir(), new Synth(), new Save(Path.Combine(_dir, "street.v1.json")));
        _app = _host.App;
        _app.Save.D.Set.Assist = assist.ToString().ToLowerInvariant();
        _host.Resize(W, H, 1);
        _host.Boot();
        Wait(() => _app.State == GameState.Attract);
    }

    public CarMeshData Mesh => _app.Meshes.Get(_car)!;
    public CarModel Model => _model;

    private void Wait(Func<bool> done)
    {
        var sw = Stopwatch.StartNew();
        for (int i = 1; !done(); i++) { _host.Step(i / 60.0, false, false); Thread.Sleep(2); if (sw.Elapsed.TotalSeconds > 60) throw new TimeoutException(_car); }
    }

    public void Start()
    {
        double a = Street.Angle(_course[0].X, _course[0].Y, _course[1].X, _course[1].Y);
        _app.DriveFreeRoam(_car, new Place { X = _course[0].X, Y = _course[0].Y, A = a });
        Wait(() => _app.State == GameState.Race);
        // However many steps the wait let slip by, every drive starts from the same instant: replays draw the moments a first drive picked.
        var car = _app.Run!.Car;
        car.X = _course[0].X; car.Y = _course[0].Y; car.A = a; car.GroundZ = _app.World.SanDiego!.HeightAt(car.X, car.Y); car.HasPrev = false;
        car.ResetPhysicsState();
        _app.R.World3D.Reset();
        _app.Keys.ReleaseAll();
        (_app.Keys.PadOn, _app.Keys.PadSteer, _app.Keys.PadThr, _app.Keys.PadBrk) = (false, 0, 0, 0); _wantStick.Clear();
        _app.Acc = 0; _app.Last = 0; _tick = 0; _leg = 1;
        _wantSteer.Clear(); _steer = 0; _held = 0; _stuck = 0; _reverse = 0; _stuckAt = default;
        _model = CarModel.Get(_car, 0);
        _probe = new GroundProbe(_model, Mesh);
    }

    // ----- the driver -----
    private readonly Queue<int> _wantSteer = new();
    private readonly Queue<double> _wantStick = new();
    private int _steer, _held, _stuck, _reverse;
    private Pt _stuckAt;

    private void Press(string scenario)
    {
        double t = _tick / 60.0;
        var k = _app.Keys;
        if (scenario == "shakedown")
        {
            k.Up = t is >= 1 and < 2.2 or >= 3.6 and < 4.2;
            k.Left = t is >= 2.2 and < 3.6 or >= 5.8 and < 7;
            k.Right = t is >= 3.6 and < 5.8;
            k.Down = t >= 7;
            return;
        }
        var car = _app.Run!.Car;
        double v = car.Speed / ForzaPhysics.UnitsPerMeter, yawRate = car.W;
        // Backing out after a crash: a second of reverse with the wheel straight.
        (k.PadSteer, k.PadThr, k.PadBrk) = (scenario == "pad" ? k.PadSteer : 0, 0, 0);
        if (_reverse > 0) { _reverse--; k.PadSteer = 0; k.Up = k.Left = k.Right = false; k.Down = true; return; }
        _stuck = v < 1 && _tick > 180 ? _stuck + 1 : 0;
        if (_stuck > 60)
        {
            _stuck = 0;
            bool wedged = Street.Distance(car.X, car.Y, _stuckAt.X, _stuckAt.Y) < 2 * ForzaPhysics.UnitsPerMeter;
            _stuckAt = new Pt(car.X, car.Y);
            if (wedged) Rescue(car); else _reverse = 80;
        }

        // Look down the road about as far as a player does, further when faster.
        double s = Progress(car, out _), look = (7 + 0.6 * v) * ForzaPhysics.UnitsPerMeter;
        var aim = At(s + look);
        double err = AngDiff(Street.Angle(car.X, car.Y, aim.X, aim.Y), car.Speed > 20 ? Math.Atan2(car.Vy, car.Vx) : car.A) - yawRate * 0.16;
        if (scenario == "pad")
        {
            // A thumb reacts as fast as a finger, but moves the stick only as far as the bend asks and takes 0.2 s from the middle to the edge.
            k.PadOn = true;
            _wantStick.Enqueue(Math.Abs(err) < 0.02 ? 0 : Clamp(err * 2.5, -1, 1));
            double stick = _wantStick.Count > 8 ? _wantStick.Dequeue() : 0, aimed = CornerSpeed(s, 5.4);
            k.PadSteer += Clamp(stick - k.PadSteer, -1 / 12.0, 1 / 12.0);
            k.PadThr = Clamp((aimed - v) * 0.4, 0, 1); k.PadBrk = Clamp((v - aimed - 1) * 0.3, 0, 1);
            return;
        }
        _wantSteer.Enqueue(Math.Abs(err) < 0.045 ? 0 : Math.Sign(err));
        // The usual driver reacts in 130 ms and holds a key for at least 50 ms. The novice needs 270 ms and 130 ms, and brakes late.
        bool novice = scenario == "novice";
        int want = _wantSteer.Count > (novice ? 16 : 8) ? _wantSteer.Dequeue() : 0;
        _held++;
        if (want != _steer && _held >= (novice ? 8 : 3)) { _steer = want; _held = 0; }
        k.Left = _steer < 0; k.Right = _steer > 0;
        double target = CornerSpeed(s, novice ? 7.5 : 5.4);
        k.Up = v < target - 0.4; k.Down = v > target + 2;
    }

    /// <summary>What the game's own reset does, but back where the car left the course: the real one goes to a garage across town and the rest of the drive would say nothing.</summary>
    private void Rescue(Car car)
    {
        double s = Progress(car, out _);
        var here = At(s); var next = At(s + 60);
        Street.ResetStreet(_app.Run!);
        car.X = here.X; car.Y = here.Y; car.A = Street.Angle(here.X, here.Y, next.X, next.Y);
        car.GroundZ = _app.World.SanDiego!.HeightAt(car.X, car.Y);
        _stuckAt = default;
    }

    private Pt At(double s)
    {
        int i = 1;
        while (i < _along.Length - 1 && _along[i] < s) i++;
        double f = Clamp((s - _along[i - 1]) / Math.Max(1, _along[i] - _along[i - 1]), 0, 1);
        return new Pt(Lerp(_course[i - 1].X, _course[i].X, f), Lerp(_course[i - 1].Y, _course[i].Y, f));
    }

    /// <summary>Distance along the course of the nearest point just ahead of or behind the last one, and how far the car is from it.</summary>
    private double Progress(Car car, out double off)
    {
        double best = double.PositiveInfinity, at = 0; int leg = _leg;
        for (int i = Math.Max(1, _leg - 1); i < Math.Min(_course.Count, _leg + 4); i++)
        {
            var a = _course[i - 1]; double dx = _course[i].X - a.X, dy = _course[i].Y - a.Y, l2 = Math.Max(1, dx * dx + dy * dy);
            double f = Clamp(((car.X - a.X) * dx + (car.Y - a.Y) * dy) / l2, 0, 1), d = Street.Distance(car.X, car.Y, a.X + dx * f, a.Y + dy * f);
            if (d < best) { best = d; leg = i; at = _along[i - 1] + f * (_along[i] - _along[i - 1]); }
        }
        _leg = leg; off = best;
        return at;
    }

    /// <summary>The speed a careful player would carry now, so that gentle braking (m/s²) makes every corner in sight at 0.6 g.</summary>
    private double CornerSpeed(double s, double braking)
    {
        double limit = 45;
        for (int i = _leg; i < _course.Count - 1; i++)
        {
            double d = (_along[i] - s) / ForzaPhysics.UnitsPerMeter;
            if (d > 200) break;
            // The road is a chain of straight pieces, so judge each bend over 13, 27 and 53 m: a sweep of small kinks is still a corner.
            double v = 100;
            foreach (double reach in new[] { 100.0, 200, 400 })
            {
                var before = At(_along[i] - reach); var after = At(_along[i] + reach);
                double turn = Math.Abs(AngDiff(Street.Angle(_course[i].X, _course[i].Y, after.X, after.Y), Street.Angle(before.X, before.Y, _course[i].X, _course[i].Y)));
                if (turn < 0.05) continue;
                // Using 5 m of the lane's width opens the corner up, as any player does without thinking.
                double c = Math.Cos(turn / 2), radius = Math.Max(reach / ForzaPhysics.UnitsPerMeter / turn, 5 * c / Math.Max(0.001, 1 - c));
                v = Math.Min(v, Math.Max(5, Math.Sqrt(0.6 * 9.81 * radius)));
            }
            limit = Math.Min(limit, Math.Sqrt(v * v + 2 * braking * Math.Max(0, d - 6)));
        }
        return limit;
    }

    private void Step(string scenario, bool draw)
    {
        Press(scenario);
        _tick++;
        _host.Step(_tick / 60.0, draw, draw);
    }

    // ----- passes -----
    /// <summary>Drive without drawing, log every frame, and return the moments a reviewer should see.</summary>
    public List<(int Tick, string Why)> Record(string scenario, double seconds, Telemetry log, string? sound = null)
    {
        Start();
        var synth = new Synth();
        var ear = new Ear(synth);
        var eye = new Eye();
        var look = new Eye.Look();
        var frames = new List<Frame>();
        int hits = 0;
        var car = _app.Run!.Car;
        var cam = _app.R.World3D.Cam;
        for (int n = (int)(seconds * 60); n > 0; n--)
        {
            Step(scenario, false);
            var gaps = _probe.Measure(_app.World.SanDiego!, car, _model);
            double s = Progress(car, out double off), D = 180 / Math.PI;
            // Heard through a second synth fed exactly what the game feeds its own, so waiting time before the drive cannot leak in.
            synth.Update(new CarAudio(car.Rpm, car.ShiftT, car.Thr, car.Slip, car.Speed, car.Spec.Drive), GameMode.Race, 0, 1.0 / 60);
            if (_app.Run.Hits > hits) { hits = _app.Run.Hits; synth.Crash(0.5); }
            var (db, bright, note, click) = ear.Listen();
            // Six looks a second are plenty, and the row keeps the last one.
            if (n % 10 == 0) look = eye.See(cam, _app.World.SanDiego!, car, _model, Mesh, At(s + Math.Max(60, 2 * car.Speed)));
            const double U = ForzaPhysics.UnitsPerMeter;
            double[] scene =
            [
                .. gaps, AngDiff(car.A, cam.Yaw) * D, cam.FovYDeg, Street.Distance(cam.EyeX, cam.EyeY, car.X, car.Y) / U, Math.Asin(cam.FwdZ) * D, cam.EyeZ / U,
                (_app.World.SanDiego!.RoadSurfaceZ(car.X, car.Y) + car.Z) / U, Flow(cam, car), PastEdge(_app.World.SanDiego!, car) / U, off / U, s / U, _app.R.P.N, db, bright, note, click,
                look.HiddenPct, look.Contrast, look.RoadAhead, look.ShimmerPct, look.SizePct,
            ];
            log.Row(scenario, _tick / 60.0, car, _app.Inp, (int)_app.World.SanDiego!.SurfaceAt(car.X, car.Y), _app.Run.Hits, scene);
            var tyres = gaps.Take(4).Where(double.IsFinite).DefaultIfEmpty(0).ToArray();
            frames.Add(new Frame(_tick / 60.0, car.Speed, car.Ax, car.Speed > 40 ? Math.Abs(car.DriftAngle) : 0, car.Speed > 40 ? car.WheelSteer : 0, tyres.Min(), tyres.Max(), _app.Run.Hits, ""));
        }
        if (sound != null) { ear.SaveWav(sound + ".wav"); ear.SaveSpectrogram(sound + "_sound.jpg"); }
        var moments = new List<(int, string)>();
        void Pick(string why, Func<Frame, double> score)
        {
            int best = 0;
            for (int i = 1; i < frames.Count; i++) if (score(frames[i]) > score(frames[best])) best = i;
            moments.Add((best + 1, why));
        }
        Pick("tyres deepest in road", f => -f.MinTyre);
        Pick("tyres highest off road", f => f.MaxTyre);
        Pick("hardest braking", f => -f.Ax);
        Pick("most left lock", f => -f.Steer);
        Pick("most right lock", f => f.Steer);
        Pick("biggest slide", f => f.Slip);
        int hit = frames.FindIndex(f => f.Hits > 0);
        if (hit >= 0) moments.Add((hit + 1, "first crash"));
        return moments;
    }

    /// <summary>How far the car's middle is outside the nearest drawn road. Negative on the road. The surface grid is far too coarse to tell.</summary>
    private static double PastEdge(SanDiegoMap sd, Car car)
    {
        double best = 1000;
        int cx = Math.Clamp((int)(car.X / SanDiegoMap.SpatialCell), 0, sd.SpW - 1), cy = Math.Clamp((int)(car.Y / SanDiegoMap.SpatialCell), 0, sd.SpH - 1);
        for (int gy = Math.Max(0, cy - 1); gy <= Math.Min(sd.SpH - 1, cy + 1); gy++)
            for (int gx = Math.Max(0, cx - 1); gx <= Math.Min(sd.SpW - 1, cx + 1); gx++)
                for (int j = sd.EdgeStart[gy * sd.SpW + gx]; j < sd.EdgeStart[gy * sd.SpW + gx + 1]; j++)
                {
                    var e = sd.Edges[sd.EdgeItems[j]]; var a = sd.Nodes[e.U]; var b = sd.Nodes[e.V];
                    double dx = b.X - a.X, dy = b.Y - a.Y, f = Clamp(((car.X - a.X) * dx + (car.Y - a.Y) * dy) / Math.Max(1, dx * dx + dy * dy), 0, 1);
                    best = Math.Min(best, Street.Distance(car.X, car.Y, a.X + dx * f, a.Y + dy * f) - e.Width * 0.5);
                }
        return best;
    }

    /// <summary>How fast the road beside the car streams past, in screen heights a second: the sense of speed, whatever the speedometer says.</summary>
    private double Flow(ChaseCam3D cam, Car car)
    {
        double ca = Math.Cos(car.A), sa = Math.Sin(car.A), x = car.X - sa * 20, y = car.Y + ca * 20, z = _app.World.SanDiego!.HeightAt(x, y) + 0.8;
        if (!cam.Project(x, y, z, 1000, 1000, out float x0, out float y0, out _) || !cam.Project(x - car.Vx / 60, y - car.Vy / 60, z, 1000, 1000, out float x1, out float y1, out _)) return double.NaN;
        return Sim.Hypot((x1 - x0) * cam.Aspect, y1 - y0) / 1000 * 60;
    }

    /// <summary>Real time to draw frames at a normal window size. Only means something when nothing else is running.</summary>
    public (double Typical, double Bad, double Worst) Pace()
    {
        _host.Resize(1440, 900, 1);
        Start();
        var ms = new List<double>();
        for (int i = 0; i < 240; i++)
        {
            long t0 = Stopwatch.GetTimestamp();
            Step("street", true);
            if (i >= 60) ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds); // the first second warms up the JIT and caches
        }
        ms.Sort();
        return (ms[ms.Count / 2], ms[ms.Count * 95 / 100], ms[^1]);
    }

    /// <summary>Replay a drive. Each requested tick gets a chase-view cell, and a row of outside angles when <paramref name="angles"/> is given.</summary>
    public void Shoot(string scenario, IEnumerable<(int Tick, string Why)> ticks, Sheet chase, Sheet? angles, string? video = null, double videoSeconds = 0)
    {
        var due = ticks.GroupBy(x => x.Tick).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(x => x.Why).Where(x => x != "").Distinct()));
        int last = Math.Max(due.Count == 0 ? 0 : due.Keys.Max(), video == null ? 0 : (int)(videoSeconds * 60));
        Start();
        using var film = video == null ? null : Film.Open(video, ViewW * 2, ViewH * 2, Path.ChangeExtension(video, ".wav"));
        while (_tick < last)
        {
            bool filming = film != null && (_tick + 1) % FilmStep == 0 && _tick + 1 <= videoSeconds * 60, shot = due.ContainsKey(_tick + 1);
            Step(scenario, filming || shot);
            if (!filming && !shot) continue;
            using var main = _host.Composite();
            if (shot)
            {
                chase.Add(main, Caption() + due[_tick]);
                if (angles != null)
                {
                    DrawViews(Enumerable.Range(0, Angles.Length));
                    for (int i = 0; i < Angles.Length; i++) angles.Add(_views[i].Bmp, i == 0 ? Caption() : i == 1 && due[_tick] != "" ? due[_tick] : Angles[i].Name);
                }
            }
            if (filming)
            {
                int[] others = [0, 2, 7];
                DrawViews(others);
                using var quad = Pixels.Make(ViewW * 2, ViewH * 2);
                using (var cv = new SKCanvas(quad))
                using (var img = SKImage.FromBitmap(main))
                {
                    cv.DrawImage(img, new SKRect(0, 0, ViewW, ViewH), Pixels.Linear);
                    for (int i = 0; i < 3; i++) cv.DrawBitmap(_views[others[i]].Bmp, (i + 1) % 2 * ViewW, (i + 1) / 2 * ViewH);
                }
                film!.Add(quad);
            }
        }
    }

    /// <summary>The parked car from every angle, on the road where the drive starts.</summary>
    public void Walkaround(string path)
    {
        Start();
        for (int i = 0; i < 20; i++) { _tick++; _host.Step(_tick / 60.0, false, false); }
        using var sheet = new Sheet(4, ViewW, ViewH);
        DrawViews(Enumerable.Range(0, Angles.Length));
        for (int i = 0; i < Angles.Length; i++) sheet.Add(_views[i].Bmp, $"{_car} · {Angles[i].Name}");
        sheet.Save(path);
    }

    private string Caption()
    {
        var c = _app.Run!.Car; var k = _app.Keys;
        string keys = (k.Left ? "LEFT " : "") + (k.Up ? "GAS " : "") + (k.Down ? "BRAKE " : "") + (k.Right ? "RIGHT " : "") + (k.PadOn ? string.Create(CultureInfo.InvariantCulture, $"stick {k.PadSteer:0.0} gas {k.PadThr:0.0} brake {k.PadBrk:0.0} ") : "");
        return string.Create(CultureInfo.InvariantCulture, $"{_tick / 60.0:0.00}s {c.Speed / ForzaPhysics.MphToUnitsPerSec:0}mph g{c.Gear} {keys}wheel {c.WheelSteer * 180 / Math.PI:0}° slide {c.DriftAngle * 180 / Math.PI:0}° ");
    }

    /// <summary>Draw the live world from cameras fixed to the car. Each has a renderer of its own, so the game's camera is untouched and they can run together.</summary>
    private void DrawViews(IEnumerable<int> which) => Parallel.ForEach(which, new ParallelOptions { MaxDegreeOfParallelism = 4 }, angle =>
    {
        var (name, fwd, right, up, fov) = Angles[angle];
        var (world, _, ctx) = _views[angle];
        var car = _app.Run!.Car; var r = _app.R; var cam = world.Cam;
        double half = _model.Spec.Sx * _model.WorldScale * 0.5, tall = _model.Spec.Sz * _model.WorldScale, ca = Math.Cos(car.A), sa = Math.Sin(car.A);
        double road = _app.World.SanDiego!.RoadSurfaceZ(car.X, car.Y) + car.Z;
        bool wheel = name == "front-wheel";
        double lookFwd = wheel ? half * 0.62 : 0, lookRight = wheel ? -half * 0.36 : 0;
        cam.LookX = car.X + ca * lookFwd - sa * lookRight; cam.LookY = car.Y + sa * lookFwd + ca * lookRight; cam.LookZ = road + tall * (wheel ? .25 : .42);
        cam.EyeX = car.X + ca * fwd * half - sa * right * half; cam.EyeY = car.Y + sa * fwd * half + ca * right * half; cam.EyeZ = road + tall * up;
        cam.FovYDeg = fov; cam.Aspect = (double)ViewW / ViewH;
        cam.Yaw = Math.Atan2(cam.LookY - cam.EyeY, cam.LookX - cam.EyeX); // the sky is painted from this
        cam.BuildOrientation();
        world.Render(ctx, ViewW, ViewH, _app.World, _app.Run, r.Cam, r.V, r.Meshes, r.PlayerLook, r.P, false, 0);
        ctx.Flush();
    });

    public void Dispose()
    {
        foreach (var (world, bmp, ctx) in _views) { ctx.Dispose(); bmp.Dispose(); world.Dispose(); }
        _host.Dispose();
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    /// <summary>Pipes frames straight into ffmpeg, so raw video never touches the disk.</summary>
    private sealed class Film : IDisposable
    {
        private readonly Process _p;
        private Film(Process p) { _p = p; }

        public static Film Open(string path, int w, int h, string sound)
        {
            var info = new ProcessStartInfo("ffmpeg") { RedirectStandardInput = true, UseShellExecute = false };
            foreach (string a in (string[])[.. $"-v error -y -f rawvideo -pix_fmt bgra -s {w}x{h} -r 20 -i - -i".Split(' '), sound,
                .. "-c:v libx264 -preset veryfast -crf 26 -pix_fmt yuv420p -c:a aac -shortest".Split(' '), path]) info.ArgumentList.Add(a);
            return new Film(Process.Start(info)!);
        }

        public void Add(SKBitmap frame) => _p.StandardInput.BaseStream.Write(frame.GetPixelSpan());
        public void Dispose()
        {
            _p.StandardInput.Close(); _p.WaitForExit();
            int code = _p.ExitCode; _p.Dispose();
            if (code != 0) throw new InvalidOperationException("ffmpeg failed with " + code);
        }
    }
}
