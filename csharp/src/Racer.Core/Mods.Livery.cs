namespace Racer.Core;

/// <summary>
/// Layered livery catalog: a second independently coloured vinyl, decals, race numbers, transform controls
/// (scale, rotation, position, mirror, opacity) and per-panel paint for hood, roof and trunk. Everything is
/// procedural and fitted per pixel from the car's own measurements, so no per-car artwork is stored.
/// </summary>
public static partial class Mods
{
    /// <summary>Race-number labels by option index; 0 is "None". Digits or two-digit numbers.</summary>
    private static readonly string[] NumberLabels =
    [
        "", "0", "1", "2", "3", "4", "5", "6", "7", "8", "9",
        "00", "07", "11", "13", "21", "24", "27", "33", "42", "44",
        "51", "55", "63", "69", "77", "86", "88", "99",
    ];

    /// <summary>The text of a race-number option, or an empty string for "None".</summary>
    public static string NumberText(int option) => option > 0 && option < NumberLabels.Length ? NumberLabels[option] : "";

    private static IEnumerable<ModCategory> LiveryCatalog()
    {
        var layerColors = Accents.Select((a, i) => i == 0 ? a with { Tier = 0 } : a with { Tier = .6 }).ToArray();
        var panelColors = new ModOption[PaintColors.Length];
        panelColors[0] = C("Body colour", -2, 0);
        for (int i = 1; i < PaintColors.Length; i++) panelColors[i] = PaintColors[i] with { Tier = .55 };

        ModOption[] scale = [O("100%", 0), O("75%", .25), O("125%", .25), O("150%", .25), O("200%", .25), O("50%", .25)];
        ModOption[] rotate = [O("0°", 0), O("-15°", .25), O("15°", .25), O("-30°", .25), O("30°", .25), O("45°", .25), O("90°", .25)];
        ModOption[] posX = [O("Centred", 0), O("Forward", .25), O("Rearward", .25), O("Far forward", .25), O("Far rear", .25)];
        ModOption[] posY = [O("Middle", 0), O("High", .25), O("Low", .25), O("Higher", .25), O("Lower", .25)];
        ModOption[] mirror = [O("Normal", 0), O("Mirrored", .25)];
        ModOption[] opacity = [O("100%", 0), O("80%", .25), O("60%", .25), O("40%", .25), O("25%", .25)];

        ModCategory Layer(string id, string name, ModOption[] options, ModFocus focus = ModFocus.Side, double rate = .006) => new()
        {
            Id = id, Name = name, Group = ModGroup.Paint, Kind = ModKind.Shading, Focus = focus, Rate = rate,
            Options = options, Fits = Car,
        };

        // Second vinyl layer: its own pattern, colour and transform stack.
        yield return Layer("vinyl2", "Second vinyl", [O("None", 0), O("Twin stripes"), O("Centre band"), O("Trident"),
            O("Slash", .8), O("Chevron wave"), O("Dots"), O("Scales"), O("Camo"), O("Splatter"), O("Hex mesh"),
            O("Flames", 1.4), O("Wave"), O("Quarter panel"), O("Sunburst"), O("Fade")], ModFocus.Three, .02);
        yield return Layer("vinyl2color", "Second vinyl colour", layerColors);
        yield return Layer("vinyl2scale", "Second vinyl scale", scale);
        yield return Layer("vinyl2rotate", "Second vinyl angle", rotate);
        yield return Layer("vinyl2x", "Second vinyl fore/aft", posX);
        yield return Layer("vinyl2y", "Second vinyl height", posY);
        yield return Layer("vinyl2mirror", "Second vinyl mirror", mirror);
        yield return Layer("vinyl2opacity", "Second vinyl opacity", opacity);

        // Decals: procedural shapes with their own colour and transform stack.
        yield return Layer("decal", "Decals", [O("None", 0), O("Star", .8), O("Diamond"), O("Crown", 1.2), O("Bolt", 1.1),
            O("Triple bars", .7), O("Ring", .7), O("Wing", 1.3), O("Chevrons"), O("Crest", 1.2)], ModFocus.Side, .018);
        yield return Layer("decalcolor", "Decal colour", layerColors);
        yield return Layer("decalscale", "Decal scale", scale);
        yield return Layer("decalrotate", "Decal angle", rotate);
        yield return Layer("decalx", "Decal fore/aft", posX);
        yield return Layer("decaly", "Decal height", posY);
        yield return Layer("decalmirror", "Decal mirror", mirror);
        yield return Layer("decalopacity", "Decal opacity", opacity);

        // Race numbers: selectable digits/two-digit numbers, colour and transform stack.
        yield return Layer("number", "Race number", [.. NumberLabels.Select((n, i) => O(i == 0 ? "None" : n, i == 0 ? 0 : .8))], ModFocus.Side, .015);
        yield return Layer("numbercolor", "Number colour", layerColors);
        yield return Layer("numberscale", "Number scale", scale);
        yield return Layer("numberrotate", "Number angle", rotate);
        yield return Layer("numberx", "Number fore/aft", posX);
        yield return Layer("numbery", "Number height", posY);
        yield return Layer("numbermirror", "Number mirror", mirror);
        yield return Layer("numberopacity", "Number opacity", opacity);

        // Panel colours: fitted procedural hood, roof and trunk masks.
        yield return Layer("panelhood", "Hood colour", panelColors, ModFocus.Top, .012);
        yield return Layer("panelroof", "Roof colour", panelColors, ModFocus.Top, .012);
        yield return Layer("paneltrunk", "Trunk colour", panelColors, ModFocus.Top, .012);
    }
}
