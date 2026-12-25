using Godot;
using Racer.Core;
using Racer.Game.App;

namespace RacerGodot;

/// <summary>Session-local tools. The host selects a temporary save before booting this mode.</summary>
public partial class DriveLab : Control
{
    private string? _captureDir;
    private GameApp _app = null!;
    private Atmosphere _sky = null!;
    private Camera3D _camera = null!;
    private Place[] _places = [];
    private CarSpec[] _cars = [];
    private int _tab, _row, _car, _place, _race, _rate, _weather;
    private float _hour, _exposure;
    private bool _open = true, _free, _collision, _forces, _search;
    private string _query = "";
    private Vector3 _eye, _angles, _player;
    private double _fps, _ms, _clock;
    private int _samples;
    private bool _found;
    private static readonly double[] Rates = [1, .5, .25, .1];
    private static readonly string[] Weather = ["clear", "haze", "fog"];
    private static readonly string[] Tabs = ["Drive", "Scene", "Telemetry"];
    private static readonly Color Ink = new("10161e"), Slate = new("222d3c"), Muted = new("b6c4d5"),
        Gold = new("ffcf42"), Mint = new("58e2bb"), Paper = new("f6f8fb");

    internal bool PanelOpen => Live && _open;
    public double Rate => _app.State == GameState.Race ? Rates[_rate] : 1;
    private int Rows => _tab == 0 ? 4 : 5;
    private Run Run => _app.Run!;
    private bool Live => _app.State == GameState.Race && Run != null;

    internal void Setup(GameApp app, CityLayout layout, Atmosphere sky, Camera3D camera, DriveTrace trace, string? captureDir)
    {
        _trace = trace;
        _captureDir = captureDir;
        _exportRoot = captureDir ?? (OS.HasFeature("editor")
            ? Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "..", "artifacts", "telemetry"))
            : ProjectSettings.GlobalizePath("user://telemetry"));
        _trace.StartRecording(_exportRoot);
        GD.Print($"Drive Lab recording under {_exportRoot}");
        _app = app; _sky = sky; _camera = camera;
        _hour = layout.Hour; _weather = (int)layout.Weather; _exposure = layout.Exposure;
        _cars = Catalog.Cars.OrderBy(c => c.Name).ToArray();
        _car = Array.FindIndex(_cars, c => c.Id == app.Save.D.Car);
        _places = [.. SanDiegoMap.Current.Spawns, .. Street.Shops, .. Street.Races,
            .. Street.Races.SelectMany((r, i) => r.Gates!.Select((p, j) => new Place
            {
                Name = $"Race {i + 1} · Gate {j + 1}", X = p.X, Y = p.Y,
                A = Street.Angle(j == 0 ? r.X : r.Gates![j - 1].X, j == 0 ? r.Y : r.Gates![j - 1].Y, p.X, p.Y)
            }))];
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private void Tab(int index) { ResumeDrive(); _tab = index; _row = 0; _search = false; }
    private static int Wrap(int n, int count) => (n % count + count) % count;

    private void Adjust(int direction)
    {
        switch (_tab, _row)
        {
            case (0, 0): _car = Wrap(_car + direction, _cars.Length); break;
            case (0, 1): _place = Wrap(_place + direction, _places.Length); break;
            case (0, 2): _race = Wrap(_race + direction, Street.Races.Length); break;
            case (0, 3): _rate = Wrap(_rate + direction, Rates.Length); break;
            case (1, 0):
                _free = !_free;
                _eye = _camera.Position; _angles = _camera.Rotation;
                _app.Keys.ReleaseAll();
                break;
            case (1, 1): _hour = (_hour + direction + 24) % 24; break;
            case (1, 2): _weather = Wrap(_weather + direction, Weather.Length); break;
            case (1, 3): _exposure = Math.Clamp(_exposure + direction * .1f, .4f, 3); break;
            case (1, 4): _app.R.V.Quality = _app.R.V.Quality > .5 ? 0 : 1; break;
        }
        if (_tab == 1) _sky.SetSky(_hour, Weather[_weather], _exposure);
    }

    private void Apply()
    {
        if (_tab != 0 || _row == 3) { Adjust(1); return; }
        var c = Run.Car;
        _app.Keys.ReleaseAll();
        _free = false;
        if (_row == 0) _app.DriveFreeRoam(_cars[_car].Id, new Place { X = c.X, Y = c.Y, A = c.A });
        if (_row == 1) _app.DriveFreeRoam(c.Spec.Id, _places[_place]);
        if (_row == 2)
        {
            _app.Save.D.Car = c.Spec.Id;
            _app.Save.D.Owned[c.Spec.Id] = 1;
            _app.Drive(Street.Races[_race], null);
        }
    }

    public bool Handle(InputEvent input)
    {
        if (!Live) { ResumeDrive(); return false; }
        if (LabTools(input)) return true;
        if (input is InputEventKey { Pressed: true, PhysicalKeycode: Key.F8 } mark)
        {
            if (!mark.Echo && !Reviewing) Mark();
            return true;
        }
        if (input is InputEventKey { Pressed: true, PhysicalKeycode: Key.F6 or Key.F7 } shortcut)
        {
            if (!shortcut.Echo && _trace.Last > 0)
            {
                _open = true;
                if (_tab != 2) Tab(2);
                if (shortcut.PhysicalKeycode == Key.F7) SaveTrace();
                else if (Reviewing) ResumeDrive();
                else Hold(_trace.Last);
            }
            return true;
        }
        if (_open && _tab == 2 && TelemetryInput(input)) return true;
        if (input is InputEventKey key && key.Pressed)
        {
            var code = key.PhysicalKeycode;
            if (code == Key.F3)
            {
                if (!key.Echo) { ResumeDrive(); _open = !_open; _search = false; }
                return true;
            }
            if (_open && _search)
            {
                if (code == Key.Escape) _search = false;
                else if (code is Key.Enter or Key.KpEnter) { if (_found) { _search = false; Apply(); } }
                else
                {
                    if (code == Key.Backspace && _query.Length > 0) _query = _query[..^1];
                    else if (key.Unicode is >= 32 and < 127 && _query.Length < 30) _query += (char)key.Unicode;
                    int match = Array.FindIndex(_cars, c => c.Name.Contains(_query, StringComparison.OrdinalIgnoreCase) || c.Id.Contains(_query, StringComparison.OrdinalIgnoreCase));
                    _found = match >= 0;
                    if (_found) _car = match;
                }
                return true;
            }
            if (_open)
            {
                switch (code)
                {
                    case Key.Tab: if (!key.Echo) Tab((_tab + 1) % 3); return true;
                    case Key.Up: _row = Wrap(_row - 1, Rows); return true;
                    case Key.Down: _row = Wrap(_row + 1, Rows); return true;
                    case Key.Left: Adjust(-1); return true;
                    case Key.Right: Adjust(1); return true;
                    case Key.Enter or Key.KpEnter: if (!key.Echo) Apply(); return true;
                    case Key.Slash: Tab(0); _app.Keys.ReleaseAll(); _search = true; _found = true; _query = ""; return true;
                }
            }
            if (code == Key.F4)
            {
                if (!key.Echo) { Tab(1); Adjust(1); }
                return true;
            }
        }
        if (_free && input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Right))
        {
            _angles.Y -= motion.Relative.X * .004f;
            _angles.X = Math.Clamp(_angles.X - motion.Relative.Y * .004f, -1.52f, 1.52f);
            return true;
        }
        if (_open && input is InputEventMouseButton button && button.Pressed && button.ButtonIndex == MouseButton.Left)
        {
            int x = (int)button.Position.X - 16, y = (int)button.Position.Y - 16;
            if (x >= 0 && x < Width && y is >= 0 and < 478)
            {
                _search = false;
                if (y is >= 58 and < 94) Tab(x * 3 / Width);
                if (y >= 104 && y < 104 + Rows * 40)
                {
                    _row = (y - 104) / 40;
                    if (x < 32 || x >= Width - 32) Adjust(x < 32 ? -1 : 1);
                    else Apply();
                }
                return true;
            }
        }
        return _free && input is InputEventKey { PhysicalKeycode: Key.W or Key.A or Key.S or Key.D or Key.Q or Key.E };
    }

    internal void Tick(double dt, Vector3 player)
    {
        _player = player;
        Visible = Live && (_open || _forces || _collision || Notice);
        if (!Live) { ResumeDrive(); _search = false; _free = false; return; }
        double now = GameApp.Now();
        if (now - _clock > 1 || _clock == 0) { _clock = now; _samples = 0; }
        else if (++_samples >= 12)
        {
            _fps = _samples / (now - _clock);
            _clock = now;
            _samples = 0;
        }
        _ms = _ms * .9 + _app.SimulationMs * .1;
        if (_free)
        {
            static float Held(Key key) => Godot.Input.IsPhysicalKeyPressed(key) ? 1 : 0;
            var basis = Basis.FromEuler(_angles);
            var move = basis.X * (Held(Key.D) - Held(Key.A)) + basis.Z * (Held(Key.S) - Held(Key.W)) + Vector3.Up * (Held(Key.E) - Held(Key.Q));
            if (!_search) _eye += move * (float)dt * (Held(Key.Shift) > 0 ? 50 : 12);
            _camera.Transform = new Transform3D(basis, _eye);
        }
        if (Visible) QueueRedraw();
    }

    private int Width => _tab == 2 ? 348 : 302;
    private void Rect(float x, float y, float w, float h, Color color) => DrawRect(new Rect2(16 + x, 16 + y, w, h), color);
    private void Text(float x, float y, string text, Color color, int size = 14, float width = -1, HorizontalAlignment align = HorizontalAlignment.Left)
        => DrawString(ThemeDB.FallbackFont, new Vector2(16 + x, 16 + y), text, align, width, size, color);

    private string Row(int i) => (_tab, i) switch
    {
        (0, 0) => _search && !_found ? "No match" : _cars[_car].Name,
        (0, 1) => "Go to   ·   " + _places[_place].Name,
        (0, 2) => "Race   ·   " + Street.Races[_race].Name,
        (0, 3) => $"Time scale   ·   {Rate:0.##}×",
        (1, 0) => _free ? "Camera   ·   Free flight" : "Camera   ·   Follow",
        (1, 1) => $"Time of day   ·   {(int)_hour:00}:{(int)(_hour % 1 * 60):00}",
        (1, 2) => "Weather   ·   " + Weather[_weather].ToUpperInvariant(),
        (1, 3) => $"Exposure   ·   {_exposure:0.00}",
        _ => "Graphics   ·   " + (_app.R.V.Quality > .5 ? "High" : "Low")
    };

    public override void _Draw()
    {
        if (!Live) return;
        var c = Run.Car;
        if ((_forces || _collision) && !InHistory) DebugGeometry.Draw(this, _camera, c, _player, _forces, _collision);
        if (Notice && !Reviewing) DrawNotice();
        if (Reviewing) ReplayLabel();
        if (!_open) return;
        if (_editingCamera) { CameraPanel(); return; }
        if (_tuning) { TunePanel(); return; }
        if (_tab == 2 && _page == 0) { Dashboard(); return; }
        Rect(0, 0, Width, _tab == 2 ? PanelHeight : 478, new Color("0d141df7"));
        Rect(0, 0, Width, 3, Gold);
        for (int i = 0; i < 3; i++) DrawLine(new(32 + 7 * i, 54), new(40 + 7 * i, 36), Gold, 4, true);
        Text(48, 37, "Drive Lab", Paper, 21);
        DrawCircle(new(Width - 74, 48), 4, Mint);
        Text(Width - 80, 36, "SANDBOX", Mint, 12);
        Rect(0, 58, Width, 36, Slate);
        for (int i = 0; i < 3; i++)
        {
            Text(Width * i / 3, 81, Tabs[i], i == _tab ? Gold : Muted, 14, Width / 3, HorizontalAlignment.Center);
            if (i == _tab) Rect(i * Width / 3 + 10, 91, Width / 3 - 20, 3, Gold);
        }
        if (_tab == 2) { DrawTelemetry(); return; }
        for (int i = 0; i < Rows; i++)
        {
            int y = 104 + 40 * i;
            Rect(10, y, Width - 20, 36, i == _row ? Gold : Slate);
            Color color = i == _row ? Ink : Paper;
            Text(17, y + 24, "‹", color, 19);
            Text(Width - 26, y + 24, "›", color, 19);
            Text(32, y + 23, Row(i), color, 14, Width - 64, HorizontalAlignment.Center);
        }
        if (_tab == 0)
        {
            Text(16, 288, _search ? $"Search   {_query}_" : "/   Find a car by name or ID", _search ? Gold : Mint, 14, Width - 32);
            Text(16, 311, "Enter   Apply        F10   Chase camera", Muted);
            Text(16, 332, "F5 Tune   F6 Review   F7 Save   F8 Mark", Mint, 12);
        }
        else Text(16, 325, _free ? "WASD · Q/E lift · Right drag to look" : "F4   Switch to free camera", Mint);
        Text(16, 357, c.Spec.Name, Paper, 16, Width - 32);
        Text(16, 382, $"{c.Speed * 3.6 / CityPlan.UnitsPerMetre:0} km/h    ·    {c.EngineRpm:0} rpm    ·    Gear {c.Gear}", Muted);
        Text(16, 405, $"X  {c.X / CityPlan.UnitsPerMetre:0.0} m      Z  {c.Y / CityPlan.UnitsPerMetre:0.0} m", Muted);
        Rect(14, 416, Width - 28, 1, Slate);
        Text(16, 439, $"{_fps:0} fps    ·    {_ms:0.00} ms sim    ·    {Run.Hits} hits", Mint, 13);
        Text(16, 463, "Tab   Page       ← →   Change       F3   Hide", Muted, 13);
    }
}
