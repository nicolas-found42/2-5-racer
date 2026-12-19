using System.Text.Json;
using System.Text.Json.Serialization;

namespace Racer.Core;

public sealed class StreetRecord
{
    [JsonPropertyName("place")] public int Place { get; set; }
    [JsonPropertyName("time")] public double Time { get; set; }
}

public sealed class Settings
{
    [JsonPropertyName("vol")] public double Vol { get; set; } = .8;
    [JsonPropertyName("music")] public int Music { get; set; } = 1;
    /// <summary>"fixed", "chase" (Steady) or "tight".</summary>
    [JsonPropertyName("cam")] public string Cam { get; set; } = "chase";
    [JsonPropertyName("auto")] public int Auto { get; set; }
    [JsonPropertyName("vib")] public int Vib { get; set; } = 1;
    [JsonPropertyName("gfx")] public int Gfx { get; set; } = 1;
    [JsonPropertyName("mph")] public int Mph { get; set; }
}

/// <summary>Everything that persists between sessions.</summary>
public sealed class SaveData
{
    [JsonPropertyName("v")] public int V { get; set; } = 1;
    [JsonPropertyName("credits")] public double Credits { get; set; }
    [JsonPropertyName("owned")] public Dictionary<string, int> Owned { get; set; } = new() { [Catalog.StarterCar] = 1 };
    [JsonPropertyName("car")] public string Car { get; set; } = Catalog.StarterCar;
    [JsonPropertyName("paint")] public Dictionary<string, int> Paint { get; set; } = [];
    /// <summary>Installed cosmetic style per slot (0 is stock), by car.</summary>
    [JsonPropertyName("parts")] public Dictionary<string, int[]> Parts { get; set; } = [];
    /// <summary>Bought styles per slot as bit masks, by car.</summary>
    [JsonPropertyName("partsOwned")] public Dictionary<string, int[]> PartsOwned { get; set; } = [];
    /// <summary>Colour index of the installed parts, by car.</summary>
    [JsonPropertyName("partColor")] public Dictionary<string, int> PartColor { get; set; } = [];
    [JsonPropertyName("street")] public Dictionary<string, StreetRecord> Street { get; set; } = [];
    [JsonPropertyName("stamp")] public double Stamp { get; set; }
    [JsonPropertyName("intro")] public bool Intro { get; set; }
    [JsonPropertyName("set")] public Settings Set { get; set; } = new();
}

/// <summary>Reads and writes the save file. Failing to save is reported, never fatal.</summary>
public sealed class Save(string path)
{
    public SaveData D = new();
    public bool Ok = true;
    public string Path { get; } = path;

    public static string DefaultPath()
    {
        string? dir = Environment.GetEnvironmentVariable("RACER_SAVE_DIR");
        if (string.IsNullOrEmpty(dir))
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            dir = OperatingSystem.IsMacOS() ? System.IO.Path.Combine(home, "Library", "Application Support", "2-5 Racer")
                : System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "2-5-racer");
        }
        return System.IO.Path.Combine(dir, "street.v1.json");
    }

    public void Load()
    {
        try
        {
            if (!File.Exists(Path)) return;
            var o = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(Path));
            if (o is { V: 1 }) { o.Set ??= new Settings(); o.Owned ??= []; o.Paint ??= []; o.Parts ??= []; o.PartsOwned ??= []; o.PartColor ??= []; o.Street ??= []; D = o; }
        }
        catch (Exception) { Ok = false; }
    }

    public void Store()
    {
        D.Stamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            string tmp = Path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(D));
            File.Move(tmp, Path, true);
            Ok = true;
        }
        catch (Exception) { Ok = false; }
    }

    /// <summary>Erase progress and keep settings.</summary>
    public void Reset()
    {
        var set = D.Set;
        D = new SaveData { Set = set };
        Store();
    }
}
