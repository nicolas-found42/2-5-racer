using Racer.Core;
using SkiaSharp;

namespace Racer.Game.Render;

public struct ProjectOptions
{
    public double Roll, Pitch, Spread = 1, Scale, Dark;
    public bool Studio;
    // Optional square crop centred in projected car coordinates, before scaling.
    public (int Width, double X, double Y) Crop;
    public PanelPoint?[]? Pick;
    public ProjectOptions() { }
}

/// <summary>
/// Orthographic software rasterizer for car sprites. Coverage and visibility are
/// resolved at three times the sprite resolution, then filtered down.
/// </summary>
public static class CarProjector
{

    private sealed class Target
    {
        public required SKBitmap Bitmap;
        public required byte[] Samples;
        public required float[] Depth;
    }
    // Scratch buffers belong to one thread each, so cars can be drawn side by side.
    [ThreadStatic] private static Dictionary<(int Width, int Samples), Target>? _targets;
    [ThreadStatic] private static float[]? _projected;

    /// <summary>Renders the car into a shared bitmap of width*width pixels. The result is only valid until this thread's next projection, which may reuse or evict the target.</summary>
    public static SKBitmap Project(CarModel m, CarMeshData mesh, double ang, ProjectOptions o, double sq, int samples = 3)
    {
        var v = mesh.Vertices; var indices = mesh.Indices; var palette = mesh.Palette; var atlas = mesh.Atlas;
        double scale = o.Scale > 0 ? o.Scale : m.WorldScale;
        double ss = samples * scale;
        double radius = Sim.Hypot(m.Sx, m.Sy) / 2 + m.Sz;
        int width = o.Crop.Width > 0 ? o.Crop.Width : (int)(Math.Ceiling((radius * scale + 1) / 16) * 32);
        double originX = width * samples / 2.0 - ss * o.Crop.X;
        double originY = width * samples / 2.0 - ss * o.Crop.Y;
        int size = width * samples;
        var targets = _targets ??= [];
        if (!targets.TryGetValue((width, samples), out var t))
        {
            // A large turntable buffer can hold millions of samples. Keep only a few recent sizes.
            while (targets.Count >= 5)
            {
                var old = targets.Keys.First();
                targets[old].Bitmap.Dispose();
                targets.Remove(old);
            }
            targets[(width, samples)] = t = new Target { Bitmap = Pixels.Make(width, width), Samples = new byte[size * size * 4], Depth = new float[size * size] };
        }
        if (o.Pick != null && o.Pick.Length != width * width) throw new ArgumentException("Pick buffer size");
        if (o.Pick != null) Array.Clear(o.Pick);
        var pixels = t.Samples; var depth = t.Depth;
        Array.Clear(pixels); Array.Fill(depth, float.NegativeInfinity);
        double up = Math.Sqrt(1 - sq * sq), c = Math.Cos(ang), s = Math.Sin(ang);
        if (_projected == null || _projected.Length < v.Length) _projected = new float[v.Length];
        var pr = _projected;
        double left = size, top = size, right = 0, bottom = 0;
        // Imported alloy rims keep their original design and textures.
        // Only light the measured wheel faces, leaving the tyre and paint alone.
        var fit = CarFit.For(m.Spec.Id);
        var front = fit?.WheelAt(1);
        var rear = fit?.WheelAt(0);
        double pad = (m.Sx - m.Spec.Sx) * .5;
        for (int i = 0; i < v.Length; i += 13)
        {
            double z = v[i + 2], x = v[i] - m.Sx / 2.0 + o.Pitch * z, y = v[i + 1] - m.Sy / 2.0 + o.Roll * z;
            double across = x * s + y * c;
            pr[i] = (float)(originX + ss * (x * c - y * s));
            pr[i + 1] = (float)(originY + ss * (across * sq - z * up * o.Spread));
            pr[i + 2] = (float)(across * up + z * sq * o.Spread);
            double nx = v[i + 10] * c - v[i + 11] * s, ny = v[i + 10] * s + v[i + 11] * c, nz = v[i + 12];
            double light = Math.Max(0, -.35 * nx - .38 * ny + .86 * nz);
            double eye = ny * up + nz * sq;
            double horizon = Math.Min(1, Math.Max(0, (2 * eye * nz - sq + .16) / .66));
            double sky = horizon * horizon * (3 - 2 * horizon);
            double sun = Math.Max(0, 2 * eye * (-.35 * nx - .38 * ny + .86 * nz) + .38 * up - .86 * sq);
            sun *= sun; sun *= sun; sun *= sun; sun *= sun; sun *= sun; // to the 32nd power, once per vertex
            pr[i + 5] = (float)(sky * (1 - o.Dark * .85));
            pr[i + 6] = (float)eye;
            pr[i + 3] = (float)(.73 + .36 * light);
            pr[i + 4] = (float)(v[i + 8] / 255 * (22 * sun + 7 * sky) * (1 - o.Dark * .7));
            int material = (int)v[i + 9];
            bool alloy = (material & CarKit.WheelMaterial) != 0;
            double satin = 0;
            bool factory = false;
            if ((material & 256) == 0 && rear is { } back && front is { } nose)
            {
                double xLocal = v[i] - pad;
                var wheel = xLocal < (back.X + nose.X) * .5 ? back : nose;
                double dx = xLocal - wheel.X, dz = z - wheel.Z;
                double lateral = Math.Abs(v[i + 1] - pad - wheel.CenterY);
                factory = lateral > wheel.Inner && lateral < wheel.Face + .6 &&
                    dx * dx + dz * dz < wheel.Rim * wheel.Rim;
                if (factory)
                {
                    // A broad sky reflection brings out the rolled edge on
                    // dark factory alloys without filling in the openings.
                    double radial = Math.Sqrt(dx * dx + dz * dz) / wheel.Rim;
                    double edge = Math.Max(0, 1 - Math.Abs(radial - .91) * 9);
                    satin = (4 + 10 * Math.Max(0, dz / wheel.Rim) + 18 * edge) * Math.Max(0, eye);
                }
            }
            if (alloy || factory)
            {
                // Narrow strip reflections move across machined bevels as
                // the camera orbits. Recessed brake parts have lower gloss.
                double rx = 2 * eye * nx, rz = 2 * eye * nz - sq;
                double strip = Math.Max(0, 1 - Math.Abs(.68 * rx + .74 * rz - .46) * 3.5);
                double bounce = Math.Max(0, 1 - Math.Abs(rz + .72) * 5);
                double metal = factory ? .58 : Math.Clamp((v[i + 8] - 35) / 85, 0, 1);
                pr[i + 3] *= (float)((factory ? 1.24 : .95) + .48 * Math.Max(0, rz));
                pr[i + 4] += (float)((1 - o.Dark * .82) * (satin + metal * (152 * strip * strip + 87 * bounce * bounce)));
            }
            if (o.Studio)
            {
                // Two broad softboxes above the turntable and a cooler strip
                // along its back edge. Compute reflection weights once per vertex.
                double height = Math.Clamp(z / m.Spec.Sz, 0, 1);
                double reflected = 2 * eye * nz - sq;
                double strip = Math.Max(0, 1 - Math.Abs(reflected - .42) * 3.4);
                double edge = Math.Max(0, 1 - Math.Abs(eye)) * Math.Max(0, nz + .25);
                double specular = Math.Min(1, v[i + 8] / 120.0);
                pr[i + 7] = (float)(.80 + .25 * Math.Min(1, 2.2 * height) + .18 * Math.Max(0, nx * .58 + nz * .65));
                pr[i + 8] = (float)((10 + 34 * specular) * strip * strip + 35 * edge * edge);
            }
            left = Math.Min(left, pr[i]); right = Math.Max(right, pr[i]);
            top = Math.Min(top, pr[i + 1]); bottom = Math.Max(bottom, pr[i + 1]);
        }
        // Only GT1 lacks wheel wells. Other games use the same alpha cutoff for real openings.
        bool wells = m.Spec.Id.StartsWith("gt_simulation_", StringComparison.Ordinal);
        // The well is one tyre width deep across the car. A view ray travels farther to get
        // there as it turns toward the nose or tail, leaving nearer bodywork in front.
        double inward = Math.Max(Math.Abs(c * up), .01);
        var tint = m.Tint;
        var shade = m.Shade;
        // Preserve dark trim on pale cars and bright hardware on dark ones
        // even on imports that mark every textured surface as paintable.
        double neutral = Math.Min(tint[0], Math.Min(tint[1], tint[2]));
        bool pale = tint[3] > 55 && neutral > .7;
        double floor = shade == null || pale ? tint[3] : mesh.HasGlass ? 10 : tint[3] * .55;
        double neutralCeiling = shade != null && tint[3] < 36 && neutral > .8 ? tint[3] * 3.9 : 255;
        for (int tri = 0; tri < indices.Length; tri += 3)
        {
            int a = indices[tri] * 13, b = indices[tri + 1] * 13, d = indices[tri + 2] * 13;
            double ax = pr[a], ay = pr[a + 1];
            double bx = pr[b] - ax, by = pr[b + 1] - ay, dx = pr[d] - ax, dy = pr[d + 1] - ay;
            double det = bx * dy - by * dx;
            if (Math.Abs(det) < 1e-8) continue;
            int x0 = (int)Math.Ceiling(ax + Math.Min(0, Math.Min(bx, dx)) - .5), y0 = (int)Math.Ceiling(ay + Math.Min(0, Math.Min(by, dy)) - .5);
            double x1 = ax + Math.Max(0, Math.Max(bx, dx)) - .5, y1 = ay + Math.Max(0, Math.Max(by, dy)) - .5;
            // The high bit marks paintable faces. Zero means untextured in the low bits, 127 is opaque glass,
            // and other values encode alpha cutoff + 1.
            int flags = (int)v[a + 9], mode = flags & 127;
            bool part = (flags & 256) != 0;
            for (int y = Math.Max(0, y0); y <= y1 && y < size; y++)
            {
                bool entered = false;
                for (int x = Math.Max(0, x0); x <= x1 && x < size; x++)
                {
                    double px = x + .5 - ax, py = y + .5 - ay;
                    double wb = (px * dy - py * dx) / det, wd = (py * bx - px * by) / det, wa = 1 - wb - wd;
                    if (Math.Min(wa, Math.Min(wb, wd)) < -1e-7)
                    {
                        if (entered) break; // the row has left the triangle
                        continue;
                    }
                    entered = true;
                    int j = x + size * y;
                    double z = pr[a + 2] * wa + pr[b + 2] * wb + pr[d + 2] * wd;
                    // Stable order for coincident front and back faces despite float32 rounding.
                    if (z <= depth[j] + .0001) continue;
                    int texel = 0;
                    if (mode != 0 && mode != 127)
                    {
                        int u = (int)(v[a + 3] * wa + v[b + 3] * wb + v[d + 3] * wd), w = (int)(v[a + 4] * wa + v[b + 4] * wb + v[d + 4] * wd);
                        texel = atlas[(w & 1023) * 1024 + (u & 1023)] * 4;
                        if (palette[texel + 3] < mode - 1)
                        {
                            // GT1 cuts its wheel arches out of a single outer skin with no
                            // wheel well behind them, so the gap around the tyre shows the
                            // background. Add dark backing one tyre width inboard of the cutout.
                            if (wells && mode == 124 && (flags & 128) != 0 && rear is { } back && front is { } nose)
                            {
                                double lx = v[a] * wa + v[b] * wb + v[d] * wd - pad, lz = v[a + 2] * wa + v[b + 2] * wb + v[d + 2] * wd;
                                var wheel = lx < (back.X + nose.X) * .5 ? back : nose;
                                double ex = lx - wheel.X, ez = lz - wheel.Z, behind = z - (wheel.Face - wheel.Inner) / inward;
                                if (ex * ex + ez * ez <= wheel.R * wheel.R * 2.25 && behind > depth[j])
                                {
                                    depth[j] = (float)behind;
                                    pixels[j * 4] = 24; pixels[j * 4 + 1] = 24; pixels[j * 4 + 2] = 28; pixels[j * 4 + 3] = 255;
                                    // A wheel well is not paintable, even where it hides far-side bodywork.
                                    if (o.Pick != null && x % samples == 0 && y % samples == 0)
                                        o.Pick[x / samples + width * (y / samples)] = null;
                                }
                            }
                            continue;
                        }
                    }
                    depth[j] = (float)z;
                    double gloss = pr[a + 4] * wa + pr[b + 4] * wb + pr[d + 4] * wd;
                    double light = pr[a + 3] * wa + pr[b + 3] * wb + pr[d + 3] * wd;
                    int offset = j * 4;
                    bool glass = mode == 127;
                    double sky = glass ? pr[a + 5] * wa + pr[b + 5] * wb + pr[d + 5] * wd : 0;
                    for (int ch = 0; ch < 3; ch++)
                    {
                        int k = 5 + ch;
                        double tn = v[a + k] * wa + v[b + k] * wb + v[d + k] * wd;
                        pixels[offset + ch] = Pixels.Clamp8(gloss + sky * (.045 + .05 * ch) * 255 + light * tn * (mode != 0 && !glass ? palette[texel + ch] / 255.0 : 1));
                    }
                    pixels[offset + 3] = 255;
                    bool body = false;
                    // Some textured imports split saturated factory paint across flagged and
                    // unflagged materials. Only extend the mask for a close chromatic match.
                    bool secondary = shade != null && mode is > 0 and < 127 && Math.Min(tint[0], Math.Min(tint[1], tint[2])) < .65;
                    if (!glass && ((flags & 128) != 0 || secondary) && (m.Paint != 0 || shade != null))
                    {
                        double r = pixels[offset], g = pixels[offset + 1], bl = pixels[offset + 2];
                        // For textured faces test the unlit palette colour: gloss/ambient terms in the lit pixel
                        // desaturate shaded panels and would leave unpainted patches when changing paint.
                        bool textured = mode > 0 && mode < 127;
                        double mr = textured ? palette[texel] : r, mg = textured ? palette[texel + 1] : g, mb = textured ? palette[texel + 2] : bl;
                        double max = Math.Max(mr, Math.Max(mg, mb));
                        bool paintable = (flags & 128) != 0;
                        body = part ? paintable : max > floor && (!textured || max <= neutralCeiling) &&
                            Math.Max(Math.Abs(mr / max - tint[0]), Math.Max(Math.Abs(mg / max - tint[1]),
                                Math.Abs(mb / max - tint[2]))) < (paintable ? .36 : .26);
                        if (body && shade == null)
                        {
                            double lt = .38 + (.3 * r + .59 * g + .11 * bl) / 255;
                            pixels[offset] = Pixels.Clamp8((m.Paint >> 16) * lt);
                            pixels[offset + 1] = Pixels.Clamp8(((m.Paint >> 8) & 255) * lt);
                            pixels[offset + 2] = Pixels.Clamp8((m.Paint & 255) * lt);
                        }
                    }
                    if (shade != null)
                    {
                        double Lerp(int k) => v[a + k] * wa + v[b + k] * wb + v[d + k] * wd;
                        if (o.Pick != null && x % samples == 0 && y % samples == 0)
                            o.Pick[x / samples + width * (y / samples)] = body ? shade.Locate(Lerp(0), Lerp(1), Lerp(2), Lerp(11), Lerp(12)) : null;
                        shade.Pixel(pixels, offset, body, glass, Lerp(0), Lerp(1), Lerp(2), Lerp(10), Lerp(11), Lerp(12),
                            pr[a + 6] * wa + pr[b + 6] * wb + pr[d + 6] * wd, part);
                    }
                    if (o.Studio)
                    {
                        // Light the final material so the colour mask and the panel picker
                        // see the original texture even on a bright reflection.
                        double fill = pr[a + 7] * wa + pr[b + 7] * wb + pr[d + 7] * wd;
                        double reflection = pr[a + 8] * wa + pr[b + 8] * wb + pr[d + 8] * wd;
                        pixels[offset] = Pixels.Clamp8(pixels[offset] * fill + reflection * .82);
                        pixels[offset + 1] = Pixels.Clamp8(pixels[offset + 1] * fill + reflection * .91);
                        pixels[offset + 2] = Pixels.Clamp8(pixels[offset + 2] * fill + reflection);
                    }
                }
            }
        }
        Resolve(pixels, width, samples, t.Bitmap, Math.Max(1, (int)Math.Floor(left / samples) - 1), Math.Max(1, (int)Math.Floor(top / samples) - 1),
            Math.Min(width - 2, (int)Math.Ceiling(right / samples)), Math.Min(width - 2, (int)Math.Ceiling(bottom / samples)));
        return t.Bitmap;
    }

    /// <summary>A one-pixel tent filter smooths changes in coverage as a narrow strip moves across the sample grid.</summary>
    private static void Resolve(byte[] data, int size, int samples, SKBitmap target, int left, int top, int right, int bottom)
    {
        var outPx = target.GetPixelSpan();
        outPx.Clear();
        int stride = size * samples;
        for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
            {
                double r = 0, g = 0, b = 0, weight = 0;
                if (samples == 1)
                {
                    int index = (y * stride + x) * 4;
                    if (data[index + 3] != 0) Pixels.Put(outPx, index, data[index], data[index + 1], data[index + 2], 255);
                    continue;
                }
                if (samples == 2)
                {
                    int first = 8 * (y * stride + x);
                    for (int dy = 0; dy < 2; dy++)
                        for (int dx = 0; dx < 2; dx++)
                        {
                            int ix = first + (dy * stride + dx) * 4;
                            if (data[ix + 3] == 0) continue;
                            r += data[ix]; g += data[ix + 1]; b += data[ix + 2]; weight++;
                        }
                    if (weight > 0) Pixels.Put(outPx, (y * size + x) * 4, Pixels.Clamp8(r / weight), Pixels.Clamp8(g / weight), Pixels.Clamp8(b / weight), Pixels.Clamp8(255 * weight / 4));
                    continue;
                }
                int center = ((y * samples + 1) * stride + x * samples + 1) * 4;
                for (int row = -2; row <= 2; row++)
                {
                    int p = center + row * stride * 4 - 8;
                    for (int col = -2; col <= 2; col++, p += 4)
                    {
                        if (data[p + 3] == 0) continue;
                        int w = (3 - Math.Abs(row)) * (3 - Math.Abs(col));
                        weight += w; r += data[p] * w; g += data[p + 1] * w; b += data[p + 2] * w;
                    }
                }
                if (weight == 0) continue;
                Pixels.Put(outPx, (y * size + x) * 4, Pixels.Clamp8(r / weight), Pixels.Clamp8(g / weight), Pixels.Clamp8(b / weight), Pixels.Clamp8(255 * weight / 81));
            }
    }

    private static SKBitmap? _shadow;
    /// <summary>The car's voxel footprint pushed sideways as it rises, drawn black. Returns a square bitmap.</summary>
    public static SKBitmap ProjectShadow(CarModel m, CarMeshData mesh, double ang)
    {
        int required = 2 * (int)Math.Ceiling(Sim.Hypot(m.Sx, m.Sy) / 2 + m.Sz + 3);
        if (_shadow == null || _shadow.Width < required) { _shadow?.Dispose(); _shadow = Pixels.Make(required, required); }
        int size = _shadow.Width;
        var px = _shadow.GetPixelSpan();
        px.Clear();
        double c = Math.Cos(ang), s = Math.Sin(ang);
        var cells = mesh.Cells;
        for (int i = 0; i < cells.Length; i += 3)
        {
            double x = cells[i] - (m.Sx - 1) / 2.0, y = cells[i + 1] - (m.Sy - 1) / 2.0, z = cells[i + 2];
            int u = Mathx.ToInt32(size / 2.0 + x * c - y * s + z * Stack.ShDx);
            int vv = Mathx.ToInt32(size / 2.0 + (x * s + y * c) * Stack.Sq + z * Stack.ShDy);
            int j = u + vv * size - size - 1;
            foreach (int k in new[] { j, j + 1, j + size, j + size + 1 })
                if (k >= 0 && k < size * size) { px[k * 4 + 3] = 255; }
        }
        return _shadow;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CarMeshData, double[]> Bounds = new();
    /// <summary>Where to centre and how big to draw the car so the whole turn, with antennae and shadow, fits the box.</summary>
    public static (double X, double Y, double Scale) Preview(CarModel m, CarMeshData mesh, double width, double height)
    {
        var b = Bounds.GetValue(mesh, _ =>
        {
            double up = Math.Sqrt(1 - Stack.Sq * Stack.Sq), top = 0, bottom = 0, side = 0;
            var cells = mesh.Cells;
            for (int i = 0; i < cells.Length; i += 3)
            {
                double r = Sim.Hypot(cells[i] - (m.Sx - 1) / 2.0, cells[i + 1] - (m.Sy - 1) / 2.0), z = cells[i + 2];
                top = Math.Max(top, r * Stack.Sq + z * up);
                bottom = Math.Max(bottom, r * Stack.Sq + z * Stack.ShDy);
                side = Math.Max(side, r + z * Stack.ShDx);
            }
            return [top, bottom, side];
        });
        double scale = .9 * Math.Min(width / (2 * b[2] + 4), height / (b[0] + b[1] + 4));
        return (width / 2, (height + (b[0] - b[1]) * scale) / 2, scale);
    }
}
