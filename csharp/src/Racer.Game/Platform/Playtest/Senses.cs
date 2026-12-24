using Racer.Audio;
using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Render.World3D;
using SkiaSharp;

namespace Racer.Game.Platform.Playtest;

/// <summary>Hears the game: takes the synth's real output one display frame at a time and measures what an ear would notice.</summary>
public sealed class Ear(Synth synth)
{
    private const int Window = 4096;
    private readonly int _rate = synth.SampleRate;
    private readonly float[] _buf = new float[synth.SampleRate / 60 * 2];
    private readonly float[] _ring = new float[Window];
    private readonly double[] _re = new double[Window], _im = new double[Window];
    private readonly List<float>? _tape = [];
    private readonly List<float[]> _bands = [];
    private float _last;

    /// <summary>Loudness (dBFS), brightness (spectral centroid, Hz), the strongest low note (Hz) and the largest jump between two samples (a click).</summary>
    public (double Db, double Bright, double Note, double Click) Listen()
    {
        synth.Render(_buf);
        int n = _buf.Length / 2;
        Array.Copy(_ring, n, _ring, 0, Window - n);
        double sum = 0, click = 0;
        for (int i = 0; i < n; i++)
        {
            float s = _buf[i * 2];
            _ring[Window - n + i] = s; _tape!.Add(s);
            sum += s * s; click = Math.Max(click, Math.Abs(s - _last)); _last = s;
        }
        for (int i = 0; i < Window; i++) { _re[i] = _ring[i] * (0.5 - 0.5 * Math.Cos(Math.Tau * i / Window)); _im[i] = 0; }
        Fft(_re, _im);
        double hz = (double)_rate / Window, weight = 0, total = 0, peak = 0, note = 0;
        var band = new float[256];
        for (int k = 1; k < Window / 2; k++)
        {
            double f = k * hz, m = Math.Sqrt(_re[k] * _re[k] + _im[k] * _im[k]);
            weight += f * m; total += m;
            if (f is > 30 and < 900 && m > peak) { peak = m; note = f; }
            int b = (int)(f / 6000 * band.Length);
            if (b < band.Length) band[b] = Math.Max(band[b], (float)m);
        }
        _bands.Add(band);
        return (10 * Math.Log10(sum / n + 1e-10), total > 1e-6 ? weight / total : 0, note, click);
    }

    public void SaveWav(string path) => WavWriter.Write(path, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_tape), 1, _rate);

    /// <summary>The drive as a picture of sound: time runs right, pitch runs up to 6 kHz.</summary>
    public void SaveSpectrogram(string path)
    {
        const int w = 1800, h = 256;
        using var bmp = new SKBitmap(w, h);
        for (int x = 0; x < w; x++)
        {
            var band = _bands[Math.Min(_bands.Count - 1, x * _bands.Count / w)];
            for (int y = 0; y < h; y++)
            {
                double v = Math.Clamp((20 * Math.Log10(band[h - 1 - y] + 1e-6) + 30) / 75, 0, 1);
                bmp.SetPixel(x, y, new SKColor((byte)(255 * Math.Min(1, v * 1.6)), (byte)(255 * v * v), (byte)(90 * (1 - v) * Math.Min(1, v * 6))));
            }
        }
        using var sheet = new Sheet(1, w, h);
        sheet.Add(bmp, $"sound of the drive, 0 to {_bands.Count / 60} s left to right, 0 to 6 kHz bottom to top");
        sheet.Save(path);
    }

    private static void Fft(double[] re, double[] im)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double wr = Math.Cos(Math.Tau / len), wi = -Math.Sin(Math.Tau / len);
            for (int i = 0; i < n; i += len)
            {
                double cr = 1, ci = 0;
                for (int k = 0; k < len / 2; k++)
                {
                    int a = i + k, b = a + len / 2;
                    double tr = re[b] * cr - im[b] * ci, ti = re[b] * ci + im[b] * cr;
                    re[b] = re[a] - tr; im[b] = im[a] - ti; re[a] += tr; im[a] += ti;
                    (cr, ci) = (cr * wr - ci * wi, cr * wi + ci * wr);
                }
            }
        }
    }
}

/// <summary>
/// Looks at the player's own view in a small copy of the frame: can they see their car, does it stand out from the night, is the road
/// they need next in the picture, and does the picture shimmer when the eye has barely moved.
/// </summary>
public sealed class Eye
{
    private const int W = 256, H = 144;
    private readonly Raster3D _r = new();
    private readonly WorldMesh3D _mesh = new();
    private readonly CarRaster3D _car = new();
    private readonly ChaseCam3D _cam = new() { Aspect = (double)W / H };
    private readonly uint[] _world = new uint[W * H];
    private readonly float[] _depth = new float[W * H];

    public Eye() => _r.Resize(W, H);

    public readonly record struct Look(double HiddenPct, double Contrast, double RoadAhead, double ShimmerPct, double SizePct);

    /// <param name="ahead">Where on the road the player must be looking to react in time.</param>
    public Look See(ChaseCam3D game, SanDiegoMap sd, Car car, CarModel m, CarMeshData mesh, Pt ahead)
    {
        // The nudge is a hundredth of a unit, far below a pixel: whatever changes is two surfaces fighting over the same depth.
        World(game, sd, car, 0.01);
        Array.Copy(_r.Color, _world, _world.Length);
        World(game, sd, car, 0);
        int shimmer = 0;
        for (int i = 0; i < _world.Length; i++) if (Math.Abs(Luma(_world[i]) - Luma(_r.Color[i])) > 18) shimmer++;
        Array.Copy(_r.Color, _world, _world.Length); Array.Copy(_r.InvDepth, _depth, _depth.Length);

        double z = sd.HeightAt(ahead.X, ahead.Y) + 1.5, road = 0;
        if (_cam.Project(ahead.X, ahead.Y, z, W, H, out float ax, out float ay, out float az) && ax >= 0 && ay >= 0 && ax < W && ay < H)
            road = _depth[(int)ay * W + (int)ax] <= 1 / az * 1.06 ? 1 : 0;

        void Draw() => _car.DrawCar(_r, _cam, m, mesh, car.X, car.Y, sd.RoadSurfaceZ(car.X, car.Y) + car.Z, car.A, car.Pitch - car.SlopePitch, car.Roll - car.SlopeRoll,
            -car.SlopePitch, -car.SlopeRoll, false, 0, 0, dark: 0.20, streetSheen: 0.62, wheelSpin: car.WheelSpin, wheelSteer: car.WheelSteer);
        Draw();
        int seen = 0, x0 = W, x1 = 0, y0 = H, y1 = 0; double lum = 0;
        for (int i = 0; i < _depth.Length; i++)
            if (_r.InvDepth[i] != _depth[i])
            {
                seen++; lum += Luma(_r.Color[i]);
                int x = i % W, y = i / W; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
            }
        // The same car with nothing in front of it, to know how much of it should be visible.
        Array.Clear(_r.InvDepth);
        Draw();
        int whole = _r.InvDepth.Count(d => d > 0);
        double around = 0; int nAround = 0;
        for (int y = Math.Max(0, y0 - 8); y <= Math.Min(H - 1, y1 + 8); y++)
            for (int x = Math.Max(0, x0 - 8); x <= Math.Min(W - 1, x1 + 8); x++)
                if (x < x0 || x > x1 || y < y0 || y > y1) { around += Luma(_world[y * W + x]); nAround++; }
        double a = seen == 0 ? 0 : lum / seen, b = nAround == 0 ? 0 : around / nAround;
        return new(whole == 0 ? 100 : 100.0 * Math.Max(0, whole - seen) / whole, Math.Abs(a - b) / Math.Max(12, Math.Max(a, b)), road, 100.0 * shimmer / _world.Length, 100.0 * whole / _world.Length);
    }

    private void World(ChaseCam3D game, SanDiegoMap sd, Car car, double nudge)
    {
        _cam.EyeX = game.EyeX; _cam.EyeY = game.EyeY; _cam.EyeZ = game.EyeZ + nudge;
        _cam.LookX = game.LookX; _cam.LookY = game.LookY; _cam.LookZ = game.LookZ + nudge;
        _cam.FovYDeg = game.FovYDeg; _cam.Yaw = game.Yaw;
        _cam.BuildOrientation();
        _r.BeginFrame();
        _mesh.SubmitSanDiego(_r, _cam, sd, car);
        _r.RasterizeWorld(_cam, 1);
    }

    private static double Luma(uint c) => 0.299 * (c >> 16 & 255) + 0.587 * (c >> 8 & 255) + 0.114 * (c & 255);
}
