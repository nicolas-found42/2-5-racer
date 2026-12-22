using Racer.Core;
using Racer.Game.Render;

namespace Racer.Game.Platform;

/// <summary>Check isolated parts against the five-view surface samples stored in each CAR3 file.
/// A component in an adjacent voxel is a possible contact, not proof of a watertight seam.</summary>
public static class AttachmentAudit
{
    private static int Key(int x, int y, int z) => x + (y << 10) + (z << 20);
    private static readonly int[] Neighbors = (from x in Enumerable.Range(-1, 3)
                                               from y in Enumerable.Range(-1, 3)
                                               from z in Enumerable.Range(-1, 3)
                                               select Key(x, y, z)).ToArray();

    // Walk the surface of each triangle at half-voxel intervals. Testing only vertices
    // misses long beams with endpoints outside the skin and a contact in the middle.
    private static HashSet<int> Samples(CarKit.Builder kit)
    {
        var samples = new HashSet<int>();
        V3 Vertex(int i)
        {
            int p = kit.Indices[i] * 13;
            return new(kit.Vertices[p], kit.Vertices[p + 1], kit.Vertices[p + 2]);
        }
        for (int i = 0; i < kit.Indices.Count; i += 3)
        {
            var a = Vertex(i);
            var b = Vertex(i + 1);
            var c = Vertex(i + 2);
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Max((a - b).Length, (a - c).Length) * 2));
            for (int row = 0; row <= steps; row++)
            {
                double t = (double)row / steps;
                var start = V3.Lerp(a, b, t);
                var end = V3.Lerp(a, c, t);
                int n = Math.Max(1, (int)Math.Ceiling((end - start).Length * 2));
                for (int j = 0; j <= n; j++)
                {
                    var p = V3.Lerp(start, end, (double)j / n);
                    samples.Add(Key((int)Math.Floor(p.X), (int)Math.Floor(p.Y), (int)Math.Floor(p.Z)));
                }
            }
        }
        return samples;
    }

    public static int Detached(CarKit.Builder kit, CarMeshData mesh) => Detached(kit, Surface(mesh));

    private static int Detached(CarKit.Builder kit, HashSet<int> surface)
    {
        var remaining = Samples(kit);
        var queue = new Queue<int>();
        foreach (int p in remaining)
            if (Neighbors.Any(delta => surface.Contains(p + delta))) queue.Enqueue(p);
        remaining.ExceptWith(queue);
        while (queue.TryDequeue(out int p))
            foreach (int delta in Neighbors)
                if (remaining.Remove(p + delta)) queue.Enqueue(p + delta);
        return remaining.Count;
    }

    private static HashSet<int> Surface(CarMeshData mesh)
    {
        var surface = new HashSet<int>();
        var cells = mesh.Cells;
        for (int i = 0; i < cells.Length; i += 3)
            surface.Add(Key(cells[i], cells[i + 1], cells[i + 2]));
        return surface;
    }

    // Check the actual composed geometry, including the suspension transform.
    // Compare in the original frame so the stock samples are independent of
    // the kit's own shadow boxes.
    internal static string Measure(CarMeshData stock, CarSpec car, CarFit fit, CarLook look)
    {
        if (look.IsStock) return "factory, no additions";
        var (mesh, model) = CarKit.Resolve(stock, CarModel.Get(car.Id), look);
        var result = new List<string>();
        foreach (var cat in Mods.All)
            if (look[cat] > 0 && !cat.IsColor) result.Add(cat.Options[look[cat]].Name);
        if (look.HasGeometry)
        {
            var stance = Stance.For(fit, look);
            var wheels = CarKit.BuildWheels(fit, look, CarKit.BodyRgb(model, look), stance);
            var v = mesh.Vertices;
            int end = v.Length - wheels.Vertices.Count;
            if (end > stock.Vertices.Length)
            {
                var parts = new CarKit.Builder();
                for (int i = stock.Vertices.Length; i < end; i += 13)
                {
                    parts.Vertices.AddRange(v.AsSpan(i, 13));
                    parts.Vertices[^13] -= CarKit.Pad;
                    parts.Vertices[^12] -= CarKit.Pad;
                    parts.Vertices[^11] += (float)stance.Drop;
                }
                for (int i = stock.Indices.Length; i < mesh.Indices.Length - wheels.Indices.Count; i++)
                    parts.Indices.Add(mesh.Indices[i] - stock.Vertices.Length / 13);
                result.Add($"detached body accessory voxels: {Detached(parts, stock)}");
            }
            if (end < v.Length)
            {
                double error = WheelError(fit, v, end, CarKit.Pad);
                result.Add(FormattableString.Invariant($"max wheel centre error: {error:F2} voxels"));
            }
        }
        if (model.Shade is { } shade && (look["decal"] + look["number"] + look["vinyl"] + look["vinyl2"] > 0))
        {
            int changed = 0, samples = 0;
            byte[] pixel = [0, 0, 0, 255];
            foreach (int side in new[] { -1, 1 })
                foreach (bool glass in new[] { false, true })
                    for (double x = fit.SkirtX0; x < fit.SkirtX1; x++)
                        for (double z = shade.Belt + 1; z < fit.H - 2; z++)
                        {
                            double y = fit.Yc + side * fit.Hw * .85;
                            pixel[0] = pixel[1] = pixel[2] = 118;
                            if (glass)
                                shade.Pixel(pixel, 0, true, true, x, y, z, 0, side, 0, .9);
                            if (glass ? pixel[0] != 118 || pixel[1] != 118 || pixel[2] != 118
                                      : shade.LiveryRgb(x, y, z, 0, side, 0) != shade.Paint) changed++;
                            samples++;
                        }
            result.Add($"changed side-window probe samples: {changed}/{samples}");
        }
        return string.Join(", ", result);
    }

    private static double WheelError(CarFit fit, IReadOnlyList<float> v, int first, int pad)
    {
        // Compare the centre of each wheel face's x/z bounds with its measured hub.
        double error = 0;
        for (int axle = 0; axle < 2; axle++)
            foreach (int side in new[] { -1, 1 })
            {
                var w = fit.WheelAt(axle)!.Value;
                double mid = (fit.WheelAt(0)!.Value.X + fit.WheelAt(1)!.Value.X) * .5;
                double minX = double.MaxValue, maxX = double.MinValue, minZ = double.MaxValue, maxZ = double.MinValue;
                for (int i = first; i < v.Count; i += 13)
                {
                    double x = v[i] - pad, z = v[i + 2];
                    if ((x < mid) != (axle == 0) || (v[i + 1] - pad - w.CenterY) * side < 0) continue;
                    minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                    minZ = Math.Min(minZ, z); maxZ = Math.Max(maxZ, z);
                }
                if (minX > maxX) return double.PositiveInfinity;
                double dx = (minX + maxX) / 2 - w.X, dz = (minZ + maxZ) / 2 - w.Z;
                error = Math.Max(error, Math.Sqrt(dx * dx + dz * dz));
            }
        return error;
    }

    // Exercise every style in each wheel category at least once per car.
    // The combinations are cyclic, not an exhaustive Cartesian product.
    public static int Wheels(IEnumerable<string> ids)
    {
        int count = 0, failures = 0;
        double worst = 0;
        foreach (string id in ids)
        {
            var fit = CarFit.For(id)!;
            if (!fit.HasWheels || fit.IsBike) continue;
            var options = Mods.In(ModGroup.Wheels).Where(cat => cat.Fits(fit)).ToArray();
            int variants = options.Max(cat => cat.Options.Length - 1);
            for (int i = 0; i < variants; i++)
            {
                var look = CarLook.Stock;
                foreach (var category in options)
                    look = look.With(category, 1 + i % (category.Options.Length - 1));
                var wheels = CarKit.BuildWheels(fit, look, Catalog.ById[id].Factory, Stance.For(fit, look));
                double error = WheelError(fit, wheels.Vertices, 0, 0);
                count++;
                worst = Math.Max(worst, error);
                if (error <= 1 && wheels.Vertices.TrueForAll(float.IsFinite)) continue;
                Console.WriteLine($"{id} variant={i + 1} wheel error={error:F2}");
                failures++;
            }
        }
        Console.WriteLine($"Checked {count} wheel sets, {failures} suspect. Max centre error {worst:F3} voxels.");
        return failures == 0 ? 0 : 1;
    }

    public static int Run(IEnumerable<string> ids)
    {
        int checkedParts = 0, failures = 0;
        foreach (string id in ids)
        {
            var car = Catalog.ById[id];
            var fit = CarFit.For(id)!;
            if (fit.IsBike) throw new ArgumentException($"Expected a fitted car: {id}");
            var mesh = CarMeshData.Load(Paths.DataDir(), id, car.Version);
            var surface = Surface(mesh);
            foreach (var cat in Mods.All.Where(c => c.Kind == ModKind.Geometry && c.Group != ModGroup.Wheels &&
                                                   c.Id != "kitcolor" && c.Fits(fit)))
                for (int option = 1; option < cat.Options.Length; option++)
                {
                    var look = CarLook.Stock.With(cat, option);
                    var kit = CarKit.Build(fit, look, car.Factory, car.Factory, mesh);
                    int detached = Detached(kit, surface);
                    checkedParts++;
                    if (detached == 0 && kit.Indices.Count > 0) continue;
                    Console.WriteLine($"{id} {cat.Id} {option} detached={detached} triangles={kit.Indices.Count / 3}");
                    failures++;
                }
        }
        Console.WriteLine($"Checked {checkedParts} individual fits, {failures} suspect.");
        return failures == 0 ? 0 : 1;
    }
}
