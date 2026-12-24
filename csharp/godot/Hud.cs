using Godot;
using SkiaSharp;

namespace RacerGodot;

internal sealed class Hud
{
    private readonly TextureRect _rect;
    private ImageTexture? _texture;

    public Hud(TextureRect rect)
    {
        _rect = rect;
        _rect.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://hud.gdshader") };
    }

    public void Update(SKBitmap pixels)
    {
        using var image = Image.CreateFromData(pixels.Width, pixels.Height, false, Image.Format.Rgba8, pixels.GetPixelSpan());
        if (_texture == null || _texture.GetWidth() != pixels.Width || _texture.GetHeight() != pixels.Height)
        {
            _texture = ImageTexture.CreateFromImage(image);
            _rect.Texture = _texture;
        }
        else _texture.Update(image);
    }
}
