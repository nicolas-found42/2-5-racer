using Godot;
using Racer.Core;
using Racer.Game.Render.World3D;

namespace RacerGodot;

// Grade only the world. Menus and instruments are drawn after this screen pass.
internal sealed class Film
{
    private readonly ShaderMaterial _shader = new() { Shader = GD.Load<Shader>("res://film.gdshader") };
    private readonly ColorRect _screen;
    private string _id = "";

    public Film(Node parent)
    {
        _screen = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore, Material = _shader };
        parent.AddChild(_screen);
        _screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    public void Update(LightCraftFilm look, Car car)
    {
        float streak = (float)Math.Clamp((car.Speed / ForzaPhysics.MphToUnitsPerSec - 115) / 85 + car.NitroT * .75, 0, 1);
        _screen.Visible = look.IsActive || streak > .04f;
        if (!_screen.Visible) return;
        _shader.SetShaderParameter("streak", streak);
        _shader.SetShaderParameter("nitro", car.NitroOn);
        if (_id == look.CurrentId) return;
        _id = look.CurrentId;
        var p = LightCraftFilm.Presets.First(pr => pr.Id == _id);
        var lut = new byte[256];
        for (int i = 0; i < lut.Length; i++) lut[i] = (byte)MathF.Round(LightCraftFilm.ApplyTone(i / 255f, p) * 255);
        using var image = Image.CreateFromData(256, 1, false, Image.Format.R8, lut);
        _shader.SetShaderParameter("curve", ImageTexture.CreateFromImage(image));
        _shader.SetShaderParameter("balance", new Vector3(1 + p.Temp * .85f + p.Tint * .15f, 1 - p.Tint * .25f, 1 - p.Temp * .85f + p.Tint * .2f));
        _shader.SetShaderParameter("shadows", new Vector3(p.ShadowR, p.ShadowG, p.ShadowB));
        _shader.SetShaderParameter("highlights", new Vector3(p.HighR, p.HighG, p.HighB));
        _shader.SetShaderParameter("saturation", p.Saturation);
    }
}
