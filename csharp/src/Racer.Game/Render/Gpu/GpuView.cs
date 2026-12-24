using System.Numerics;
using System.Runtime.InteropServices;
using Racer.Core;
using Racer.Game.Render.World3D;
using SDL;
using SkiaSharp;
using static SDL.SDL3;
using Format = SDL.SDL_GPUTextureFormat;

namespace Racer.Game.Render.Gpu;

/// <summary>
/// One view of San Diego, drawn on the graphics card. Each frame: surfaces (what is where, and what it is made of), occlusion, reflections, light,
/// temporal antialiasing, bloom and film. The picture is read back into a bitmap, so menus, captures and tests work as before.
/// </summary>
public sealed unsafe class GpuView : IDisposable
{
    /// <summary>The most cars, lights that move, and boxes that cast shadows the shaders take in one frame.</summary>
    public const int MaxCars = 8, MaxLights = 24, MaxBoxes = 16;

    private readonly GpuCity _city;
    private readonly GpuDevice _gpu;
    private readonly CityMesh _mesh;

    // Textures the size of the picture, remade when that changes.
    private int _w, _h, _peekW, _peekH;
    private readonly nint[] _g = new nint[5], _history = new nint[2], _bloom = new nint[6], _bloomUp = new nint[6];
    private nint _depth, _aoTex, _mirrorTex, _hdr, _final, _peekTex;
    private SDL_GPUTransferBuffer* _readFrame, _readPeek;

    private int _frame;
    private bool _fresh = true;
    private readonly Vector4[] _uniform = new Vector4[12];
    private readonly CarRows[] _before = new CarRows[MaxCars];
    private readonly CarPose[] _cars = new CarPose[MaxCars];
    private int _carCount;

    /// <summary>How wet the streets are (0 dry, 1 after rain), how hazy the air is, how much sunset is left, and the exposure.</summary>
    public float Wet = 0.74f, Haze = 0.0011f, Dusk = 0.75f, Exposure = 0.42f;

    public GpuView(GpuCity city) { _city = city; _gpu = city.Gpu; _mesh = city.Mesh; }

    /// <summary>Forget the last frame: call when the camera jumps.</summary>
    public void Cut() => _fresh = true;

    private void Resize(int w, int h)
    {
        if (w == _w && h == _h) return;
        Free();
        (_w, _h, _peekW, _peekH) = (w, h, Math.Max(1, w / 3), Math.Max(1, h / 3));
        const SDL_GPUTextureUsageFlags use = SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_COLOR_TARGET | SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER;
        nint T(Format f, int tw, int th) => (nint)_gpu.Texture(tw, th, f, use);
        for (int i = 0; i < _g.Length; i++) _g[i] = T(GpuCity.Surfaces[i], w, h);
        _depth = (nint)_gpu.Texture(w, h, GpuCity.Deep, SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_DEPTH_STENCIL_TARGET | SDL_GPUTextureUsageFlags.SDL_GPU_TEXTUREUSAGE_SAMPLER);
        _aoTex = T(Format.SDL_GPU_TEXTUREFORMAT_R8_UNORM, w, h); _mirrorTex = T(GpuCity.Hdr, w, h); _hdr = T(GpuCity.Hdr, w, h);
        _history[0] = T(GpuCity.Hdr, w, h); _history[1] = T(GpuCity.Hdr, w, h);
        for (int i = 0; i < _bloom.Length; i++) { _bloom[i] = T(GpuCity.Hdr, Math.Max(1, w >> i + 1), Math.Max(1, h >> i + 1)); }
        _final = T(Format.SDL_GPU_TEXTUREFORMAT_B8G8R8A8_UNORM, w, h); _peekTex = T(Format.SDL_GPU_TEXTUREFORMAT_R32_FLOAT, _peekW, _peekH);
        _readFrame = _gpu.Transfer(w * h * 4, false); _readPeek = _gpu.Transfer(_peekW * _peekH * 4, false);
        _fresh = true;
    }

    private void Free()
    {
        if (_w == 0) return;
        SDL_WaitForGPUIdle(_gpu.Handle);
        foreach (nint t in (nint[])[.. _g, .. _history, .. _bloom, _depth, _aoTex, _mirrorTex, _hdr, _final, _peekTex]) SDL_ReleaseGPUTexture(_gpu.Handle, (SDL_GPUTexture*)t);
        SDL_ReleaseGPUTransferBuffer(_gpu.Handle, _readFrame); SDL_ReleaseGPUTransferBuffer(_gpu.Handle, _readPeek);
        _w = 0;
    }

    private static float Halton(int i, int b) { float f = 1, r = 0; for (; i > 0; i /= b) { f /= b; r += f * (i % b); } return r; }

    private void Camera(ChaseCam3D cam, double time)
    {
        var u = _uniform;
        u[5] = u[0]; u[6] = u[1]; u[7] = u[2]; u[8] = u[3];
        const float k = 1 / 7.5f;
        u[0] = new((float)cam.EyeX * k, (float)cam.EyeY * k, (float)cam.EyeZ * k, (float)(time % 3600));
        u[1] = new((float)cam.RightX, (float)cam.RightY, (float)cam.RightZ, (float)cam.TanHalfX);
        u[2] = new((float)cam.UpX, (float)cam.UpY, (float)cam.UpZ, (float)cam.TanHalfY);
        u[3] = new((float)cam.FwdX, (float)cam.FwdY, (float)cam.FwdZ, Exposure);
        int i = _frame % 16 + 1;
        u[4] = new((Halton(i, 2) * 2 - 1) / _w, (Halton(i, 3) * 2 - 1) / _h, 0, 0);
        if (_fresh) { u[5] = u[0]; u[6] = u[1]; u[7] = u[2]; u[8] = u[3]; }
        u[9] = new(_w, _h, 1f / _w, 1f / _h);
        u[10] = new(CityLights.Cell, _city.Lamps.Columns, _city.Lamps.Rows, _frame);
        u[11] = new(Wet, Haze, Dusk, _fresh ? 1 : 0);
    }

    /// <summary>Whether a box can be seen: outside no side of the view.</summary>
    private bool Visible(Vector3 min, Vector3 max)
    {
        var u = _uniform; var eye = new Vector3(u[0].X, u[0].Y, u[0].Z);
        Vector3 c = (min + max) * 0.5f - eye, h = (max - min) * 0.5f;
        Vector3 r = new(u[1].X, u[1].Y, u[1].Z), up = new(u[2].X, u[2].Y, u[2].Z), f = new(u[3].X, u[3].Y, u[3].Z);
        bool In(Vector3 n) => Vector3.Dot(n, c) + Vector3.Dot(Vector3.Abs(n), h) > 0;
        float tx = u[1].W * 1.02f, ty = u[2].W * 1.02f;
        return In(f) && In(f * tx + r) && In(f * tx - r) && In(f * ty + up) && In(f * ty - up);
    }

    /// <summary>Clears the list of cars for a new frame.</summary>
    public void BeginCars() => _carCount = 0;

    /// <summary>Room for one more car, or a spare one when the list is full. Cars must come in the same order every frame.</summary>
    public ref CarPose NextCar() => ref _cars[Math.Min(_carCount++, MaxCars - 1)];

    internal GpuCity City => _city;

    public void Render(ChaseCam3D cam, SKBitmap into, Raster3D peek, double time)
    {
        Resize(into.Width, into.Height);
        Camera(cam, time);
        var cmd = GpuDevice.Check(SDL_AcquireGPUCommandBuffer(_gpu.Handle), "commands");
        fixed (Vector4* p = _uniform) { SDL_PushGPUVertexUniformData(cmd, 0, (nint)p, 192); SDL_PushGPUFragmentUniformData(cmd, 0, (nint)p, 192); }

        // 1. Surfaces
        var targets = stackalloc SDL_GPUColorTargetInfo[5];
        for (int i = 0; i < 5; i++) targets[i] = new() { texture = (SDL_GPUTexture*)_g[i], load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR, store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE, cycle = true };
        var depth = new SDL_GPUDepthStencilTargetInfo { texture = (SDL_GPUTexture*)_depth, clear_depth = 0, stencil_load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE, stencil_store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_DONT_CARE, load_op = SDL_GPULoadOp.SDL_GPU_LOADOP_CLEAR, store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE, cycle = true };
        var pass = SDL_BeginGPURenderPass(cmd, targets, 5, &depth);
        SDL_BindGPUGraphicsPipeline(pass, _city.City);
        fixed (Vector4* p = _city.LayerScales) SDL_PushGPUFragmentUniformData(cmd, 1, (nint)p, 128);
        var vb = new SDL_GPUBufferBinding { buffer = _city.Vertices }; var ib = new SDL_GPUBufferBinding { buffer = _city.Indices };
        SDL_BindGPUVertexBuffers(pass, 0, &vb, 1); SDL_BindGPUIndexBuffer(pass, &ib, SDL_GPUIndexElementSize.SDL_GPU_INDEXELEMENTSIZE_32BIT);
        Bind(pass, _city.Tile, _city.Colors, _city.Bumps);
        foreach (ref readonly var c in _mesh.Chunks.AsSpan()) if (Visible(c.Min, c.Max)) SDL_DrawGPUIndexedPrimitives(pass, (uint)c.Count, 1, (uint)c.First, 0, 0);
        DrawCars(cmd, pass);
        SDL_EndGPURenderPass(pass);

        // 2. Occlusion, reflections, light
        nint last = _history[_frame & 1], next = _history[_frame + 1 & 1];
        Full(cmd, _city.Ao, _aoTex, P(_depth), P(_g[1]));
        Full(cmd, _city.Mirror, _mirrorTex, P(_depth), P(_g[1]), P(_g[2]), L(last));
        pass = Begin(cmd, _city.Light, _hdr);
        Bind(pass, _city.Point, (SDL_GPUTexture*)_g[0], (SDL_GPUTexture*)_g[1], (SDL_GPUTexture*)_g[2], (SDL_GPUTexture*)_depth, (SDL_GPUTexture*)_aoTex, (SDL_GPUTexture*)_mirrorTex, (SDL_GPUTexture*)_g[3]);
        var buffers = stackalloc SDL_GPUBuffer*[2] { _city.Lights, _city.Grid };
        SDL_BindGPUFragmentStorageBuffers(pass, 0, buffers, 2);
        PushMoving(cmd);
        SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);
        SDL_EndGPURenderPass(pass);

        // 3. Antialiasing, bloom, film
        Full(cmd, _city.Resolve, next, L(_hdr), L(last), P(_g[4]), P(_depth));
        for (int i = 0; i < _bloom.Length; i++)
        {
            var px = new Vector4(1f / Math.Max(1, _w >> i), 1f / Math.Max(1, _h >> i), i == 0 ? 1 : 0, 0);
            SDL_PushGPUFragmentUniformData(cmd, 0, (nint)(&px), 16);
            Full(cmd, _city.Down, _bloom[i], L(i == 0 ? next : _bloom[i - 1]));
        }
        for (int i = _bloom.Length - 1; i > 0; i--)
        {
            var px = new Vector4(1f / Math.Max(1, _w >> i + 1), 1f / Math.Max(1, _h >> i + 1), 0.85f, 0);
            SDL_PushGPUFragmentUniformData(cmd, 0, (nint)(&px), 16);
            Full(cmd, _city.Up, _bloom[i - 1], false, L(_bloom[i]));
        }
        fixed (Vector4* p = _uniform) SDL_PushGPUFragmentUniformData(cmd, 0, (nint)p, 192);
        Full(cmd, _city.Finish, _final, L(next), L(_bloom[0]));
        Full(cmd, _city.Peek, _peekTex, P(_depth));
        Read(cmd, into, peek);
        _frame++; _fresh = false;
    }

    private void DrawCars(SDL_GPUCommandBuffer* cmd, SDL_GPURenderPass* pass)
    {
        int n = Math.Min(_carCount, MaxCars);
        if (n == 0) return;
        SDL_BindGPUGraphicsPipeline(pass, _city.Car);
        var rows = stackalloc CarRows[2];
        for (int i = 0; i < n; i++)
        {
            ref readonly var c = ref _cars[i];
            var vb = new SDL_GPUBufferBinding { buffer = (SDL_GPUBuffer*)c.Skin.Vertices };
            SDL_BindGPUVertexBuffers(pass, 0, &vb, 1);
            Bind(pass, _city.Clamp, (SDL_GPUTexture*)c.Skin.Color, (SDL_GPUTexture*)c.Skin.Material);
            rows[0] = c.Rows; rows[1] = _fresh ? c.Rows : _before[i];
            SDL_PushGPUVertexUniformData(cmd, 1, (nint)rows, (uint)sizeof(CarRows) * 2);
            var look = new Vector4(c.Finish, 1, c.Brake, 0);
            SDL_PushGPUFragmentUniformData(cmd, 1, (nint)(&look), 16);
            SDL_DrawGPUPrimitives(pass, (uint)c.Skin.Count, 1, 0, 0);
            _before[i] = c.Rows;
        }
    }

    /// <summary>Headlamps, underglow, and the boxes that keep street light off the road beneath the cars.</summary>
    private void PushMoving(SDL_GPUCommandBuffer* cmd)
    {
        const int boxAt = 1 + MaxLights * 3, size = boxAt + MaxBoxes * 4;
        var m = stackalloc Vector4[size];
        int lights = 0, boxes = 0, n = Math.Min(_carCount, MaxCars);
        void Light(Vector3 at, float reach, Vector3 color, float radius, Vector3 dir, float cone, Vector4* to)
        {
            if (lights >= MaxLights) return;
            var l = to + 1 + lights++ * 3;
            l[0] = new(at, reach); l[1] = new(color, radius); l[2] = new(dir, cone);
        }
        void Box(Vector3 centre, in CarPose c, Vector3 half, Vector4* to)
        {
            if (boxes >= MaxBoxes) return;
            var b = to + boxAt + boxes++ * 4;
            b[0] = new(centre, 220); b[1] = new(c.Fwd, half.X); b[2] = new(c.Right, half.Y); b[3] = new(c.Up, half.Z);
        }
        for (int i = 0; i < n; i++)
        {
            ref readonly var c = ref _cars[i];
            float tall = c.Half.Z * 2;
            Box(c.Base + c.Up * (tall * 0.40f), c, new(c.Half.X * 0.94f, c.Half.Y * 0.92f, tall * 0.25f), m);
            Box(c.Base + c.Up * (tall * 0.78f) - c.Fwd * (c.Half.X * 0.10f), c, new(c.Half.X * 0.46f, c.Half.Y * 0.74f, tall * 0.18f), m);
            var aim = Vector3.Normalize(c.Fwd - c.Up * 0.045f); var lamp = new Vector3(1.0f, 0.93f, 0.82f);
            Vector3 nose = c.Base + c.Fwd * (c.Half.X + 0.05f) + c.Up * (tall * 0.42f);
            if (i == 0)
                foreach (int side in (ReadOnlySpan<int>)[-1, 1]) Light(nose + c.Right * (side * c.Half.Y * 0.68f), 75, lamp * 5200, 0.08f, Vector3.Normalize(aim + c.Right * (side * 0.03f)), 0.86f, m);
            else Light(nose, 60, lamp * 8000, 0.3f, aim, 0.86f, m);
            if (c.Neon < 0) continue;
            var glow = new Vector3((c.Neon >> 16) / 255f, (c.Neon >> 8 & 255) / 255f, (c.Neon & 255) / 255f); glow *= glow * 26;
            foreach (float f in (ReadOnlySpan<float>)[-0.5f, 0.5f])
                foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                    Light(c.Base + c.Fwd * (f * c.Half.X) + c.Right * (side * c.Half.Y * 0.8f) + c.Up * 0.16f, 4.5f, glow, 0.25f, -c.Up, -1, m);
        }
        m[0] = new(lights, boxes, 0, 0);
        SDL_PushGPUFragmentUniformData(cmd, 1, (nint)m, size * 16);
    }

    // ----- passes -----
    private Input P(nint texture) => new(texture, (nint)_city.Point);
    private Input L(nint texture) => new(texture, (nint)_city.Clamp);

    private static SDL_GPURenderPass* Begin(SDL_GPUCommandBuffer* cmd, SDL_GPUGraphicsPipeline* pipe, nint to, bool clear = true)
    {
        var t = new SDL_GPUColorTargetInfo { texture = (SDL_GPUTexture*)to, load_op = clear ? SDL_GPULoadOp.SDL_GPU_LOADOP_DONT_CARE : SDL_GPULoadOp.SDL_GPU_LOADOP_LOAD, store_op = SDL_GPUStoreOp.SDL_GPU_STOREOP_STORE };
        var pass = SDL_BeginGPURenderPass(cmd, &t, 1, null);
        SDL_BindGPUGraphicsPipeline(pass, pipe);
        return pass;
    }

    private static void Full(SDL_GPUCommandBuffer* cmd, SDL_GPUGraphicsPipeline* pipe, nint to, params ReadOnlySpan<Input> inputs) => Full(cmd, pipe, to, true, inputs);

    private static void Full(SDL_GPUCommandBuffer* cmd, SDL_GPUGraphicsPipeline* pipe, nint to, bool clear, params ReadOnlySpan<Input> inputs)
    {
        var pass = Begin(cmd, pipe, to, clear);
        var b = stackalloc SDL_GPUTextureSamplerBinding[inputs.Length];
        for (int i = 0; i < inputs.Length; i++) b[i] = new() { texture = (SDL_GPUTexture*)inputs[i].Texture, sampler = (SDL_GPUSampler*)inputs[i].Sampler };
        SDL_BindGPUFragmentSamplers(pass, 0, b, (uint)inputs.Length);
        SDL_DrawGPUPrimitives(pass, 3, 1, 0, 0);
        SDL_EndGPURenderPass(pass);
    }

    private static void Bind(SDL_GPURenderPass* pass, SDL_GPUSampler* s, params SDL_GPUTexture*[] textures)
    {
        var b = stackalloc SDL_GPUTextureSamplerBinding[textures.Length];
        for (int i = 0; i < textures.Length; i++) b[i] = new() { texture = textures[i], sampler = s };
        SDL_BindGPUFragmentSamplers(pass, 0, b, (uint)textures.Length);
    }

    private void Read(SDL_GPUCommandBuffer* cmd, SKBitmap into, Raster3D peek)
    {
        var copy = SDL_BeginGPUCopyPass(cmd);
        Download(copy, _final, _readFrame, _w, _h); Download(copy, _peekTex, _readPeek, _peekW, _peekH);
        SDL_EndGPUCopyPass(copy);
        var fence = GpuDevice.Check(SDL_SubmitGPUCommandBufferAndAcquireFence(cmd), "submit");
        SDL_WaitForGPUFences(_gpu.Handle, true, &fence, 1);
        SDL_ReleaseGPUFence(_gpu.Handle, fence);
        new ReadOnlySpan<byte>((void*)SDL_MapGPUTransferBuffer(_gpu.Handle, _readFrame, false), _w * _h * 4).CopyTo(into.GetPixelSpan());
        SDL_UnmapGPUTransferBuffer(_gpu.Handle, _readFrame);
        peek.Resize(_peekW, _peekH);
        new ReadOnlySpan<float>((void*)SDL_MapGPUTransferBuffer(_gpu.Handle, _readPeek, false), _peekW * _peekH).CopyTo(peek.InvDepth);
        SDL_UnmapGPUTransferBuffer(_gpu.Handle, _readPeek);
    }

    private static void Download(SDL_GPUCopyPass* pass, nint texture, SDL_GPUTransferBuffer* to, int w, int h)
    {
        var src = new SDL_GPUTextureRegion { texture = (SDL_GPUTexture*)texture, w = (uint)w, h = (uint)h, d = 1 };
        var dst = new SDL_GPUTextureTransferInfo { transfer_buffer = to };
        SDL_DownloadFromGPUTexture(pass, &src, &dst);
    }

    public void Dispose() => Free();
}

/// <summary>A texture a pass reads and how it is sampled.</summary>
public readonly record struct Input(nint Texture, nint Sampler);
