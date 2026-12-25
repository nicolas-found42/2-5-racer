using Godot;
using Racer.Core;
using Racer.Game.App;

namespace RacerGodot;

public partial class DriveLab
{
    private static readonly Color Panel = new("0b121cf2"), Grid = new("334355");
    private double _markedUntil;
    private bool Notice => _trace.LogFailed || GameApp.Now() < _markedUntil;
    private int Wide => (int)GetViewportRect().Size.X - 32;
    private int Tall => (int)GetViewportRect().Size.Y - 32;
    private bool Room => Tall >= 620;
    private int Rail => Math.Clamp(Wide / 4, 190, 234);
    private int Strip => Tall - (Room ? 148 : 100);
    private int DeckStart => Wide - 338;
    private int PlotWidth => Wide - 108;

    private void Mark()
    {
        _trace.Mark();
        _markedUntil = GameApp.Now() + 1.8;
    }

    private void DrawNotice()
    {
        bool error = _trace.LogFailed;
        int x = _tuning || _editingCamera ? 332 : _open && (_tab != 2 || _page > 0) ? Width + 8 : (Wide - 260) / 2;
        Rect(x, 51, 260, 27, Panel);
        Text(x, 70, error ? "Recording stopped · check log" : "◆  Marker added", error ? Coral : Gold, 14, 260, HorizontalAlignment.Center);
    }

    private void Dashboard()
    {
        int w = Wide, x = w - Rail;
        Rect(0, 0, w, 38, Panel);
        Rect(0, 0, 4, 38, Gold);
        Text(13, 25, "‹  Drive Lab", Paper, 15);
        Text(113, 25, Reviewing ? "HOLD" : _trace.LogFailed ? "ERR" : "● REC", Reviewing ? Gold : _trace.LogFailed ? Coral : Mint, 12);
        int cell = (w - 172) / Pages.Length;
        for (int i = 0; i < Pages.Length; i++)
        {
            int left = 164 + i * cell;
            Text(left, 25, Pages[i], i == 0 ? Gold : Muted, 14, cell, HorizontalAlignment.Center);
            if (i == 0) Rect(left + 6, 35, cell - 12, 3, Gold);
        }
        if (_trace.Last == 0) return;
        ref readonly var s = ref _trace.At(SelectedTick);
        int height = Room ? 372 : 257;
        Rect(0, 48, Rail, height, Panel);
        Rect(x, 48, Rail, height, Panel);
        Text(13, 71, "DRIVER", Muted, 12);
        Right(Rail - 13, 71, s.Drive.ToString().ToUpperInvariant(), Mint, 60);
        Text(12, 111, $"{s.SpeedKmh:0}", Paper, 39);
        Text(91, 108, "km/h", Muted, 13);
        Right(Rail - 13, 110, s.Power.Reverse ? "R" : $"G{s.Gear}", Gold, 55, 23);
        int bar = Rail - 26;
        Rect(13, 122, bar, 5, Grid);
        Rect(13, 122, (float)Math.Clamp(s.EngineRpm / Math.Max(1, s.RedlineRpm), 0, 1) * bar, 5, s.EngineRpm >= s.RedlineRpm ? Coral : Gold);
        Text(13, 147, $"{s.EngineRpm:0} rpm", Paper, 14);
        Right(Rail - 13, 147, $"of {s.RedlineRpm:0}", Muted, 85);
        Pedal(173, "Throttle", s.Input.Throttle, s.Power.Throttle, Mint);
        Pedal(206, "Brake", s.Input.Brake, s.Power.Brake, Coral);
        Text(13, 239, "Steer", Muted, 13);
        Right(Rail - 13, 239, $"{s.Input.Steer * 100:0;-0;0}%   /   {s.SteerDeg:0.0;-0.0;0.0}°", Paper, 125);
        Rect(13, 247, bar, 5, Grid);
        float steer = (float)(s.Input.Steer * bar * .5);
        Rect(Rail / 2 + Math.Min(0, steer), 246, Math.Abs(steer), 7, Blue);
        Rect(Rail / 2 - 1, 244, 2, 11, Paper);
        Text(13, 275, $"Yaw  {s.YawDegS:0;-0;0}°/s", Muted, 12);
        Right(Rail - 13, 275, $"Slip  {s.DriftDeg:0.0;-0.0;0.0}°", Gold, 85, 12);
        Text(13, 295, $"Assist   {s.Input.Assist}", Muted, 13);
        Right(Rail - 13, 295, s.NitroOn ? "N₂O" : s.Input.Handbrake ? "HB" : s.Abs ? "ABS" : s.Power.TractionCut > 0 ? $"TC −{s.Power.TractionCut * 100:0}%" : "–", Gold, 80);

        Text(x + 13, 71, "TYRE SLIP", Muted, 12);
        Right(w - 13, 71, "Load · N", Muted, 80, 12);
        Corner(x, 83, "FL", s.FL);
        Corner(x, 121, "FR", s.FR);
        Corner(x, 161, "RL", s.RL);
        Corner(x, 199, "RR", s.RR);
        Rect(x + 13, 237, bar, 1, Grid);
        Text(x + 13, 260, "Surface", Muted, 13);
        Right(w - 13, 260, $"{s.Surface}", Paper, 110);
        Text(x + 13, 280, "Forward", Muted, 13);
        Right(w - 13, 280, $"{s.ForwardG:+0.00;-0.00;0.00} g", Paper, 92);
        Text(x + 13, 299, "Lateral", Muted, 13);
        Right(w - 13, 299, $"{s.RightG:+0.00;-0.00;0.00} g", Paper, 92);

        if (Room)
        {
            GCircle(s);
            Text(x + 13, 329, s.GateCount > 0 ? $"P{s.Position}   ·   {s.Gates}/{s.GateCount} gates" : "FREE ROAM", Mint, 13);
            Text(x + 13, 352, s.NextGateM is double m ? $"Next gate   {m:0} m" : Catalog.ById[s.CarId].Name, Paper, 14, bar);
            Text(x + 13, 376, $"East  {s.EastM:0}    South  {s.SouthM:0} m", Muted, 13, bar);
            Text(x + 13, 401, $"{s.RunSeconds:0.00} s    ·    {s.Hits} hits", Paper, 14, bar);
        }
        if (s.State == RunState.Count)
            Text(Rail, 132, $"{Math.Ceiling(s.CountdownS)}", Gold, 42, w - Rail * 2, HorizontalAlignment.Center);
        else if (!Reviewing && !Notice && Explain(s) is string reason)
        {
            int width = Math.Min(340, w - 2 * Rail - 16);
            int left = (w - width) / 2;
            Rect(left, 51, width, 27, Panel);
            Text(left, 70, reason, s.Contact != null ? Coral : Gold, 14, width, HorizontalAlignment.Center);
        }
        DrawStrip(s);
    }

    private void Pedal(int y, string label, double requested, double applied, Color color)
    {
        Text(13, y, label, Muted, 13);
        Right(Rail - 13, y, $"{requested * 100:0}%  →  {applied * 100:0}%", Paper, 108);
        int width = Rail - 26;
        Rect(13, y + 7, width, 6, Grid);
        Rect(13, y + 7, (float)applied * width, 6, color);
        Rect(13 + (float)requested * (width - 2), y + 5, 2, 10, Paper);
    }

    private void Corner(int x, int y, string name, in WheelReading corner)
    {
        int width = Rail - 26;
        Color ink = corner.AbsMs > 0 ? Coral : corner.NormalizedSlip > 1 ? Gold : Mint;
        Text(x + 13, y + 15, name, Paper, 13);
        Text(x + 42, y + 15, $"{corner.SlipRatio * 100:+0;-0;0}%", ink, 14);
        if (corner.AbsMs > 0) Text(x + 91, y + 15, "ABS", Coral, 11);
        Right(x + Rail - 13, y + 15, $"{corner.LoadN:0}", Paper, 51);
        Rect(x + 13, y + 22, width, 4, Grid);
        Rect(x + 13, y + 22, (float)Math.Min(1, corner.NormalizedSlip / 2) * width, 4, ink);
        Rect(x + Rail / 2, y + 20, 1, 8, Paper);
    }

    private void GCircle(in DriveSample s)
    {
        Vector2 center = new(76, 379);
        DrawCircle(center, 43, Grid, false, 1, true);
        DrawCircle(center, 29, Grid, false, 1, true);
        Rect(17, 363, 86, 1, Grid);
        Rect(60, 320, 1, 86, Grid);
        for (int t = Math.Max(_trace.First, s.Tick - 120); t <= s.Tick; t += 3)
        {
            ref readonly var p = ref _trace.At(t);
            DrawCircle(center + new Vector2((float)p.RightG, -(float)p.ForwardG).LimitLength(1.5f) * 29, 1.7f, Blue);
        }
        DrawCircle(center + new Vector2((float)s.RightG, -(float)s.ForwardG).LimitLength(1.5f) * 29, 4, Gold);
        Text(115, 351, "G FORCE", Muted, 12);
        Text(115, 375, $"{Sim.Hypot(s.ForwardG, s.RightG):0.00} g", Paper, 16);
        Text(115, 396, "1.5 g ring", Muted, 12);
    }

    private void DrawStrip(in DriveSample s)
    {
        int y = Strip, left = DeckStart;
        Rect(0, y, Wide, Tall - y, Panel);
        Text(12, y + 21, $"#{s.Tick}   ·   {s.Seconds:0.000} s", Paper, 13, 177);
        if (_saved != null) Text(184, y + 21, "Saved  ·  Open folder ↗", Mint, 13);
        else if (_saveFailed) Text(184, y + 21, "Save failed  ·  Check log", Coral, 13);
        else if (InHistory) Text(184, y + 21, $"History   −{(_trace.Last - s.Tick) * Sim.Dt:0.000} s", Gold, 13);
        else Text(184, y + 21, $"{_fps:0} fps    ·    {_ms:0.00} ms sim", Mint, 13);
        Chip(left, y + 4, 45, "‹ Prev");
        Chip(left + 49, y + 4, 49, "Next ›");
        Chip(left + 102, y + 4, 82, Reviewing ? "F6 Resume" : "F6 Pause", Reviewing);
        Chip(left + 188, y + 4, 67, "F7 Save");
        Chip(left + 259, y + 4, 68, Reviewing ? "Latest" : "F8 Mark");
        int track = Room ? 36 : 20;
        int first = _trace.First, last = _trace.Last, span = Math.Max(1, last - first);
        float X(int t) => 94 + (t - first) * (float)PlotWidth / span;
        int baseY = y + 34;
        Rect(94, baseY, PlotWidth, track * 2, Slate);
        for (int i = 1; i < 10; i++) Rect(94 + PlotWidth * i / 10, baseY, 1, 2 * track, Grid);
        Rect(94, baseY + track * 1.5f, PlotWidth, 1, Muted);
        Text(12, baseY + track - 3, "Gas", Mint, 12);
        Text(44, baseY + track - 3, "Brake", Coral, 12);
        Text(12, baseY + 2 * track - 4, "Steer", Blue, 12);
        Text(53, baseY + 2 * track - 4, "Lat g", Gold, 12);
        for (int lane = 0; lane < 4; lane++)
        {
            for (int tick = first; tick <= last; tick++)
            {
                ref readonly var p = ref _trace.At(tick);
                double v = lane switch { 0 => p.Input.Throttle, 1 => p.Input.Brake, 2 => p.Input.Steer, _ => p.RightG / 1.5 };
                float row = lane < 2 ? 1 - (float)v : 1.5f - .5f * (float)Math.Clamp(v, -1, 1);
                _line[tick - first] = new(16 + X(tick), 16 + baseY + row * track);
                if (lane == 0 && p.Events != DriveEvent.None)
                    Rect(X(tick), baseY, 2, track * 2, p.ImpactMps > 0 ? Coral : p.Events.HasFlag(DriveEvent.Marker) ? Paper : new Color("ffcf4288"));
            }
            if (last > first)
                DrawPolyline(_line.AsSpan(0, last - first + 1), lane switch { 0 => Mint, 1 => Coral, 2 => Blue, _ => Gold }, 1.6f, true);
        }
        Rect(X(s.Tick) - 1, baseY - 1, 2, track * 2 + 2, Paper);
        EventLabel(s.Tick, Tall - 7);
        Right(Wide - 14, Tall - 7, $"{(last - first) * Sim.Dt:0.00} s history    ·    Drag to inspect    ·    ↑ ↓  Details    ·    F3  Hide", Muted, Wide - 362, 12);
    }
}
