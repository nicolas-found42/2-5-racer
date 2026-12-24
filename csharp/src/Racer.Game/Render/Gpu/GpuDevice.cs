using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using SDL;
using static SDL.SDL3;

namespace Racer.Game.Render.Gpu;

/// <summary>
/// The graphics card, through SDL's GPU API. It draws into textures and reads the result back, so it needs no window:
/// screenshots, tests and the game itself all use the same path. <see cref="TryCreate"/> returns null where there is no
/// usable card, and the game then falls back to the software renderer.
/// </summary>
public sealed unsafe class GpuDevice : IDisposable
{
    public readonly SDL_GPUDevice* Handle;
    private readonly List<Action> _release = [];

    private GpuDevice(SDL_GPUDevice* handle) { Handle = handle; }

    public static GpuDevice? TryCreate()
    {
        if (!OperatingSystem.IsMacOS() || Environment.GetEnvironmentVariable("RACER_GPU") == "0") return null;
        // SDL refuses a GPU device under its dummy video driver, because only the real one can make Metal views.
        // Without a window the real driver shows nothing, and the background hint keeps it out of the Dock.
        if ((SDL_WasInit(SDL_InitFlags.SDL_INIT_VIDEO) & SDL_InitFlags.SDL_INIT_VIDEO) == 0)
        {
            SDL_SetHintWithPriority(SDL_HINT_MAC_BACKGROUND_APP, "1"u8, SDL_HintPriority.SDL_HINT_OVERRIDE);
            SDL_SetHintWithPriority(SDL_HINT_VIDEO_DRIVER, "cocoa"u8, SDL_HintPriority.SDL_HINT_OVERRIDE);
            bool ok = SDL_InitSubSystem(SDL_InitFlags.SDL_INIT_VIDEO);
            SDL_ResetHint(SDL_HINT_VIDEO_DRIVER);
            if (!ok) return null;
        }
        bool debug = Environment.GetEnvironmentVariable("RACER_GPU_DEBUG") == "1";
        var d = SDL_CreateGPUDevice(SDL_GPUShaderFormat.SDL_GPU_SHADERFORMAT_MSL, debug, (byte*)null);
        return d == null ? null : new GpuDevice(d);
    }

    internal static T* Check<T>(T* p, string what) where T : unmanaged =>
        p != null ? p : throw new InvalidOperationException($"{what}: {SDL_GetError()}");

    // ----- textures -----
    public SDL_GPUTexture* Texture(int w, int h, SDL_GPUTextureFormat format, SDL_GPUTextureUsageFlags usage, int layers = 1, int mips = 1,
        SDL_GPUTextureType type = SDL_GPUTextureType.SDL_GPU_TEXTURETYPE_2D)
    {
        var info = new SDL_GPUTextureCreateInfo
        {
            type = type, format = format, usage = usage, width = (uint)w, height = (uint)h,
            layer_count_or_depth = (uint)layers, num_levels = (uint)mips, sample_count = SDL_GPUSampleCount.SDL_GPU_SAMPLECOUNT_1,
        };
        return Check(SDL_CreateGPUTexture(Handle, &info), "texture");
    }

    /// <summary>A texture that lives as long as the device.</summary>
    public SDL_GPUTexture* Keep(SDL_GPUTexture* t) { var p = (nint)t; _release.Add(() => SDL_ReleaseGPUTexture(Handle, (SDL_GPUTexture*)p)); return t; }

    public SDL_GPUSampler* Sampler(bool linear, bool repeat, bool mips = true, float aniso = 1, bool compare = false)
    {
        var f = linear ? SDL_GPUFilter.SDL_GPU_FILTER_LINEAR : SDL_GPUFilter.SDL_GPU_FILTER_NEAREST;
        var a = repeat ? SDL_GPUSamplerAddressMode.SDL_GPU_SAMPLERADDRESSMODE_REPEAT : SDL_GPUSamplerAddressMode.SDL_GPU_SAMPLERADDRESSMODE_CLAMP_TO_EDGE;
        var info = new SDL_GPUSamplerCreateInfo
        {
            min_filter = f, mag_filter = f, address_mode_u = a, address_mode_v = a, address_mode_w = a, max_lod = mips ? 16 : 0,
            mipmap_mode = linear ? SDL_GPUSamplerMipmapMode.SDL_GPU_SAMPLERMIPMAPMODE_LINEAR : SDL_GPUSamplerMipmapMode.SDL_GPU_SAMPLERMIPMAPMODE_NEAREST,
            enable_anisotropy = aniso > 1, max_anisotropy = aniso,
            enable_compare = compare, compare_op = SDL_GPUCompareOp.SDL_GPU_COMPAREOP_GREATER_OR_EQUAL,
        };
        var s = Check(SDL_CreateGPUSampler(Handle, &info), "sampler");
        var p = (nint)s;
        _release.Add(() => SDL_ReleaseGPUSampler(Handle, (SDL_GPUSampler*)p));
        return s;
    }

    // ----- buffers -----
    public SDL_GPUBuffer* Buffer(int bytes, SDL_GPUBufferUsageFlags usage)
    {
        var info = new SDL_GPUBufferCreateInfo { usage = usage, size = (uint)Math.Max(16, bytes) };
        return Check(SDL_CreateGPUBuffer(Handle, &info), "buffer");
    }

    public SDL_GPUBuffer* Buffer<T>(ReadOnlySpan<T> data, SDL_GPUBufferUsageFlags usage) where T : unmanaged
    {
        var b = Buffer(data.Length * sizeof(T), usage);
        Upload(b, data);
        return b;
    }

    public SDL_GPUTransferBuffer* Transfer(int bytes, bool upload)
    {
        var info = new SDL_GPUTransferBufferCreateInfo
        {
            size = (uint)Math.Max(16, bytes),
            usage = upload ? SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_UPLOAD : SDL_GPUTransferBufferUsage.SDL_GPU_TRANSFERBUFFERUSAGE_DOWNLOAD,
        };
        return Check(SDL_CreateGPUTransferBuffer(Handle, &info), "transfer buffer");
    }

    /// <summary>Fill a buffer once, outside a frame.</summary>
    public void Upload<T>(SDL_GPUBuffer* target, ReadOnlySpan<T> data) where T : unmanaged
    {
        int bytes = data.Length * sizeof(T);
        if (bytes == 0) return;
        var tb = Transfer(bytes, true);
        MemoryMarshal.AsBytes(data).CopyTo(new Span<byte>((void*)SDL_MapGPUTransferBuffer(Handle, tb, false), bytes));
        SDL_UnmapGPUTransferBuffer(Handle, tb);
        var cmd = Check(SDL_AcquireGPUCommandBuffer(Handle), "commands");
        var pass = SDL_BeginGPUCopyPass(cmd);
        var src = new SDL_GPUTransferBufferLocation { transfer_buffer = tb };
        var dst = new SDL_GPUBufferRegion { buffer = target, size = (uint)bytes };
        SDL_UploadToGPUBuffer(pass, &src, &dst, false);
        SDL_EndGPUCopyPass(pass);
        SDL_SubmitGPUCommandBuffer(cmd);
        SDL_ReleaseGPUTransferBuffer(Handle, tb);
    }

    /// <summary>Fill one layer of a texture and, with the last layer, build its mipmaps.</summary>
    public void Upload(SDL_GPUTexture* target, int layer, int w, int h, ReadOnlySpan<byte> pixels, bool mipmaps)
    {
        var tb = Transfer(pixels.Length, true);
        pixels.CopyTo(new Span<byte>((void*)SDL_MapGPUTransferBuffer(Handle, tb, false), pixels.Length));
        SDL_UnmapGPUTransferBuffer(Handle, tb);
        var cmd = Check(SDL_AcquireGPUCommandBuffer(Handle), "commands");
        var pass = SDL_BeginGPUCopyPass(cmd);
        var src = new SDL_GPUTextureTransferInfo { transfer_buffer = tb };
        var dst = new SDL_GPUTextureRegion { texture = target, layer = (uint)layer, w = (uint)w, h = (uint)h, d = 1 };
        SDL_UploadToGPUTexture(pass, &src, &dst, false);
        SDL_EndGPUCopyPass(pass);
        if (mipmaps) SDL_GenerateMipmapsForGPUTexture(cmd, target);
        SDL_SubmitGPUCommandBuffer(cmd);
        SDL_ReleaseGPUTransferBuffer(Handle, tb);
    }

    // ----- shaders -----
    private SDL_GPUShader* Shader(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("shaders/" + name + ".metal")
            ?? throw new InvalidOperationException($"shader {name} is not built: run tools/shaders.py");
        using var ms = new MemoryStream();
        stream.CopyTo(ms); ms.WriteByte(0);
        byte[] code = ms.ToArray();
        // The first line, written by tools/shaders.py, counts what the shader binds.
        string head = Encoding.ASCII.GetString(code, 0, Array.IndexOf(code, (byte)'\n'));
        uint Count(string key) { int i = head.IndexOf(key + "=", StringComparison.Ordinal) + key.Length + 1, j = i; while (j < head.Length && char.IsAsciiDigit(head[j])) j++; return uint.Parse(head.AsSpan(i, j - i), CultureInfo.InvariantCulture); }
        fixed (byte* p = code) fixed (byte* entry = "main0"u8)
        {
            var info = new SDL_GPUShaderCreateInfo
            {
                code = p, code_size = (nuint)code.Length - 1, entrypoint = entry, format = SDL_GPUShaderFormat.SDL_GPU_SHADERFORMAT_MSL,
                stage = name.EndsWith(".vert", StringComparison.Ordinal) ? SDL_GPUShaderStage.SDL_GPU_SHADERSTAGE_VERTEX : SDL_GPUShaderStage.SDL_GPU_SHADERSTAGE_FRAGMENT,
                num_samplers = Count("samplers"), num_storage_buffers = Count("buffers"), num_uniform_buffers = Count("uniforms"),
            };
            return Check(SDL_CreateGPUShader(Handle, &info), name);
        }
    }

    public enum Blend { None, Add, Over }

    /// <summary>What a pipeline draws and how. Depth is reversed: 1 at the near plane, 0 at the horizon.</summary>
    public sealed class Pipe
    {
        public required string Vert, Frag;
        public SDL_GPUTextureFormat[] Targets = [];
        public Blend Mix;
        public bool Depth, DepthWrite = true, CullBack;
        public float Bias, SlopeBias;
        /// <summary>Bytes per vertex and per instance; zero for shaders that make their own vertices.</summary>
        public int Stride, InstanceStride;
        public (SDL_GPUVertexElementFormat Format, int Offset)[] Attributes = [], InstanceAttributes = [];
    }

    public SDL_GPUGraphicsPipeline* Pipeline(Pipe d)
    {
        var vs = Shader(d.Vert); var fs = Shader(d.Frag);
        var targets = stackalloc SDL_GPUColorTargetDescription[Math.Max(1, d.Targets.Length)];
        for (int i = 0; i < d.Targets.Length; i++)
        {
            targets[i] = new SDL_GPUColorTargetDescription { format = d.Targets[i] };
            if (d.Mix == Blend.None) continue;
            targets[i].blend_state = new SDL_GPUColorTargetBlendState
            {
                enable_blend = true, color_blend_op = SDL_GPUBlendOp.SDL_GPU_BLENDOP_ADD, alpha_blend_op = SDL_GPUBlendOp.SDL_GPU_BLENDOP_ADD,
                src_color_blendfactor = d.Mix == Blend.Add ? SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE : SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_SRC_ALPHA,
                dst_color_blendfactor = d.Mix == Blend.Add ? SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE : SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE_MINUS_SRC_ALPHA,
                // The alpha channel is left as it was: the G-buffer keeps other values there.
                src_alpha_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ZERO, dst_alpha_blendfactor = SDL_GPUBlendFactor.SDL_GPU_BLENDFACTOR_ONE,
            };
        }
        var buffers = stackalloc SDL_GPUVertexBufferDescription[2];
        var attrs = stackalloc SDL_GPUVertexAttribute[16];
        int nb = 0, na = 0;
        void Stream(int stride, (SDL_GPUVertexElementFormat Format, int Offset)[] list, SDL_GPUVertexInputRate rate, SDL_GPUVertexBufferDescription* bs, SDL_GPUVertexAttribute* at)
        {
            if (stride == 0) return;
            bs[nb] = new SDL_GPUVertexBufferDescription { slot = (uint)nb, pitch = (uint)stride, input_rate = rate };
            foreach (var (f, o) in list) { at[na] = new SDL_GPUVertexAttribute { location = (uint)na, buffer_slot = (uint)nb, format = f, offset = (uint)o }; na++; }
            nb++;
        }
        Stream(d.Stride, d.Attributes, SDL_GPUVertexInputRate.SDL_GPU_VERTEXINPUTRATE_VERTEX, buffers, attrs);
        Stream(d.InstanceStride, d.InstanceAttributes, SDL_GPUVertexInputRate.SDL_GPU_VERTEXINPUTRATE_INSTANCE, buffers, attrs);
        var info = new SDL_GPUGraphicsPipelineCreateInfo
        {
            vertex_shader = vs, fragment_shader = fs, primitive_type = SDL_GPUPrimitiveType.SDL_GPU_PRIMITIVETYPE_TRIANGLELIST,
            vertex_input_state = new SDL_GPUVertexInputState { vertex_buffer_descriptions = buffers, num_vertex_buffers = (uint)nb, vertex_attributes = attrs, num_vertex_attributes = (uint)na },
            rasterizer_state = new SDL_GPURasterizerState
            {
                cull_mode = d.CullBack ? SDL_GPUCullMode.SDL_GPU_CULLMODE_BACK : SDL_GPUCullMode.SDL_GPU_CULLMODE_NONE, enable_depth_clip = true,
                enable_depth_bias = d.Bias != 0 || d.SlopeBias != 0, depth_bias_constant_factor = d.Bias, depth_bias_slope_factor = d.SlopeBias,
            },
            depth_stencil_state = new SDL_GPUDepthStencilState { enable_depth_test = d.Depth, enable_depth_write = d.Depth && d.DepthWrite, compare_op = SDL_GPUCompareOp.SDL_GPU_COMPAREOP_GREATER_OR_EQUAL },
            target_info = new SDL_GPUGraphicsPipelineTargetInfo
            {
                color_target_descriptions = targets, num_color_targets = (uint)d.Targets.Length,
                has_depth_stencil_target = d.Depth, depth_stencil_format = SDL_GPUTextureFormat.SDL_GPU_TEXTUREFORMAT_D32_FLOAT,
            },
        };
        var p = Check(SDL_CreateGPUGraphicsPipeline(Handle, &info), $"{d.Vert} + {d.Frag}");
        SDL_ReleaseGPUShader(Handle, vs); SDL_ReleaseGPUShader(Handle, fs);
        var ptr = (nint)p;
        _release.Add(() => SDL_ReleaseGPUGraphicsPipeline(Handle, (SDL_GPUGraphicsPipeline*)ptr));
        return p;
    }

    public void Dispose()
    {
        SDL_WaitForGPUIdle(Handle);
        foreach (var r in _release) r();
        SDL_DestroyGPUDevice(Handle);
    }
}
