using System.Text.Json;
using System.Text.Json.Serialization;

namespace Racer.Core;

public sealed class StreetRecord
{
    [JsonPropertyName("score")] public int Score { get; set; }
    [JsonPropertyName("splits")] public double[] Splits { get; set; } = [];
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
    /// <summary>Steering assist: "full", "light" or "off".</summary>
    [JsonPropertyName("assist")] public string Assist { get; set; } = "light";
    [JsonIgnore] public SteerAssist SteerAssist => Assist switch { "full" => SteerAssist.Full, "off" => SteerAssist.Off, _ => SteerAssist.Light };
    [JsonPropertyName("vib")] public int Vib { get; set; } = 1;
    [JsonPropertyName("gfx")] public int Gfx { get; set; } = 1;
    [JsonPropertyName("mph")] public int Mph { get; set; }
    /// <summary>Craft UI theme id: "classic", "artcraft", "soundcraft", "tokyo-night", or "nord".</summary>
    [JsonPropertyName("theme")] public string Theme { get; set; } = "classic";
    /// <summary>LightCraft film display grade: "off", "cinematic", "cinestill", "portra", "ektar", "superia", "gold", or "mono".</summary>
    [JsonPropertyName("film")] public string Film { get; set; } = "off";
}

/// <summary>Everything that persists between sessions.</summary>
public sealed class SaveData
{
    [JsonPropertyName("v")] public int V { get; set; } = 1;
    [JsonPropertyName("credits")] public double Credits { get; set; }
    [JsonPropertyName("owned")] public Dictionary<string, int> Owned { get; set; } = new() { [Catalog.StarterCar] = 1 };
    [JsonPropertyName("car")] public string Car { get; set; } = Catalog.StarterCar;
    [JsonPropertyName("paint")] public Dictionary<string, int> Paint { get; set; } = [];
    /// <summary>Installed customization option per category id (absent is stock), by car. See Mods.</summary>
    [JsonPropertyName("mods")] public Dictionary<string, Dictionary<string, int>> Mods { get; set; } = [];
    /// <summary>Bought options per category id as bit masks, by car.</summary>
    [JsonPropertyName("modsOwned")] public Dictionary<string, Dictionary<string, long>> ModsOwned { get; set; } = [];
    /// <summary>v1 five-slot fields, read from older saves and folded into Mods on load; never written.</summary>
    [JsonPropertyName("parts"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string, int[]>? Parts { get; set; }
    [JsonPropertyName("partsOwned"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string, int[]>? PartsOwned { get; set; }
    [JsonPropertyName("partColor"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string, int>? PartColor { get; set; }
    [JsonPropertyName("workshop")] public Workshop Shop { get; set; } = new();
    [JsonPropertyName("workshopDigest")] public string? Digest { get; set; }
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

    private static string Digest(Workshop shop) => Convert.ToHexString(
        System.Security.Cryptography.SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(shop)));

    public void Load()
    {
        if (!File.Exists(Path)) return;
        foreach (var file in new[] { Path, Path + ".bak" })
            try
            {
                var o = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(file));
                if (o is { V: 1 } && (o.Digest == null || Digest(o.Shop) == o.Digest) && o.Shop.Valid(o)) { o.Set ??= new Settings(); o.Owned ??= []; o.Paint ??= []; o.Street ??= []; Racer.Core.Mods.Migrate(o); D = o; Ok = file == Path; return; }
                Ok = false;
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
            D.Digest = Digest(D.Shop);
            File.WriteAllText(tmp, JsonSerializer.Serialize(D));
            if (Ok && File.Exists(Path)) File.Copy(Path, Path + ".bak", true);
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
        // Explicit erasure must not leave a pre-reset career recoverable from the rolling backup.
        Ok = false;
        Store();
        try { File.Delete(Path + ".bak"); }
        catch (Exception) { Ok = false; }
    }
}
