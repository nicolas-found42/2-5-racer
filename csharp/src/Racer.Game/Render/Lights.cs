using SkiaSharp;

namespace Racer.Game.Render;

/// <summary>The soft glow and the headlight cone, drawn once (js/render.js glowSprite and coneSprite).</summary>
public static class Lights
{
    private static SKImage? _glow, _cone;

    public static SKImage Glow => _glow ??= MakeGlow();
    public static SKImage Cone => _cone ??= MakeCone();

    private static SKImage MakeGlow()
    {
        using var bmp = Pixels.Make(96, 96);
        using var cv = new SKCanvas(bmp);
        using var p = new SKPaint
        {
            IsAntialias = false,
            Shader = SKShader.CreateTwoPointConicalGradient(new SKPoint(48, 48), 2, new SKPoint(48, 48), 48,
                [new SKColor(255, 225, 160, 242), new SKColor(255, 200, 120, 115), new SKColor(255, 180, 90, 0)], [0f, 0.35f, 1f], SKShaderTileMode.Clamp),
        };
        cv.DrawRect(0, 0, 96, 96, p);
        return SKImage.FromBitmap(bmp);
    }

    private static SKImage MakeCone()
    {
        using var bmp = Pixels.Make(260, 200);
        using var cv = new SKCanvas(bmp);
        using var p = new SKPaint
        {
            IsAntialias = true,
            Shader = SKShader.CreateTwoPointConicalGradient(new SKPoint(10, 100), 4, new SKPoint(10, 100), 250,
                [new SKColor(255, 246, 214, 255), new SKColor(255, 240, 200, 153), new SKColor(255, 236, 190, 0)], [0f, 0.5f, 1f], SKShaderTileMode.Clamp),
        };
        using var path = new SKPath();
        path.MoveTo(6, 92); path.LineTo(260, 4); path.LineTo(260, 196); path.LineTo(6, 108); path.Close();
        cv.DrawPath(path, p);
        // soft edges: keep the destination where the mask is opaque
        using var mask = new SKPaint
        {
            BlendMode = SKBlendMode.DstIn,
            Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, 200),
                [new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 255), new SKColor(0, 0, 0, 255), new SKColor(0, 0, 0, 0)], [0f, 0.3f, 0.7f, 1f], SKShaderTileMode.Clamp),
        };
        cv.DrawRect(0, 0, 260, 200, mask);
        return SKImage.FromBitmap(bmp);
    }
}
