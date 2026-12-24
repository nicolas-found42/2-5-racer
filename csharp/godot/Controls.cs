using Godot;
using Racer.Game.App;
using Pad = Godot.Input;

namespace RacerGodot;

internal sealed class Controls(GameApp app)
{
    private int _device = -1;

    public void Handle(InputEvent input)
    {
        if (input is InputEventKey key)
        {
            var code = key.PhysicalKeycode switch
            {
                >= Key.A and <= Key.Z => "Key" + key.PhysicalKeycode,
                Key.Up => "ArrowUp",
                Key.Down => "ArrowDown",
                Key.Left => "ArrowLeft",
                Key.Right => "ArrowRight",
                Key.Shift => key.Location == KeyLocation.Right ? "ShiftRight" : "ShiftLeft",
                Key.KpEnter => "NumpadEnter",
                Key.Enter => "Enter",
                Key.Escape => "Escape",
                Key.Tab => "Tab",
                Key.Slash => "Slash",
                Key.Space => "Space",
                _ => null
            };
            if (code != null)
            {
                if (key.Pressed) app.Ui.KeyDown(code, key.Echo);
                else app.Ui.KeyUp(code);
            }
        }
    }

    public void Poll()
    {
        var devices = Pad.GetConnectedJoypads();
        int id = devices.Count > 0 ? devices[0] : -1;
        if (id != _device && _device != -1) app.Ui.PadLost();
        _device = id;
        var k = app.Keys;
        k.PadOn = id >= 0;
        if (!k.PadOn) return;
        bool Held(JoyButton b) => Pad.IsJoyButtonPressed(id, b);
        double Axis(JoyAxis a) => Pad.GetJoyAxis(id, a);
        double x = Axis(JoyAxis.LeftX);
        k.PadSteer = (Math.Abs(x) < .14 ? 0 : (x - Math.Sign(x) * .14) / .86)
            + (Held(JoyButton.DpadRight) ? 1 : 0) - (Held(JoyButton.DpadLeft) ? 1 : 0);
        k.PadThr = Held(JoyButton.A) ? 1 : Math.Max(0, Axis(JoyAxis.TriggerRight));
        k.PadBrk = Held(JoyButton.X) ? 1 : Math.Max(0, Axis(JoyAxis.TriggerLeft));
        k.PadHb = Held(JoyButton.B);
        k.PadNitro = Held(JoyButton.RightShoulder);
    }
}
