using Godot;
using Racer.Core;

namespace RacerGodot;

/// <summary>Pairs of illuminated wayfinding pylons set just beyond the kerbs of the feature course.</summary>
internal static class Landmarks
{
    public static void Place(Node3D parent, CityPlan plan)
    {
        var legs = Street.RaceLegs(Street.Races[0]);
        string[] names = ["GASLAMP", "HARBOR", "MARINA", "DOWNTOWN"];
        string[] colors = ["ffc45a", "62e7ff", "75ffc0", "ff819a"];
        for (int i = 0; i < names.Length && i * 2 < legs.Length; i++)
        {
            var leg = legs[i * 2];
            if (leg.Count < 2) continue;
            var a = City.Ground(leg[0].X, leg[0].Y, 0);
            var b = City.Ground(leg[1].X, leg[1].Y, 0);
            var f = (b - a).Normalized();
            if (f.LengthSquared() < .5f) continue;
            var center = a.MoveToward(b, 21);
            var color = new Color(colors[i]);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 offset = side * f.Cross(Vector3.Up);
                var foot = center;
                int step = 0;
                while (step++ < 80 && plan.KerbLift(foot.X, foot.Z) == 0) foot += offset * .4f;
                if (step >= 80) continue;
                foot += offset * .9f;
                foot.Y = (float)plan.RoadZ(foot.X, foot.Z);
                var tower = new Node3D { Position = foot, Rotation = new(0, Mathf.Atan2(-f.X, -f.Z), 0) };
                parent.AddChild(tower);
                void Post(Vector3 pos, Vector3 size, bool neon)
                {
                    tower.AddChild(new MeshInstance3D
                    {
                        Mesh = new BoxMesh { Size = size }, Position = pos, VisibilityRangeEnd = 260,
                        MaterialOverride = new StandardMaterial3D
                        {
                            AlbedoColor = new Color("11182c"), EmissionEnabled = neon,
                            Emission = color, EmissionEnergyMultiplier = 3
                        }
                    });
                }
                Post(new(0, 4, 0), new(1.65f, 8, .52f), false);
                Post(new(0, 8, 0), new(1.65f, .19f, .52f), true);
                Post(new(-side * .78f, 3.8f, .27f), new(.09f, 7.6f, .10f), true);
                tower.AddChild(new Label3D
                {
                    Text = names[i], PixelSize = .012f, FontSize = 78, Modulate = color,
                    Position = new(0, 4.8f, .29f), Rotation = new(0, 0, Mathf.Pi * .5f), VisibilityRangeEnd = 160
                });
                tower.AddChild(new OmniLight3D
                {
                    Position = new(0, 2.7f, .7f), OmniRange = 8, LightColor = color, LightEnergy = 14,
                    DistanceFadeEnabled = true, DistanceFadeBegin = 90, DistanceFadeLength = 35
                });
            }
        }
    }
}
