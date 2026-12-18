using static Racer.Core.Mathx;

namespace Racer.Core;

/// <summary>Lays out the city blocks, parks, docks and street furniture of Port Sol (js/world.js, js/scenery_placement.js).</summary>
public static class WorldBuilder
{
    public const int ChunkSize = 128;
    public static bool IsPark(double x, double y) => y < Street.Size - Street.Block && ((x / Street.Block + y / Street.Block * 3) % 7) == 2;

    private sealed class Placement(WorldData w)
    {
        public readonly Mulberry32 Rnd = new((uint)w.Seed);
        private readonly List<double> _ox = [], _oy = [], _rot = [], _r = [], _hx = [], _hy = [];
        private readonly List<int> _om = [], _fl = [];

        private int ModelIndex(string name)
        {
            if (!w.ModelIdx.TryGetValue(name, out int i))
            {
                i = w.Models.Count;
                w.Models.Add(SceneryLibrary.Get(name));
                w.ModelIdx[name] = i;
            }
            return i;
        }

        public void Add(string name, double x, double y, double rot)
        {
            var m = SceneryLibrary.Get(name);
            int fl = 0;
            double r = 0, hx = 0, hy = 0;
            if (m.ColKind == 2) { fl |= WorldData.ObBox; hx = m.ColA; hy = m.ColB; r = Math.Sqrt(hx * hx + hy * hy); }
            else if (m.ColKind == 1 && m.ColA > 0) { fl |= WorldData.ObCircle; r = m.ColA; }
            if (m.Knock) fl |= WorldData.ObKnock;
            _ox.Add(x); _oy.Add(y); _rot.Add(rot); _om.Add(ModelIndex(name)); _fl.Add(fl); _r.Add(r); _hx.Add(hx); _hy.Add(hy);
        }

        public void Complete()
        {
            int n = _ox.Count;
            w.On = n;
            w.Ox = _ox.Select(v => (float)v).ToArray(); w.Oy = _oy.Select(v => (float)v).ToArray();
            w.Orot = _rot.Select(v => (float)v).ToArray(); w.Om = _om.Select(v => (short)v).ToArray();
            w.Ofl = _fl.Select(v => (byte)v).ToArray(); w.Or = _r.Select(v => (float)v).ToArray();
            w.Ohx = _hx.Select(v => (float)v).ToArray(); w.Ohy = _hy.Select(v => (float)v).ToArray();
            const int gc = 96; w.Gc = gc;
            double x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
            for (int i = 0; i < n; i++) { x0 = Math.Min(x0, w.Ox[i]); x1 = Math.Max(x1, w.Ox[i]); y0 = Math.Min(y0, w.Oy[i]); y1 = Math.Max(y1, w.Oy[i]); }
            w.Gx0 = x0 - 1; w.Gy0 = y0 - 1;
            w.Ggw = (int)Math.Ceiling((x1 - x0 + 2) / gc) + 1; w.Ggh = (int)Math.Ceiling((y1 - y0 + 2) / gc) + 1;
            var cnt = new int[w.Ggw * w.Ggh + 1];
            int Cell(int i) => (int)Math.Floor((w.Oy[i] - w.Gy0) / gc) * w.Ggw + (int)Math.Floor((w.Ox[i] - w.Gx0) / gc);
            for (int i = 0; i < n; i++) cnt[Cell(i) + 1]++;
            for (int i = 0; i < w.Ggw * w.Ggh; i++) cnt[i + 1] += cnt[i];
            w.GStart = cnt; w.GItems = new int[n];
            var fill = new int[w.Ggw * w.Ggh];
            for (int i = 0; i < n; i++) { int c = Cell(i); w.GItems[cnt[c] + fill[c]++] = i; }
        }
    }

    public static WorldData Build()
    {
        var w = new WorldData();
        var p = new Placement(w);
        int block = Street.Block, size = Street.Size;
        for (int y = 0; y < size; y += block)
            for (int x = 0; x < size; x += block)
            {
                Place? shop = Street.Shops.FirstOrDefault(s => s.X == x + block / 2.0 && s.Y == y + block);
                bool downtown = y < block * 2, docks = y == size - block, park = IsPark(x, y);
                for (int j = 0; j < 4; j++)
                    for (int i = 0; i < 4; i++)
                    {
                        int u = x + 99 + i * 62, v = y + 99 + j * 62;
                        if (shop != null && j >= 2 && (i == 1 || i == 2)) continue;
                        double r = Hashf(u, v, 29);
                        if (shop != null && j == 3) p.Add("shop_jp", u, v, 0);
                        else if (park || (docks && j > 1))
                        {
                            p.Add(docks ? "keitruck" : "palm2", u, v, 0);
                            if (park) p.Add("palm0", u + 16, v + 12, 1);
                        }
                        else
                        {
                            int type = docks ? 5 : downtown ? 3 + (int)Math.Floor(2 * r) : (int)Math.Floor(3 * r);
                            if (!downtown && !docks && r < .17)
                            {
                                p.Add("villa_pink", u, v, 0);
                                p.Add("palm1", u + 18, v + 13, 1);
                            }
                            else p.Add("block" + type, u, v, 0);
                        }
                    }
                for (int j = 0; j < 2; j++)
                    foreach (int side in new[] { 65, block - 65 })
                        foreach (int t in new[] { 82, 130, 192, 254, 302 })
                        {
                            if (shop != null && j == 0 && side > 192 && t == 192) continue;
                            string model = t == 130 || t == 254 ? "lamp" : "palm" + (int)Math.Floor(p.Rnd.Next() * 3);
                            p.Add(model, x + (j != 0 ? side : t), y + (j != 0 ? t : side), j * Math.PI / 2);
                        }
                if (shop != null)
                {
                    p.Add("block5", shop.X, shop.Y - 150, 0);
                    foreach (int side in new[] { -1, 1 }) p.Add("lamp", shop.X + side * 31, shop.Y - 115, Math.PI / 2);
                    foreach (int side in new[] { -1, 1 })
                    {
                        p.Add(side == 1 ? "vending" : "service", shop.X + side * 46, shop.Y - 96, 0);
                        p.Add("cone", shop.X + side * 35, shop.Y - 60, 0);
                    }
                }
            }
        p.Complete();
        return w;
    }
}
