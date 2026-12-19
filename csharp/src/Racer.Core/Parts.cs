using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Racer.Core;

public enum PartSlot { Front, Skirts, Rear, Hood, Spoiler }

/// <summary>Where cosmetic parts bolt onto one car, measured from its mesh by tools/car_fit.py. Voxel units; x runs to the nose.</summary>
public sealed class CarFit
{
    [JsonPropertyName("x0")] public double X0 { get; set; }
    [JsonPropertyName("x1")] public double X1 { get; set; }
    [JsonPropertyName("yc")] public double Yc { get; set; }
    [JsonPropertyName("hw")] public double Hw { get; set; }
    [JsonPropertyName("h")] public double H { get; set; }
    [JsonPropertyName("hx")] public double HoodX { get; set; }
    [JsonPropertyName("hz")] public double HoodZ { get; set; }
    [JsonPropertyName("dx")] public double DeckX { get; set; }
    [JsonPropertyName("dz")] public double DeckZ { get; set; }
    [JsonPropertyName("sz")] public double SillZ { get; set; }
    [JsonPropertyName("sw")] public double SillHalf { get; set; }
    [JsonPropertyName("sx0")] public double SkirtX0 { get; set; }
    [JsonPropertyName("sx1")] public double SkirtX1 { get; set; }
    [JsonPropertyName("nz")] public double NoseZ { get; set; }
    [JsonPropertyName("nw")] public double NoseHalf { get; set; }
    [JsonPropertyName("tz")] public double TailZ { get; set; }
    [JsonPropertyName("tw")] public double TailHalf { get; set; }
    [JsonPropertyName("slots")] public List<string> Slots { get; set; } = [];

    public bool Has(PartSlot slot) => Slots.Contains(slot.ToString().ToLowerInvariant());

    private static readonly Dictionary<string, CarFit> All = Load();
    public static CarFit? For(string carId) => All.GetValueOrDefault(carId);

    private static Dictionary<string, CarFit> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("fit.json")
            ?? throw new InvalidOperationException("fit.json is not embedded");
        return JsonSerializer.Deserialize<Dictionary<string, CarFit>>(stream) ?? [];
    }
}

/// <summary>The five cosmetic slots, their styles, colours and prices.</summary>
public static class Parts
{
    public const int Slots = 5;
    public static readonly string[] SlotNames = ["Front", "Skirts", "Rear", "Hood", "Spoiler"];
    /// <summary>Style 0 is the stock look and is always free.</summary>
    public static readonly string[][] StyleNames =
    [
        ["Stock", "Lip splitter", "Canard splitter", "Bull bar"],
        ["Stock", "Flat sills", "Stepped sills", "Side scoops"],
        ["Stock", "Valance", "Diffuser", "Bar bumper"],
        ["Stock", "Scoop", "Twin vents", "Carbon panel"],
        ["Stock", "Lip", "Ducktail", "Wing", "GT wing"],
    ];
    /// <summary>Colour 0 follows the car's paint.</summary>
    public static readonly (string Name, int Rgb)[] Colors = [("Body", -1), ("Carbon", 0x262830), ("White", 0xecedf0), ("Red", 0xd62a2a)];
    private static readonly double[] SlotRate = [.05, .045, .05, .06, .07];
    private static readonly double[] StyleTier = [0, 1, 1.5, 2.2, 3];

    public static int Styles(int slot) => StyleNames[slot].Length;

    public static int Price(CarSpec car, int slot, int style)
    {
        if (style <= 0) return 0;
        return Math.Max(150, (int)Math.Round(car.Price * SlotRate[slot] * StyleTier[style] / 50) * 50);
    }

    /// <summary>The slots this car can take; bikes have none.</summary>
    public static bool Fits(string carId, int slot) => CarFit.For(carId)?.Has((PartSlot)slot) ?? false;

    public static int[] Installed(SaveData d, string carId)
    {
        var have = d.Parts.GetValueOrDefault(carId);
        var owned = d.PartsOwned.GetValueOrDefault(carId);
        var result = new int[Slots];
        for (int s = 0; s < Slots; s++)
        {
            int style = have != null && s < have.Length ? have[s] : 0;
            bool bought = owned != null && s < owned.Length && (owned[s] >> style & 1) != 0;
            result[s] = style > 0 && style < Styles(s) && bought && Fits(carId, s) ? style : 0;
        }
        return result;
    }

    public static bool Owns(SaveData d, string carId, int slot, int style)
    {
        if (style <= 0) return true;
        var owned = d.PartsOwned.GetValueOrDefault(carId);
        return owned != null && slot < owned.Length && (owned[slot] >> style & 1) != 0;
    }

    public static int Color(SaveData d, string carId) => Math.Clamp(d.PartColor.GetValueOrDefault(carId), 0, Colors.Length - 1);

    /// <summary>What the car wears, or null when it is stock.</summary>
    public static Loadout? Loadout(SaveData d, string carId)
    {
        var styles = Installed(d, carId);
        return styles.All(s => s == 0) ? null : new Loadout(styles, Color(d, carId));
    }

    /// <summary>Credits spent on a car's parts; selling the car returns part of it.</summary>
    public static double Spent(SaveData d, CarSpec car)
    {
        var owned = d.PartsOwned.GetValueOrDefault(car.Id);
        if (owned == null) return 0;
        double total = 0;
        for (int s = 0; s < Math.Min(Slots, owned.Length); s++)
            for (int style = 1; style < Styles(s); style++)
                if ((owned[s] >> style & 1) != 0) total += Price(car, s, style);
        return total;
    }
}

/// <summary>A set of part styles, one per slot, and a colour.</summary>
public sealed record Loadout(int[] Styles, int Color)
{
    public string Key => string.Join("", Styles) + ":" + Color;
}
