using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Racer.Core;

/// <summary>One paint option. Index 0 is the factory colour; indices are saved, so keep the order.</summary>
public sealed record Paint(string Name, int Body, int Acc);

/// <summary>A car's handling profile, price and the size of its voxel mesh.</summary>
public sealed class CarSpec
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("price")] public int Price { get; set; }
    [JsonPropertyName("power")] public double Power { get; set; }
    [JsonPropertyName("top")] public double Top { get; set; }
    [JsonPropertyName("grip")] public double Grip { get; set; }
    [JsonPropertyName("steer")] public double Steer { get; set; }
    [JsonPropertyName("drive")] public string Drive { get; set; } = "rwd";
    [JsonPropertyName("factory")] public int Factory { get; set; }
    [JsonPropertyName("sx")] public int Sx { get; set; }
    [JsonPropertyName("sy")] public int Sy { get; set; }
    [JsonPropertyName("sz")] public int Sz { get; set; }
    [JsonPropertyName("version")] public string Version { get; set; } = "";

    public IReadOnlyList<Paint> Paints => _paints ??=
    [
        new("Factory", Factory, 0x222836),
        new("Scarlet", 0xe44626, 0xf0ede4),
        new("Midnight", 0x242940, 0x222836),
        new("Sunset", 0xf39034, 0xf6c42d),
        new("Mint", 0x3fa66b, 0xf0ede4),
        new("Gaslamp Gold", 0xffb923, 0x26203f),
        new("Harbor Ice", 0x30ceed, 0x112a4a),
        new("Marina Violet", 0x9950ec, 0xffda6c),
    ];
    private IReadOnlyList<Paint>? _paints;

    /// <summary>Authentic Forza Motorsport 4 top speed in world units per second.</summary>
    public double TopSpeed => ForzaPhysics.TopSpeedUnits(this, Dynamics.Standard);
}

/// <summary>Every car in the game, loaded from the embedded catalog.</summary>
public static class Catalog
{
    private sealed class File
    {
        [JsonPropertyName("density")] public double Density { get; set; }
        [JsonPropertyName("starter")] public string Starter { get; set; } = "";
        [JsonPropertyName("attract")] public string Attract { get; set; } = "";
        [JsonPropertyName("cars")] public List<CarSpec> Cars { get; set; } = [];
    }

    private static readonly File Data = Load();
    public static IReadOnlyList<CarSpec> Cars => Data.Cars;
    public static string StarterCar => Data.Starter;
    public static string AttractCar => Data.Attract;
    public static double CarDensity => Data.Density;
    /// <summary>Voxels to world units: 7.5 world units per metre-ish, divided by mesh density.</summary>
    public static double WorldScale => 7.5 / CarDensity;
    public static IReadOnlyDictionary<string, CarSpec> ById { get; } = Data.Cars.ToDictionary(c => c.Id);

    private static File Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("catalog.json")
            ?? throw new InvalidOperationException("catalog.json is not embedded");
        return JsonSerializer.Deserialize<File>(stream) ?? throw new InvalidOperationException("catalog.json is empty");
    }
}
