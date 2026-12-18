#!/usr/bin/env python3
"""High-quality reference renderer for original fr3d/GLB car models.

Renders the source 3D models at high resolution with supersampling
anti-aliasing, bilinear texture filtering, and Lambert+ambient shading.
Uses the SAME material color interpretation as the voxel pipeline
(fr3d_to_triangles) so comparisons isolate voxelization artifacts
from material color choices.

Views match the voxel inspection renderer exactly:
  side, top, front, rear (orthographic)
  iso_0, iso_45, iso_90, iso_135 (3/4 game-style angles)

Usage:
    python3 tools/render_reference.py                        # all cars, all views
    python3 tools/render_reference.py <car_id>               # one car, all views
    python3 tools/render_reference.py fr3d <path> <prefix>   # single file
"""

import sys
import math
import struct
import zlib
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))

FRANKENRACE_ROOT = Path('/Users/nicolas/Documents/github/frankenrace')
OUT_DIR = Path('/tmp/voxel_reference')

# Supersampling factor — render at SS*x then box-downsample
SS = 2
BASE_W = 400
BASE_H = 300

# View definitions: (name, azimuth_deg, elevation_deg, orthographic, sprite_angle)
# Azimuth: 0 = camera at +X (front of car), 90 = camera at +Y (left side)
# Elevation: 0 = horizontal, 90 = directly overhead
# sprite_angle: if not None, use the voxel game sprite projection at this angle
#   instead of a standard camera — matches render_inspection.py game views exactly
VIEWS = [
    ('side',    270,  0, True,  None),  # ortho, camera at -Y looking +Y, +X on right
    ('top',       0, 90, True,  None),  # ortho, camera at +Z looking down (Y-flipped after)
    ('front',     0,  0, True,  None),  # ortho, camera at +X looking -X
    ('rear',    180,  0, True,  None),  # ortho, camera at -X looking +X
    ('iso_0',     0,  0, False, 0),     # sprite projection, angle=0
    ('iso_45',    0,  0, False, 45),    # sprite projection, angle=45
    ('iso_90',    0,  0, False, 90),    # sprite projection, angle=90
    ('iso_135',   0,  0, False, 135),   # sprite projection, angle=135
]

SQ = 0.72  # must match render_inspection.py

CURATED_PICKS = {
    'ford-racing-2': ['49_coupe', 'cobra', 'ford_gt', 'focus_wrc', 'f150'],
    'gran-turismo': ['gt_simulation_a_a7r', 'gt_simulation_a_ian', 'gt_simulation_hnsnn', 'gt_simulation_c_30n', 'gt_simulation_d_pgr'],
    'gran-turismo-4': ['gt4_ac_0014', 'gt4_alfa0001', 'gt4_asl_0001', 'gt4_bmw_0002', 'gt4_ford0014'],
    'midnight-club-3-remix': ['mc3_vp_350z_04', 'mc3_vp_charger_69', 'mc3_vp_belair_57', 'mc3_vp_skyline_02', 'mc3_vp_corvette_68'],
    'midnight-club-los-angeles': ['mcla_vp_aud_r8_08', 'mcla_vp_chv_camaross_69', 'mcla_vp_lam_miura_71', 'mcla_vp_mit_eclipse_99', 'mcla_vp_vw_golf_83'],
}


def save_png(img, W, H, path):
    raw = b''
    for row in img:
        raw += b'\x00' + b''.join(bytes(p) for p in row)
    def chunk(kind, data):
        c = struct.pack('>I', len(data)) + kind + data
        c += struct.pack('>I', zlib.crc32(kind + data) & 0xffffffff)
        return c
    png = b'\x89PNG\r\n\x1a\n'
    png += chunk(b'IHDR', struct.pack('>2I5B', W, H, 8, 2, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(raw))
    png += chunk(b'IEND', b'')
    Path(path).write_bytes(png)


def downsample(img, W, H, factor):
    """Box-filter downsample by integer factor."""
    out_W = W // factor
    out_H = H // factor
    out = [[(0, 0, 0) for _ in range(out_W)] for _ in range(out_H)]
    for y in range(out_H):
        for x in range(out_W):
            r = g = b = 0
            for dy in range(factor):
                for dx in range(factor):
                    p = img[y * factor + dy][x * factor + dx]
                    r += p[0]
                    g += p[1]
                    b += p[2]
            n = factor * factor
            out[y][x] = (r // n, g // n, b // n)
    return out, out_W, out_H


def sample_tex_bilinear(pixels, u, v):
    """Bilinear texture sample. pixels = (width, height, rgba_bytes)."""
    w, h, rgba = pixels
    # Wrap UVs
    u = u % 1.0
    v = v % 1.0
    fx = u * w - 0.5
    fy = v * h - 0.5
    x0 = int(math.floor(fx))
    y0 = int(math.floor(fy))
    tx = fx - x0
    ty = fy - y0
    x0 = max(0, min(w - 1, x0))
    x1 = max(0, min(w - 1, x0 + 1))
    y0 = max(0, min(h - 1, y0))
    y1 = max(0, min(h - 1, y0 + 1))

    def texel(x, y):
        off = (y * w + x) * 4
        return rgba[off], rgba[off + 1], rgba[off + 2], rgba[off + 3]

    c00 = texel(x0, y0)
    c10 = texel(x1, y0)
    c01 = texel(x0, y1)
    c11 = texel(x1, y1)

    result = []
    for i in range(4):
        top = c00[i] * (1 - tx) + c10[i] * tx
        bot = c01[i] * (1 - tx) + c11[i] * tx
        result.append(top * (1 - ty) + bot * ty)
    return result[0] / 255.0, result[1] / 255.0, result[2] / 255.0, result[3] / 255.0


def render_view(triangles, azimuth_deg, elev_deg, ortho, width, height, bounds=None,
                sprite_angle=None):
    """Render triangles from a given camera angle with z-buffer.

    If sprite_angle is set, uses the voxel game sprite projection
    (rotate around Z, squash Y by SQ, stack Z) instead of a standard camera.
    This matches render_inspection.py game views exactly.

    Returns (img, W, H) at the requested resolution.
    """
    # Compute bounds if not provided
    if bounds is None:
        all_verts = [v for t in triangles for v in t['verts']]
        min_x = min(v[0] for v in all_verts)
        max_x = max(v[0] for v in all_verts)
        min_y = min(v[1] for v in all_verts)
        max_y = max(v[1] for v in all_verts)
        min_z = min(v[2] for v in all_verts)
        max_z = max(v[2] for v in all_verts)
    else:
        min_x, max_x, min_y, max_y, min_z, max_z = bounds

    cx = (min_x + max_x) / 2
    cy = (min_y + max_y) / 2
    cz = (min_z + max_z) / 2
    size = max(max_x - min_x, max_y - min_y, max_z - min_z)

    if sprite_angle is not None:
        # Sprite projection — same math as render_inspection.py render_game_angle
        ang = math.radians(sprite_angle)
        c = math.cos(ang)
        s = math.sin(ang)

        # Compute screen-space bounds by projecting all vertices
        proj_pts = []
        for t in triangles:
            for v in t['verts']:
                px = v[0] - cx
                py = v[1] - cy
                pz = v[2] - cz
                rx = c * px - s * py
                ry = (s * px + c * py) * SQ
                proj_pts.append((rx, ry - pz))

        min_sx = min(p[0] for p in proj_pts)
        max_sx = max(p[0] for p in proj_pts)
        min_sy = min(p[1] for p in proj_pts)
        max_sy = max(p[1] for p in proj_pts)

        margin = 1.1
        span_x = (max_sx - min_sx) * margin
        span_y = (max_sy - min_sy) * margin
        scale = min(width / span_x, height / span_y)
        off_x = width / 2 - (min_sx + max_sx) / 2 * scale
        off_y = height / 2 - (min_sy + max_sy) / 2 * scale

        # Depth: component along view direction (sin, cos, SQ)
        # Higher depth = closer to camera (matches voxel painter's z-order)
        def project_sprite(v):
            px = v[0] - cx
            py = v[1] - cy
            pz = v[2] - cz
            rx = c * px - s * py
            ry = (s * px + c * py) * SQ
            sx = off_x + rx * scale
            sy = off_y + (ry - pz) * scale
            depth = s * px + c * py + SQ * pz
            return (sx, sy, depth)

        project = project_sprite
        camera_pos = None  # no backface culling for sprite mode
        # View direction for sprite backface culling
        sprite_view = (s, c, SQ)
        light = (-0.4, -0.5, 0.75)
        llen = math.sqrt(sum(cc * cc for cc in light))
        light = tuple(cc / llen for cc in light)
        ambient = 0.35

    else:
        # Standard camera projection
        az = math.radians(azimuth_deg)
        el = math.radians(elev_deg)
        dist = size * 3.0

        cam_x = cx + dist * math.cos(az) * math.cos(el)
        cam_y = cy + dist * math.sin(az) * math.cos(el)
        cam_z = cz + dist * math.sin(el)
        camera_pos = (cam_x, cam_y, cam_z)
        sprite_view = None

        forward = (cx - cam_x, cy - cam_y, cz - cam_z)
        flen = math.sqrt(sum(cc * cc for cc in forward))
        forward = tuple(cc / flen for cc in forward)

        world_up = (0.0, 0.0, 1.0)
        if abs(elev_deg - 90) < 0.1:
            world_up = (0.0, 1.0, 0.0)

        right = (
            forward[1] * world_up[2] - forward[2] * world_up[1],
            forward[2] * world_up[0] - forward[0] * world_up[2],
            forward[0] * world_up[1] - forward[1] * world_up[0],
        )
        rlen = math.sqrt(sum(cc * cc for cc in right))
        if rlen < 1e-12:
            right = (1.0, 0.0, 0.0)
        else:
            right = tuple(cc / rlen for cc in right)

        up = (
            right[1] * forward[2] - right[2] * forward[1],
            right[2] * forward[0] - right[0] * forward[2],
            right[0] * forward[1] - right[1] * forward[0],
        )

        if ortho:
            margin = 1.15
            corners = []
            for bx in (min_x, max_x):
                for by in (min_y, max_y):
                    for bz in (min_z, max_z):
                        dx = bx - cx
                        dy = by - cy
                        dz = bz - cz
                        ccx = dx * right[0] + dy * right[1] + dz * right[2]
                        ccy = dx * up[0] + dy * up[1] + dz * up[2]
                        corners.append((ccx, ccy))
            cam_min_x = min(c_[0] for c_ in corners)
            cam_max_x = max(c_[0] for c_ in corners)
            cam_min_y = min(c_[1] for c_ in corners)
            cam_max_y = max(c_[1] for c_ in corners)
            span_x = (cam_max_x - cam_min_x) * margin
            span_y = (cam_max_y - cam_min_y) * margin
            proj_scale = min(width / span_x, height / span_y)
            center_cam_x = (cam_min_x + cam_max_x) / 2
            center_cam_y = (cam_min_y + cam_max_y) / 2
        else:
            fov = math.radians(40)
            focal = (height / 2) / math.tan(fov / 2)

        def project(v):
            dx = v[0] - cam_x
            dy = v[1] - cam_y
            dz = v[2] - cam_z
            ccx = dx * right[0] + dy * right[1] + dz * right[2]
            ccy = dx * up[0] + dy * up[1] + dz * up[2]
            ccz = dx * forward[0] + dy * forward[1] + dz * forward[2]
            if ortho:
                sx = width / 2 + (ccx - center_cam_x) * proj_scale
                sy = height / 2 - (ccy - center_cam_y) * proj_scale
                return (sx, sy, ccz)
            else:
                if ccz <= 0.01:
                    return None
                sx = width / 2 + focal * ccx / ccz
                sy = height / 2 - focal * ccy / ccz
                return (sx, sy, ccz)

        light = (-0.4, -0.5, 0.75)
        llen = math.sqrt(sum(cc * cc for cc in light))
        light = tuple(cc / llen for cc in light)
        ambient = 0.35

    # Initialize buffers — sprite mode uses max-depth (higher = closer),
    # camera mode uses min-depth (lower = closer)
    zbuf_init = float('-inf') if sprite_angle is not None else float('inf')
    img = [[(24, 24, 32) for _ in range(width)] for _ in range(height)]
    zbuffer = [[zbuf_init] * width for _ in range(height)]
    depth_closer = ((lambda d, zb: d > zb) if sprite_angle is not None
                    else (lambda d, zb: d < zb))

    for tri in triangles:
        verts = tri['verts']
        normal = tri['normal']
        colors = tri['colors']
        uvs = tri.get('uvs', ((0, 0), (0, 0), (0, 0)))
        pixels = tri.get('pixels')

        # Backface culling
        if camera_pos is not None:
            dot = (normal[0] * (camera_pos[0] - verts[0][0])
                   + normal[1] * (camera_pos[1] - verts[0][1])
                   + normal[2] * (camera_pos[2] - verts[0][2]))
            if dot <= 0:
                continue
        elif sprite_angle is not None:
            # Sprite mode: cull triangles facing away from view direction
            dot = (normal[0] * sprite_view[0]
                   + normal[1] * sprite_view[1]
                   + normal[2] * sprite_view[2])
            if dot <= 0:
                continue

        p0 = project(verts[0])
        p1 = project(verts[1])
        p2 = project(verts[2])
        if p0 is None or p1 is None or p2 is None:
            continue

        ndotl = max(0.0, normal[0] * light[0] + normal[1] * light[1] + normal[2] * light[2])
        shade = ambient + (1.0 - ambient) * ndotl

        min_sx = max(0, int(min(p0[0], p1[0], p2[0])))
        max_sx = min(width - 1, int(max(p0[0], p1[0], p2[0])) + 1)
        min_sy = max(0, int(min(p0[1], p1[1], p2[1])))
        max_sy = min(height - 1, int(max(p0[1], p1[1], p2[1])) + 1)

        denom = ((p1[1] - p2[1]) * (p0[0] - p2[0])
                 + (p2[0] - p1[0]) * (p0[1] - p2[1]))
        if abs(denom) < 1e-12:
            continue

        for sy in range(min_sy, max_sy + 1):
            for sx in range(min_sx, max_sx + 1):
                w0 = ((p1[1] - p2[1]) * (sx - p2[0]) + (p2[0] - p1[0]) * (sy - p2[1])) / denom
                w1 = ((p2[1] - p0[1]) * (sx - p2[0]) + (p0[0] - p2[0]) * (sy - p2[1])) / denom
                w2 = 1.0 - w0 - w1
                if w0 < 0 or w1 < 0 or w2 < 0:
                    continue

                depth = w0 * p0[2] + w1 * p1[2] + w2 * p2[2]
                if not depth_closer(depth, zbuffer[sy][sx]):
                    continue

                if pixels:
                    u = w0 * uvs[0][0] + w1 * uvs[1][0] + w2 * uvs[2][0]
                    v = w0 * uvs[0][1] + w1 * uvs[1][1] + w2 * uvs[2][1]
                    tr, tg, tb, ta = sample_tex_bilinear(pixels, u, v)
                    cr = w0 * colors[0][0] + w1 * colors[1][0] + w2 * colors[2][0]
                    cg = w0 * colors[0][1] + w1 * colors[1][1] + w2 * colors[2][1]
                    cb = w0 * colors[0][2] + w1 * colors[1][2] + w2 * colors[2][2]
                    r = (tr * ta + cr * (1 - ta)) * shade
                    g = (tg * ta + cg * (1 - ta)) * shade
                    b = (tb * ta + cb * (1 - ta)) * shade
                else:
                    r = (w0 * colors[0][0] + w1 * colors[1][0] + w2 * colors[2][0]) * shade
                    g = (w0 * colors[0][1] + w1 * colors[1][1] + w2 * colors[2][1]) * shade
                    b = (w0 * colors[0][2] + w1 * colors[1][2] + w2 * colors[2][2]) * shade

                zbuffer[sy][sx] = depth
                img[sy][sx] = (
                    max(0, min(255, int(r * 255))),
                    max(0, min(255, int(g * 255))),
                    max(0, min(255, int(b * 255))),
                )

    return img, width, height


def load_fr3d_triangles(path):
    from fr3d_parser import read_fr3d_car, fr3d_to_triangles, transform_fr3d_coordinates
    car = read_fr3d_car(path)
    triangles = fr3d_to_triangles(car)
    triangles = transform_fr3d_coordinates(triangles)
    return triangles


def compute_bounds(triangles):
    all_verts = [v for t in triangles for v in t['verts']]
    return (
        min(v[0] for v in all_verts), max(v[0] for v in all_verts),
        min(v[1] for v in all_verts), max(v[1] for v in all_verts),
        min(v[2] for v in all_verts), max(v[2] for v in all_verts),
    )


def render_car(triangles, prefix, out_dir=None):
    """Render all views for one car at high quality with supersampling."""
    if out_dir is None:
        out_dir = OUT_DIR
    out_dir.mkdir(exist_ok=True, parents=True)

    bounds = compute_bounds(triangles)
    W = BASE_W * SS
    H = BASE_H * SS

    for name, az, el, ortho, sprite_angle in VIEWS:
        img, w, h = render_view(triangles, az, el, ortho, W, H, bounds,
                                 sprite_angle=sprite_angle)
        img, w, h = downsample(img, w, h, SS)

        # Top view: flip vertically to match voxel top view (+Y goes down on screen)
        if name == 'top':
            img = list(reversed(img))

        out_path = out_dir / f'{prefix}_ref_{name}.png'
        save_png(img, w, h, out_path)


def find_fr3d(game, car_id):
    p = FRANKENRACE_ROOT / 'assets3d' / 'cars' / game / f'{car_id}.fr3d'
    return p if p.exists() else None


def main():
    if len(sys.argv) >= 4 and sys.argv[1] in ('fr3d', 'glb'):
        # Single file mode
        fmt = sys.argv[1]
        path = sys.argv[2]
        prefix = sys.argv[3]
        if fmt == 'fr3d':
            triangles = load_fr3d_triangles(path)
        else:
            from glb_geometry import read_glb, extract_geometry, transform_coordinates
            data = Path(path).read_bytes()
            doc, binary = read_glb(data)
            triangles = extract_geometry(doc, binary)
            triangles = transform_coordinates(triangles)
        print(f'Loaded {len(triangles)} triangles from {path}')
        render_car(triangles, prefix)
        print(f'Saved {len(VIEWS)} views to {OUT_DIR}')
        return

    # Batch mode: all curated cars or a single car_id
    only_car = sys.argv[1] if len(sys.argv) > 1 else None

    total = 0
    for game, car_ids in CURATED_PICKS.items():
        for car_id in car_ids:
            if only_car and car_id != only_car:
                continue
            path = find_fr3d(game, car_id)
            if not path:
                print(f'  SKIP {car_id}: not found')
                continue
            triangles = load_fr3d_triangles(path)
            render_car(triangles, car_id)
            total += 1
            print(f'  {car_id}: {len(triangles)} tris, {len(VIEWS)} views')

    print(f'\nRendered {total} cars x {len(VIEWS)} views to {OUT_DIR}')


if __name__ == '__main__':
    main()
