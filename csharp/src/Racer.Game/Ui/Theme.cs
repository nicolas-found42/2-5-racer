using SkiaSharp;

namespace Racer.Game.Ui;

/// <summary>
/// The palette: road paint on asphalt. Surfaces and ink are neutral so the city and the cars carry the colour.
/// Lane yellow marks one thing at a time: what Enter will do in a menu, where to go on the road.
/// </summary>
public static class Col
{
    // surfaces, darkest first
    public static readonly SKColor Night = new(0x0b, 0x0c, 0x0e), Rail = new(0x13, 0x15, 0x18), Raised = new(0x23, 0x26, 0x2b), Line = new(0x3a, 0x3f, 0x45);
    /// <summary>HUD backing over the moving city.</summary>
    public static readonly SKColor Plate = new(0x0f, 0x11, 0x13, 0xe6);
    // ink
    public static readonly SKColor Paint = new(0xf5, 0xf3, 0xed), Dim = new(0xb1, 0xb5, 0xba), Faint = new(0x90, 0x95, 0x9c);
    // signals
    public static readonly SKColor Lane = new(0xff, 0xd2, 0x3f), OnLane = new(0x15, 0x14, 0x0f), Good = new(0x6b, 0xd9, 0x96), Bad = new(0xff, 0x71, 0x63);
    public static SKColor A(this SKColor c, double a) => c.WithAlpha((byte)Math.Round(c.Alpha * a));
}

/// <summary>Type sizes and spacing in layout units. The layout is about 1280 x 800 units on any window; see <see cref="GameUi.UiScale"/>.</summary>
public static class Unit
{
    public const float Small = 15, Body = 18, Lead = 20, Head = 30, Title = 44;
    public const float Row = 44, Foot = 56, Pad = 16, Edge = 40;
    /// <summary>The list panel on the left of every menu, and the wider one for tables.</summary>
    public const float Panel = 440, Wide = 720;
}
