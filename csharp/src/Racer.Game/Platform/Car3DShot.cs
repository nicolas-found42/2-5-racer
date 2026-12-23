using System.Runtime.InteropServices;
using Racer.Core;
using Racer.Game.Render;
using Racer.Game.Render.World3D;
using SkiaSharp;

namespace Racer.Game.Platform;

/// <summary>Headless, silent 3D perspective car/wheel renderer using the live CarRaster3D pipeline.</summary>
public static class Car3DShot
{
    public static int Run(string outPath, string carId, string? lookSpec, double steer, double spin, double angle, double distScale, int width, int height)
    {
        if (!Catalog.ById.TryGetValue(carId, out var spec))
        {
            Console.Error.WriteLine("Unknown car ID: " + carId);
            return 2;
        }
        var look = CarLook.Stock;
        foreach (var kv in (lookSpec ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = kv.Split('=');
            if (parts.Length == 2 && Mods.ById.TryGetValue(parts[0], out var cat))
                look = look.With(cat, Math.Clamp(int.Parse(parts[1]), 0, cat.Options.Length - 1));
        }

        var rawMesh = CarMeshData.Load(Paths.DataDir(), carId, spec.Version);
        var (mesh, model) = CarKit.Resolve(rawMesh, CarModel.Get(carId, 0), look);
        var raster = new Raster3D();
        raster.Resize(width, height);
        raster.BeginFrame();
        Array.Fill(raster.Color, 0xFF22242Bu);

        double ws = model.WorldScale;
        double halfLen = spec.Sx * ws * 0.5;
        double carH = spec.Sz * ws;
        double dist = Math.Max(22.0, halfLen * 2.55) * Math.Clamp(distScale, 0.35, 3.0);

        var cam = new ChaseCam3D { Aspect = (double)width / Math.Max(1, height), FovYDeg = 40.0 };
        cam.LookX = halfLen * 0.12;
        cam.LookY = 0;
        cam.LookZ = carH * 0.42;
        cam.EyeX = cam.LookX + Math.Cos(angle) * dist;
        cam.EyeY = cam.LookY + Math.Sin(angle) * dist;
        cam.EyeZ = carH * 0.68 + dist * 0.16;

        double fx = cam.LookX - cam.EyeX, fy = cam.LookY - cam.EyeY, fz = cam.LookZ - cam.EyeZ;
        double fl = Math.Sqrt(fx * fx + fy * fy + fz * fz);
        cam.FwdX = fx / fl; cam.FwdY = fy / fl; cam.FwdZ = fz / fl;
        double rx = cam.FwdY, ry = -cam.FwdX, rl = Math.Sqrt(rx * rx + ry * ry);
        cam.RightX = rx / rl; cam.RightY = ry / rl; cam.RightZ = 0;
        cam.UpX = cam.RightY * cam.FwdZ - cam.RightZ * cam.FwdY;
        cam.UpY = cam.RightZ * cam.FwdX - cam.RightX * cam.FwdZ;
        cam.UpZ = cam.RightX * cam.FwdY - cam.RightY * cam.FwdX;
        cam.TanHalfY = Math.Tan(cam.FovYDeg * Math.PI / 360.0);
        cam.TanHalfX = cam.TanHalfY * cam.Aspect;

        int neon = model.Shade is { } sh && sh.Neon >= 0 ? sh.Neon : -1;
        Span<double> spinArr = [spin, spin, spin, spin];
        new CarRaster3D().DrawCar(raster, cam, model, mesh, 0, 0, 0, 0, 0, 0, 0, 0,
            neon >= 0, neon >= 0 ? neon : 0, 0, dark: 0.20, streetSheen: 0.60,
            wheelSpin: spinArr, wheelSteer: steer);

        using var bmp = Pixels.Make(width, height);
        raster.Color.AsSpan(0, width * height).CopyTo(MemoryMarshal.Cast<byte, uint>(bmp.GetPixelSpan()));
        using var img = SKImage.FromBitmap(bmp);
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        if (Path.GetDirectoryName(Path.GetFullPath(outPath)) is { } dir) Directory.CreateDirectory(dir);
        File.WriteAllBytes(outPath, data.ToArray());
        Console.WriteLine("wrote " + outPath);
        return 0;
    }
}
