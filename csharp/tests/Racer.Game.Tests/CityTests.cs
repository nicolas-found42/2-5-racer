using System.Text.Json;
using Racer.Core;
using Racer.Game.Platform;
using Racer.Game.Render;
using Racer.Game.Render.Gpu;
using Racer.Game.Render.World3D;
using Xunit;
using Xunit.Abstractions;

namespace Racer.Game.Tests;

/// <summary>The city renderer's data, and a frame of it. Cars are picked at random, one from each source game; the seed printed repeats a run.</summary>
public class CityTests(ITestOutputHelper output)
{
    private readonly int _seed = int.TryParse(Environment.GetEnvironmentVariable("RACER_SEED"), out int s) ? s : Random.Shared.Next(1, 100000);

    private CarSpec[] RandomCars()
    {
        var rng = new Random(_seed);
        var cars = WorldShot.Games.Select(g => WorldShot.RandomCar(rng, g)).ToArray();
        output.WriteLine($"RACER_SEED={_seed}: {string.Join(", ", cars.Select(c => c.Id))}");
        return cars;
    }

    [Fact]
    public void EveryMaterialHasItsPicturesAndItsSource()
    {
        string dir = Path.Combine(Paths.DataDir(), "world", "materials");
        using var sources = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "sources.json")));
        foreach (var layer in Enum.GetNames<Layer>().Select(n => n.ToLowerInvariant()))
        {
            Assert.True(File.Exists(Path.Combine(dir, layer + ".color.jpg")) && File.Exists(Path.Combine(dir, layer + ".surface.jpg")), layer);
            var source = sources.RootElement.GetProperty(layer);
            Assert.True(source.TryGetProperty("made by", out _) || source.GetProperty("license").GetString() == "CC0-1.0", layer);
        }
        Assert.Equal(Layers.Count, Enum.GetValues<Layer>().Length);
        Assert.Equal(Layers.Count, Layers.Metres.Length);
    }

    [Fact]
    public void CarSkinsPaintEveryTriangleInItsOwnPlace()
    {
        foreach (var spec in RandomCars())
        {
            var mesh = CarMeshData.Load(Paths.DataDir(), spec.Id, spec.Version);
            var model = CarModel.Get(spec.Id, 0);
            var skin = new CarSkin(model, mesh, CarRaster3D.InspectWheelRig(model, mesh, CarFit.For(spec.Id)).Corner, 1024);
            Assert.True(skin.Vertices.Length > mesh.Indices.Length * 0.9, $"{spec.Id}: {skin.Vertices.Length} of {mesh.Indices.Length} corners");
            Assert.All(skin.Vertices, v => Assert.True(v.Uv.X is > 0 and < 1 && v.Uv.Y is > 0 and < 1 && float.IsFinite(v.Pos.Length()), spec.Id));
            Assert.True(skin.Size is 1024 or 2048 or 4096, $"{spec.Id}: {skin.Size} pixels for {mesh.Indices.Length / 3} triangles");
            int painted = 0;
            for (int i = 0; i < skin.Color.Length; i += 4) if (skin.Color[i + 3] != 0) painted++;
            Assert.True(painted > skin.Size * skin.Size / 5, $"{spec.Id}: only {painted} pixels painted");
        }
    }

    [Fact]
    public async Task TheCityIsLitAndTheCarStandsInIt()
    {
        var spec = RandomCars()[_seed % 5];
        using var r = new Renderer(new MeshStore(Paths.DataDir()));
        await r.Meshes.Ensure(spec.Id);
        r.ResizeView(480, 270, 1);
        var world = WorldData.ForSanDiego();
        var run = Street.FreeRoam(world, spec.Id, new Place { X = 1236 * 7.5, Y = 1587 * 7.5, A = Math.PI / 2 });
        r.UpdateCam(run, 1 / 60.0, true);
        byte[] Picture(double sink)
        {
            run.Car.Sink = sink; // a car that has sunk is not drawn
            for (int i = 0; i < 8; i++) r.RenderFrame(world, run, false, 1 / 60.0);
            return r.Frame.Bytes;
        }
        byte[] without = Picture(1), with = Picture(0);
        int lit = 0, changed = 0;
        for (int i = 0; i < with.Length; i += 4)
        {
            if (with[i] + with[i + 1] + with[i + 2] > 60) lit++;
            if (Math.Abs(with[i] - without[i]) + Math.Abs(with[i + 1] - without[i + 1]) + Math.Abs(with[i + 2] - without[i + 2]) > 40) changed++;
        }
        output.WriteLine($"{(GpuCity.Shared == null ? "software" : "graphics card")}: {lit} lit, {changed} changed by {spec.Id} of {with.Length / 4}");
        Assert.InRange(lit, with.Length / 4 / 10, with.Length / 4);
        Assert.InRange(changed, 1500, with.Length / 4 / 2);
    }
}
