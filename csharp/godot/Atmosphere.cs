using Godot;

namespace RacerGodot;

public partial class Atmosphere : WorldEnvironment
{
    private ProceduralSkyMaterial _sky = null!;
    private DirectionalLight3D _sun = null!;

    internal void Setup(CityLayout layout)
    {
        _sky = new ProceduralSkyMaterial
        {
            SkyTopColor = new(0.10f, 0.13f, 0.34f), SkyHorizonColor = new(0.42f, 0.32f, 0.48f),
            GroundBottomColor = new(0.01f, 0.01f, 0.02f), GroundHorizonColor = new(0.12f, 0.08f, 0.12f)
        };
        Environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = _sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 1.05f,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.16f,
            SsrEnabled = true, SsrMaxSteps = 96, SsaoEnabled = true,
            GlowEnabled = true, GlowIntensity = 0.5f, GlowBloom = 0.03f,
            VolumetricFogEnabled = true, VolumetricFogDensity = 0.002f, VolumetricFogLength = 160
        };
        _sun = GetNode<DirectionalLight3D>("Sun");
        SetSky(layout.Hour, layout.Weather.ToString().ToLowerInvariant(), layout.Exposure);
    }

    public void SetSky(float hour, string weather, float exposure = 1.16f)
    {
        float day = Math.Clamp(MathF.Sin((hour - 6) * Mathf.Pi / 12) * 2, 0, 1);
        _sky.SkyTopColor = new Color(.1f, .13f, .34f).Lerp(new(.2f, .53f, .86f), day);
        _sky.SkyHorizonColor = new Color(.42f, .32f, .48f).Lerp(new(.82f, .87f, .95f), day);
        float dusk = Math.Clamp(1 - Math.Abs(hour - 19) / 2.5f, 0, 1);
        float dawn = Math.Clamp(1 - Math.Abs(hour - 6) / 2, 0, 1);
        _sky.SkyHorizonColor = _sky.SkyHorizonColor.Lerp(new(.96f, .42f, .28f), dusk * .55f + dawn * .48f);
        _sky.SkyTopColor = _sky.SkyTopColor.Lerp(new(.07f, .08f, .26f), dusk);
        _sun.LightColor = Colors.White.Lerp(new(1, .74f, .52f), dusk + dawn);
        Environment.VolumetricFogAlbedo = new Color(.65f, .72f, .93f).Lerp(new(.99f, .66f, .49f), dusk + dawn);
        _sun.Visible = day > 0;
        _sun.LightEnergy = day * 2;
        _sun.RotationDegrees = new(-10 - 55 * day, hour * 15, 0);
        Environment.TonemapExposure = exposure;
        Environment.VolumetricFogDensity = weather switch { "fog" => .029f, "clear" => .0002f, _ => .002f };
    }
}
