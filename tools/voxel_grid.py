"""Voxel grid storage and triangle rasterization with the Akenine-Möller SAT overlap test."""

import math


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
