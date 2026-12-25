using Godot;
using Racer.Core;
using Racer.Game.Render.Gpu;

namespace RacerGodot;

/// <summary>Only the handles and artist-created lights belong to city.tscn. The preview has no scene owner.</summary>
[Tool]
public partial class CityLayout : Node3D
{
    private Node3D Edits => GetNode<Node3D>("Edits");

    public enum Sky { Clear, Haze, Fog }
    [ExportGroup("Lighting and weather")]
    [Export(PropertyHint.Range, "0,23.99,0.25")] public float Hour { get; set; } = 20;
    [Export] public Sky Weather { get; set; } = Sky.Haze;
    [Export(PropertyHint.Range, "0.4,3,0.01")] public float Exposure { get; set; } = 1.16f;
    [ExportGroup("Roadside cameras and traffic")]
    [Export(PropertyHint.Range, "0,150,1")] public float CameraRange { get; set; } = 45;
    [Export(PropertyHint.Range, "1,30,1")] public float TrafficMetresPerSecond { get; set; } = 10;

    [Export(PropertyHint.Range, "0,16,1")] public int BoulevardCars { get; set; } = 10;

    public SanDiegoMap ReadMap()
    {
        if (Edits.GetChildCount() == 0 && GetNode("Locations").GetChildCount() == 0 && GetNode("Spawns").GetChildCount() == 0) return SanDiegoMap.Current;
        var roads = new Dictionary<int, Pt>();
        var buildings = new Dictionary<int, Pt>();
        foreach (var node in Edits.GetChildren())
        {
            if (node is not Marker3D handle || !handle.HasMeta("source_index") || !handle.HasMeta("road"))
                throw new InvalidDataException($"Unexpected city handle {node.Name}");
            var group = handle.GetMeta("road").AsBool() ? roads : buildings;
            group.Add(handle.GetMeta("source_index").AsInt32(), new Pt(handle.Position.X, handle.Position.Z));
        }
        var map = SanDiegoMap.FromLayout(roads, buildings);
        CityMarkers.Apply(this, map);
        return map;
    }

#if TOOLS
    private Vector3 Cursor => GetNode<Marker3D>("Cursor").Position;
    [ExportGroup("Place at cursor")]
    [ExportToolButton("Add vehicle spawn")]
    public Callable Spawn => Callable.From(() => Select(CityMarkers.Marker(this, "Spawns", Cursor)));
    [ExportToolButton("Add roadside camera")]
    public Callable Camera => Callable.From(() => Select(CityMarkers.Marker(this, "Cameras", Cursor)));
    [ExportToolButton("Add traffic path")]
    public Callable TrafficPath => Callable.From(() => Select(CityMarkers.Route(this, Cursor)));
    [ExportGroup("Map editing")]
    [ExportToolButton("Show races, gates and shops")]
    public Callable Locations => Callable.From(() => { CityMarkers.ShowLocations(this); EditorInterface.Singleton.MarkSceneAsUnsaved(); });
    [ExportToolButton("Edit nearest streetlight")]
    public Callable Lamp => Callable.From(() => Select(CityMarkers.Lamp(this, Cursor)));
    [ExportToolButton("Edit nearest building")]
    public Callable Building => Callable.From(() => Select(Pin(false)));
    [ExportToolButton("Edit nearest road node")]
    public Callable Road => Callable.From(() => Select(Pin(true)));
    [ExportToolButton("Rebuild city preview")]
    public Callable Rebuild => Callable.From(Refresh);

    private Node3D? _preview;

    public override void _Ready()
    {
        if (Engine.IsEditorHint()) Callable.From(Refresh).CallDeferred();
    }

    private static void Select(Node handle)
    {
        var editor = EditorInterface.Singleton;
        editor.MarkSceneAsUnsaved();
        editor.GetSelection().Clear();
        editor.GetSelection().AddNode(handle);
        editor.EditNode(handle);
    }

    private Marker3D Pin(bool road)
    {
        var map = ReadMap();
        var cursor = GetNode<Marker3D>("Cursor").Position;
        double x = cursor.X * map.Scale, y = cursor.Z * map.Scale;
        int id = road ? map.NearestNode(x, y) : Enumerable.Range(0, map.Buildings.Length)
            .MinBy(i => Sim.Hypot(map.Buildings[i].X - x, map.Buildings[i].Y - y));
        foreach (var item in Edits.GetChildren())
            if (item.GetMeta("road").AsBool() == road && item.GetMeta("source_index").AsInt32() == id) return (Marker3D)item;
        var pos = road ? City.Ground(map.Nodes[id].X, map.Nodes[id].Y, map.Nodes[id].Z)
            : City.Ground(map.Buildings[id].X, map.Buildings[id].Y, map.Buildings[id].BaseZ + map.Buildings[id].Height);
        var marker = new Marker3D { Name = (road ? "Road" : "Building") + id, Position = pos, GizmoExtents = 8 };
        marker.SetMeta("road", road);
        marker.SetMeta("source_index", id);
        Edits.AddChild(marker);
        marker.Owner = this;
        return marker;
    }

    private void Refresh()
    {
        if (!IsInsideTree() || EditorInterface.Singleton.GetEditedSceneRoot() != this) return;
        var next = Bake("res://.godot/city-preview.scn");
        _preview?.QueueFree();
        _preview = next;
        AddChild(next);
    }

    // Use a lightweight daylight material for layout. The game bakes night materials and lights from the same plan.
    private Node3D Bake(string path)
    {
        var plan = ReadMap().Plan;
        var mesh = new CityMesh(plan, CityMarkers.Lighting(this, plan));
        var blocks = new Node3D { Name = "Preview" };
        var mat = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled, Roughness = 1
        };
        City.AddBlocks(blocks, mesh, mat);
        foreach (var block in blocks.GetChildren()) block.Owner = blocks;
        using var packed = new PackedScene();
        if (packed.Pack(blocks) != Error.Ok || ResourceSaver.Save(packed, path) != Error.Ok) throw new IOException(path);
        blocks.Free();
        using var saved = ResourceLoader.Load<PackedScene>(path, cacheMode: ResourceLoader.CacheMode.Ignore);
        var instance = saved.Instantiate<Node3D>();
        if (instance.GetChildCount() != mesh.Chunks.Length) throw new InvalidDataException("Incomplete city preview");
        GD.Print($"Preview OK: {instance.GetChildCount()} blocks, {Edits.GetChildCount()} edits");
        return instance;
    }

    internal void CheckRoundTrip(string directory)
    {
        Directory.CreateDirectory(directory);
        var road = Pin(true);
        var building = Pin(false);
        road.Position += Vector3.Right * 2;
        building.Position += Vector3.Back * 3;
        CityMarkers.ShowLocations(this);
        var gate = GetNode<Marker3D>("Locations/Race1_Gate1");
        var start = GetNode<Marker3D>("Locations/Race1_Start");
        var shop = GetNode<Marker3D>("Locations/Dealer");
        gate.Position += Vector3.Right * 3;
        start.Position += Vector3.Back;
        shop.Position += Vector3.Right;
        var lamp = CityMarkers.Lamp(this, Cursor);
        lamp.Position += Vector3.Right * 2;
        var spawn = CityMarkers.Marker(this, "Spawns", Cursor);
        spawn.RotationDegrees = Vector3.Down * 90;
        var camera = CityMarkers.Marker(this, "Cameras", Cursor + Vector3.Right * 8 + Vector3.Forward * 6);
        var path = CityMarkers.Route(this, Cursor + Vector3.Left * 4);
        Hour = 12; Weather = Sky.Fog; Exposure = .93f;
        string file = Path.Combine(directory, "test-city.tscn");
        using var packed = new PackedScene();
        if (packed.Pack(this) != Error.Ok || ResourceSaver.Save(packed, file) != Error.Ok) throw new IOException(file);
        using var saved = ResourceLoader.Load<PackedScene>(file, cacheMode: ResourceLoader.CacheMode.Ignore);
        var copy = saved.Instantiate<CityLayout>();
        copy.Bake(Path.Combine(directory, "preview.scn")).Free();
        var map = copy.ReadMap();
        int node = road.GetMeta("source_index").AsInt32(), box = building.GetMeta("source_index").AsInt32();
        if (Math.Abs(map.Nodes[node].X / map.Scale - road.Position.X) > .01 ||
            Math.Abs(map.Buildings[box].Y / map.Scale - building.Position.Z) > .01)
            throw new InvalidDataException("Rebuilding the preview lost a city edit");
        static bool Same(double a, double b) => Math.Abs(a - b) < .01;
        var savedPath = copy.GetNode<Path3D>($"Traffic/{path.Name}");
        var (pose, _) = Traffic.Pose(savedPath, 10);
        var blocked = Traffic.React(10, 4, 0);
        var clear = Traffic.React(10, 50, 0);
        if (blocked.Speed != 0 || blocked.Yield == 0 || clear.Speed != 10 || clear.Yield != 0)
            throw new InvalidDataException("Traffic did not yield to driver and resume");
        var lights = CityMarkers.Lighting(copy, map.Plan);
        if (!Same(map.Races[0].Gates![0].X / map.Scale, gate.Position.X) ||
            !Same(map.Races[0].Y / map.Scale, start.Position.Z) ||
            !Same(map.Shops[1].X / map.Scale, shop.Position.X) ||
            !Same(map.Spawns[^1].A, Math.PI / 2) || !Same(map.Spawns[^1].X / map.Scale, spawn.Position.X) ||
            !Same(copy.GetNode<Marker3D>($"Cameras/{camera.Name}").Position.Y, camera.Position.Y) ||
            !Same(pose.Z, Cursor.Z + 10) || copy.Weather != Sky.Fog || copy.Hour != 12 || !Same(copy.Exposure, .93) ||
            !lights.Poles.Any(p => Same(p.Foot.X, lamp.Position.X) && Same(p.Foot.Y, lamp.Position.Z)))
            throw new InvalidDataException("Scene marker or environment changed after save");
        GD.Print("Locations, streetlights, spawn, camera, traffic path and sky OK");
        copy.Free();
        GD.Print("City edits survived save, reload and rebake");
    }
#endif
}
