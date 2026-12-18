#!/usr/bin/env python3
"""Feedback loop: import cars, render previews, report metrics.

Usage: python3 tools/feedback_loop.py [--cars N]

Renders side/top/iso views of each car and reports:
- Wheel presence (voxels in wheel pivot regions)
- Color distribution (body color dominance)
- Hole count (empty voxels surrounded by solid)
- Noise metric (color variance within local neighborhoods)
"""

import sys
import struct
import zlib
import re
import math
from pathlib import Path
from collections import Counter

sys.path.insert(0, str(Path(__file__).parent))

RACER_ROOT = Path(__file__).parent.parent
OUT_DIR = Path('/tmp/voxel_feedback')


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


def grid_index(x, y, z, sx, sy):
    return x + sx * (y + sy * z)


def analyze_car(car_id, car):
    """Analyze a car for visual quality metrics."""
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    palette = car['palette']
    flags, colors = decode_rle(car['data'], sx, sy, sz)

    solid = sum(1 for f in flags if f > 0)

    # 1. Hole count: empty voxels with 5+ solid neighbors
    holes = 0
    for z in range(1, sz - 1):
        for y in range(1, sy - 1):
            for x in range(1, sx - 1):
                idx = grid_index(x, y, z, sx, sy)
                if flags[idx] > 0:
                    continue
                neighbors = 0
                for dx, dy, dz in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]:
                    if flags[grid_index(x+dx, y+dy, z+dz, sx, sy)] > 0:
                        neighbors += 1
                if neighbors >= 5:
                    holes += 1

    # 2. Wheel presence: check bottom 30% of Z for voxel clusters at 4 corners
    wheel_z_max = int(sz * 0.35)
    wheel_regions = {
        'FL': (sx // 4, sx // 2, 0, sy // 3),
        'FR': (sx // 4, sx // 2, 2 * sy // 3, sy),
        'RL': (0, sx // 4, 0, sy // 3),
        'RR': (0, sx // 4, 2 * sy // 3, sy),
    }
    # Actually wheels are at front/rear on X axis, left/right on Y
    # Front = high X, Rear = low X
    wheel_regions = {
        'front-left': (3 * sx // 4, sx, 0, sy // 3),
        'front-right': (3 * sx // 4, sx, 2 * sy // 3, sy),
        'rear-left': (0, sx // 4, 0, sy // 3),
        'rear-right': (0, sx // 4, 2 * sy // 3, sy),
    }
    wheel_counts = {}
    for name, (x0, x1, y0, y1) in wheel_regions.items():
        count = 0
        for z in range(wheel_z_max):
            for y in range(y0, y1):
                for x in range(x0, x1):
                    if flags[grid_index(x, y, z, sx, sy)] > 0:
                        count += 1
        wheel_counts[name] = count

    # 3. Color distribution: body color dominance
    body_set = set(car['body'])
    body_voxels = sum(1 for i in range(len(flags)) if flags[i] > 0 and colors[i] in body_set)
    body_pct = 100.0 * body_voxels / max(1, solid)

    # 4. Noise metric: average color distance between adjacent solid voxels
    total_dist = 0
    comparisons = 0
    for z in range(sz):
        for y in range(sy - 1):
            for x in range(sx - 1):
                idx = grid_index(x, y, z, sx, sy)
                if flags[idx] == 0:
                    continue
                # Right neighbor
                r_idx = grid_index(x + 1, y, z, sx, sy)
                if flags[r_idx] > 0:
                    c1 = palette[colors[idx] % len(palette)]
                    c2 = palette[colors[r_idx] % len(palette)]
                    d = abs((c1 >> 16 & 255) - (c2 >> 16 & 255))
                    d += abs((c1 >> 8 & 255) - (c2 >> 8 & 255))
                    d += abs((c1 & 255) - (c2 & 255))
                    total_dist += d
                    comparisons += 1
    avg_noise = total_dist / max(1, comparisons)

    # 5. White patch count: very bright voxels on the body
    white_patches = 0
    for i in range(len(flags)):
        if flags[i] == 0:
            continue
        c = palette[colors[i] % len(palette)]
        r, g, b = (c >> 16) & 255, (c >> 8) & 255, c & 255
        if r > 200 and g > 200 and b > 200:
            white_patches += 1

    return {
        'solid': solid,
        'holes': holes,
        'wheel_counts': wheel_counts,
        'body_pct': body_pct,
        'avg_noise': avg_noise,
        'white_patches': white_patches,
        'palette_size': len(palette),
    }


def render_side(car, flags, colors, scale=4):
    sx, sy, sz = car['sx'], car['sy'], car['sz']
    palette = car['palette']
    W, H = sx * scale, sz * scale
    img = [[(30, 30, 40) for _ in range(W)] for _ in range(H)]
    for z in range(sz):
        for x in range(sx):
            for y in range(sy):
                idx = grid_index(x, y, z, sx, sy)
                if flags[idx] > 0:
                    ci = colors[idx] % len(palette)
                    c = palette[ci]
                    r, g, b = (c >> 16) & 255, (c >> 8) & 255, c & 255
                    fl = flags[idx]
                    if fl == 2:
                        r, g, b = min(255, r + 40), min(255, g + 40), min(255, b + 40)
                    elif fl == 3:
                        r, g, b = int(r * 0.7), int(g * 0.7), int(b * 0.9)
                    py = (sz - 1 - z) * scale
                    px = x * scale
                    for dx in range(scale):
                        for dy in range(scale):
                            if 0 <= px + dx < W and 0 <= py + dy < H:
                                img[py + dy][px + dx] = (r, g, b)
                    break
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
    print(f'Analyzing {len(cars)} cars...\n')

    results = []
    for car_id, car in sorted(cars.items()):
        flags, colors = decode_rle(car['data'], car['sx'], car['sy'], car['sz'])
        metrics = analyze_car(car_id, car)
        results.append((car_id, metrics))

        # Render side view
        img, W, H = render_side(car, flags, colors)
        save_png(img, W, H, OUT_DIR / f'{car_id}_side.png')

        wc = metrics['wheel_counts']
        wheel_total = sum(wc.values())
        print(f'{car_id}:')
        print(f'  solid={metrics["solid"]}, holes={metrics["holes"]}, '
              f'body={metrics["body_pct"]:.0f}%, noise={metrics["avg_noise"]:.0f}, '
              f'white={metrics["white_patches"]}, palette={metrics["palette_size"]}')
        print(f'  wheels: FL={wc["front-left"]}, FR={wc["front-right"]}, '
              f'RL={wc["rear-left"]}, RR={wc["rear-right"]} (total={wheel_total})')

        # Flag issues
        issues = []
        if metrics['holes'] > 50:
            issues.append(f'HOLES({metrics["holes"]})')
        if wheel_total < 100:
            issues.append(f'NO_WHEELS({wheel_total})')
        if metrics['avg_noise'] > 80:
            issues.append(f'NOISY({metrics["avg_noise"]:.0f})')
        if metrics['white_patches'] > metrics['solid'] * 0.1:
            issues.append(f'WHITE_PATCHES({metrics["white_patches"]})')
        if metrics['body_pct'] < 20:
            issues.append(f'LOW_BODY({metrics["body_pct"]:.0f}%)')
        if issues:
            print(f'  ISSUES: {", ".join(issues)}')
        print()

    # Summary
    print('=== SUMMARY ===')
    total_holes = sum(m['holes'] for _, m in results)
    total_white = sum(m['white_patches'] for _, m in results)
    avg_noise = sum(m['avg_noise'] for _, m in results) / len(results)
    cars_no_wheels = sum(1 for _, m in results if sum(m['wheel_counts'].values()) < 100)
    print(f'Total holes: {total_holes}')
    print(f'Total white patches: {total_white}')
    print(f'Average noise: {avg_noise:.0f}')
    print(f'Cars with no wheels: {cars_no_wheels}/{len(results)}')
    print(f'Rendered previews: {OUT_DIR}')


if __name__ == '__main__':
    main()
