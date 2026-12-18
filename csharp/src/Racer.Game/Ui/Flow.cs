namespace Racer.Game.Ui;

/// <summary>A vertical stack of items with a fixed gap, like a flex column: heights are known up front, drawing happens at the final position.</summary>
public sealed class Flow(float gap = 10)
{
    private readonly List<(float H, Action<float> Draw)> _items = [];

    public Flow Add(float h, Action<float> draw) { _items.Add((h, draw)); return this; }

    public float Height => _items.Count == 0 ? 0 : _items.Sum(i => i.H) + gap * (_items.Count - 1);

    public void Draw(float top)
    {
        foreach (var (h, draw) in _items) { draw(top); top += h + gap; }
    }
}
