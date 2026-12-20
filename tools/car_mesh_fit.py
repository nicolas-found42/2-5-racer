"""Wheel measurements taken from each car's triangle mesh.

car_fit.py reads only the voxel cells, which blur the wheels into the body. Rims, tyres, brake
calipers, ride height and wheel offset need the real wheel, so this module decodes the CAR3
triangles and measures, per axle: the tyre centre and radius, the stock rim radius, the outer and
inner tyre faces (as distances from the car's centre line) and the gap between the tyre top and the
wheel arch. Values that cannot be measured fall back to the voxel estimate, so every car with
wheels gets a complete record.
"""
import gzip
import struct

import numpy as np

# Sixteen numbers per car: rear axle then front axle, each
# [centre x, centre z, tyre radius, rim radius, outer face, inner face, arch gap, lateral centre].
FIELDS = 8
DARK = 75.0


def decode(path):
    """Positions, triangle indices, per-triangle colour and flags of a CAR3 mesh."""
    data = gzip.decompress(path.read_bytes())
    if data[:4] != b'CAR3':
        raise ValueError(f'{path.name}: not a CAR3 mesh')
    count, length, _opaque, _shadow = struct.unpack('<IIII', data[4:20])
    raw = np.frombuffer(data, dtype=np.uint8)
    p = 20
    planes = [raw[p + k * length:p + (k + 1) * length].astype(np.uint32) for k in range(4)]
    delta = planes[0] | planes[1] << 8 | planes[2] << 16 | planes[3] << 24
    zigzag = (delta >> 1).astype(np.int64) ^ -(delta & 1).astype(np.int64)
    tri = np.cumsum(zigzag).reshape(-1, 3)
    q = p + length * 4
    attrs = np.stack([np.cumsum(raw[q + j * count:q + (j + 1) * count].astype(np.int64)) % 256 for j in range(18)], 1)
    xyz = (attrs[:, 0:6:2] + attrs[:, 1:6:2] * 256) / 128.0
    uv = (attrs[:, 6:10:2] + attrs[:, 7:10:2] * 256) / 64.0
    rgb = attrs[:, 10:13].astype(np.float64)
    flags = attrs[:, 14]
    q += 18 * count
    palette = raw[q:q + 1024].reshape(256, 4).astype(np.float64)
    atlas = raw[q + 1024:q + 1024 + 1024 * 1024].reshape(1024, 1024)
    first = tri[:, 0]
    mode = flags[first] & 127
    centre_uv = uv[tri].mean(1)
    u = centre_uv[:, 0].astype(np.int64) & 1023
    v = centre_uv[:, 1].astype(np.int64) & 1023
    texel = palette[atlas[v, u]][:, :3]
    textured = (mode != 0) & (mode != 127)
    colour = np.where(textured[:, None], rgb[tri].mean(1) * texel / 255.0, rgb[tri].mean(1))
    return xyz, tri, colour, flags[first]


def _fallback(fit, x):
    r = fit['r']
    out = max(4.0, fit['hw'] - 1.0)
    return [x, r, r, round(r * 0.62, 1), out, max(2.0, out - 0.55 * r), 1.5, fit['yc'] + 0.5]


def _side(xyz, tri, centre, lum, plain, sel, wx, r0):
    """One wheel seen from one side: centre, radius, faces and rim, or None."""
    near = sel & (np.abs(centre[:, 0] - wx) < r0 * 1.25) & (centre[:, 2] < r0 * 2.4)
    dark = near & (lum < DARK) & plain
    if dark.sum() < 3:
        return None
    pts = xyz[tri[dark]].reshape(-1, 3)
    z0, z1 = np.percentile(pts[:, 2], [1, 99])
    r = (z1 - z0) / 2
    cz = (z0 + z1) / 2
    xs = pts[:, 0][np.abs(pts[:, 2] - cz) < r * 0.3]
    cx = (np.percentile(xs, 2) + np.percentile(xs, 98)) / 2 if len(xs) > 3 else wx
    return cx, cz, r, pts


def measure(path, fit):
    """The wheel record for one car, or [] for bikes."""
    if fit['body'] == 'bike':
        return []
    xyz, tri, colour, flags = decode(path)
    centre = xyz[tri].mean(1)
    lum = colour @ np.array([0.3, 0.59, 0.11])
    plain = (flags < 128) & ((flags & 127) != 127)
    yc, hw = fit['yc'], fit['hw']
    out = []
    for wx in (fit['wr'], fit['wf']):
        r0 = fit['r']
        sides = []
        for sign, sel in ((-1, centre[:, 1] < yc - hw * 0.45), (1, centre[:, 1] > yc + hw * 0.45)):
            got = _side(xyz, tri, centre, lum, plain, sel, wx, r0)
            if got is None:
                continue
            cx, cz, r, pts = got
            if not 0.75 * r0 <= r <= 1.35 * r0 or abs(cx - wx) > 0.6 * r0:
                continue
            across = (pts[:, 1] - yc) * sign
            inner = float(np.percentile(across, 3))
            face = float(across.max())
            dist = np.hypot(centre[:, 0] - cx, centre[:, 2] - cz)
            rim_sel = sel & (dist < r * 0.95) & (lum >= DARK) & plain & (np.abs((centre[:, 1] - yc) * sign - face) < r * 0.6)
            rim = float(np.percentile(dist[rim_sel], 97)) if rim_sel.sum() > 3 else r * 0.62
            above = sel & (np.abs(centre[:, 0] - cx) < r * 0.35) & (centre[:, 2] > cz + r + 0.2) & ~((lum < DARK) & plain)
            above &= (centre[:, 1] - yc) * sign > face - 6
            arch = float(centre[above, 2].min()) - cz if above.any() else r + 1.5
            sides.append((r, cx, cz, rim, face, inner, arch - r))
        if not sides:
            out.extend(_fallback(fit, wx))
            continue
        # The smaller tyre wins: a larger reading means the dark mask caught arch liner or shadow.
        r, cx, cz, rim, face, inner, gap = min(sides)
        # Voxel centres and the triangle mesh have different lateral origins.
        # Fit the two exposed faces separately. Include bright lips and tyre lettering,
        # exclude the body above the hub and spurious vertices beyond the tread.
        radial = np.hypot(xyz[:, 0] - cx, xyz[:, 2] - cz)
        ring = (radial > 0.28 * r) & (radial < 1.04 * r) & (xyz[:, 2] < cz + 0.22 * r)
        y = xyz[ring, 1]
        mid = yc + 0.5
        if len(y) >= 8:
            lo, hi = np.percentile(y, [0.5, 99.5])
            if abs((hi + lo) / 2 - mid) < 2 and 0.7 * face < (hi - lo) / 2 < face + 0.25 * r:
                mid = (hi + lo) / 2
                face = (hi - lo) / 2
        rim = min(max(rim, 0.45 * r), 0.9 * r)
        inner = min(max(inner, face - 0.8 * r), face - 0.25 * r)
        gap = min(max(gap, 0.0), 0.8 * r)
        out.extend([cx, cz, r, rim, face, inner, gap, mid])
    return [round(float(v), 1) for v in out]


def problems(cid, fit):
    """Reasons a wheel record would put a rim or tyre in the wrong place."""
    wh = fit.get('wh', [])
    if fit['body'] == 'bike':
        return [] if wh == [] else [f'{cid}: bikes take no wheel record']
    if len(wh) != 2 * FIELDS or not all(np.isfinite(wh)):
        return [f'{cid}: wh must hold {2 * FIELDS} finite values']
    bad = []
    for axle in range(2):
        cx, cz, r, rim, face, inner, gap, mid = wh[axle * FIELDS:(axle + 1) * FIELDS]
        if abs(mid - fit['yc'] - 0.5) > 2.1:
            bad.append(f'{cid}: wheel midpoint far from body centre')
        if not fit['x0'] <= cx <= fit['x1']:
            bad.append(f'{cid}: wheel centre outside the body length')
        if not (3 <= r <= 20 and 0.6 * r <= cz <= 1.5 * r):
            bad.append(f'{cid}: tyre radius or height out of range')
        if not 0.45 * r - 0.1 <= rim <= 0.9 * r + 0.1:
            bad.append(f'{cid}: rim radius out of range')
        if not (0 < inner < face <= fit['hw'] + 6):
            bad.append(f'{cid}: tyre faces out of range')
        if not 0 <= gap <= 0.8 * r + 0.1:
            bad.append(f'{cid}: arch gap out of range')
    if wh[0] >= wh[FIELDS]:
        bad.append(f'{cid}: rear wheel ahead of front wheel')
    return bad
