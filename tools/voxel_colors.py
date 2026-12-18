"""Palette quantization (Median Cut) and voxel color classification."""

import math

from voxel_grid import tri_box_overlap
from voxel_texture import sample_texture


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
