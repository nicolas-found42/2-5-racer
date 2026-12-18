"""GLB parsing, node transforms and scaling to the voxel grid (stdlib only)."""

import json
import math
import struct

from voxel_texture import decode_png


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
