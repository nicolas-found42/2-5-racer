#!/usr/bin/env python3
"""Render ALL cars from ALL angles for adversarial visual inspection.

Views match the reference renderer (tools/render_reference.py):
  side, top, front, rear (orthographic)
  iso_0, iso_45, iso_90, iso_135 (game-style sprite projection)

Outputs to /tmp/voxel_inspection/ at 4x scale for detail.
"""

import sys
import struct
import zlib
import re
import math
from pathlib import Path

RACER_ROOT = Path(__file__).parent.parent
OUT_DIR = Path('/tmp/voxel_inspection')
SQ = 0.72
SCALE = 4

sys.path.insert(0, str(Path(__file__).parent))
from render_game_view import parse_cars_imported, decode_rle, get_voxel_color, save_png


def get_flat_color(palette, flags, colors, x, y, z, sx, sy, sz):
    """Get the raw palette color without game shading — for accurate
    comparison with reference renders."""
    if not (0 <= x < sx and 0 <= y < sy and 0 <= z < sz):
        return None
    idx = x + sx * (y + sy * z)
    if flags[idx] == 0:
        return None
    ci = colors[idx] % len(palette)
    c = palette[ci]
    return ((c >> 16) & 255, (c >> 8) & 255, c & 255)


def render_ortho_side(car, flags, colors, scale=SCALE):
    """Orthographic side view. Camera at -Y looking +Y. X=forward (right), Z=up."""
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    palette = car['palette']
    W, H = sx * scale, sz * scale
    img = [[(24, 24, 32) for _ in range(W)] for _ in range(H)]
    for z in range(sz):
        for x in range(sx):
            # Find frontmost solid voxel along Y (lowest y = closest to -Y camera)
            for y in range(sy):
                idx = x + sx * (y + sy * z)
                if flags[idx] > 0:
                    color = get_flat_color(palette, flags, colors, x, y, z, sx, sy, sz)
                    if color:
                        py = (sz - 1 - z) * scale
                        px = x * scale
                        for dx in range(scale):
                            for dy in range(scale):
                                if 0 <= px+dx < W and 0 <= py+dy < H:
                                    img[py+dy][px+dx] = color
                    break
    return img, W, H


def render_ortho_top(car, flags, colors, scale=SCALE):
    """Orthographic top view. Camera at +Z looking down. X=forward (right), Y=across (down)."""
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    palette = car['palette']
    W, H = sx * scale, sy * scale
    img = [[(24, 24, 32) for _ in range(W)] for _ in range(H)]
    for y in range(sy):
        for x in range(sx):
            for z in range(sz - 1, -1, -1):
                idx = x + sx * (y + sy * z)
                if flags[idx] > 0:
                    color = get_flat_color(palette, flags, colors, x, y, z, sx, sy, sz)
                    if color:
                        py = y * scale
                        px = x * scale
                        for dx in range(scale):
                            for dy in range(scale):
                                if 0 <= px+dx < W and 0 <= py+dy < H:
                                    img[py+dy][px+dx] = color
                    break
    return img, W, H


def render_ortho_front(car, flags, colors, scale=SCALE):
    """Orthographic front view. Camera at +X looking -X. Y=across (right), Z=up."""
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    palette = car['palette']
    W, H = sy * scale, sz * scale
    img = [[(24, 24, 32) for _ in range(W)] for _ in range(H)]
    for z in range(sz):
        for y in range(sy):
            for x in range(sx - 1, -1, -1):
                idx = x + sx * (y + sy * z)
                if flags[idx] > 0:
                    color = get_flat_color(palette, flags, colors, x, y, z, sx, sy, sz)
                    if color:
                        py = (sz - 1 - z) * scale
                        px = y * scale
                        for dx in range(scale):
                            for dy in range(scale):
                                if 0 <= px+dx < W and 0 <= py+dy < H:
                                    img[py+dy][px+dx] = color
                    break
    return img, W, H


def render_ortho_rear(car, flags, colors, scale=SCALE):
    """Orthographic rear view. Camera at -X looking +X. Y=across (left), Z=up."""
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    palette = car['palette']
    W, H = sy * scale, sz * scale
    img = [[(24, 24, 32) for _ in range(W)] for _ in range(H)]
    for z in range(sz):
        for y in range(sy):
            for x in range(sx):
                idx = x + sx * (y + sy * z)
                if flags[idx] > 0:
                    color = get_flat_color(palette, flags, colors, x, y, z, sx, sy, sz)
                    if color:
                        py = (sz - 1 - z) * scale
                        px = (sy - 1 - y) * scale
                        for dx in range(scale):
                            for dy in range(scale):
                                if 0 <= px+dx < W and 0 <= py+dy < H:
                                    img[py+dy][px+dx] = color
                    break
    return img, W, H


def render_game_angle(car, flags, colors, angle_deg, scale=3):
    """Render sprite-stack game view at given angle (matches reference iso views)."""
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    palette = car['palette']
    ang = math.radians(angle_deg)
    c = math.cos(ang)
    s = math.sin(ang)

    slices = []
    for z in range(sz):
        slice_img = {}
        for y in range(sy):
            for x in range(sx):
                color = get_flat_color(palette, flags, colors, x, y, z, sx, sy, sz)
                if color:
                    slice_img[(x, y)] = color
        slices.append(slice_img)

    diag = math.ceil(math.hypot(sx, sy) / 2) + 2
    W = int(2 * diag * scale) + 4
    H = int((2 * diag * SQ + sz) * scale) + 4
    cx = W // 2
    cy = int(H * 0.62)

    img = [[(24, 24, 32) for _ in range(W)] for _ in range(H)]

    for z in range(sz):
        slice_img = slices[z]
        y_offset = cy - z * scale
        for (x, y), color in slice_img.items():
            px = x - sx / 2
            py = y - sy / 2
            rx = c * px - s * py
            ry = (s * px + c * py) * SQ
            canvas_x = int(cx + rx * scale)
            canvas_y = int(y_offset + ry * scale)
            for dx in range(scale):
                for dy in range(scale):
                    fx = canvas_x + dx
                    fy = canvas_y + dy
                    if 0 <= fx < W and 0 <= fy < H:
                        img[fy][fx] = color

    return img, W, H


def main():
    OUT_DIR.mkdir(exist_ok=True)
    cars = parse_cars_imported()
    print(f'Rendering {len(cars)} cars for inspection (scale={SCALE})...')

    only = sys.argv[1] if len(sys.argv) > 1 else None

    for car_id in sorted(cars.keys()):
        if only and car_id != only:
            continue
        car = cars[car_id]
        flags, colors = decode_rle(car['data'], car['sx'], car['sy'], car['sz'])

        img, W, H = render_ortho_side(car, flags, colors)
        save_png(img, W, H, OUT_DIR / f'{car_id}_side.png')

        img, W, H = render_ortho_top(car, flags, colors)
        save_png(img, W, H, OUT_DIR / f'{car_id}_top.png')

        img, W, H = render_ortho_front(car, flags, colors)
        save_png(img, W, H, OUT_DIR / f'{car_id}_front.png')

        img, W, H = render_ortho_rear(car, flags, colors)
        save_png(img, W, H, OUT_DIR / f'{car_id}_rear.png')

        # Game views matching reference iso angles
        for angle, name in [(0, 'iso_0'), (45, 'iso_45'), (90, 'iso_90'), (135, 'iso_135')]:
            img, W, H = render_game_angle(car, flags, colors, angle)
            save_png(img, W, H, OUT_DIR / f'{car_id}_{name}.png')

        print(f'  {car_id}: {car["sx"]}x{car["sy"]}x{car["sz"]} — 8 views')

    print(f'\nSaved to {OUT_DIR}')


if __name__ == '__main__':
    main()
