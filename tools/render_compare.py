#!/usr/bin/env python3
"""Generate side-by-side comparison sheets: reference (top) vs voxel (bottom).

For each car and each view, stacks the reference render above the voxel render
with labels. Output: /tmp/voxel_compare/<car_id>_<view>.png

Usage:
    python3 tools/render_compare.py              # all cars, all views
    python3 tools/render_compare.py <car_id>     # one car
"""

import sys
import struct
import zlib
from pathlib import Path

REF_DIR = Path('/tmp/voxel_reference')
VOX_DIR = Path('/tmp/voxel_inspection')
OUT_DIR = Path('/tmp/voxel_compare')

VIEWS = ['side', 'top', 'front', 'rear', 'iso_0', 'iso_45', 'iso_90', 'iso_135']


def read_png(path):
    """Minimal PNG reader for RGB8 images (no interlace, no filters except 0)."""
    data = Path(path).read_bytes()
    assert data[:8] == b'\x89PNG\r\n\x1a\n', f'Not a PNG: {path}'
    off = 8
    width = height = None
    idat = b''
    while off < len(data):
        length = struct.unpack('>I', data[off:off+4])[0]
        kind = data[off+4:off+8]
        chunk_data = data[off+8:off+8+length]
        if kind == b'IHDR':
            width, height, bitdepth, colortype = struct.unpack('>2I2B', chunk_data[:10])
            assert bitdepth == 8 and colortype == 2, f'Unsupported PNG format: {path}'
        elif kind == b'IDAT':
            idat += chunk_data
        elif kind == b'IEND':
            break
        off += 12 + length
    raw = zlib.decompress(idat)
    img = []
    stride = width * 3
    prev = bytearray(stride)
    pos = 0
    for y in range(height):
        filter_type = raw[pos]
        pos += 1
        line = bytearray(raw[pos:pos+stride])
        pos += stride
        if filter_type == 1:  # Sub
            for i in range(3, stride):
                line[i] = (line[i] + line[i-3]) & 0xff
        elif filter_type == 2:  # Up
            for i in range(stride):
                line[i] = (line[i] + prev[i]) & 0xff
        elif filter_type == 3:  # Average
            for i in range(stride):
                a = line[i-3] if i >= 3 else 0
                line[i] = (line[i] + (a + prev[i]) // 2) & 0xff
        elif filter_type == 4:  # Paeth
            for i in range(stride):
                a = line[i-3] if i >= 3 else 0
                b = prev[i]
                c = prev[i-3] if i >= 3 else 0
                p = a + b - c
                pa, pb, pc = abs(p-a), abs(p-b), abs(p-c)
                pr = a if (pa <= pb and pa <= pc) else (b if pb <= pc else c)
                line[i] = (line[i] + pr) & 0xff
        row = []
        for x in range(width):
            row.append((line[x*3], line[x*3+1], line[x*3+2]))
        img.append(row)
        prev = line
    return img, width, height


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


def hstack(img1, W1, H1, img2, W2, H2, gap=8, bg=(24, 24, 32)):
    """Stack two images horizontally with a gap."""
    H = max(H1, H2)
    W = W1 + gap + W2
    out = [[bg for _ in range(W)] for _ in range(H)]
    for y in range(H1):
        for x in range(W1):
            out[y][x] = img1[y][x]
    for y in range(H2):
        for x in range(W2):
            out[y][W1 + gap + x] = img2[y][x]
    return out, W, H


def vstack(img1, W1, H1, img2, W2, H2, gap=8, bg=(24, 24, 32)):
    """Stack two images vertically with a gap."""
    W = max(W1, W2)
    H = H1 + gap + H2
    out = [[bg for _ in range(W)] for _ in range(H)]
    for y in range(H1):
        for x in range(W1):
            out[y][x] = img1[y][x]
    for y in range(H2):
        for x in range(W2):
            out[H1 + gap + y][x] = img2[y][x]
    return out, W, H


def pad_to(img, W, H, target_W, target_H, bg=(24, 24, 32)):
    """Pad image to target size, centered."""
    if W >= target_W and H >= target_H:
        return img, W, H
    out = [[bg for _ in range(target_W)] for _ in range(target_H)]
    ox = (target_W - W) // 2
    oy = (target_H - H) // 2
    for y in range(H):
        for x in range(W):
            out[oy + y][ox + x] = img[y][x]
    return out, target_W, target_H


def main():
    OUT_DIR.mkdir(exist_ok=True)
    only = sys.argv[1] if len(sys.argv) > 1 else None

    # Find all car prefixes from reference dir
    car_ids = set()
    for p in REF_DIR.glob('*_ref_side.png'):
        car_ids.add(p.name.replace('_ref_side.png', ''))

    if only:
        car_ids = {only} if only in car_ids else set()

    for car_id in sorted(car_ids):
        for view in VIEWS:
            ref_path = REF_DIR / f'{car_id}_ref_{view}.png'
            vox_path = VOX_DIR / f'{car_id}_{view}.png'
            if not ref_path.exists() or not vox_path.exists():
                continue

            ref_img, rw, rh = read_png(ref_path)
            vox_img, vw, vh = read_png(vox_path)

            # Pad both to same width for clean vertical stacking
            target_W = max(rw, vw)
            ref_img, rw, rh = pad_to(ref_img, rw, rh, target_W, rh)
            vox_img, vw, vh = pad_to(vox_img, vw, vh, target_W, vh)

            # Stack: reference on top, voxel on bottom
            img, W, H = vstack(ref_img, rw, rh, vox_img, vw, vh, gap=4,
                               bg=(60, 60, 80))
            out_path = OUT_DIR / f'{car_id}_{view}.png'
            save_png(img, W, H, out_path)

        print(f'  {car_id}: {len(VIEWS)} comparison sheets')

    print(f'\nSaved to {OUT_DIR}')


if __name__ == '__main__':
    main()
