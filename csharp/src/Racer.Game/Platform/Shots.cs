using Racer.Audio;
using Racer.Core;
using Racer.Game.App;
using SkiaSharp;

namespace Racer.Game.Platform;

/// <summary>
/// Headless, silent scenario runner: drives the real menus and game through the same entry points the window uses and writes PNGs.
/// It never opens a window or an audio device.
/// </summary>
public static class Shots
{
    public static int Run(string outDir, float w, float h, float dpr)
    {
        Directory.CreateDirectory(outDir);
        string saveDir = Path.Combine(Path.GetTempPath(), "racer-shots-" + Environment.ProcessId);
        Environment.SetEnvironmentVariable("RACER_SAVE_DIR", saveDir);
        var save = new Save(Save.DefaultPath());
        using var host = new Host(Paths.DataDir(), new Synth(), save);
        var app = host.App;
        host.Resize(w, h, dpr);
        double t = 0;
        void Frames(int n) { for (int i = 0; i < n; i++) { t += 1.0 / 60; host.Step(t); } }
        void Until(Func<bool> done, string what)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (!done()) { Frames(1); Thread.Sleep(4); if (sw.Elapsed.TotalSeconds > 60) throw new TimeoutException(what); }
        }
        void Shot(string name)
        {
            Frames(2);
            using var bmp = host.Composite();
            using var img = SKImage.FromBitmap(bmp);
            using var data = img.Encode(SKEncodedImageFormat.Png, 90);
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), data.ToArray());
            Console.WriteLine("shot " + name);
        }
        void Click(string action, string? val = null)
        {
            if (!host.App.Ui.ClickAction(action, val)) throw new InvalidOperationException($"no '{action}' on screen '{host.App.Ui.Screen}'");
            Frames(3);
        }

        host.Boot();
        Until(() => app.State == GameState.Attract, "title");
        Frames(30);
        Shot("title");
        Click("help"); Shot("help");
        app.Ui.KeyDown("Escape", false); Frames(2);
        Click("settings"); Shot("settings");
        app.Ui.KeyDown("Escape", false); Frames(2);
        Click("drive"); Shot("help2");
        Click("go"); Until(() => app.State == GameState.Race, "race");
        Frames(60); Shot("hud");
        app.Ui.KeyDown("Escape", false); Frames(2); Shot("pause");
        Click("map"); Shot("map");
        app.Ui.KeyDown("KeyM", false); Frames(2);
        // garage and dealer: what happens when the car drives into the bay
        app.Ui.Enter(Street.Shops[0]); Until(() => app.Meshes.Get(Catalog.StarterCar) != null, "mesh"); Frames(10); Shot("garage");
        app.Save.D.Credits = 50000;
        Click("custom"); Shot("customize");
        Click("bench"); Shot("workbench");
        Click("bpage", "1"); for (int i = 0; i < 9; i++) Click("bdown"); Click("bplus"); Shot("workbench-cabin");
        Click("bpage", "3"); Click("brow", "4"); for (int i = 0; i < 18; i++) Click("bplus"); Shot("workbench-tune");
        Click("bpage", "4"); Shot("workbench-paint");
        Click("bback");
        Click("cbuy");
        for (int i = 0; i < 4; i++) Click("cnext");
        Click("cbuy");
        for (int i = 0; i < 3; i++) Click("cnext");
        Frames(30); Shot("garage-wing");
        Click("cback"); Click("cback");
        Click("cbuy"); Click("cbuy"); Click("cnext"); Shot("garage-try");
        Click("cbuy"); Shot("custom-confirm"); Click("cyes");
        Click("cback"); Click("cback"); Click("cnext"); Click("cbuy"); Click("cbuy");
        Click("cnext"); Click("cnext"); Frames(16); Shot("custom-rims"); Click("cbuy"); Click("cyes");
        Click("cback"); Click("cback"); Click("cnext"); Click("cbuy"); Click("cbuy");
        for (int i = 0; i < 8; i++) Click("cnext");
        Shot("custom-paint"); Click("cbuy"); Click("cyes");
        Click("cback"); Click("cback"); Click("cnext"); Click("cnext"); Click("cbuy");
        foreach (var category in Mods.In(ModGroup.Extras).Where(cat => Mods.Fits(Catalog.StarterCar, cat)))
        {
            if (category.Id == "flame") break;
            Click("cnext");
        }
        Click("cbuy"); Click("cnext"); Frames(40); Shot("custom-flames");
        Click("cback"); Click("cback"); Click("cback"); Shot("garage-parts");
        app.Ui.Enter(Street.Shops[1]); Frames(5);
        Until(() => app.Meshes.Get(app.Ui.SelectedId ?? Catalog.StarterCar) != null, "dealer mesh"); Frames(20); Shot("dealer");
        // race: countdown, then finish
        var race = Street.Races[0];
        app.Drive(race, null); Until(() => app.State == GameState.Race, "race start"); Frames(30); Shot("countdown");
        var run = app.Run!; run.State = RunState.Done; run.T = 83.4; run.Rivals.ForEach(r => r.Finished = false);
        app.Ui.Finish(run); Frames(2); Shot("results");
        Directory.Delete(saveDir, true);
        return 0;
    }
}
