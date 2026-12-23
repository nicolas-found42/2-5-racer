using SkiaSharp;

namespace Racer.Game.Ui;

/// <summary>
/// Semantic UI theme palette & WCAG 2.1 contrast verifier adapted from storytold/craft-libs
/// (crates/ui/src/theme/mod.rs) and storytold/soundcraft (crates/ui-egui/src/theme.rs, MIT).
/// </summary>
public sealed record CraftPalette(
    string Id,
    string Label,
    SKColor Night,
    SKColor Rail,
    SKColor Raised,
    SKColor Line,
    SKColor Plate,
    SKColor Paint,
    SKColor Dim,
    SKColor Faint,
    SKColor Lane,
    SKColor OnLane,
    SKColor Good,
    SKColor Bad,
    SKColor Instrument);

public static class CraftTheme
{
    public static readonly CraftPalette[] All =
    [
        new("classic", "Classic",
            Night: new(0x0b, 0x0c, 0x0e), Rail: new(0x13, 0x15, 0x18), Raised: new(0x23, 0x26, 0x2b), Line: new(0x3a, 0x3f, 0x45),
            Plate: new(0x0f, 0x11, 0x13, 0xe6),
            Paint: new(0xf5, 0xf3, 0xed), Dim: new(0xb1, 0xb5, 0xba), Faint: new(0x90, 0x95, 0x9c),
            Lane: new(0xff, 0xd2, 0x3f), OnLane: new(0x15, 0x14, 0x0f), Good: new(0x6b, 0xd9, 0x96), Bad: new(0xff, 0x71, 0x63),
            Instrument: new(0x68, 0xdc, 0x78)),

        // ArtCraft Studio dark surface tokens (warm graphite + amber signal)
        new("artcraft", "ArtCraft",
            Night: new(0x0d, 0x0f, 0x14), Rail: new(0x16, 0x19, 0x21), Raised: new(0x25, 0x2a, 0x36), Line: new(0x3c, 0x43, 0x54),
            Plate: new(0x10, 0x13, 0x1a, 0xe8),
            Paint: new(0xf3, 0xf5, 0xf8), Dim: new(0xb4, 0xbc, 0xca), Faint: new(0x8d, 0x97, 0xa8),
            Lane: new(0xf6, 0xb9, 0x3b), OnLane: new(0x14, 0x12, 0x0d), Good: new(0x63, 0xd9, 0x92), Bad: new(0xff, 0x6b, 0x6b),
            Instrument: new(0x68, 0xdc, 0x78)),

        // SoundCraft dark rack & phosphor instrument tokens (#040404 / #68DC78 / #C8C8C8)
        new("soundcraft", "SoundCraft",
            Night: new(0x04, 0x04, 0x04), Rail: new(0x11, 0x13, 0x16), Raised: new(0x1f, 0x23, 0x28), Line: new(0x36, 0x3c, 0x44),
            Plate: new(0x08, 0x09, 0x0b, 0xeb),
            Paint: new(0xf0, 0xf4, 0xf2), Dim: new(0xc8, 0xc8, 0xc8), Faint: new(0x93, 0x99, 0xa0),
            Lane: new(0x68, 0xdc, 0x78), OnLane: new(0x06, 0x14, 0x09), Good: new(0x68, 0xdc, 0x78), Bad: new(0xff, 0x6f, 0x61),
            Instrument: new(0x68, 0xdc, 0x78)),

        // Craft Tokyo Night palette
        new("tokyo-night", "Tokyo",
            Night: new(0x13, 0x14, 0x1c), Rail: new(0x1a, 0x1b, 0x26), Raised: new(0x28, 0x2c, 0x3e), Line: new(0x3f, 0x46, 0x61),
            Plate: new(0x14, 0x16, 0x20, 0xea),
            Paint: new(0xd8, 0xe0, 0xf8), Dim: new(0xa9, 0xb1, 0xd6), Faint: new(0x88, 0x92, 0xb6),
            Lane: new(0x7a, 0xa2, 0xf7), OnLane: new(0x0f, 0x12, 0x1d), Good: new(0x9e, 0xce, 0x6a), Bad: new(0xf7, 0x76, 0x8e),
            Instrument: new(0x73, 0xda, 0xca)),

        // Craft Nord Polar Night + Snow Storm + Frost palette
        new("nord", "Nord",
            Night: new(0x1e, 0x22, 0x2a), Rail: new(0x27, 0x2c, 0x36), Raised: new(0x36, 0x3d, 0x4c), Line: new(0x4c, 0x56, 0x6a),
            Plate: new(0x20, 0x25, 0x2e, 0xea),
            Paint: new(0xec, 0xef, 0xf4), Dim: new(0xc2, 0xcb, 0xd8), Faint: new(0x9e, 0xa8, 0xb8),
            Lane: new(0x88, 0xc0, 0xd0), OnLane: new(0x14, 0x19, 0x20), Good: new(0xa3, 0xbe, 0x8c), Bad: new(0xeb, 0x80, 0x89),
            Instrument: new(0x88, 0xc0, 0xd0)),
    ];

    public static CraftPalette Current { get; private set; } = All[0];

    public static void Apply(string? id)
    {
        Current = All.FirstOrDefault(t => t.Id == id) ?? All[0];
    }

    /// <summary>WCAG 2.1 relative luminance (sRGB IEC 61966-2-1 linearization).</summary>
    public static double RelativeLuminance(SKColor c)
    {
        static double Lin(byte ch)
        {
            double s = ch / 255.0;
            return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Lin(c.Red) + 0.7152 * Lin(c.Green) + 0.0722 * Lin(c.Blue);
    }

    /// <summary>WCAG 2.1 contrast ratio in [1, 21] between two opaque colors.</summary>
    public static double ContrastRatio(SKColor a, SKColor b)
    {
        double la = RelativeLuminance(a), lb = RelativeLuminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }
}
