"""Pack the original triangles and estimate the factory paint from visible surfaces.

Project from above, both sides and both ends. Depth-test at sub-voxel
resolution before reducing the samples, so tiny decals survive and the
floor pan cannot win a roof pixel. No dependency on a graphics driver.
"""
import concurrent.futures
import hashlib
import gzip
import json
import os
import re
import struct
from pathlib import Path
import sys
from tempfile import TemporaryDirectory

import numpy as np
from numba import njit
from PIL import Image

from fr3d_parser import read_fr3d_car, MAT_LIVERY, MAT_REFLECTOR, MAT_PAINT, MAT_GLASS

DENSITY = 36
SS = 3
MATERIAL_COLORS = {1: (39, 55, 72), 2: (28, 28, 32), 3: (39, 39, 44),
                     4: (170, 177, 186), 5: (163, 168, 175), 8: (246, 235, 197),
                     9: (210, 28, 19), 10: (253, 247, 226)}


def load_mesh(path):
    car = read_fr3d_car(path)
    vertices = car['vertices']
    faces = np.asarray(car['indices']).reshape(-1, 3)
    # Coordinates per corner, since transforms belong to index ranges.
    pos = np.array([v['pos'] for v in vertices])[faces]
    wheel = np.zeros(len(faces), bool)
    for node in car['nodes']:
        if 1 <= node['node_id'] <= 8:
            start = node['first_index'] // 3
            section = slice(start, start + node['index_count'] // 3)
            pos[section] += node['pivot']
            wheel[section] = True
    # Canvas +Y points down, to the driver's right when the nose faces +X.
    pos = pos[:, :, [0, 2, 1]]
    normal = np.array([v['normal'] for v in vertices])[faces][:, :, [0, 2, 1]]
    uv = np.array([v['uv'] for v in vertices])[faces]
    color = np.array([v['color'] for v in vertices])[faces] / 255.
    kind = np.array([v['material_kind'] for v in vertices])[faces[:, 0]]
    coat = np.array([v['clearcoat'] for v in vertices])[faces[:, 0]]
    texture = car['textures'][0]
    atlas = np.frombuffer(texture['rgba'], np.uint8).reshape(texture['height'], texture['width'], 4)
    return pos, normal, uv, color, kind, coat, wheel, atlas


@njit
def rasterize(points, uv, color, kind, atlas, width, height):
    """Nearest fragment per orthographic ray. Larger depth faces the eye."""
    depth = np.full((height, width), -np.inf)
    face = np.full((height, width), -1, np.int32)
    weights = np.zeros((height, width, 3))
    for i, tri in enumerate(points):
        a, b, c = tri
        bx, by = b[0] - a[0], b[1] - a[1]
        cx, cy = c[0] - a[0], c[1] - a[1]
        det = bx * cy - by * cx
        if abs(det) < 1e-10:
            continue
        x0 = max(0, int(min(a[0], b[0], c[0])))
        x1 = min(width, int(max(a[0], b[0], c[0])) + 1)
        y0 = max(0, int(min(a[1], b[1], c[1])))
        y1 = min(height, int(max(a[1], b[1], c[1])) + 1)
        for y in range(y0, y1):
            for x in range(x0, x1):
                dx, dy = x + .5 - a[0], y + .5 - a[1]
                v = (dx * cy - dy * cx) / det
                w = (dy * bx - dx * by) / det
                u = 1 - v - w
                if min(u, v, w) < -1e-8:
                    continue
                z = u * a[2] + v * b[2] + w * c[2]
                if z <= depth[y, x]:
                    continue
                if kind[i] == MAT_LIVERY:
                    # Vertex alpha encodes the cutout policy in FR3DCAR2.
                    alpha = color[i, 0, 3]
                    tx = int((u*uv[i,0,0] + v*uv[i,1,0] + w*uv[i,2,0]) * atlas.shape[1]) % atlas.shape[1]
                    ty = int((u*uv[i,0,1] + v*uv[i,1,1] + w*uv[i,2,1]) * atlas.shape[0]) % atlas.shape[0]
                    opacity = atlas[ty, tx, 3] / 255.
                    if (alpha < .35 and opacity < .48) or (alpha < .75 and opacity < .02):
                        continue
                depth[y, x] = z
                face[y, x] = i
                weights[y, x, 0] = u
                weights[y, x, 1] = v
                weights[y, x, 2] = w
    return face, weights


def samples(mesh, points, width, height):
    pos, normal, uv, color, kind, coat, wheel, atlas = mesh
    face, weights = rasterize(points, uv, color, kind, atlas, width, height)
    y, x = np.nonzero(face >= 0)
    f, weights = face[y, x], weights[y, x]

    def interpolate(a):
        return np.einsum('ij,ijk->ik', weights, a[f])

    mat = kind[f]
    rgb = interpolate(color)[:, :3] * 255
    tex = (mat == MAT_LIVERY) | (mat == MAT_REFLECTOR)
    tx, ty = (interpolate(uv) * atlas.shape[1::-1]).astype(int).T
    rgb[tex] *= atlas[ty[tex] % atlas.shape[0], tx[tex] % atlas.shape[1], :3] / 255.
    # Static sky fill for materials which depend on environment reflections.
    for k, value in MATERIAL_COLORS.items():
        rgb[mat == k] = value
    n = interpolate(normal)
    n /= np.maximum(1e-8, np.linalg.norm(n, axis=1, keepdims=True))
    # Bake smooth source normals once. Voxel neighbours would stripe curved panels.
    diffuse = np.clip(n @ [-.35, -.38, .86], 0, 1)
    gloss = np.clip(n @ [-.22, -.24, .945], 0, 1) ** 18
    rgb *= (.73 + .36 * diffuse)[:, None]
    rgb += (gloss * coat[f] * 36)[:, None]
    panel = ~wheel[f] & ((mat == MAT_PAINT) | ((mat == MAT_LIVERY) & (coat[f] > .72)))
    return y, x, interpolate(pos), np.clip(rgb, 0, 255), panel


def pack_mesh(mesh, shadow):
    """Indexed vertices in fixed point. Keep actual subpixel edges and UVs."""
    pos, normal, uv, color, kind, coat, wheel, atlas = mesh
    # Even a face hidden at all sampled headings can appear between them
    # or under pitch and roll. Preserve the complete source index stream.
    rgb = color[:, :, :3] * 255.
    for k, value in MATERIAL_COLORS.items():
        rgb[kind == k] = value
    n = normal / np.maximum(1e-8, np.linalg.norm(normal, axis=2, keepdims=True))
    # Preserve normals, coat and unlit color for view-dependent shading.
    # Keep the CAR3 glass range last for stable depth ties with the trim.
    glass = kind == MAT_GLASS
    order = np.argsort(glass, kind='stable')
    textured = (kind == MAT_LIVERY) | (kind == MAT_REFLECTOR)
    panel = ~wheel & ((kind == MAT_PAINT) | ((kind == MAT_LIVERY) & (coat > .72)))
    cutoff = np.where(color[:,0,3] < .35, 123, np.where(color[:,0,3] < .75, 6, 0))
    flags = textured * (1 + np.where(kind == MAT_LIVERY, cutoff, 0)) + panel * 128
    # XYZ, UV, RGB multiplier, gloss and flags. UVs index a single atlas.
    if np.any((uv[textured] < 0) | (uv[textured] > 1)):
        raise ValueError('Expected normalized FR3D atlas coordinates')
    coords = np.concatenate([pos * 128, np.where(textured[:, None, None], uv, 0) * 65535], axis=2)
    flags[glass] = 127
    attrs = np.stack([coat * 255, flags], axis=-1)[:, None, :]
    attrs = np.concatenate([rgb, np.broadcast_to(attrs, (*rgb.shape[:2], 2)), (n+1)*127.5], axis=2)
    packed = np.concatenate([coords.round().astype('<u2').view(np.uint8), attrs.round().astype(np.uint8)], axis=2)
    # First-use vertex order keeps neighboring indices close. Delta-code
    # each byte lane separately so repeated material values cost little.
    vertices, first, faces = np.unique(packed[order].reshape(-1, 18), axis=0, return_index=True, return_inverse=True)
    permutation = first.argsort()
    vertices = vertices[permutation]
    faces = permutation.argsort()[faces.ravel()]
    delta = np.diff(faces, prepend=0)
    zigzag = ((delta << 1) ^ (delta >> 63)).astype('<u4')
    lanes = zigzag.view(np.uint8).reshape(-1, 4).T.tobytes()
    attributes = np.diff(vertices.T, axis=1, prepend=np.zeros((18, 1), np.uint8)).tobytes()
    # Compact indexed albedo. Unused atlas space compresses to a few bytes.
    image = Image.fromarray(atlas).resize((1024, 1024), Image.Resampling.BOX).quantize(256)
    palette = image.getpalette('RGBA')
    header = struct.pack('<4sIIII', b'CAR3', len(vertices), faces.size, int((~glass).sum()*3), len(shadow))
    raw = header + lanes + attributes + bytes(palette).ljust(1024, b'\0') + image.tobytes() + shadow
    return gzip.compress(raw, compresslevel=9, mtime=0)



def bake(path, out):
    mesh = load_mesh(path)
    pos = mesh[0]
    pos -= pos.min(axis=(0, 1))
    pos *= DENSITY
    dims = np.ceil(pos.max(axis=(0, 1))).astype(int)
    pos += (dims - pos.max(axis=(0, 1))) / 2
    # Group visible samples by cell, weighting each by projected coverage.
    hits = []
    for horizontal, vertical, depth, sign in [(0, 1, 2, 1), (0, 2, 1, 1), (0, 2, 1, -1),
                                               (1, 2, 0, 1), (1, 2, 0, -1)]:
        view = pos[:, :, [horizontal, vertical, depth]] * [SS, SS, sign]
        _, _, xyz, rgb, panel = samples(mesh, view, dims[horizontal]*SS, dims[vertical]*SS)
        cells = np.clip(xyz.astype(int), 0, dims - 1)
        hits.append((np.ravel_multi_index(cells.T, dims), rgb, panel))

    cells, rgb, panel = [np.concatenate(values) for values in zip(*hits)]
    unique, index, count = np.unique(cells, return_inverse=True, return_counts=True)
    colors = np.stack([np.bincount(index, channel) / count for channel in rgb.T], axis=1)
    mask = np.bincount(index, panel) > count / 2
    # Textured body meshes can include windows, bumpers and sponsor graphics.
    # Find the dominant upper-body hue, then keep close shades of that paint.
    xyz = np.unravel_index(unique, dims)
    candidates = [
        mask & (xyz[2] > dims[2] * .35) & (colors.max(axis=1) > 34),
        mask & (colors.max(axis=1) > 34),
        mask,
        xyz[2] > dims[2] * .35,
        np.ones(len(unique), dtype=bool),
    ]
    eligible = next((c for c in candidates if np.any(c)), candidates[-1])
    bins = np.clip((colors[eligible] // 32).astype(int), 0, 7)
    keys = np.ravel_multi_index(bins.T, (8, 8, 8))
    if not keys.size:
        raise ValueError(f'{path}: no paint samples')
    dominant = np.bincount(keys).argmax()
    base = np.median(colors[eligible][keys == dominant], axis=0)
    factory = int.from_bytes(bytes(base.astype(np.uint8)), 'big')
    # Retain exactly the old shadow samples and full-turn preview bounds.
    if max(dims) > 256:
        raise ValueError(f'{path}: shadow coordinates exceed one byte ({dims.tolist()})')
    x, y, z = xyz
    order = (y + dims[1] * (x + dims[0] * z)).argsort()
    shadow = np.stack([x, y, z]).astype(np.uint8)[:, order].tobytes()
    binary = pack_mesh(mesh, shadow)
    (out / f'{path.stem}.bin').write_bytes(binary)
    return dict(factory=factory, sx=int(dims[0]), sy=int(dims[1]), sz=int(dims[2]),
                version=hashlib.sha256(binary).hexdigest()[:16])


GAME_ORDER = [
    'ford-racing-2',
    'gran-turismo',
    'gran-turismo-4',
    'midnight-club-3-remix',
    'midnight-club-los-angeles',
]

# Keep starter car stats and original curated names/prices stable.
SPEC_OVERRIDES = {
    'mcla_vp_vw_golf_83': dict(price=2000, power=0.86, top=0.84, grip=1.1, steer=1.08, loose=1.0, drive='fwd'),
}


def _slugify(code):
    return re.sub(r'[^a-z0-9]+', '_', code.lower()).strip('_')


def _clamp(v, lo, hi):
    return max(lo, min(hi, v))


def _num(v):
    if isinstance(v, (int, float)):
        return float(v)
    if isinstance(v, str):
        m = re.search(r'-?\d+(?:\.\d+)?', v)
        if m:
            return float(m.group(0))
    return None


def _derive_spec(entry, cm_entry, game_stats, game_prices, curated_names):
    game, slug = entry['id'].split('/', 1)
    base = dict(game_stats.get(game, {'power': 1.0, 'top': 1.0, 'grip': 1.0, 'steer': 1.0, 'loose': 1.0, 'drive': 'rwd'}))
    price = game_prices.get(game, 8000)

    if slug in curated_names:
        name = curated_names[slug]
        spec = dict(base, price=price)
    else:
        name = (entry.get('name') or (cm_entry or {}).get('name') or slug.replace('_', ' ').upper()).strip()
        cls = (entry.get('class') or '').lower()
        cm = cm_entry or {}
        bhp = _num(cm.get('bhp'))
        kg = _num(cm.get('kg'))
        top_speed = _num(cm.get('topSpeed'))
        accel = _num(cm.get('accel'))
        spd = _num(cm.get('speed'))
        agil = _num(cm.get('agility'))

        power = base['power']
        top = base['top']
        grip = base['grip']
        steer = base['steer']
        drive = base['drive']

        if bhp and kg and kg > 0:
            pw = bhp / (kg / 1000.0)  # bhp per metric ton
            power = round(_clamp(0.84 + (pw - 110.0) / 700.0, 0.84, 1.24), 2)
        elif accel is not None:
            power = round(_clamp(0.86 + accel * 0.34, 0.84, 1.24), 2)
        elif cls in ('racecar', 'performance', 'concept'):
            power = round(_clamp(power + 0.08, 0.84, 1.24), 2)
        elif cls in ('bike', 'chopper', 'copbike'):
            power = round(_clamp(power + 0.05, 0.84, 1.24), 2)
        elif cls in ('suv', 'pickup'):
            power = round(_clamp(power - 0.06, 0.84, 1.24), 2)

        if top_speed:
            top = round(_clamp(0.84 + (top_speed - 110.0) / 360.0, 0.84, 1.15), 2)
        elif spd is not None:
            top = round(_clamp(0.86 + spd * 0.26, 0.84, 1.15), 2)
        elif cls in ('racecar', 'performance', 'concept'):
            top = round(_clamp(top + 0.05, 0.84, 1.15), 2)
        elif cls in ('suv', 'pickup'):
            top = round(_clamp(top - 0.05, 0.84, 1.15), 2)

        if agil is not None:
            grip = round(_clamp(0.95 + agil * 0.14, 0.94, 1.10), 2)
            steer = round(_clamp(0.98 + agil * 0.10, 0.96, 1.10), 2)
        elif cls in ('bike', 'copbike'):
            grip = round(_clamp(grip + 0.04, 0.94, 1.10), 2)
            steer = round(_clamp(steer + 0.06, 0.96, 1.10), 2)
        elif cls in ('suv', 'pickup'):
            grip = round(_clamp(grip - 0.03, 0.94, 1.10), 2)
            steer = round(_clamp(steer - 0.03, 0.96, 1.10), 2)

        lname = name.lower()
        if any(k in lname for k in ('4wd', 'awd', 'quattro', '4x4', 'sti', 'evo', 'gt-r', 'skyline', 'wrc', 'rally')):
            drive = 'awd'
        elif cls == 'hatchback' or any(k in lname for k in ('civic', 'golf', 'mini', 'fit', 'vitz', 'yaris', 'cr-x', 'integra', 'prelude', 'celica', 'focus')):
            drive = 'fwd'

        perf_mult = 0.65 + (power - 0.84) * 1.1 + (top - 0.84) * 0.9
        price = int(round((price * _clamp(perf_mult, 0.55, 1.65)) / 500.0) * 500)
        price = max(2000, min(25000, price))
        spec = dict(price=price, power=power, top=top, grip=grip, steer=steer, loose=1.0, drive=drive)

    if slug in SPEC_OVERRIDES:
        spec.update(SPEC_OVERRIDES[slug])

    return {
        'id': slug,
        'name': name,
        'tag': game,
        'price': spec['price'],
        'source': game,
        'code': slug,
        'power': spec['power'],
        'top': spec['top'],
        'grip': spec['grip'],
        'steer': spec['steer'],
        'loose': spec['loose'],
        'drive': spec['drive'],
    }


def _export_worker(args):
    frankenrace_root, job = args
    sys.path.insert(0, str(Path(frankenrace_root) / 'tools/carmodels'))
    import export_cars_3d as exporter
    exporter.DEALERSHIP_DIR = Path(frankenrace_root).parent / 'carmodels/dealership'
    exporter.DEALERSHIP_CARS_JSON = exporter.DEALERSHIP_DIR / 'public/dealership/cars.json'
    Path(job['out']).parent.mkdir(parents=True, exist_ok=True)
    _, ok, message = exporter.export_one_car(job)
    return job['id'], job['out'], ok, message


def _bake_worker(args):
    slug, path_str, out_str = args
    result = bake(Path(path_str), Path(out_str))
    return slug, result


def catalog_entries():
    """Return ordered list of (full_id, spec) for all playable vehicles."""
    from import_unified import CURATED_PICKS, DISPLAY_NAMES, GAME_STATS, GAME_PRICES, FRANKENRACE_ROOT

    cat = json.loads((FRANKENRACE_ROOT / 'assets/cars/catalog.json').read_text())['cars']
    cat_by_id = {c['id']: c for c in cat}

    cm_path = FRANKENRACE_ROOT.parent / 'carmodels/dealership/public/dealership/cars.json'
    cm_by_id = {}
    if cm_path.exists():
        for c in json.loads(cm_path.read_text()):
            cm_by_id[f"{c['game']}/{_slugify(c['code'])}"] = c

    ordered_ids = []
    seen = set()
    for game, ids in CURATED_PICKS.items():
        for slug in ids:
            fid = f'{game}/{slug}'
            if fid in cat_by_id and fid not in seen:
                ordered_ids.append(fid)
                seen.add(fid)

    rank = {g: i for i, g in enumerate(GAME_ORDER)}
    rest = [c for c in cat if c['id'] not in seen]
    rest.sort(key=lambda c: (rank.get(c['game'], 99), (c.get('name') or '').lower(), c['id']))
    for c in rest:
        ordered_ids.append(c['id'])

    return [
        (fid, _derive_spec(cat_by_id[fid], cm_by_id.get(fid), GAME_STATS, GAME_PRICES, DISPLAY_NAMES))
        for fid in ordered_ids
    ]


def source_meshes(directory, entries, workers):
    """Re-export stock GLBs wherever the sibling catalog substitutes a donor."""
    from import_unified import FRANKENRACE_ROOT, find_fr3d_path

    sys.path.insert(0, str(FRANKENRACE_ROOT / 'tools/carmodels'))
    import export_cars_3d as exporter

    exporter.DEALERSHIP_DIR = FRANKENRACE_ROOT.parent / 'carmodels/dealership'
    exporter.DEALERSHIP_CARS_JSON = exporter.DEALERSHIP_DIR / 'public/dealership/cars.json'
    twins = json.loads((FRANKENRACE_ROOT / 'assets/cars/canonical_twins.json').read_text())
    swapped = {m['car_id'] for family in twins['families'] for m in family['members']
               if m.get('visual_donor_id') and m['visual_donor_id'] != m['car_id']
               and m.get('livery_compatible', True)}

    paths = {}
    for fid, _ in entries:
        game, key = fid.split('/', 1)
        paths[fid] = find_fr3d_path(game, key)

    needed = {fid for fid, path in paths.items() if fid in swapped or not path}
    if needed:
        print(f'Re-exporting {len(needed)} stock GLBs with {workers} workers...', flush=True)
        jobs = exporter.build_jobs(needed, hero_only=False, force=True)
        if {j['id'] for j in jobs} != needed:
            raise FileNotFoundError(f'Missing stock GLBs: {needed - {j["id"] for j in jobs}}')
        for job in jobs:
            job['out'] = str(directory / (job['id'] + '.fr3d'))
        with concurrent.futures.ProcessPoolExecutor(max_workers=workers) as pool:
            for fid, out_path, ok, message in pool.map(_export_worker, [(str(FRANKENRACE_ROOT), j) for j in jobs]):
                if not ok:
                    raise ValueError(f'{fid}: {message}')
                paths[fid] = Path(out_path)
    return [(spec['id'], paths[fid]) for fid, spec in entries]


def main():
    from import_unified import RACER_ROOT
    workers = max(1, min(12, os.cpu_count() or 4))
    out = RACER_ROOT / 'data/cars'
    out.mkdir(exist_ok=True)

    entries = catalog_entries()
    print(f'Ingesting {len(entries)} vehicles with {workers} workers...', flush=True)

    baked = {}
    with TemporaryDirectory() as directory:
        mesh_list = source_meshes(Path(directory), entries, workers)
        tasks = [(slug, str(path), str(out)) for slug, path in mesh_list]
        done = 0
        with concurrent.futures.ProcessPoolExecutor(max_workers=workers) as pool:
            for slug, meta in pool.map(_bake_worker, tasks, chunksize=4):
                baked[slug] = meta
                done += 1
                if done % 100 == 0 or done == len(tasks):
                    print(f'  baked {done}/{len(tasks)} ({slug})', flush=True)

    data_lines = [
        '// Generated by tools/car_surface.py',
        f'export const CAR_DENSITY = {DENSITY};',
        'export const IMPORTED_CARS = {',
    ]
    for _, spec in entries:
        slug = spec['id']
        data_lines.append(f"  '{slug}': {json.dumps(baked[slug])},")
    data_lines.append('};\n')
    (RACER_ROOT / 'js/cars_data.js').write_text('\n'.join(data_lines))

    cat_lines = [
        '// Generated by tools/car_surface.py',
        'export const CAR_SPECS = [',
    ]
    for _, spec in entries:
        cat_lines.append(f'  {json.dumps(spec)},')
    cat_lines.append('];\n')
    (RACER_ROOT / 'js/cars_catalog.js').write_text('\n'.join(cat_lines))
    print(f'Wrote js/cars_data.js and js/cars_catalog.js ({len(entries)} cars)', flush=True)


if __name__ == '__main__':
    main()
