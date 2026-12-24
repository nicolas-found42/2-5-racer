using SDL;
using SkiaSharp;

namespace Racer.Game.Render.Gpu;

/// <summary>Loads the city's material pictures into two texture arrays: colour, and surface (normal x and y, roughness).</summary>
public static unsafe class Materials
{
    public const int Size = 1024;

    public static (nint Colors, nint Surfaces) Load(GpuDevice gpu, string dir)
    {
        const SDL_GPUTextureUsageFlags use = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER | SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET;
        int mips = (int)Math.Log2(Size) + 1;
        SDL_GPUTexture* Array(SDL_GPUTextureFormat f) => gpu.Keep(gpu.Texture(Size, Size, f, use, Layers.Count, mips, SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_2D_ARRAY));
        var colors = Array(SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM_SRGB);
        var surfaces = Array(SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_R8G8B8A8_UNORM);
        var pixels = new byte[Layers.Count * 2][];
        Parallel.For(0, pixels.Length, i =>
        {
            string name = ((Layer)(i / 2)).ToString().ToLowerInvariant();
            pixels[i] = Decode(Path.Combine(dir, name + (i % 2 == 0 ? ".color.jpg" : ".surface.jpg"))) ?? Flat(i % 2 == 0 ? 0x808080u : 0x8080C0u);
        });
        for (int i = 0; i < pixels.Length; i++) gpu.Upload(i % 2 == 0 ? colors : surfaces, i / 2, Size, Size, pixels[i], i >= pixels.Length - 2);
        return ((nint)colors, (nint)surfaces);
    }

    private static byte[]? Decode(string path)
    {
        if (!File.Exists(path)) return null;
        using var codec = SKCodec.Create(path) ?? throw new InvalidDataException(path);
        if (codec.Info.Width != Size || codec.Info.Height != Size) throw new InvalidDataException($"{path} is not {Size} pixels square");
        var info = new SKImageInfo(Size, Size, SKColorType.Rgba8888, SKAlphaType.Opaque);
        var px = new byte[info.BytesSize];
        fixed (byte* p = px) if (codec.GetPixels(info, (nint)p) != SKCodecResult.Success) throw new InvalidDataException(path);
        return px;
    }

    private static byte[] Flat(uint rgb)
    {
        var px = new byte[Size * Size * 4];
        System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(px.AsSpan()).Fill(0xFF000000 | (rgb & 255) << 16 | (rgb & 0xFF00) | rgb >> 16);
        return px;
    }
}
