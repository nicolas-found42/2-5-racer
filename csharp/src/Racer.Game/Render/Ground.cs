using Racer.Core;
using SkiaSharp;
using static Racer.Core.Mathx;

namespace Racer.Game.Render;

/// <summary>A tile of painted ground: roads, kerbs, parks, water, and the skid marks stamped on top (js/world.js).</summary>
public sealed class Chunk
{
    public required SKBitmap Bitmap;
    public required SKCanvas Canvas;
    public int X0, Y0, Cx, Cy;
    public long Used;
    private SKImage? _image;
    public SKImage Image => _image ??= SKImage.FromBitmap(Bitmap);
    public void Touch() { _image?.Dispose(); _image = null; }
    public void Dispose() { _image?.Dispose(); Canvas.Dispose(); Bitmap.Dispose(); }
}

public sealed class GroundCache
{
    public const int Cs = WorldBuilder.ChunkSize;
    private const int Half = 56;
    private readonly Dictionary<long, Chunk> _chunks = [];
    public int Count => _chunks.Count;
    public static long Key(int cx, int cy) => (cx + 4096L) * 8192 + (cy + 4096);

    public Chunk Get(int cx, int cy)
    {
        long k = Key(cx, cy);
        if (!_chunks.TryGetValue(k, out var ch)) _chunks[k] = ch = Paint(cx, cy);
        return ch;
    }

    /// <summary>Paint a mark on the ground (skid marks, ruts).</summary>
    public void Stamp(double x, double y, int size, SKColor color)
    {
        int cx = (int)Math.Floor(x / Cs), cy = (int)Math.Floor(y / Cs);
        if (!_chunks.TryGetValue(Key(cx, cy), out var ch)) return;
        using var p = new SKPaint { Color = color, IsAntialias = false };
        float px = (float)(JsRound(x - ch.X0 - size / 2.0)), py = (float)(JsRound(y - ch.Y0 - size / 2.0));
        ch.Canvas.DrawRect(px, py, size, size, p);
        ch.Touch();
    }

    public void Trim(int max)
    {
        if (_chunks.Count <= max) return;
        var arr = _chunks.OrderBy(kv => kv.Value.Used).ToList();
        for (int i = 0; i < arr.Count - max; i++) { arr[i].Value.Dispose(); _chunks.Remove(arr[i].Key); }
    }

    private static Chunk Paint(int cx, int cy)
    {
        int size = Cs + 2, x0 = cx * Cs - 1, y0 = cy * Cs - 1, S = Street.Size, B = Street.Block;
        var bmp = Pixels.Make(size, size);
        var cv = new SKCanvas(bmp);
        using var paint = new SKPaint { IsAntialias = false };
        cv.Translate(-x0, -y0);
        void Rect(string color, double x, double y, double w, double h)
        {
            paint.Color = Pixels.Css(color);
            cv.DrawRect((float)x, (float)y, (float)w, (float)h, paint);
        }
        Rect("#236687", x0, y0, size, size);
        Rect("#777c8b", -72, -72, S + 144, S + 144);
        for (int y = (int)Math.Floor((y0 - 72.0) / B) * B; y < y0 + size + 72; y += B)
            for (int x = (int)Math.Floor((x0 - 72.0) / B) * B; x < x0 + size + 72; x += B)
            {
                if (x < 0 || y < 0 || x > S || y > S) continue;
                if (x < S && y < S)
                {
                    Rect("#b9bab6", x + Half, y + Half, B - Half * 2, B - Half * 2);
                    Rect("#929397", x + 59, y + 59, B - 118, B - 118);
                    for (int i = 64; i < 324; i += 16)
                    {
                        Rect("#848590", x + i, y + 59, 1, B - 118);
                        Rect("#848590", x + 59, y + i, B - 118, 1);
                    }
                    Rect(WorldBuilder.IsPark(x, y) ? "#497960" : "#696879", x + 74, y + 74, B - 148, B - 148);
                }
                Rect("#464a59", x - Half, y - Half, Half * 2, Half * 2);
                for (int j = 0; j < 2; j++)
                {
                    if ((j != 0 ? y : x) == S) continue;
                    cv.Save();
                    cv.Translate(x, y);
                    if (j != 0) cv.Concat(new SKMatrix(0, -1, 0, 1, 0, 0, 0, 0, 1)); // an exact quarter turn
                    Rect("#464a59", Half, -Half, B - Half * 2, Half * 2);
                    foreach (int side in new[] { -1, 1 })
                    {
                        Rect("#343948", Half, side * 53 - 3, B - Half * 2, 6);
                        Rect("#ccc9bd", Half, side * 48, B - Half * 2, 1);
                        Rect("#ebac48", 80, side * 2, B - 160, 1);
                        for (int t = 88; t < B - 84; t += 32) Rect("#bfc1c6", t, side * 25, 14, 1);
                    }
                    foreach (int t in new[] { 59, B - 71 })
                        for (int k = -47; k < 48; k += 8) Rect("#a6a8b0", t, k, 12, 4);
                    cv.Restore();
                }
            }
        foreach (var p in Street.Shops)
        {
            Rect("#303849", p.X - 36, p.Y - 110, 72, 55);
            Rect(p.Color, p.X - 33, p.Y - 106, 66, 48);
            Rect("#344553", p.X - 30, p.Y - 103, 60, 45);
            foreach (int i in new[] { -1, 1 }) Rect(p.Color, p.X + 31 * i, p.Y - 62, 2, 15);
        }
        // Reflect light along the quay and mark the sea wall at the driving limit.
        for (int x = 0; x < S; x += 24)
        {
            Rect("#dfbf72", x, S + 65, 12, 4);
            Rect("#2e3c4f", x + 12, S + 65, 12, 4);
        }
        for (int y = y0; y < y0 + size; y += 2)
            for (int x = x0; x < x0 + size; x += 2)
            {
                double r = Hashf(x, y, 12);
                if (y > S + 72 && r < .025) Rect("#6abfc460", x, y, 10, 2);
                if (r < .22) Rect(r < .11 ? "#00000010" : "#ffffff0c", x, y, 2, 2);
            }
        cv.ResetMatrix();
        return new Chunk { Bitmap = bmp, Canvas = cv, X0 = x0, Y0 = y0, Cx = cx, Cy = cy };
    }
}
