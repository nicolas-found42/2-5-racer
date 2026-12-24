using Godot;
using Racer.Core;
using Racer.Game.App;

namespace RacerGodot;

// Test the composited Godot window, including the frame between a menu action and the next texture upload.
internal sealed class MenuTour(GameApp app, Controls controls, string directory)
{
    private int _frame;

    public bool Step(Viewport viewport)
    {
        if (app.Ui.SelectedId is { } id && app.Ui.CoversWorld && !app.Meshes.Has(id)) return false;
        void Shot(string name)
        {
            if (app.Ui.LayoutFault() is { } fault) throw new InvalidOperationException($"{name}: {fault}");
            Directory.CreateDirectory(directory);
            using var image = viewport.GetTexture().GetImage();
            if (image.SavePng(Path.Combine(directory, name + ".png")) != Error.Ok) throw new IOException(name);
            GD.Print($"Menu OK: {name}");
        }
        void Click(string action)
        {
            if (!app.Ui.ClickAction(action)) throw new InvalidOperationException($"Missing {action} in {app.Ui.Screen}");
        }
        switch (++_frame)
        {
            case 32: Shot("title"); Click("settings"); break;
            case 36: Shot("settings"); controls.Handle(new InputEventKey { PhysicalKeycode = Key.Escape, Pressed = true }); break;
            case 40: Click("freeroam"); break;
            case 44: Shot("picker"); Click("search"); break;
            case 46:
                foreach (char c in "mustang") controls.Handle(new InputEventKey { Unicode = c, Pressed = true });
                break;
            case 50:
                if (app.Ui.SelectedId is not { } car || !Catalog.ById[car].Name.Contains("mustang", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Car search failed");
                Shot("search"); Click("fr-drive"); break;
            case 60:
                if (!app.Run!.FreeRoam) throw new InvalidDataException("Expected stock free roam");
                controls.Handle(new InputEventKey { PhysicalKeycode = Key.F, Pressed = true });
                break;
            case 64: Shot("film"); controls.Handle(new InputEventJoypadButton { ButtonIndex = JoyButton.Start, Pressed = true }); break;
            case 67:
                if (app.State != GameState.Paused) throw new InvalidDataException("Controller pause failed");
                Shot("pause"); app.Drive(null, null); break;
            case 72: app.Ui.Enter(Street.Shops[0]); break;
            case 80: Shot("garage"); Click("custom"); break;
            case 86: Shot("custom"); Click("bench"); break;
            case 92: Shot("bench"); app.Ui.Enter(Street.Shops[1]); break;
            case 100: Shot("dealer"); return true;
        }
        return false;
    }
}
