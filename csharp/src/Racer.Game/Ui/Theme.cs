using SkiaSharp;

namespace Racer.Game.Ui;

/// <summary>
/// Semantic UI colors resolved live from <see cref="CraftTheme"/> (defaulting to road paint on asphalt).
/// Lane color marks one thing at a time: what Enter will do in a menu, where to go on the road.
/// </summary>
public static class Col
{
    public static SKColor Night => CraftTheme.Current.Night;
    public static SKColor Rail => CraftTheme.Current.Rail;
    public static SKColor Raised => CraftTheme.Current.Raised;
    public static SKColor Line => CraftTheme.Current.Line;
    /// <summary>HUD backing over the moving city.</summary>
    public static SKColor Plate => CraftTheme.Current.Plate;
    public static SKColor Paint => CraftTheme.Current.Paint;
    public static SKColor Dim => CraftTheme.Current.Dim;
    public static SKColor Faint => CraftTheme.Current.Faint;
    public static SKColor Lane => CraftTheme.Current.Lane;
    public static SKColor OnLane => CraftTheme.Current.OnLane;
    public static SKColor Good => CraftTheme.Current.Good;
    public static SKColor Bad => CraftTheme.Current.Bad;
    /// <summary>SoundCraft instrument phosphor highlight for live Free Roam telemetry figures.</summary>
    public static SKColor Instrument => CraftTheme.Current.Instrument;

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
