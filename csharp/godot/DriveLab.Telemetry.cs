using Godot;
using Racer.Core;

namespace RacerGodot;

public partial class DriveLab
{
    private DriveTrace _trace = null!;
    private string _exportRoot = "";
    private int _held, _page;
    private int Detail => _page - 1;
    private bool _dragging;
    private string? _saved;
    private bool _saveFailed;
    private static readonly string[] Pages = ["Live", "Motion", "Power", "Tyres", "Forces", "Run", "Frame"];
    private int PanelHeight => Math.Clamp((int)GetViewportRect().Size.Y - 32, 488, 646);
    private const int GraphTop = 355;
    private int GraphBottom => PanelHeight - (PanelHeight >= 566 ? 164 : 96);
    internal bool Reviewing => Live && _held > 0;
    internal int SelectedTick => Reviewing ? _held : _trace.Last;
    internal string? SavedPath => _saved;
    private bool InHistory => Reviewing && _held != _trace.Last;

    private double _lastFrame;

    internal LabFrame FrameContext()
    {
        double now = Racer.Game.App.GameApp.Now();
        double? ms = _lastFrame > 0 ? (now - _lastFrame) * 1000 : null;
        _lastFrame = Live ? now : 0;
        return new LabFrame(ms, _app.SimulationMs, Rate, _hour, Weather[_weather], _exposure,
            _app.R.V.Quality > .5, _free,
            (int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame),
            (int)Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame),
            Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576.0);
    }

    private void ResumeDrive()
    {
        if (_held > 0) _lastFrame = 0;
        _playing = _typing = false;
        _note = "";
        _held = 0;
        _dragging = _saveFailed = false;
        _saved = null;
    }

    private void Hold(int tick)
    {
        if (_trace.Last == 0) return;
        if (!Reviewing) _app.Keys.ReleaseAll();
        _playing = false;
        _held = Math.Clamp(tick, _trace.First, _trace.Last);
        _saved = null;
        _saveFailed = false;
    }

    private void SaveTrace()
    {
        if (_trace.Last == 0) return;
        Hold(SelectedTick);
        try
        {
            _saved = _trace.Export(_exportRoot, SelectedTick);
            if (_note.Length > 0)
                File.WriteAllText(Path.Combine(_saved, "note.txt"), $"Tick {SelectedTick}  {_note}");
            GD.Print($"Telemetry saved to {_saved}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _saved = null;
            _saveFailed = true;
            GD.PrintErr($"Cannot write telemetry to {_exportRoot}: {ex.Message}");
        }
    }

    private void SeekEvent(int direction)
    {
        for (int i = SelectedTick + direction; i >= _trace.First && i <= _trace.Last; i += direction)
            if (_trace.At(i).Events != DriveEvent.None) { Hold(i); return; }
    }

    private void Scrub(float x)
    {
        float f = Math.Clamp(_page == 0 ? (x - 94) / PlotWidth : (x - 14) / (Width - 28), 0, 1);
        Hold(_trace.First + (int)Math.Round(f * (_trace.Last - _trace.First)));
    }

    private bool TelemetryInput(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true } key)
        {
            switch (key.PhysicalKeycode)
            {
                case Key.Up: _page = Wrap(_page - 1, Pages.Length); return true;
                case Key.Down: _page = Wrap(_page + 1, Pages.Length); return true;
                case Key.Left: Hold(SelectedTick - (key.ShiftPressed ? 30 : 1)); return true;
                case Key.Right: Hold(SelectedTick + (key.ShiftPressed ? 30 : 1)); return true;
                case Key.Home: Hold(_trace.First); return true;
                case Key.End: Hold(_trace.Last); return true;
                case Key.Pageup: SeekEvent(-1); return true;
                case Key.Pagedown: SeekEvent(1); return true;
                case Key.V: if (!key.Echo) _forces = !_forces; return true;
                case Key.B: if (!key.Echo) _collision = !_collision; return true;
                case Key.Enter or Key.KpEnter:
                    if (!key.Echo) { if (Reviewing) ResumeDrive(); else Hold(_trace.Last); }
                    return true;
                case Key.Escape when Reviewing: ResumeDrive(); return true;
                case Key.F3 or Key.F4 or Key.Tab or Key.Slash: return false;
            }
        }
        if (input is InputEventMouseMotion move && _dragging)
        {
            if (move.ButtonMask.HasFlag(MouseButtonMask.Left)) Scrub(move.Position.X - 16);
            else _dragging = false;
            return true;
        }
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            if (!button.Pressed) { _dragging = false; return true; }
            int x = (int)button.Position.X - 16, y = (int)button.Position.Y - 16;
            if (_page == 0)
            {
                if (x < 0 || x >= Wide) return true;
                if (y is >= 0 and <= 38)
                {
                    if (x < 109) Tab(0);
                    else if (x < 164) OS.ShellOpen(_exportRoot);
                    else _page = Math.Min((x - 164) / ((Wide - 172) / Pages.Length), Pages.Length - 1);
                }
                else if (y >= Strip && y < Strip + 33)
                {
                    int pos = x - DeckStart;
                    if (pos < 0) { if (_saved != null && x > 180) OS.ShellOpen(_saved); }
                    else if (pos < 98) SeekEvent(pos < 48 ? -1 : 1);
                    else if (pos < 186) { if (Reviewing) ResumeDrive(); else Hold(_trace.Last); }
                    else if (pos < 257) SaveTrace();
                    else if (Reviewing) Hold(_trace.Last);
                    else Mark();
                }
                else if (y >= Strip + 33 && y < Tall - 19) { _dragging = true; Scrub(x); }
                return true;
            }
            if (x >= 0 && x < Width && y >= 0 && y < PanelHeight)
            {
                if (y is >= 58 and < 94) { Tab(x * 3 / Width); return true; }
                if (y is >= 98 and < 130)
                {
                    if (x >= 257) SaveTrace();
                    else if (x >= 163) { if (Reviewing) ResumeDrive(); else Hold(_trace.Last); }
                }
                else if (y is >= 132 and < 163) _page = x * Pages.Length / Width;
                else if (y >= GraphTop && y <= GraphBottom) { _dragging = true; Scrub(x); }
                else if (y >= PanelHeight - 93 && y < PanelHeight - 66 && _saved != null) OS.ShellOpen(_saved);
                else if (y >= PanelHeight - 64 && y < PanelHeight - 34)
                {
                    if (x < 108) _forces = !_forces;
                    else if (x < 224) _collision = !_collision;
                    else SeekEvent(x < 279 ? -1 : 1);
                }
                return true;
            }
        }
        return Reviewing;
    }

    private static readonly Color Coral = new("ff9578"), Blue = new("76c5ff");
    private readonly Vector2[] _line = new Vector2[DriveTrace.Capacity];

    private void Right(int x, int y, string label, Color color, int width, int size = 13)
        => Text(x - width, y, label, color, size, width, HorizontalAlignment.Right);

    private void Chip(int x, int y, int width, string label, bool active = false)
    {
        Rect(x, y, width, 26, active ? Gold : Slate);
        Text(x, y + 18, label, active ? Ink : Paper, 13, width, HorizontalAlignment.Center);
    }

    private void DrawTelemetry()
    {
        if (_trace.Last == 0) { Text(14, 124, "Waiting for the first physics step", Muted); return; }
        ref readonly var s = ref _trace.At(SelectedTick);
        int h = PanelHeight;
        Text(14, 119, Reviewing ? "HOLD" : "LIVE", Reviewing ? Gold : Mint, 13);
        Text(58, 119, $"#{s.Tick}", Paper, 12, 53);
        Right(160, 119, $"{s.Seconds:0.00}s", Muted, 58, 12);
        Chip(166, 101, 88, Reviewing ? "F6  Resume" : "F6  Pause", Reviewing);
        Chip(259, 101, 75, "F7  Save");
        for (int i = 0; i < Pages.Length; i++)
        {
            int x = i * Width / Pages.Length;
            if (i == _page) Chip(x, 133, Width / Pages.Length, Pages[i], true);
            else Text(x, 151, Pages[i], Muted, 12, Width / Pages.Length, HorizontalAlignment.Center);
        }

        if (!s.Solved && Detail < 4)
        {
            Text(14, 203, s.State == RunState.Count ? $"Countdown   {s.CountdownS:0.00} s" : "Starting", Gold, 21);
            Text(14, 231, "Waiting for the wheels to start turning", Muted);
            Text(14, 264, $"Throttle request   {s.Input.Throttle * 100:0}%", Mint);
        }
        else switch (Detail)
            {
                case 0: Motion(s); break;
                case 1: Power(s); break;
                case 2: Wheels(s, false); break;
                case 3: Wheels(s, true); break;
                case 4: Session(s); break;
                case 5: FrameDetails(s); break;
            }
        Timeline(s);
        if (h >= 566) Context(s, h - 146);
        if (_saved != null) Text(14, h - 74, "Saved snapshot + trace    ·    Open folder  ↗", Mint);
        else if (_saveFailed) Text(14, h - 74, "Save failed   ·   See log for file details", Coral);
        else EventLabel(s.Tick, h - 74);

        Chip(14, h - 62, 92, "V  Vectors", _forces);
        Chip(111, h - 62, 110, "B  Collisions", _collision);
        Chip(226, h - 62, 51, "‹  Prev");
        Chip(282, h - 62, 52, "Next  ›");
        if (Reviewing)
        {
            Text(14, h - 13, "← →  Step     ↑ ↓  Page", Muted, 13);
            Right(334, h - 13, InHistory ? $"History   −{(_trace.Last - s.Tick) * Sim.Dt:0.000} s" : "Game paused", Gold, 162);
        }
        else
        {
            Text(14, h - 13, "↑ ↓  Page    Tab  Exit", Muted, 12);
            Right(334, h - 13, $"{_fps:0} fps   ·   {_ms:0.00} ms sim   ·   {s.Hits} hits", Mint, 187, 12);
        }
    }

    private void Pair(int y, string left, string a, string right, string b)
    {
        Text(14, y, left, Muted, 13);
        Right(164, y, a, Paper, 86, 14);
        Text(184, y, right, Muted, 13);
        Right(334, y, b, Paper, 85, 14);
    }

    private void Meter(int y, string label, double demand, double applied, Color color)
    {
        Text(14, y, label, Muted, 13);
        Rect(88, y - 10, 128, 7, Slate);
        Rect(88, y - 10, (float)Math.Clamp(applied, 0, 1) * 128, 7, color);
        Rect(88 + (float)demand * 126, y - 13, 2, 13, Paper);
        Right(334, y, $"{demand * 100:0}%   →   {applied * 100:0}%", Paper, 111);
    }

    private void Motion(in DriveSample s)
    {
        Text(14, 190, $"{s.SpeedKmh:0.0} km/h", Paper, 21);
        Right(334, 189, $"{s.EngineRpm:0} rpm    ·    {(s.Power.Reverse ? "R" : $"G{s.Gear}")}", Gold, 191, 16);
        Meter(215, "Throttle", s.Input.Throttle, s.Power.Throttle, Mint);
        Meter(237, "Brake", s.Input.Brake, s.Power.Brake, Coral);
        Pair(260, "Forward", $"{s.ForwardG:+0.00;-0.00;0.00} g", "Lateral", $"{s.RightG:+0.00;-0.00;0.00} g");
        Pair(282, "Steer in", $"{s.Input.Steer * 100:0}%", "Wheels", $"{s.SteerDeg:0.0;-0.0;0.0}°");
        Pair(304, "Yaw", $"{s.YawDegS:0.0;-0.0;0.0}°/s", "Drift", $"{s.DriftDeg:0.0;-0.0;0.0}°");
        Pair(326, "Pitch", $"{s.PitchDeg:0.0;-0.0;0.0}°", "Roll", $"{s.RollDeg:0.0;-0.0;0.0}°");
    }

    private void Power(in DriveSample s)
    {
        Text(14, 187, $"{s.EngineRpm:0} rpm", Paper, 20);
        Right(334, 186, $"{s.Drive.ToString().ToUpperInvariant()}   ·   {(s.Power.Reverse ? "Reverse" : $"Gear {s.Gear}")}", Gold, 155, 15);
        Rect(14, 197, 320, 5, Slate);
        Rect(14, 197, (float)Math.Clamp(s.EngineRpm / Math.Max(1, s.RedlineRpm), 0, 1) * 320, 5, s.EngineRpm >= s.RedlineRpm ? Coral : Mint);
        Pair(224, "Redline", $"{s.RedlineRpm:0}", "Fuel cut", $"{s.Power.CutRpm:0}");
        Pair(244, "Axle", $"{s.Power.AxleNm:0} Nm", "Clutch", $"{s.Power.ClutchCoupling * 100:0}%");
        Pair(264, "Shift cut", $"{s.ShiftCutMs:0} ms", "TCS cut", $"{s.Power.TractionCut * 100:0}%");
        Pair(284, "Assist", $"{s.Input.Assist}", "Target", $"{s.Power.TargetSteerDeg:0.0}°");
        Pair(304, "Handbrake", $"{s.Power.Handbrake * 100:0}%", "ABS", s.Abs ? "Active" : "Idle");
        Pair(324, "Nitro", s.StockRoam ? "Disabled" : s.NitroOn ? "Active" : "Idle", "Reserve", $"{s.NitroFraction * 100:0}%");
    }

    private void WheelRow(string name, int y, in WheelReading wheel, bool force)
    {
        Text(14, y, name, wheel.AbsMs > 0 ? Coral : Paper, 14);
        if (force)
        {
            Right(105, y, $"{wheel.LongN:0;-0;0}", Mint, 65);
            Right(178, y, $"{wheel.LateralN:0;-0;0}", Blue, 70);
            Right(251, y, $"{wheel.DriveNm:0}", Paper, 70);
            Right(334, y, $"{wheel.BrakeNm:0}", wheel.BrakeNm > 0 ? Coral : Muted, 76);
        }
        else
        {
            Right(95, y, $"{wheel.LoadN:0}", Paper, 57);
            Right(155, y, $"{wheel.SlipRatio * 100:0;-0;0}%", wheel.NormalizedSlip > 1 ? Gold : Mint, 57);
            Right(215, y, $"{wheel.SlipDeg:0.0;-0.0;0.0}°", Blue, 57);
            Right(280, y, $"{wheel.Rpm:0}", Paper, 60);
            Right(334, y, wheel.AbsMs > 0 ? $"{wheel.AbsMs:0}" : "–", Coral, 45);
        }
    }

    private void Wheels(in DriveSample s, bool force)
    {
        if (force)
        {
            Right(105, 183, "Long N", Muted, 66);
            Right(178, 183, "Side N", Muted, 68);
            Right(251, 183, "Drive Nm", Muted, 70);
            Right(334, 183, "Brake Nm", Muted, 76);
        }
        else
        {
            Right(95, 183, "Load N", Muted, 57);
            Right(155, 183, "Slip", Muted, 57);
            Right(215, 183, "Angle", Muted, 57);
            Right(280, 183, "RPM", Muted, 58);
            Right(334, 183, "ABS¹", Muted, 45);
        }
        Rect(12, 191, Width - 24, 47, Slate);
        WheelRow("FL", 208, s.FL, force);
        WheelRow("FR", 231, s.FR, force);
        WheelRow("RL", 255, s.RL, force);
        WheelRow("RR", 278, s.RR, force);
        if (force)
        {
            Pair(303, "Aero F", $"{s.Power.FrontDownforceN:0} N", "Aero R", $"{s.Power.RearDownforceN:0} N");
            Text(14, 325, $"Travel mm    FL {s.FL.TravelMm:0}    FR {s.FR.TravelMm:0}    RL {s.RL.TravelMm:0}    RR {s.RR.TravelMm:0}", Muted, 13);
        }
        else
        {
            double front = s.FL.LoadN + s.FR.LoadN, rear = s.RL.LoadN + s.RR.LoadN;
            float fraction = (float)(front / Math.Max(1, front + rear));
            Rect(14, 290, 320, 5, Blue);
            Rect(14, 290, 320 * fraction, 5, Mint);
            Text(14, 317, $"Front load   {fraction * 100:0}%", Mint, 13);
            Right(334, 317, "¹ ABS pulse left in ms", Muted, 171);
        }
    }

    private void Session(in DriveSample s)
    {
        Text(14, 185, Catalog.ById[s.CarId].Name, Paper, 16, 320);
        Text(14, 206, s.Race.Length > 0 ? s.Race : s.StockRoam ? "Stock Free Roam" : "Career roam", Mint, 13, 320);
        Pair(227, "East", $"{s.EastM:0.0} m", "South", $"{s.SouthM:0.0} m");
        Pair(247, "Heading", $"{s.HeadingDeg:0.0}°", "Surface", $"{s.Surface}");
        Pair(267, "Clock", s.State == RunState.Count ? $"−{s.CountdownS:0.00} s" : $"{s.RunSeconds:0.000} s", "Frame", $"{s.Frame}");
        if (s.GateCount > 0)
        {
            Pair(287, "Gates", $"{s.Gates} / {s.GateCount}", "Place", $"{s.Position}");
            Pair(307, "Next", s.NextGateM is double m ? $"{m:0.0} m" : "Finished", "Hits", $"{s.Hits}");
        }
        else
        {
            Pair(287, "Forward", $"{s.ForwardMps:0.0} m/s", "Right", $"{s.RightMps:0.0} m/s");
            Pair(307, "Mass", $"{s.MassKg:0} kg", "Hits", $"{s.Hits}");
        }
        Pair(327, "Grade", $"{s.GradeDeg:0.0;-0.0;0.0}°", "Bank", $"{s.BankDeg:0.0;-0.0;0.0}°");
    }

    private void FrameDetails(in DriveSample s)
    {
        if (s.Lab is not { } f) return;
        Text(14, 185, $"Frame {s.Frame}", Paper, 17);
        Right(334, 185, $"{f.TimeScale:0.##}× time", Gold, 138, 14);
        Pair(208, "Interval", f.IntervalMs is double ms ? $"{ms:0.00} ms" : "–", "Sim", $"{f.SimulationMs:0.00} ms");
        Pair(230, "Quality", f.HighQuality ? "High" : "Low", "Camera", f.FreeCamera ? "Free" : "Follow");
        Pair(252, "Hour", $"{f.Hour:0.##}", "Weather", f.Weather);
        Text(14, 277, "LAST RENDER", Mint, 12);
        Pair(301, "Draw calls", $"{f.DrawCalls}", "Objects", $"{f.Objects}");
        Pair(323, "Video", f.VideoMiB > 0 ? $"{f.VideoMiB:0} MiB" : "–", "Exposure", $"{f.Exposure:0.00}");
    }

    private double Signal(in DriveSample s) => Detail switch
    {
        0 => s.SpeedKmh,
        1 => s.EngineRpm,
        2 => s.PeakSlip,
        3 => s.RightG,
        4 => s.DriftDeg,
        _ => s.Lab?.IntervalMs ?? 0
    };

    private void Timeline(in DriveSample selected)
    {
        string title = Detail switch { 0 => "Speed · km/h", 1 => "Engine · rpm", 2 => "Peak slip · × limit", 3 => "Lateral · g", 4 => "Drift · degrees", _ => "Interval · ms" };
        int start = _trace.First, end = _trace.Last, span = Math.Max(1, end - start);
        int top = GraphTop, bottom = GraphBottom;
        bool signed = Detail is 3 or 4;
        Rect(14, top, 320, bottom - top, Slate);
        for (int i = 1; i <= 3; i++) Rect(14 + 80 * i, top, 1, bottom - top, new Color("374658"));
        double max = .01;
        for (int t = start; t <= end; t++)
        {
            ref readonly var s = ref _trace.At(t);
            max = Math.Max(max, Math.Abs(Signal(s)));
            if (s.Events != DriveEvent.None)
                Rect(14 + 320f * (t - start) / span, bottom - 6, 2, 6, s.ImpactMps > 0 ? Coral : Gold);
        }
        Text(14, top - 7, title, Muted, 13);
        Right(334, top - 7, $"{Signal(selected):0.00;-0.00;0.00}   ·   {(end - start) * Sim.Dt:0.00} s window", Mint, 191);
        float mid = signed ? (top + bottom) * .5f : bottom - 4;
        if (signed) Rect(14, mid, 320, 1, Muted);
        float Scale(double v) => mid - (float)(v / max) * (mid - top - 4);
        for (int t = start; t <= end; t++)
            _line[t - start] = new(30 + 320f * (t - start) / span, 16 + Scale(Signal(_trace.At(t))));
        if (end > start) DrawPolyline(_line.AsSpan(0, end - start + 1), Mint, 1.8f, true);
        float x = 14 + 320f * (selected.Tick - start) / span;
        Rect(x, top, 1, bottom - top, Paper);
        DrawCircle(new(16 + x, 16 + Scale(Signal(selected))), 3.5f, Paper);
    }

    private static string? Explain(in DriveSample s) => s switch
    {
        { ImpactMps: > 0 } => $"Impact at {s.ImpactMps:0.0} m/s normal speed",
        { Solved: false } => "Waiting for the start",
        { Power.Reverse: true } => "Brake input is driving in reverse",
        { Input.Handbrake: true } => "Handbrake on · drive torque cut",
        { Abs: true } => "ABS is reducing brake torque",
        { ShiftCutMs: > 0 } => $"Shifting · {s.ShiftCutMs:0} ms of torque cut left",
        { Power.TractionCut: > .005 } => $"Traction control cut torque by {s.Power.TractionCut * 100:0}%",
        { Power.RevScale: < .995 } => "Rev limiter is reducing torque",
        { Power.GovernorScale: < .995 } => "Speed governor is reducing torque",
        { NitroOn: true } => "Nitrous engaged",
        _ when Math.Abs(s.Power.SlideCorrectionRad) > .001 => "Steering assist is correcting a slide",
        _ when s.PeakSlip > 1 => "Tyre slip is past the peak grip point",
        _ => null
    };

    private void Context(in DriveSample s, int y)
    {
        Text(14, y, Explain(s) ?? $"Steering assist · {s.Input.Assist}", Paper, 14, 320);
        Text(14, y + 21, $"{s.SpeedKmh:0.0} km/h    ·    {s.EngineRpm:0} rpm    ·    {s.Surface}", Muted, 13, 320);
        Text(14, y + 42, Reviewing ? "Shift + arrows   0.25 s    ·    PgUp / PgDn   Event" : "Drag the graph to pause and inspect a step", Muted, 13, 320);
        Rect(14, y + 51, 320, 1, Slate);
    }

    private void EventLabel(int tick, int y)
    {
        for (int i = tick; i >= _trace.First; i--)
        {
            ref readonly var s = ref _trace.At(i);
            if (s.Events == DriveEvent.None) continue;
            string detail = s.Events switch
            {
                _ when s.ImpactMps > 0 => $"Impact   {s.ImpactMps:0.0} m/s",
                DriveEvent.Shift => $"Shift to gear {s.Gear}",
                DriveEvent.Gate => $"Gate {s.Gates} cleared",
                DriveEvent.Surface => $"Surface   {s.Surface}",
                DriveEvent.Abs => "ABS engaged",
                DriveEvent.Release => "Handbrake released",
                DriveEvent.Slide => "Drift reached 12°",
                DriveEvent.Start => "Session started",
                _ => s.Events.ToString()
            };
            Text(14, y, detail, s.ImpactMps > 0 ? Coral : Gold, 13, 218);
            Right(334, y, i == tick ? "This step" : $"{(tick - i) * Sim.Dt:0.000} s ago", Muted, 98);
            return;
        }
        Text(14, y, "No earlier events in history", Muted, 13);
    }
}
