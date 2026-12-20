namespace Racer.Core;

/// <summary>The categories and options on sale. Names are generic shop names; nothing here is modelled per car.</summary>
public static partial class Mods
{
    private static ModOption O(string name, double tier = 1) => new(name, tier);
    private static ModOption C(string name, int rgb, double tier = 1) => new(name, tier, rgb);

    /// <summary>Body colours on offer at the paint shop. Option 0 keeps the showroom paint picked at the dealer.</summary>
    public static readonly ModOption[] PaintColors =
    [
        C("Showroom", -2, 0),
        C("Arctic white", 0xf2f3f5), C("Ivory pearl", 0xe9e4d8), C("Silver", 0xb9bec6), C("Titanium", 0x8a9099),
        C("Gunmetal", 0x4b5058), C("Graphite", 0x2e3238), C("Jet black", 0x0d0e10),
        C("Signal red", 0xd01f25), C("Crimson", 0x9c1220), C("Wine", 0x5e1622), C("Coral", 0xff6a4d),
        C("Blaze orange", 0xff6a00), C("Copper", 0xb8642f), C("Amber", 0xffb000),
        C("Sunbeam yellow", 0xffd200), C("Lime", 0xc8e000), C("Acid green", 0x6be32d),
        C("Racing green", 0x0f4d2b), C("Emerald", 0x0f8f5a), C("Olive", 0x5d6236), C("Mint", 0x8fe3b9), C("Teal", 0x128a8f),
        C("Cyan", 0x1fd2e6), C("Sky blue", 0x63b6ff), C("Electric blue", 0x0a5cff), C("Royal blue", 0x1f3a9e),
        C("Navy", 0x13204a), C("Steel blue", 0x4a6f94),
        C("Violet", 0x6a2bd9), C("Plum", 0x4a1f5a), C("Lavender", 0xb39ddb), C("Magenta", 0xd2198c),
        C("Hot pink", 0xff2d8a), C("Candy pink", 0xff8fc0),
        C("Sand", 0xd6c29a), C("Champagne", 0xd9c7a0), C("Bronze", 0x8c6a3f), C("Chocolate", 0x4a2f23),
    ];

    /// <summary>Accent colours shared by vinyls; option 0 is unused for colour pickers whose stock is "follow the body".</summary>
    public static readonly ModOption[] Accents =
    [
        C("White", 0xf2f3f5), C("Black", 0x111214), C("Silver", 0xb9bec6), C("Gunmetal", 0x4b5058),
        C("Red", 0xd01f25), C("Orange", 0xff6a00), C("Yellow", 0xffd200), C("Lime", 0xc8e000),
        C("Green", 0x14a44d), C("Teal", 0x128a8f), C("Cyan", 0x1fd2e6), C("Blue", 0x0a5cff),
        C("Navy", 0x13204a), C("Purple", 0x6a2bd9), C("Magenta", 0xd2198c), C("Pink", 0xff7fb6),
        C("Gold", 0xd4a53a), C("Bronze", 0x8c6a3f),
    ];

    private static bool Car(CarFit f) => !f.IsBike;
    private static bool Wheeled(CarFit f) => !f.IsBike && f.HasWheels;
    /// <summary>Whole voxels the body can drop and keep its lowest edge clear of the road.</summary>
    public static int DropRoom(CarFit f) => f.IsBike || !f.HasWheels ? 0 : (int)Math.Clamp(Math.Floor(f.Clearance - 0.8), 0, 4);

    private static IEnumerable<ModCategory> Catalog()
    {
        // Body shop: the five v1 slots keep their ids, rates and style order so old saves read back unchanged.
        string[][] styles =
        [
            ["Stock", "Contour lip", "GT splitter", "Corner kit", "Vented fascia", "Bull bar"],
            ["Stock", "Aero blade", "Stepped splitter", "Vented skirt", "Winglet rail", "Widebody pods"],
            ["Stock", "Spat lip", "Shark-fin diffuser", "GT3 diffuser", "Vented surround", "Rear bar"],
            ["Stock", "Rally scoop", "Twin vents", "Power dome", "Carbon hood", "Gill louvers"],
            ["Stock", "Deck lip", "Ducktail", "Sport wing", "GT swan-neck", "Active blade"],
        ];
        string[] names = ["Front bumper", "Side skirts", "Rear bumper", "Hood", "Spoiler"];
        double[] rates = [.035, .030, .035, .045, .045];
        double[] tiers = [0, 1, 1.3, 1.6, 2.0, 1.9];
        ModFocus[] focus = [ModFocus.Front, ModFocus.Side, ModFocus.Rear, ModFocus.Top, ModFocus.Rear];
        for (int s = 0; s < 5; s++)
        {
            var slot = (PartSlot)s;
            yield return new ModCategory
            {
                Id = BodySlots[s], Name = names[s], Group = ModGroup.Body, Kind = ModKind.Geometry, Focus = focus[s], Rate = rates[s],
                Options = [.. styles[s].Select((n, i) => O(n, tiers[i]))], Fits = f => f.Has(slot),
            };
        }
        yield return new ModCategory
        {
            Id = "fenders", Name = "Fenders", Group = ModGroup.Body, Kind = ModKind.Geometry, Focus = ModFocus.Side, Rate = .04,
            Options = [O("Stock", 0), O("Arch trims", .8), O("Bolt-on flares", 1.4), O("Box flares", 1.6), O("Wide arches", 2.2)], Fits = Wheeled,
        };
        yield return new ModCategory
        {
            Id = "roof", Name = "Roof", Group = ModGroup.Body, Kind = ModKind.Geometry, Focus = ModFocus.Top, Rate = .03,
            Options = [O("Stock", 0), O("Roof scoop", 1.2), O("Vortex fins", .9), O("Roof rack", 1.1), O("Light bar", 1.4), O("Roof wing", 1.3)], Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "canards", Name = "Canards", Group = ModGroup.Body, Kind = ModKind.Geometry, Focus = ModFocus.Front, Rate = .02,
            Options = [O("Stock", 0), O("Dive planes", 1), O("Double planes", 1.4), O("Corner fins", 1.2)], Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "exhaust", Name = "Exhaust tips", Group = ModGroup.Body, Kind = ModKind.Geometry, Focus = ModFocus.Rear, Rate = .02,
            Options = [O("Stock", 0), O("Twin round", 1), O("Quad round", 1.3), O("Oval twins", 1.2), O("Centre exit", 1.5), O("Side pipes", 1.6), O("Cannon", 1.1)], Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "kitcolor", Name = "Kit finish", Group = ModGroup.Body, Kind = ModKind.Geometry, Focus = ModFocus.Three, Rate = .008,
            // The first four keep the v1 part-colour order.
            Options = [C("Body colour", -2, 0), C("Carbon", 0x4a5160, 0), C("White", 0xecedf0, 0), C("Red", 0xd62a2a, 0),
                C("Gloss black", 0x15171a), C("Matte black", 0x2a2c30), C("Silver", 0xb9bec6), C("Yellow", 0xffd200),
                C("Blue", 0x0a5cff), C("Orange", 0xff6a00), C("Green", 0x14a44d), C("Gold", 0xd4a53a)],
            Fits = Car,
        };

        foreach (var category in WheelCatalog()) yield return category;

        // Paint and livery: per-pixel, so changing them never rebuilds the mesh.
        yield return new ModCategory
        {
            Id = "paint", Name = "Body colour", Group = ModGroup.Paint, Kind = ModKind.Shading, Focus = ModFocus.Three, Rate = .03,
            Options = PaintColors, Fits = _ => true,
        };
        yield return new ModCategory
        {
            Id = "finish", Name = "Paint finish", Group = ModGroup.Paint, Kind = ModKind.Shading, Focus = ModFocus.Three, Rate = .025,
            Options = [O("Gloss", 0), O("Metallic"), O("Pearl", 1.3), O("Matte", 1.1), O("Satin", 1), O("Chrome", 2.2), O("Candy", 1.6), O("Colour shift", 2)],
            Fits = _ => true,
        };
        yield return new ModCategory
        {
            Id = "vinyl", Name = "Vinyl", Group = ModGroup.Paint, Kind = ModKind.Shading, Focus = ModFocus.Three, Rate = .02,
            Options = [O("None", 0), O("Racing stripes"), O("Offset stripe"), O("Side stripe", .8), O("Pinstripe", .7), O("Flames", 1.4),
                O("Tribal", 1.4), O("Checker band", 1.1), O("Two-tone", 1.2), O("Fade", 1.3), O("Camo", 1.3), O("Splatter", 1.2),
                O("Hex mesh", 1.2), O("Lightning", 1.3), O("Shark teeth", 1.1), O("Roundel", .9), O("Scallops", 1.3), O("Speed lines", 1.1)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "vinylcolor", Name = "Vinyl colour", Group = ModGroup.Paint, Kind = ModKind.Shading, Focus = ModFocus.Three, Rate = .006,
            Options = [.. Accents.Select((a, i) => i == 0 ? a with { Tier = 0 } : a)], Fits = Car,
        };

        // Lights and glass.
        yield return new ModCategory
        {
            Id = "tint", Name = "Window tint", Group = ModGroup.Lights, Kind = ModKind.Shading, Focus = ModFocus.Side, Rate = .008,
            Options = [C("None", 0x9fb4c8, 0), C("Light smoke", 0x5c6670), C("Dark smoke", 0x2a2f36), C("Limo", 0x0b0c0f, 1.2), C("Blue", 0x1d4f9a),
                C("Green", 0x1f6b47), C("Bronze", 0x6b4a22), C("Purple", 0x4a2a7a), C("Mirror", 0xc9d2dc, 1.4)],
            Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "headlights", Name = "Headlight tint", Group = ModGroup.Lights, Kind = ModKind.Shading, Focus = ModFocus.Front, Rate = .006,
            Options = [C("Stock", 0xf2efe6, 0), C("Smoked", 0x50555c), C("Yellow", 0xffd34d), C("Ice blue", 0x9fd3ff), C("Blackout", 0x15171a)], Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "taillights", Name = "Taillight tint", Group = ModGroup.Lights, Kind = ModKind.Shading, Focus = ModFocus.Rear, Rate = .006,
            Options = [C("Stock", 0xc8202a, 0), C("Smoked", 0x4a2a2e), C("Clear", 0xe8e4e6), C("Dark red", 0x6e0e16), C("Blackout", 0x15171a)], Fits = Car,
        };
        yield return new ModCategory
        {
            Id = "neon", Name = "Underglow", Group = ModGroup.Lights, Kind = ModKind.World, Focus = ModFocus.Three, Rate = .015,
            Options = [C("None", 0x000000, 0), C("Blue", 0x2a6bff), C("Red", 0xff2a3a), C("Green", 0x2aff6a), C("Purple", 0xa23bff),
                C("Pink", 0xff4fc8), C("White", 0xeef4ff), C("Orange", 0xff8a1f), C("Yellow", 0xffe23a), C("Cyan", 0x2ae8ff)],
            Fits = Car,
        };

        // Extras.
        yield return new ModCategory
        {
            Id = "smoke", Name = "Tyre smoke", Group = ModGroup.Extras, Kind = ModKind.World, Focus = ModFocus.Rear, Rate = .006,
            Options = [C("White", 0xe6e6e6, 0), C("Black", 0x2a2a2e), C("Red", 0xe0303a), C("Blue", 0x3a6bff), C("Green", 0x3ad06a),
                C("Yellow", 0xffd84a), C("Purple", 0x9a4aff), C("Pink", 0xff6ac8), C("Orange", 0xff8a2a)],
            Fits = _ => true,
        };

        foreach (var category in LiveryCatalog()) yield return category;
        foreach (var category in EffectCatalog()) yield return category;
        foreach (var category in DetailCatalog()) yield return category;
    }
}
