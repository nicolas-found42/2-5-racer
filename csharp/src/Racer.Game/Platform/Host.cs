using Racer.Audio;
using Racer.Core;
using Racer.Game.App;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Platform;

/// <summary>
/// Owns the game and its two picture layers: the world, drawn at a "render density" that may be lower than the screen's, and the
/// menus and HUD, always drawn at the screen's own density so text stays sharp. The window shows the layers; headless runs merge them.
/// </summary>
public sealed class Host : IDisposable
{
    public readonly GameApp App;
    public float W, H, Dpr, RenderDpr;
    public SKBitmap UiBitmap = null!;
    /// <summary>Smoothed milliseconds spent drawing the world and the menus.</summary>
    public double WorldMs = 8, UiMs = 2;
    private SKCanvas _uiCanvas = null!;
    private bool _resized = true;
    /// <summary>Whether the menu layer was redrawn by the last Step (so it needs uploading again).</summary>
    public bool UiChanged;

    public Host(string dataDir, Synth synth, Save save)
    {
        App = new GameApp(save, new MeshStore(dataDir), synth);
    }

    /// <summary>Size in points and the screen's pixels per point.</summary>
    public void Resize(float w, float h, float dpr, float? renderDpr = null)
    {
        W = w; H = h; Dpr = dpr; RenderDpr = renderDpr ?? dpr;
        App.R.ResizeView(w, h, RenderDpr);
        _uiCanvas?.Dispose(); UiBitmap?.Dispose();
        UiBitmap = Pixels.Make((int)Math.Round(w * dpr), (int)Math.Round(h * dpr));
        _uiCanvas = new SKCanvas(UiBitmap);
        _resized = true;
    }

    public void Boot() => App.Boot(W, H, RenderDpr);

    /// <summary>One display frame: advance and draw the world, then the menus on top.</summary>
    public void Step(double now)
    {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        App.Frame(now);
        long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
        UiChanged = App.Ui.ConsumeDirty() || _resized;
        _resized = false;
        if (UiChanged)
        {
            _uiCanvas.Clear(SKColors.Transparent);
            _uiCanvas.Save();
            _uiCanvas.Scale(Dpr);
            App.Ui.Draw(_uiCanvas, W, H, Dpr);
            _uiCanvas.Restore();
        }
        long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
        double f = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        WorldMs += ((t1 - t0) * f - WorldMs) * .05; UiMs += ((t2 - t1) * f - UiMs) * .05;
    }

    /// <summary>Both layers merged at the screen's pixel size, for screenshots.</summary>
    public SKBitmap Composite()
    {
        var bmp = Pixels.Make(UiBitmap.Width, UiBitmap.Height);
        using var cv = new SKCanvas(bmp);
        using (var world = SKImage.FromPixels(App.R.Frame.PeekPixels()))
            cv.DrawImage(world, new SKRect(0, 0, bmp.Width, bmp.Height), Pixels.Nearest);
        if (App.Ui.VeilMode > 0)
        {
            using var strip = Ui.GameUi.VeilStrip(App.Ui.VeilMode);
            using var vi = SKImage.FromPixels(strip.PeekPixels());
            cv.DrawImage(vi, new SKRect(0, 0, bmp.Width, bmp.Height), Pixels.Linear);
        }
        using (var ui = SKImage.FromPixels(UiBitmap.PeekPixels()))
            cv.DrawImage(ui, 0, 0);
        return bmp;
    }

    public void Dispose() { _uiCanvas?.Dispose(); UiBitmap?.Dispose(); App.R.Dispose(); }
}
