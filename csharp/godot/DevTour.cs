using Godot;
using Racer.Core;
using Racer.Game.App;

namespace RacerGodot;

/// <summary>Exercise the same key handling and view readback a developer uses.</summary>
internal sealed class DevTour(GameApp app, DriveLab lab, string dir)
{
    private int _step;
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
                Press(Key.F4); Press(Key.Tab); Press(Key.Right); Press(Key.Down); Press(Key.Right);
                Press(Key.Tab); Press(Key.Enter);
                break;
            case 60:
                app.Keys.Up = true;
                Press(Key.Tab); Press(Key.Tab);
                break;
            case 114:
                if (run.Car.Speed <= 0 || run.Car.WheelLoadN.Any(f => f <= 0)) throw new InvalidDataException("No live wheel telemetry");
                Shot("telemetry"); Press(Key.F3);
                break;
            case 120: Shot("hidden"); return true;
        }
        return false;
    }
}
