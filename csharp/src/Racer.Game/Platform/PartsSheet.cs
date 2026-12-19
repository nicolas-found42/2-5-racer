using Racer.Core;
using Racer.Game.Render;
using SkiaSharp;

namespace Racer.Game.Platform;

/// <summary>Headless, silent contact sheet: cars wearing every style of one slot, or a full kit, for reviewing the generated parts.</summary>
public static class PartsSheet
{
    /// <summary>One row per car; each column is stock, then style 1.. of the slot, or a full kit when slot is negative.</summary>
    public static int Run(string file, IReadOnlyList<string> ids, int slot, double angle, int cellSize = 320, int onlyStyle = -1)
    {
        var meshes = new MeshStore(Paths.DataDir());
        int cols = slot >= 0 ? (onlyStyle >= 0 ? 2 : Parts.Styles(slot)) : 3, cell = cellSize, rows = ids.Count;
        using var sheet = new SKBitmap(cols * cell, rows * (cell * 3 / 4));
        using var cv = new SKCanvas(sheet);
        cv.Clear(new SKColor(40, 44, 56));
        for (int r = 0; r < rows; r++)
        {
            var car = Catalog.ById[ids[r]];
            meshes.Ensure(car.Id).Wait();
            for (int c = 0; c < cols; c++)
            {
                int[] styles = new int[Parts.Slots];
                int pick = onlyStyle >= 0 ? (c == 0 ? 0 : onlyStyle) : c;
                if (slot >= 0) styles[slot] = pick;
                else if (c > 0) for (int s = 0; s < Parts.Slots; s++) styles[s] = c == 1 ? Math.Min(2, Parts.Styles(s) - 1) : Parts.Styles(s) - 1;
                var loadout = styles.All(s => s == 0) ? null : new Loadout(styles, 0);
                using var shown = CarPreview.Render(meshes, car, 0, angle, cell, cell * 3 / 4, null, loadout);
                cv.DrawBitmap(shown!, c * cell, r * (cell * 3 / 4));
            }
        }
        using var img = SKImage.FromBitmap(sheet);
        using var data = img.Encode(SKEncodedImageFormat.Png, 90);
        File.WriteAllBytes(file, data.ToArray());
        Console.WriteLine("wrote " + file);
        return 0;
    }
}
