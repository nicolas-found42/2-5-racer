using Godot;
using Racer.Core;
using Racer.Game.Render;

namespace RacerGodot;

/// <summary>One non-colliding background car per authored path. Closed routes loop, open routes shuttle.</summary>
internal sealed class Traffic(Path3D path, float speed, float start = 0, float lane = 0, int paint = 0)
{
    private Vehicle? _car;
    private readonly float _cruise = speed;
    private float _distance = start, _velocity = speed, _yield;

    // Keep hand-placed paths authoritative. Otherwise put a small fleet around the showcase loop.
    public static Traffic[] Create(CityLayout layout, Node3D parent)
    {
        var paths = layout.GetNode("Traffic").GetChildren().Cast<Path3D>().ToArray();
        float speed = layout.TrafficMetresPerSecond;
        if (paths.Length > 0) return paths.Select(p => new Traffic(p, speed)).ToArray();
        int count = Math.Clamp(layout.BoulevardCars, 0, 16);
        if (count == 0) return [];
        var curve = new Curve3D { Closed = true, BakeInterval = 1 };
        var line = Street.CoursePath(Street.Races[0]);
        foreach (var pt in line)
        {
            var point = City.Ground(pt.X, pt.Y, 0);
            if (curve.PointCount == 0 || point.DistanceTo(curve.GetPointPosition(curve.PointCount - 1)) > 1)
                curve.AddPoint(point);
        }
        if (curve.PointCount < 3) return [];
        if (curve.GetPointPosition(0).DistanceTo(curve.GetPointPosition(curve.PointCount - 1)) < 1)
            curve.RemovePoint(curve.PointCount - 1);
        var loop = new Path3D { Curve = curve };
        parent.AddChild(loop);
        return Enumerable.Range(0, count).Select(i =>
            new Traffic(loop, speed, 54 + i * curve.GetBakedLength() / count, 3.4f, i % 5)).ToArray();
    }

    internal static (float Speed, float Yield) React(float cruise, float ahead, float side)
    {
        if (ahead < -12 || ahead > 35 || Math.Abs(side) > 3.6f) return (cruise, 0);
        float pull = side > .4f ? -1 : 1;
        float limit = ahead > 0 && Math.Abs(side) < 2.4f ? Math.Clamp((ahead - 5) * .55f, 0, cruise) : cruise;
        return (limit, pull * Math.Clamp((35 - ahead) / 14, 0, 1) * 2.35f);
    }


    public void Update(Node3D parent, MeshStore meshes, double dt, Car driver)
    {
        if (path.Curve is not { PointCount: >= 2 } curve || curve.GetBakedLength() < 1) return;
        var (p, angle) = Pose(path, _distance);
        Vector3 f = new((float)Math.Cos(angle), 0, (float)Math.Sin(angle));
        Vector3 right = f.Cross(Vector3.Up);
        var delta = City.Ground(driver.X, driver.Y, 0) - (p + right * lane);
        var (limit, move) = React(_cruise, delta.Dot(f), delta.Dot(right));
        float step = (float)Math.Min(.1, dt);
        _velocity = Mathf.MoveToward(_velocity, limit, step * (limit < _velocity ? 8 : 2.5f));
        _yield = Mathf.MoveToward(_yield, move, step * 3.5f);
        _distance += _velocity * step;
        delta.Y = 0;
        if (_car != null) _car.Body.Visible = delta.LengthSquared() < 210 * 210;
        if (delta.LengthSquared() >= 210 * 210) return;
        string id = paint % 2 == 0 ? Catalog.StarterCar : "gt_simulation_tsoon";
        if (_car == null)
        {
            if (meshes.Get(id) is not { } mesh) return;
            _car = new Vehicle(parent, mesh, CarModel.Get(id, paint), 512);
        }
        var (at, heading) = Pose(path, _distance);
        p = at + right * (lane + _yield);
        if (CityPlan.Current.KerbLift(p.X, p.Z) > 0) p = at + right * lane;
        double x = p.X * CityPlan.UnitsPerMetre, y = p.Z * CityPlan.UnitsPerMetre;
        var (pitch, roll) = SanDiegoMap.Current.SlopeAt(x, y, heading);
        Span<double> spin = stackalloc double[4];
        spin.Fill(_distance / .34);
        _car.Place(x, y, 0, heading, pitch, roll, spin, 0, limit < _cruise ? 1 : 0, speed: _velocity);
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
