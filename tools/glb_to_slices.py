#!/usr/bin/env python3
"""Convert GLB (glTF 2.0 binary) car models directly to slice data for 2-5-racer.

This is the direct-slicing alternative to glb_to_voxel.py. Instead of
rasterizing triangles into a 3D voxel grid (SAT triangle-box overlap), this
converter processes each z-level independently:

For each z-level:
  1. For each triangle overlapping [z, z+1):
     a. Project triangle vertices onto XY plane
     b. Rasterize the 2D projected triangle (scanline fill)
     c. For each covered pixel, compute the triangle's z at that (x,y)
     d. If z is within [z, z+1), mark pixel solid with triangle's color
     e. Z-buffer resolves overlapping triangles (closest to slice center wins)

This avoids the watertight-mesh requirement of plane-intersection slicing
and the 3D SAT tests of voxel grid rasterization. Each triangle is processed
once per z-level it spans, not once per voxel it overlaps.

Pipeline:
1. Parse GLB — reused from glb_to_voxel.py
2. Extract geometry, transform, scale — reused
3. Per-slice triangle rasterization with z-buffer (NEW)
4. Build palette via Median Cut — reused
5. Classify voxels, identify body/accent — reused
6. Output RLE-encoded data as JavaScript (same format as glb_to_voxel.py)

Usage:
    python3 tools/glb_to_slices.py <input.glb> <output.js> [--scale=N]
"""

import json
import math
import struct
import sys
from collections import deque
from pathlib import Path

# Reuse GLB parsing, geometry extraction, and utility functions
from glb_geometry import read_glb, read_accessor, extract_geometry, transform_coordinates, compute_bounds, scale_to_grid, VOXELS_PER_METER
from voxel_colors import median_cut, nearest_color, classify_voxels, identify_body_accent_colors
from voxel_grid import VoxelGrid
from voxel_texture import decode_png, sample_texture


# =============================================================================
# Triangle Color Sampling
# =============================================================================

def sample_triangle_color(tri, u, v):
    """Sample the color at UV coordinate (u, v) on a triangle.

    Returns (r, g, b) as integers 0-255.
    """
    pixels = tri.get("pixels")
    colors = tri.get("colors", ((1, 1, 1), (1, 1, 1), (1, 1, 1)))

    br, bg, bb = colors[0] if colors else (1.0, 1.0, 1.0)

    if pixels is not None:
        pw, ph, pdata = pixels
        tr, tg, tb, ta = sample_texture(pdata, pw, ph, u, v, radius=1)
        r = int(tr * br)
        g = int(tg * bg)
        b = int(tb * bb)
        return (min(255, r), min(255, g), min(255, b))
    else:
        r = int(br * 255)
        g = int(bg * 255)
        b = int(bb * 255)
        return (min(255, r), min(255, g), min(255, b))


def barycentric_coords(px, py, v0, v1, v2):
    """Compute barycentric coordinates of (px, py) relative to triangle.

    Returns (w0, w1, w2) or None if the point is outside the triangle.
    v0, v1, v2 are (x, y) tuples.
    """
    x0, y0 = v0
    x1, y1 = v1
    x2, y2 = v2

    denom = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
    if abs(denom) < 1e-12:
        return None

    w0 = ((y1 - y2) * (px - x2) + (x2 - x1) * (py - y2)) / denom
    w1 = ((y2 - y0) * (px - x2) + (x0 - x2) * (py - y2)) / denom
    w2 = 1.0 - w0 - w1

    # Allow small tolerance for edge pixels
    eps = -0.001
    if w0 < eps or w1 < eps or w2 < eps:
        return None
    return (w0, w1, w2)


# =============================================================================
# Per-Slice Triangle Rasterization
# =============================================================================

def rasterize_slice(triangles, z, grid_sx, grid_sy):
    """Rasterize all triangles into a single z-slice.

    For each triangle overlapping [z-0.5, z+1.5):
    1. Project onto XY plane
    2. Scanline-rasterize the 2D triangle
    3. For each pixel, compute barycentric coords → interpolate z and UV
    4. If interpolated z is within [z-0.5, z+1.5), mark pixel (z-buffered)

    The expanded z-window (±0.5) catches triangles near slice boundaries
    that would otherwise fall through cracks between adjacent slices.

    Returns dict mapping (x, y) -> (r, g, b) for solid pixels.
    """
    z_min = z - 0.5
    z_max = z + 1.5
    z_center = z + 0.5

    # Z-buffer: (x, y) -> (distance_to_slice_center, color)
    zbuffer = {}

    for tri in triangles:
        verts = tri["verts"]
        uvs = tri["uvs"]

        # Quick z-range reject
        tri_z_min = min(v[2] for v in verts)
        tri_z_max = max(v[2] for v in verts)
        if tri_z_max < z_min or tri_z_min > z_max:
            continue

        # Project to XY
        v0 = (verts[0][0], verts[0][1])
        v1 = (verts[1][0], verts[1][1])
        v2 = (verts[2][0], verts[2][1])

        # 2D bounding box
        min_x = min(v0[0], v1[0], v2[0])
        max_x = max(v0[0], v1[0], v2[0])
        min_y = min(v0[1], v1[1], v2[1])
        max_y = max(v0[1], v1[1], v2[1])

        x0 = max(0, int(math.floor(min_x)))
        x1 = min(grid_sx - 1, int(math.ceil(max_x)))
        y0 = max(0, int(math.floor(min_y)))
        y1 = min(grid_sy - 1, int(math.ceil(max_y)))

        if x0 > x1 or y0 > y1:
            continue

        # Rasterize: for each pixel in bounding box, test barycentric
        for py in range(y0, y1 + 1):
            for px in range(x0, x1 + 1):
                # Sample at pixel center
                cx = px + 0.5
                cy = py + 0.5

                bary = barycentric_coords(cx, cy, v0, v1, v2)
                if bary is None:
                    continue

                w0, w1, w2 = bary

                # Interpolate z at this pixel
                pz = w0 * verts[0][2] + w1 * verts[1][2] + w2 * verts[2][2]

                # Check if within this slice's z-range
                if pz < z_min or pz > z_max:
                    continue

                # Interpolate UV
                pu = w0 * uvs[0][0] + w1 * uvs[1][0] + w2 * uvs[2][0]
                pv = w0 * uvs[0][1] + w1 * uvs[1][1] + w2 * uvs[2][1]

                # Sample color
                color = sample_triangle_color(tri, pu, pv)

                # Z-buffer: closer to slice center wins
                dist = abs(pz - z_center)
                key = (px, py)
                if key not in zbuffer or dist < zbuffer[key][0]:
                    zbuffer[key] = (dist, color)

    # Extract colors from z-buffer
    result = {}
    for (px, py), (dist, color) in zbuffer.items():
        result[(px, py)] = color
    return result


# =============================================================================
# Per-Slice Interior Filling
# =============================================================================

def fill_slice_interior(pixels, grid_sx, grid_sy):
    """Fill enclosed empty areas within a slice.

    Flood-fills from the slice borders to mark 'outside' pixels. Any empty
    pixel not reached by the flood fill is 'interior' and gets filled with
    the color of the nearest solid pixel (BFS).

    pixels: dict mapping (x, y) -> (r, g, b) for solid pixels.
    Modifies pixels in place.
    """
    # Build a 2D occupancy grid
    solid = set(pixels.keys())

    # Flood fill from borders to mark 'outside'
    outside = set()
    queue = deque()

    # Add all border pixels that are empty
    for x in range(grid_sx):
        for y in [0, grid_sy - 1]:
            if (x, y) not in solid:
                queue.append((x, y))
    for y in range(grid_sy):
        for x in [0, grid_sx - 1]:
            if (x, y) not in solid:
                queue.append((x, y))

    while queue:
        x, y = queue.popleft()
        if (x, y) in outside or (x, y) in solid:
            continue
        if not (0 <= x < grid_sx and 0 <= y < grid_sy):
            continue
        outside.add((x, y))
        for dx, dy in [(1, 0), (-1, 0), (0, 1), (0, -1)]:
            nx, ny = x + dx, y + dy
            if (nx, ny) not in outside and (nx, ny) not in solid:
                queue.append((nx, ny))

    # Find interior pixels (empty and not outside)
    interior = set()
    for x in range(grid_sx):
        for y in range(grid_sy):
            if (x, y) not in solid and (x, y) not in outside:
                interior.add((x, y))

    if not interior:
        return

    # BFS from solid pixels to assign colors to interior pixels
    color_queue = deque()
    for (x, y) in solid:
        color_queue.append((x, y))

    assigned = set(solid)
    while color_queue:
        x, y = color_queue.popleft()
        color = pixels[(x, y)]
        for dx, dy in [(1, 0), (-1, 0), (0, 1), (0, -1)]:
            nx, ny = x + dx, y + dy
            if (nx, ny) in interior and (nx, ny) not in assigned:
                pixels[(nx, ny)] = color
                assigned.add((nx, ny))
                color_queue.append((nx, ny))

    # Any unassigned interior pixels get a default color
    for (x, y) in interior:
        if (x, y) not in assigned:
            pixels[(x, y)] = (128, 128, 128)


# =============================================================================
# Main Slicing Pipeline
# =============================================================================

def slice_mesh_to_grid(triangles, grid_sx, grid_sy, grid_sz):
    """Convert triangles to a VoxelGrid using per-slice rasterization.

    Returns (grid, palette, color_map).
    """
    # Pass 1: Rasterize each slice and collect colors
    slice_data = {}  # z -> {(x, y): (r, g, b)}
    all_colors = []

    for z in range(grid_sz):
        pixels = rasterize_slice(triangles, z, grid_sx, grid_sy)
        if pixels:
            fill_slice_interior(pixels, grid_sx, grid_sy)
            slice_data[z] = pixels
            all_colors.extend(pixels.values())

    if not all_colors:
        raise ValueError("No slice pixels generated — mesh may be empty or invalid")

    # Build palette via Median Cut
    palette = median_cut(all_colors, 64)

    # Pass 2: Create grid with palette indices
    grid = VoxelGrid(grid_sx, grid_sy, grid_sz)
    color_map = {}

    for z, pixels in slice_data.items():
        for (x, y), (r, g, b) in pixels.items():
            color_idx = nearest_color((r, g, b), palette)
            grid.set(x, y, z, 1, color_idx)
            color_map[grid.index(x, y, z)] = color_idx

    return grid, palette, color_map


# =============================================================================
# Main Conversion Function
# =============================================================================

def convert_glb_to_slices(input_path, output_path, voxels_per_meter=VOXELS_PER_METER):
    """Main conversion pipeline: GLB → direct slices → JS output."""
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

    print("Slicing mesh (per-slice triangle rasterization)...")
    grid, palette, color_map = slice_mesh_to_grid(triangles, target_sx, target_sy, target_sz)
    solid_count = sum(1 for f in grid.flags if f > 0)
    print(f"  Sliced {solid_count} voxels across {target_sz} layers")
    print(f"  Built palette with {len(palette)} colors")

    print("Classifying voxels...")
    classify_voxels(grid, color_map, palette)

    print("Identifying body/accent colors...")
    body_indices, accent_indices = identify_body_accent_colors(palette, color_map, grid)
    print(f"  Body palette indices: {sorted(body_indices)}, accent: {sorted(accent_indices)}")

    print("Encoding RLE data...")
    rle_data = grid.to_rle()
    print(f"  RLE data: {len(rle_data) // 3} runs")

    # Generate JavaScript output (same format as glb_to_voxel.py)
    js_lines = [
        "'use strict';",
        "// Generated by tools/glb_to_slices.py — do not edit manually.",
        f"// Source: {Path(input_path).name}",
        f"// Grid: {target_sx}x{target_sy}x{target_sz}",
        "// Method: per-slice triangle rasterization (no 3D voxel grid)",
        "",
        "const IMPORTED_CARS = {};",
        "",
    ]

    car_id = Path(input_path).stem.lower()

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

    return {
        'sx': target_sx, 'sy': target_sy, 'sz': target_sz,
        'palette': palette,
        'body': sorted(body_indices),
        'acc': sorted(accent_indices),
        'data': rle_data,
    }


def main():
    if len(sys.argv) < 3:
        print("Usage: python3 tools/glb_to_slices.py <input.glb> <output.js> [--scale=N]")
        print(f"  --scale=N: voxels per meter (default {VOXELS_PER_METER})")
        sys.exit(1)
    input_path = sys.argv[1]
    output_path = sys.argv[2]
    vpm = VOXELS_PER_METER
    for arg in sys.argv[3:]:
        if arg.startswith('--scale='):
            vpm = float(arg[8:])
    convert_glb_to_slices(input_path, output_path, vpm)


if __name__ == '__main__':
    main()
