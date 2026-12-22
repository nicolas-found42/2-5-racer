using System.IO.Compression;
using System.Security.Cryptography;
using Racer.Core;

namespace Racer.Game.Render;

/// <summary>
/// A decoded CAR3 mesh. Vertices are 13 floats each: x y z, u v, r g b, gloss, flags,
/// normal x y z. All paints of a car share one mesh.
/// </summary>
public sealed class CarMeshData
{
    public float[] Vertices = [];
    public int[] Indices = [];
    public int Opaque;
    public byte[] Palette = [], Atlas = [];
    /// <summary>x y z of each shadow voxel, three bytes per voxel.</summary>
    public byte[] Cells = [];
    private bool? _hasGlass;
    /// <summary>The same mesh as a separate object. The arrays are shared.</summary>
    public CarMeshData Copy() => (CarMeshData)MemberwiseClone();
    /// <summary>True when the mesh carries dedicated opaque glass faces (flag mode 127) for its windows.</summary>
    public bool HasGlass
    {
        get
        {
            if (_hasGlass is bool hit) return hit;
            for (int i = 9; i < Vertices.Length; i += 13)
                if (((int)Vertices[i] & 127) == 127) return (_hasGlass = true).Value;
            return (_hasGlass = false).Value;
        }
    }

    public static CarMeshData Decode(byte[] buffer)
    {
        uint U32(int at) => BitConverter.ToUInt32(buffer, at);
        if (buffer.Length < 20) throw new InvalidDataException("Invalid CAR3 mesh");
        long count = U32(4), length = U32(8), opaque = U32(12), shadow = U32(16);
        uint magic = (uint)(buffer[0] << 24 | buffer[1] << 16 | buffer[2] << 8 | buffer[3]);
        if (magic != 0x43415233 || shadow == 0 || shadow % 3 != 0 || count == 0 || length == 0 || length % 3 != 0 || opaque > length || opaque % 3 != 0 ||
            buffer.Length != 20 + shadow + length * 4 + count * 18 + 1024 + 1024L * 1024)
            throw new InvalidDataException("Invalid CAR3 mesh");
        var indices = new int[length];
        int index = 0;
        for (int i = 0, p = 20; i < length; i++, p++)
        {
            uint d = (uint)(buffer[p] | buffer[p + length] << 8 | buffer[p + 2 * length] << 16 | buffer[p + 3 * length] << 24);
            index += (int)(d >> 1) ^ -(int)(d & 1);
            if (index < 0 || index >= count) throw new InvalidDataException("Invalid car index");
            indices[i] = index;
        }
        // Byte-plane deltas of XYZ16, UV16, RGB8, coat, flags and normal.
        long q = 20 + length * 4;
        var attrs = new byte[18];
        var vertices = new float[count * 13];
        for (int i = 0; i < vertices.Length; i += 13, q++)
        {
            for (int j = 0; j < 18; j++) attrs[j] += buffer[q + j * count];
            for (int j = 0; j < 5; j++) vertices[i + j] = (attrs[j * 2] + attrs[j * 2 + 1] * 256) / (j < 3 ? 128f : 64f);
            for (int j = 0; j < 5; j++) vertices[i + 5 + j] = attrs[10 + j];
            for (int j = 0; j < 3; j++) vertices[i + 10 + j] = (float)(attrs[15 + j] / 127.5 - 1);
        }
        q += 17 * count;
        var palette = buffer.AsSpan((int)q, 1024).ToArray();
        var atlas = buffer.AsSpan((int)q + 1024, 1024 * 1024).ToArray();
        int samples = (int)q + 1024 + atlas.Length;
        int n = (int)(shadow / 3);
        var cells = new byte[n * 3];
        for (int i = 0; i < n; i++)
        {
            cells[i * 3] = buffer[samples + i];
            cells[i * 3 + 1] = buffer[samples + i + n];
            cells[i * 3 + 2] = buffer[samples + i + 2 * n];
        }
        return new CarMeshData { Vertices = vertices, Indices = indices, Opaque = (int)opaque, Palette = palette, Atlas = atlas, Cells = cells };
    }

    /// <summary>Reads data/cars/{id}.bin, checks the version checksum and inflates it.</summary>
    public static CarMeshData Load(string dataDir, string id, string version)
    {
        byte[] compressed = File.ReadAllBytes(Path.Combine(dataDir, "cars", id + ".bin"));
        string prefix = Convert.ToHexString(SHA256.HashData(compressed).AsSpan(0, 8)).ToLowerInvariant();
        if (prefix != version) throw new InvalidDataException("Car mesh checksum mismatch: " + id);
        using var gz = new GZipStream(new MemoryStream(compressed), CompressionMode.Decompress);
        using var ms = new MemoryStream(1 << 21);
        gz.CopyTo(ms);
        return Decode(ms.ToArray());
    }
}

/// <summary>Loads car meshes on background threads and keeps the most recent ones cached.</summary>
public sealed class MeshStore(string dataDir)
{
    private readonly object _lock = new();
    private readonly Dictionary<string, Task<CarMeshData>> _tasks = [];
    private readonly Dictionary<string, CarMeshData> _ready = [];
    private readonly LinkedList<string> _recent = new();
    private const int Keep = 40;
    private readonly HashSet<string> _pinned = [];

    public string DataDir { get; } = dataDir;

    /// <summary>Start loading if needed and return the mesh when it is ready, else null.</summary>
    public CarMeshData? Get(string id)
    {
        lock (_lock)
        {
            if (_ready.TryGetValue(id, out var mesh)) { _recent.Remove(id); _recent.AddFirst(id); return mesh; }
        }
        Ensure(id);
        return null;
    }

    /// <summary>Whether the mesh is in memory. Asking does not start loading it.</summary>
    public bool Has(string id) { lock (_lock) return _ready.ContainsKey(id); }

    public Task Ensure(string id)
    {
        lock (_lock)
        {
            if (_ready.ContainsKey(id)) return Task.CompletedTask;
            if (_tasks.TryGetValue(id, out var running)) return running;
            var spec = Catalog.ById[id];
            var task = Task.Run(() =>
            {
                var mesh = CarMeshData.Load(DataDir, id, spec.Version);
                lock (_lock)
                {
                    _ready[id] = mesh; _recent.AddFirst(id); _tasks.Remove(id);
                    while (_recent.Count > Keep)
                    {
                        string? old = _recent.LastOrDefault(k => !_pinned.Contains(k));
                        if (old == null) break;
                        _recent.Remove(old); _ready.Remove(old);
                    }
                }
                return mesh;
            });
            _tasks[id] = task;
            return task;
        }
    }

    /// <summary>Keep these cars loaded (the one you drive, its rivals, the garage).</summary>
    public void Pin(IEnumerable<string> ids) { lock (_lock) { _pinned.Clear(); foreach (var i in ids) _pinned.Add(i); } }
}
