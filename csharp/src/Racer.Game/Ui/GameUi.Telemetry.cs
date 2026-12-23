using System.Globalization;
using Racer.Core;
using SkiaSharp;

namespace Racer.Game.Ui;

/// <summary>
/// Free Roam stock test-bench telemetry overlay (toggle with T), rendered in storytold/craft-fonts
/// Liberation Mono and SoundCraft instrument tokens with CraftId session tagging.
/// Tracks standstill-armed 0-60 mph / 0-100 km/h sprint time, post-step peak speed, live/peak lateral G,
/// engine RPM, and tire-frame 4-wheel slip directly from the Forza 4 physics step.
/// </summary>
public sealed partial class GameUi
{
    private bool _showTelemetry = true;
    private Run? _telemRun;
    private int _telemMph = -1;
    private string _telemSessionId = "";
    private bool _sprintArmed = true;
    private double _sprintStart = -1, _sprintResult = -1;
    private double _peakSpeed, _peakLatG;

    public string TelemetrySessionId => _telemSessionId;
    public bool TelemetryVisible => _showTelemetry;
    public double TelemetryPeakSpeed => _peakSpeed;
    public double TelemetrySprintStart => _sprintStart;
    public double TelemetrySprintResult => _sprintResult;

    internal void ResetTelemetry(Run run)
    {
        _telemRun = run;
        _telemMph = Set.Mph;
        _telemSessionId = CraftId.New("roam");
        _sprintArmed = true;
        _sprintStart = -1;
        _sprintResult = -1;
        _peakSpeed = 0;
        _peakLatG = 0;
    }

    internal void UpdateTelemetry(Run run)
    {
        if (!run.FreeRoam) return;
        if (!ReferenceEquals(_telemRun, run) || _telemMph != Set.Mph) ResetTelemetry(run);
        var car = run.Car;

        double speedMps = car.Speed / ForzaPhysics.UnitsPerMeter;
        if (car.Speed > _peakSpeed) _peakSpeed = car.Speed;
        double latG = Math.Abs(car.Ay) / ForzaPhysics.Gravity;
        if (latG > _peakLatG) _peakLatG = latG;

        // Arm 0-60 mph (26.8224 m/s) or 0-100 km/h (27.7778 m/s) strictly from standstill (< 0.6 m/s).
        // Once launched, preserve _sprintStart while throttle stays held even while still < 0.6 m/s.
        double targetMps = Set.Mph != 0 ? 26.8224 : 27.7778;
        if (speedMps < 0.6)
        {
            if (_sprintStart < 0 || _sprintResult >= 0 || _app.Inp.Thr <= 0.25)
            {
                _sprintArmed = true;
                _sprintStart = -1;
            }
        }
        else if (speedMps > 1.5 && _sprintStart < 0)
        {
            // Rolling past standstill without launching disarms the sprint timer until stopped again
            _sprintArmed = false;
        }
        if (_sprintArmed && _sprintStart < 0 && _app.Inp.Thr > 0.25 && car.Vf >= -1.5)
        {
            _sprintArmed = false;
            _sprintStart = run.T;
            _sprintResult = -1;
        }
        else if (_sprintStart >= 0 && _sprintResult < 0 && speedMps >= targetMps)
        {
            _sprintResult = run.T - _sprintStart;
        }
    }

    private void DrawTelemetry(Run run)
    {
        if (!run.FreeRoam || !_showTelemetry) return;
        if (!ReferenceEquals(_telemRun, run) || _telemMph != Set.Mph) ResetTelemetry(run);
        var p = _p;
        var car = run.Car;
        var fm = ForzaPhysics.For(car.Spec);
        string unit = Set.Mph != 0 ? "mph" : "km/h";
        string sprintLabel = Set.Mph != 0 ? "0-60" : "0-100";
        bool sprintDone = _sprintResult > 0;
        bool sprintLive = !sprintDone && _sprintStart >= 0;
        string sprintVal = sprintDone
            ? _sprintResult.ToString("0.00", CultureInfo.InvariantCulture) + "s"
            : sprintLive
                ? Math.Max(0, run.T - _sprintStart).ToString("0.0", CultureInfo.InvariantCulture) + "s…"
                : "--.-s";

        double latG = Math.Abs(car.Ay) / ForzaPhysics.Gravity;
        double peakSpd = Math.Max(_peakSpeed, car.Speed);
        double peakG = Math.Max(_peakLatG, latG);
        double slipPct(int idx) => Math.Clamp(car.WheelSlip[idx] * 100.0, 0, 99);

        const float w = 310, h = 132;
        var box = SKRect.Create(Rim, Rim, w, h);
        Plate(box);

        float lx = box.Left + 14, rx = box.Right - 14;
        string hdr = $"TELEMETRY · {fm.Drive.ToString().ToUpperInvariant()} · {fm.MassKg:0} kg";
        p.Label(hdr, lx, box.Top + 21, Face.Mono700, 12f, Col.Dim);
        if (_telemSessionId.Length >= 6)
            p.Label("#" + _telemSessionId[^6..], rx, box.Top + 21, Face.Mono500, 11f, Col.Faint, Align.Right);

        float y = box.Top + 44;
        void Metric(string label, string val, SKColor col)
        {
            p.Label(label, lx, y, Face.Mono500, 13f, Col.Dim);
            p.Label(val, rx, y, Face.Mono700, 13.5f, col, Align.Right);
            y += 20;
        }

        Metric($"{sprintLabel} {unit}", sprintVal, sprintDone ? Col.Instrument : sprintLive ? Col.Dim : Col.Paint);
        Metric("Peak speed", $"{Speed(peakSpd)} {unit}", Col.Paint);
        Metric("Lat G (pk)", $"{latG:0.00}g ({peakG:0.00}g)", latG > 0.70 ? Col.Instrument : Col.Paint);
        Metric("Engine RPM", $"{car.EngineRpm:0} / {fm.RedlineRpm:0}", car.EngineRpm > fm.RedlineRpm * 0.92 ? Col.Bad : Col.Paint);

        // Compact 4-corner tire-frame wheel slip readout (RL RR FL FR)
        string slips = string.Format(CultureInfo.InvariantCulture,
            "SLIP RL {0:00}% RR {1:00}% FL {2:00}% FR {3:00}%",
            slipPct(0), slipPct(1), slipPct(2), slipPct(3));
        p.Label(slips, lx, box.Bottom - 10, Face.Mono500, 11.5f, Col.Faint);
    }
}
