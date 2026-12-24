using Godot;
using Racer.Core;
using Racer.Game.Render.Gpu;

namespace RacerGodot;

/// <summary>Scene marker positions are in metres. The driving simulation uses 7.5 units per metre.</summary>
internal static class CityMarkers
{
    public static Place Location(Node3D marker, SanDiegoMap map)
    {
        var p = marker.Position;
        double x = p.X * map.Scale, y = p.Z * map.Scale;
        if (x < 0 || y < 0 || x > map.MapW || y > map.MapH)
            throw new InvalidDataException($"{marker.Name} outside city");
        return new Place { Name = marker.Name, X = x, Y = y, A = -marker.Rotation.Y };
    }

    public static void Apply(CityLayout city, SanDiegoMap map)
    {
        foreach (var item in city.GetNode("Locations").GetChildren().Cast<Marker3D>())
        {
            var p = Location(item, map);
            int race = item.GetMeta("race").AsInt32();
            int index = item.GetMeta("index").AsInt32();
            if (race >= 0 && index >= 0) map.Races[race].Gates![index] = new(p.X, p.Y);
            else
            {
                Place place = race < 0 ? map.Shops[index] : map.Races[race];
                (place.X, place.Y, place.A) = (p.X, p.Y, p.A);
            }
        }
        map.Spawns = city.GetNode("Spawns").GetChildren().Cast<Marker3D>().Select(m => Location(m, map)).ToArray();
    }

    public static CityLights Lighting(CityLayout city, CityPlan plan)
    {
        var lights = new CityLights(plan);
        var used = new HashSet<int>();
        foreach (var handle in city.GetNode("Streetlights").GetChildren().Cast<Marker3D>())
        {
            var source = handle.GetMeta("foot").AsVector2();
            int i = Closest(lights, source);
            var pole = lights.Poles[i];
            if (!used.Add(i) || new Vector2(pole.Foot.X, pole.Foot.Y).DistanceTo(source) > 4)
                throw new InvalidDataException($"Road changed under {handle.Name}. Delete this marker and select the lamp again.");
            var p = Location(handle, plan.Map);
            float x = handle.Position.X, z = handle.Position.Z;
            var foot = new System.Numerics.Vector3(x, z, (float)(plan.RoadZ(p.X / plan.Map.Scale, p.Y / plan.Map.Scale) + CityPlan.KerbHeight));
            var light = lights.Lights[i];
            light.Pos += foot - pole.Foot;
            lights.Lights[i] = light;
            lights.Poles[i] = pole with { Foot = foot };
        }
        return lights;
    }

    private static int Closest(CityLights lamps, Vector2 at) => Enumerable.Range(0, lamps.Poles.Count)
        .MinBy(i => new Vector2(lamps.Poles[i].Foot.X, lamps.Poles[i].Foot.Y).DistanceSquaredTo(at));

#if TOOLS
    private static T Add<T>(CityLayout city, string group, T node) where T : Node
    {
        city.GetNode(group).AddChild(node, true);
        node.Owner = city;
        return node;
    }

    public static void ShowLocations(CityLayout city)
    {
        var map = SanDiegoMap.Current;
        void AddPlace(int race, int index, string name, double x, double y, double heading = 0)
        {
            if (city.GetNode("Locations").GetChildren().Any(n => n.GetMeta("race").AsInt32() == race && n.GetMeta("index").AsInt32() == index)) return;
            var pos = City.Ground(x, y, map.HeightAt(x, y)) + Vector3.Up;
            var marker = Add(city, "Locations", new Marker3D { Name = name, Position = pos, GizmoExtents = 6, Rotation = Vector3.Down * (float)heading });
            marker.SetMeta("race", race);
            marker.SetMeta("index", index);
        }
        for (int i = 0; i < map.Shops.Length; i++)
        {
            var shop = map.Shops[i];
            AddPlace(-1, i, i == 0 ? "Garage" : "Dealer", shop.X, shop.Y, shop.A);
        }
        for (int i = 0; i < map.Races.Length; i++)
        {
            var race = map.Races[i];
            AddPlace(i, -1, $"Race{i + 1}_Start", race.X, race.Y);
            for (int j = 0; j < race.Gates!.Length; j++)
            {
                var gate = race.Gates[j];
                AddPlace(i, j, $"Race{i + 1}_Gate{j + 1}", gate.X, gate.Y);
            }
        }
    }

    public static Marker3D Lamp(CityLayout city, Vector3 cursor)
    {
        var lamps = Lighting(city, city.ReadMap().Plan);
        int i = Closest(lamps, new(cursor.X, cursor.Z));
        var p = lamps.Poles[i].Foot;
        var marker = city.GetNode("Streetlights").GetNodeOrNull<Marker3D>($"Pole{i}");
        if (marker != null) return marker;
        marker = Add(city, "Streetlights", new Marker3D { Name = $"Pole{i}", Position = new(p.X, p.Z + 8, p.Y), GizmoExtents = 4 });
        marker.SetMeta("foot", new Vector2(p.X, p.Y));
        return marker;
    }

    public static Marker3D Marker(CityLayout city, string group, Vector3 cursor)
        => Add(city, group, new Marker3D { Name = group == "Spawns" ? "Spawn" : "Camera", Position = cursor, GizmoExtents = 4 });

    public static Path3D Route(CityLayout city, Vector3 cursor)
    {
        var curve = new Curve3D();
        curve.AddPoint(cursor);
        curve.AddPoint(cursor + Vector3.Back * 40);
        return Add(city, "Traffic", new Path3D { Name = "Route", Curve = curve });
    }
#endif
}
