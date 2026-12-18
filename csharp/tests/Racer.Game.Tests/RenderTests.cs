using Racer.Core;
using Racer.Game.App;
using Racer.Game.Render;
using Racer.Game.Ui;
using SkiaSharp;

namespace Racer.Game.Tests;

public class RenderTests
{
    [Fact]
    public void StarterCarMeshLoadsAndPassesItsChecksum()
    {
        var spec = Catalog.ById[Catalog.StarterCar];
        var mesh = CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), spec.Id, spec.Version);
        Assert.True(mesh.Vertices.Length > 0); Assert.True(mesh.Indices.Length > 0); Assert.True(mesh.Cells.Length > 0);
    }

    [Fact]
    public void ATamperedMeshIsRejected()
    {
        var spec = Catalog.ById[Catalog.StarterCar];
        Assert.Throws<InvalidDataException>(() => CarMeshData.Load(Racer.Game.Platform.Paths.DataDir(), spec.Id, "0000000000000000"));
    }

    [Fact]
    public void EveryScreenDrawsAtSmallAndRetinaSizes()
    {
        foreach (var (w, h, dpr) in new[] { (800f, 520f, 1f), (1440f, 900f, 2f) })
        {
            using var g = new Scripted(w, h, dpr);
            Assert.True(g.Host.UiBitmap.Width == (int)(w * dpr));
            var seen = new List<string> { g.Screen };
            g.Click("help"); seen.Add(g.Screen); g.Key("Escape");
            g.Click("settings"); seen.Add(g.Screen); g.Key("Escape");
            g.StartRoam(); seen.Add("hud");
            g.Key("Escape"); seen.Add(g.Screen);
            g.Click("map"); seen.Add(g.Screen); g.Key("KeyM");
            g.App.Ui.Enter(Street.Shops[0]); g.Frames(10); seen.Add(g.Screen);
            g.App.Ui.Enter(Street.Shops[1]); g.Frames(10); seen.Add(g.Screen);
            Assert.Equal(["title", "help", "settings", "hud", "pause", "map", "garage", "dealer"], seen);
            // something was actually drawn: the menu layer is not blank
            Assert.Contains(g.Host.UiBitmap.Pixels, p => p.Alpha > 0);
        }
    }

    [Fact]
    public void TheWorldFrameIsNotBlank()
    {
        using var g = new Scripted();
        g.StartRoam(); g.Frames(10);
        var px = g.App.R.Frame.Pixels;
        Assert.True(px.Select(p => (p.Red, p.Green, p.Blue)).Distinct().Count() > 50);
    }

    [Fact]
    public void ToastShowsAndFades()
    {
        using var g = new Scripted();
        g.App.Ui.Toast("Car sold");
        g.Frames(30);
        Assert.Contains(g.Host.UiBitmap.Pixels, p => p.Alpha > 200);
        g.Frames(200);
        g.Frames(2);
        // faded away: the title still draws, but the toast box (paper colour near 44 % of the height) is gone
        var bmp = g.Host.UiBitmap;
        Assert.NotEqual(new SKColor(0xf3, 0xf0, 0xe6), bmp.GetPixel(bmp.Width / 2, (int)(bmp.Height * .44) + 8));
    }

    [Fact]
    public void VeilStripFadesTheWayTheStylesheetDoes()
    {
        using var plain = GameUi.VeilStrip(1); using var title = GameUi.VeilStrip(2);
        Assert.InRange(plain.GetPixel(0, 0).Alpha, 196, 202); Assert.InRange(plain.GetPixel(0, 255).Alpha, 227, 233);
        Assert.InRange(title.GetPixel(0, 0).Alpha, 62, 66); Assert.InRange(title.GetPixel(0, 87).Alpha, 11, 15); Assert.InRange(title.GetPixel(0, 255).Alpha, 207, 211);
    }

    [Fact]
    public void TextMeasuresWithLetterSpacingAndFallback()
    {
        float plain = Text.Measure("RACER", Face.Disp900, 40), spaced = Text.Measure("RACER", Face.Disp900, 40, 4);
        Assert.Equal(plain + 5 * 4, spaced, 2);
        Assert.True(Text.Measure("↑↓←→", Face.Pix, 12) > 20); // arrows come from a system face
        Assert.Equal(["one two", "three"], Text.Wrap("one two three", Face.Body500, 16, Text.Measure("one two", Face.Body500, 16) + 1));
    }
}
