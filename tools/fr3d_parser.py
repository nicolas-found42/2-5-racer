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

    LIVERY (kind 11) triangles use body_paint * vertex_color as a flat
    color with NO texture sampling. The livery texture is a 2048x2048
    detail/AO map whose fine features alias into noise at voxel resolution
    (~24 voxels/meter). The vertex colors (230/71/255) encode large-scale
    brightness variation that survives voxelization cleanly — they provide
    subtle panel shading without high-frequency noise.

    Returns list of dicts with: verts, normal, uvs, colors, pixels, part, material_kind
    """
    vertices = car_data["vertices"]
    indices = car_data["indices"]
    textures = car_data["textures"]
    nodes = car_data["nodes"]

    # Find body paint color from PAINT material vertices.
    # Some cars (e.g. mc3_vp_skyline_02) have NO PAINT material — their
    # body uses LIVERY or CHROME. Fall back to the most common saturated
    # vertex color, then to the CHROME color, then to mid-gray.
    body_paint = None
    has_paint_material = False
    for v in vertices:
        if v["material_kind"] == MAT_PAINT:
            body_paint = (v["color"][0] / 255.0, v["color"][1] / 255.0, v["color"][2] / 255.0)
            has_paint_material = True
            break
    if body_paint is None:
        # No PAINT material — find the most common saturated vertex color
        from collections import Counter
        color_counts = Counter()
        for v in vertices:
            r, g, b = v["color"][0], v["color"][1], v["color"][2]
            sat = max(r, g, b) - min(r, g, b)
            if sat > 30 and max(r, g, b) > 40:  # saturated and not too dark
                color_counts[(r, g, b)] += 1
        if color_counts:
            most_common = color_counts.most_common(1)[0][0]
            body_paint = (most_common[0] / 255.0, most_common[1] / 255.0, most_common[2] / 255.0)
        else:
            # Fall back to CHROME color (some cars use chrome for body)
            for v in vertices:
                if v["material_kind"] == MAT_CHROME:
                    r, g, b = v["color"][0], v["color"][1], v["color"][2]
                    if max(r, g, b) > 60:  # not too dark
                        body_paint = (r / 255.0, g / 255.0, b / 255.0)
                        break
    if body_paint is None:
        body_paint = (0.5, 0.5, 0.5)  # fallback mid-gray

    # Build node_id -> part mapping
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

    # Build index range -> (part, pivot_offset, node_id) mapping from nodes
    # Nodes 1-8 (wheels + calipers) have pivot-relative vertices that need offsetting
    index_part = {}
    index_pivot = {}
    index_node = {}
    for node in nodes:
        part = node_to_part(node["node_id"])
        needs_offset = 1 <= node["node_id"] <= 8  # wheels and calipers
        pivot = node["pivot"] if needs_offset else (0.0, 0.0, 0.0)
        for i in range(node["first_index"], node["first_index"] + node["index_count"]):
            index_part[i] = part
            index_pivot[i] = pivot
            index_node[i] = node["node_id"]

    # Compute wheel radii from pivot-relative vertex positions.
    # In fr3d Y-up space, the wheel axis is Z (left-right), so the wheel
    # face is the XY plane and radial distance is sqrt(x^2 + y^2).
    # Used for procedural wheel coloring: LIVERY wheel textures have
    # discontinuous UV mapping that aliases badly at voxel resolution.
    wheel_radii = {}
    for node in nodes:
        nid = node["node_id"]
        if 1 <= nid <= 4:
            max_r = 0.0
            for i in range(node["first_index"], node["first_index"] + node["index_count"]):
                vi = indices[i]
                if vi < len(vertices):
                    v = vertices[vi]
                    r = math.sqrt(v["pos"][0] ** 2 + v["pos"][1] ** 2)
                    max_r = max(max_r, r)
            if max_r > 1e-6:
                wheel_radii[nid] = max_r

    # Sub-voxel triangle filtering thresholds.
    # At 24 voxels/meter, 1 voxel = 1/24 m, voxel area = (1/24)^2 m^2.
    # Triangles smaller than ~1 voxel cannot be represented cleanly at
    # voxel resolution — they alias into noise/checkerboard patterns.
    # fr3d coordinates are in meters.
    VOXEL_AREA = (1.0 / 24.0) ** 2
    SKIP_AREA = VOXEL_AREA * 0.15       # skip tiny triangles entirely
    TRIM_FLATTEN_AREA = VOXEL_AREA * 6.0  # flatten thin body trim to body color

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

        # Compute triangle area for sub-voxel filtering
        eax = pos1[0] - pos0[0]
        eay = pos1[1] - pos0[1]
        eaz = pos1[2] - pos0[2]
        ebx = pos2[0] - pos0[0]
        eby = pos2[1] - pos0[1]
        ebz = pos2[2] - pos0[2]
        ncx = eay * ebz - eaz * eby
        ncy = eaz * ebx - eax * ebz
        ncz = eax * eby - eay * ebx
        tri_area = 0.5 * math.sqrt(ncx * ncx + ncy * ncy + ncz * ncz)

        # Use the first vertex's material for the whole triangle
        mat_kind = v0["material_kind"]
        tex_idx = v0["tex_idx"]

        # Determine part from node range or material
        part = index_part.get(t, "body")
        if mat_kind == MAT_TIRE:
            part = "wheel"
        elif mat_kind == MAT_GLASS:
            part = "glass"

        # Skip sub-voxel triangles — they alias into noise at voxel
        # resolution. Keep lights and glass even when small (important
        # visual features). Keep wheel triangles (procedurally colored).
        if tri_area < SKIP_AREA and mat_kind not in (
            MAT_HEADLAMP, MAT_TAILLIGHT, MAT_REVERSE, MAT_GLASS,
        ) and part != "wheel":
            continue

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
        texture_radius = 2  # default blur radius for texture sampling
        if mat_kind == MAT_CHROME:
            # Chrome: medium blue-gray metallic (was near-white 0.82)
            c0 = c1 = c2 = (0.30, 0.32, 0.38)
            pixels = None  # Chrome has no texture; use solid color
        elif mat_kind == MAT_TRIM:
            if part == "body" and tri_area < TRIM_FLATTEN_AREA and has_paint_material:
                # Thin body trim (panel gaps, shut lines) — sub-voxel
                # features that alias into checkerboard noise. Flatten
                # to body color. Large trim (grilles, vents, bumpers)
                # exceeds the area threshold and stays dark.
                c0 = c1 = c2 = body_paint
            else:
                # Dark trim: dark gray
                c0 = c1 = c2 = (0.12, 0.12, 0.14)
            pixels = None
        elif mat_kind == MAT_RIM:
            # Alloy rim: medium silver-gray
            c0 = c1 = c2 = (0.45, 0.45, 0.48)
            pixels = None
        elif mat_kind == MAT_GLASS:
            # Glass: very dark, nearly black with slight blue tint.
            # Reference renders show windows as almost black.
            c0 = c1 = c2 = (0.04, 0.05, 0.08)
            pixels = None
        elif mat_kind == MAT_HEADLAMP:
            # Headlights: warm off-white, not blindingly bright.
            # Reference renders show subtle cream-colored lamps.
            c0 = c1 = c2 = (0.72, 0.68, 0.52)
            pixels = None
        elif mat_kind == MAT_TAILLIGHT:
            # Taillights: deep red, not neon.
            c0 = c1 = c2 = (0.55, 0.06, 0.05)
            pixels = None
        elif mat_kind == MAT_REVERSE:
            # Reverse lights: white, emissive
            c0 = c1 = c2 = (0.95, 0.95, 0.90)
            pixels = None
        elif mat_kind == MAT_TIRE:
            # Tire rubber: very dark gray, almost black.
            # Some cars have light vertex colors on TIRE — override to
            # ensure tires always read as dark rubber.
            c0 = c1 = c2 = (0.07, 0.07, 0.08)
            pixels = None
        elif mat_kind == MAT_LIVERY:
            node_id = index_node.get(t, 0)
            if part == "wheel" and node_id in wheel_radii:
                # Procedural wheel coloring based on radial distance from
                # the wheel pivot. Wheel LIVERY textures have discontinuous
                # UV mapping that aliases into uniform gray at voxel
                # resolution. Radial zones guarantee a readable wheel:
                # dark tire ring, silver rim, dark hub center.
                # Wheel vertices are pivot-relative; radial distance is
                # sqrt(x^2 + y^2) in fr3d Y-up space (wheel axis = Z).
                cx = (v0["pos"][0] + v1["pos"][0] + v2["pos"][0]) / 3.0
                cy = (v0["pos"][1] + v1["pos"][1] + v2["pos"][1]) / 3.0
                r = math.sqrt(cx * cx + cy * cy)
                ratio = r / wheel_radii[node_id]
                pixels = None
                if ratio > 0.72:
                    # Outer ring: tire rubber
                    c0 = c1 = c2 = (0.07, 0.07, 0.08)
                elif ratio < 0.22:
                    # Center hub / brake disc
                    c0 = c1 = c2 = (0.18, 0.18, 0.20)
                else:
                    # Rim: silver alloy
                    c0 = c1 = c2 = (0.52, 0.52, 0.57)
            elif part == "wheel":
                # Wheel LIVERY but no radius data — fall back to texture
                texture_radius = 2
            elif not has_paint_material:
                # No-PAINT car: LIVERY texture is the sole color source.
                # Moderate blur suppresses logo/panel-line aliasing noise
                # while preserving large features (windows, two-tone areas).
                texture_radius = 4
            else:
                # Body livery on a car with PAINT: flatten to flat body color.
                # No brightness variation — at voxel resolution, even subtle
                # brightness differences between adjacent voxels read as
                # noise/patches rather than panel shading.
                pixels = None
                c0 = c1 = c2 = body_paint
        elif mat_kind == MAT_REFLECTOR:
            # Headlamp reflector: chrome-like surface behind the bulb.
            # Use a bright metallic color since it's meant to reflect light.
            c0 = c1 = c2 = (0.70, 0.70, 0.75)
            pixels = None

        # Material priority for triangle selection in sample_colors.
        # Higher priority wins when multiple triangles overlap a voxel.
        # Wheel and detail materials must override body panels — otherwise
        # large body triangles steal wheel voxels via area-weighted selection.
        if part == "wheel" or mat_kind in (MAT_TIRE, MAT_RIM, MAT_ROTOR, MAT_CALIPER):
            priority = 4  # wheel materials — always win in wheel regions
        elif mat_kind in (MAT_CHROME, MAT_TRIM, MAT_GLASS, MAT_HEADLAMP,
                          MAT_TAILLIGHT, MAT_REVERSE, MAT_REFLECTOR):
            priority = 3  # detail materials
        else:
            priority = 1  # body materials (PAINT, LIVERY)

        triangles.append({
            "verts": (pos0, pos1, pos2),
            "normal": fn,
            "uvs": (v0["uv"], v1["uv"], v2["uv"]),
            "colors": (c0, c1, c2),
            "pixels": pixels,
            "part": part,
            "material_kind": mat_kind,
            "blend_color": blend_color,
            "priority": priority,
            "texture_radius": texture_radius,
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
