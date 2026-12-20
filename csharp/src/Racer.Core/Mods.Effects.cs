namespace Racer.Core;

/// <summary>Effects the renderer reads from a look. Kept separate from the catalog fields so a missing category is just stock.</summary>
public readonly record struct EffectStyle(int NeonMode, int FlameOption, int FlameRgb);

public static partial class Mods
{
    /// <summary>World effects drawn around the car: exhaust/nitrous flames and underglow styles.</summary>
    private static IEnumerable<ModCategory> EffectCatalog()
    {
        yield return new ModCategory
        {
            Id = "neonmode", Name = "Underglow style", Group = ModGroup.Lights, Kind = ModKind.World, Focus = ModFocus.Three, Rate = .008,
            Options = [O("Steady", 0), O("Pulse", 1), O("Strobe", 1.1), O("Colour cycle", 1.4)], Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "flame", Name = "Exhaust flames", Group = ModGroup.Extras, Kind = ModKind.World, Focus = ModFocus.Rear, Rate = .012,
            Options = [
                C("Stock", -1, 0), C("Blue jet", 0x3a8bff, 1), C("Orange", 0xff7a1f, 1),
                C("Purple plasma", 0xb44bff, 1.2), C("Green", 0x3aff8a, 1.2), C("Red", 0xff3a3a, 1.2), C("White-hot", 0xfff2c8, 1.5),
            ],
            Fits = Car,
        };
    }

    /// <summary>Resolves effect options from a look, tolerating an unregistered effect catalog.</summary>
    public static EffectStyle ResolveStyle(CarLook? look)
    {
        int neonMode = 0, flame = 0, flameRgb = -1;
        if (look != null)
        {
            if (ById.TryGetValue("neonmode", out var nc)) neonMode = look[nc];
            if (ById.TryGetValue("flame", out var fc))
            {
                flame = look[fc];
                if (flame > 0 && flame < fc.Options.Length) flameRgb = fc.Options[flame].Rgb;
            }
        }
        return new EffectStyle(neonMode, flame, flameRgb);
    }
}
