using System.Globalization;
using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Render.Gpu;
using Racer.Game.Render.World3D;
using SkiaSharp;

namespace Racer.Game.Platform;

/// <summary>
/// Headless pictures of the city from fixed places, for judging a change to the world. Unless told otherwise each run drives a car picked at
/// random, first a source game and then a car from it, so no one car hides a fault; the seed it prints repeats the run.
/// </summary>
public static class WorldShot
{
    /// <summary>Name, position in metres, and heading in degrees (0 is east, 90 is south).</summary>
    private static readonly (string Name, double X, double Y, double Heading)[] Places =
    [
        ("downtown", 1236, 1587, 90), ("crossing", 1360, 1433, 0), ("avenue", 942, 160, 6), ("harbour", 305, 1216, 96),
        ("east", 2330, 1801, 117), ("hill", 1809, 1002, 55), ("balboa", 1485, 975, -64), ("midway", 849, 1751, -15), ("coast", 118, 1250, 200),
    ];

    public static readonly string[] Games = ["gt_simulation_", "gt4_", "mc3_", "mcla_", ""];

    public static CarSpec RandomCar(Random rng) => RandomCar(rng, Games[rng.Next(Games.Length)]);

    public static CarSpec RandomCar(Random rng, string game)
    {
        var cars = Catalog.Cars.Where(c => game.Length > 0 ? c.Id.StartsWith(game, StringComparison.Ordinal) : !Games.Any(g => g.Length > 0 && c.Id.StartsWith(g, StringComparison.Ordinal))).ToArray();
        return cars[rng.Next(cars.Length)];
    }

    public static int Run(string dir, string? places, string? carId, int? seed, int w, int h, int frames)
    {
        int s = seed ?? Random.Shared.Next(1, 100000);
        var rng = new Random(s);
        var spec = carId == null ? RandomCar(rng) : Catalog.ById[carId];
        Console.WriteLine($"car {spec.Id} ({spec.Name}), seed {s}, drawn by {(GpuCity.Shared == null ? "software" : "the graphics card")}");
        Directory.CreateDirectory(dir);
        using var renderer = new Renderer(new MeshStore(Paths.DataDir()));
        renderer.Meshes.Ensure(spec.Id).Wait();
        renderer.ResizeView(w, h, 1);
        var world = WorldData.ForSanDiego();
        int blank = 0;
        foreach (var p in Pick(places))
        {
            var run = Street.FreeRoam(world, spec.Id, new Place { X = p.X * 7.5, Y = p.Y * 7.5, A = p.Heading * Math.PI / 180 });
            // No physics runs here, so lay the car on the slope as a step would.
            var (pitch, roll) = world.SanDiego!.SlopeAt(run.Car.X, run.Car.Y, run.Car.A);
            (run.Car.SlopePitch, run.Car.SlopeRoll) = (-pitch, -roll);
            renderer.World3D.Reset();
            renderer.UpdateCam(run, 1 / 60.0, true);
            var clock = System.Diagnostics.Stopwatch.StartNew(); double first = 0;
            for (int i = 0; i < frames; i++)
            {
                renderer.UpdateCam(run, 1 / 60.0, false);
                renderer.RenderFrame(world, run, false, 1 / 60.0);
                if (i == 0) { first = clock.Elapsed.TotalMilliseconds; clock.Restart(); }
            }
            using var data = SKImage.FromBitmap(renderer.Frame).Encode(SKEncodedImageFormat.Png, 90);
            File.WriteAllBytes(Path.Combine(dir, p.Name + ".png"), data.ToArray());
            if (!Lit(renderer.Frame)) { blank++; Console.Error.WriteLine($"error: {p.Name} is blank"); }
            Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{p.Name}: {clock.Elapsed.TotalMilliseconds / Math.Max(1, frames - 1):F1} ms a frame ({first:F0} ms for the first)"));
        }
        return blank == 0 ? 0 : 1;
    }

    /// <summary>Whether a fair part of the picture is neither black nor burnt out.</summary>
    private static bool Lit(SKBitmap picture)
    {
        var px = picture.GetPixelSpan(); int lit = 0, seen = 0;
        for (int i = 0; i + 3 < px.Length; i += 4 * 97, seen++) if (px[i] + px[i + 1] + px[i + 2] is > 24 and < 740) lit++;
        return lit * 5 > seen;
    }

    private static IEnumerable<(string Name, double X, double Y, double Heading)> Pick(string? places)
    {
        if (places == null) return Places;
        return places.Split(';').Select((p, i) =>
        {
            if (Places.FirstOrDefault(q => q.Name == p) is { Name: not null } known) return known;
            var v = p.Split(',').Select(t => double.Parse(t, CultureInfo.InvariantCulture)).ToArray();
            return ($"at{i}", v[0], v[1], v[2]);
        });
    }
}
