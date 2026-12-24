using Godot;
using Racer.Core;
using Racer.Game.Render.Gpu;

namespace RacerGodot;

/// <summary>Only the handles and artist-created lights belong to city.tscn. The preview has no scene owner.</summary>
[Tool]
public partial class CityLayout : Node3D
{
    private Node3D Edits => GetNode<Node3D>("Edits");

    public SanDiegoMap ReadMap()
    {
        if (Edits.GetChildCount() == 0) return SanDiegoMap.Current;
        var roads = new Dictionary<int, Pt>();
        var buildings = new Dictionary<int, Pt>();
        foreach (var node in Edits.GetChildren())
        {
            if (node is not Marker3D handle || !handle.HasMeta("source_index") || !handle.HasMeta("road"))
                throw new InvalidDataException($"Unexpected city handle {node.Name}");
            var group = handle.GetMeta("road").AsBool() ? roads : buildings;
            group.Add(handle.GetMeta("source_index").AsInt32(), new Pt(handle.Position.X, handle.Position.Z));
        }
        return SanDiegoMap.FromLayout(roads, buildings);
    }

#if TOOLS
    [ExportToolButton("Edit nearest building")]
    public Callable Building => Callable.From(() => SelectHandle(false));
    [ExportToolButton("Edit nearest road node")]
    public Callable Road => Callable.From(() => SelectHandle(true));
    [ExportToolButton("Rebuild city preview")]
    public Callable Rebuild => Callable.From(Refresh);

    private Node3D? _preview;

    public override void _Ready()
    {
        if (Engine.IsEditorHint()) Callable.From(Refresh).CallDeferred();
    }

    private void SelectHandle(bool road)
    {
        var handle = Pin(road);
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
        var mesh = new CityMesh(plan, new CityLights(plan));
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
        copy.Free();
        GD.Print("City edits survived save, reload and rebake");
    }
#endif
}
