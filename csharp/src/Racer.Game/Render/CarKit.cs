using System.Runtime.CompilerServices;
using Racer.Core;

namespace Racer.Game.Render;

/// <summary>
/// Cosmetic customization. A car's mesh stays untouched; parts are generated from its measured surface
/// (see tools/car_fit.py and tools/car_mesh_fit.py), appended to a copy of the mesh, the body is lowered
/// or the wheels pushed out by moving copied vertices, and paint, vinyls and tints are applied per pixel
/// by the projector. Nothing here is modelled per car: every part is built from the car's own measurements.
/// </summary>
public static partial class CarKit
{
    /// <summary>Voxels added around the car on x and y so parts can stick out of the body and still use byte shadow cells.</summary>
    public const int Pad = 10;

    /// <summary>Composites kept per car. Each holds a copy of the body mesh, so browsing styles in the garage must not pile them up.</summary>
    public const int Keep = 4;
    private sealed class Composites
    {
        public readonly Dictionary<string, (CarMeshData Mesh, CarModel Model)> ByKey = [];
        public readonly Queue<string> Order = new();
        public readonly Dictionary<string, CarModel> Shaded = [];
    }
    private static readonly ConditionalWeakTable<CarMeshData, Composites> Cache = new();

    /// <summary>The body colour a look paints the car: the paint-shop colour, else the showroom paint.</summary>
    public static int BodyRgb(CarModel model, CarLook? look)
    {
        int pick = look?[Mods.Get("paint")] ?? 0;
        if (pick > 0) return Mods.PaintColors[pick].Rgb;
        return model.Paint != 0 ? model.Paint : model.Spec.Factory;
    }

    /// <summary>The colour a "follow the body" swatch resolves to, or the swatch itself.</summary>
    public static int Swatch(ModCategory c, int option, int body)
    {
        int rgb = c.Options[Math.Clamp(option, 0, c.Options.Length - 1)].Rgb;
        return rgb < 0 ? body : rgb;
    }

    /// <summary>The mesh and model to draw: the car itself when stock, otherwise a composite and/or a shaded model.</summary>
    public static (CarMeshData Mesh, CarModel Model) Resolve(CarMeshData mesh, CarModel model, CarLook? look)
    {
        if (look == null || look.IsStock || CarFit.For(model.Spec.Id) is not { } fit) return (mesh, model);
        int body = BodyRgb(model, look);
        var table = Cache.GetOrCreateValue(mesh);
        lock (table)
        {
            var made = (mesh, model);
            if (look.HasGeometry)
            {
                string key = look.GeometryKey + "|" + body;
                if (!table.ByKey.TryGetValue(key, out made))
                {
                    made = Compose(mesh, model, fit, look, body);
                    table.ByKey[key] = made; table.Order.Enqueue(key);
                    while (table.Order.Count > Keep)
                    {
                        string old = table.Order.Dequeue();
                        table.ByKey.Remove(old);
                        foreach (var k in table.Shaded.Keys.Where(k => k.StartsWith(old + "#", StringComparison.Ordinal)).ToList()) table.Shaded.Remove(k);
                    }
                }
            }
            string shadeKey = (look.HasGeometry ? look.GeometryKey + "|" + body : "stock") + "#" + look.Key + "|" + model.Paint;
            if (!table.Shaded.TryGetValue(shadeKey, out var shaded))
            {
                if (table.Shaded.Count > 4 * Keep) table.Shaded.Clear();
                shaded = table.Shaded[shadeKey] = CarShade.Apply(made.Item2, fit, look, body, look.HasGeometry ? Pad : 0, mesh);
            }
            return (made.Item1, shaded);
        }
    }

    /// <summary>The kit colour: the swatch, or the body colour for "Body color".</summary>
    public static int KitRgb(CarLook look, int body) => Swatch(Mods.Get("kitcolor"), look[Mods.Get("kitcolor")], body);

    /// <summary>
    /// Builds the body parts alone. When the kit follows the body colour and <paramref name="factory"/> is given, body-coloured
    /// panels are made in the factory colour and flagged paintable, so the projector paints and finishes them like the body.
    /// </summary>
    public static Builder Build(CarFit fit, CarLook look, int body, int factory = -1, CarMeshData? mesh = null)
    {
        int color = KitRgb(look, body);
        bool follows = factory >= 0 && Mods.Get("kitcolor").Options[look["kitcolor"]].Rgb == -2;
        if (follows) color = factory;
        var b = new Builder { Rgb = color, Skin = color, Flags = follows ? 128 : 0, Source = mesh };
        if (look["fenders"] > 1 && fit.HasWheels && look["skirts"] > 0 && !Utility(fit))
            b.SidePanels = new List<V3[]>?[2];
        for (int slot = 0; slot < Mods.BodySlots.Length; slot++)
        {
            int style = look[Mods.BodySlots[slot]];
            if (style <= 0 || !fit.Has((PartSlot)slot)) continue;
            if (look.Build != null && slot is 0 or 2 or 3 && look.Build.At(Mods.BodySlots[slot]) == null) continue;
            switch ((PartSlot)slot)
            {
                case PartSlot.Front: Front(b, fit, style, color); break;
                case PartSlot.Skirts: Skirts(b, fit, style, color); break;
                case PartSlot.Rear: Rear(b, fit, style, color); break;
                case PartSlot.Hood: Hood(b, fit, style, color); break;
                case PartSlot.Spoiler: Spoiler(b, fit, style, color); break;
            }
        }
        if (!fit.IsBike) Extras(b, fit, look, color);
        if (!fit.IsBike) Details(b, fit, look, color);
        if (look.Build != null) Hardware(b, fit, look.Build);
        b.Constrain(fit);
        return b;
    }

    // Skips most of the car before the exact test. The margin is wider than that test's own tolerance.
    private static bool Beside(double a, double b, double c, double at) =>
        (a > at + .01 && b > at + .01 && c > at + .01) || (a < at - .01 && b < at - .01 && c < at - .01);

    /// <summary>Topmost mesh z at (x, y) by vertical ray test over the car triangles (fallback to the fit grid).</summary>
    internal static double MeshTop(CarMeshData? mesh, CarFit fit, double x, double y)
    {
        if (mesh == null) return fit.TopAt(x, y);
        var v = mesh.Vertices; var ix = mesh.Indices;
        double best = double.MinValue;
        const double eps = 1e-6;
        for (int t = 0; t + 2 < ix.Length; t += 3)
        {
            int a = ix[t] * 13, b = ix[t + 1] * 13, c = ix[t + 2] * 13;
            double ax = v[a], ay = v[a + 1], bx = v[b], by = v[b + 1], cx = v[c], cy = v[c + 1];
            if (Beside(ax, bx, cx, x) || Beside(ay, by, cy, y)) continue;
            double det = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy);
            if (Math.Abs(det) < 1e-9) continue;
            double u = ((by - cy) * (x - cx) + (cx - bx) * (y - cy)) / det;
            double w = ((cy - ay) * (x - cx) + (ax - cx) * (y - cy)) / det;
            if (u < -eps || w < -eps || u + w > 1 + eps) continue;
            double z = u * v[a + 2] + w * v[b + 2] + (1 - u - w) * v[c + 2];
            if (z > best) best = z;
        }
        return best > -1e8 ? best : fit.TopAt(x, y);
    }

    /// <summary>Outer half-width of the mesh side surface at (x, z), from XZ-plane triangle hits.</summary>
    internal static double MeshSide(CarMeshData? mesh, CarFit fit, double x, double z, int side, double? fallback = null)
    {
        if (mesh == null) return fit.Hw * 0.8;
        var v = mesh.Vertices; var ix = mesh.Indices;
        double c = fit.Yc, best = -1;
        const double eps = 1e-5;
        for (int t = 0; t + 2 < ix.Length; t += 3)
        {
            int a = ix[t] * 13, b = ix[t + 1] * 13, d = ix[t + 2] * 13;
            double ax = v[a], az = v[a + 2], bx = v[b], bz = v[b + 2], dx = v[d], dz = v[d + 2];
            if (Beside(ax, bx, dx, x) || Beside(az, bz, dz, z)) continue;
            double det = (bx - ax) * (dz - az) - (dx - ax) * (bz - az);
            if (Math.Abs(det) < 1e-9) continue;
            double u = ((x - ax) * (dz - az) - (dx - ax) * (z - az)) / det;
            double w = ((bx - ax) * (z - az) - (x - ax) * (bz - az)) / det;
            if (u < -eps || w < -eps || u + w > 1 + eps) continue;
            double y = u * v[b + 1] + w * v[d + 1] + (1 - u - w) * v[a + 1];
            double off = side * (y - c);
            if (off > best) best = off;
        }
        return best > 0.5 ? best : fallback ?? fit.Hw * 0.8;
    }

    internal static double MeshTopOf(Builder b, CarFit f, double x, double y) =>
        b.Source != null ? Math.Max(0.5, Math.Min(f.H + 1.2, MeshTop(b.Source, f, x, y) + 0.12)) : TopSurf(f, x, y);

    // The interpolated fit grid can bridge an opening (a race nose, pickup bed
    // or open cockpit). Find a nearby solid seat before fitting small hardware.
    private static V3 Seat(Builder b, V3 target, double minZ = 0)
    {
        if (b.Source == null) return target;
        var cells = b.Source.Cells;
        var best = target;
        double distance = double.MaxValue;
        for (int i = 0; i < cells.Length; i += 3)
        {
            if (cells[i + 2] + .5 < minZ) continue;
            var point = new V3(cells[i] + .5, cells[i + 1] + .5, cells[i + 2] + .5);
            var delta = point - target;
            double d = V3.Dot(delta, delta);
            if (d <= 1) return target;
            if (d >= distance) continue;
            distance = d;
            best = point;
        }
        return best;
    }

    // Carry the recessed part of a mounting boss to the shell when a contour
    // crosses a grille cavity or an undercut. Leave flush joints alone.
    private static void Bracket(Builder b, V3 root, double radius)
    {
        var seat = Seat(b, root);
        if ((seat - root).Length <= 1) return;
        Detail(b, Dark, 40, () => b.Tube([root, seat], radius, 6));
    }

    private static (CarMeshData, CarModel) Compose(CarMeshData mesh, CarModel model, CarFit fit, CarLook look, int body)
    {
        using var parts = Build(fit, look, body, model.Spec.Factory, mesh);
        var stance = Stance.For(fit, look);
        using var wheels = BuildWheels(fit, look, body, stance, mesh);
        int count = mesh.Vertices.Length / 13, partCount = parts.Vertices.Count / 13;
        var vertices = new float[mesh.Vertices.Length + parts.Vertices.Count + wheels.Vertices.Count];
        Array.Copy(mesh.Vertices, vertices, mesh.Vertices.Length);
        stance.Move(fit, vertices, mesh.Vertices.Length, look.Build);
        parts.Vertices.CopyTo(vertices, mesh.Vertices.Length);
        double exposure = partCount == 0 ? 1 : DoorExposure(mesh, model, fit);
        for (int i = mesh.Vertices.Length; i < mesh.Vertices.Length + parts.Vertices.Count; i += 13)
        {
            vertices[i + 2] = (float)Math.Max(0.4, vertices[i + 2] - stance.Drop);
            if (((int)vertices[i + 9] & 128) == 0) continue;
            double weight = 1 - Smooth((vertices[i + 2] + stance.Drop - fit.SillZ) / Math.Max(1, fit.HoodZ - fit.SillZ));
            for (int c = 5; c <= 7; c++)
                vertices[i + c] = (float)Math.Min(255, vertices[i + c] * (1 + weight * (exposure - 1)));
        }
        wheels.Vertices.CopyTo(vertices, mesh.Vertices.Length + parts.Vertices.Count);
        var indices = new int[mesh.Indices.Length + parts.Indices.Count + wheels.Indices.Count];
        Array.Copy(mesh.Indices, indices, mesh.Indices.Length);
        if (look.Build != null) HideDetachedWheels(indices, mesh, fit, look.Build);
        HideReplacedStockRims(indices, vertices, mesh, fit, look, stance);
        for (int i = 0; i < vertices.Length; i += 13) { vertices[i] += Pad; vertices[i + 1] += Pad; }
        for (int i = 0; i < parts.Indices.Count; i++) indices[mesh.Indices.Length + i] = parts.Indices[i] + count;
        for (int i = 0; i < wheels.Indices.Count; i++) indices[mesh.Indices.Length + parts.Indices.Count + i] = wheels.Indices[i] + count + partCount;

        var seen = new HashSet<int>(mesh.Cells.Length / 3);
        var cells = new List<byte>(mesh.Cells.Length + 3 * (parts.Boxes.Count + wheels.Boxes.Count) * 8);
        int drop = (int)Math.Round(stance.Drop);
        for (int i = 0; i < mesh.Cells.Length; i += 3)
        {
            int x = mesh.Cells[i] + Pad, y = mesh.Cells[i + 1] + Pad, z = Math.Max(0, mesh.Cells[i + 2] - drop);
            if (!seen.Add(x | y << 8 | z << 16)) continue;
            cells.Add((byte)x); cells.Add((byte)y); cells.Add((byte)z);
        }
        int top = Math.Max(model.Sz, (int)Math.Ceiling(Math.Max(parts.MaxZ, wheels.MaxZ)) + 1);
        foreach (var (x0, x1, y0, y1, z0, z1) in parts.Boxes.Select(b => b with { Z0 = b.Z0 - drop, Z1 = b.Z1 - drop }).Concat(wheels.Boxes))
        {
            for (int x = (int)Math.Floor(x0); x < Math.Ceiling(x1); x++)
                for (int y = (int)Math.Floor(y0); y < Math.Ceiling(y1); y++)
                    for (int z = Math.Max(0, (int)Math.Floor(z0)); z < Math.Ceiling(z1); z++)
                    {
                        int px = x + Pad, py = y + Pad;
                        if (px is < 0 or > 255 || py is < 0 or > 255 || z > 255 || !seen.Add(px | py << 8 | z << 16)) continue;
                        cells.Add((byte)px); cells.Add((byte)py); cells.Add((byte)z);
                    }
        }
        var composite = new CarMeshData
        {
            Vertices = vertices, Indices = indices, Opaque = indices.Length, Palette = mesh.Palette, Atlas = mesh.Atlas, Cells = [.. cells],
        };
        int sx = model.Sx + 2 * Pad, sy = model.Sy + 2 * Pad;
        double ws = model.WorldScale;
        var m = new CarModel
        {
            Spec = model.Spec, Name = model.Name + "+" + look.GeometryKey, Tint = model.Tint, Paint = model.Paint,
            Sx = sx, Sy = sy, Sz = top, WorldScale = ws,
            Outlets = [.. parts.Outlets.Select(p => p with { Z = Math.Max(.4, p.Z - stance.Drop) })],
            Sw = (int)Math.Ceiling(sx * ws), Sh = (int)Math.Ceiling(sy * ws), N = (int)Math.Ceiling(top * ws),
        };
        return (composite, m);
    }
}
