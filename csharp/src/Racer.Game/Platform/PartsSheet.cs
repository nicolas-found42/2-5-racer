using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Platform;

/// <summary>Headless, silent contact sheet of customization options on real cars, for reviewing how they fit.</summary>
public static class PartsSheet
{
    /// <summary>Street and full kits used when no category is named.</summary>
    public static readonly (string Id, int Option)[] StreetKit =
        [("front", 2), ("skirts", 2), ("rear", 2), ("spoiler", 1), ("rims", 1), ("height", 2)];
    public static readonly (string Id, int Option)[] FullKit =
        [("front", 5), ("skirts", 5), ("rear", 5), ("hood", 5), ("spoiler", 5), ("fenders", 3), ("roof", 1), ("canards", 1), ("exhaust", 2),
         ("rims", 9), ("rimsize", 2), ("height", 3), ("offset", 2), ("tint", 2), ("finish", 1), ("vinyl", 5)];

    /// <summary>
    /// One row per car. With a category, the columns are its options (or stock and one option); without one they are
    /// stock, a street kit and a full kit. <paramref name="baseLook"/> is applied to every cell, e.g. "paint=3,finish=1".
    /// </summary>
    public static int Run(string file, IReadOnlyList<string> ids, string? category, double angle, int cellSize = 320, int onlyOption = -1, string? baseLook = null)
    {
        var meshes = new MeshStore(Paths.DataDir());
        var cat = category != null ? Mods.Get(category) : null;
        var start = CarLook.Stock;
        foreach (var kv in (baseLook ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = kv.Split('=');
            start = start.With(Mods.Get(p[0]), int.Parse(p[1]));
        }
        int cols = cat != null ? (onlyOption >= 0 ? 2 : cat.Options.Length) : 3, cell = cellSize, rows = ids.Count, ch = cell * 3 / 4;
        using var sheet = new SKBitmap(cols * cell, rows * ch);
        using var cv = new SKCanvas(sheet);
        cv.Clear(new SKColor(40, 44, 56));
        for (int r = 0; r < rows; r++)
        {
            var car = Catalog.ById[ids[r]];
            meshes.Ensure(car.Id).Wait();
            for (int c = 0; c < cols; c++)
            {
                var look = start;
                if (cat != null) look = look.With(cat, onlyOption >= 0 ? (c == 0 ? 0 : onlyOption) : c);
                else if (c > 0) foreach (var (id, opt) in c == 1 ? StreetKit : FullKit) look = look.With(Mods.Get(id), opt);
                using var shown = CarPreview.Render(meshes, car, 0, angle, cell, ch, null, look);
                cv.DrawBitmap(shown!, c * cell, r * ch);
            }
        }
        using var img = SKImage.FromBitmap(sheet);
        using var data = img.Encode(SKEncodedImageFormat.Png, 90);
        File.WriteAllBytes(file, data.ToArray());
        Console.WriteLine("wrote " + file);
        return 0;
    }
}
