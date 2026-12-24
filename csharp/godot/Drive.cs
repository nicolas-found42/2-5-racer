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
    private Camera3D? _camera;
    private Vehicle? _player;
    private Hud? _hud;
    private Run? _current;

    private int _frames;
    private string? _capture;
    private bool _smoke;

    public override void _Ready()
    {
        try
        {
            var args = OS.GetCmdlineUserArgs().ToList();
            _smoke = args.Contains("--smoke");
            if (args.IndexOf("--capture") is int i && i >= 0) _capture = args[i + 1];
            bool muted = Env.GetEnvironmentVariable("RACER_MUTE") == "1" || args.Contains("--mute");
            GD.Print($"display={DisplayServer.GetName()} audio={AudioServer.GetDriverName()} muted={muted}");
            string data = Env.GetEnvironmentVariable("RACER_DATA") ?? (OS.HasFeature("editor")
                ? Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "..", "data"))
                : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "..", "Resources", "data")));
            _host = new Host(data, new Synth(), new Save(Save.DefaultPath()));
            GetWindow().MinSize = new(800, 520);
            Layout();
            _host.Boot();
            _controls = new Controls(App);
            if (!_smoke)
            {
                _city = new City(this, data);
                _camera = new Camera3D { Near = 0.2f, Far = 2500 };
                AddChild(_camera);
                _hud = new Hud(this);
            }
            if (!muted || (_smoke && AudioServer.GetDriverName() == "Dummy")) _audio = new EngineSound(this, App.Audio);
            App.DriveFreeRoam("gt_simulation_tsoon", new Place { X = 1236 * 7.5, Y = 1587 * 7.5, A = Math.PI / 2 });

        }
        catch (Exception ex) { Fail(ex); }
    }

    private void Layout()
    {
        var size = GetViewport().GetVisibleRect().Size;
        if (size.X > 0 && size.Y > 0 && (_host.W != size.X || _host.H != size.Y)) _host.Resize(size.X, size.Y, 1);
    }

    public override void _Input(InputEvent input) => _controls?.Handle(input);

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
            _controls!.Poll();
            double dt = _smoke || _capture != null ? 1.0 / 60 : delta;
            _host.Step(App.Last + dt, world: false);
            _audio?.Fill();
            if (_host.UiChanged) _hud?.Update(_host.UiBitmap);
            if (App.IsLoading || App.Run is not { } run) return;
            if (_city != null) DrawWorld(run);
            if (_smoke || _capture != null) Verify(run);
        }
        catch (Exception ex) { Fail(ex); }
    }

    private void DrawWorld(Run run)
    {
        var c = run.Car;
        if (_current != run)
        {
            _player?.Body.QueueFree();
            _player = new Vehicle(this, App.Meshes.Get(c.Spec.Id)!, CarModel.Get(c.Spec.Id, c.PaintIndex), 2048);
            _current = run;
        }
        _player!.Place(c.X, c.Y, c.Z, c.A, c.Pitch - c.SlopePitch, c.Roll - c.SlopeRoll, c.WheelSpin, c.WheelSteer, c.Brk);
        _city!.Illuminate(_player.Body.Position);
        var cam = App.R.World3D.Cam;
        _camera!.Fov = (float)cam.FovYDeg;
        _camera.LookAtFromPosition(City.Ground(cam.EyeX, cam.EyeY, cam.EyeZ), City.Ground(cam.LookX, cam.LookY, cam.LookZ));
    }

    private void Verify(Run run)
    {
        _frames++;
        if (_frames == 1) _controls!.Handle(new InputEventKey { PhysicalKeycode = Key.W, Pressed = true });
        if (_frames < (_smoke ? 180 : 12)) return;
        if (run.Car.Speed <= 0 || !run.FreeRoam || App.Meshes.Get(run.Car.Spec.Id) == null) throw new InvalidDataException("Drive failed");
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

    public override void _ExitTree() { _audio?.Dispose(); _host?.Dispose(); }
}
