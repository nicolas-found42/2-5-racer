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
        float k = GameUi.UiScale(1000, 700);
        Assert.Equal(Col.Paint, g.Host.UiBitmap.GetPixel(500 - (int)(20 * k), (int)(134 * k)));
        g.Frames(200);
        g.Frames(2);
        // faded away: the message box sits 128 layout units down, over open city
        var bmp = g.Host.UiBitmap;
        Assert.NotEqual(Col.Paint, bmp.GetPixel(bmp.Width / 2 - (int)(20 * GameUi.UiScale(bmp.Width, bmp.Height)), (int)(134 * GameUi.UiScale(bmp.Width, bmp.Height))));
    }

    [Fact]
    public void ChangingFiguresNeverShuffle()
    {
        foreach (var face in new[] { Face.Disp800, Face.Disp900 })
            Assert.Equal(Text.MeasureFigures("1:11.11", face, 40), Text.MeasureFigures("0:48.90", face, 40), 3);
    }

    [Fact]
    public void ReadingTextHasEnoughContrast()
    {
        static double Lum(SKColor c)
        {
            static double L(byte v) { double s = v / 255.0; return s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4); }
            return .2126 * L(c.Red) + .7152 * L(c.Green) + .0722 * L(c.Blue);
        }
        static double Ratio(SKColor a, SKColor b) { double x = Lum(a), y = Lum(b); return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05); }
        foreach (var ground in new[] { Col.Night, Col.Rail, Col.Raised })
            foreach (var ink in new[] { Col.Paint, Col.Dim, Col.Faint, Col.Lane, Col.Good, Col.Bad })
                Assert.True(Ratio(ink, ground) >= 4.5, $"{ink} on {ground} is {Ratio(ink, ground):0.00}");
        Assert.True(Ratio(Col.OnLane, Col.Lane) >= 4.5);
    }

    [Fact]
    public void TextMeasuresWithLetterSpacingAndFallback()
    {
        float plain = Text.Measure("RACER", Face.Disp900, 40), spaced = Text.Measure("RACER", Face.Disp900, 40, 4);
        Assert.Equal(plain + 5 * 4, spaced, 2);
        Assert.True(Text.Measure("↑↓←→", Face.Body700, 12) > 20); // arrows come from a system face
        Assert.Equal(["one two", "three"], Text.Wrap("one two three", Face.Body500, 16, Text.Measure("one two", Face.Body500, 16) + 1));
    }
}
