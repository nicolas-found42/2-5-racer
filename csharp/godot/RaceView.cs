using Godot;
using Racer.Core;
using Racer.Game.App;
using Racer.Game.Platform;

namespace RacerGodot;

public partial class RaceView : Node3D
{
    private RoadEffects _effects = null!;
    private Vector3[] _roadside = [];
    private float _range;
    public Camera3D Camera { get; private set; } = null!;

    internal void Setup(CityLayout layout)
    {
        Camera = GetNode<Camera3D>("Camera");
        _effects = new RoadEffects(this);
        _roadside = layout.GetNode("Cameras").GetChildren().Cast<Marker3D>().Select(m => m.Position).ToArray();
        _range = layout.CameraRange;
    }

    internal void Replay(bool held)
    {
        GetNode<Node3D>("Particles").Visible = !held;
        GetNode<Node3D>("RaceMarkers").Visible = !held;
    }

    internal void Draw(Host host, Run run, double dt, Vector3 player)
    {
        var app = host.App;
        _effects.Update(run, app.R.P, app.State == GameState.Attract);
        var cam = app.R.World3D.Cam;
        if (app.State == GameState.Attract) cam.Update(app.World, run, app.R.Cam, dt, true, false, (int)host.W, (int)host.H);
        float limit = app.R.V.Quality > .5 ? 2304000 : 1300000;
        GetViewport().Scaling3DScale = Math.Min(1, MathF.Sqrt(limit / (host.W * host.H)));
        Camera.Fov = (float)cam.FovYDeg;
        Camera.LookAtFromPosition(City.Ground(cam.EyeX, cam.EyeY, cam.EyeZ), City.Ground(cam.LookX, cam.LookY, cam.LookZ));
        float range = _range;
        foreach (var eye in _roadside)
        {
            Vector3 target = player + Vector3.Up;
            float distance = target.DistanceTo(eye);
            if (distance >= range || new Vector2(eye.X - target.X, eye.Z - target.Z).Length() < .5f) continue;
            Camera.LookAtFromPosition(eye, target);
            range = distance;
        }
    }
}
