using System.Runtime.CompilerServices;
using Racer.Core;

namespace Racer.Game.Render;

/// <summary>
/// Cosmetic parts. A car's mesh stays untouched; the parts are generated from its measured surface
/// (see tools/car_fit.py), appended to a copy of the mesh and drawn with the same projector.
/// Nothing here is modelled per car: every part is built from the car's own dimensions and contours.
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
    }
    private static readonly ConditionalWeakTable<CarMeshData, Composites> Cache = new();

    /// <summary>The mesh and model to draw: the car itself when stock, otherwise a composite with its parts.</summary>
    public static (CarMeshData Mesh, CarModel Model) Resolve(CarMeshData mesh, CarModel model, Loadout? loadout)
    {
        if (loadout == null || CarFit.For(model.Spec.Id) is not { } fit) return (mesh, model);
        int body = model.Paint != 0 ? model.Paint : model.Spec.Factory;
        var (_, rgb) = Parts.Colors[Math.Clamp(loadout.Color, 0, Parts.Colors.Length - 1)];
        string key = loadout.Key + "|" + body;
        var table = Cache.GetOrCreateValue(mesh);
        lock (table)
        {
            if (table.ByKey.TryGetValue(key, out var hit)) return hit;
            var made = Compose(mesh, model, fit, loadout, rgb < 0 ? body : rgb);
            table.ByKey[key] = made; table.Order.Enqueue(key);
            while (table.Order.Count > Keep) table.ByKey.Remove(table.Order.Dequeue());
            return made;
        }
    }

    /// <summary>Builds the parts alone, for tests and contact sheets: vertices, indices and the highest point reached.</summary>
    public static Builder Build(CarFit fit, int[] styles, int color)
    {
        var b = new Builder { Rgb = color, Skin = color };
        for (int slot = 0; slot < Parts.Slots; slot++)
        {
            int style = slot < styles.Length ? styles[slot] : 0;
            if (style <= 0 || !fit.Has((PartSlot)slot)) continue;
            switch ((PartSlot)slot)
            {
                case PartSlot.Front: Front(b, fit, style, color); break;
                case PartSlot.Skirts: Skirts(b, fit, style, color); break;
                case PartSlot.Rear: Rear(b, fit, style, color); break;
                case PartSlot.Hood: Hood(b, fit, style, color); break;
                case PartSlot.Spoiler: Spoiler(b, fit, style, color); break;
            }
        }
        b.Constrain(fit);
        return b;
    }

    private static (CarMeshData, CarModel) Compose(CarMeshData mesh, CarModel model, CarFit fit, Loadout loadout, int color)
    {
        var b = Build(fit, loadout.Styles, color);
        int count = mesh.Vertices.Length / 13;
        var vertices = new float[mesh.Vertices.Length + b.Vertices.Count];
        Array.Copy(mesh.Vertices, vertices, mesh.Vertices.Length);
        for (int i = 0; i < mesh.Vertices.Length; i += 13) { vertices[i] += Pad; vertices[i + 1] += Pad; }
        b.Vertices.CopyTo(vertices, mesh.Vertices.Length);
        for (int i = mesh.Vertices.Length; i < vertices.Length; i += 13) { vertices[i] += Pad; vertices[i + 1] += Pad; }
        var indices = new int[mesh.Indices.Length + b.Indices.Count];
        Array.Copy(mesh.Indices, indices, mesh.Indices.Length);
        for (int i = 0; i < b.Indices.Count; i++) indices[mesh.Indices.Length + i] = b.Indices[i] + count;

        var seen = new HashSet<int>();
        var cells = new List<byte>(mesh.Cells.Length + 3 * b.Boxes.Count * 8);
        for (int i = 0; i < mesh.Cells.Length; i += 3)
        {
            int x = mesh.Cells[i] + Pad, y = mesh.Cells[i + 1] + Pad, z = mesh.Cells[i + 2];
            seen.Add(x | y << 8 | z << 16);
            cells.Add((byte)x); cells.Add((byte)y); cells.Add((byte)z);
        }
        int top = Math.Max(model.Sz, (int)Math.Ceiling(b.MaxZ) + 1);
        foreach (var (x0, x1, y0, y1, z0, z1) in b.Boxes)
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
            Spec = model.Spec, Name = model.Name + "+" + loadout.Key, Tint = model.Tint, Paint = model.Paint,
            Sx = sx, Sy = sy, Sz = top, WorldScale = ws,
            Sw = (int)Math.Ceiling(sx * ws), Sh = (int)Math.Ceiling(sy * ws), N = (int)Math.Ceiling(top * ws),
        };
        return (composite, m);
    }
}
