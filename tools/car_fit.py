"""Measure where cosmetic parts bolt onto each car.

Reads the solid voxel cells stored in every data/cars/*.bin (x length toward the nose, y width,
z up from the ground) and writes csharp/src/Racer.Core/Assets/fit.json. Besides the nose, tail,
hood and deck landmarks it records compact surface profiles: a top height grid (tail to nose,
five lateral stations), front and rear contours at five heights, the body-side width and lower
edge along the sill, the wheel contact patches, the roof trailing edge and a body-style class. car_mesh_fit.py adds the
wheels measured from the triangles: tyre centre and radius, rim radius, tyre faces and arch gap.
CarKit builds spoilers, bumpers, skirts and hoods from these numbers, so adding a car needs no
hand modelling.

    python3 tools/car_fit.py            # rewrite fit.json
    python3 tools/car_fit.py --check    # fail when fit.json is stale or out of range
"""
import json
import math
import struct
import sys
from concurrent.futures import ProcessPoolExecutor
import gzip
from pathlib import Path

import numpy as np

import car_mesh_fit

ROOT = Path(__file__).resolve().parent.parent
CATALOG = ROOT / 'csharp/src/Racer.Core/Assets/catalog.json'
FIT = ROOT / 'csharp/src/Racer.Core/Assets/fit.json'
ATLAS_BYTES = 1024 * 1024
PALETTE_BYTES = 1024
MAX_BYTES = 2 * 1024 * 1024
NX, NY, NZ, NS = 17, 5, 5, 9
YF = (0.0, 0.22, 0.44, 0.66, 0.84)
ZO = (0.0, 4.0, 9.0, 15.0, 22.0)
SLOTS = ['front', 'skirts', 'rear', 'hood', 'spoiler']


def read_cells(path):
    """The shadow voxel cells of a CAR3 file as an (n, 3) array of x, y, z."""
    data = gzip.decompress(path.read_bytes())
    if data[:4] != b'CAR3':
        raise ValueError(f'{path.name}: not a CAR3 mesh')
    count, length, _opaque, shadow = struct.unpack('<IIII', data[4:20])
    start = 20 + length * 4 + count * 18 + PALETTE_BYTES + ATLAS_BYTES
    n = shadow // 3
    lanes = np.frombuffer(data, dtype=np.uint8, count=shadow, offset=start).reshape(3, n)
    return lanes.T.astype(np.int32)


def runs(mask):
    """Start and end index of each stretch of True values."""
    out, begin = [], None
    for i, on in enumerate(mask):
        if on and begin is None:
            begin = i
        elif not on and begin is not None:
            out.append((begin, i - 1))
            begin = None
    if begin is not None:
        out.append((begin, len(mask) - 1))
    return out


def merge(spans, gap):
    merged = []
    for a, b in spans:
        if merged and a - merged[-1][1] <= gap:
            merged[-1] = (merged[-1][0], b)
        else:
            merged.append((a, b))
    return merged


def _fill_rows(grid):
    """Fill NaNs in an (n, m) grid from the nearest valid entry in each row, then each column."""
    grid = np.array(grid, dtype=float)
    n, m = grid.shape
    for i in range(n):
        row = grid[i]
        ok = np.where(np.isfinite(row))[0]
        if len(ok):
            for j in range(m):
                if not np.isfinite(row[j]):
                    row[j] = row[ok[np.argmin(np.abs(ok - j))]]
    for j in range(m):
        col = grid[:, j]
        ok = np.where(np.isfinite(col))[0]
        if len(ok):
            grid[:, j] = np.interp(np.arange(n), ok, col[ok])
        else:
            grid[:, j] = np.nan
    return grid


def _sample_top(xs, side, zs, xc, hw, L):
    wx, wy = max(2.0, L / 64.0), max(1.3, hw * 0.075)
    out = []
    for yf in YF:
        sel = (np.abs(xs - xc) <= wx) & (np.abs(side - yf * hw) <= wy)
        if sel.sum() < 2:
            sel = (np.abs(xs - xc) <= wx * 2.2) & (np.abs(side - yf * hw) <= wy * 1.8)
        if sel.sum() < 1:
            sel = (np.abs(xs - xc) <= wx * 3.5) & (np.abs(side - yf * hw) <= wy * 2.6)
        out.append(float(np.percentile(zs[sel], 80)) if sel.any() else np.nan)
    return out


def _pickup_shape(col, Hc):
    """Open cargo bed: a flat low rear plateau followed by a sharp cab step."""
    n = len(col)
    if n < 24:
        return False
    bed = col[int(0.06 * n):max(int(0.06 * n) + 3, int(0.30 * n))]
    flat = float(np.percentile(bed, 90) - np.percentile(bed, 10))
    if flat > 0.12 * Hc:
        return False
    short, long = max(2, int(0.045 * n)), max(4, int(0.105 * n))
    step = 0.0
    for i in range(int(0.18 * n), int(0.60 * n)):
        before = float(np.median(col[max(0, i - long):i + 1]))
        after = float(np.max(col[i:i + short + 1]))
        step = max(step, after - before)
    bed_z = float(np.median(bed))
    return step > 0.16 * Hc and bed_z < Hc - 0.17 * Hc


def fit_car(cells, category):
    xs, ys, zs = cells[:, 0], cells[:, 1], cells[:, 2]
    x0, x1 = int(xs.min()), int(xs.max())
    ylo, yhi = int(ys.min()), int(ys.max())
    height = int(zs.max())
    yc, half = (ylo + yhi) / 2.0, (yhi - ylo) / 2.0
    length = x1 - x0 + 1
    side = np.abs(ys - yc)

    # Wheel contact patches: the only outer-band cells that touch the ground.
    low_outer = np.full(length, np.inf)
    outer = side >= half * 0.72
    np.minimum.at(low_outer, xs[outer] - x0, zs[outer])
    contacts = [r for r in merge([r for r in runs(low_outer <= 0) if r[1] - r[0] >= 2], 4)]
    wheels = len(contacts) >= 2
    if wheels:
        rear, front = contacts[0], contacts[-1]
        wr = x0 + (rear[0] + rear[1]) / 2.0
        wf = x0 + (front[0] + front[1]) / 2.0
    elif len(contacts) == 1:
        only = x0 + (contacts[0][0] + contacts[0][1]) / 2.0
        if only < x0 + length * 0.5:
            wr, wf = only, only + length * 0.56
        else:
            wr, wf = only - length * 0.56, only
    else:
        wr, wf = x0 + length * 0.21, x0 + length * 0.79
    if not (length * 0.38 <= wf - wr <= length * 0.76):
        wr, wf = x0 + length * 0.21, x0 + length * 0.79
        wheels = False
    radius = float(np.clip(0.075 * length, 7.5, 14.5))

    # Centre-column top profile for landmarks and the body-style class.
    col_top = np.full(length, np.nan)
    centre_band = side <= max(2.0, half * 0.22)
    for x, z in zip(xs[centre_band], zs[centre_band]):
        i = int(x - x0)
        col_top[i] = z if not np.isfinite(col_top[i]) else max(col_top[i], z)
    ok = np.where(np.isfinite(col_top))[0]
    if len(ok):
        raw_top = np.interp(np.arange(length), ok, col_top[ok])
    else:
        raw_top = np.full(length, height * 0.45)
    ker = np.ones(3) / 3.0
    smooth_top = np.convolve(np.pad(raw_top, 1, mode='edge'), ker, 'valid')

    # Top height grid, tail (i=0) to nose (i=NX-1), lateral stations from centre to .84 hw.
    tg = np.full((NX, NY), np.nan)
    for i in range(NX):
        xc = x0 + (x1 - x0) * i / (NX - 1)
        tg[i] = _sample_top(xs, side, zs, xc, half, length)
    tg = _fill_rows(tg)
    for j in range(NY):
        if not np.isfinite(tg[:, j]).any():
            tg[:, j] = height * 0.45
    tg = np.clip(np.round(tg * 2.0) / 2.0, 0.0, float(height))
    centre = tg[:, 0]
    roof_h = float(centre.max()) if len(centre) else float(height)
    roof_h = max(roof_h, 1.0)

    # Roof trailing edge: tail side of the contiguous roofline plateau that contains the peak.
    # (A separate tail-wing or roll-hoop spike must not be mistaken for the roof.)
    threshold = roof_h - max(2.0, 0.12 * roof_h)
    peak_i = int(np.argmax(centre)) if len(centre) else 1
    roof_i = peak_i
    while roof_i > 0 and centre[roof_i - 1] >= threshold:
        roof_i -= 1
    if roof_i == peak_i and roof_i > 0:
        # Isolated peak: step one station toward the tail if it is close to roof height.
        if centre[roof_i - 1] >= roof_h - max(3.0, 0.2 * roof_h):
            roof_i -= 1
    roof_cross = float(roof_i)
    if roof_i > 0 and centre[roof_i - 1] < threshold:
        denom = centre[roof_i] - centre[roof_i - 1]
        if denom > 1e-6:
            roof_cross = roof_i - 1 + (threshold - centre[roof_i - 1]) / denom
    roof_x = float(x0 + (x1 - x0) * roof_cross / (NX - 1))
    roof_rel = (roof_x - x0) / max(1.0, length - 1.0)

    # Motorcycles, trikes and horseless carriages that are filed under car categories are not
    # cars either: they have no usable four-wheel contact patches and a very short footprint.
    non_car = category == 'bike' or (not wheels and length <= 105)
    if non_car:
        body = 'bike'
    elif category == 'truck' and _pickup_shape(smooth_top, roof_h):
        body = 'pickup'
    else:
        body = 'hatch' if roof_rel <= 0.175 else 'trunk'

    # Keep the legacy hood/deck landmark semantics for CarFit's scalar fields.
    def at(p):
        return min(length - 1, max(0, int(round(p * (length - 1)))))

    ref = float(np.median(raw_top[at(0.88):at(0.97) + 1]))
    hood_end = at(0.62)
    for i in range(at(0.9), at(0.6) - 1, -1):
        if raw_top[i] > ref + 0.16 * height:
            hood_end = i
            break
    hood_end = min(max(hood_end, at(0.6)), at(0.82))
    hz = float(np.median(raw_top[hood_end:at(0.95) + 1]))
    tref = float(np.median(raw_top[at(0.03):at(0.10) + 1]))
    deck_end = at(0.3)
    for i in range(at(0.1), at(0.3) + 1):
        if raw_top[i] > tref + 0.16 * height:
            deck_end = i
            break
    deck_end = min(max(deck_end, at(0.14)), at(0.3))
    dz = float(raw_top[at(0.02):at(0.07) + 1].max())

    # Nose contour: x relative to the nose tip at five heights from nose bottom upwards.
    last = xs >= x1 - 3
    nz = float(zs[last].min()) if last.any() else 0.0
    ng = np.full((NZ, NY), np.nan)
    nose_wy = max(1.3, half * 0.075)
    for k, zoff in enumerate(ZO):
        zc = nz + zoff
        for j, yf in enumerate(YF):
            base = (np.abs(side - yf * half) <= nose_wy) & (xs >= x1 - 0.26 * length)
            sel = base & (np.abs(zs - zc) <= 3.0)
            if sel.sum() < 2:
                sel = base & (np.abs(zs - zc) <= 4.5)
            if sel.sum() < 1:
                sel = base & (np.abs(zs - zc) <= 6.5)
            if sel.any():
                ng[k, j] = float(np.percentile(xs[sel], 92)) - x1
            elif base.any():
                ng[k, j] = float(np.percentile(xs[base], 92)) - x1
    ng = _fill_rows(ng)
    for j in range(NY):
        if not np.isfinite(ng[:, j]).any():
            ng[:, j] = np.linspace(-2.0, -length * 0.18, NZ)
    ng = np.round(np.clip(ng, -length * 0.30, 0.0) * 2.0) / 2.0

    # Tail contour: x relative to the tail tip at the same five heights.
    tail_end = x0 + 3
    # On race cars the rearmost three voxels may be entirely wing.
    # Search inward for the lower fascia, stopping short of the tyres.
    if not non_car and zs[xs <= tail_end].min() > .45 * height:
        lower = (zs <= .40 * height) & (xs <= x0 + .10 * length) & (side <= .75 * half)
        if lower.any():
            tail_end = int(xs[lower].min()) + 3
    tz = float(zs[xs <= tail_end].min())
    rg = np.full((NZ, NY), np.nan)
    for k, zoff in enumerate(ZO):
        zc = tz + zoff
        for j, yf in enumerate(YF):
            base = (np.abs(side - yf * half) <= nose_wy) & (xs <= x0 + 0.26 * length)
            sel = base & (np.abs(zs - zc) <= 3.0)
            if sel.sum() < 2:
                sel = base & (np.abs(zs - zc) <= 4.5)
            if sel.sum() < 1:
                sel = base & (np.abs(zs - zc) <= 6.5)
            if sel.any():
                rg[k, j] = float(np.percentile(xs[sel], 8)) - x0
            elif base.any():
                rg[k, j] = float(np.percentile(xs[base], 8)) - x0
    rg = _fill_rows(rg)
    for j in range(NY):
        if not np.isfinite(rg[:, j]).any():
            rg[:, j] = np.linspace(2.0, length * 0.18, NZ)
    rg = np.round(np.clip(rg, 0.0, length * 0.30) * 2.0) / 2.0

    # Sill span between the wheel arches (one voxel of air beyond the arch radius).
    sx0 = int(round(wr + radius + 2.0))
    sx1 = int(round(wf - radius - 2.0))
    minspan = max(6, int(round(length * 0.18)))
    if sx1 - sx0 < minspan:
        mid = (wr + wf) / 2.0
        sx0, sx1 = int(round(mid - minspan / 2.0)), int(round(mid + minspan / 2.0))
    sx0 = min(max(sx0, x0 + int(length * 0.14)), x1 - int(length * 0.14) - 4)
    sx1 = max(min(sx1, x1 - int(length * 0.14)), sx0 + 4)

    fill_low = np.array([v if np.isfinite(v) else np.nan for v in low_outer], dtype=float)
    ok = np.where(np.isfinite(fill_low))[0]
    low_filled = np.interp(np.arange(length), ok, fill_low[ok]) if len(ok) else np.full(length, height * 0.12)
    span_low = low_filled[max(0, sx0 - x0):min(length, sx1 - x0 + 1)]
    sill = float(np.clip(np.median(span_low), 1.0, height * 0.35)) if len(span_low) else max(1.0, height * 0.12)

    # Side grid: outer half-width and lower edge along nine stations between the arches.
    sgw, sgz = np.full(NS, np.nan), np.full(NS, np.nan)
    wx = max(2.0, length / 70.0)
    for i in range(NS):
        xc = sx0 + (sx1 - sx0) * i / (NS - 1)
        near = (np.abs(xs - xc) <= wx) & (side >= half * 0.50)
        if not near.any():
            near = (np.abs(xs - xc) <= wx * 2.0) & (side >= half * 0.45)
        if near.any():
            band = near & (zs >= max(0.0, sill - 3.0)) & (zs <= sill + 8.0)
            pick = band if band.any() else near
            sgw[i] = float(np.percentile(side[pick], 88))
            sgz[i] = float(np.percentile(zs[pick], 10)) if band.any() else sill
    if not np.isfinite(sgw).any():
        sgw[:], sgz[:] = half * 0.9, sill
    else:
        ok = np.where(np.isfinite(sgw))[0]
        sgw = np.interp(np.arange(NS), ok, sgw[ok])
        okz = np.where(np.isfinite(sgz))[0]
        sgz = np.interp(np.arange(NS), okz, sgz[okz]) if len(okz) else np.full(NS, sill)
    sgw = np.round(np.clip(sgw, max(3.0, half * 0.55), half + 1.5) * 2.0) / 2.0
    sgz = np.round(np.clip(sgz, 0.0, sill + 4.0) * 2.0) / 2.0

    def end(lo, hi):
        part = cells[(xs >= lo) & (xs <= hi)]
        if len(part) == 0:
            return 0.0, half * 0.9
        lowest = float(part[:, 2].min())
        low = part[part[:, 2] <= height * 0.5]
        wide = float(np.abs(low[:, 1] - yc).max()) if len(low) else half * 0.9
        return lowest, wide

    nose_z, nose_w = end(x1 - 3, x1)
    tail_z, tail_w = end(x0, tail_end)
    # Pickup / tailgate top and bed-rail heights (the centre top grid sits on the bed floor).
    tail_zone = zs[xs <= x0 + max(6.0, 0.06 * length)]
    tail_top = float(np.percentile(tail_zone, 95)) if len(tail_zone) else float(dz)
    rail_zone = zs[(xs <= x0 + 0.18 * length) & (side >= 0.58 * half) & (side <= 0.88 * half)]
    rail_z = float(np.percentile(rail_zone, 90)) if len(rail_zone) else tail_top
    bikes = non_car
    return {
        'x0': x0, 'x1': x1, 'yc': round(yc, 1), 'hw': round(half, 1), 'h': height,
        'hx': x0 + hood_end, 'hz': round(hz, 1), 'dx': x0 + deck_end, 'dz': round(dz, 1),
        'wr': round(wr, 1), 'wf': round(wf, 1), 'r': round(radius, 1), 'wheels': wheels,
        'sz': round(float(np.median(sgz)), 1), 'sw': round(float(np.median(sgw)), 1),
        'sx0': sx0, 'sx1': sx1, 'skirts': not bikes,
        'nz': round(nose_z, 1), 'nw': round(nose_w, 1), 'tz': round(tail_z, 1), 'tw': round(tail_w, 1),
        'roof': round(roof_x, 1), 'body': body, 'cat': category, 'tt': round(tail_top, 1), 'rz': round(rail_z, 1),
        'tg': [float(v) for v in tg.ravel()],
        'ng': [float(v) for v in ng.ravel()],
        'rg': [float(v) for v in rg.ravel()],
        'sgw': [float(v) for v in sgw],
        'sgz': [float(v) for v in sgz],
        'slots': [] if bikes else list(SLOTS),
    }


def fit_file(car):
    """Voxel landmarks plus the wheel record measured from the triangles."""
    path = ROOT / 'data/cars' / f"{car['id']}.bin"
    fit = fit_car(read_cells(path), car['category'])
    fit['wh'] = car_mesh_fit.measure(path, fit)
    return fit


def build():
    cars = json.loads(CATALOG.read_text(encoding='utf-8'))['cars']
    with ProcessPoolExecutor() as pool:
        fits = list(pool.map(fit_file, cars, chunksize=8))
    return {car['id']: fit for car, fit in zip(cars, fits)}


def write(fit):
    FIT.write_text(json.dumps(fit, separators=(',', ':')), encoding='utf-8')


def _finite(values):
    return all(isinstance(v, (int, float)) and math.isfinite(v) for v in values)


def problems(fit):
    """Reasons a fit would build a floating or buried part; an empty list is healthy."""
    cars = {c['id']: c for c in json.loads(CATALOG.read_text(encoding='utf-8'))['cars']}
    bad = []
    if set(fit) != set(cars):
        bad.append('fit.json and catalog.json list different cars')
    for cid, f in fit.items():
        if cid not in cars:
            continue
        bike = cars[cid]['category'] == 'bike'
        if f['body'] not in ('bike', 'trunk', 'hatch', 'pickup'):
            bad.append(f'{cid}: unknown body class {f["body"]}')
        if f['slots'] != ([] if f['body'] == 'bike' else SLOTS):
            bad.append(f'{cid}: slots do not match body class')
        if bike and f['body'] != 'bike':
            bad.append(f'{cid}: bike body mismatch')
        bad.extend(car_mesh_fit.problems(cid, f))
        if f['body'] == 'bike':
            length = f['x1'] - f['x0'] + 1
            if not bike and (f['wheels'] or length > 105):
                bad.append(f'{cid}: car wrongly excluded from parts')
            continue
        if not (0 < f['hz'] <= f['h'] and 0 < f['dz'] <= f['h']):
            bad.append(f'{cid}: hood or deck height outside the body')
        if not (0 <= f['tt'] <= f['h'] + 1 and 0 <= f['rz'] <= f['h'] + 1):
            bad.append(f'{cid}: tail or rail height outside the body')
        if f['body'] == 'pickup' and f['rz'] < f['tt'] - 5:
            bad.append(f'{cid}: pickup rail far below tailgate top')
        if not (f['x0'] < f['hx'] < f['x1'] and f['x0'] < f['dx'] < f['x1']):
            bad.append(f'{cid}: hood or deck outside the body length')
        if not (f['x0'] < f['wr'] < f['wf'] < f['x1']):
            bad.append(f'{cid}: wheels outside the body')
        if not (f['x0'] < f['sx0'] < f['sx1'] < f['x1']):
            bad.append(f'{cid}: skirt span outside the body length')
        if f['hw'] <= 0:
            bad.append(f'{cid}: no width')
        lengths = [('tg', NX * NY), ('ng', NZ * NY), ('rg', NZ * NY), ('sgw', NS), ('sgz', NS)]
        for key, count in lengths:
            values = f.get(key, [])
            if len(values) != count or not _finite(values):
                bad.append(f'{cid}: {key} must hold {count} finite values')
        if len(f.get('tg', [])) == NX * NY:
            tg = f['tg']
            if min(tg) < 0 or max(tg) > f['h'] + 0.5:
                bad.append(f'{cid}: top grid outside the body height')
            if max(tg) < f['h'] * 0.3:
                bad.append(f'{cid}: top grid collapsed')
        if len(f.get('ng', [])) == NZ * NY and (min(f['ng']) < -0.3 * (f['x1'] - f['x0'] + 1) or max(f['ng']) > 0.5):
            bad.append(f'{cid}: nose contour out of range')
        if len(f.get('rg', [])) == NZ * NY and (min(f['rg']) < -0.5 or max(f['rg']) > 0.3 * (f['x1'] - f['x0'] + 1)):
            bad.append(f'{cid}: tail contour out of range')
    if not bad and FIT.exists() and FIT.stat().st_size > MAX_BYTES:
        bad.append('fit.json is over its 2 MB budget')
    return bad


def main():
    if '--check' in sys.argv:
        stored = json.loads(FIT.read_text(encoding='utf-8'))
        bad = problems(stored)
        if bad:
            raise SystemExit('\n'.join(bad[:40]))
        print(f'PASS {len(stored)} cars fitted, {FIT.stat().st_size / 1024:.0f} KB')
        return
    fit = build()
    write(fit)
    bad = problems(fit)
    kinds = {}
    for f in fit.values():
        kinds[f['body']] = kinds.get(f['body'], 0) + 1
    print(f'Wrote {FIT.relative_to(ROOT)} ({len(fit)} cars, {FIT.stat().st_size / 1024:.0f} KB); {kinds}; {len(bad)} problems')
    for line in bad[:20]:
        print('  ', line)


if __name__ == '__main__':
    main()
