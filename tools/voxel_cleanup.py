"""Voxel grid cleanup passes: hole filling, protrusion removal and color smoothing."""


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
