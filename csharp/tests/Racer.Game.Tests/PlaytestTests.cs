using System.Globalization;
using Racer.Game.Platform.Playtest;
using Xunit;

namespace Racer.Game.Tests;

public class PlaytestTests
{
    /// <summary>Everything but the hiss in the sound and the puffs of smoke, which are random on purpose.</summary>
    private static List<Dictionary<string, string>> Record(Drive drive, string path)
    {
        using (var log = new Telemetry(path)) drive.Record("shakedown", 5, log);
        var lines = File.ReadAllLines(path);
        var names = lines[0].Split(',');
        return [.. lines.Skip(1).Select(l => names.Zip(l.Split(',')).Where(x => x.First != "smoke" && !x.First.StartsWith("snd_", StringComparison.Ordinal)).ToDictionary(x => x.First, x => x.Second))];
    }

    /// <summary>Pictures come from replaying a recorded drive, so a replay that differed would show the wrong moments.</summary>
    [Fact]
    public void DrivesRepeatExactlyAndMeasureTheGround()
    {
        string dir = Directory.CreateTempSubdirectory("racer-playtest-test-").FullName;
        try
        {
            using var drive = new Drive("ford_gt");
            var first = Record(drive, Path.Combine(dir, "a.csv"));
            var second = Record(drive, Path.Combine(dir, "b.csv"));
            Assert.Equal(5 * 60, first.Count);
            for (int row = 0; row < first.Count; row++)
                foreach (var (name, value) in first[row]) Assert.True(value == second[row][name], $"row {row}, {name}: {value} then {second[row][name]}");
            // Not the rear left: the drive starts at a junction with a hole in the road under that wheel.
            foreach (string wheel in new[] { "rr", "fl", "fr" })
                Assert.InRange(double.Parse(first[10][$"gap_{wheel}_cm"], CultureInfo.InvariantCulture), -6, 6);
        }
        finally { Directory.Delete(dir, true); }
    }
}
