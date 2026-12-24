using Godot;
using Racer.Core;
using Racer.Game.Render;

namespace RacerGodot;

/// <summary>One non-colliding background car per authored path. Closed routes loop, open routes shuttle.</summary>
internal sealed class Traffic(Path3D path, float speed)
{
    private Vehicle? _car;
    private float _distance;

    public void Update(Node3D parent, MeshStore meshes, double dt)
    {
        if (path.Curve is not { PointCount: >= 2 } curve || curve.GetBakedLength() < 1) return;
        const string id = "cobra";
        if (_car == null)
        {
            if (meshes.Get(id) is not { } mesh) return;
            _car = new Vehicle(parent, mesh, CarModel.Get(id, 0), 512);
        }
        _distance += speed * (float)dt;
        var (p, heading) = Pose(path, _distance);
        double x = p.X * CityPlan.UnitsPerMetre, y = p.Z * CityPlan.UnitsPerMetre;
        var (pitch, roll) = SanDiegoMap.Current.SlopeAt(x, y, heading);
        Span<double> spin = stackalloc double[4];
        spin.Fill(_distance / .34);
        _car.Place(x, y, 0, heading, pitch, roll, spin, 0, 0);
    }

    internal static (Vector3, double) Pose(Path3D path, float distance)
    {
        var curve = path.Curve;
        float len = curve.GetBakedLength();
        float d = curve.Closed ? distance % len : Mathf.PingPong(distance, len);
        Vector3 At(float t) => path.Transform * curve.SampleBaked(Math.Clamp(t, 0, len));
        var f = At(d + .5f) - At(d - .5f);
        if (!curve.Closed && distance % (len * 2) >= len) f = -f;
        return (At(d), Math.Atan2(f.Z, f.X));
    }
}
