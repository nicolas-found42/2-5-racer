using Racer.Audio;
using Racer.Core;
using Racer.Game.App;
using Racer.Game.Platform;

namespace Racer.Game.Tests;

/// <summary>A game with no window and no sound, stepped by hand. Menus are pressed through the same entry points the window uses.</summary>
public sealed class Scripted : IDisposable
{
    public readonly Host Host;
    public readonly GameApp App;
    public readonly string Dir = Path.Combine(Path.GetTempPath(), "racer-test-" + Guid.NewGuid());
    private double _t;

    public Scripted(float w = 1000, float h = 700, float dpr = 1)
    {
        var save = new Save(Path.Combine(Dir, "street.v1.json"));
        Host = new Host(Paths.DataDir(), new Synth(), save);
        App = Host.App;
        Host.Resize(w, h, dpr);
        Host.Boot();
        Until(() => App.State == GameState.Attract);
    }

    public Save Save => App.Save;
    public string Screen => App.Ui.Screen;

    /// <summary>Every frame runs and draws the menus; the city behind them is drawn on the last.</summary>
    public void Frames(int n) { while (n-- > 0) { _t += 1.0 / 60; Host.Step(_t, n == 0); } }

    public void Until(Func<bool> done)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!done()) { Frames(1); Thread.Sleep(2); if (sw.Elapsed.TotalSeconds > 60) throw new TimeoutException(); }
    }

    public void Click(string action, string? val = null)
    {
        Assert.True(App.Ui.ClickAction(action, val), $"'{action}' is not on screen '{Screen}'");
        Frames(2);
    }

    public void Key(string code) { App.Ui.KeyDown(code, false); App.Ui.KeyUp(code); Frames(2); }

    public void StartRoam()
    {
        Click("drive");
        if (Screen == "help") Click("go");
        Until(() => App.State == GameState.Race);
        Frames(5);
    }

    public void Dispose()
    {
        Host.Dispose();
        if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
    }
}
