#!/usr/bin/env python3
"""Convert GLB (glTF 2.0 binary) car models to voxel data for 2-5-racer.

Pipeline:
1. Parse GLB (header, JSON chunk, BIN chunk) using stdlib only
2. Extract geometry (POSITION, NORMAL, TEXCOORD_0, COLOR_0, indices)
3. Apply node transforms to get world-space vertices
4. Transform coordinates: glTF Y-up → game X-forward/Y-across/Z-up
5. Scale to target voxel grid dimensions
6. Rasterize triangles using Akenine-Möller SAT triangle-box overlap test
7. Sample texture colors at UV coordinates
8. Quantize colors using Median Cut to a limited palette
9. Output RLE-encoded voxel data as JavaScript

Usage:
    python3 tools/glb_to_voxel.py <input.glb> <output.js> [--Lx] [--Wy] [--Hz]

References:
- Akenine-Möller SAT: https://github.com/IfcOpenShell/voxelization_toolkit/blob/master/tribox3.cpp
- GLB format: https://formats.kaitai.io/gltf_binary/python.html
- karimnaaji/voxelizer precision param: https://github.com/karimnaaji/voxelizer
"""

import json
import math
import struct
import sys
import zlib
from pathlib import Path

# =============================================================================
# GLB Parsing (stdlib only)
# =============================================================================

def read_glb(data):
    """Parse GLB container: 12-byte header + JSON chunk + BIN chunk."""
    if len(data) < 28 or struct.unpack_from("<3I", data) != (0x46546C67, 2, len(data)):
        raise ValueError("Invalid GLB container")
    # First chunk: JSON
    size, kind = struct.unpack_from("<2I", data, 12)
    end = 20 + size
    if kind != 0x4E4F534A:  # 'JSON'
        raise ValueError("First chunk must be JSON")
    doc = json.loads(data[20:end])
    # Second chunk: BIN
    size, kind = struct.unpack_from("<2I", data, end)
    if kind != 0x004E4942:  # 'BIN\0'
        raise ValueError("Second chunk must be BIN")
    return doc, data[end + 8:]


def read_accessor(doc, binary, index, width, component_types):
    """Read an accessor from the binary buffer.

    width: number of components (1=SCALAR, 2=VEC2, 3=VEC3, 4=VEC4)
    component_types: allowed componentType values
    """
    a = doc["accessors"][index]
    type_map = {1: "SCALAR", 2: "VEC2", 3: "VEC3", 4: "VEC4"}
    if a["type"] != type_map[width]:
        raise ValueError(f"Expected {type_map[width]}, got {a['type']}")
    if a["componentType"] not in component_types:
        raise ValueError(f"Unsupported componentType {a['componentType']}")
    if a.get("sparse") or a.get("normalized"):
        raise ValueError("Sparse/normalized accessors not supported")
    view = doc["bufferViews"][a["bufferView"]]
    if view.get("buffer", 0) != 0:
        raise ValueError("Accessor not in embedded buffer")
    fmt_map = {5126: "f", 5125: "I", 5123: "H", 5121: "B", 5122: "h", 5120: "b"}
    fmt = fmt_map[a["componentType"]]
    step = width * struct.calcsize(fmt)
    stride = view.get("byteStride", step)
    start = view.get("byteOffset", 0) + a.get("byteOffset", 0)
    end = start + (a["count"] - 1) * stride + step
    if a["count"] <= 0 or stride < step:
        raise ValueError("Invalid accessor count/stride")
    if end > view.get("byteOffset", 0) + view["byteLength"] or end > len(binary):
        raise ValueError("Accessor exceeds buffer")
    values = [
        struct.unpack_from("<" + fmt * width, binary, start + i * stride)
        for i in range(a["count"])
    ]
    if not all(math.isfinite(v) for row in values for v in row):
        raise ValueError("Non-finite accessor value")
    return values


# =============================================================================
# Node Transforms
# =============================================================================

IDENTITY = ((1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1))


def node_transform(node):
    """Build 4x4 matrix from glTF node (matrix or TRS)."""
    if "matrix" in node:
        m = node["matrix"]
        if len(m) != 16:
            raise ValueError("Invalid node matrix")
        return tuple(tuple(m[j * 4 + i] for j in range(4)) for i in range(4))
    translation = node.get("translation", [0, 0, 0])
    scale = node.get("scale", [1, 1, 1])
    rotation = node.get("rotation", [0, 0, 0, 1])
    x, y, z, w = rotation
    if abs(x * x + y * y + z * z + w * w - 1) > 1e-5:
        raise ValueError("Rotation quaternion must be unit length")
    rows = [
        [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
        [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
        [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)],
    ]
    matrix = tuple(
        tuple(rows[i][j] * scale[j] for j in range(3)) + (translation[i],)
        for i in range(3)
    ) + ((0, 0, 0, 1),)
    return matrix


def compose(a, b):
    """Matrix multiplication: a × b."""
    return tuple(
        tuple(sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4))
        for i in range(4)
    )


def apply_transform(m, v):
    """Apply 4x4 matrix to 3D point."""
    x, y, z = v
    return (
        m[0][0] * x + m[0][1] * y + m[0][2] * z + m[0][3],
        m[1][0] * x + m[1][1] * y + m[1][2] * z + m[1][3],
        m[2][0] * x + m[2][1] * y + m[2][2] * z + m[2][3],
    )


def apply_normal(m, n):
    """Apply normal matrix (inverse transpose of upper 3x3) to normal."""
    a, b, c = m[0][0], m[0][1], m[0][2]
    d, e, f = m[1][0], m[1][1], m[1][2]
    g, h, i = m[2][0], m[2][1], m[2][2]
    # Cofactors (inverse transpose without determinant division)
    cx = (e * i - f * h, f * g - d * i, d * h - e * g)
    cy = (c * h - b * i, a * i - c * g, b * g - a * h)
    cz = (b * f - c * e, c * d - a * f, a * e - b * d)
    nx, ny, nz = n
    tx = cx[0] * nx + cx[1] * ny + cx[2] * nz
    ty = cy[0] * nx + cy[1] * ny + cy[2] * nz
    tz = cz[0] * nx + cz[1] * ny + cz[2] * nz
    length = math.sqrt(tx * tx + ty * ty + tz * tz)
    if length < 1e-12:
        return (0, 0, 1)
    return (tx / length, ty / length, tz / length)


# =============================================================================
# PNG Decoding (minimal, RGB/RGBA 8-bit non-interlaced)
# =============================================================================

def decode_png(data):
    """Decode PNG to (width, height, bytes) where bytes is RGBA."""
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("Not a PNG")
    offset = 8
    header = None
    compressed = bytearray()
    while offset + 12 <= len(data):
        size = struct.unpack_from(">I", data, offset)[0]
        kind = data[offset + 4:offset + 8]
        end = offset + 12 + size
        if end > len(data):
            raise ValueError("Truncated PNG chunk")
        payload = memoryview(data)[offset + 8:end - 4]
        crc_stored = struct.unpack_from(">I", data, end - 4)[0]
        crc_calc = zlib.crc32(payload, zlib.crc32(kind))
        if crc_calc != crc_stored:
            raise ValueError("PNG CRC mismatch")
        if kind == b"IHDR":
            header = struct.unpack(">2I5B", payload)
        elif kind == b"IDAT":
            compressed.extend(payload)
        elif kind == b"IEND":
            break
        elif bytes(kind[:1]).isupper():
            raise ValueError(f"Unsupported critical chunk: {kind}")
        offset = end
    if header is None:
        raise ValueError("Missing IHDR")
    width, height, depth, color, compression, filtering, interlace = header
    if depth != 8 or color not in (2, 6) or (compression, filtering, interlace) != (0, 0, 0):
        raise ValueError("Only non-interlaced RGB8/RGBA8 supported")
    channels = 3 if color == 2 else 4
    stride = width * channels
    expected = height * (stride + 1)
    decoder = zlib.decompressobj()
    raw = decoder.decompress(bytes(compressed), expected + 1)
    if len(raw) != expected:
        raise ValueError("Decompressed size mismatch")
    # Unfilter scanlines
    pixels = bytearray()
    previous = bytearray(stride)
    for y in range(height):
        start = y * (stride + 1)
        mode = raw[start]
        row = bytearray(raw[start + 1:start + 1 + stride])
        if mode > 4:
            raise ValueError(f"Invalid filter type {mode}")
        for x in range(stride):
            if mode == 0:
                pass
            elif mode == 1:  # Sub
                left = row[x - channels] if x >= channels else 0
                row[x] = (row[x] + left) & 255
            elif mode == 2:  # Up
                row[x] = (row[x] + previous[x]) & 255
            elif mode == 3:  # Average
                left = row[x - channels] if x >= channels else 0
                row[x] = (row[x] + (left + previous[x]) // 2) & 255
            elif mode == 4:  # Paeth
                left = row[x - channels] if x >= channels else 0
                up = previous[x]
                up_left = previous[x - channels] if x >= channels else 0
                p = left + up - up_left
                pa = abs(p - left)
                pb = abs(p - up)
                pc = abs(p - up_left)
                if pa <= pb and pa <= pc:
                    predictor = left
                elif pb <= pc:
                    predictor = up
                else:
                    predictor = up_left
                row[x] = (row[x] + predictor) & 255
        if channels == 4:
            pixels.extend(row)
        else:
            for x in range(0, stride, 3):
                pixels.extend(row[x:x + 3] + b"\xff")
        previous = row
    return width, height, bytes(pixels)


def sample_texture(pixels, width, height, u, v, radius=2):
    """Sample texture at UV coordinate with neighborhood averaging.

    Averages a (2*radius+1)² box of texels around the sample point.
    This simulates mipmapping and eliminates high-frequency noise
    (stippling) from point-sampling large textures at high voxel
    resolutions. radius=0 gives original point sampling.

    Returns (r, g, b, a) — alpha is included so callers can alpha-blend
    semi-transparent textures (e.g. fr3d livery decals) with a base color.
    """
    px = min(width - 1, max(0, int((u % 1.0) * width)))
    py = min(height - 1, max(0, int((v % 1.0) * height)))

    if radius <= 0:
        offset = (py * width + px) * 4
        return pixels[offset], pixels[offset + 1], pixels[offset + 2], pixels[offset + 3]

    r_total = g_total = b_total = a_total = 0
    count = 0
    for dy in range(-radius, radius + 1):
        for dx in range(-radius, radius + 1):
            nx = min(width - 1, max(0, px + dx))
            ny = min(height - 1, max(0, py + dy))
            offset = (ny * width + nx) * 4
            r_total += pixels[offset]
            g_total += pixels[offset + 1]
            b_total += pixels[offset + 2]
            a_total += pixels[offset + 3]
            count += 1
    return r_total // count, g_total // count, b_total // count, a_total // count


# =============================================================================
# Akenine-Möller Triangle-Box Overlap Test (SAT, 13 axes)
# Ported from tribox3.cpp (public domain)
# =============================================================================

def tri_box_overlap(boxcenter, boxhalfsize, triverts):
    """Test if triangle overlaps axis-aligned box using SAT.

    boxcenter: (cx, cy, cz) - center of box
    boxhalfsize: (hx, hy, hz) - half-size of box
    triverts: [(x0,y0,z0), (x1,y1,z1), (x2,y2,z2)] - triangle vertices

    Returns True if triangle and box overlap.
    """
    # Move box center to origin
    v0 = (triverts[0][0] - boxcenter[0], triverts[0][1] - boxcenter[1], triverts[0][2] - boxcenter[2])
    v1 = (triverts[1][0] - boxcenter[0], triverts[1][1] - boxcenter[1], triverts[1][2] - boxcenter[2])
    v2 = (triverts[2][0] - boxcenter[0], triverts[2][1] - boxcenter[1], triverts[2][2] - boxcenter[2])

    # Compute triangle edges
    e0 = (v1[0] - v0[0], v1[1] - v0[1], v1[2] - v0[2])
    e1 = (v2[0] - v1[0], v2[1] - v1[1], v2[2] - v1[2])
    e2 = (v0[0] - v2[0], v0[1] - v2[1], v0[2] - v2[2])

    hx, hy, hz = boxhalfsize

    # Test 9 cross-product axes first (fastest branch)
    # Edge 0 cross tests
    fex, fey, fez = abs(e0[0]), abs(e0[1]), abs(e0[2])
    # AXISTEST_X01(e0[Z], e0[Y], fez, fey)
    p0 = e0[2] * v0[1] - e0[1] * v0[2]
    p2 = e0[2] * v2[1] - e0[1] * v2[2]
    if p0 < p2:
        minp, maxp = p0, p2
    else:
        minp, maxp = p2, p0
    rad = fez * hy + fey * hz
    if minp > rad or maxp < -rad:
        return False
    # AXISTEST_Y02(e0[Z], e0[X], fez, fex)
    p0 = -e0[2] * v0[0] + e0[0] * v0[2]
    p2 = -e0[2] * v2[0] + e0[0] * v2[2]
    if p0 < p2:
        minp, maxp = p0, p2
    else:
        minp, maxp = p2, p0
    rad = fez * hx + fex * hz
    if minp > rad or maxp < -rad:
        return False
    # AXISTEST_Z12(e0[Y], e0[X], fey, fex)
    p1 = e0[1] * v1[0] - e0[0] * v1[1]
    p2 = e0[1] * v2[0] - e0[0] * v2[1]
    if p2 < p1:
        minp, maxp = p2, p1
    else:
        minp, maxp = p1, p2
    rad = fey * hx + fex * hy
    if minp > rad or maxp < -rad:
        return False

    # Edge 1 cross tests
    fex, fey, fez = abs(e1[0]), abs(e1[1]), abs(e1[2])
    # AXISTEST_X2(e1[Z], e1[Y], fez, fey)
    p0 = e1[2] * v0[1] - e1[1] * v0[2]
    p1 = e1[2] * v1[1] - e1[1] * v1[2]
    if p0 < p1:
        minp, maxp = p0, p1
    else:
        minp, maxp = p1, p0
    rad = fez * hy + fey * hz
    if minp > rad or maxp < -rad:
        return False
    # AXISTEST_Y1(e1[Z], e1[X], fez, fex)
    p0 = -e1[2] * v0[0] + e1[0] * v0[2]
    p1 = -e1[2] * v1[0] + e1[0] * v1[2]
    if p0 < p1:
        minp, maxp = p0, p1
    else:
        minp, maxp = p1, p0
    rad = fez * hx + fex * hz
    if minp > rad or maxp < -rad:
        return False
    # AXISTEST_Z0(e1[Y], e1[X], fey, fex)
    p0 = e1[1] * v0[0] - e1[0] * v0[1]
    p1 = e1[1] * v1[0] - e1[0] * v1[1]
    if p0 < p1:
        minp, maxp = p0, p1
    else:
        minp, maxp = p1, p0
    rad = fey * hx + fex * hy
    if minp > rad or maxp < -rad:
        return False

    # Edge 2 cross tests
    fex, fey, fez = abs(e2[0]), abs(e2[1]), abs(e2[2])
    # AXISTEST_X02(e2[Z], e2[Y], fez, fey)
    p0 = e2[2] * v0[1] - e2[1] * v0[2]
    p2 = e2[2] * v2[1] - e2[1] * v2[2]
    if p0 < p2:
        minp, maxp = p0, p2
    else:
        minp, maxp = p2, p0
    rad = fez * hy + fey * hz
    if minp > rad or maxp < -rad:
        return False
    # AXISTEST_Y02(e2[Z], e2[X], fez, fex)
    p0 = -e2[2] * v0[0] + e2[0] * v0[2]
    p2 = -e2[2] * v2[0] + e2[0] * v2[2]
    if p0 < p2:
        minp, maxp = p0, p2
    else:
        minp, maxp = p2, p0
    rad = fez * hx + fex * hz
    if minp > rad or maxp < -rad:
        return False
    # AXISTEST_Z12(e2[Y], e2[X], fey, fex)
    p1 = e2[1] * v1[0] - e2[0] * v1[1]
    p2 = e2[1] * v2[0] - e2[0] * v2[1]
    if p2 < p1:
        minp, maxp = p2, p1
    else:
        minp, maxp = p1, p2
    rad = fey * hx + fex * hy
    if minp > rad or maxp < -rad:
        return False

    # Test triangle normal axis (planeBoxOverlap)
    # Compute normal = e0 × e1
    nx = e0[1] * e1[2] - e0[2] * e1[1]
    ny = e0[2] * e1[0] - e0[0] * e1[2]
    nz = e0[0] * e1[1] - e0[1] * e1[0]
    # planeBoxOverlap(normal, v0, boxhalfsize)
    vmin = [0, 0, 0]
    vmax = [0, 0, 0]
    for q in range(3):
        v = v0[q]
        if (nx, ny, nz)[q] > 0.0:
            vmin[q] = -boxhalfsize[q] - v
            vmax[q] = boxhalfsize[q] - v
        else:
            vmin[q] = boxhalfsize[q] - v
            vmax[q] = -boxhalfsize[q] - v
    normal = (nx, ny, nz)
    dotmin = normal[0] * vmin[0] + normal[1] * vmin[1] + normal[2] * vmin[2]
    dotmax = normal[0] * vmax[0] + normal[1] * vmax[1] + normal[2] * vmax[2]
    if dotmin > 0.0:
        return False
    if dotmax >= 0.0:
        return True
    return False


# =============================================================================
# Color Quantization (Median Cut)
# =============================================================================

def median_cut(colors, target_size):
    """Reduce colors to target_size palette entries using Median Cut.

    colors: list of (r, g, b) tuples (0-255)
    target_size: desired number of palette entries
    Returns: list of (r, g, b) palette colors
    """
    if not colors:
        return []
    if len(colors) <= target_size:
        return list(set(colors))

    # Each bucket: list of colors
    buckets = [list(colors)]

    while len(buckets) < target_size:
        # Find bucket with largest range
        best_idx = -1
        best_range = -1
        best_axis = 0
        for i, bucket in enumerate(buckets):
            if len(bucket) < 2:
                continue
            for axis in range(3):
                vals = [c[axis] for c in bucket]
                rng = max(vals) - min(vals)
                if rng > best_range:
                    best_range = rng
                    best_idx = i
                    best_axis = axis
        if best_idx < 0 or best_range <= 0:
            break
        # Split bucket at median along best_axis
        bucket = buckets[best_idx]
        bucket.sort(key=lambda c: c[best_axis])
        mid = len(bucket) // 2
        buckets[best_idx] = bucket[:mid]
        buckets.append(bucket[mid:])

    # Compute average color for each bucket
    palette = []
    for bucket in buckets:
        if not bucket:
            continue
        r = sum(c[0] for c in bucket) // len(bucket)
        g = sum(c[1] for c in bucket) // len(bucket)
        b = sum(c[2] for c in bucket) // len(bucket)
        palette.append((r, g, b))
    return palette


def nearest_color(color, palette):
    """Find nearest palette entry by Euclidean distance."""
    r, g, b = color
    best_idx = 0
    best_dist = float('inf')
    for i, (pr, pg, pb) in enumerate(palette):
        d = (r - pr) ** 2 + (g - pg) ** 2 + (b - pb) ** 2
        if d < best_dist:
            best_dist = d
            best_idx = i
    return best_idx


# =============================================================================
# Voxel Grid
# =============================================================================

class VoxelGrid:
    """3D voxel grid with RLE output."""

    def __init__(self, sx, sy, sz):
        self.sx = sx
        self.sy = sy
        self.sz = sz
        # flags: 0=empty, 1=solid, 2=emissive, 3=flat
        self.flags = bytearray(sx * sy * sz)
        # colors: palette index (0-255)
        self.colors = bytearray(sx * sy * sz)

    def index(self, x, y, z):
        return x + self.sx * (y + self.sy * z)

    def in_bounds(self, x, y, z):
        return 0 <= x < self.sx and 0 <= y < self.sy and 0 <= z < self.sz

    def set(self, x, y, z, flag, color_idx):
        x, y, z = int(x), int(y), int(z)
        if not self.in_bounds(x, y, z):
            return
        i = self.index(x, y, z)
        self.flags[i] = flag
        self.colors[i] = color_idx

    def get_flag(self, x, y, z):
        if not self.in_bounds(x, y, z):
            return 0
        return self.flags[self.index(x, y, z)]

    def to_rle(self):
        """Encode as [flag, colorIdx, runLength] triplets, row-major."""
        data = []
        total = self.sx * self.sy * self.sz
        i = 0
        while i < total:
            flag = self.flags[i]
            color = self.colors[i]
            count = 1
            while i + count < total and self.flags[i + count] == flag and self.colors[i + count] == color:
                count += 1
            data.extend([flag, color, count])
            i += count
        return data


# =============================================================================
# Main Conversion Pipeline
# =============================================================================

def extract_geometry(doc, binary):
    """Extract all triangles with world-space positions, normals, UVs, colors.

    Returns list of dicts with: verts (3 world-space points), normal, uv (3 UVs),
    color (base color factor), texture (decoded pixels or None), part (body/wheel/detail)
    """
    triangles = []
    images_cache = {}

    def get_image(idx):
        if idx not in images_cache:
            view = doc["bufferViews"][doc["images"][idx]["bufferView"]]
            start = view.get("byteOffset", 0)
            png_data = binary[start:start + view["byteLength"]]
            images_cache[idx] = decode_png(png_data)
        return images_cache[idx]

    scene_idx = doc.get("scene", 0)
    scene = doc["scenes"][scene_idx]

    def walk(node_idx, parent_transform=IDENTITY, part_hint="body"):
        node = doc["nodes"][node_idx]
        transform = compose(parent_transform, node_transform(node))

        # Check for special node names
        names = node.get("extras", {}).get("sourceNames", [])
        if any("HELMET" in n for n in names):
            return  # Skip driver helmets
        is_wheel = any(n.startswith("WHEEL_") or n.startswith("HUB_") for n in names)
        part = "wheel" if is_wheel else part_hint

        if "mesh" in node:
            mesh = doc["meshes"][node["mesh"]]
            for primitive in mesh["primitives"]:
                if primitive.get("mode", 4) != 4:  # TRIANGLES only
                    continue
                attrs = primitive["attributes"]
                positions = read_accessor(doc, binary, attrs["POSITION"], 3, (5126,))
                normals = read_accessor(doc, binary, attrs["NORMAL"], 3, (5126,)) if "NORMAL" in attrs else [(0, 0, 1)] * len(positions)
                uvs = read_accessor(doc, binary, attrs["TEXCOORD_0"], 2, (5126,)) if "TEXCOORD_0" in attrs else None
                colors = read_accessor(doc, binary, attrs["COLOR_0"], 3, (5126, 5121, 5123)) if "COLOR_0" in attrs else None
                indices = [v[0] for v in read_accessor(doc, binary, primitive["indices"], 1, (5123, 5125))]

                # Material info
                material = doc["materials"][primitive["material"]] if "material" in primitive else {}
                pbr = material.get("pbrMetallicRoughness", {})
                base_color = pbr.get("baseColorFactor", [1, 1, 1, 1])
                texture_idx = None
                if "baseColorTexture" in pbr:
                    tex = pbr["baseColorTexture"]
                    texture_idx = doc["textures"][tex["index"]]["source"]
                pixels = get_image(texture_idx) if texture_idx is not None else None

                # Build triangles
                for t in range(0, len(indices), 3):
                    i0, i1, i2 = indices[t], indices[t + 1], indices[t + 2]
                    v0 = apply_transform(transform, positions[i0])
                    v1 = apply_transform(transform, positions[i1])
                    v2 = apply_transform(transform, positions[i2])
                    n0 = apply_normal(transform, normals[i0])
                    n1 = apply_normal(transform, normals[i1])
                    n2 = apply_normal(transform, normals[i2])
                    # Use face normal (average of vertex normals)
                    fn = ((n0[0] + n1[0] + n2[0]) / 3, (n0[1] + n1[1] + n2[1]) / 3, (n0[2] + n1[2] + n2[2]) / 3)
                    flen = math.sqrt(fn[0]**2 + fn[1]**2 + fn[2]**2)
                    if flen > 1e-12:
                        fn = (fn[0]/flen, fn[1]/flen, fn[2]/flen)
                    u0 = uvs[i0] if uvs else (0, 0)
                    u1 = uvs[i1] if uvs else (0, 0)
                    u2 = uvs[i2] if uvs else (0, 0)
                    c0 = colors[i0] if colors else base_color[:3]
                    c1 = colors[i1] if colors else base_color[:3]
                    c2 = colors[i2] if colors else base_color[:3]
                    triangles.append({
                        "verts": (v0, v1, v2),
                        "normal": fn,
                        "uvs": (u0, u1, u2),
                        "colors": (c0, c1, c2),
                        "pixels": pixels,
                        "part": part,
                    })

        for child in node.get("children", []):
            walk(child, transform, part)

    for root_idx in scene["nodes"]:
        walk(root_idx)
    return triangles


def transform_coordinates(triangles):
    """Convert glTF Y-up right-handed to game X-forward/Y-across/Z-up.

    glTF: Y-up, right-handed, models face -Z
    Game: X forward (rear→nose), Y across, Z up
    Mapping: (x, y, z)_gltf → (-z, -x, y)_game

    This preserves handedness (det=+1), points the nose toward +X,
    and keeps +Y (glTF up) mapped to +Z (game up).
    """
    for tri in triangles:
        new_verts = []
        for (x, y, z) in tri["verts"]:
            new_verts.append((-z, -x, y))
        tri["verts"] = new_verts
        nx, ny, nz = tri["normal"]
        tri["normal"] = (-nz, -nx, ny)
    return triangles


def compute_bounds(triangles):
    """Compute bounding box of all triangle vertices."""
    all_verts = [v for tri in triangles for v in tri["verts"]]
    if not all_verts:
        raise ValueError("No vertices found")
    min_x = min(v[0] for v in all_verts)
    max_x = max(v[0] for v in all_verts)
    min_y = min(v[1] for v in all_verts)
    max_y = max(v[1] for v in all_verts)
    min_z = min(v[2] for v in all_verts)
    max_z = max(v[2] for v in all_verts)
    return (min_x, max_x, min_y, max_y, min_z, max_z)


VOXELS_PER_METER = 24  # 4x the original cars' ~6 v/m resolution (2x linear = 4x side-view detail)


def scale_to_grid(triangles, bounds, voxels_per_meter=VOXELS_PER_METER):
    """Scale triangles at a fixed voxels-per-meter ratio for true 1:1 proportions.

    All cars share the same scale, so a truck is genuinely larger than a sports car.
    Grid dimensions are computed from the model's real-world bounding box.
    Returns (triangles, grid_sx, grid_sy, grid_sz).
    """
    min_x, max_x, min_y, max_y, min_z, max_z = bounds
    size_x = max_x - min_x
    size_y = max_y - min_y
    size_z = max_z - min_z
    center_x = (min_x + max_x) / 2
    center_y = (min_y + max_y) / 2
    min_z_val = min_z  # ground level

    # Grid dimensions from real-world size × scale (with 2-voxel margin)
    grid_sx = max(1, int(math.ceil(size_x * voxels_per_meter)) + 2)
    grid_sy = max(1, int(math.ceil(size_y * voxels_per_meter)) + 2)
    grid_sz = max(1, int(math.ceil(size_z * voxels_per_meter)) + 2)

    for tri in triangles:
        new_verts = []
        for (x, y, z) in tri["verts"]:
            # Center X/Y, put ground at z=1 (one voxel above grid floor)
            nx = (x - center_x) * voxels_per_meter + grid_sx / 2
            ny = (y - center_y) * voxels_per_meter + grid_sy / 2
            nz = (z - min_z_val) * voxels_per_meter + 1
            new_verts.append((nx, ny, nz))
        tri["verts"] = new_verts
    return triangles, grid_sx, grid_sy, grid_sz


def rasterize_triangles(triangles, grid, precision=0.1):
    """Rasterize all triangles into the voxel grid using SAT test.

    For each triangle, find its AABB in voxel space, then test each voxel
    in that box using the Akenine-Möller SAT test.
    """
    for tri in triangles:
        verts = tri["verts"]
        # Compute triangle AABB in voxel space
        min_x = min(v[0] for v in verts) - precision
        max_x = max(v[0] for v in verts) + precision
        min_y = min(v[1] for v in verts) - precision
        max_y = max(v[1] for v in verts) + precision
        min_z = min(v[2] for v in verts) - precision
        max_z = max(v[2] for v in verts) + precision

        # Clamp to grid bounds
        x0 = max(0, int(math.floor(min_x)))
        x1 = min(grid.sx - 1, int(math.ceil(max_x)))
        y0 = max(0, int(math.floor(min_y)))
        y1 = min(grid.sy - 1, int(math.ceil(max_y)))
        z0 = max(0, int(math.floor(min_z)))
        z1 = min(grid.sz - 1, int(math.ceil(max_z)))

        # Ensure minimum 1-voxel thickness
        if x1 < x0:
            x1 = x0
        if y1 < y0:
            y1 = y0
        if z1 < z0:
            z1 = z0

        half = (0.5, 0.5, 0.5)
        for z in range(z0, z1 + 1):
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1):
                    center = (x + 0.5, y + 0.5, z + 0.5)
                    if tri_box_overlap(center, half, verts):
                        grid.set(x, y, z, 1, 0)  # flag=1 (solid), color=0 (placeholder)


def sample_colors(triangles, grid):
    """Sample texture colors for each voxel and build color palette.

    Uses area-weighted max triangle selection (obj2voxel technique):
    when multiple triangles overlap a voxel, the one with the largest
    area wins. This deterministically prefers dominant body panels over
    small highlight/decal/interior triangles, eliminating white patches
    and color noise.

    UV sampling uses barycentric interpolation at the voxel center
    projected onto the triangle plane, giving spatially coherent colors.

    Returns: (palette, color_map) where color_map maps voxel index to palette index
    """

    def barycentric_uv(verts, uvs, point):
        """Compute barycentric coordinates of point projected onto triangle,
        then interpolate UV. Returns (u, v) or None if projection fails."""
        v0 = verts[0]
        v1 = verts[1]
        v2 = verts[2]
        # Triangle edges
        e0x, e0y, e0z = v1[0] - v0[0], v1[1] - v0[1], v1[2] - v0[2]
        e1x, e1y, e1z = v2[0] - v0[0], v2[1] - v0[1], v2[2] - v0[2]
        # Vector from v0 to point
        px, py, pz = point[0] - v0[0], point[1] - v0[1], point[2] - v0[2]
        # Compute dot products
        d00 = e0x * e0x + e0y * e0y + e0z * e0z
        d01 = e0x * e1x + e0y * e1y + e0z * e1z
        d11 = e1x * e1x + e1y * e1y + e1z * e1z
        d20 = px * e0x + py * e0y + pz * e0z
        d21 = px * e1x + py * e1y + pz * e1z
        denom = d00 * d11 - d01 * d01
        if abs(denom) < 1e-12:
            return None
        v = (d11 * d20 - d01 * d21) / denom
        w = (d00 * d21 - d01 * d20) / denom
        u = 1.0 - v - w
        # Interpolate UV
        tu = u * uvs[0][0] + v * uvs[1][0] + w * uvs[2][0]
        tv = u * uvs[0][1] + v * uvs[1][1] + w * uvs[2][1]
        return (tu, tv)

    # Precompute triangle areas and plane equations.
    # Plane: nx*x + ny*y + nz*z + d = 0, with (nx,ny,nz) normalized.
    tri_areas = []
    tri_planes = []
    for t in triangles:
        verts = t["verts"]
        ax = verts[1][0] - verts[0][0]
        ay = verts[1][1] - verts[0][1]
        az = verts[1][2] - verts[0][2]
        bx = verts[2][0] - verts[0][0]
        by = verts[2][1] - verts[0][1]
        bz = verts[2][2] - verts[0][2]
        cx = ay * bz - az * by
        cy = az * bx - ax * bz
        cz = ax * by - ay * bx
        nlen = math.sqrt(cx * cx + cy * cy + cz * cz)
        tri_areas.append(0.5 * nlen)
        if nlen > 1e-12:
            nx, ny, nz = cx / nlen, cy / nlen, cz / nlen
        else:
            nx, ny, nz = 0.0, 0.0, 1.0
        d = -(nx * verts[0][0] + ny * verts[0][1] + nz * verts[0][2])
        tri_planes.append((nx, ny, nz, d))

    # Build a map from voxel index to list of (tri_idx, area, plane_dist).
    # plane_dist is the perpendicular distance from the voxel center to the
    # triangle's plane — the core selection metric. The triangle whose plane
    # passes closest to the voxel center is the surface that visually owns
    # this voxel. This prevents interior/backface triangles (trim, glass,
    # inner body panels) from stealing surface voxels via inflated priority
    # or large total area.
    voxel_tris = {}
    for tri_idx, tri in enumerate(triangles):
        verts = tri["verts"]
        area = tri_areas[tri_idx]
        if area < 1e-12:
            continue
        nx, ny, nz, pd = tri_planes[tri_idx]
        min_x = min(v[0] for v in verts)
        max_x = max(v[0] for v in verts)
        min_y = min(v[1] for v in verts)
        max_y = max(v[1] for v in verts)
        min_z = min(v[2] for v in verts)
        max_z = max(v[2] for v in verts)
        x0 = max(0, int(math.floor(min_x)))
        x1 = min(grid.sx - 1, int(math.ceil(max_x)))
        y0 = max(0, int(math.floor(min_y)))
        y1 = min(grid.sy - 1, int(math.ceil(max_y)))
        z0 = max(0, int(math.floor(min_z)))
        z1 = min(grid.sz - 1, int(math.ceil(max_z)))
        for z in range(z0, z1 + 1):
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1):
                    center = (x + 0.5, y + 0.5, z + 0.5)
                    if tri_box_overlap(center, (0.5, 0.5, 0.5), verts):
                        idx = grid.index(x, y, z)
                        plane_dist = abs(nx * center[0] + ny * center[1] + nz * center[2] + pd)
                        if idx not in voxel_tris:
                            voxel_tris[idx] = []
                        voxel_tris[idx].append((tri_idx, area, plane_dist))

    # Compute car center (bounding box center) for outward-direction tests.
    # Used to distinguish exterior surface triangles (normals pointing away
    # from car center) from interior/backface triangles (normals pointing
    # toward car center). This prevents interior geometry from stealing
    # surface voxels when meshes have overlapping/double geometry.
    all_verts = [v for t in triangles for v in t["verts"]]
    if all_verts:
        car_cx = (min(v[0] for v in all_verts) + max(v[0] for v in all_verts)) / 2
        car_cy = (min(v[1] for v in all_verts) + max(v[1] for v in all_verts)) / 2
        car_cz = (min(v[2] for v in all_verts) + max(v[2] for v in all_verts)) / 2
    else:
        car_cx = car_cy = car_cz = 0.0

    # For each voxel, pick the winning triangle using a layered criterion:
    # 1. Outward category: exterior (normal points away from car center)
    #    beats perpendicular beats interior (normal points toward center).
    #    This is the primary filter — it prevents interior/backface
    #    triangles from winning surface voxels.
    # 2. Plane distance: among same-category triangles, the one whose
    #    plane passes closest to the voxel center wins.
    # 3. Material priority: tiebreaker for coplanar triangles (decals).
    # 4. Triangle area: final tiebreaker.
    def outward_category(dot):
        if dot > 0.3:
            return 2  # clearly exterior-facing
        elif dot > -0.3:
            return 1  # perpendicular to outward direction
        else:
            return 0  # clearly interior-facing (backface)

    voxel_tri = {}
    for idx, candidates in voxel_tris.items():
        x = idx % grid.sx
        y = (idx // grid.sx) % grid.sy
        z = idx // (grid.sx * grid.sy)
        center = (x + 0.5, y + 0.5, z + 0.5)

        # Outward direction from car center to voxel center
        ox = center[0] - car_cx
        oy = center[1] - car_cy
        oz = center[2] - car_cz
        olen = math.sqrt(ox * ox + oy * oy + oz * oz)
        if olen > 1e-6:
            ox, oy, oz = ox / olen, oy / olen, oz / olen
        else:
            ox, oy, oz = 0.0, 0.0, 1.0

        best = None
        best_key = None
        for tri_idx, area, plane_dist in candidates:
            nx, ny, nz, _ = tri_planes[tri_idx]
            outward = nx * ox + ny * oy + nz * oz
            cat = outward_category(outward)
            priority = triangles[tri_idx].get("priority", 0)
            key = (cat, -plane_dist, priority, area)
            if best_key is None or key > best_key:
                best_key = key
                best = tri_idx
        voxel_tri[idx] = best

    # Sample colors using barycentric UV at voxel center
    raw_colors = []
    voxel_colors = {}
    for idx, tri_idx in voxel_tri.items():
        tri = triangles[tri_idx]
        pixels = tri["pixels"]
        uvs = tri["uvs"]
        colors = tri["colors"]
        verts = tri["verts"]

        # Compute voxel center from index
        x = idx % grid.sx
        y = (idx // grid.sx) % grid.sy
        z = idx // (grid.sx * grid.sy)
        center = (x + 0.5, y + 0.5, z + 0.5)

        if pixels:
            w, h, rgba = pixels
            tex_radius = tri.get("texture_radius", 2)
            # Barycentric UV at voxel center projected onto triangle
            uv_result = barycentric_uv(verts, uvs, center)
            if uv_result is not None:
                r, g, b, a = sample_texture(rgba, w, h, uv_result[0], uv_result[1], radius=tex_radius)
            else:
                # Fallback: centroid UV
                cu = (uvs[0][0] + uvs[1][0] + uvs[2][0]) / 3
                cv = (uvs[0][1] + uvs[1][1] + uvs[2][1]) / 3
                r, g, b, a = sample_texture(rgba, w, h, cu, cv, radius=tex_radius)
            # Alpha-blend or luminance-modulate with blend_color if present.
            # fr3d livery textures are grayscale detail/AO maps: bright texels
            # are specular/edge highlights, not white paint. Using luminance
            # to modulate the body paint color eliminates white speckle noise
            # while preserving panel lines, vents, and wear detail.
            blend = tri.get("blend_color")
            if blend is not None:
                max_c = max(r, g, b)
                min_c = min(r, g, b)
                saturation = max_c - min_c
                if saturation < 40:
                    # Near-gray texel: modulate body color by luminance
                    lum = (r + g + b) / (3.0 * 255.0)
                    r = int(blend[0] * 255 * lum)
                    g = int(blend[1] * 255 * lum)
                    b = int(blend[2] * 255 * lum)
                else:
                    # Saturated texel: alpha-blend as a color decal
                    alpha = a / 255.0
                    r = int(r * alpha + blend[0] * 255 * (1 - alpha))
                    g = int(g * alpha + blend[1] * 255 * (1 - alpha))
                    b = int(b * alpha + blend[2] * 255 * (1 - alpha))
            # Multiply by vertex colors (average)
            cr = (colors[0][0] + colors[1][0] + colors[2][0]) / 3
            cg = (colors[0][1] + colors[1][1] + colors[2][1]) / 3
            cb = (colors[0][2] + colors[1][2] + colors[2][2]) / 3
            r = int(min(255, max(0, r * cr)))
            g = int(min(255, max(0, g * cg)))
            b = int(min(255, max(0, b * cb)))
        else:
            # No texture: use base color factor
            cr = (colors[0][0] + colors[1][0] + colors[2][0]) / 3
            cg = (colors[0][1] + colors[1][1] + colors[2][1]) / 3
            cb = (colors[0][2] + colors[1][2] + colors[2][2]) / 3
            r = int(min(255, max(0, cr * 255)))
            g = int(min(255, max(0, cg * 255)))
            b = int(min(255, max(0, cb * 255)))
        raw_colors.append((r, g, b))
        voxel_colors[idx] = (r, g, b)

    # Quantize with Median Cut — 64 colors for less banding at higher resolution
    palette = median_cut(raw_colors, 64)
    if not palette:
        palette = [(128, 128, 128)]

    # Map each voxel to nearest palette index
    color_map = {}
    for idx, color in voxel_colors.items():
        color_map[idx] = nearest_color(color, palette)

    return palette, color_map


def fill_interior(grid):
    """Fill hollow interior columns to prevent see-through artifacts.

    For each (x, y) column, find the min and max z of solid voxels and
    fill everything between them. Interior voxels get the majority color
    of their horizontal neighbors to avoid vertical color streaks.
    """
    from collections import Counter
    filled = 0
    for y in range(grid.sy):
        for x in range(grid.sx):
            col_solid_z = [z for z in range(grid.sz) if grid.flags[grid.index(x, y, z)] > 0]
            if not col_solid_z:
                continue
            z_min = min(col_solid_z)
            z_max = max(col_solid_z)
            for z in range(z_min, z_max + 1):
                idx = grid.index(x, y, z)
                if grid.flags[idx] == 0:
                    # Majority vote of solid horizontal neighbors at this z
                    neighbor_colors = Counter()
                    for dx, dy in [(1, 0), (-1, 0), (0, 1), (0, -1)]:
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < grid.sx and 0 <= ny < grid.sy:
                            ni = grid.index(nx, ny, z)
                            if grid.flags[ni] > 0:
                                neighbor_colors[grid.colors[ni]] += 1
                    if neighbor_colors:
                        color = neighbor_colors.most_common(1)[0][0]
                    else:
                        # Fallback: use nearest solid voxel in column
                        color = grid.colors[grid.index(x, y, z_max)]
                    grid.flags[idx] = 1  # solid
                    grid.colors[idx] = color
                    filled += 1
    return filled


def flood_fill_cavities(grid):
    """Fill enclosed air pockets that column-fill misses.

    Flood-fills empty space from the grid border (6-connectivity).
    Any empty voxel not reached is an enclosed cavity and gets filled
    with the majority color of its solid neighbors.

    Returns number of cavity voxels filled.
    """
    from collections import Counter, deque

    total = grid.sx * grid.sy * grid.sz
    visited = bytearray(total)
    queue = deque()

    # Seed from all border voxels that are empty
    for x in range(grid.sx):
        for y in range(grid.sy):
            for z in (0, grid.sz - 1):
                idx = grid.index(x, y, z)
                if grid.flags[idx] == 0 and not visited[idx]:
                    visited[idx] = 1
                    queue.append((x, y, z))
    for x in range(grid.sx):
        for z in range(grid.sz):
            for y in (0, grid.sy - 1):
                idx = grid.index(x, y, z)
                if grid.flags[idx] == 0 and not visited[idx]:
                    visited[idx] = 1
                    queue.append((x, y, z))
    for y in range(grid.sy):
        for z in range(grid.sz):
            for x in (0, grid.sx - 1):
                idx = grid.index(x, y, z)
                if grid.flags[idx] == 0 and not visited[idx]:
                    visited[idx] = 1
                    queue.append((x, y, z))

    # BFS through empty space
    while queue:
        x, y, z = queue.popleft()
        for dx, dy, dz in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]:
            nx, ny, nz = x + dx, y + dy, z + dz
            if 0 <= nx < grid.sx and 0 <= ny < grid.sy and 0 <= nz < grid.sz:
                ni = grid.index(nx, ny, nz)
                if grid.flags[ni] == 0 and not visited[ni]:
                    visited[ni] = 1
                    queue.append((nx, ny, nz))

    # Fill unvisited empty voxels (enclosed cavities)
    filled = 0
    for z in range(grid.sz):
        for y in range(grid.sy):
            for x in range(grid.sx):
                idx = grid.index(x, y, z)
                if grid.flags[idx] == 0 and not visited[idx]:
                    # Majority color of solid neighbors
                    neighbor_colors = Counter()
                    for dx, dy, dz in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]:
                        nx, ny, nz = x + dx, y + dy, z + dz
                        if 0 <= nx < grid.sx and 0 <= ny < grid.sy and 0 <= nz < grid.sz:
                            ni = grid.index(nx, ny, nz)
                            if grid.flags[ni] > 0:
                                neighbor_colors[grid.colors[ni]] += 1
                    if neighbor_colors:
                        grid.colors[idx] = neighbor_colors.most_common(1)[0][0]
                    grid.flags[idx] = 1
                    filled += 1
    return filled


def fill_surface_holes(grid):
    """Fill surface pinholes: empty voxels with 5+ solid 6-neighbors.

    These are rasterization gaps where near-horizontal triangles pass
    between voxel centers, leaving single-voxel holes on roofs, hoods,
    and floors. Each hole has exactly one exposed face (+z or -z) and
    five solid neighbors. Filling with the majority neighbor color
    eliminates visible dark pinholes without affecting intentional
    openings (grilles, wheel wells) which have more exposed faces.

    Returns number of holes filled.
    """
    from collections import Counter

    filled = 0
    for z in range(1, grid.sz - 1):
        for y in range(1, grid.sy - 1):
            for x in range(1, grid.sx - 1):
                idx = grid.index(x, y, z)
                if grid.flags[idx] > 0:
                    continue
                neighbor_colors = Counter()
                solid_count = 0
                for dx, dy, dz in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]:
                    ni = grid.index(x + dx, y + dy, z + dz)
                    if grid.flags[ni] > 0:
                        solid_count += 1
                        neighbor_colors[grid.colors[ni]] += 1
                if solid_count >= 5 and neighbor_colors:
                    grid.flags[idx] = 1
                    grid.colors[idx] = neighbor_colors.most_common(1)[0][0]
                    filled += 1
    return filled


def remove_thin_protrusions(grid, min_z_ratio=0.3):
    """Remove thin 1-voxel-wide vertical protrusions (antenna artifacts).

    Targets voxels that have ZERO solid horizontal (x/y) neighbors —
    meaning they exist in a 1-voxel-wide vertical column. These are
    antenna/mirror-stalk artifacts from the source models. Legitimate
    body panels are at least 2 voxels wide and have horizontal neighbors.

    Only operates above `min_z_ratio * sz` to protect wheels and lower
    body. Iterates from top down so upper segments erode first.

    Returns number of voxels removed.
    """
    min_z = int(grid.sz * min_z_ratio)
    removed = 0

    for _ in range(8):  # max 8 passes to erode tall antennas
        to_remove = []
        for z in range(grid.sz - 1, min_z - 1, -1):  # top-down
            for y in range(1, grid.sy - 1):
                for x in range(1, grid.sx - 1):
                    idx = grid.index(x, y, z)
                    if grid.flags[idx] == 0:
                        continue
                    # Check horizontal neighbors only (x/y directions)
                    h_neighbors = 0
                    for dx, dy in [(1,0),(-1,0),(0,1),(0,-1)]:
                        if grid.flags[grid.index(x+dx, y+dy, z)] > 0:
                            h_neighbors += 1
                    if h_neighbors == 0:
                        to_remove.append(idx)
        if not to_remove:
            break
        for idx in to_remove:
            grid.flags[idx] = 0
            removed += 1

    return removed


def mode_filter_colors(grid, passes=1):
    """Post-quantization mode filter to de-noise surfaces.

    For each surface voxel, if its color differs from the majority of
    its 6 face-neighbors, replace it with the majority color.
    Reduces isolated off-color voxels (pixelation/noise).

    Returns number of voxels changed.
    """
    from collections import Counter

    changed = 0
    for _ in range(passes):
        updates = []
        for z in range(grid.sz):
            for y in range(grid.sy):
                for x in range(grid.sx):
                    idx = grid.index(x, y, z)
                    if grid.flags[idx] == 0:
                        continue
                    # Count neighbor colors
                    neighbor_colors = Counter()
                    for dx, dy, dz in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]:
                        nx, ny, nz = x + dx, y + dy, z + dz
                        if 0 <= nx < grid.sx and 0 <= ny < grid.sy and 0 <= nz < grid.sz:
                            ni = grid.index(nx, ny, nz)
                            if grid.flags[ni] > 0:
                                neighbor_colors[grid.colors[ni]] += 1
                    if not neighbor_colors:
                        continue
                    majority_color, majority_count = neighbor_colors.most_common(1)[0]
                    # Only change if strong majority (4+ of 6 neighbors agree)
                    # and current color is in the minority
                    if majority_count >= 4 and grid.colors[idx] != majority_color:
                        if neighbor_colors.get(grid.colors[idx], 0) <= 1:
                            updates.append((idx, majority_color))
        for idx, color in updates:
            grid.colors[idx] = color
            changed += 1
    return changed


def smooth_surface_colors(grid, palette, passes=1, min_majority=14):
    """Stronger smoothing using 26-neighbor majority vote.

    The 6-neighbor mode filter only catches single-voxel noise. Multi-voxel
    checkerboard patterns from aliased panel-gap geometry need a wider
    kernel. For each voxel, count colors across all 26 neighbors (face,
    edge, corner). If one color has a strong majority (default 14+ of 26),
    replace the voxel's color with it.

    This smooths aliased thin-detail noise while preserving legitimate
    color boundaries (windows, grilles) which have large uniform regions
    that reinforce each other's majority.

    Returns number of voxels changed.
    """
    from collections import Counter

    # All 26 neighbor offsets (excluding self)
    NEIGHBORS = []
    for dz in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dx == 0 and dy == 0 and dz == 0:
                    continue
                NEIGHBORS.append((dx, dy, dz))

    changed = 0
    for _ in range(passes):
        updates = []
        for z in range(1, grid.sz - 1):
            for y in range(1, grid.sy - 1):
                for x in range(1, grid.sx - 1):
                    idx = grid.index(x, y, z)
                    if grid.flags[idx] == 0:
                        continue
                    neighbor_colors = Counter()
                    for dx, dy, dz in NEIGHBORS:
                        ni = grid.index(x + dx, y + dy, z + dz)
                        if grid.flags[ni] > 0:
                            neighbor_colors[grid.colors[ni]] += 1
                    if not neighbor_colors:
                        continue
                    majority_color, majority_count = neighbor_colors.most_common(1)[0]
                    if majority_count >= min_majority and grid.colors[idx] != majority_color:
                        updates.append((idx, majority_color))
        for idx, color in updates:
            grid.colors[idx] = color
            changed += 1
    return changed


def remove_isolated_dark_voxels(grid, palette, dark_threshold=70, min_bright_neighbors=4):
    """Remove isolated dark voxels surrounded by lighter neighbors.

    Thin panel-gap TRIM triangles and small detail geometry alias into
    single-voxel dark spots at voxel resolution (~24 voxels/meter). These
    read as noise/checkerboard patterns on body panels. This function
    detects dark voxels whose face-neighbors are predominantly much
    brighter and replaces them with the majority neighbor color.

    Legitimate dark features (windows, grilles, tires) are 2+ voxels wide
    and have mostly dark neighbors, so they are preserved.

    Returns number of voxels changed.
    """
    from collections import Counter

    def brightness(color):
        if isinstance(color, tuple):
            r, g, b = color[0], color[1], color[2]
        else:
            r = (color >> 16) & 255
            g = (color >> 8) & 255
            b = color & 255
        return (r + g + b) / 3.0

    changed = 0
    updates = []
    for z in range(1, grid.sz - 1):
        for y in range(1, grid.sy - 1):
            for x in range(1, grid.sx - 1):
                idx = grid.index(x, y, z)
                if grid.flags[idx] == 0:
                    continue
                ci = grid.colors[idx] % len(palette)
                if brightness(palette[ci]) > dark_threshold:
                    continue  # not dark, skip

                neighbor_colors = Counter()
                bright_count = 0
                for dx, dy, dz in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]:
                    ni = grid.index(x + dx, y + dy, z + dz)
                    if grid.flags[ni] > 0:
                        nci = grid.colors[ni] % len(palette)
                        neighbor_colors[grid.colors[ni]] += 1
                        if brightness(palette[nci]) > dark_threshold * 1.8:
                            bright_count += 1

                # Isolated dark voxel: most neighbors are much brighter
                if bright_count >= min_bright_neighbors and neighbor_colors:
                    # Use the majority neighbor color, but prefer bright ones
                    best_color = None
                    best_count = 0
                    for color, count in neighbor_colors.most_common():
                        cci = color % len(palette)
                        if brightness(palette[cci]) > dark_threshold * 1.8:
                            if count > best_count:
                                best_count = count
                                best_color = color
                    if best_color is None:
                        best_color = neighbor_colors.most_common(1)[0][0]
                    updates.append((idx, best_color))

    for idx, color in updates:
        grid.colors[idx] = color
        changed += 1
    return changed


def identify_body_accent_colors(palette, color_map, grid):
    """Identify which palette indices are 'body' and 'accent' colors.

    Body = the most frequently used saturated color on SURFACE voxels
    (the car's main paint). Accent = the second most frequent.

    Only surface voxels (those with at least one empty 6-neighbor) are
    counted. Interior voxels filled by fill_interior/flood_fill_cavities
    inherit neighbor colors and would otherwise dilute the vote with
    dark trim/interior colors.

    Returns: (body_indices, accent_indices) as sets of palette indices.
    """
    from collections import Counter

    # Count palette usage on surface voxels only
    usage = Counter()
    for z in range(grid.sz):
        for y in range(grid.sy):
            for x in range(grid.sx):
                idx = grid.index(x, y, z)
                if grid.flags[idx] == 0:
                    continue
                # Check if this is a surface voxel (has an empty neighbor)
                is_surface = False
                for dx, dy, dz in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]:
                    nx, ny, nz = x + dx, y + dy, z + dz
                    if not (0 <= nx < grid.sx and 0 <= ny < grid.sy and 0 <= nz < grid.sz):
                        is_surface = True
                        break
                    if grid.flags[grid.index(nx, ny, nz)] == 0:
                        is_surface = True
                        break
                if not is_surface:
                    continue
                ci = grid.colors[idx]
                if ci < len(palette):
                    usage[ci] += 1

    def saturation(rgb):
        return max(rgb) - min(rgb)

    # Sort palette indices by (usage * saturation) descending
    scored = []
    for ci, count in usage.items():
        if ci >= len(palette):
            continue
        sat = saturation(palette[ci])
        # Skip near-black (tires) and near-white (highlights)
        r, g, b = palette[ci]
        if max(r, g, b) < 30:
            continue
        if min(r, g, b) > 230 and sat < 20:
            continue
        scored.append((count * (1 + sat / 255.0), ci))

    scored.sort(reverse=True)

    body_indices = set()
    accent_indices = set()
    if scored:
        body_idx = scored[0][1]
        body_rgb = palette[body_idx]
        body_indices.add(body_idx)
        # Also include palette entries very close to the body color
        for ci in range(len(palette)):
            if ci == body_idx:
                continue
            r, g, b = palette[ci]
            br, bg, bb = body_rgb
            dist = abs(r - br) + abs(g - bg) + abs(b - bb)
            if dist < 40:
                body_indices.add(ci)
    if len(scored) > 1:
        accent_idx = scored[1][1]
        if accent_idx not in body_indices:
            accent_indices.add(accent_idx)

    return body_indices, accent_indices


def classify_voxels(grid, color_map, palette):
    """Classify voxels by color to set appropriate flags.

    - Lights: bright saturated colors (yellow/red) → flag=2 (emissive)
    - Windows: dark blue colors → flag=3 (flat)
    - Body: everything else → flag=1 (solid)
    """
    for idx in range(len(grid.flags)):
        if grid.flags[idx] == 0:
            continue
        if idx not in color_map:
            continue
        color_idx = color_map[idx]
        grid.colors[idx] = color_idx
        r, g, b = palette[color_idx]
        maxc = max(r, g, b)
        minc = min(r, g, b)
        saturation = maxc - minc
        # Bright yellow/red = lights
        if maxc > 200 and saturation > 100 and r > b:
            grid.flags[idx] = 2  # emissive
        # Dark blue = windows
        elif b > r and b > g and maxc < 100:
            grid.flags[idx] = 3  # flat
        # Near-black = tires
        elif maxc < 40:
            grid.flags[idx] = 1  # solid (tires are solid)


def convert_glb_to_voxel(input_path, output_path, voxels_per_meter=VOXELS_PER_METER):
    """Main conversion pipeline."""
    print(f"Reading {input_path}...")
    data = Path(input_path).read_bytes()
    doc, binary = read_glb(data)
    print(f"  GLB parsed: {len(doc.get('meshes', []))} meshes, {len(doc.get('nodes', []))} nodes")

    print("Extracting geometry...")
    triangles = extract_geometry(doc, binary)
    print(f"  Extracted {len(triangles)} triangles")

    print("Transforming coordinates...")
    triangles = transform_coordinates(triangles)

    print("Computing bounds...")
    bounds = compute_bounds(triangles)
    print(f"  Bounds: X[{bounds[0]:.3f}, {bounds[1]:.3f}] Y[{bounds[2]:.3f}, {bounds[3]:.3f}] Z[{bounds[4]:.3f}, {bounds[5]:.3f}]")

    print(f"Scaling at {voxels_per_meter} voxels/meter (1:1 proportions)...")
    triangles, target_sx, target_sy, target_sz = scale_to_grid(triangles, bounds, voxels_per_meter)
    print(f"  Grid: {target_sx}x{target_sy}x{target_sz}")

    print("Rasterizing triangles (SAT test)...")
    grid = VoxelGrid(target_sx, target_sy, target_sz)
    rasterize_triangles(triangles, grid, precision=0.1)
    solid_count = sum(1 for f in grid.flags if f > 0)
    print(f"  Voxelized {solid_count} voxels")

    print("Sampling texture colors...")
    palette, color_map = sample_colors(triangles, grid)
    print(f"  Built palette with {len(palette)} colors")

    print("Classifying voxels...")
    classify_voxels(grid, color_map, palette)

    print("Filling interior holes...")
    filled = fill_interior(grid)
    print(f"  Filled {filled} interior voxels")

    print("Identifying body/accent colors...")
    body_indices, accent_indices = identify_body_accent_colors(palette, color_map, grid)
    print(f"  Body palette indices: {sorted(body_indices)}, accent: {sorted(accent_indices)}")

    print("Encoding RLE data...")
    rle_data = grid.to_rle()
    print(f"  RLE data: {len(rle_data) // 3} runs")

    # Generate JavaScript output
    js_lines = [
        "'use strict';",
        "// Generated by tools/glb_to_voxel.py — do not edit manually.",
        f"// Source: {Path(input_path).name}",
        f"// Grid: {target_sx}x{target_sy}x{target_sz}",
        "",
        "const IMPORTED_CARS = {};",
        "",
    ]

    # Car ID from filename
    car_id = Path(input_path).stem.lower().replace('_', '_')

    js_lines.append(f"IMPORTED_CARS['{car_id}'] = {{")
    js_lines.append(f"  sx: {target_sx}, sy: {target_sy}, sz: {target_sz},")
    js_lines.append(f"  palette: [{', '.join(f'0x{r:02x}{g:02x}{b:02x}' for r, g, b in palette)}],")
    js_lines.append(f"  body: [{', '.join(str(i) for i in sorted(body_indices))}],")
    js_lines.append(f"  acc: [{', '.join(str(i) for i in sorted(accent_indices))}],")
    js_lines.append(f"  data: [{', '.join(str(v) for v in rle_data)}],")
    js_lines.append("};")
    js_lines.append("")
    
    output = '\n'.join(js_lines)
    Path(output_path).write_text(output)
    print(f"Wrote {output_path}")
    print(f"  Palette: {len(palette)} colors")
    print(f"  RLE runs: {len(rle_data) // 3}")
    print(f"  File size: {len(output)} bytes")


def main():
    if len(sys.argv) < 3:
        print("Usage: python3 tools/glb_to_voxel.py <input.glb> <output.js> [--scale=N]")
        print(f"  --scale=N: voxels per meter (default {VOXELS_PER_METER})")
        sys.exit(1)
    input_path = sys.argv[1]
    output_path = sys.argv[2]
    vpm = VOXELS_PER_METER
    for arg in sys.argv[3:]:
        if arg.startswith('--scale='):
            vpm = float(arg[8:])
    convert_glb_to_voxel(input_path, output_path, vpm)


if __name__ == '__main__':
    main()
