using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Ui;
using SkiaSharp;

namespace Racer.Game.Platform;

/// <summary>Renders per-car audit sheets: three 2x2 studio sheets covering body, chassis/extras and paint/livery.</summary>
public static class AuditSheet
{
    private sealed record Tile(string Label, CarLook Look, double Angle, double Elevation);

    private static uint Hash(string s)
    {
        uint h = 2166136261;
        foreach (char c in s) { h ^= c; h *= 16777619; }
        return h;
    }

    /// <summary>Deterministic option pick so repeated audit runs and successive random car sets cover different styles.</summary>
    private static int Pick(string carId, string key, int count, int min = 1) => min + (int)(Hash(carId + "|" + key) % (uint)count);

    private static CarLook Make(string carId, params (string Id, int Option)[] items)
    {
        var look = CarLook.Stock;
        foreach (var (id, option) in items)
        {
            if (!Mods.ById.TryGetValue(id, out var cat) || !Mods.Fits(carId, cat)) continue;
            look = look.With(cat, Math.Clamp(option, 0, cat.Options.Length - 1));
        }
        return look;
    }

    private static int MaxHeight(CarFit fit) => Math.Clamp(Mods.DropRoom(fit), 0, 4);
    private static int MidHeight(CarFit fit) => Math.Min(2, MaxHeight(fit));

    private static List<Tile[]> BuildSheets(CarSpec car, CarFit fit)
    {
        string id = car.Id;
        int front = Pick(id, "front", 5), skirts = Pick(id, "skirts", 5), rear = Pick(id, "rear", 5);
        int hood = Pick(id, "hood", 5), spoiler = Pick(id, "spoiler", 5), fenders = Pick(id, "fenders", 4);
        int roof = Pick(id, "roof", 5), canards = Pick(id, "canards", 3), exhaust = Pick(id, "exhaust", 6);
        int rims = Pick(id, "rims", 16), rimsize = Pick(id, "rimsize", 4);
        int room = MaxHeight(fit);
        int height = room == 0 ? 0 : Math.Clamp(Pick(id, "height", room), 1, room);
        int offset = Pick(id, "offset", 3), tint = Pick(id, "tint", 8);

        var street = Make(id, ("front", 2), ("skirts", 2), ("rear", 2), ("spoiler", 1), ("rims", 1), ("height", MidHeight(fit)));
        var full = Make(id, ("front", front), ("skirts", skirts), ("rear", rear), ("hood", hood), ("spoiler", spoiler),
            ("fenders", fenders), ("roof", roof), ("canards", canards), ("exhaust", exhaust),
            ("rims", rims), ("rimsize", rimsize), ("height", height), ("offset", offset), ("tint", tint));

        int wRims = Pick(id, "wrims", 16), wSize = Pick(id, "wrimsize", 4);
        var wheels = Make(id, ("rims", wRims), ("rimsize", wSize), ("rimcolor", Pick(id, "rimcolor", 10)),
            ("rimlip", Pick(id, "rimlip", 10)), ("tyres", Pick(id, "tyres", 5)), ("calipers", Pick(id, "calipers", 8)),
            ("rotors", Pick(id, "rotors", 5)), ("height", height), ("offset", Pick(id, "woffset", 3)),
            ("camber", Pick(id, "camber", 4)), ("width", Pick(id, "width", 4)), ("spinners", Pick(id, "spinners", 4)),
            ("caps", Pick(id, "caps", 7)));

        var frontExtras = Make(id, ("grille", Pick(id, "grille", 5)), ("mirrors", Pick(id, "mirrors", 5)),
            ("headlightcovers", Pick(id, "headlightcovers", 5)), ("wipers", Pick(id, "wipers", 4)),
            ("towhook", Pick(id, "towhook", 4)), ("bonnetpins", Pick(id, "bonnetpins", 5)));
        var rearExtras = Make(id, ("plate", Pick(id, "plate", 5)), ("plateframe", Pick(id, "plateframe", 5)),
            ("tailcovers", Pick(id, "tailcovers", 5)), ("aerial", Pick(id, "aerial", 4)), ("exhaust", Pick(id, "rearexhaust", 6)));

        int paintIdx = Pick(id, "paint", 38);
        int finish = Pick(id, "finish", 7);
        var paintFinish = Make(id, ("paint", paintIdx), ("finish", finish));
        int vinyl = Pick(id, "vinyl", 17), vinyl2 = Pick(id, "vinyl2", 15);
        var vinylLook = Make(id, ("paint", Pick(id, "vinylpaint", 38, 0)), ("finish", Pick(id, "vinylfinish", 7, 0)),
            ("vinyl", vinyl), ("vinylcolor", Pick(id, "vinylcolor", 18, 0)),
            ("vinyl2", vinyl2), ("vinyl2color", Pick(id, "vinyl2color", 18, 0)),
            ("vinyl2x", Pick(id, "vinyl2x", 5, 0)), ("vinyl2y", Pick(id, "vinyl2y", 5, 0)),
            ("vinyl2scale", Pick(id, "vinyl2scale", 6, 0)), ("vinyl2rotate", Pick(id, "vinyl2rotate", 7, 0)));
        var decalLook = Make(id, ("paint", Pick(id, "decalpaint", 38, 0)), ("finish", Pick(id, "decalfinish", 7, 0)),
            ("decal", Pick(id, "decal", 9)), ("decalcolor", Pick(id, "decalcolor", 18, 0)),
            ("decalx", 2), ("decaly", Pick(id, "decaly", 5, 0)), ("decalscale", Pick(id, "decalscale", 6, 0)),
            ("decalrotate", Pick(id, "decalrotate", 7, 0)),
            ("number", Pick(id, "number", 28)), ("numbercolor", Pick(id, "numbercolor", 18, 0)),
            ("numberx", 1), ("numbery", Pick(id, "numbery", 5, 0)));
        var lighting = Make(id, ("tint", Pick(id, "tint", 9, 0)), ("headlights", Pick(id, "headlights", 5, 0)),
            ("taillights", Pick(id, "taillights", 5, 0)), ("neon", Pick(id, "neon", 10, 0)),
            ("neonmode", Pick(id, "neonmode", 4, 0)), ("flame", Pick(id, "flame", 7, 0)));

        return
        [
            // Image 1: body and kits.
            [
                new("Stock reference · front 3/4", CarLook.Stock, 0.62, 0.24),
                new("Street kit · front 3/4", street, 0.62, 0.24),
                new("Full kit · front 3/4", full, 0.62, 0.24),
                new("Full kit · rear 3/4", full, 3.76, 0.24),
            ],
            // Image 2: side silhouette, wheels and exterior extras.
            [
                new("Full kit · side", full, 0.12, 0.18),
                new("Wheels & stance", wheels, 0.34, 0.18),
                new("Front extras", frontExtras, 0.62, 0.22),
                new("Rear extras", rearExtras, 3.76, 0.22),
            ],
            // Image 3: paint, livery, tints and effects.
            [
                new("Paint & finish", paintFinish, 0.62, 0.24),
                new("Vinyl layers", vinylLook, 0.62, 0.24),
                new("Decals & race number", decalLook, 0.62, 0.24),
                new("Tint, lights & effects", lighting, 0.62, 0.26),
            ],
        ];
    }

    /// <summary>One audit tile's look rendered large: sheet 1..3, index 0..3.</summary>
    public static int ViewTile(string file, string id, int sheet, int idx, int w, int h)
    {
        var car = Catalog.ById[id];
        var fit = CarFit.For(id)!;
        var tile = BuildSheets(car, fit)[sheet - 1][idx];
        var parts = new List<string>();
        foreach (var cat in Mods.All) { int v = tile.Look[cat]; if (v != 0) parts.Add($"{cat.Id}={v}({cat.Options[v].Name})"); }
        Console.WriteLine($"tile {tile.Label}: {string.Join(", ", parts)}");
        var meshes = new MeshStore(Paths.DataDir());
        meshes.Ensure(id).Wait();
        using var bmp = new SKBitmap(w, h);
        using var cv = new SKCanvas(bmp);
        cv.Clear(new SKColor(104, 110, 126));
        using var shown = CarPreview.RenderView(meshes, car, 0, tile.Angle, tile.Elevation, w, h, null, tile.Look, 0.9);
        if (shown != null) cv.DrawBitmap(shown, 0, 0);
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 92);
        File.WriteAllBytes(file, data.ToArray());
        return 0;
    }

    public static int Run(string dir, IReadOnlyList<string> ids, int cell = 700, bool stock = false, bool measure = false)
    {
        Directory.CreateDirectory(dir);
        var meshes = new MeshStore(Paths.DataDir());
        using var bar = new SKPaint { IsAntialias = true };
        foreach (string id in ids)
        {
            var car = Catalog.ById[id];
            var fit = CarFit.For(id);
            if (fit == null || fit.IsBike) throw new ArgumentException($"Expected a fitted car: {id}");
            meshes.Ensure(id).Wait();
            var groups = BuildSheets(car, fit);
            var observations = new List<string>();
            for (int sheetIdx = 0; sheetIdx < groups.Count; sheetIdx++)
            {
                var tiles = groups[sheetIdx];
                int cols = 2, rows = (tiles.Length + cols - 1) / cols;
                using var sheet = new SKBitmap(cols * cell, rows * cell);
                using var cv = new SKCanvas(sheet);
                cv.Clear(new SKColor(88, 94, 110));
                for (int i = 0; i < tiles.Length; i++)
                {
                    var tile = tiles[i];
                    if (measure)
                        observations.Add(tile.Label + " — " + AttachmentAudit.Measure(meshes.Get(id)!, car, fit, stock ? CarLook.Stock : tile.Look));
                    int c = i % cols, r = i / cols;
                    float x = c * cell, y = r * cell;
                    bar.Color = i % 2 == 0 ? new SKColor(96, 102, 118) : new SKColor(103, 109, 125);
                    cv.DrawRect(x, y, cell, cell, bar);
                    using var shown = CarPreview.RenderView(meshes, car, 0, tile.Angle, tile.Elevation, cell, cell, null, stock ? CarLook.Stock : tile.Look)
                        ?? throw new InvalidOperationException($"Missing mesh for {id}");
                    cv.DrawBitmap(shown, x, y);
                    float tagW = Math.Min(cell - 16, Text.Measure(tile.Label.ToUpperInvariant(), Face.Body700, 16, .3f) + 20);
                    bar.Color = new SKColor(17, 13, 33, 235);
                    cv.DrawRect(x + 8, y + 8, tagW, 28, bar);
                    Text.Draw(cv, tile.Label.ToUpperInvariant(), x + 18, y + 28, Face.Body700, 16, new SKColor(255, 246, 222), .3f);
                }
                using var img = SKImage.FromBitmap(sheet);
                using var data = img.Encode(SKEncodedImageFormat.Png, 90);
                File.WriteAllBytes(Path.Combine(dir, $"{id}-{sheetIdx + 1}.png"), data.ToArray());
            }
            if (measure) File.WriteAllLines(Path.Combine(dir, id + "-measurements.txt"), observations);
            Console.WriteLine("audit " + id);
        }
        return 0;
    }

    /// <summary>One category's options on one car, laid out in a labelled grid at a fitting angle.</summary>
    public static int RunCategory(string dir, IReadOnlyList<string> ids, string category, int cell = 360, int cols = 6)
    {
        Directory.CreateDirectory(dir);
        var cat = Mods.Get(category);
        var meshes = new MeshStore(Paths.DataDir());
        double angle = FocusAngle(cat.Focus), elevation = cat.Focus == ModFocus.Top ? 0.6 : cat.Focus == ModFocus.Wheel ? 0.16 : 0.24;
        int rows = (cat.Options.Length + cols - 1) / cols;
        using var bar = new SKPaint { IsAntialias = true };
        foreach (string id in ids)
        {
            var car = Catalog.ById[id];
            if (!Mods.Fits(id, cat)) continue;
            meshes.Ensure(id).Wait();
            using var sheet = new SKBitmap(cols * cell, rows * cell);
            using var cv = new SKCanvas(sheet);
            cv.Clear(new SKColor(88, 94, 110));
            for (int i = 0; i < cat.Options.Length; i++)
            {
                int c = i % cols, r = i / cols;
                float x = c * cell, y = r * cell;
                bar.Color = (c + r) % 2 == 0 ? new SKColor(96, 102, 118) : new SKColor(103, 109, 125);
                cv.DrawRect(x, y, cell, cell, bar);
                var look = CarLook.Stock.With(cat, i);
                using var shown = CarPreview.RenderView(meshes, car, 0, angle, elevation, cell, cell, null, look);
                if (shown != null) cv.DrawBitmap(shown, x, y);
                string label = $"{i} {cat.Options[i].Name}".ToUpperInvariant();
                float tagW = Math.Min(cell - 16, Text.Measure(label, Face.Body700, 13, .3f) + 18);
                bar.Color = new SKColor(17, 13, 33, 225);
                cv.DrawRect(x + 8, y + 8, tagW, 22, bar);
                Text.Draw(cv, label, x + 17, y + 24, Face.Body700, 13, new SKColor(255, 246, 222), .3f);
            }
            using var img = SKImage.FromBitmap(sheet);
            using var data = img.Encode(SKEncodedImageFormat.Png, 90);
            File.WriteAllBytes(Path.Combine(dir, id + "-" + category + ".png"), data.ToArray());
            Console.WriteLine("audit " + id + " " + category);
        }
        return 0;
    }

    /// <summary>One large studio render of a car with a look given as "paint=8,finish=1,front=5".</summary>
    public static int View(string file, string id, string lookSpec, double angle, double elevation, int w, int h)
    {
        var car = Catalog.ById[id];
        var meshes = new MeshStore(Paths.DataDir());
        meshes.Ensure(id).Wait();
        var look = CarLook.Stock;
        foreach (var kv in lookSpec.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = kv.Split('=');
            look = look.With(Mods.Get(p[0]), int.Parse(p[1]));
        }
        using var bmp = new SKBitmap(w, h);
        using var cv = new SKCanvas(bmp);
        cv.Clear(new SKColor(104, 110, 126));
        using var shown = CarPreview.RenderView(meshes, car, 0, angle, elevation, w, h, null, look, 0.9);
        if (shown != null) cv.DrawBitmap(shown, 0, 0);
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 92);
        File.WriteAllBytes(file, data.ToArray());
        return 0;
    }

    private static double FocusAngle(ModFocus f) => f switch
    {
        ModFocus.Front => 0.62,
        ModFocus.Rear => 3.76,
        ModFocus.Side => 0.12,
        ModFocus.Top => 0.55,
        ModFocus.Wheel => 0.34,
        _ => 0.62,
    };
}
