"""Measure where cosmetic parts bolt onto each car.

Reads the solid voxel cells stored in every data/cars/*.bin (x length toward the nose, y width,
z up from the ground) and writes csharp/src/Racer.Core/Assets/fit.json: the nose and tail, the
hood and rear deck heights, the wheel zones and the sill line. The game builds spoilers, bumpers,
skirts and hoods from these numbers, so adding a car needs no hand modelling.

    python3 tools/car_fit.py            # rewrite fit.json
    python3 tools/car_fit.py --check    # fail when fit.json is stale or out of range
"""
import gzip
import json
import struct
import sys
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parent.parent
CATALOG = ROOT / 'csharp/src/Racer.Core/Assets/catalog.json'
FIT = ROOT / 'csharp/src/Racer.Core/Assets/fit.json'
ATLAS_BYTES = 1024 * 1024
PALETTE_BYTES = 1024
MAX_BYTES = 2 * 1024 * 1024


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


def fit_car(cells, category):
    x0, x1 = int(cells[:, 0].min()), int(cells[:, 0].max())
    ylo, yhi = int(cells[:, 1].min()), int(cells[:, 1].max())
    height = int(cells[:, 2].max())
    yc = (ylo + yhi) / 2.0
    half = (yhi - ylo) / 2.0
    length = x1 - x0 + 1
    side = np.abs(cells[:, 1] - yc)
    columns = length

    top = np.zeros(columns)                      # centreline roof height per column
    low_outer = np.full(columns, np.inf)         # lowest outer-band cell per column
    reach = np.zeros(columns)                    # widest point below mid height per column
    index = cells[:, 0] - x0
    centre = side <= max(2.0, half * 0.22)
    np.maximum.at(top, index[centre], cells[centre, 2])
    outer = side >= half * 0.7
    np.minimum.at(low_outer, index[outer], cells[outer, 2])
    below = cells[:, 2] <= height * 0.45
    np.maximum.at(reach, index[below], side[below])
    low_outer[~np.isfinite(low_outer)] = height
    # Holes in the centreline (open cockpits) take the nearest known height.
    for i in range(1, columns):
        if top[i] == 0:
            top[i] = top[i - 1]
    for i in range(columns - 2, -1, -1):
        if top[i] == 0:
            top[i] = top[i + 1]

    def at(frac):
        return min(columns - 1, max(0, int(round(frac * (columns - 1)))))

    # Hood: from the nose back to where the windscreen starts to climb.
    ref = float(np.median(top[at(.88):at(.97) + 1]))
    hood_end = at(.62)
    for i in range(at(.9), at(.6) - 1, -1):
        if top[i] > ref + .16 * height:
            hood_end = i
            break
    hood_end = min(max(hood_end, at(.6)), at(.82))
    hz = float(np.median(top[hood_end:at(.95) + 1]))
    # Rear deck: from the tail forward to where the rear glass starts to climb.
    tref = float(np.median(top[at(.03):at(.10) + 1]))
    deck_end = at(.3)
    for i in range(at(.1), at(.3) + 1):
        if top[i] > tref + .16 * height:
            deck_end = i
            break
    deck_end = min(max(deck_end, at(.14)), at(.3))
    dz = float(top[at(.02):at(.07) + 1].max())

    # Wheel zones: where the outer band reaches the ground.
    wheel_runs = [r for r in merge(runs(low_outer <= 2), 3) if r[1] - r[0] >= 5]
    found = len(wheel_runs) >= 2
    if found:
        rear, front = wheel_runs[0], wheel_runs[-1]
        if len(wheel_runs) > 2:                  # dual axles or exhaust tips: use the outermost pair
            rear, front = wheel_runs[0], wheel_runs[-1]
        wr, wf = (rear[0] + rear[1]) / 2.0, (front[0] + front[1]) / 2.0
        radius = max(7.0, ((rear[1] - rear[0]) + (front[1] - front[0])) / 2.0 * .8)
    else:
        wr, wf, radius = columns * .21, columns * .79, max(7.0, columns * .11)
    span0, span1 = int(wr + radius * .95), int(wf - radius * .95)
    skirts = span1 - span0 >= columns * .2
    if skirts:
        sill = float(np.clip(np.median(low_outer[span0:span1 + 1]), 1, height * .35))
        # Width of the body right at the sill, not at its widest: the door panels tuck in toward the floor.
        near = (cells[:, 2] <= sill + 5) & (index >= span0) & (index <= span1)
        per_column = np.zeros(columns)
        np.maximum.at(per_column, index[near], side[near])
        valid = per_column[span0:span1 + 1]
        sill_half = float(np.median(valid[valid > 0])) if (valid > 0).any() else float(np.median(reach[span0:span1 + 1]))
    else:
        sill, sill_half = 1.0, half * .9

    def end(lo, hi):
        part = cells[(cells[:, 0] >= lo) & (cells[:, 0] <= hi)]
        if len(part) == 0:
            return 0.0, half * .9
        lowest = float(part[:, 2].min())
        wide = float(np.abs(part[part[:, 2] <= height * .5][:, 1] - yc).max()) if (part[:, 2] <= height * .5).any() else half * .9
        return lowest, wide

    nose_z, nose_w = end(x1 - 3, x1)
    tail_z, tail_w = end(x0, x0 + 3)
    return {
        'x0': x0, 'x1': x1, 'yc': round(yc, 1), 'hw': round(half, 1), 'h': height,
        'hx': x0 + hood_end, 'hz': round(hz, 1), 'dx': x0 + deck_end, 'dz': round(dz, 1),
        'wr': round(x0 + wr, 1), 'wf': round(x0 + wf, 1), 'r': round(radius, 1), 'wheels': found,
        'sz': round(sill, 1), 'sw': round(sill_half, 1), 'sx0': x0 + span0, 'sx1': x0 + span1, 'skirts': skirts,
        'nz': round(nose_z, 1), 'nw': round(nose_w, 1), 'tz': round(tail_z, 1), 'tw': round(tail_w, 1),
        'slots': [] if category == 'bike' else ['front', 'skirts', 'rear', 'hood', 'spoiler'] if skirts else ['front', 'rear', 'hood', 'spoiler'],
    }


def build():
    cars = json.loads(CATALOG.read_text(encoding='utf-8'))['cars']
    out = {}
    for car in cars:
        out[car['id']] = fit_car(read_cells(ROOT / 'data/cars' / f"{car['id']}.bin"), car['category'])
    return out


def write(fit):
    FIT.write_text(json.dumps(fit, separators=(',', ':')), encoding='utf-8')


def problems(fit):
    """Reasons a fit would build a floating or buried part; an empty list is healthy."""
    cars = {c['id']: c for c in json.loads(CATALOG.read_text(encoding='utf-8'))['cars']}
    bad = []
    if set(fit) != set(cars):
        bad.append('fit.json and catalog.json list different cars')
    for cid, f in fit.items():
        if cid not in cars or not f['slots']:
            continue
        if not (0 < f['hz'] <= f['h'] and 0 < f['dz'] <= f['h']):
            bad.append(f'{cid}: hood or deck height outside the body')
        if not (f['x0'] < f['hx'] < f['x1'] and f['x0'] < f['dx'] < f['x1']):
            bad.append(f'{cid}: hood or deck outside the body length')
        if f['skirts'] and not (f['x0'] < f['sx0'] < f['sx1'] < f['x1']):
            bad.append(f'{cid}: skirt span outside the body length')
        if f['hw'] <= 0:
            bad.append(f'{cid}: no width')
    if FIT.exists() and FIT.stat().st_size > MAX_BYTES:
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
    bad = problems(fit)
    write(fit)
    kinds = {}
    for f in fit.values():
        kinds['wheels' if f['wheels'] else 'fallback wheels'] = kinds.get('wheels' if f['wheels'] else 'fallback wheels', 0) + 1
    print(f'Wrote {FIT.relative_to(ROOT)} ({len(fit)} cars, {FIT.stat().st_size / 1024:.0f} KB); {kinds}; {len(bad)} problems')
    for line in bad[:20]:
        print('  ', line)


if __name__ == '__main__':
    main()
