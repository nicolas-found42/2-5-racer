using System.Globalization;
using System.Text.Json;
using Racer.Core;

namespace Racer.Game.Platform.Playtest;

/// <summary>Everything for one car in one folder. tools/playtest.py runs this once per car, loads the numbers and owns the clean-up.</summary>
public static class PlaytestRun
{
    /// <summary>Full playtest: telemetry.csv, car.json, and unless <paramref name="media"/> is false the picture sheets and the four-angle video.</summary>
    public static int Run(string outDir, string carId, SteerAssist assist, bool media, bool video)
    {
        if (!Catalog.ById.TryGetValue(carId, out var spec)) { Console.Error.WriteLine("Unknown car ID: " + carId); return 2; }
        Directory.CreateDirectory(outDir);
        string At(string name) => Path.Combine(outDir, name);
        using var drive = new Drive(carId, assist);
        var moments = new Dictionary<string, List<(int, string)>>();
        using (var log = new Telemetry(At("telemetry.csv")))
        {
            Lab.Run(carId, assist, log);
            foreach (var (name, seconds) in Drive.Scenarios) moments[name] = drive.Record(name, seconds, log, media && (name is "shakedown" or "street") ? At(name) : null);
        }
        var fm = ForzaPhysics.For(spec);
        var fit = CarFit.For(carId);
        File.WriteAllText(At("car.json"), JsonSerializer.Serialize(new
        {
            id = carId,
            name = spec.Name,
            assist = assist.ToString().ToLowerInvariant(),
            category = spec.Category,
            catalog_drive = spec.Drive,
            forza_media = fm.Media,
            forza_drive = fm.Drive.ToString().ToLowerInvariant(),
            mass_kg = fm.MassKg,
            wheelbase_m = fm.WheelbaseM,
            mesh_wheelbase_m = fit == null ? 0 : (fit.Wf - fit.Wr) * Catalog.WorldScale / ForzaPhysics.UnitsPerMeter,
            front_weight = fm.NormalizedWeightDistFront,
            cg_height_m = fm.CgHeightM,
            power_kw = fm.SimPeakKw,
            top_mps = fm.SimTopMps,
            steer_max_deg = fm.SteerMaxDeg,
            ref_0_60_s = fm.Sim0To60S,
            ref_0_100_s = fm.Sim0To100S,
            ref_quarter_s = fm.SimQuarterS,
            ref_brake60_m = fm.SimBrake60M,
            ref_brake100_m = fm.SimBrake100M,
            ref_lat60_g = fm.SimLat60G,
            ref_lat120_g = fm.SimLat120G,
            wheels = WheelAudit.Run(drive.Model, drive.Mesh),
        }));
        if (!media) return 0;

        drive.Walkaround(At("walkaround.jpg"));
        // Shakedown: low-speed steering both ways and six consecutive frames of rolling, so a wheel that does not turn or spin stands out.
        using (var chase = new Sheet(4, 480, 270))
        using (var angles = new Sheet(Drive.Angles.Length, 320, 180))
        {
            int[] ticks = [150, 151, 152, 180, 230, 270, 390];
            drive.Shoot("shakedown", ticks.Select(t => (t, "")), chase, angles, video ? At("shakedown.mp4") : null, 9);
            angles.Save(At("shakedown_angles.jpg"));
        }
        using (var chase = new Sheet(4, 480, 270))
        using (var angles = new Sheet(Drive.Angles.Length, 320, 180))
        {
            // A steady look at the whole drive, then the moments the telemetry singled out from every angle.
            var steady = Enumerable.Range(1, 16).Select(i => (i * 180, ""));
            drive.Shoot("street", steady, chase, null, video ? At("street.mp4") : null, 20);
            chase.Save(At("street_chase.jpg"));
            using var key = new Sheet(4, 480, 270);
            drive.Shoot("street", moments["street"], key, angles);
            key.Save(At("moments_chase.jpg"));
            angles.Save(At("moments_angles.jpg"));
        }
        foreach (string wav in Directory.GetFiles(outDir, "*.wav")) File.Delete(wav); // now inside the videos, and seen in the _sound pictures
        return 0;
    }

    /// <summary>Frame times in milliseconds as one line of JSON.</summary>
    public static int Pace(string carId)
    {
        if (!Catalog.ById.ContainsKey(carId)) { Console.Error.WriteLine("Unknown car ID: " + carId); return 2; }
        using var drive = new Drive(carId);
        var (typical, bad, worst) = drive.Pace();
        Console.WriteLine(JsonSerializer.Serialize(new { frame_ms = typical, frame_p95_ms = bad, frame_worst_ms = worst }));
        return 0;
    }

    /// <summary>Replay part of a drive as a filmstrip: the chase view, and every outside angle.</summary>
    public static int Strip(string outDir, string carId, string scenario, double from, double to, double fps, SteerAssist assist)
    {
        if (!Catalog.ById.ContainsKey(carId) || Drive.Scenarios.All(s => s.Name != scenario) || !(fps > 0) || !(from >= 0) || to < from) { Console.Error.WriteLine("Unknown car or scenario, or an impossible time range"); return 2; }
        int step = Math.Max(1, (int)Math.Round(60 / fps)), first = Math.Max(1, (int)Math.Round(from * 60)), count = Math.Min(48, (int)((to * 60 - first) / step) + 1);
        Directory.CreateDirectory(outDir);
        using var drive = new Drive(carId, assist);
        using var chase = new Sheet(4, 480, 270);
        using var angles = new Sheet(Drive.Angles.Length, 320, 180);
        drive.Shoot(scenario, Enumerable.Range(0, count).Select(i => (first + i * step, "")), chase, angles);
        string name = string.Create(CultureInfo.InvariantCulture, $"strip_{scenario}_{from:0.##}-{to:0.##}");
        chase.Save(Path.Combine(outDir, name + "_chase.jpg"));
        angles.Save(Path.Combine(outDir, name + "_angles.jpg"));
        return 0;
    }
}
