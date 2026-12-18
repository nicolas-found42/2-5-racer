#!/usr/bin/env python3
"""Parse .fr3d car files from frankenrace into triangle data for voxelization.

Format: FR3DCAR2 (64-byte vertices) or FR3DCAR1 (48-byte vertices, upconverted).

Coordinate system (frankenrace canonical):
  +X = east/forward, +Y = up, +Z = south/right (Y-up, right-handed)

Game coordinate system:
  +X = forward (rear to nose), +Y = across, +Z = up

Transform: (x, y, z)_fr -> (x, -z, y)_game

Material kinds:
  0 = clearcoat paint (body), 1 = glass, 2 = rubber/tire, 3 = dark trim,
  4 = chrome/metal, 5 = alloy rim, 6 = brake rotor, 7 = caliper,
  8 = headlamp emissive, 9 = taillight/brake emissive, 10 = reverse lamp,
  11 = textured livery, 12 = textured headlamp reflector
"""

import struct
import math
from pathlib import Path

CAR_MAGIC_V1 = b"FR3DCAR1"
CAR_MAGIC_V2 = b"FR3DCAR2"

# Material kind constants
MAT_PAINT = 0
MAT_GLASS = 1
MAT_TIRE = 2
MAT_TRIM = 3
MAT_CHROME = 4
MAT_RIM = 5
MAT_ROTOR = 6
MAT_CALIPER = 7
MAT_HEADLAMP = 8
MAT_TAILLIGHT = 9
MAT_REVERSE = 10
MAT_LIVERY = 11
MAT_REFLECTOR = 12


def read_fr3d_car(path):
    """Parse a .fr3d car file. Returns dict with vertices, indices, nodes, textures."""
    data = Path(path).read_bytes()
    if len(data) < 24:
        raise ValueError("File too short")

    magic = data[0:8]
    if magic == CAR_MAGIC_V2:
        is_v2 = True
        vertex_size = 64
    elif magic == CAR_MAGIC_V1:
        is_v2 = False
        vertex_size = 48
    else:
        raise ValueError(f"Invalid magic: {magic}")

    off = 8
    v_count = struct.unpack_from("<I", data, off)[0]
    off += 4
    i_count = struct.unpack_from("<I", data, off)[0]
    off += 4
    n_count = struct.unpack_from("<I", data, off)[0]
    off += 4
    t_count = struct.unpack_from("<I", data, off)[0]
    off += 4

    # Parse vertices
    vertices = []
    for i in range(v_count):
        base = off + i * vertex_size
        pos = struct.unpack_from("<3f", data, base)
        normal = struct.unpack_from("<3f", data, base + 12)
        uv = struct.unpack_from("<2f", data, base + 24)
        color = struct.unpack_from("<4B", data, base + 32)
        material_kind = struct.unpack_from("<I", data, base + 36)[0]
        tex_idx = struct.unpack_from("<I", data, base + 40)[0]
        clearcoat = struct.unpack_from("<f", data, base + 44)[0]
        if is_v2:
            tangent = struct.unpack_from("<4f", data, base + 48)
        else:
            tangent = (1.0, 0.0, 0.0, 1.0)
        vertices.append({
            "pos": pos,
            "normal": normal,
            "uv": uv,
            "color": color,
            "material_kind": material_kind,
            "tex_idx": tex_idx,
            "clearcoat": clearcoat,
            "tangent": tangent,
        })
    off += v_count * vertex_size

    # Parse indices
    indices = list(struct.unpack_from(f"<{i_count}I", data, off))
    off += i_count * 4

    # Parse nodes
    nodes = []
    for i in range(n_count):
        base = off + i * 24
        node_id = struct.unpack_from("<I", data, base)[0]
        first_index = struct.unpack_from("<I", data, base + 4)[0]
        index_count = struct.unpack_from("<I", data, base + 8)[0]
        pivot = struct.unpack_from("<3f", data, base + 12)
        nodes.append({
            "node_id": node_id,
            "first_index": first_index,
            "index_count": index_count,
            "pivot": pivot,
        })
    off += n_count * 24

    # Parse textures (raw RGBA, no PNG decoding needed)
    textures = []
    for i in range(t_count):
        width = struct.unpack_from("<I", data, off)[0]
        off += 4
        height = struct.unpack_from("<I", data, off)[0]
        off += 4
        pixel_count = width * height * 4
        rgba = data[off:off + pixel_count]
        off += pixel_count
        textures.append({
            "width": width,
            "height": height,
            "rgba": rgba,
        })

    return {
        "vertices": vertices,
        "indices": indices,
        "nodes": nodes,
        "textures": textures,
        "is_v2": is_v2,
    }


def fr3d_to_triangles(car_data):
    """Convert parsed fr3d data to triangle list compatible with glb_to_voxel pipeline.

    Wheel and caliper nodes (1-8) have vertices centered at their pivot.
    The pivot offset must be added to get world-space positions.
    Body (node 0) vertices are already in world space.

    LIVERY (kind 11) triangles get a `blend_color` field set to the body
    paint color. The voxelizer alpha-blends the livery texture with this
    color, so transparent texels show body paint and opaque texels show
    the decal — matching how the original renderer composites them.

    Returns list of dicts with: verts, normal, uvs, colors, pixels, part, material_kind
    """
    vertices = car_data["vertices"]
    indices = car_data["indices"]
    textures = car_data["textures"]
    nodes = car_data["nodes"]

    # Find body paint color from PAINT material vertices for livery blending
    body_paint = None
    for v in vertices:
        if v["material_kind"] == MAT_PAINT:
            body_paint = (v["color"][0] / 255.0, v["color"][1] / 255.0, v["color"][2] / 255.0)
            break
    if body_paint is None:
        body_paint = (0.5, 0.5, 0.5)  # fallback mid-gray

    # Build node_id -> part mapping
    # 0 = body, 1-4 = wheels, 5-8 = calipers, 9 = wing, 10 = windscreen
    def node_to_part(node_id):
        if node_id == 0:
            return "body"
        elif 1 <= node_id <= 4:
            return "wheel"
        elif 5 <= node_id <= 8:
            return "caliper"
        elif node_id == 9:
            return "wing"
        elif node_id == 10:
            return "glass"
        return "body"

    # Build index range -> (part, pivot_offset) mapping from nodes
    # Nodes 1-8 (wheels + calipers) have pivot-relative vertices that need offsetting
    index_part = {}
    index_pivot = {}
    for node in nodes:
        part = node_to_part(node["node_id"])
        needs_offset = 1 <= node["node_id"] <= 8  # wheels and calipers
        pivot = node["pivot"] if needs_offset else (0.0, 0.0, 0.0)
        for i in range(node["first_index"], node["first_index"] + node["index_count"]):
            index_part[i] = part
            index_pivot[i] = pivot

    triangles = []
    for t in range(0, len(indices), 3):
        i0, i1, i2 = indices[t], indices[t + 1], indices[t + 2]
        if i0 >= len(vertices) or i1 >= len(vertices) or i2 >= len(vertices):
            continue

        v0 = vertices[i0]
        v1 = vertices[i1]
        v2 = vertices[i2]

        # Apply pivot offset for wheel/caliper nodes
        pivot = index_pivot.get(t, (0.0, 0.0, 0.0))
        px, py, pz = pivot

        pos0 = (v0["pos"][0] + px, v0["pos"][1] + py, v0["pos"][2] + pz)
        pos1 = (v1["pos"][0] + px, v1["pos"][1] + py, v1["pos"][2] + pz)
        pos2 = (v2["pos"][0] + px, v2["pos"][1] + py, v2["pos"][2] + pz)

        # Use the first vertex's material for the whole triangle
        mat_kind = v0["material_kind"]
        tex_idx = v0["tex_idx"]

        # Determine part from node range or material
        part = index_part.get(t, "body")
        if mat_kind == MAT_TIRE:
            part = "wheel"
        elif mat_kind == MAT_GLASS:
            part = "glass"

        # Get texture pixels
        pixels = None
        if tex_idx != 0xFFFFFFFF and tex_idx < len(textures):
            tex = textures[tex_idx]
            pixels = (tex["width"], tex["height"], tex["rgba"])

        # Compute face normal from vertex normals
        n0 = v0["normal"]
        n1 = v1["normal"]
        n2 = v2["normal"]
        fn = ((n0[0] + n1[0] + n2[0]) / 3, (n0[1] + n1[1] + n2[1]) / 3, (n0[2] + n1[2] + n2[2]) / 3)
        flen = math.sqrt(fn[0] ** 2 + fn[1] ** 2 + fn[2] ** 2)
        if flen > 1e-12:
            fn = (fn[0] / flen, fn[1] / flen, fn[2] / flen)

        # Vertex colors as 0-1 floats (from RGBA8)
        c0 = (v0["color"][0] / 255.0, v0["color"][1] / 255.0, v0["color"][2] / 255.0)
        c1 = (v1["color"][0] / 255.0, v1["color"][1] / 255.0, v1["color"][2] / 255.0)
        c2 = (v2["color"][0] / 255.0, v2["color"][1] / 255.0, v2["color"][2] / 255.0)

        # Override vertex colors for materials that rely on environment
        # reflections in the original renderer. In our flat voxel pipeline
        # these become white patches, so substitute fixed metallic colors.
        blend_color = None
        if mat_kind == MAT_CHROME:
            # Chrome: medium blue-gray metallic (was near-white 0.82)
            c0 = c1 = c2 = (0.30, 0.32, 0.38)
            pixels = None  # Chrome has no texture; use solid color
        elif mat_kind == MAT_TRIM:
            # Dark trim: dark gray (was light gray 0.82)
            c0 = c1 = c2 = (0.12, 0.12, 0.14)
            pixels = None
        elif mat_kind == MAT_RIM:
            # Alloy rim: medium silver-gray
            c0 = c1 = c2 = (0.45, 0.45, 0.48)
            pixels = None
        elif mat_kind == MAT_GLASS:
            # Glass: dark blue-gray tint (was near-white 0.90)
            # Real car glass is dark tinted, not white
            c0 = c1 = c2 = (0.13, 0.16, 0.22)
            pixels = None
        elif mat_kind == MAT_HEADLAMP:
            # Headlights: warm white-yellow, emissive
            c0 = c1 = c2 = (1.0, 0.95, 0.75)
            pixels = None
        elif mat_kind == MAT_TAILLIGHT:
            # Taillights: red, emissive
            c0 = c1 = c2 = (0.85, 0.08, 0.06)
            pixels = None
        elif mat_kind == MAT_REVERSE:
            # Reverse lights: white, emissive
            c0 = c1 = c2 = (0.95, 0.95, 0.90)
            pixels = None
        elif mat_kind == MAT_LIVERY:
            # Livery: keep original vertex colors — they encode brightness
            # variants (e.g. 230=bright decal, 71=dark panel gap, 255=full).
            # Set blend_color so the voxelizer alpha-blends the texture
            # with the body paint color instead of replacing it.
            blend_color = body_paint
        elif mat_kind == MAT_REFLECTOR:
            # Headlamp reflector: chrome-like surface behind the bulb.
            # Use a bright metallic color since it's meant to reflect light.
            c0 = c1 = c2 = (0.70, 0.70, 0.75)
            pixels = None

        triangles.append({
            "verts": (pos0, pos1, pos2),
            "normal": fn,
            "uvs": (v0["uv"], v1["uv"], v2["uv"]),
            "colors": (c0, c1, c2),
            "pixels": pixels,
            "part": part,
            "material_kind": mat_kind,
            "blend_color": blend_color,
        })

    return triangles


def transform_fr3d_coordinates(triangles):
    """Convert frankenrace Y-up to game Z-up.

    frankenrace: +X = forward, +Y = up, +Z = right (south)
    game: +X = forward, +Y = across, +Z = up

    Transform: (x, y, z)_fr -> (x, -z, y)_game
    """
    for tri in triangles:
        new_verts = []
        for (x, y, z) in tri["verts"]:
            new_verts.append((x, -z, y))
        tri["verts"] = new_verts
        nx, ny, nz = tri["normal"]
        tri["normal"] = (nx, -nz, ny)
    return triangles


def classify_fr3d_materials(grid, color_map, palette, triangles):
    """Classify voxels using fr3d material_kind instead of color heuristics.

    Sets colors from color_map and flags from material_kind.
    This is more accurate than the GLB color-based classification because
    fr3d has explicit material tags.
    """
    # First, set colors from the color_map (same as classify_voxels)
    for idx in range(len(grid.flags)):
        if grid.flags[idx] == 0:
            continue
        if idx in color_map:
            grid.colors[idx] = color_map[idx]

    # Build voxel -> material_kind map from triangles
    voxel_mat = {}
    for tri in triangles:
        mat_kind = tri.get("material_kind", 0)
        verts = tri["verts"]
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

        from glb_to_voxel import tri_box_overlap
        for z in range(z0, z1 + 1):
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1):
                    center = (x + 0.5, y + 0.5, z + 0.5)
                    if tri_box_overlap(center, (0.5, 0.5, 0.5), verts):
                        idx = grid.index(x, y, z)
                        if idx not in voxel_mat:
                            voxel_mat[idx] = mat_kind

    # Apply material-based flags (override color-based classification)
    for idx, mat_kind in voxel_mat.items():
        if grid.flags[idx] == 0:
            continue
        if mat_kind in (MAT_HEADLAMP, MAT_TAILLIGHT, MAT_REVERSE):
            grid.flags[idx] = 2  # emissive
        elif mat_kind == MAT_GLASS:
            grid.flags[idx] = 3  # flat (windows)
        # All other materials stay as flag=1 (solid)
