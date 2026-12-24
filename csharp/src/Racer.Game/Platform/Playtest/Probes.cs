using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Render.World3D;
using SkiaSharp;

namespace Racer.Game.Platform.Playtest;

/// <summary>
/// Measures how far each tyre, the nose and the tail sit above the road that is actually drawn. It rasterizes the world from
/// straight above the car and reads the depth buffer, so it sees the real polygons and not the height formula the car is placed with.
/// </summary>
public sealed class GroundProbe
{
    private const int Px = 128;
    private const double Lift = 42; // under the 48-unit lamp heads
    private readonly ChaseCam3D _cam = new() { Aspect = 1, FovYDeg = 82 };
    private readonly Raster3D _raster = new();
    private readonly WorldMesh3D _mesh = new();
    private readonly (double X, double Y, double Z)[] _points = new (double, double, double)[6];

    public GroundProbe(CarModel m, CarMeshData mesh)
    {
        _raster.Resize(Px, Px);
        var spec = m.Spec;
        var fit = CarFit.For(spec.Id);
        double pad = (m.Sx - spec.Sx) * 0.5;
        Array.Fill(_points, (double.NaN, double.NaN, double.NaN));
        if (fit == null) return;
        var (corner, hx, hy, _) = CarRaster3D.InspectWheelRig(m, mesh, fit);
        // The lowest drawn point near each hub is where that tyre touches down.
        for (int c = 1; c <= 4; c++)
        {
            double x = hx[c], y = hy[c];
            if (fit.WheelAt(c >= 3 ? 1 : 0) is { } w && x == 0) { x = w.X + pad; y = w.CenterY + pad + (c % 2 == 0 ? 1 : -1) * 0.5 * (w.Inner + w.Face); }
            if (x == 0) continue;
            double low = double.PositiveInfinity;
            for (int i = 0; i < mesh.Vertices.Length; i += 13)
                if (Math.Abs(mesh.Vertices[i] - x) < 5 && Math.Abs(mesh.Vertices[i + 1] - y) < 5) low = Math.Min(low, mesh.Vertices[i + 2]);
            if (double.IsFinite(low)) _points[c - 1] = (x, y, low);
        }
        _points[4] = (fit.X1 + pad, fit.Yc + pad, fit.NoseZ);
        _points[5] = (fit.X0 + pad, fit.Yc + pad, fit.TailZ);
    }

    /// <summary>RL, RR, FL, FR, nose, tail clearance in centimetres.</summary>
    public double[] Measure(SanDiegoMap sd, Car car, CarModel m)
    {
        double ground = sd.HeightAt(car.X, car.Y);
        _cam.EyeX = _cam.LookX = car.X; _cam.EyeY = _cam.LookY = car.Y;
        _cam.EyeZ = ground + Lift; _cam.LookZ = ground;
        _cam.BuildOrientation();
        _raster.BeginFrame();
        _mesh.SubmitSanDiego(_raster, _cam, sd, car);
        _raster.RasterizeWorld(_cam, 1);

        // The same placement WorldRenderer3D and CarRaster3D.DrawCar use for the player's car.
        double roadZ = sd.RoadSurfaceZ(car.X, car.Y) + car.Z, pitch = car.Pitch - car.SlopePitch, roll = car.Roll - car.SlopeRoll;
        double cp = Math.Cos(pitch), sp = Math.Sin(pitch), cr = Math.Cos(roll), sr = Math.Sin(roll), ca = Math.Cos(car.A), sa = Math.Sin(car.A);
        var gaps = new double[6];
        for (int i = 0; i < 6; i++)
        {
            double lx = (_points[i].X - m.Sx * 0.5) * m.WorldScale, ly = (_points[i].Y - m.Sy * 0.5) * m.WorldScale, lz = _points[i].Z * m.WorldScale;
            double px = lx * cp + lz * sp, pz1 = -lx * sp + lz * cp, py = ly * cr + pz1 * sr, pz = -ly * sr + pz1 * cr;
            double wx = car.X + px * ca - py * sa, wy = car.Y + px * sa + py * ca, wz = roadZ + pz;
            gaps[i] = double.IsFinite(wx) ? (wz - GroundAt(wx, wy, wz)) / ForzaPhysics.UnitsPerMeter * 100 : double.NaN;
        }
        return gaps;
    }

    private double GroundAt(double x, double y, double z)
    {
        // Step along the ray under the point: the pixel depends on the height being looked for, and two rounds settle it.
        double ground = z;
        for (int round = 0; round < 3; round++)
        {
            if (!_cam.Project(x, y, ground, Px, Px, out float sx, out float sy, out _)) return double.NaN;
            float fx = sx - 0.5f, fy = sy - 0.5f;
            int ix = (int)MathF.Floor(fx), iy = (int)MathF.Floor(fy);
            if (ix < 0 || iy < 0 || ix >= Px - 1 || iy >= Px - 1) return double.NaN;
            float tx = fx - ix, ty = fy - iy;
            var d = _raster.InvDepth;
            float inv = (d[iy * Px + ix] * (1 - tx) + d[iy * Px + ix + 1] * tx) * (1 - ty) + (d[(iy + 1) * Px + ix] * (1 - tx) + d[(iy + 1) * Px + ix + 1] * tx) * ty;
            if (inv <= 0) return double.NaN;
            ground = _cam.EyeZ - 1 / inv;
        }
        return ground;
    }
}

/// <summary>
/// Draws the car with its wheels turned and compares pixels, so "this wheel does not move" is a measurement of the picture
/// rather than of the rig that was supposed to move it.
/// </summary>
public static class WheelAudit
{
    private const int W = 720, H = 360;

    /// <summary>One corner: share of its rim that changes when spun and of its tyre when steered, and changed pixels outside the wheel as a share of it.</summary>
    public sealed record Corner(string Name, bool Exists, double Spin, double Steer, double Leak, int Vertices);

    public static Corner[] Run(CarModel m, CarMeshData mesh)
    {
        string[] names = ["RL", "RR", "FL", "FR"];
        var fit = CarFit.For(m.Spec.Id);
        var (corner, _, _, _) = CarRaster3D.InspectWheelRig(m, mesh, fit);
        var result = new Corner[4];
        for (int c = 1; c <= 4; c++)
        {
            bool front = c >= 3, right = c % 2 == 0;
            // A bike has one wheel per axle; it is drawn from the left.
            if (fit == null) { result[c - 1] = new(names[c - 1], false, 0, 0, 0, 0); continue; }
            if (fit.IsBike ? right : !fit.HasWheels) { result[c - 1] = new(names[c - 1], false, 0, 0, 0, 0); continue; }
            double pad = (m.Sx - m.Spec.Sx) * 0.5, x, z, r, rim, face;
            if (fit.WheelAt(front ? 1 : 0) is { } w) { (x, z, r, rim) = (w.X, w.Z, w.R, w.Rim); face = w.CenterY + (right ? w.Face : -w.Face); }
            else { x = front ? fit.Wf : fit.Wr; z = r = fit.R; rim = r * 0.8; face = fit.Yc; }
            double ws = m.WorldScale, wx = (x + pad - m.Sx * 0.5) * ws, wy = (face + pad - m.Sy * 0.5) * ws, wz = z * ws;
            var cam = new ChaseCam3D { Aspect = (double)W / H, FovYDeg = 9 };
            cam.LookX = wx; cam.LookY = wy; cam.LookZ = cam.EyeZ = wz;
            cam.EyeX = wx; cam.EyeY = wy + (right ? 60 : -60);
            cam.BuildOrientation();
            double pxPerUnit = H / (2 * 60 * cam.TanHalfY), pr = r * ws * pxPerUnit, prim = rim * ws * pxPerUnit;

            var still = Draw(m, mesh, cam, 0, 0);
            // Three angles, so a rim whose spokes happen to line up at one of them is not reported as stuck.
            var moved = new bool[W * H];
            foreach (double a in new[] { 0.21, 0.5, 0.93 }) Mark(still, Draw(m, mesh, cam, a, 0), moved);
            var turned = new bool[W * H];
            Mark(still, Draw(m, mesh, cam, 0, right ? 0.4 : -0.4), turned);
            int inRim = 0, spun = 0, inTyre = 0, steered = 0, leaked = 0;
            for (int py = 0, j = 0; py < H; py++)
                for (int px = 0; px < W; px++, j++)
                {
                    double d = Math.Sqrt((px + .5 - W * .5) * (px + .5 - W * .5) + (py + .5 - H * .5) * (py + .5 - H * .5));
                    if (d < prim * 0.95) { inRim++; if (moved[j]) spun++; }
                    if (d < pr * 0.95) { inTyre++; if (turned[j]) steered++; }
                    else if (d > pr * 1.12 && d < pr * 2.2 && moved[j]) leaked++;
                }
            result[c - 1] = new(names[c - 1], true, (double)spun / Math.Max(1, inRim), front ? (double)steered / Math.Max(1, inTyre) : 0,
                (double)leaked / Math.Max(1, inTyre), corner.Count(v => v == c));
        }
        return result;
    }

    private static uint[] Draw(CarModel m, CarMeshData mesh, ChaseCam3D cam, double spin, double steer)
    {
        var raster = new Raster3D();
        raster.Resize(W, H); raster.BeginFrame();
        Array.Fill(raster.Color, 0xFF707070u);
        Span<double> spins = [spin, spin, spin, spin];
        new CarRaster3D().DrawCar(raster, cam, m, mesh, 0, 0, 0, 0, 0, 0, 0, 0, false, 0, 0, dark: 0.2, streetSheen: 0.6, wheelSpin: spins, wheelSteer: steer);
        return raster.Color;
    }

    private static void Mark(uint[] a, uint[] b, bool[] into)
    {
        for (int i = 0; i < a.Length; i++)
        {
            int d = Math.Abs((int)(a[i] & 255) - (int)(b[i] & 255)) + Math.Abs((int)(a[i] >> 8 & 255) - (int)(b[i] >> 8 & 255)) + Math.Abs((int)(a[i] >> 16 & 255) - (int)(b[i] >> 16 & 255));
            if (d > 12) into[i] = true;
        }
    }
}

/// <summary>A grid of captioned pictures saved as one JPEG.</summary>
public sealed class Sheet(int cols, int cellW, int cellH) : IDisposable
{
    private readonly List<(SKImage Image, string Caption)> _cells = [];

    public void Add(SKBitmap frame, string caption, SKRect? crop = null)
    {
        using var cell = Pixels.Make(cellW, cellH);
        using (var cv = new SKCanvas(cell))
        using (var img = SKImage.FromBitmap(frame))
            cv.DrawImage(img, crop ?? new SKRect(0, 0, frame.Width, frame.Height), new SKRect(0, 0, cellW, cellH), Pixels.Linear);
        _cells.Add((SKImage.FromBitmap(cell), caption));
    }

    public void Save(string path)
    {
        if (_cells.Count == 0) return;
        const int bar = 20;
        int rows = (_cells.Count + cols - 1) / cols;
        using var bmp = Pixels.Make(cols * cellW, rows * (cellH + bar));
        using (var cv = new SKCanvas(bmp))
        using (var font = new SKFont(SKTypeface.Default, 13))
        using (var ink = new SKPaint { Color = SKColors.White, IsAntialias = true })
        {
            cv.Clear(new SKColor(16, 17, 22));
            for (int i = 0; i < _cells.Count; i++)
            {
                float x = i % cols * cellW, y = i / cols * (cellH + bar);
                cv.DrawText(_cells[i].Caption, x + 5, y + 14, font, ink);
                cv.DrawImage(_cells[i].Image, x, y + bar);
            }
        }
        using var pixels = bmp.PeekPixels();
        using var data = pixels!.Encode(SKEncodedImageFormat.Jpeg, 86);
        File.WriteAllBytes(path, data!.ToArray());
    }

    public void Dispose() { foreach (var c in _cells) c.Image.Dispose(); }
}
