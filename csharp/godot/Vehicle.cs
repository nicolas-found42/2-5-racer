using Godot;
using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Render.Gpu;
using Racer.Game.Render.World3D;

namespace RacerGodot;

internal sealed class Vehicle
{
    private readonly CarModel _model;
    private readonly double[] _x, _y, _z;
    private readonly ShaderMaterial _material = new() { Shader = GD.Load<Shader>("res://car.gdshader") };
    private readonly Vector4[] _rows = new Vector4[15];
    private readonly SpotLight3D[] _lights = [new(), new()];
    private readonly MeshInstance3D[] _contact = new MeshInstance3D[4];
    private readonly float[] _radius = new float[5];
    private readonly Vector4[] _hubs = new Vector4[4];
    public readonly MeshInstance3D Body = new();

    public Vehicle(Node3D parent, CarMeshData mesh, CarModel model, int size)
    {
        _model = model;
        var (corners, x, y, z) = CarRaster3D.InspectWheelRig(model, mesh, CarFit.For(model.Spec.Id));
        (_x, _y, _z) = (x, y, z);
        var skin = new CarSkin(model, mesh, corners, size);
        int n = skin.Vertices.Length;
        var p = new Vector3[n]; var normal = new Vector3[n]; var uv = new Vector2[n]; var col = new Color[n];
        for (int i = 0; i < n; i++)
        {
            var v = skin.Vertices[i];
            p[i] = new(v.Pos.X, v.Pos.Y, v.Pos.Z);
            int corner = (int)(v.Normal >> 24);
            if (corner != 0)
                _radius[corner] = Math.Max(_radius[corner], (float)(_z[corner] - v.Pos.Z));
            normal[i] = new((sbyte)v.Normal / 127f, (sbyte)(v.Normal >> 8) / 127f, (sbyte)(v.Normal >> 16) / 127f);
            uv[i] = new(v.Uv.X, v.Uv.Y);
            col[i] = Color.Color8(255, 255, 255, (byte)(v.Normal >> 24));
        }
        var shadowMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://contact.gdshader") };
        for (int i = 0; i < 4; i++)
        {
            int c = i + 1;
            _hubs[i] = new((float)x[c], (float)y[c], (float)z[c], _radius[c]);
            _contact[i] = new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = new(.87f, .51f) }, MaterialOverride = shadowMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            Body.AddChild(_contact[i]);
        }
        _material.SetShaderParameter("hubs", _hubs);
        _material.SetShaderParameter("color_tex", Texture(skin.Color, skin.Size));
        _material.SetShaderParameter("material_tex", Texture(skin.Material, skin.Size / 2));
        _material.SetShaderParameter("finish", model.Shade?.Finish ?? 0);
        if (model.Shade is { Neon: >= 0 } shade)
        {
            int rgb = shade.Neon;
            Body.AddChild(new OmniLight3D
            {
                Position = Vector3.Up * .18f, OmniRange = 3.4f, LightEnergy = 12,
                LightColor = Color.Color8((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb)
            });
        }
        Body.Mesh = City.Make(p, normal, uv, col);
        Body.MaterialOverride = _material;
        Body.CustomAabb = new(new(-8, -3, -8), new(16, 10, 16));
        parent.AddChild(Body);
        foreach (var lamp in _lights)
        {
            lamp.SpotRange = 40;
            lamp.SpotAngle = 29;
            lamp.SpotAttenuation = 1.1f;
            lamp.LightEnergy = 45;
            lamp.LightColor = new Color(1, .98f, .92f);
            Body.AddChild(lamp);
        }
    }

    private static Texture2D Texture(byte[] bytes, int size)
    {
        using var im = Image.CreateFromData(size, size, false, Image.Format.Rgba8, bytes);
        im.GenerateMipmaps();
        return ImageTexture.CreateFromImage(im);
    }

    public void Ghost()
    {
        _material.SetShaderParameter("ghost", true);
        Body.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        foreach (var shadow in _contact) shadow.Visible = false;
        foreach (var lamp in _lights) lamp.Visible = false;
    }

    public void Place(double x, double y, double lift, double heading, double pitch, double roll, ReadOnlySpan<double> spin, double steer, double brake, double heave = 0, double speed = 0)
    {
        // Keep transforms local so the small wheel axes retain precision even at the edge of the map.
        var pose = new CarPose();
        pose.Place(_model, _x, _y, _z, 0, 0, 0, heading, pitch, roll, spin, steer);
        var plan = CityPlan.Current;
        double ground = plan.RoadZ(x / 7.5, y / 7.5);
        Body.Position = City.Ground(x, y, lift) + Vector3.Up * (float)(ground + heave);
        for (int i = 0; i < 4; i++)
        {
            int row = (i + 1) * 3;
            var h = _hubs[i];
            if (h.W <= 0) { _contact[i].Visible = false; continue; }
            var hub = new System.Numerics.Vector4(h.X, h.Y, h.Z, 1);
            float dx = System.Numerics.Vector4.Dot(pose.Rows[row], hub);
            float dy = System.Numerics.Vector4.Dot(pose.Rows[row + 1], hub);
            float dz = System.Numerics.Vector4.Dot(pose.Rows[row + 2], hub);
            double east = x / 7.5 + dx, south = y / 7.5 + dy;
            float road = (float)(plan.RoadZ(east, south) + plan.KerbLift(east, south) - ground - heave);
            float radius = (float)(h.W * _model.WorldScale / 7.5);
            pose.Rows[row + 2].W += Math.Clamp(road + radius - dz, -.19f, .19f);
            _contact[i].Position = new(dx, road + .014f - (float)(lift / 7.5), dy);
            _contact[i].Rotation = new(0, -(float)(heading + (i >= 2 ? steer : 0)), 0);
        }
        _material.SetShaderParameter("blur", (float)Math.Clamp((speed - 8) / 20, 0, 1));
        for (int i = 0; i < _rows.Length; i++)
        {
            var r = pose.Rows[i];
            _rows[i] = new(r.X, r.Y, r.Z, r.W);
        }
        var forward = new Vector3(pose.Fwd.X, pose.Fwd.Z, pose.Fwd.Y);
        var right = new Vector3(pose.Right.X, pose.Right.Z, pose.Right.Y);
        for (int side = 0; side < 2; side++)
        {
            var lamp = _lights[side];
            lamp.Position = forward * pose.Half.X + Vector3.Up * .62f + right * ((side == 0 ? -.7f : .7f) * pose.Half.Y);
            lamp.LookAt(lamp.GlobalPosition + forward + Vector3.Down * .11f);
        }
        _material.SetShaderParameter("rows", _rows);
        _material.SetShaderParameter("brake", (float)brake);
    }
}
