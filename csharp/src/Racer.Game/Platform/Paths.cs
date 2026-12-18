namespace Racer.Game.Platform;

/// <summary>Where the car meshes live: next to the executable when packaged, else in the repository's data folder.</summary>
public static class Paths
{
    public static string DataDir()
    {
        string? env = Environment.GetEnvironmentVariable("RACER_DATA");
        if (!string.IsNullOrEmpty(env)) return env;
        string b = AppContext.BaseDirectory;
        var candidates = new List<string> { Path.GetFullPath(Path.Combine(b, "..", "Resources", "data")), Path.Combine(b, "data") };
        // running from csharp/src/Racer.Game/bin/<config>/<tfm>/ inside the repository
        for (var d = new DirectoryInfo(b); d != null; d = d.Parent) candidates.Add(Path.Combine(d.FullName, "data"));
        foreach (var c in candidates) if (Directory.Exists(Path.Combine(c, "cars"))) return c;
        throw new DirectoryNotFoundException("Cannot find the car data folder. Set RACER_DATA to the folder that contains cars/.");
    }
}
