using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Ui;
using SkiaSharp;

namespace Racer.Game.Platform;

/// <summary>Draws the app icon (1024 x 1024 PNG) from the game's own art: the starter car on a dark plate with the logo's orange dash.</summary>
public static class Icon
{
    public static int Write(string path)
    {
        var meshes = new MeshStore(Paths.DataDir());
        meshes.Ensure(Catalog.StarterCar).Wait();
        var car = CarPreview.Render(meshes, Catalog.ById[Catalog.StarterCar], 0, 2.62, 800, 600)!;
        using var bmp = new SKBitmap(new SKImageInfo(1024, 1024, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var c = new SKCanvas(bmp);
        // macOS icons sit inside an 824 pt plate on a 1024 pt canvas
        var plate = new SKRect(100, 100, 924, 924);
        using (var shadow = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 110), ImageFilter = SKImageFilter.CreateBlur(14, 14) })
            c.DrawRoundRect(new SKRect(plate.Left, plate.Top + 14, plate.Right, plate.Bottom + 14), 185, 185, shadow);
        using (var fill = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, plate.Top), new SKPoint(0, plate.Bottom), [new SKColor(0x2d, 0x31, 0x42), new SKColor(0x11, 0x13, 0x1a)], SKShaderTileMode.Clamp) })
            c.DrawRoundRect(plate, 185, 185, fill);
        c.Save();
        c.ClipRoundRect(new SKRoundRect(plate, 185, 185), SKClipOperation.Intersect, true);
        // the logo, tilted like the title screen's
        c.Save();
        c.Translate(190, 470);
        c.Concat(SKMatrix.CreateSkew((float)Math.Tan(-9 * Math.PI / 180), 0));
        Text.Draw(c, "2-5", 0, 6, Face.Disp900, 330, new SKColor(0, 0, 0, 90), -18, Align.Left, -.25f);
        Text.Draw(c, "2-5", 0, 0, Face.Disp900, 330, new SKColor(0xf3, 0xf0, 0xe6), -18, Align.Left, -.25f);
        using var hot = new SKPaint { Color = new SKColor(0xff, 0x5a, 0x1f), IsAntialias = true };
        float x = 0;
        foreach (var (w, a) in new[] { (300f, 1f), (44f, .75f), (22f, .5f), (11f, .3f) })
        {
            hot.Color = new SKColor(0xff, 0x5a, 0x1f, (byte)(255 * a));
            c.DrawRect(x, 30, w, 22, hot);
            x += w + 18;
        }
        c.Restore();
        using (var img = SKImage.FromPixels(car.PeekPixels()))
            c.DrawImage(img, new SKRect(150, 440, 950, 1040), Pixels.Linear);
        c.Restore();
        using var png = SKImage.FromBitmap(bmp).Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, png.ToArray());
        Console.WriteLine("icon " + path);
        return 0;
    }
}
