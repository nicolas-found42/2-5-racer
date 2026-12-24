using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Racer.Core;
using SDL;
using static SDL.SDL3;
using Format = SDL.SDL_GPUTextureFormat;
using Usage = SDL.SDL_GPUTextureUsageFlags;

namespace Racer.Game.Render.Gpu;

/// <summary>What every view of the city shares: its triangles, materials, lamps, the cars' skins and the programs that draw them.</summary>
public sealed unsafe class GpuCity
{
    internal const Format Hdr = Format.SDL_GPU_TEXTUREFORMAT_R16G16B16A16_FLOAT, Deep = Format.SDL_GPU_TEXTUREFORMAT_D32_FLOAT;
    /// <summary>Colour and occlusion; normal; roughness, metal, wetness and coat; light given off; motion.</summary>
    internal static readonly Format[] Surfaces =
        [Format.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM_SRGB, Hdr, Format.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM, Hdr, Format.SDL_GPU_TEXTUREFORMAT_R16G16_FLOAT];

    /// <summary>The city for this process, or null where there is no graphics card to use.</summary>
    public static GpuCity? Shared => LazyShared.Value;
    private static readonly Lazy<GpuCity?> LazyShared = new(() => GpuDevice.TryCreate() is { } d ? new GpuCity(d) : null);

    internal readonly GpuDevice Gpu;
    internal readonly CityPlan Plan = CityPlan.Current;
    internal readonly CityMesh Mesh;
    internal readonly CityLights Lamps;
    internal readonly SDL_GPUGraphicsPipeline* City, Car, Ao, Mirror, Light, Resolve, Down, Up, Finish, Peek;
    internal readonly SDL_GPUSampler* Clamp, Point, Tile;
    internal readonly SDL_GPUTexture* Colors, Bumps;
    internal readonly SDL_GPUBuffer* Vertices, Indices, Lights, Grid;
    internal readonly Vector4[] LayerScales = new Vector4[8];

    private GpuCity(GpuDevice gpu)
    {
        Gpu = gpu;
        Lamps = new CityLights(Plan);
        Mesh = new CityMesh(Plan, Lamps);
        Vertices = gpu.Buffer<CityVertex>(Mesh.Vertices, SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX);
        Indices = gpu.Buffer<uint>(Mesh.Indices, SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_INDEX);
        Grid = gpu.Buffer<uint>(Lamps.Grid(Plan.Map), SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_GRAPHICS_STORAGE_READ);
        Lights = gpu.Buffer<GpuLight>(CollectionsMarshal.AsSpan(Lamps.Lights), SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_GRAPHICS_STORAGE_READ);
        var (colors, bumps) = Materials.Load(gpu, Path.Combine(Platform.Paths.DataDir(), "world", "materials")); Colors = (SDL_GPUTexture*)colors; Bumps = (SDL_GPUTexture*)bumps;
        for (int i = 0; i < Layers.Count; i++) LayerScales[i / 4][i % 4] = Layers.Metres[i];

        Clamp = gpu.Sampler(true, false); Point = gpu.Sampler(false, false); Tile = gpu.Sampler(true, true, aniso: 12);
        const SDL_GPUVertexElementFormat f2 = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT2, f3 = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_FLOAT3,
            s4 = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_BYTE4_NORM, u4 = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_UBYTE4, n4 = SDL_GPUVertexElementFormat.SDL_GPU_VERTEXELEMENTFORMAT_UBYTE4_NORM;
        City = gpu.Pipeline(new() { Vert = "city.vert", Frag = "city.frag", Targets = Surfaces, Depth = true, Stride = CityVertex.Size, Attributes = [(f3, 0), (s4, 12), (f2, 16), (u4, 24), (n4, 28)] });
        Car = gpu.Pipeline(new() { Vert = "car.vert", Frag = "car.frag", Targets = Surfaces, Depth = true, Stride = CarVertex.Size, Attributes = [(f3, 0), (s4, 12), (f2, 16)] });
        SDL_GPUGraphicsPipeline* Full(string frag, Format to) => gpu.Pipeline(new() { Vert = "full.vert", Frag = frag, Targets = [to] });
        Ao = Full("ao.frag", Format.SDL_GPU_TEXTUREFORMAT_R8_UNORM);
        Mirror = Full("mirror.frag", Hdr); Light = Full("light.frag", Hdr); Resolve = Full("resolve.frag", Hdr);
        Down = Full("down.frag", Hdr); Finish = Full("finish.frag", Format.SDL_GPU_TEXTUREFORMAT_B8G8R8A8_UNORM); Peek = Full("peek.frag", Format.SDL_GPU_TEXTUREFORMAT_R32_FLOAT);
        Up = gpu.Pipeline(new() { Vert = "full.vert", Frag = "up.frag", Targets = [Hdr], Mix = GpuDevice.Blend.Add });
    }

    // ----- cars -----
    internal sealed class CarParts
    {
        public nint Vertices, Color, Material;
        public int Count, Size;
        public long Used;
    }

    private readonly Dictionary<(CarMeshData, CarModel), CarParts> _cars = new(MeshAndModel.Instance);
    private long _clock;
    private const int Keep = 12;

    private sealed class MeshAndModel : IEqualityComparer<(CarMeshData Mesh, CarModel Model)>
    {
        public static readonly MeshAndModel Instance = new();
        public bool Equals((CarMeshData Mesh, CarModel Model) a, (CarMeshData Mesh, CarModel Model) b) => ReferenceEquals(a.Mesh, b.Mesh) && ReferenceEquals(a.Model, b.Model);
        public int GetHashCode((CarMeshData Mesh, CarModel Model) k) => HashCode.Combine(RuntimeHelpers.GetHashCode(k.Mesh), RuntimeHelpers.GetHashCode(k.Model));
    }

    /// <summary>A car's skin, painted the first time it is asked for. Call it before a frame's commands begin.</summary>
    internal CarParts Skin(CarMeshData mesh, CarModel model, byte[] corners, bool near)
    {
        if (_cars.TryGetValue((mesh, model), out var hit)) { hit.Used = ++_clock; return hit; }
        if (_cars.Count >= Keep)
        {
            var old = _cars.MinBy(c => c.Value.Used);
            SDL_WaitForGPUIdle(Gpu.Handle);
            SDL_ReleaseGPUBuffer(Gpu.Handle, (SDL_GPUBuffer*)old.Value.Vertices);
            SDL_ReleaseGPUTexture(Gpu.Handle, (SDL_GPUTexture*)old.Value.Color); SDL_ReleaseGPUTexture(Gpu.Handle, (SDL_GPUTexture*)old.Value.Material);
            _cars.Remove(old.Key);
        }
        var skin = new CarSkin(model, mesh, corners, near ? 2048 : 1024);
        int size = skin.Size;
        const Usage use = Usage.SDL_GPU_TEXTUREUSAGE_SAMPLER | Usage.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET;
        // Three mip levels: beyond that a patch would blend with its neighbours.
        var color = Gpu.Texture(size, size, Format.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM_SRGB, use, 1, 3);
        var material = Gpu.Texture(size / 2, size / 2, Format.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM, use, 1, 2);
        Gpu.Upload(color, 0, size, size, skin.Color, true); Gpu.Upload(material, 0, size / 2, size / 2, skin.Material, true);
        return _cars[(mesh, model)] = new CarParts
        {
            Vertices = (nint)Gpu.Buffer<CarVertex>(skin.Vertices, SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX), Color = (nint)color, Material = (nint)material,
            Count = skin.Vertices.Length, Size = size, Used = ++_clock,
        };
    }
}
