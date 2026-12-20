namespace Racer.Core;

public static partial class Mods
{
    /// <summary>The wheels and stance shop section. Road cars only; every option is checked against the measured wheel fit.</summary>
    private static IEnumerable<ModCategory> WheelCatalog()
    {
        string[] rimNames = ["Stock", "Five-spoke", "Six-spoke", "Ten-spoke", "Split-spoke", "Y-spoke",
            "Mesh", "Multi-spoke", "Turbofan", "Dish", "Deep dish", "Monoblock",
            "Directional", "Steelie", "Wire", "Rally", "Tri-spoke"];
        double[] rimTiers = [0, 1, 1, 1.1, 1.2, 1.2, 1.4, 1.3, 1.3, 1.1, 1.5, 1.4, 1.5, .7, 1.6, 1, 1.3];

        yield return new ModCategory
        {
            Id = "rims", Name = "Rims", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .04,
            Options = [.. rimNames.Select((n, i) => O(n, rimTiers[i]))], Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "rimsize", Name = "Rim size", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .02,
            Options = [O("Stock", 0), O("Plus one", .8), O("Plus two", 1.1), O("Plus three", 1.4), O("Plus four", 1.8)], Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "rimcolor", Name = "Rim finish", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .008,
            Options = [C("Silver", 0xced3da, 0), C("Chrome", 0x9ea6b2, 1.5), C("Gunmetal", 0x4b5058), C("Gloss black", 0x15171a), C("Matte black", 0x2a2c30),
                C("White", 0xf2f3f5), C("Gold", 0xd4a53a, 1.3), C("Bronze", 0x8c6a3f, 1.2), C("Red", 0xd01f25), C("Blue", 0x1f5bd6), C("Body colour", -2)],
            Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "tyres", Name = "Tyres", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .012,
            Options = [O("Stock", 0), O("White letters"), O("Whitewall", 1.2), O("Red stripe"), O("Blue stripe"), O("Gold letters", 1.1)], Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "calipers", Name = "Brake calipers", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .008,
            Options = [C("Stock", 0x6a6e75, 0), C("Red", 0xd01f25), C("Yellow", 0xffd200), C("Blue", 0x1f5bd6), C("Green", 0x14a44d),
                C("Orange", 0xff6a00), C("Black", 0x15171a), C("Silver", 0xced3da), C("Gold", 0xd4a53a)],
            Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "height", Name = "Ride height", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Side, Rate = .02,
            Options = [O("Stock", 0), O("Sport drop", .8), O("Street drop", 1), O("Show drop", 1.2), O("Slammed", 1.5)], Fits = f => DropRoom(f) >= 1,
        };
        yield return new ModCategory
        {
            Id = "offset", Name = "Wheel offset", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Front, Rate = .015,
            Options = [O("Stock", 0), O("Flush", .8), O("Aggressive", 1), O("Poke", 1.2)], Fits = Wheeled,
        };

        // Square or staggered setups: the rear axle can wear its own design and size.
        yield return new ModCategory
        {
            Id = "rearrims", Name = "Rear rims", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .035,
            Options = [O("Match front", 0), .. rimNames.Skip(1).Select((n, i) => O(n, rimTiers[i + 1]))], Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "rearsize", Name = "Rear rim size", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .02,
            Options = [O("Match front", 0), O("Plus one", .8), O("Plus two", 1.1), O("Plus three", 1.4), O("Plus four", 1.8)], Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "rimlip", Name = "Rim lip", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .008,
            Options = [C("Match rim", 0xced3da, 0), C("Polished", 0xdde2e8, 1.1), C("Chrome", 0xc9d2dc, 1.4), C("Body colour", -2, 1),
                C("Gloss black", 0x121418), C("Matte black", 0x26292e), C("Gold", 0xd4a53a, 1.2), C("Bronze", 0x9a6a3a, 1.1),
                C("Red", 0xd01f25), C("White", 0xf2f3f5), C("Blue", 0x1f5bd6)],
            Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "caps", Name = "Center caps", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .006,
            Options = [O("Stock", 0), O("Plain cap", .7), O("Star crest", .9), O("Hex nut", .8), O("Race badge", .9),
                O("Carbon cap", 1.1), O("Gold crest", 1.2), O("Chrome dome", 1.1)],
            Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "rotors", Name = "Brake rotors", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .012,
            Options = [O("Stock", 0), O("Slotted", .9), O("Drilled", 1), O("Cross-drilled", 1.2), O("Carbon-ceramic", 1.6), O("Wave", 1.2)],
            Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "camber", Name = "Wheel camber", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .018,
            Options = [O("Stock", 0), O("Mild", .8), O("Street", 1), O("Track", 1.3), O("Stance", 1.6)], Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "width", Name = "Wheel width", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .015,
            Options = [O("Stock", 0), O("+10 mm", .8), O("+20 mm", 1), O("+30 mm", 1.3), O("+40 mm", 1.6)], Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "spinners", Name = "Spinner caps", Group = ModGroup.Wheels, Kind = ModKind.Geometry, Focus = ModFocus.Wheel, Rate = .008,
            Options = [O("Stock", 0), O("Star spinner", 1.1), O("Turbine spinner", 1.3), O("Knock-off", 1), O("Aero spinner", 1.2)], Fits = Wheeled,
        };
    }
}
