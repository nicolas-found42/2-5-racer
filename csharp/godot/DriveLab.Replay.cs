using Godot;
using Racer.Core;

namespace RacerGodot;

public partial class DriveLab
{
    private bool _tuning, _playing, _typing;
    private int _knob, _angle;
    private double _playTicks;
    private string _note = "";
    private static readonly string[] Knobs = ["Power", "Tyre grip", "Springs", "Rebound", "Final drive", "Ride height"];
    private static readonly string[] Angles = ["Chase", "Side", "Overhead", "Front"];
    internal RecordedCar? Ghost => _trace.Last > 0 ? _trace.At(_trace.Last).Scene.Ghost : null;

    internal void RenderReplay(Fleet fleet, RaceView view, double delta)
    {
        if (_playing)
        {
            _playTicks += Math.Min(.1, delta) * 30;
            _held = Math.Min(_trace.Last, _held + (int)_playTicks);
            _playTicks %= 1;
            if (_held == _trace.Last) _playing = false;
        }
        ref readonly var scene = ref _trace.At(_held).Scene;
        view.Replay(true);
        var p = fleet.Replay(_app, scene);
        var f = new Vector3((float)Math.Cos(scene.Player.A), 0, (float)Math.Sin(scene.Player.A));
        var up = Vector3.Up;
        var offset = _angle switch
        {
            1 => f.Cross(up) * (_page == 0 ? 11 : 10) + up * 1.4f,
            2 => up * 13,
            3 => f * 7 + up * 1.9f,
            _ => -f * 7 + up * 2.3f
        };
        var at = p + up * .85f;
        _camera.LookAtFromPosition(p + offset, at, _angle == 2 ? f : up);
        if (_page != 0)
        {
            float depth = _camera.Position.DistanceTo(at);
            float shift = Width * depth * Mathf.Tan(Mathf.DegToRad(_camera.Fov * .5f)) / (Tall + 32);
            _camera.Position -= _camera.Basis.X * shift;
        }
    }

    private void ReplayLabel()
    {
        int left = _page == 0 ? Rail + 8 : Width + 8;
        int width = Math.Min(388, Wide - left - (_page == 0 ? Rail + 8 : 0));
        Rect(left, 48, width, 49, Panel);
        string line = _typing ? $"Note   {_note}_ " : $"C   {Angles[_angle]}     Space   {(_playing ? "Pause" : "Play")}  ¼×     F2   Note";
        Text(left + 8, 67, line, Mint, 13, width - 16);
        ref readonly var s = ref _trace.At(_held);
        string detail = _typing ? "Enter saves note and trace   ·   Esc cancels" :
            s.Trial is { } t ? Gap(t) : Explain(s) ?? $"Replay   ·   {s.SpeedKmh:0.0} km/h   ·   {s.Surface}";
        Text(left + 8, 87, detail, Paper, 13, width - 16);
    }

    private static string Gap(Comparison t) =>
        $"Driving {(t.DrivingB ? "B" : "A")}    ·    {t.GapM:0.00} m apart    ·    {t.DeltaKmh:+0.0;-0.0;0} km/h";

    private bool LabTools(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true } k) return (_tuning || _editingCamera) && input is InputEventMouseButton;
        var key = k.PhysicalKeycode;
        if (_typing)
        {
            if (key == Key.Escape) { _typing = false; _note = ""; }
            else if (key is Key.Enter or Key.KpEnter) { _typing = false; SaveTrace(); _note = ""; }
            else if (key == Key.Backspace && _note.Length > 0) _note = _note[..^1];
            else if (k.Unicode is >= 32 and < 65535 && _note.Length < 120) _note += (char)k.Unicode;
            return true;
        }
        if (Reviewing && key is Key.Space or Key.C or Key.F2)
        {
            if (k.Echo) return true;
            if (key == Key.C) _angle = Wrap(_angle + 1, Angles.Length);
            if (key == Key.F2) { _typing = true; _playing = false; }
            if (key == Key.Space)
            {
                if (_held == _trace.Last) Hold(_trace.First);
                _playing = !_playing;
                _playTicks = 0;
                _saved = null;
            }
            return true;
        }
        if (CameraKey(k)) return true;
        if (key == Key.F5)
        {
            if (!k.Echo) { ResumeDrive(); _open = true; _free = _search = false; _tuning = !_tuning; }
            return true;
        }
        if (!_tuning) return false;
        if (key == Key.Escape) { _tuning = false; return true; }
        if (key is Key.Tab or Key.F3 or Key.F4 or Key.F6 or Key.F7) { _tuning = false; return false; }
        var trial = _trace.Trials;
        if (key is Key.Up or Key.Down) _knob = Wrap(_knob + (key == Key.Up ? -1 : 1), Knobs.Length);
        else if (!Run.FreeRoam) return key is Key.Enter or Key.Left or Key.Right;
        else if (key is Key.Right or Key.Left)
        {
            var b = trial.B;
            double Change(double v) => Math.Clamp(v + (key == Key.Right ? .02 : -.02), .7, 1.3);
            trial.B = _knob switch
            {
                0 => b with { Power = Change(b.Power) },
                1 => b with { Grip = Change(b.Grip) },
                2 => b with { Spring = Change(b.Spring) },
                3 => b with { Rebound = Change(b.Rebound) },
                4 => b with { FinalDriveScale = Change(b.FinalDriveScale) },
                _ => b with { RideOffsetM = Math.Clamp(b.RideOffsetM + (key == Key.Right ? .005 : -.005), -.04, .045) }
            };
            trial.Active = true;
        }
        else if (key == Key.Enter) { if (!k.Echo) { trial.Active = true; trial.DrivingB = !trial.DrivingB; } }
        else if (key == Key.Backspace) { trial.B = Dynamics.Standard; trial.Active = trial.DrivingB = false; }
        else return false;
        return true;
    }

    private void TunePanel()
    {
        var trial = _trace.Trials;
        var b = trial.B;
        Rect(0, 0, 320, 411, Panel);
        Rect(0, 0, 320, 3, Gold);
        Text(16, 36, "Setup comparison", Paper, 21);
        Text(16, 60, Run.FreeRoam ? "A   Stock     /     B   Experiment" : "Switch to Free Roam to compare", Mint);
        ReadOnlySpan<double> values = [b.Power, b.Grip, b.Spring, b.Rebound, b.FinalDriveScale, 128 + b.RideOffsetM * 1000];
        for (int i = 0; i < Knobs.Length; i++)
        {
            int y = 77 + i * 33;
            Rect(12, y, 296, 30, i == _knob ? Gold : Slate);
            var ink = i == _knob ? Ink : Paper;
            Text(24, y + 22, Knobs[i], ink);
            Right(294, y + 22, i == 5 ? $"‹    {values[i]:0} mm    ›" : $"‹    {values[i] * 100:0}%    ›", ink, 110, 14);
        }
        string status = _trace.Last > 0 && _trace.At(_trace.Last).Trial is { } t ? Gap(t) : "Adjust B to start a comparison";
        Text(16, 289, status, Mint);
        Text(16, 312, "Mint ghost follows identical inputs", Muted);
        Text(16, 342, "↑ ↓  Select      ← →  Adjust B", Paper);
        Text(16, 366, "Enter   Swap A / B     Backspace   Reset", Paper, 13);
        Text(16, 393, "F5   Close        F6   Review", Gold);
    }
}
