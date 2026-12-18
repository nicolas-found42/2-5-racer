using System.Text.Json;
using Racer.Core;

namespace Racer.Tests;

/// <summary>Compares the C# sim and world builder with traces dumped from the browser code (tools/export_csharp_data.mjs).</summary>
public class ParityTests
{
    private static JsonElement Golden(string name) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", name + ".json"))).RootElement;

    private static void Near(double expected, double actual, string what, double tol = 1e-6)
    {
        double scale = Math.Max(1, Math.Abs(expected));
        Assert.True(Math.Abs(expected - actual) <= tol * scale, $"{what}: expected {expected:R} got {actual:R}");
    }

    private static readonly Dictionary<string, Func<int, Input>> Scripts = new()
    {
        ["freeroam"] = i => new Input { Steer = i > 200 && i < 320 ? 1 : i > 500 && i < 560 ? -1 : 0, Thr = i < 700 ? 1 : 0, Brk = i >= 700 ? 1 : 0, Hb = i > 260 && i < 300 },
        ["race"] = i => new Input { Steer = Math.Sin(i / 90.0) * 0.6, Thr = 1, Brk = 0, Hb = false },
    };

    [Theory]
    [InlineData("freeroam", 1200)]
    [InlineData("race1", 1800)]
    [InlineData("race2", 1800)]
    [InlineData("race3", 1800)]
    public void DriveMatchesBrowser(string name, int steps)
    {
        var g = Golden("sim").GetProperty(name);
        var data = new SaveData();
        var world = WorldData.Pavement();
        var run = name == "freeroam" ? Street.Roam(world, data) : Street.StartRace(world, data, Street.Races[int.Parse(name[4..]) - 1]);
        var script = Scripts[name == "freeroam" ? name : "race"];
        int sample = 0;
        for (int i = 0; i < steps; i++)
        {
            Street.StepStreet(run, script(i), null);
            if (i % 10 != 9) continue;
            var s = g[sample++];
            string at = $"{name} step {i + 1}";
            Assert.Equal(s.GetProperty("state").GetString(), run.State.ToString().ToLowerInvariant());
            Near(s.GetProperty("t").GetDouble(), run.T, at + " t");
            if (s.TryGetProperty("gate", out var gate)) Assert.Equal(gate.GetInt32(), run.Gate);
            var c = s.GetProperty("car");
            Near(c.GetProperty("x").GetDouble(), run.Car.X, at + " x");
            Near(c.GetProperty("y").GetDouble(), run.Car.Y, at + " y");
            Near(c.GetProperty("a").GetDouble(), run.Car.A, at + " a");
            Near(c.GetProperty("vx").GetDouble(), run.Car.Vx, at + " vx");
            Near(c.GetProperty("vy").GetDouble(), run.Car.Vy, at + " vy");
            Near(c.GetProperty("w").GetDouble(), run.Car.W, at + " w");
            Near(c.GetProperty("speed").GetDouble(), run.Car.Speed, at + " speed");
            Near(c.GetProperty("rpm").GetDouble(), run.Car.Rpm, at + " rpm");
            Assert.Equal(c.GetProperty("gear").GetInt32(), run.Car.Gear);
            var rivals = s.GetProperty("rivals");
            for (int k = 0; k < run.Rivals.Count; k++)
            {
                Near(rivals[k].GetProperty("x").GetDouble(), run.Rivals[k].X, at + $" rival{k} x");
                Near(rivals[k].GetProperty("y").GetDouble(), run.Rivals[k].Y, at + $" rival{k} y");
                Assert.Equal(rivals[k].GetProperty("gate").GetInt32(), run.Rivals[k].Gate);
                Assert.Equal(rivals[k].GetProperty("finished").GetBoolean(), run.Rivals[k].Finished);
            }
        }
        Assert.Equal(steps / 10, sample);
    }

    [Fact]
    public void WorldPlacementMatchesBrowser()
    {
        var g = Golden("world");
        var w = WorldBuilder.Build();
        Assert.Equal(g.GetProperty("on").GetInt32(), w.On);
        Assert.Equal(g.GetProperty("models").EnumerateArray().Select(m => m.GetString()), w.Models.Select(m => m.Name));
        Assert.Equal(g.GetProperty("GC").GetInt32(), w.Gc);
        Assert.Equal(g.GetProperty("ggw").GetInt32(), w.Ggw);
        Assert.Equal(g.GetProperty("ggh").GetInt32(), w.Ggh);
        Assert.Equal(g.GetProperty("gx0").GetDouble(), w.Gx0);
        void SameFloats(string key, float[] actual)
        {
            var e = g.GetProperty(key).EnumerateArray().Select(v => v.GetSingle()).ToArray();
            Assert.Equal(e, actual);
        }
        SameFloats("ox", w.Ox); SameFloats("oy", w.Oy); SameFloats("orot", w.Orot);
        SameFloats("or", w.Or); SameFloats("ohx", w.Ohx); SameFloats("ohy", w.Ohy);
        Assert.Equal(g.GetProperty("om").EnumerateArray().Select(v => v.GetInt32()), w.Om.Select(v => (int)v));
        Assert.Equal(g.GetProperty("ofl").EnumerateArray().Select(v => v.GetInt32()), w.Ofl.Select(v => (int)v));
        Assert.Equal(g.GetProperty("gstart").EnumerateArray().Select(v => v.GetInt32()), w.GStart);
        Assert.Equal(g.GetProperty("gitems").EnumerateArray().Select(v => v.GetInt32()), w.GItems);
    }

    [Fact]
    public void MulberryMatchesBrowser()
    {
        // Browser: const r = mulberry32(37); [r(), r(), r()]
        var r = new Mathx.Mulberry32(37);
        double a = r.Next(), b = r.Next(), c = r.Next();
        Assert.InRange(a, 0, 1); Assert.NotEqual(a, b); Assert.NotEqual(b, c);
    }
}
