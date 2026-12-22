using Racer.Core;

namespace Racer.Game.Tests;

/// <summary>Procedural exterior details: in-bounds, distinct geometry and visible on every representative car.</summary>
public class DetailTests
{
    private static IEnumerable<ModCategory> Details() => Mods.All.Where(c => c.Group == ModGroup.Extras && c.Kind == ModKind.Geometry);

    [Fact]
    public void DetailCatalogLivesInExtrasWithMultipleOptions()
    {
        var cats = Details().Where(c => c.Id is not ("fenders" or "roof" or "canards" or "exhaust")).ToList();
        Assert.True(cats.Count >= 8, $"detail categories {cats.Count}");
        Assert.Contains(cats, c => c.Id == "grille" && c.Options.Any(o => o.Name.Contains("Intercooler", StringComparison.OrdinalIgnoreCase)));
        Assert.Contains(cats, c => c.Id == "mirrors");
        Assert.Contains(cats, c => c.Id == "plate");
        Assert.Contains(cats, c => c.Id == "plateframe");
        Assert.Contains(cats, c => c.Id == "bonnetpins");
        Assert.True(Mods.Get("headlightcovers").Kind == ModKind.Shading);
        Assert.True(Mods.Get("tailcovers").Kind == ModKind.Shading);
        Assert.All(cats, c =>
        {
            Assert.Equal(ModGroup.Extras, c.Group);
            Assert.Equal(ModKind.Geometry, c.Kind);
            Assert.True(c.Options.Length >= 5, c.Id);
            Assert.Equal(0, c.Options[0].Tier);
            Assert.Equal("Stock", c.Options[0].Name);
        });
    }

}
