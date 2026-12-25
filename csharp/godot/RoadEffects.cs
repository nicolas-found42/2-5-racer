using Godot;
using Racer.Core;
using Racer.Game.Render;

namespace RacerGodot;

// The simulation owns particle positions, impact timing and gate order. Godot depth-tests their billboards.
internal sealed class RoadEffects
{
    private readonly MultiMesh _puffs;
    private readonly MultiMesh _markers;
    private readonly CourseSigns _signs;

    public RoadEffects(Node3D parent)
    {
        _puffs = Batch(parent.GetNode<Node3D>("Particles"), Particles.Max + 2, "puff");
        _signs = new CourseSigns(parent.GetNode<Node3D>("RaceMarkers"));
        _markers = Batch(parent.GetNode<Node3D>("RaceMarkers"), Street.Places.Length + 2, "gate");
    }

    private static MultiMesh Batch(Node3D parent, int count, string shader)
    {
        var instances = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true,
            Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = count, VisibleInstanceCount = 0
        };
        parent.AddChild(new MultiMeshInstance3D
        {
            Multimesh = instances, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>($"res://{shader}.gdshader") }
        });
        return instances;
    }

    private static Vector3 At(double x, double y, double z) =>
        City.Ground(x, y, z) + Vector3.Up * (float)CityPlan.Current.RoadZ(x / 7.5, y / 7.5);

    private static void Put(MultiMesh batch, int i, Vector3 pos, float width, float height, Color color)
    {
        batch.SetInstanceTransform(i, new Transform3D(Basis.FromScale(new(width, height, 1)), pos));
        batch.SetInstanceColor(i, color);
    }

    public void Update(Run run, Particles p, bool attract)
    {
        _signs.Update(run, attract);
        int count = 0;
        var car = run.Car;
        if (!attract && !run.FreeRoam && run.State != RunState.Done)
        {
            Marker(run.Target.X, run.Target.Y, new Color(run.Target.Color), true);
            if (run.Event is { } ev && run.Gate + 1 < ev.Gates!.Length)
            {
                var next = ev.Gates[run.Gate + 1];
                Marker(next.X, next.Y, Colors.DarkOrange, false);
            }
            if (run.Event == null)
                foreach (var pl in Street.Places)
                    if (pl != run.Target && Street.Distance(car, pl) < 2800) Marker(pl.X, pl.Y, new Color(pl.Color), false);
        }
        _markers.VisibleInstanceCount = count;

        void Marker(double x, double y, Color tint, bool primary)
        {
            double distance = Sim.Hypot(x - car.X, y - car.Y);
            if (distance < 85 || distance > 4600) return;
            if (run.Event != null && primary && distance < 950) return;
            float height = primary ? 35 : 23;
            tint.A = (float)Math.Clamp((distance - 85) / 95, 0, 1) * (primary ? .92f : .45f);
            Put(_markers, count++, At(x, y, 0) + Vector3.Up * (height / 2), primary ? 9 : 5, height, tint);
        }

        for (int i = 0; i < p.N; i++)
        {
            float t = Math.Clamp(p.Life[i] / Math.Max(.01f, p.MaxLife[i]), 0, 1);
            float size = Math.Max(.05f, p.Size[i] * (p.Kind[i] == 1 ? .06f : .22f));
            var c = p.Col[i];
            Put(_puffs, i, At(p.X[i], p.Y[i], p.Z[i]), size, size,
                new Color(c.Red / 255f, c.Green / 255f, c.Blue / 255f, t * (p.Kind[i] == 0 ? .22f : 1)));
        }
        int n = p.N;
        if (car.NitroT > .04)
        {
            double length = car.Spec.Sx * Catalog.WorldScale * .5 + 1.4;
            double offset = car.Spec.Sy * Catalog.WorldScale * .18;
            double x = Math.Cos(car.A), y = Math.Sin(car.A);
            for (int side = -1; side <= 1; side += 2)
            {
                var pos = At(car.X - x * length - y * side * offset, car.Y - y * length + x * side * offset, car.Z + 2);
                Put(_puffs, n++, pos, .48f, .42f, new(.21f, .61f, 1, 1));
                if (car.Spec.Category == "bike") break;
            }
        }
        _puffs.VisibleInstanceCount = n;
    }
}
