namespace Racer.Core;

/// <summary>Exterior accessories sold in the Extras section. Every option is generated from the car's measured contours.</summary>
public static partial class Mods
{
    private static IEnumerable<ModCategory> DetailCatalog()
    {
        yield return new ModCategory
        {
            Id = "grille", Name = "Grille", Group = ModGroup.Extras, Kind = ModKind.Geometry, Focus = ModFocus.Front, Rate = .012,
            Options = [O("Stock", 0), O("Slatted grille", 1), O("Honeycomb grille", 1.2), O("Chrome bar grille", 1.4),
                O("Intercooler", 1.7), O("Race intercooler", 2.0)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "mirrors", Name = "Mirrors", Group = ModGroup.Extras, Kind = ModKind.Geometry, Focus = ModFocus.Side, Rate = .01,
            Options = [O("Stock", 0), O("Aero mirrors", .9), O("Round mirrors", 1), O("Carbon mirrors", 1.2),
                O("Carbon wing mirrors", 1.5), O("Tow mirrors", 1.3)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "plate", Name = "License plate", Group = ModGroup.Extras, Kind = ModKind.Geometry, Focus = ModFocus.Rear, Rate = .006,
            Options = [O("Stock", 0), O("Classic plate", .8), O("Euro plate", .9), O("Slim plate", .8),
                O("Vanity plate", 1.1), O("Carbon plate", 1.4)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "plateframe", Name = "Plate frame", Group = ModGroup.Extras, Kind = ModKind.Geometry, Focus = ModFocus.Rear, Rate = .005,
            Options = [O("Stock", 0), O("Slim black frame", .7), O("Chrome frame", 1), O("Body-colour frame", .9),
                O("Carbon frame", 1.2), O("Thick surround", 1.1)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "bonnetpins", Name = "Bonnet pins", Group = ModGroup.Extras, Kind = ModKind.Geometry, Focus = ModFocus.Top, Rate = .006,
            Options = [O("Stock", 0), O("Alloy pins", .8), O("Carbon pins", 1), O("Flush locks", 1.1),
                O("Red anodised pins", 1.2), O("Quick-release latches", 1.5)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "headlightcovers", Name = "Headlight covers", Group = ModGroup.Extras, Kind = ModKind.Geometry, Focus = ModFocus.Front, Rate = .008,
            Options = [O("Stock", 0), O("Clear covers", .8), O("Yellow covers", .9), O("Smoked covers", 1),
                O("Blackout covers", 1.2), O("Carbon eyelids", 1.4)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "tailcovers", Name = "Tail light covers", Group = ModGroup.Extras, Kind = ModKind.Geometry, Focus = ModFocus.Rear, Rate = .008,
            Options = [O("Stock", 0), O("Clear covers", .8), O("Smoked covers", 1), O("Red covers", .9),
                O("Blackout covers", 1.2), O("Carbon eyelids", 1.4)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "wipers", Name = "Wipers", Group = ModGroup.Extras, Kind = ModKind.Geometry, Focus = ModFocus.Front, Rate = .005,
            Options = [O("Stock", 0), O("Standard blades", .8), O("Aero blades", 1), O("Carbon blades", 1.2),
                O("Race blade", 1.3)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "towhook", Name = "Tow hook", Group = ModGroup.Extras, Kind = ModKind.Geometry, Focus = ModFocus.Front, Rate = .005,
            Options = [O("Stock", 0), O("Steel loop", .8), O("Red loop", 1), O("Carbon strap", 1.2), O("Gold loop", 1.4)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "aerial", Name = "Aerial", Group = ModGroup.Extras, Kind = ModKind.Geometry, Focus = ModFocus.Rear, Rate = .004,
            Options = [O("Stock", 0), O("Whip aerial", .7), O("Shark fin", 1), O("Carbon fin", 1.2), O("Twin aerials", 1.1)],
            Fits = Car,
        };
    }
}
