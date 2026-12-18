#!/usr/bin/env python3
"""Render voxel cars the same way the game does — sprite stack from angled view.

Mimics js/12_stack.js drawStackLive(): each z-slice is drawn as a rotated,
vertically-squashed (SQ=0.72) image, stacked 1px per z-level.
"""

import sys
import struct
import zlib
import re
import math
from pathlib import Path

RACER_ROOT = Path(__file__).parent.parent
OUT_DIR = Path('/tmp/voxel_gamerview')
SQ = 0.72  # camera tilt squash factor


def parse_cars_imported():
    text = (RACER_ROOT / 'js' / 'cars_imported.js').read_text()
    cars = {}
    pattern = re.compile(
        r"IMPORTED_CARS\['([^']+)'\]\s*=\s*\{\s*"
        r"sx:\s*(\d+),\s*sy:\s*(\d+),\s*sz:\s*(\d+),\s*"
        r"palette:\s*\[([^\]]+)\],\s*"
        r"body:\s*\[([^\]]*)\],\s*"
        r"acc:\s*\[([^\]]*)\],\s*"
        r"data:\s*\[([^\]]+)\],?\s*\};",
        re.DOTALL
    )
    for m in pattern.finditer(text):
        car_id = m.group(1)
        sx, sy, sz = int(m.group(2)), int(m.group(3)), int(m.group(4))
        palette = [int(c, 16) for c in re.findall(r'0x([0-9a-fA-F]{6})', m.group(5))]
        body = [int(v) for v in m.group(6).split(',') if v.strip()]
        acc = [int(v) for v in m.group(7).split(',') if v.strip()]
        data = [int(v) for v in m.group(8).split(',') if v.strip()]
        cars[car_id] = {
            'sx': sx, 'sy': sy, 'sz': sz,
            'palette': palette, 'body': body, 'acc': acc, 'data': data,
        }
    return cars


def decode_rle(data, sx, sy, sz):
    total = sx * sy * sz
    flags = [0] * total
    colors = [0] * total
    idx = 0
    i = 0
    while i < len(data) and idx < total:
        flag, color, count = data[i], data[i + 1], data[i + 2]
        for j in range(count):
            if idx + j < total:
                flags[idx + j] = flag
                colors[idx + j] = color
        idx += count
        i += 3
    return flags, colors


def get_voxel_color(palette, flags, colors, x, y, z, sx, sy, sz):
    """Get the shaded color for a voxel, mimicking Vox.toModel() shading."""
    if not (0 <= x < sx and 0 <= y < sy and 0 <= z < sz):
        return None
    idx = x + sx * (y + sy * z)
    if flags[idx] == 0:
        return None
    ci = colors[idx] % len(palette)
    c = palette[ci]
    r, g, b = (c >> 16) & 255, (c >> 8) & 255, c & 255
    fl = flags[idx]

    if fl == 2:  # emissive — no shading
        return (r, g, b)

    # Check if top face is exposed
    up = (z + 1 >= sz) or (flags[x + sx * (y + sy * (z + 1))] == 0)

    # Check side exposures
    nx = 0
    ny = 0
    if x > 0 and flags[(x - 1) + sx * (y + sy * z)] == 0:
        nx -= 1
    if x < sx - 1 and flags[(x + 1) + sx * (y + sy * z)] == 0:
        nx += 1
    if y > 0 and flags[x + sx * ((y - 1) + sy * z)] == 0:
        ny -= 1
    if y < sy - 1 and flags[x + sx * ((y + 1) + sy * z)] == 0:
        ny += 1

    if up:
        f = 1.0
        # Contact shadow from taller neighbors
        tall = 0
        if z + 1 < sz:
            if x > 0 and flags[(x - 1) + sx * (y + sy * (z + 1))] > 0:
                tall += 1
            if x < sx - 1 and flags[(x + 1) + sx * (y + sy * (z + 1))] > 0:
                tall += 1
            if y > 0 and flags[x + sx * ((y - 1) + sy * (z + 1))] > 0:
                tall += 1
            if y < sy - 1 and flags[x + sx * ((y + 1) + sy * (z + 1))] > 0:
                tall += 1
        if tall:
            f = 0.86
        if fl != 3 and (nx or ny):
            l = math.hypot(nx, ny) or 1
            lx, ly = -0.55, -0.83
            f += 0.07 * (nx * lx + ny * ly) / l
    elif fl == 3:  # flat (windows)
        f = 0.9
    else:
        l = math.hypot(nx, ny) or 1
        lx, ly = -0.55, -0.83
        f = 0.74 + 0.15 * (nx * lx + ny * ly) / l

    return (max(0, min(255, int(r * f))), max(0, min(255, int(g * f))), max(0, min(255, int(b * f))))


def render_game_view(car, flags, colors, angle_deg=45, scale=2):
    """Render the car as a sprite stack from an angled view, like the game."""
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    palette = car['palette']
    ang = math.radians(angle_deg)
    c = math.cos(ang)
    s = math.sin(ang)

    # Build each z-slice as a 2D image (sx × sy), then stack them
    # The game draws each slice rotated by `ang` and squashed by SQ

    # First, build slice images
    slices = []
    for z in range(sz):
        slice_img = {}
        for y in range(sy):
            for x in range(sx):
                color = get_voxel_color(palette, flags, colors, x, y, z, sx, sy, sz)
                if color:
                    slice_img[(x, y)] = color
        slices.append(slice_img)

    # Compute output canvas size
    # Each slice is sx × sy, rotated by ang, squashed by SQ
    # Stack height is sz pixels
    diag = math.ceil(math.hypot(sx, sy) / 2) + 2
    W = int(2 * diag * scale) + 4
    H = int((2 * diag * SQ + sz) * scale) + 4
    cx = W // 2
    cy = int(H * 0.62)

    img = [[(30, 30, 40) for _ in range(W)] for _ in range(H)]

    # Draw slices from bottom (z=0) to top (z=sz-1)
    for z in range(sz):
        slice_img = slices[z]
        y_offset = cy - z * scale  # each slice is 1px higher (scaled)

        for (x, y), color in slice_img.items():
            # Center the slice
            px = x - sx / 2
            py = y - sy / 2

            # Apply rotation + squash transform (matching canvas setTransform)
            # setTransform(c, s*SQ, -s, c*SQ, ox, oy)
            # new_x = c*px - s*py
            # new_y = s*SQ*px + c*SQ*py
            rx = c * px - s * py
            ry = (s * px + c * py) * SQ

            # Scale and translate to canvas
            canvas_x = int(cx + rx * scale)
            canvas_y = int(y_offset + ry * scale)

            # Draw a scale×scale block
            for dx in range(scale):
                for dy in range(scale):
                    fx = canvas_x + dx
                    fy = canvas_y + dy
                    if 0 <= fx < W and 0 <= fy < H:
                        img[fy][fx] = color

    return img, W, H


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


def main():
    OUT_DIR.mkdir(exist_ok=True)
    cars = parse_cars_imported()
    print(f'Rendering {len(cars)} cars in game view...')

    targets = ['49_coupe', 'ford_gt', 'cobra', 'mc3_vp_belair_57', 'mcla_vp_aud_r8_08',
               'focus_wrc', 'f150', 'gt_simulation_a_a7r', 'mc3_vp_350z_04', 'mcla_vp_vw_golf_83']

    for car_id in targets:
        if car_id not in cars:
            continue
        car = cars[car_id]
        flags, colors = decode_rle(car['data'], car['sx'], car['sy'], car['sz'])

        for angle in [0, 45, 90]:
            img, W, H = render_game_view(car, flags, colors, angle_deg=angle, scale=2)
            save_png(img, W, H, OUT_DIR / f'{car_id}_game_{angle}deg.png')

        print(f'  {car_id}: {car["sx"]}x{car["sy"]}x{car["sz"]} rendered at 0/45/90 deg')

    print(f'\nSaved to {OUT_DIR}')


if __name__ == '__main__':
    main()
