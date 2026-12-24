using Godot;
using Racer.Core;
using Racer.Game.App;
using Racer.Game.Render;

namespace RacerGodot;

public partial class Fleet : Node3D
{
    private Vehicle? _player;
    private readonly List<Vehicle> _rivals = [];
    private Run? _current;
    private Traffic[] _traffic = [];
    private Node3D _trafficRoot = null!;

    internal void Setup(CityLayout layout)
    {
        _trafficRoot = GetNode<Node3D>("Traffic");
        _traffic = layout.GetNode("Traffic").GetChildren().Cast<Path3D>().Select(path => new Traffic(path, layout.TrafficMetresPerSecond)).ToArray();
    }

    internal Vector3 Draw(GameApp app, Run run, double dt)
    {
        var c = run.Car;
        if (_current != run)
        {
            _player?.Body.QueueFree();
            var (mesh, model) = CarKit.Resolve(app.Meshes.Get(c.Spec.Id)!, CarModel.Get(c.Spec.Id, c.PaintIndex), app.R.PlayerLook?.Invoke(c.Spec.Id));
            _player = new Vehicle(GetNode<Node3D>("Player"), mesh, model, 2048);
            foreach (var rival in _rivals) rival.Body.QueueFree();
            _rivals.Clear();
            foreach (var r in run.Rivals)
                _rivals.Add(new Vehicle(GetNode<Node3D>("Rivals"), app.Meshes.Get(r.CarId)!, CarModel.Get(r.CarId, r.Paint), 1024));
            _current = run;
        }
        _player!.Place(c.X, c.Y, c.Z, c.A, c.Pitch - c.SlopePitch, c.Roll - c.SlopeRoll, c.WheelSpin, c.WheelSteer, c.Brk);
        _player.Body.Visible = c.Sink < .2;
        Span<double> spin = stackalloc double[4];
        for (int i = 0; i < run.Rivals.Count; i++)
        {
            var r = run.Rivals[i];
            var (pitch, roll) = app.World.SanDiego!.SlopeAt(r.X, r.Y, r.A);
            spin.Fill(r.WheelSpin);
            _rivals[i].Place(r.X, r.Y, 0, r.A, pitch, roll, spin, r.WheelSteer, 0);
        }
        foreach (var t in _traffic) t.Update(_trafficRoot, app.Meshes, app.State == GameState.Race ? dt : 0);
        return _player.Body.Position;
    }
}
