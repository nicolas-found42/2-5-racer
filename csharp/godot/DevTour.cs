using System.Text.Json;
using Godot;
using Racer.Core;
using Racer.Game.App;

namespace RacerGodot;

/// <summary>Exercise the same key handling and view readback a developer uses.</summary>
internal sealed class DevTour(GameApp app, DriveLab lab, DriveTrace trace, string dir)
{
    private int _step, _pausedTick;
    private double _pausedTime;
    private void Press(Key code) => lab.Handle(new InputEventKey { PhysicalKeycode = code, Pressed = true });

    public bool Step(Viewport viewport)
    {
        void Shot(string name)
        {
            Directory.CreateDirectory(dir);
            using var image = viewport.GetTexture().GetImage();
            if (image.SavePng(Path.Combine(dir, name + ".png")) != Error.Ok) throw new IOException(name);
            GD.Print($"Lab OK: {name}");
        }
        var run = app.Run!;
        switch (++_step)
        {
            case 24:
                Shot("drive");
                Press(Key.Slash);
                foreach (char c in "ford_gt") lab.Handle(new InputEventKey { Unicode = c, Pressed = true });
                Press(Key.Enter);
                break;
            case 30:
                if (run.Car.Spec.Id != "ford_gt" || !run.FreeRoam) throw new InvalidDataException("Car search failed");
                Press(Key.Down);
                for (int i = 0; i <= SanDiegoMap.Current.Spawns.Length; i++) Press(Key.Right);
                Press(Key.Enter);
                break;
            case 36:
                if (Street.Distance(run.Car, Street.Shops[1]) > 5) throw new InvalidDataException("Teleport failed");
                Press(Key.Down); Press(Key.Right); Press(Key.Enter);
                break;
            case 42:
                if (run.Event != Street.Races[1] || run.Car.Spec.Id != "ford_gt") throw new InvalidDataException("Race switch failed");
                Press(Key.Down); Press(Key.Right);
                if (lab.Rate != .5) throw new InvalidDataException("Time scale failed");
                Press(Key.Tab); Press(Key.Right);
                lab.Handle(new InputEventMouseMotion { Relative = new Vector2(-42, -10), ButtonMask = MouseButtonMask.Right });
                Press(Key.Down);
                for (int i = 0; i < 8; i++) Press(Key.Left);
                Press(Key.Down); Press(Key.Left); Press(Key.Down); Press(Key.Left); Press(Key.Down); Press(Key.Left);
                break;
            case 54:
                Shot("scene");
                if (app.R.V.Quality != 0) throw new InvalidDataException("Quality toggle failed");
                Press(Key.F4); Press(Key.Tab); Press(Key.V); Press(Key.B);
                Press(Key.Tab); Press(Key.Enter);
                break;
            case 60:
                app.Keys.Up = true;
                Press(Key.Tab); Press(Key.Tab);
                break;
            case 114:
                if (run.Car.Speed <= 0 || run.Car.WheelLoadN.Any(f => f <= 0)) throw new InvalidDataException("No live wheel telemetry");
                Shot("telemetry");
                app.Keys.Hb = true;
                break;
            case 119:
                app.Keys.Hb = false;
                break;
            case 123:
                Press(Key.F6);
                _pausedTick = lab.SelectedTick;
                _pausedTime = run.T;
                break;
            case 125:
                if (!lab.Reviewing || run.T != _pausedTime) throw new InvalidDataException("Drive did not freeze");
                Press(Key.Left); Press(Key.Down);
                break;
            case 127:
                if (lab.SelectedTick != _pausedTick - 1) throw new InvalidDataException("Step back failed");
                Shot("motion"); Press(Key.C); Press(Key.Down);
                break;
            case 129: Shot("power"); Press(Key.C); Press(Key.Down); break;
            case 131: Shot("tyres"); Press(Key.C); Press(Key.Down); break;
            case 133: Shot("forces"); Press(Key.C); Press(Key.Down); break;
            case 135: Shot("run"); Press(Key.Down); break;
            case 137:
                Shot("frame");
                Press(Key.Pageup); Press(Key.Pageup);
                if (lab.SelectedTick >= _pausedTick - 1) throw new InvalidDataException("Event seek failed");
                Press(Key.F7);
                CheckExport();
                Press(Key.F2);
                lab.Handle(new InputEventKey { Unicode = 'X', Pressed = true });
                Press(Key.Enter);
                if (!File.ReadAllText(Path.Combine(lab.SavedPath!, "note.txt")).EndsWith("  X"))
                    throw new InvalidDataException("Annotation missing");
                break;
            case 139:
                Shot("saved");
                lab.Handle(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = new(190, 380) });
                if (Math.Abs(lab.SelectedTick - _pausedTick * .5) > 1) throw new InvalidDataException("Graph seek failed");
                Press(Key.Home);
                if (lab.SelectedTick != 1) throw new InvalidDataException("Old run in history");
                Press(Key.End);
                if (lab.SelectedTick != _pausedTick) throw new InvalidDataException("Missing last tick");
                Press(Key.F6); Press(Key.F3);
                break;
            case 141:
                if (lab.Reviewing || run.T <= _pausedTime) throw new InvalidDataException("Drive did not resume");
                Shot("hidden");
                Press(Key.F8);
                break;
            case 146:
                Press(Key.F6);
                Press(Key.Pageup);
                Press(Key.Down);
                break;
            case 148:
                if (!trace.At(lab.SelectedTick).Events.HasFlag(DriveEvent.Marker))
                    throw new InvalidDataException("Hidden bookmark was not found");
                Shot("marker");
                Press(Key.F6);
                break;
            case >= 149 and < 181:
                // Fast-forward beyond the 30 s ring. These synthetic frames have no render measurements.
                for (int i = 0; i < 10; i++)
                {
                    app.StepGame(.1);
                    trace.EndFrame(run, null);
                }
                break;
            case 181:
                Press(Key.Home);
                if (lab.SelectedTick <= 1 || trace.Last - lab.SelectedTick + 1 != DriveTrace.Capacity)
                    throw new InvalidDataException("Wrong history after wrap");
                Press(Key.End);
                if (lab.SelectedTick != trace.Last || trace.LogFailed) throw new InvalidDataException("Recording failed");
                Press(Key.Tab); Press(Key.Right); Press(Key.Enter);
                break;
            case 187:
                if (run.Car.Spec.Id == "ford_gt" || trace.Last is < 1 or > 10 || trace.LogFailed)
                    throw new InvalidDataException("Car change mixed recordings");
                GD.Print("Lab OK: bookmark, rolling history and new car");
                Press(Key.F5); Press(Key.Right); Press(Key.Enter);
                app.Keys.Up = true;
                break;
            case 205:
                if (trace.At(trace.Last).Trial is not { DrivingB: true, GapM: > 0 })
                    throw new InvalidDataException("Parallel trial failed");
                Shot("tune"); Press(Key.Backspace); Press(Key.F6); Press(Key.Home); Press(Key.Space);
                break;
            case 211:
                if (lab.SelectedTick <= 1) throw new InvalidDataException("No 3D playback");
                Shot("playback"); Press(Key.F6);
                break;
            case 214:
                if (run.Car.Setup != Dynamics.Standard || trace.At(trace.Last).Trial != null)
                    throw new InvalidDataException("Trial was not reset");
                GD.Print("Lab OK: A/B fork, playback and reset");
                Press(Key.F10); Press(Key.Right); Press(Key.Down); Press(Key.Right); Press(Key.Enter);
                break;
            case 218:
                Shot("camera");
                var cam = app.R.World3D.Cam;
                var modified = cam.Profile;
                cam.Profile = new();
                DriveLab.LoadCamera(app, dir);
                if (modified != cam.Profile || modified.Height == 0) throw new InvalidDataException("Profile failed to persist");
                GD.Print("Lab OK: saved chase profile");
                return true;
        }
        return false;
    }

    private void CheckExport()
    {
        var path = lab.SavedPath ?? throw new InvalidDataException("Missing telemetry export");
        var lines = File.ReadAllLines(Path.Combine(path, "telemetry.jsonl"));
        string snapshot = File.ReadAllText(Path.Combine(path, "snapshot.json"));
        if (lines.Length != _pausedTick || lines[lab.SelectedTick - 1] != snapshot)
            throw new InvalidDataException("Export does not match the selected step");
        using var doc = JsonDocument.Parse(snapshot);
        var row = doc.RootElement;
        if (row.GetProperty("carId").GetString() != "ford_gt" || row.GetProperty("events").GetString() != "Handbrake" ||
            row.GetProperty("lab").GetProperty("timeScale").GetDouble() != .5 ||
            row.GetProperty("fl").GetProperty("brakeNm").GetDouble() != 0 ||
            row.GetProperty("rl").GetProperty("brakeNm").GetDouble() <= 0)
            throw new InvalidDataException("Handbrake step is missing its rear brake torque or frame context");
        GD.Print("Lab OK: selected handbrake step matches trace");
    }
}
