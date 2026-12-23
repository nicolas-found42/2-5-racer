using Racer.Audio;
using Racer.Core;
using Racer.Game.App;
using SkiaSharp;

namespace Racer.Game.Platform;

/// <summary>
/// Headless, silent scenario runner: drives the real menus and game through the same entry points the window uses and writes PNGs.
/// A blank frame, or a control that is cut off or covered, fails the run. It never opens a window or an audio device. Each scene stands alone, so several can run at the same time.
/// </summary>
public sealed class Shots : IDisposable
{
    public static readonly string[] Scenes = ["menus", "garage", "bench", "dealer", "race", "freeroam"];

    public static int Run(string outDir, float w, float h, float dpr, string? scene, bool pad)
    {
        Directory.CreateDirectory(outDir);
        foreach (string name in scene == null ? Scenes : [scene])
        {
            using var s = new Shots(outDir, w, h, dpr, pad);
            switch (name)
            {
                case "menus": s.Menus(); break;
                case "garage": s.Garage(); break;
                case "bench": s.Bench(); break;
                case "dealer": s.Dealer(); break;
                case "race": s.Race(); break;
                case "freeroam": s.FreeRoam(); break;
                default: Console.Error.WriteLine("scenes: " + string.Join(", ", Scenes)); return 2;
            }
        }
        return 0;
    }

    private readonly string _out, _dir = Path.Combine(Path.GetTempPath(), "racer-shots-" + Guid.NewGuid());
    private readonly Host _host;
    private readonly GameApp _app;
    private readonly bool _pad;
    private double _t;

    private Shots(string outDir, float w, float h, float dpr, bool pad)
    {
        _out = outDir; _pad = pad;
        _host = new Host(Paths.DataDir(), new Synth(), new Save(Path.Combine(_dir, "street.v1.json")));
        _app = _host.App;
        _host.Resize(w, h, dpr);
        _host.Boot();
        Until(() => _app.State == GameState.Attract, "title");
        Frames(30);
    }

    public void Dispose()
    {
        _host.Dispose();
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    /// <summary>Run the game on by `n` frames and draw the last one.</summary>
    private void Frames(int n, bool draw = true) { while (n-- > 0) { _t += 1.0 / 60; _host.Step(_t, draw && n == 0, draw && n == 0); } }

    private void Until(Func<bool> done, string what)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!done()) { Frames(1); Thread.Sleep(4); if (sw.Elapsed.TotalSeconds > 60) throw new TimeoutException(what); }
    }

    private void Shot(string name)
    {
        if (_pad) _app.Ui.UsePad();
        Frames(2);
        if (_app.Ui.LayoutFault() is { } fault) throw new InvalidOperationException($"{name}: {fault}");
        using var bmp = _host.Composite();
        if (bmp.Pixels.Where((_, i) => i % 97 == 0).Distinct().Take(4).Count() < 4) throw new InvalidOperationException($"{name}: the frame is blank");
        using var pixels = bmp.PeekPixels();
        // light compression: full effort took as long as everything else together
        using var data = pixels.Encode(new SKPngEncoderOptions(SKPngEncoderFilterFlags.Sub, 1));
        File.WriteAllBytes(Path.Combine(_out, name + ".png"), data!.ToArray());
        Console.WriteLine("shot " + name);
    }

    private void Click(string action, string? val = null)
    {
        if (!_app.Ui.ClickAction(action, val)) throw new InvalidOperationException($"no '{action}' on screen '{_app.Ui.Screen}'");
        Frames(3);
    }

    /// <summary>Press a key. Enter and Escape act on what is on screen, so only a run of arrow presses can skip drawing until the last.</summary>
    private void Key(string code, int times = 1)
    {
        while (times-- > 0) { _app.Ui.KeyDown(code, false); _app.Ui.KeyUp(code); Frames(2, times == 0 || !code.StartsWith("Arrow", StringComparison.Ordinal)); }
    }

    private void Drive(Place? race = null)
    {
        _app.Save.D.Intro = true;
        _app.Drive(race, null);
        Until(() => _app.State == GameState.Race, "race");
    }

    private void Shop(int which, double credits)
    {
        Drive();
        _app.Save.D.Credits = credits;
        _app.Ui.Enter(Street.Shops[which]);
        Frames(5);
        Until(() => _app.Meshes.Has(_app.Ui.SelectedId!), "mesh");
        Frames(20);
    }

    private void Menus()
    {
        Shot("title");
        Click("drive"); Shot("first-drive"); Key("Escape");
        _app.Save.D.Intro = true;
        Click("help"); Shot("controls"); Key("Escape");
        Click("settings"); Shot("settings");
        Click("askerase"); Shot("settings-erase"); Key("Escape", 2);
        _app.Save.D.Credits = 6200; _app.Save.D.Street["1"] = new StreetRecord { Place = 1, Time = 71.32 };
        Drive(); Frames(60); Shot("roam");
        Key("Escape"); Shot("pause");
        Key("KeyM"); Shot("map");
        Key("ArrowDown", 2); Shot("map-route"); Key("KeyM");
        var start = Street.Races[1];
        _app.Run!.Car.X = start.X; _app.Run.Car.Y = start.Y; Frames(30); Shot("roam-offer");
        _app.Run.Car.X = Street.Races[2].X; _app.Run.Car.Y = Street.Races[2].Y; Frames(30); Shot("roam-locked");
    }

    private void Garage()
    {
        _app.Save.D.Owned["ford_gt"] = 1;
        Shop(0, 50000); Shot("garage");
        Key("ArrowDown"); Shot("garage-paint");
        Key("KeyE"); Until(() => _app.Meshes.Has("ford_gt"), "mesh"); Frames(20); Shot("garage-second");
        Click("askSell"); Shot("garage-sell"); Key("Escape"); Key("KeyQ");
        Click("custom"); Shot("custom");
        Key("Enter"); Shot("custom-body");
        Key("Enter"); Key("ArrowDown"); Frames(30); Shot("custom-option");
        Key("Enter"); Shot("custom-confirm"); Key("Enter"); Shot("custom-fitted");
        Key("Escape", 2); Key("ArrowDown"); Key("Enter", 2); Key("ArrowDown", 2); Frames(30); Shot("custom-rims");
        Key("Enter", 2); Key("Escape", 2); Key("ArrowDown"); Key("Enter", 2); Key("ArrowDown", 8); Frames(20); Shot("custom-paint");
        Key("Enter", 2); Key("Escape", 2); Key("ArrowDown", 2); Key("Enter"); Shot("custom-extras");
    }

    private void Bench()
    {
        Shop(0, 50000);
        Click("custom"); Click("bench"); Frames(10); Shot("bench-parts");
        Key("Enter"); Shot("bench-confirm"); Key("Escape");
        Key("ArrowDown", 9); Key("KeyE"); Key("ArrowRight"); Shot("bench-shop-cabin");
        Click("bpage", "0"); while (_app.Ui.BenchSlot != "fw") Key("ArrowDown");
        Key("KeyV"); Key("ArrowRight", 3); Shot("bench-shop-rims");
        Click("bpage", "2"); Shot("bench-storage-empty");
        Click("bpage", "3"); Key("ArrowDown", 4); Key("ArrowRight", 18); Shot("bench-tuning");
        Click("bpage", "4"); Frames(10); Key("ArrowDown"); Key("ArrowRight", 3); Shot("bench-decals");
    }

    private void Dealer()
    {
        Shop(1, 9000); Shot("dealer");
        Key("ArrowRight", 125); Until(() => { Frames(12); return _app.Meshes.Has(_app.Ui.SelectedId!); }, "mesh"); Frames(5); Shot("dealer-short");
        Key("ArrowLeft", 125); Key("ArrowDown", 12); Until(() => { Frames(12); return _app.Meshes.Has(_app.Ui.SelectedId!); }, "mesh"); Frames(5);
        Click("buy"); Shot("dealer-confirm"); Key("Enter"); Frames(20); Shot("dealer-owned");
        Click("search"); foreach (char ch in "mustang") _app.Ui.TextInput(ch.ToString()); Frames(40); Shot("dealer-search");
        _app.Ui.TextInput("zzz"); Frames(3); Shot("dealer-none");
    }

    private void Race()
    {
        Drive(Street.Races[0]); Frames(30); Shot("race-count");
        var run = _app.Run!;
        for (int i = 0; i < 20 && run.State != RunState.Run; i++) Frames(30, false);
        Frames(5); Shot("race-go");
        _app.Keys.Up = true; Frames(170); Shot("race");
        Frames(520); Shot("race-stuck"); _app.Keys.Up = false; Frames(4);
        Key("Escape"); Shot("race-pause"); Click("help"); Shot("race-controls"); Key("Escape", 2);
        run.State = RunState.Done; run.T = 83.4; run.Rivals.ForEach(r => { r.Finished = false; r.Time = 0; });
        _app.Ui.Finish(run); Shot("results-first");
        Drive(Street.Races[0]); run = _app.Run!; run.State = RunState.Done; run.T = 81.02; run.Rivals[0].Finished = true; run.Rivals[0].Time = 79.88;
        _app.Ui.Finish(run); Shot("results-second");
        _app.Drive(null, null); Frames(1); Shot("loading");
    }

    private void FreeRoam()
    {
        Click("freeroam");
        Until(() => _app.Meshes.Has(_app.Ui.SelectedId!), "freeroam-mesh");
        Frames(12); Shot("freeroam-picker");
        Click("search"); foreach (char ch in "zzzzzz") _app.Ui.TextInput(ch.ToString()); Frames(4); Shot("freeroam-empty");
        Click("dclear");
        Click("search"); foreach (char ch in "mclaren f1") _app.Ui.TextInput(ch.ToString()); Frames(6);
        Until(() => _app.Meshes.Has(_app.Ui.SelectedId!), "freeroam-mclaren");
        Frames(10); Click("fr-drive");
        Until(() => _app.State == GameState.Race, "freeroam-drive");
        _app.Keys.Up = true; Frames(40); _app.Keys.Up = false; Frames(4);
        Shot("freeroam-hud");
        Key("KeyF"); Key("KeyF"); Frames(4); Shot("freeroam-cinestill");
        Key("Escape"); Shot("freeroam-pause");
        Click("help"); Shot("freeroam-controls");
    }
}
