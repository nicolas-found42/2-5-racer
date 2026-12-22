using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Racer.Core;

namespace Racer.Game.Render;

/// <summary>A point or direction in car space (voxel units, x toward the nose, z up).</summary>
public readonly record struct V3(double X, double Y, double Z)
{
    public static V3 operator +(V3 a, V3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static V3 operator -(V3 a, V3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static V3 operator *(V3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);
    public static V3 operator *(double s, V3 a) => a * s;
    public static double Dot(V3 a, V3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static V3 Cross(V3 a, V3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    public static V3 Lerp(V3 a, V3 b, double t) => a + (b - a) * t;
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    public V3 Normalized { get { double l = Length; return l < 1e-9 ? new V3(0, 0, 1) : new V3(X / l, Y / l, Z / l); } }
    public static readonly V3 Up = new(0, 0, 1), Down = new(0, 0, -1), Forward = new(1, 0, 0), Back = new(-1, 0, 0), Right = new(0, 1, 0), Left = new(0, -1, 0);
}

public static partial class CarKit
{
    internal const int Carbon = 0x272c35, Dark = 0x1b1f26, Deeper = 0x0d1015, Steel = 0x4c5562, Chrome = 0x959fab, Lamp = 0xf2e9c8, Red = 0xbe2424, White = 0xd6d9de;
    internal static int Shade(int rgb, double k) => ((int)Math.Clamp(((rgb >> 16) & 255) * k, 0, 255) << 16) | ((int)Math.Clamp(((rgb >> 8) & 255) * k, 0, 255) << 8) | (int)Math.Clamp((rgb & 255) * k, 0, 255);

    /// <summary>Collects boxes, lofted sections, plates and tubes as flat or smoothly shaded triangles in the car mesh layout.</summary>
    public sealed class Builder : IDisposable
    {
        // A set of wheels fills almost a megabyte. A disposed builder hands its lists to the thread's next one.
        [ThreadStatic] private static Stack<(List<float>, List<int>)>? _spare;
        public readonly List<float> Vertices;
        public readonly List<int> Indices;
        public readonly List<(double X0, double X1, double Y0, double Y1, double Z0, double Z1)> Boxes = [];
        public int Rgb;
        public int Skin;
        public int Gloss = 36;
        public CarMeshData? Source;
        // Defer the painted skirt until both flares can join the same loft.
        internal List<V3[]>?[]? SidePanels;
        public readonly List<V3> Outlets = [];
        public int Flags;
        public double MaxZ, MinX = double.MaxValue, MaxX = double.MinValue, MinY = double.MaxValue, MaxY = double.MinValue;

        public Builder() => (Vertices, Indices) = _spare is { Count: > 0 } spare ? spare.Pop() : ([], []);

        /// <summary>Gives the lists back. Copy anything still needed first, and dispose only once.</summary>
        public void Dispose()
        {
            Vertices.Clear(); Indices.Clear();
            (_spare ??= new()).Push((Vertices, Indices));
        }

        /// <summary>Temporarily switch colour/gloss/material mode (mode 127 is the projector's reflective gloss/glass path).</summary>
        public void With(int rgb, Action draw, int gloss = -1, int flags = -1)
        {
            int r = Rgb, g = Gloss, f = Flags;
            Rgb = rgb; if (gloss >= 0) Gloss = gloss; if (flags >= 0) Flags = flags;
            try { draw(); }
            finally { Rgb = r; Gloss = g; Flags = f; }
        }

        public void With(int rgb, int gloss, Action draw) => With(rgb, draw, gloss);

        public void Box(double x0, double x1, double y0, double y1, double z0, double z1) => Ramp(x0, x1, y0, y1, z0, z1, z1);

        /// <summary>A solid block whose flat floor is z0 and whose top rises from topAtX0 at x0 to topAtX1 at x1.</summary>
        public void Ramp(double x0, double x1, double y0, double y1, double z0, double topAtX0, double topAtX1)
        {
            if (x1 <= x0 || y1 <= y0) return;
            V3 a = new(x0, y0, z0), b = new(x1, y0, z0), c = new(x1, y1, z0), d = new(x0, y1, z0);
            V3 e = new(x0, y0, topAtX0), f = new(x1, y0, topAtX1), g = new(x1, y1, topAtX1), h = new(x0, y1, topAtX0);
            Quad(a, b, c, d, V3.Down);
            Quad(e, f, g, h, V3.Up);
            Quad(a, d, h, e, V3.Back);
            Quad(b, c, g, f, V3.Forward);
            Quad(a, b, f, e, V3.Left);
            Quad(d, c, g, h, V3.Right);
            AddBox(x0, x1, y0, y1, z0, Math.Max(Math.Max(z0, topAtX0), topAtX1));
        }

        public void AddBox(double x0, double x1, double y0, double y1, double z0, double z1)
        {
            if (x1 <= x0 || y1 <= y0 || z1 <= z0) return;
            Boxes.Add((x0, x1, y0, y1, z0, z1));
            MaxZ = Math.Max(MaxZ, z1);
        }

        /// <summary>One flat-shaded quad, normal flipped to agree with the outward direction hint.</summary>
        public void Quad(V3 a, V3 b, V3 c, V3 d, V3 hint)
        {
            var n = V3.Cross(b - a, c - a);
            if (n.Length < 1e-8) n = V3.Cross(c - a, d - a);
            if (n.Length < 1e-8) return;
            n = n.Normalized;
            if (V3.Dot(n, hint) < 0) n = n * -1;
            EmitTri(a, b, c, n);
            EmitTri(a, c, d, n);
        }

        public void Quad(V3 a, V3 b, V3 c, V3 d, V3 hint, int rgb, int gloss = 36)
        {
            With(rgb, () => Quad(a, b, c, d, hint), gloss);
        }

        public void Tri(V3 a, V3 b, V3 c, V3 hint)
        {
            var n = V3.Cross(b - a, c - a);
            if (n.Length < 1e-8) return;
            n = n.Normalized;
            if (V3.Dot(n, hint) < 0) n = n * -1;
            EmitTri(a, b, c, n);
        }

        private void EmitTri(V3 a, V3 b, V3 c, V3 normal)
        {
            int first = Vertices.Count / 13;
            Put(a, normal); Put(b, normal); Put(c, normal);
            Indices.AddRange([first, first + 1, first + 2]);
        }

        // Adjacent sectors share their two vertices. Start a new strip at
        // each sharp shoulder so the lighting follows the machined profile.
        internal void StripPair(V3 inner, V3 outer, V3 normal, int rgb, int gloss, bool start)
        {
            int saved = Rgb, finish = Gloss, i = Vertices.Count / 13;
            Rgb = rgb;
            Gloss = gloss;
            Put(inner, normal);
            Put(outer, normal);
            if (!start) Indices.AddRange([i - 2, i, i + 1, i - 2, i + 1, i - 1]);
            Rgb = saved;
            Gloss = finish;
        }

        private void Put(V3 p, V3 normal)
        {
            if (!double.IsFinite(p.X) || !double.IsFinite(p.Y) || !double.IsFinite(p.Z)) return;
            // Written straight into the list: one set of rims takes some 15,000 of these.
            int at = Vertices.Count;
            CollectionsMarshal.SetCount(Vertices, at + 13);
            var v = CollectionsMarshal.AsSpan(Vertices).Slice(at, 13);
            v[12] = (float)normal.Z; v[11] = (float)normal.Y; v[10] = (float)normal.X;
            v[9] = Flags | 256; v[8] = Gloss;
            v[7] = Rgb & 255; v[6] = Rgb >> 8 & 255; v[5] = Rgb >> 16 & 255;
            v[4] = 0; v[3] = 0;
            v[2] = (float)p.Z; v[1] = (float)p.Y; v[0] = (float)p.X;
            if (p.X < MinX) MinX = p.X;
            if (p.X > MaxX) MaxX = p.X;
            if (p.Y < MinY) MinY = p.Y;
            if (p.Y > MaxY) MaxY = p.Y;
            if (p.Z > MaxZ) MaxZ = p.Z;
        }

        /// <summary>Flat convex polygon fan, normal oriented along the hint direction.</summary>
        public void Poly(V3[] pts, V3 hint)
        {
            if (pts.Length < 3) return;
            var n = V3.Cross(pts[1] - pts[0], pts[2] - pts[0]);
            if (n.Length < 1e-8) n = V3.Cross(pts[2] - pts[0], pts[^1] - pts[0]);
            if (n.Length < 1e-8) return;
            n = n.Normalized;
            if (V3.Dot(n, hint) < 0) n = n * -1;
            Fan(pts, n);
        }

        /// <summary>A flat plate: top polygon, extruded opposite the down vector, with side walls and a shadow box.</summary>
        public void Slab(V3[] top, V3 down, V3 topHint, bool shadow = true)
        {
            if (top.Length < 3 || down.Length < 1e-6) return;
            var bot = new V3[top.Length];
            for (int i = 0; i < top.Length; i++) bot[i] = top[i] - down;
            Poly(top, topHint);
            Poly(bot, topHint * -1);
            var centre = Average(top);
            for (int i = 0; i < top.Length; i++)
            {
                int k = (i + 1) % top.Length;
                var a = top[i]; var b = top[k]; var c = bot[k]; var d = bot[i];
                var n = V3.Cross(b - a, c - a);
                if (n.Length < 1e-8) continue;
                n = n.Normalized * -1;
                var mid = (a + b + c + d) * 0.25;
                if (V3.Dot(n, mid - centre + topHint * 0.001) < 0) n = n * -1;
                EmitTri(a, b, c, n); EmitTri(a, c, d, n);
            }
            if (shadow)
            {
                double x0 = double.MaxValue, x1 = double.MinValue, y0 = double.MaxValue, y1 = double.MinValue, z0 = double.MaxValue, z1 = double.MinValue;
                foreach (var p in top.Concat(bot))
                {
                    x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X); y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Y);
                    z0 = Math.Min(z0, p.Z); z1 = Math.Max(z1, p.Z);
                }
                AddBox(x0, x1, y0, y1, Math.Max(0.2, z0), z1);
            }
        }

        /// <summary>Flat-shaded grid patch: each row runs along a cross-section, successive rows along the car.</summary>
        public void Sheet(IReadOnlyList<V3[]> rows, V3 hint)
        {
            for (int i = 0; i + 1 < rows.Count; i++)
            {
                int n = Math.Min(rows[i].Length, rows[i + 1].Length);
                for (int j = 0; j + 1 < n; j++)
                    Quad(rows[i][j], rows[i + 1][j], rows[i + 1][j + 1], rows[i][j + 1], hint);
            }
        }

        /// <summary>Loft closed section rings (same point count, no repeated first point). Faces turn outward from each segment centre.</summary>
        public void Loft(IReadOnlyList<V3[]> rings, bool caps = true, bool shadow = true, bool smooth = false, int crownPoints = 0)
        {
            if (rings.Count < 2) return;
            var centres = new V3[rings.Count];
            for (int i = 0; i < rings.Count; i++) centres[i] = Average(rings[i]);
            // Blend lighting along a swept panel without rounding its
            // cross-section, its end caps or a deliberate sharp bend.
            V3 Along(int i, int j, int k, V3 face)
            {
                if (i == 0 || i == rings.Count - 1 ||
                    rings[i - 1].Length != rings[i].Length || rings[i + 1].Length != rings[i].Length) return face;
                // A stamped hood is also tangent across its crown. Stop at
                // the return edge so the underside cannot darken the skin.
                var across = j > 0 && j + 1 < crownPoints && k < crownPoints
                    ? rings[i][j + 1] - rings[i][j - 1]
                    : rings[i][k] - rings[i][j];
                var tangent = rings[i + 1][j] - rings[i - 1][j];
                var normal = V3.Cross(across, tangent);
                if (normal.Length < 1e-8) return face;
                normal = normal.Normalized;
                double dot = V3.Dot(normal, face);
                return Math.Abs(dot) < .8 ? face : dot < 0 ? normal * -1 : normal;
            }
            for (int i = 0; i + 1 < rings.Count; i++)
            {
                var r0 = rings[i]; var r1 = rings[i + 1];
                int n = Math.Min(r0.Length, r1.Length);
                if (n < 3) continue;
                var mid = (centres[i] + centres[i + 1]) * 0.5;
                for (int j = 0; j < n; j++)
                {
                    int k = (j + 1) % n;
                    var a = r0[j]; var b = r0[k]; var c = r1[k]; var d = r1[j];
                    var normal = V3.Cross(b - a, c - a);
                    if (normal.Length < 1e-8) normal = V3.Cross(c - a, d - a);
                    if (normal.Length < 1e-8) continue;
                    normal = normal.Normalized;
                    var faceCentre = (a + b + c + d) * 0.25;
                    if (V3.Dot(normal, faceCentre - mid) < 0) normal = normal * -1;
                    if (smooth)
                    {
                        // Each copy of a ring vertex uses the same normal on
                        // both triangles of the strip, including the diagonal.
                        var na = Along(i, j, k, normal);
                        var nb = Along(i, k, j, normal);
                        var nc = Along(i + 1, k, j, normal);
                        var nd = Along(i + 1, j, k, normal);
                        int first = Vertices.Count / 13;
                        Put(a, na); Put(b, nb); Put(c, nc); Put(d, nd);
                        Indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
                        continue;
                    }
                    Tri(a, b, c, normal);
                    Tri(a, c, d, normal);
                }
            }
            if (caps)
            {
                Fan(rings[0], (centres[0] - centres[1]).Normalized);
                Fan(rings[^1], (centres[^1] - centres[^2]).Normalized);
            }
            if (shadow) AddLoftBox(rings);
        }

        internal void AddLoftBox(IReadOnlyList<V3[]> rings)
        {
            double x0 = double.MaxValue, x1 = double.MinValue, y0 = double.MaxValue, y1 = double.MinValue, z0 = double.MaxValue, z1 = double.MinValue;
            foreach (var ring in rings)
                foreach (var p in ring)
                {
                    x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X); y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Y);
                    z0 = Math.Min(z0, p.Z); z1 = Math.Max(z1, p.Z);
                }
            AddBox(x0, x1, y0, y1, Math.Max(0.2, z0), z1);
        }

        private void Fan(V3[] ring, V3 normal)
        {
            if (ring.Length < 3) return;
            var c = Average(ring);
            for (int j = 0; j < ring.Length; j++)
                EmitTri(c, ring[j], ring[(j + 1) % ring.Length], normal);
        }

        private static V3 Average(V3[] pts)
        {
            double x = 0, y = 0, z = 0;
            foreach (var p in pts) { x += p.X; y += p.Y; z += p.Z; }
            return pts.Length == 0 ? default : new V3(x / pts.Length, y / pts.Length, z / pts.Length);
        }

        /// <summary>Closed polygon extruded by offset (thin plate, endplate, fin, panel).</summary>
        public void Prism(V3[] section, V3 offset, bool shadow = true)
        {
            if (section.Length < 3 || offset.Length < 1e-6) return;
            var moved = new V3[section.Length];
            for (int i = 0; i < section.Length; i++) moved[i] = section[i] + offset;
            Loft([section, moved], true, shadow);
        }

        /// <summary>Round or square tube following a polyline.</summary>
        public void Tube(IReadOnlyList<V3> path, double radius, int sides = 6, bool shadow = true)
        {
            if (path.Count < 2 || radius <= 0) return;
            var rings = new List<V3[]>();
            V3 prevSide = default;
            for (int i = 0; i < path.Count; i++)
            {
                V3 tangent;
                if (i == 0) tangent = path[1] - path[0];
                else if (i == path.Count - 1) tangent = path[^1] - path[^2];
                else tangent = path[i + 1] - path[i - 1];
                tangent = tangent.Normalized;
                V3 side = i > 0 ? prevSide - tangent * V3.Dot(prevSide, tangent) : V3.Cross(tangent, Math.Abs(tangent.Z) > 0.9 ? V3.Forward : V3.Up);
                if (side.Length < 1e-6) side = V3.Cross(tangent, V3.Right);
                side = side.Normalized;
                if (i > 0 && V3.Dot(side, prevSide) < 0) side = side * -1;
                prevSide = side;
                V3 up = V3.Cross(tangent, side).Normalized;
                var ring = new V3[sides];
                for (int j = 0; j < sides; j++)
                {
                    double a = Math.PI * 2 * j / sides + (sides == 4 ? Math.PI / 4 : 0);
                    ring[j] = path[i] + side * (Math.Cos(a) * radius) + up * (Math.Sin(a) * radius);
                }
                rings.Add(ring);
            }
            Loft(rings, true, false);
            if (shadow)
                for (int i = 0; i + 1 < path.Count; i++)
                {
                    var a = path[i]; var b = path[i + 1];
                    AddBox(Math.Min(a.X, b.X) - radius, Math.Max(a.X, b.X) + radius, Math.Min(a.Y, b.Y) - radius, Math.Max(a.Y, b.Y) + radius,
                        Math.Max(0.2, Math.Min(a.Z, b.Z) - radius), Math.Max(a.Z, b.Z) + radius);
                }
        }

        /// <summary>The same shape on both sides of the centre line: yIn to yOut away from centre.</summary>
        public void Pair(double centre, double yIn, double yOut, Action<double, double> make)
        {
            make(centre - yOut, centre - yIn);
            make(centre + yIn, centre + yOut);
        }

        /// <summary>Clamp every emitted vertex and shadow box into the padded byte-cell envelope.</summary>
        public void Constrain(CarFit fit)
        {
            float xLo = (float)(fit.X0 - 8.4), xHi = (float)Math.Min(fit.X1 + 8.4, 253), yLo = (float)(fit.Yc - fit.Hw - 8.4), yHi = (float)(fit.Yc + fit.Hw + 8.4);
            double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue, maxZ = 0;
            for (int i = 0; i < Vertices.Count; i += 13)
            {
                Vertices[i] = Math.Clamp(Vertices[i], xLo, xHi);
                Vertices[i + 1] = Math.Clamp(Vertices[i + 1], yLo, yHi);
                Vertices[i + 2] = Math.Max(0.4f, Vertices[i + 2]);
                maxZ = Math.Max(maxZ, Vertices[i + 2]);
                minX = Math.Min(minX, Vertices[i]); maxX = Math.Max(maxX, Vertices[i]);
                minY = Math.Min(minY, Vertices[i + 1]); maxY = Math.Max(maxY, Vertices[i + 1]);
            }
            MinX = minX; MaxX = maxX; MinY = minY; MaxY = maxY; MaxZ = maxZ;
            for (int i = Boxes.Count - 1; i >= 0; i--)
            {
                var b = Boxes[i];
                double x0 = Math.Clamp(b.X0, xLo, xHi), x1 = Math.Clamp(b.X1, xLo, xHi);
                double y0 = Math.Clamp(b.Y0, yLo, yHi), y1 = Math.Clamp(b.Y1, yLo, yHi);
                double z0 = Math.Max(0.2, b.Z0), z1 = Math.Min(251, b.Z1);
                if (x1 <= x0 + 0.05 || y1 <= y0 + 0.05 || z1 <= z0 + 0.05) { Boxes.RemoveAt(i); continue; }
                Boxes[i] = (x0, x1, y0, y1, z0, z1);
            }
        }
    }
}
