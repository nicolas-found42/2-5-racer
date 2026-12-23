using System.Reflection;
using System.Text;
using static Racer.Core.Mathx;

namespace Racer.Core;

/// <summary>A scenery model: collision shape, how many angles to bake, and its voxel grid.</summary>
public sealed class SceneryModel
{
    public string Name = "";
    public int Angles;
    /// <summary>0 none, 1 circle (radius ColA), 2 box (half sizes ColA, ColB).</summary>
    public int ColKind;
    public double ColA, ColB;
    public bool Knock, NoShadow, NoOutline, SoftOutline;
    public double Grain;
    public Vox Vox = null!;
    public Vox.Strip? Strip;
    /// <summary>Number of baked slices (height), from the strip.</summary>
    public int Height => Strip!.Slices;
}

/// <summary>Loads the voxel models from the embedded scenery asset.</summary>
public static class SceneryLibrary
{
    private static readonly Dictionary<string, SceneryModel> Models = Load();
    public static SceneryModel Get(string name) => Models.TryGetValue(name, out var m) ? m : throw new KeyNotFoundException("no model " + name);

    private static Dictionary<string, SceneryModel> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("scenery.bin")
            ?? throw new InvalidOperationException("scenery.bin is not embedded");
        using var r = new BinaryReader(stream);
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "VOX1") throw new InvalidDataException("bad scenery.bin");
        int n = r.ReadInt32();
        var models = new Dictionary<string, SceneryModel>();
        for (int i = 0; i < n; i++)
        {
            var m = new SceneryModel { Name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())), Angles = r.ReadInt32() };
            m.ColKind = r.ReadInt32(); m.ColA = r.ReadSingle(); m.ColB = r.ReadSingle();
            int flags = r.ReadInt32();
            m.Knock = (flags & 1) != 0; m.NoShadow = (flags & 2) != 0; m.NoOutline = (flags & 4) != 0; m.SoftOutline = (flags & 8) != 0;
            m.Grain = r.ReadSingle();
            var v = new Vox(r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
            for (int k = 0; k < v.C.Length; k++) v.C[k] = r.ReadInt32();
            v.F = r.ReadBytes(v.F.Length);
            m.Vox = v;
            m.Strip = v.ToStrip(m.Grain);
            models[m.Name] = m;
        }
        return models;
    }
}

/// <summary>Where every prop and building stands, plus the grid the physics and renderer use to find them.</summary>
public sealed class WorldData
{
    public const int ObCircle = 1, ObBox = 2, ObKnock = 4, ObGone = 16;

    public readonly int Seed = 37;
    public readonly List<SceneryModel> Models = [];
    public readonly Dictionary<string, int> ModelIdx = [];
    public float[] Ox = [], Oy = [], Orot = [], Or = [], Ohx = [], Ohy = [];
    public short[] Om = [];
    public byte[] Ofl = [];
    public int On, Gc, Ggw, Ggh;
    public double Gx0, Gy0;
    public int[] GStart = [], GItems = [];
    /// <summary>When set, this world is MC3 San Diego (real road graph, elevation, and 3D buildings).</summary>
    public SanDiegoMap? SanDiego;

    /// <summary>A flat world with no scenery, for tests that only measure handling.</summary>
    public static WorldData Pavement() => new() { Gc = 96, Gx0 = 0, Gy0 = 0, Ggw = 0, Ggh = 0, GStart = [0], GItems = [] };
    /// <summary>Real Midnight Club 3 San Diego world.</summary>
    public static WorldData ForSanDiego() => new() { Gc = 96, Gx0 = 0, Gy0 = 0, Ggw = 0, Ggh = 0, GStart = [0], GItems = [], SanDiego = SanDiegoMap.Current };
}
