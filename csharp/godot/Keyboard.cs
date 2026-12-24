using Godot;

namespace RacerGodot;

internal static class Keyboard
{
    public static string? Map(Key physical, KeyLocation location = KeyLocation.Unspecified) => physical switch
    {
        >= Key.A and <= Key.Z => "Key" + physical,
        Key.Up => "ArrowUp",
        Key.Down => "ArrowDown",
        Key.Left => "ArrowLeft",
        Key.Right => "ArrowRight",
        Key.Shift => location == KeyLocation.Right ? "ShiftRight" : "ShiftLeft",
        Key.KpEnter => "NumpadEnter",
        Key.Enter => "Enter",
        Key.Escape => "Escape",
        Key.Tab => "Tab",
        Key.Slash => "Slash",
        Key.Space => "Space",
        _ => null
    };
}
