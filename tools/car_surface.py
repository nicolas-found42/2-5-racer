"""Pack the source triangles for live rendering and bake a compact shell.

Project from above, both sides and both ends. Depth-test at sub-voxel
resolution before reducing the samples, so tiny decals survive and the
floor pan cannot win a roof pixel. No dependency on a graphics driver.
"""
import base64
import gzip
import json
import struct
from pathlib import Path
import sys
from tempfile import TemporaryDirectory

import numpy as np
from numba import njit
from PIL import Image

from fr3d_parser import read_fr3d_car, MAT_LIVERY, MAT_REFLECTOR, MAT_PAINT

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


def pack_mesh(mesh, dims):
    """Indexed vertices in fixed point. Keep actual subpixel edges and UVs."""
    pos, normal, uv, color, kind, coat, wheel, atlas = mesh
    # Limit the CPU cost of dense interiors. Keep faces seen from any
    # of 24 headings at 4x preview density before vertex deduplication.
    if len(pos) > 30000:
        visible = np.zeros(len(pos), bool)
        for a in np.arange(24)*np.pi/12:
            c, s = np.cos(a), np.sin(a)
            view = (pos - dims*.5) @ np.array([[c,s*.72,s*.694],[-s,c*.72,c*.694],[0,-.694,.72]])*4 + 512
            face, _ = rasterize(view, uv, color, kind, atlas, 1024, 1024)
            visible[face[face >= 0]] = True
        pos, normal, uv, color, kind, coat, wheel = (a[visible] for a in mesh[:-1])

    rgb = color[:, :, :3] * 255.
    for k, value in MATERIAL_COLORS.items():
        rgb[kind == k] = value
    n = normal / np.maximum(1e-8, np.linalg.norm(normal, axis=2, keepdims=True))
    diffuse = np.clip(n @ [-.35, -.38, .86], 0, 1)
    gloss = np.clip(n @ [-.22, -.24, .945], 0, 1) ** 18
    rgb *= (.73 + .36 * diffuse)[:, :, None]
    specular = gloss * coat[:, None] * 36
    textured = (kind == MAT_LIVERY) | (kind == MAT_REFLECTOR)
    panel = ~wheel & ((kind == MAT_PAINT) | ((kind == MAT_LIVERY) & (coat > .72)))
    cutoff = np.where(color[:,0,3] < .35, 123, np.where(color[:,0,3] < .75, 6, 0))
    flags = textured * (1 + np.where(kind == MAT_LIVERY, cutoff, 0)) + panel * 128
    # XYZ, UV, RGB multiplier, gloss and flags. UVs index a single atlas.
    if np.any((uv[textured] < 0) | (uv[textured] > 1)):
        raise ValueError('Expected normalized FR3D atlas coordinates')
    coords = np.concatenate([pos * 128, np.where(textured[:, None, None], uv, 0) * 65535], axis=2)
    flags = np.broadcast_to(flags[:, None, None], specular.shape + (1,))
    attrs = np.concatenate([rgb * .8, specular[:, :, None], flags], axis=2)
    packed = np.concatenate([coords.round().astype('<u2').view(np.uint8), attrs.round().astype(np.uint8)], axis=2)
    vertices, faces = np.unique(packed.reshape(-1, 15), axis=0, return_inverse=True)
    index_type = '<u4' if len(vertices) > 65535 else '<u2'
    # Compact indexed albedo. Unused atlas space compresses to a few bytes.
    image = Image.fromarray(atlas).resize((1024, 1024), Image.Resampling.BOX).quantize(256)
    palette = image.getpalette('RGBA')
    header = struct.pack('<II', len(vertices), faces.size)
    raw = header + faces.astype(index_type).tobytes() + vertices.tobytes() + bytes(palette).ljust(1024, b'\0') + image.tobytes()
    return gzip.compress(raw, compresslevel=6, mtime=0)


def bake(path, out):
    mesh = load_mesh(path)
    pos = mesh[0]
    pos -= pos.min(axis=(0, 1))
    pos *= DENSITY
    dims = np.ceil(pos.max(axis=(0, 1))).astype(int)
    pos += (dims - pos.max(axis=(0, 1))) / 2
    (out / f'{path.stem}.bin').write_bytes(pack_mesh(mesh, dims))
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
    eligible = mask & (xyz[2] > dims[2] * .35) & (colors.max(axis=1) > 34)
    bins = (colors[eligible] // 32).astype(int)
    keys = np.ravel_multi_index(bins.T, (8, 8, 8))
    if not keys.size:
        raise ValueError(f'{path}: no upper-body paint samples')
    dominant = np.bincount(keys).argmax()
    base = np.median(colors[eligible][keys == dominant], axis=0)
    factory = int.from_bytes(bytes(base.astype(np.uint8)), 'big')
    brightness = colors.max(axis=1)
    chroma = colors / np.maximum(brightness[:, None], 1)
    similar = np.abs(chroma - base / base.max()).max(axis=1) < .3
    mask &= similar & (brightness > max(23, base.max() * .44))

    # Separate palettes keep a paintable body pixel distinct from matching trim.
    palette, indices = [], np.zeros(len(unique), np.uint8)
    for painted, region in enumerate([~mask, mask]):
        if not region.any():
            raise ValueError(f'{path}: missing paint or trim')
        image = Image.fromarray(colors[region].astype(np.uint8)[None]).quantize(128)
        indices[region] = np.asarray(image)[0] + len(palette)
        if painted:
            body = len(palette)
        palette.extend(int.from_bytes(bytes(c.tolist()), 'big') for c in np.array(image.getpalette()).reshape(-1, 3))

    if max(dims) > 256:
        raise ValueError(f'{path}: car exceeds byte coordinates')
    # Walk each slice in x,y order. Store gaps separately from palette
    # indices for better HTTP compression. 255 escapes a 24-bit gap.
    x, y, z = xyz
    address = y + dims[1] * (x + dims[0] * z)
    order = address.argsort()
    packed = bytearray()
    for gap in np.diff(address[order], prepend=-1):
        if gap < 255:
            packed.append(gap)
        else:
            packed.append(255)
            packed.extend(int(gap).to_bytes(3, 'little'))
    packed.extend(indices[order].tobytes())
    return dict(count=len(indices), factory=factory, sx=int(dims[0]), sy=int(dims[1]), sz=int(dims[2]), body=body,
                palette=palette, data=base64.b64encode(packed).decode())


def source_meshes(directory):
    """Re-export stock GLBs wherever the sibling catalog substitutes a donor."""
    from import_unified import CURATED_PICKS, FRANKENRACE_ROOT, find_fr3d_path

    sys.path.insert(0, str(FRANKENRACE_ROOT / 'tools/carmodels'))
    import export_cars_3d as exporter

    exporter.DEALERSHIP_DIR = FRANKENRACE_ROOT.parent / 'carmodels/dealership'
    exporter.DEALERSHIP_CARS_JSON = exporter.DEALERSHIP_DIR / 'public/dealership/cars.json'
    twins = json.loads((FRANKENRACE_ROOT / 'assets/cars/canonical_twins.json').read_text())
    swapped = {m['car_id'] for family in twins['families'] for m in family['members']
               if m.get('visual_donor_id') and m['visual_donor_id'] != m['car_id']
               and m.get('livery_compatible', True)}
    paths = {f'{game}/{key}': find_fr3d_path(game, key)
             for game, ids in CURATED_PICKS.items() for key in ids}
    needed = {key for key, path in paths.items() if key in swapped or not path}
    jobs = exporter.build_jobs(needed, hero_only=False, force=True)
    if {j['id'] for j in jobs} != needed:
        raise FileNotFoundError(f'Missing stock GLBs: {needed - {j["id"] for j in jobs}}')
    for job in jobs:
        path = directory / (job['id'] + '.fr3d')
        path.parent.mkdir(parents=True, exist_ok=True)
        job['out'] = str(path)
        _, ok, message = exporter.export_one_car(job)
        if not ok:
            raise ValueError(message)
        paths[job['id']] = path
    return paths.values()


def main():
    from import_unified import RACER_ROOT
    out = RACER_ROOT / 'data/cars'
    out.mkdir(exist_ok=True)
    lines = ['// Generated by tools/car_surface.py', f'export const CAR_DENSITY = {DENSITY};',
             'export const IMPORTED_CARS = {']
    with TemporaryDirectory() as directory:
        for path in source_meshes(Path(directory)):
            print(path.stem, flush=True)
            lines.append(f"  '{path.stem}': {json.dumps(bake(path, out))},")
    lines.append('};\n')
    (RACER_ROOT / 'js/cars_data.js').write_text('\n'.join(lines))


if __name__ == '__main__':
    main()
