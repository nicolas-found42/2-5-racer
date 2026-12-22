using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Ui;
using SkiaSharp;

namespace Racer.Game.Platform;

/// <summary>Draws the app icon (1024 x 1024 PNG) from the game's own art: the starter car on asphalt, under the name with its yellow lane dash.</summary>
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
        using (var fill = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, plate.Top), new SKPoint(0, plate.Bottom), [new SKColor(0x3a, 0x3e, 0x44), new SKColor(0x17, 0x19, 0x1c)], SKShaderTileMode.Clamp) })
            c.DrawRoundRect(plate, 185, 185, fill);
        c.Save();
        c.ClipRoundRect(new SKRoundRect(plate, 185, 185), SKClipOperation.Intersect, true);
        const float size = 430;
        float w = GameUi.Wordmark(c, 0, -2000, size, "");
        GameUi.Wordmark(c, 512 - w / 2, 480, size, "");
        using (var img = SKImage.FromPixels(car.PeekPixels()))
            c.DrawImage(img, new SKRect(150, 440, 950, 1040), Pixels.Linear);
        c.Restore();
        using var png = SKImage.FromBitmap(bmp).Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, png.ToArray());
        Console.WriteLine("icon " + path);
        return 0;
    }
}
