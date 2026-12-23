namespace Racer.Game.App;

/// <summary>Held keys and the latest gamepad reading. The platform layer writes it; the game reads it every physics step.</summary>
public sealed class InputState
{
    public bool Left, Right, Up, Down, Hb, Nitro;
    public bool PadOn;
    public double PadSteer, PadThr, PadBrk;
    public bool PadHb, PadNitro;

    public void ReleaseAll() { Left = Right = Up = Down = Hb = Nitro = false; }
}
