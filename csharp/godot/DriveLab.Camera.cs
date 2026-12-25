using System.Text.Json;
using Godot;
using Racer.Core;
using Racer.Game.App;
using Racer.Game.Render.World3D;

namespace RacerGodot;

public partial class DriveLab
{
    private bool _editingCamera;
    private int _cameraRow, _preset;
    private string _saveHint = "";
    private static readonly string[] Fields = ["Profile", "Height offset", "Distance offset", "Stiffness", "Rotation", "Field of view", "Speed response"];
    private static readonly (string Name, FollowProfile Values)[] Presets =
    [
        ("Street", new()), ("Apex", new(-.2, -.8, 1.4, .85, 49, .8)),
        ("Drift", new(.5, 1, 1.1, 1.4, 52, .7)), ("Steady", new(.4, .5, .9, .35, 46, 0))
    ];

    internal static void LoadCamera(GameApp app, string dir)
    {
        string path = Path.Combine(dir, "camera.json");
        try
        {
            if (File.Exists(path) && JsonSerializer.Deserialize<FollowProfile>(File.ReadAllText(path)) is { } p)
                app.R.World3D.Cam.Profile = p.Bounded();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        { GD.PushWarning($"Could not read chase profile: {e.Message}"); }
    }

    private bool CameraKey(InputEventKey key)
    {
        var k = key.PhysicalKeycode;
        if (k == Key.F10)
        {
            if (!key.Echo)
            {
                ResumeDrive();
                _editingCamera = !_editingCamera;
                _open = true;
                _free = _search = _tuning = false;
                _saveHint = "";
            }
            return true;
        }
        if (!_editingCamera) return false;
        var cam = _app.R.World3D.Cam;
        if (k is Key.F3 or Key.F4 or Key.F5 or Key.F6 or Key.F7 or Key.Tab or Key.Escape)
        {
            _editingCamera = false;
            return k == Key.Escape;
        }
        if (k is Key.Up or Key.Down) _cameraRow = Wrap(_cameraRow + (k == Key.Down ? 1 : -1), Fields.Length);
        else if (k is Key.Right or Key.Left or Key.Backspace)
        {
            int d = k == Key.Right ? 1 : -1;
            var p = cam.Profile;
            if (k == Key.Backspace) { _preset = 0; cam.Profile = new(); }
            else if (_cameraRow == 0)
            {
                _preset = Wrap(_preset + d, Presets.Length);
                cam.Profile = Presets[_preset].Values;
            }
            else cam.Profile = (_cameraRow switch
            {
                1 => p with { Height = p.Height + d * .1 },
                2 => p with { Distance = p.Distance + d * .1 },
                3 => p with { Stiffness = p.Stiffness + d * .1 },
                4 => p with { Rotation = p.Rotation + d * .1 },
                5 => p with { Fov = p.Fov + d },
                _ => p with { Speed = p.Speed + d * .1 }
            }).Bounded();
            _saveHint = "Preview   ·   Enter saves for normal play";
        }
        else if (k == Key.Enter)
        {
            if (key.Echo) return true;
            try
            {
                string dir = _captureDir ?? Path.GetDirectoryName(Save.DefaultPath())!;
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "camera.json");
                File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(cam.Profile));
                File.Move(file + ".tmp", file, true);
                _saveHint = "Saved as your default chase camera";
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { _saveHint = "Could not save · check file permissions"; }
        }
        else return false;
        return true;
    }

    private void CameraPanel()
    {
        var p = _app.R.World3D.Cam.Profile;
        string[] values = [Array.Find(Presets, x => x.Values == p).Name ?? "Custom", $"{p.Height:+0.0;-0.0;0} m",
            $"{p.Distance:+0.0;-0.0;0} m", $"{p.Stiffness:0.0}×", $"{p.Rotation:0.0}×", $"{p.Fov:0}°", $"{p.Speed:P0}"];
        Rect(0, 0, 300, 406, Panel);
        Rect(0, 0, 300, 3, Gold);
        Text(16, 35, "Chase camera", Paper, 21);
        Text(16, 60, $"Live view   ·   {_camera.Fov:0.0}°   ·   {Run.Car.Speed * .48:0} km/h", Mint);
        for (int i = 0; i < Fields.Length; i++)
        {
            int y = 76 + 35 * i;
            Rect(12, y, 276, 31, i == _cameraRow ? Gold : Slate);
            var ink = i == _cameraRow ? Ink : Paper;
            Text(23, y + 21, Fields[i], ink);
            Right(276, y + 21, $"‹    {values[i]}    ›", ink, 112);
        }
        Text(16, 345, _saveHint == "" ? "Enter   Save as default" : _saveHint, Mint, 13);
        Text(16, 367, "↑ ↓   Select       ← →   Adjust", Paper, 13);
        Text(16, 389, "Backspace   Reset        F10   Close", Gold, 13);
    }
}
