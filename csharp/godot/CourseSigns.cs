using Godot;
using Racer.Core;

namespace RacerGodot;

internal sealed class CourseSigns
{
    private readonly Node3D _root = new(), _arch = new();
    private readonly Label3D _banner = new()
    {
        FontSize = 80, OutlineSize = 16, PixelSize = .012f, Position = new(0, 5.7f, 0),
        Modulate = new Color("fff4bd")
    };
    private readonly MeshInstance3D[] _arrows = new MeshInstance3D[10];
    private readonly StandardMaterial3D _paint = Paint("ffca43");
    private static StandardMaterial3D Paint(string hex) => new()
    {
        AlbedoColor = new Color(hex), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled
    };

    public CourseSigns(Node3D parent)
    {
        parent.AddChild(_root);
        _root.AddChild(_arch);
        _arch.AddChild(_banner);
        var dark = Paint("102138");
        void Beam(Vector3 pos, Vector3 size, Material material)
        {
            _arch.AddChild(new MeshInstance3D
            {
                Position = pos, Mesh = new BoxMesh { Size = size }, MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
        }
        Beam(new(0, 5.7f, -.12f), new(16, 1.55f, .12f), dark);
        Beam(new(0, 6.54f, 0), new(16, .12f, .18f), _paint);
        foreach (int side in new[] { -1, 1 })
        {
            Beam(new(side * 7.85f, 2.3f, 0), new(.3f, 6, .3f), _paint);
            for (int i = 0; i < 4; i++)
                Beam(new(side * (6 - i * .45f), 5.7f, 0), new(.25f, .85f, .1f), _paint);
        }
        var arrow = new ImmediateMesh();
        arrow.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        foreach (float s in new[] { 1f, -1f })
        {
            Vector3 tip = new(0, 0, -.94f), back = new(0, 0, -.28f);
            Vector3 edge = new(s, 0, .26f), tail = new(s, 0, .92f);
            foreach (var v in new[] { tip, edge, tail, tip, tail, back }) arrow.SurfaceAddVertex(v);
        }
        arrow.SurfaceEnd();
        for (int i = 0; i < _arrows.Length; i++)
        {
            _arrows[i] = new MeshInstance3D
            {
                Mesh = arrow, MaterialOverride = _paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            _root.AddChild(_arrows[i]);
        }
    }

    private static Vector3 Ground(Pt p) =>
        City.Ground(p.X, p.Y, 0) + Vector3.Up * (float)CityPlan.Current.RoadZ(p.X / 7.5, p.Y / 7.5);

    public void Update(Run run, bool attract)
    {
        _root.Visible = !attract && run.Event != null && run.State != RunState.Done;
        if (!_root.Visible) return;
        var ev = run.Event!;
        var target = ev.Gates![run.Gate];
        var leg = Street.RaceLegs(ev)[run.Gate];
        var before = leg.Count > 1 ? leg[^2] : new(ev.X, ev.Y);
        bool last = run.Gate == ev.Gates.Length - 1;
        _arch.Position = Ground(target);
        _arch.Rotation = new(0, (float)Math.Atan2(before.X - target.X, before.Y - target.Y), 0);
        _arch.Visible = Street.Distance(run.Car, run.Target) < 1800;
        _banner.Text = last ? "F I N I S H" : $"GATE   {run.Gate + 1:00}    /    {ev.Gates.Length:00}";
        _paint.AlbedoColor = last ? new Color("65ffd9") : new Color("ffca43");

        // Follow the actual GPS polyline even after a missed turn. Only mark the next 100 m.
        var route = Navigation.Route(run.Car, run.Target);
        double next = 9, length = 0;
        int n = 0;
        for (int i = 1; i < route.Count && n < _arrows.Length; i++)
        {
            var a = route[i - 1]; var b = route[i];
            double d = Street.Distance(a, b) / 7.5;
            if (d < .001) continue;
            while (next < length + d && n < _arrows.Length)
            {
                double t = (next - length) / d;
                var p = new Pt(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
                var pos = Ground(p) + Vector3.Up * .32f;
                var f = Ground(b) - Ground(a);
                _arrows[n++].LookAtFromPosition(pos, pos + f.Normalized() + Vector3.Up * .21f);
                next += 10;
            }
            length += d;
        }
        for (int i = 0; i < _arrows.Length; i++) _arrows[i].Visible = i < n;
    }
}
