using Godot;
using Racer.Core;
using Racer.Game.Render.Gpu;
using V3 = System.Numerics.Vector3;

namespace RacerGodot;

internal sealed class City
{
    private readonly Node3D _root;
    private readonly Godot.Environment _env;
    private readonly ProceduralSkyMaterial _sky;
    private readonly DirectionalLight3D _sun;
    private readonly List<GpuLight> _lamps;
    private readonly Dictionary<int, Light3D> _active = [];
    private bool _shadows;
    private V3 _last = new(float.MaxValue);

    // Map coordinates are east, south, up. Godot has Y up and uses metres.
    public static Vector3 Ground(double x, double y, double z) => new((float)(x / 7.5), (float)(z / 7.5), (float)(y / 7.5));
    private static Vector3 G(V3 p) => new(p.X, p.Z, p.Y);
    private static float S(uint v, int s) => (sbyte)(v >> s) / 127f;

    public City(Node3D root, string data, CityLayout layout)
    {
        _root = root;
        var plan = CityPlan.Current;
        var lamps = CityMarkers.Lighting(layout, plan);
        var mesh = new CityMesh(plan, lamps);
        _lamps = lamps.Lights;
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://city.gdshader") };
        mat.SetShaderParameter("color_map", Materials(data, "color"));
        mat.SetShaderParameter("surface_map", Materials(data, "surface"));
        mat.SetShaderParameter("layer_scale", Layers.Metres);
        AddBlocks(root, mesh, mat);
        var sky = _sky = new ProceduralSkyMaterial
        {
            SkyTopColor = new(0.10f, 0.13f, 0.34f), SkyHorizonColor = new(0.42f, 0.32f, 0.48f),
            GroundBottomColor = new(0.01f, 0.01f, 0.02f), GroundHorizonColor = new(0.12f, 0.08f, 0.12f)
        };
        var env = _env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightEnergy = 1.05f,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.16f,
            SsrEnabled = true, SsrMaxSteps = 96, SsaoEnabled = true,
            GlowEnabled = true, GlowIntensity = 0.5f, GlowBloom = 0.03f,
            VolumetricFogEnabled = true, VolumetricFogDensity = 0.002f, VolumetricFogLength = 160
        };
        root.AddChild(new WorldEnvironment { Environment = env });
        _sun = new DirectionalLight3D { Visible = false };
        root.AddChild(_sun);
        SetSky(layout.Hour, layout.Weather.ToString().ToLowerInvariant(), layout.Exposure);
    }

    public void SetSky(float hour, string weather, float exposure = 1.16f)
    {
        float day = Math.Clamp(MathF.Sin((hour - 6) * Mathf.Pi / 12) * 2, 0, 1);
        _sky.SkyTopColor = new Color(.1f, .13f, .34f).Lerp(new(.2f, .53f, .86f), day);
        _sky.SkyHorizonColor = new Color(.42f, .32f, .48f).Lerp(new(.82f, .87f, .95f), day);
        _sun.Visible = day > 0;
        _sun.LightEnergy = day * 2;
        _sun.RotationDegrees = new(-10 - 55 * day, hour * 15, 0);
        _env.TonemapExposure = exposure;
        _env.VolumetricFogDensity = weather switch { "fog" => .029f, "clear" => .0002f, _ => .002f };
    }

    public static void AddBlocks(Node3D root, CityMesh mesh, Material mat)
    {
        foreach (var ch in mesh.Chunks)
        {
            uint lo = uint.MaxValue, hi = 0;
            for (int i = ch.First; i < ch.First + ch.Count; i++)
            {
                lo = Math.Min(lo, mesh.Indices[i]);
                hi = Math.Max(hi, mesh.Indices[i]);
            }
            int n = (int)(hi - lo + 1);
            var p = new Vector3[n]; var normal = new Vector3[n]; var uv = new Vector2[n];
            var col = new Color[n]; var surface = new byte[n * 4]; var ix = new int[ch.Count];
            for (int i = 0; i < n; i++)
            {
                var v = mesh.Vertices[lo + i];
                p[i] = G(v.Pos);
                normal[i] = new(S(v.Normal, 0), S(v.Normal, 16), S(v.Normal, 8));
                uv[i] = new(v.Uv.X, v.Uv.Y);
                col[i] = Color.Color8((byte)v.Color, (byte)(v.Color >> 8), (byte)(v.Color >> 16), (byte)(v.Color >> 24));
                BitConverter.TryWriteBytes(surface.AsSpan(i * 4), v.Mat);
            }
            for (int i = 0; i < ch.Count; i++) ix[i] = (int)(mesh.Indices[ch.First + i] - lo);
            root.AddChild(new MeshInstance3D { Mesh = Make(p, normal, uv, col, ix, surface), MaterialOverride = mat, Name = $"Block{root.GetChildCount()}" });
        }
    }

    private static Texture2DArray Materials(string data, string kind)
    {
        var list = new Godot.Collections.Array<Image>();
        for (int i = 0; i < Layers.Count; i++)
        {
            var path = $"{data}/world/materials/{((Layer)i).ToString().ToLowerInvariant()}.{kind}.jpg";
            var im = Image.LoadFromFile(path) ?? throw new InvalidDataException(path);
            im.Convert(Image.Format.Rgba8);
            im.GenerateMipmaps();
            list.Add(im);
        }
        var ta = new Texture2DArray();
        if (ta.CreateFromImages(list) != Error.Ok) throw new InvalidDataException(kind);
        return ta;
    }

    public static ArrayMesh Make(Vector3[] p, Vector3[] normal, Vector2[] uv, Color[] col, int[]? ix = null, byte[]? surface = null)
    {
        using var arr = new Godot.Collections.Array();
        arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = p;
        arr[(int)Mesh.ArrayType.Normal] = normal;
        arr[(int)Mesh.ArrayType.TexUV] = uv;
        arr[(int)Mesh.ArrayType.Color] = col;
        if (ix != null) arr[(int)Mesh.ArrayType.Index] = ix;
        if (surface != null) arr[(int)Mesh.ArrayType.Custom0] = surface;
        var m = new ArrayMesh();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        return m;
    }

    // Keep nearby lamps alive across frames. Only refresh the fringe after travelling ten metres.
    public void Illuminate(Vector3 position, bool enableShadows)
    {
        var at = new V3(position.X, position.Z, position.Y);
        if (V3.DistanceSquared(at, _last) < 100 && _shadows == enableShadows) return;
        _shadows = enableShadows;
        _last = at;
        var next = Enumerable.Range(0, _lamps.Count).Where(i => V3.DistanceSquared(_lamps[i].Pos, at) < 260 * 260)
            .OrderBy(i => V3.DistanceSquared(_lamps[i].Pos, at)).Take(480).ToArray();
        foreach (int i in _active.Keys.Except(next).ToArray())
        {
            _active[i].QueueFree();
            _active.Remove(i);
        }
        int shadows = 0;
        foreach (int i in next)
        {
            var l = _lamps[i];
            if (!_active.TryGetValue(i, out var g))
            {
                g = l.Cone > 0
                    ? new SpotLight3D { SpotRange = l.Reach, SpotAngle = Mathf.RadToDeg(Mathf.Acos(l.Cone)), SpotAttenuation = 1.3f, SpotAngleAttenuation = 0.8f }
                    : new OmniLight3D { OmniRange = l.Reach, OmniAttenuation = 1.4f };
                float e = Math.Max(l.Color.X, Math.Max(l.Color.Y, l.Color.Z));
                g.LightColor = new Color(l.Color.X / e, l.Color.Y / e, l.Color.Z / e).LinearToSrgb();
                g.LightEnergy = l.Cone > 0 ? 42 : 2.5f;
                g.LightVolumetricFogEnergy = 0.6f;
                _root.AddChild(g);
                g.Position = G(l.Pos);
                if (l.Cone > 0) g.LookAt(g.Position + G(l.Dir), Vector3.Back);
                _active.Add(i, g);
            }
            g.ShadowEnabled = enableShadows && l.Cone > 0 && shadows++ < 10;
        }
    }
}
