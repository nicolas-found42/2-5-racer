namespace Racer.Game.App;

/// <summary>Held keys and the latest gamepad reading. The platform layer writes it; the game reads it every physics step.</summary>
public sealed class InputState
{
    public bool Left, Right, Up, Down, Hb;
    public bool PadOn;
    public double PadSteer, PadThr, PadBrk;
    public bool PadHb;

    public void ReleaseAll() { Left = Right = Up = Down = Hb = false; }
}
