using Godot;
using Racer.Audio;
using Racer.Core;
using Racer.Game.App;
using Racer.Game.Platform;
using Racer.Game.Render;
using Env = System.Environment;

namespace RacerGodot;

public partial class Drive : Node3D
{
    private Host _host = null!;
    private GameApp App => _host.App;
    private Controls? _controls;
    private EngineSound? _audio;
    private City? _city;
    private Traffic[] _traffic = [];
    private Vector3[] _roadside = [];
    private float _range;
    private Camera3D? _camera;
    private Vehicle? _player;
    private readonly List<Vehicle> _rivals = [];
    private RoadEffects? _effects;
    private Film? _film;
    private bool _race;
    private MenuTour? _tour;
    private Hud? _hud;
    private Run? _current;

    private int _frames;
    private string? _capture;
    private bool _smoke;
    private PlaySession? _play;

    public override void _Ready()
    {
        try
        {
            var args = OS.GetCmdlineUserArgs().ToList();
            _smoke = args.Contains("--smoke");
            _race = args.Contains("--race");
            int i = args.IndexOf("--capture");
            if (i >= 0) _capture = args[i + 1];
            bool muted = Env.GetEnvironmentVariable("RACER_MUTE") == "1" || args.Contains("--mute");
            GD.Print($"display={DisplayServer.GetName()} audio={AudioServer.GetDriverName()} muted={muted}");
            string data = Env.GetEnvironmentVariable("RACER_DATA") ?? (OS.HasFeature("editor")
                ? Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "..", "data"))
                : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "..", "Resources", "data")));
            if ((_smoke || _capture != null) && string.IsNullOrEmpty(Env.GetEnvironmentVariable("RACER_SAVE_DIR")))
                throw new InvalidOperationException("Set RACER_SAVE_DIR to a scratch folder for scripted drives");
            var layout = GetNode<CityLayout>("City");
#if TOOLS
            if (args.Contains("--check-layout"))
            {
                layout.CheckRoundTrip(Env.GetEnvironmentVariable("RACER_SAVE_DIR") ?? throw new ArgumentException("Use a scratch folder"));
                SetProcess(false);
                GetTree().Quit();
                return;
            }
#endif
            SanDiegoMap.UseLayout(layout.ReadMap());
            int play = args.IndexOf("--play");
            string save = play < 0 ? Save.DefaultPath() : Path.Combine(args[play + 1], "scratch", "street.v1.json");
            _host = new Host(data, new Synth(), new Save(save));
            GetWindow().MinSize = new(800, 520);
            Layout();
            _host.Boot();
            if (args.Contains("--verify-save") && (!App.Save.Ok || App.Save.D.Credits != 3200 || App.Save.D.Street["1"].Place != 1))
                throw new InvalidDataException("Could not restore the winning career");
            _controls = new Controls(App);
            _controls.Bind(GetWindow());
            App.Ui.Exit = Quit;
            int tour = args.IndexOf("--tour");
            if (tour >= 0)
            {
                if (string.IsNullOrEmpty(Env.GetEnvironmentVariable("RACER_SAVE_DIR"))) throw new InvalidOperationException("Use a scratch save");
                _tour = new MenuTour(App, _controls, args[tour + 1]);
            }
            if (play >= 0) _play = new PlaySession(App, args[play + 1]);
            if (!_smoke && _play?.Physics != true)
            {
                _city = new City(this, data, layout);
                _traffic = layout.GetNode("Traffic").GetChildren().Cast<Path3D>().Select(path => new Traffic(path, layout.TrafficMetresPerSecond)).ToArray();
                _roadside = layout.GetNode("Cameras").GetChildren().Cast<Marker3D>().Select(m => m.Position).ToArray();
                _range = layout.CameraRange;
                _play?.Setup(_city);
                _effects = new RoadEffects(this);
                _camera = new Camera3D { Near = 0.2f, Far = 2500 };
                AddChild(_camera);
                _film = new Film(this);
                _hud = new Hud(this);
            }
            if (!muted || (_smoke && AudioServer.GetDriverName() == "Dummy")) _audio = new EngineSound(this, App.Audio);
            if (_race) App.Drive(Street.Races[0], null);
            else if (_smoke || _capture != null) App.DriveFreeRoam("gt_simulation_tsoon", new Place { X = 1236 * 7.5, Y = 1587 * 7.5, A = Math.PI / 2 });

        }
        catch (Exception ex) { Fail(ex); }
    }

    private void Layout()
    {
        var size = GetViewport().GetVisibleRect().Size;
        if (size.X > 0 && size.Y > 0 && (_host.W != size.X || _host.H != size.Y)) _host.Resize(size.X, size.Y, 1);
    }

    public override void _Input(InputEvent input) { if (_play == null) _controls?.Handle(input); }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut && _controls != null) { App.Ui.FocusLost(); _audio?.Pause(true); }
        if (what == NotificationApplicationFocusIn) _audio?.Pause(false);
    }

    public override void _Process(double delta)
    {
        try
        {
            Layout();
            if (_play != null)
            {
                if (App.Run != null && _play.Readback(GetViewport(), App.Run)) { Quit(); return; }
                _play.Input(App);
                App.Last = 0;
            }
            else _controls!.Poll();
            double dt = _smoke || _capture != null || _play != null ? 1.0 / 60 : delta;
            _host.Step(App.Last + dt, world: false, menus: _play?.Physics != true);
            if (App.Run != null && !App.IsLoading) _play?.Sample(App.Run, App.SimulationMs);
            _audio?.Fill();
            if (_host.UiChanged) _hud?.Update(_host.UiBitmap);
            if (App.IsLoading || App.Run is not { } run) return;
            if (_city != null)
            {
                GetViewport().Disable3D = App.Ui.CoversWorld;
                if (!App.Ui.CoversWorld) DrawWorld(run, dt);
            }
            if (_tour != null && _tour.Step(GetViewport())) Quit();
            if (_smoke || _capture != null) Verify(run);
        }
        catch (Exception ex) { Fail(ex); }
    }

    private void DrawWorld(Run run, double dt)
    {
        var c = run.Car;
        if (_current != run)
        {
            _player?.Body.QueueFree();
            var (mesh, model) = CarKit.Resolve(App.Meshes.Get(c.Spec.Id)!, CarModel.Get(c.Spec.Id, c.PaintIndex), App.R.PlayerLook?.Invoke(c.Spec.Id));
            _player = new Vehicle(this, mesh, model, 2048);
            foreach (var rival in _rivals) rival.Body.QueueFree();
            _rivals.Clear();
            foreach (var r in run.Rivals)
                _rivals.Add(new Vehicle(this, App.Meshes.Get(r.CarId)!, CarModel.Get(r.CarId, r.Paint), 1024));
            _current = run;
        }
        _player!.Place(c.X, c.Y, c.Z, c.A, c.Pitch - c.SlopePitch, c.Roll - c.SlopeRoll, c.WheelSpin, c.WheelSteer, c.Brk);
        _player.Body.Visible = c.Sink < .2;
        Span<double> spin = stackalloc double[4];
        for (int i = 0; i < run.Rivals.Count; i++)
        {
            var r = run.Rivals[i];
            var (pitch, roll) = App.World.SanDiego!.SlopeAt(r.X, r.Y, r.A);
            spin.Fill(r.WheelSpin);
            _rivals[i].Place(r.X, r.Y, 0, r.A, pitch, roll, spin, r.WheelSteer, 0);
        }
        foreach (var t in _traffic) t.Update(this, App.Meshes, App.State == GameState.Race ? dt : 0);
        _effects!.Update(run, App.R.P, App.State == GameState.Attract);
        _film!.Update(App.R.World3D.Film, c);
        _city!.Illuminate(_player.Body.Position, App.R.V.Quality > .5);
        var cam = App.R.World3D.Cam;
        if (App.State == GameState.Attract) cam.Update(App.World, run, App.R.Cam, dt, true, false, (int)_host.W, (int)_host.H);
        float limit = App.R.V.Quality > .5 ? 2304000 : 1300000;
        GetViewport().Scaling3DScale = Math.Min(1, MathF.Sqrt(limit / (_host.W * _host.H)));
        _camera!.Fov = (float)cam.FovYDeg;
        _camera.LookAtFromPosition(City.Ground(cam.EyeX, cam.EyeY, cam.EyeZ), City.Ground(cam.LookX, cam.LookY, cam.LookZ));
        float range = _range;
        foreach (var eye in _roadside)
        {
            Vector3 target = _player.Body.Position + Vector3.Up;
            float distance = target.DistanceTo(eye);
            if (distance >= range || new Vector2(eye.X - target.X, eye.Z - target.Z).Length() < .5f) continue;
            _camera.LookAtFromPosition(eye, target);
            range = distance;
        }
        _play?.View(_camera, _player.Body.Position, c);
    }

    private void Verify(Run run)
    {
        _frames++;
        if (_frames == 1) _controls!.Handle(new InputEventKey { PhysicalKeycode = Key.W, Pressed = true });
        if (_race)
        {
            if (run.Rivals.Count != 2 || run.Event == null) throw new InvalidDataException("Race grid missing");
            if (_smoke)
            {
                if (_frames < 230) return;
                if (run.State != RunState.Run || run.Car.Speed <= 0 || run.Rivals[0].Travel <= 24)
                    throw new InvalidDataException("Countdown did not start the race");
                // Exercise real gate transitions and banking without depending on an AI driver winning.
                for (int i = 0; i < run.Event.Gates!.Length; i++)
                {
                    run.Car.X = run.Target.X; run.Car.Y = run.Target.Y; run.Car.Lerp = false;
                    App.StepGame(Sim.Dt);
                }
                if (App.State != GameState.Results || !App.Save.D.Street.ContainsKey(run.Event.Id))
                    throw new InvalidDataException("Race result missing");
                GD.Print($"Results OK: {run.Gate} gates, {run.Rivals.Count} rivals");
            }
            else if (_frames < 32) return;
        }
        else
        {
            if (_frames < (_smoke ? 180 : 12)) return;
            if (run.Car.Speed <= 0 || !run.FreeRoam || App.Meshes.Get(run.Car.Spec.Id) == null) throw new InvalidDataException("Drive failed");
        }
        if (_capture != null)
        {
            using var image = GetViewport().GetTexture().GetImage();
            if (image == null || image.IsEmpty()) throw new IOException(_capture);
            var colors = new HashSet<Color>();
            for (int y = image.GetHeight() / 4; y < image.GetHeight() * 3 / 4; y += 13)
                for (int x = image.GetWidth() / 4; x < image.GetWidth() * 3 / 4; x += 13)
                    colors.Add(image.GetPixel(x, y));
            if (colors.Count < 64 || image.SavePng(_capture) != Error.Ok) throw new IOException("Empty or unwritable frame");
        }
        if (_smoke && _audio?.Submitted > 0 != true) throw new InvalidDataException("Audio stream rejected every block");
        GD.Print($"Drive OK: {_frames} frames, {run.Car.Spec.Id}, speed {run.Car.Speed:F2}");
        Quit();
    }

    private void Quit()
    {
        _audio?.Dispose(); _audio = null;
        SetProcess(false);
        GetTree().CreateTimer(.12).Timeout += () => GetTree().Quit();
    }

    private void Fail(Exception ex)
    {
        GD.PrintErr(ex.ToString());
        SetProcess(false);
        GetTree().Quit(1);
    }

    public override void _ExitTree() { _audio?.Dispose(); _play?.Dispose(); _host?.Dispose(); }
}
