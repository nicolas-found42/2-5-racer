#!/usr/bin/env python3
"""Render imported voxel car data to PNG images for visual inspection.

Reads js/cars_imported.js, decodes the RLE voxel data, and renders
isometric views of each car to PNG files in a temp directory.
"""

import json
import re
import struct
import zlib
import sys
from pathlib import Path

RACER_ROOT = Path(__file__).parent.parent
OUT_DIR = Path('/tmp/voxel_preview')


def parse_cars_imported():
    """Parse js/cars_imported.js to extract car voxel data."""
    text = (RACER_ROOT / 'js/cars_imported.js').read_text()
    cars = {}
    # Match IMPORTED_CARS['id'] = { sx: N, sy: N, sz: N, palette: [...], data: [...] };
    pattern = re.compile(
        r"IMPORTED_CARS\['([^']+)'\]\s*=\s*\{\s*"
        r"sx:\s*(\d+),\s*sy:\s*(\d+),\s*sz:\s*(\d+),\s*"
        r"palette:\s*\[([^\]]+)\],\s*"
        r"data:\s*\[([^\]]+)\],?\s*\};",
        re.DOTALL
    )
    for m in pattern.finditer(text):
        car_id = m.group(1)
        sx, sy, sz = int(m.group(2)), int(m.group(3)), int(m.group(4))
        palette = [int(c, 16) for c in re.findall(r'0x([0-9a-fA-F]{6})', m.group(5))]
        data = [int(v) for v in m.group(6).split(',') if v.strip()]
        cars[car_id] = {'sx': sx, 'sy': sy, 'sz': sz, 'palette': palette, 'data': data}
    return cars


def decode_rle(data, sx, sy, sz):
    """Decode RLE data into a 3D grid of (flag, color_idx)."""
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


def render_car_iso(car, palette, flags, colors, scale=4):
    """Render an isometric view of the car to an RGB pixel buffer."""
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    # Isometric projection: rotate 45 deg around Z, then tilt
    # Screen X = (x - y) * cos(30), Screen Y = (x + y) * sin(30) - z
    import math
    cos30 = math.cos(math.radians(30))
    sin30 = math.sin(math.radians(30))
    
    # Compute bounds
    points = []
    for z in range(sz):
        for y in range(sy):
            for x in range(sx):
                idx = x + sx * (y + sy * z)
                if flags[idx] > 0:
                    px = (x - y) * cos30
                    py = (x + y) * sin30 - z
                    points.append((px, py, x, y, z, idx))
    
    if not points:
        return None, 0, 0
    
    min_px = min(p[0] for p in points)
    max_px = max(p[0] for p in points)
    min_py = min(p[1] for p in points)
    max_py = max(p[1] for p in points)
    
    W = int((max_px - min_px + 3) * scale)
    H = int((max_py - min_py + 3) * scale)
    img = [[(30, 30, 40) for _ in range(W)] for _ in range(H)]
    
    # Draw back-to-front (painter's algorithm)
    points.sort(key=lambda p: p[1])  # sort by screen Y
    
    for px, py, x, y, z, idx in points:
        color_idx = colors[idx]
        if color_idx >= len(palette):
            color_idx = 0
        c = palette[color_idx]
        r = (c >> 16) & 255
        g = (c >> 8) & 255
        b = c & 255
        flag = flags[idx]
        
        # Simple shading based on flag
        if flag == 2:  # emissive
            r, g, b = min(255, r + 40), min(255, g + 40), min(255, b + 40)
        elif flag == 3:  # flat (windows)
            r, g, b = int(r * 0.7), int(g * 0.7), int(b * 0.9)
        else:
            # Shade by height (higher = brighter)
            shade = 0.6 + 0.4 * (z / max(1, sz - 1))
            r, g, b = int(r * shade), int(g * shade), int(b * shade)
        
        sx_px = int((px - min_px + 1) * scale)
        sy_px = int((py - min_py + 1) * scale)
        for dx in range(scale):
            for dy in range(scale):
                if 0 <= sx_px + dx < W and 0 <= sy_px + dy < H:
                    img[sy_px + dy][sx_px + dx] = (r, g, b)
    
    return img, W, H


def render_car_side(car, palette, flags, colors, scale=4):
    """Render a side view (looking down -Y axis) of the car."""
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    W = sx * scale
    H = sz * scale
    img = [[(30, 30, 40) for _ in range(W)] for _ in range(H)]
    
    # Find the front-most y slice for each (x, z)
    for z in range(sz):
        for x in range(sx):
            # Find topmost visible voxel from the side
            for y in range(sy):
                idx = x + sx * (y + sy * z)
                if flags[idx] > 0:
                    color_idx = colors[idx]
                    if color_idx >= len(palette):
                        color_idx = 0
                    c = palette[color_idx]
                    r = (c >> 16) & 255
                    g = (c >> 8) & 255
                    b = c & 255
                    flag = flags[idx]
                    if flag == 2:
                        r, g, b = min(255, r + 40), min(255, g + 40), min(255, b + 40)
                    elif flag == 3:
                        r, g, b = int(r * 0.7), int(g * 0.7), int(b * 0.9)
                    # Draw from top of image (z=sz-1 at top)
                    py = (sz - 1 - z) * scale
                    px = x * scale
                    for dx in range(scale):
                        for dy in range(scale):
                            if 0 <= px + dx < W and 0 <= py + dy < H:
                                img[py + dy][px + dx] = (r, g, b)
                    break  # only draw front-most
    
    return img, W, H


def render_car_top(car, palette, flags, colors, scale=4):
    """Render a top-down view of the car."""
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    W = sx * scale
    H = sy * scale
    img = [[(30, 30, 40) for _ in range(W)] for _ in range(H)]
    
    for y in range(sy):
        for x in range(sx):
            # Find topmost voxel
            for z in range(sz - 1, -1, -1):
                idx = x + sx * (y + sy * z)
                if flags[idx] > 0:
                    color_idx = colors[idx]
                    if color_idx >= len(palette):
                        color_idx = 0
                    c = palette[color_idx]
                    r = (c >> 16) & 255
                    g = (c >> 8) & 255
                    b = c & 255
                    px = x * scale
                    py = y * scale
                    for dx in range(scale):
                        for dy in range(scale):
                            if 0 <= px + dx < W and 0 <= py + dy < H:
                                img[py + dy][px + dx] = (r, g, b)
                    break
    
    return img, W, H


def save_png(img, W, H, path):
    """Save an RGB pixel buffer as PNG."""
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
    print(f'Found {len(cars)} cars')
    
    # Render a few representative cars
    targets = ['49_coupe', 'ford_gt', 'cobra', 'focus_wrc', 'f150', 'mc3_350z_04', 'aa7r', 'ac__0014']
    
    for car_id in targets:
        if car_id not in cars:
            print(f'  {car_id}: not found')
            continue
        car = cars[car_id]
        flags, colors = decode_rle(car['data'], car['sx'], car['sy'], car['sz'])
        solid = sum(1 for f in flags if f > 0)
        print(f'  {car_id}: {car["sx"]}x{car["sy"]}x{car["sz"]}, {solid} voxels, {len(car["palette"])} colors')
        
        # Side view
        img, W, H = render_car_side(car, car['palette'], flags, colors, scale=6)
        save_png(img, W, H, OUT_DIR / f'{car_id}_side.png')
        
        # Top view
        img, W, H = render_car_top(car, car['palette'], flags, colors, scale=6)
        save_png(img, W, H, OUT_DIR / f'{car_id}_top.png')
        
        # Iso view
        img, W, H = render_car_iso(car, car['palette'], flags, colors, scale=6)
        if img:
            save_png(img, W, H, OUT_DIR / f'{car_id}_iso.png')
    
    print(f'\nRendered to {OUT_DIR}')


if __name__ == '__main__':
    main()
