namespace Racer.Game.Render.Gpu;

/// <summary>The city's materials, in the order of the texture array. Each has a picture pair in data/world/materials.</summary>
public enum Layer : byte
{
    Asphalt, Sidewalk, Kerb, Lot, Grass, Water, Concrete, Brick, DarkBrick, Stucco, Plaster, Stone, Metal, Corrugated, Gravel, Bark, PalmBark, Tile,
}

public static class Layers
{
    public const int Count = (int)Layer.Tile + 1;
    /// <summary>Metres covered by one repeat of the picture.</summary>
    public static readonly float[] Metres = [3.0f, 3.0f, 2.5f, 2.0f, 2.5f, 9.0f, 2.7f, 1.0f, 2.0f, 2.0f, 1.5f, 2.0f, 2.5f, 2.7f, 2.2f, 1.5f, 1.86f, 2.0f];
}
