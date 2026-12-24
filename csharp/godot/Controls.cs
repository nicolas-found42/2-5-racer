using Godot;
using Racer.Game.App;
using Pad = Godot.Input;

namespace RacerGodot;

internal sealed class Controls(GameApp app)
{
    private int _device = -1;

    public void Bind(Window window)
    {
        app.Ui.IsFullscreen = () => window.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen;
        app.Ui.ToggleFullscreen = () =>
        {
            window.Mode = app.Ui.IsFullscreen() ? Window.ModeEnum.Windowed : Window.ModeEnum.Fullscreen;
            app.Ui.Refresh();
        };
        app.Ui.Rumble = ms => { if (_device >= 0) Pad.StartJoyVibration(_device, .44f, .44f, ms / 1000f); };
    }

    public void Handle(InputEvent input)
    {
        if (input is InputEventMouseMotion move) app.Ui.PointerMove(move.Position.X, move.Position.Y);
        if (input is InputEventMouseButton mouse)
        {
            var p = mouse.Position;
            if (mouse.ButtonIndex == MouseButton.Left)
            {
                if (mouse.Pressed) app.Ui.PointerDown(p.X, p.Y);
                else app.Ui.PointerUp(p.X, p.Y);
            }
            if (mouse.Pressed && mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
                app.Ui.Wheel(mouse.ButtonIndex == MouseButton.WheelUp ? mouse.Factor : -mouse.Factor);
        }
        if (input is InputEventJoypadButton { Pressed: true } pad && (_device < 0 || pad.Device == _device))
        {
            int index = pad.ButtonIndex switch
            {
                JoyButton.A => 0,
                JoyButton.B => 1,
                JoyButton.X => 2,
                JoyButton.Y => 3,
                JoyButton.LeftShoulder => 4,
                JoyButton.RightShoulder => 5,
                JoyButton.Back => 8,
                JoyButton.Start => 9,
                _ => -1
            };
            if (index >= 0) app.Ui.PadEdge(index);
        }
        if (input is InputEventKey key)
        {
            if (key.Pressed && key.PhysicalKeycode == Key.F11 && !key.Echo) app.Ui.ToggleFullscreen?.Invoke();
            if (key.Pressed && key.PhysicalKeycode == Key.Backspace) app.Ui.Backspace();
            if (key.Pressed && key.Unicode >= 32 && !key.MetaPressed && !key.CtrlPressed)
                app.Ui.TextInput(char.ConvertFromUtf32((int)key.Unicode));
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
        if (!k.PadOn) { app.Ui.PadDirection(-1); return; }
        bool Held(JoyButton b) => Pad.IsJoyButtonPressed(id, b);
        double Axis(JoyAxis a) => Pad.GetJoyAxis(id, a);
        double x = Axis(JoyAxis.LeftX);
        k.PadSteer = (Math.Abs(x) < .14 ? 0 : (x - Math.Sign(x) * .14) / .86)
            + (Held(JoyButton.DpadRight) ? 1 : 0) - (Held(JoyButton.DpadLeft) ? 1 : 0);
        k.PadThr = Held(JoyButton.A) ? 1 : Math.Max(0, Axis(JoyAxis.TriggerRight));
        k.PadBrk = Held(JoyButton.X) ? 1 : Math.Max(0, Axis(JoyAxis.TriggerLeft));
        k.PadHb = Held(JoyButton.B);
        k.PadNitro = Held(JoyButton.RightShoulder);
        double y = Axis(JoyAxis.LeftY);
        app.Ui.PadDirection(Held(JoyButton.DpadUp) ? 12 : Held(JoyButton.DpadDown) ? 13 :
            Held(JoyButton.DpadLeft) ? 14 : Held(JoyButton.DpadRight) ? 15 :
            Math.Max(Math.Abs(x), Math.Abs(y)) < .6 ? -1 :
            Math.Abs(y) >= Math.Abs(x) ? y < 0 ? 12 : 13 : x < 0 ? 14 : 15);
    }
}
