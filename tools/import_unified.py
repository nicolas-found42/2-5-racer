#!/usr/bin/env python3
"""Unified car import: 5 cars per source game from frankenrace (.fr3d) + carmodels (.glb).

Uses the fixed pipeline:
- Outward-facing triangle color sampling (fixes wrong body colors)
- Interior hole filling (fixes see-through artifacts)
- Body/accent palette detection (enables working paint variants)
- fr3d material-based classification (more accurate than color heuristics)

Source games: ford-racing-2, gran-turismo, gran-turismo-4,
              midnight-club-3-remix, midnight-club-los-angeles
"""

import json
import sys
import math
from pathlib import Path
from collections import Counter

sys.path.insert(0, str(Path(__file__).parent))

from glb_geometry import read_glb, extract_geometry, transform_coordinates, compute_bounds, scale_to_grid, VOXELS_PER_METER
from voxel_cleanup import fill_interior, flood_fill_cavities, fill_surface_holes, remove_thin_protrusions, mode_filter_colors, remove_isolated_dark_voxels, smooth_surface_colors
from voxel_colors import sample_colors, classify_voxels, identify_body_accent_colors
from voxel_grid import VoxelGrid, rasterize_triangles
from fr3d_parser import (
    read_fr3d_car, fr3d_to_triangles, transform_fr3d_coordinates,
    classify_fr3d_materials, MAT_PAINT, MAT_GLASS, MAT_TIRE, MAT_TRIM,
    MAT_CHROME, MAT_RIM, MAT_HEADLAMP, MAT_TAILLIGHT, MAT_REVERSE,
    MAT_LIVERY, MAT_REFLECTOR,
)

CARMODELS_ROOT = Path('/Users/nicolas/Documents/github/carmodels')
FRANKENRACE_ROOT = Path(__file__).resolve().parents[2] / 'frankenrace'
RACER_ROOT = Path(__file__).parent.parent

CARS_PER_GAME = 5

# Curated picks: 5 cars per source game, chosen for variety and visual clarity
CURATED_PICKS = {
    'ford-racing-2': ['49_coupe', 'cobra', 'ford_gt', 'focus_wrc', 'f150'],
    'gran-turismo': ['gt_simulation_a_a7r', 'gt_simulation_a_ian', 'gt_simulation_hnsnn', 'gt_simulation_c_30n', 'gt_simulation_d_pgr'],
    'gran-turismo-4': ['gt4_ac_0014', 'gt4_alfa0001', 'gt4_asl_0001', 'gt4_bmw_0002', 'gt4_ford0014'],
    'midnight-club-3-remix': ['mc3_vp_350z_04', 'mc3_vp_charger_69', 'mc3_vp_belair_57', 'mc3_vp_skyline_02', 'mc3_vp_corvette_68'],
    'midnight-club-los-angeles': ['mcla_vp_aud_r8_08', 'mcla_vp_chv_camaross_69', 'mcla_vp_lam_miura_71', 'mcla_vp_mit_eclipse_99', 'mcla_vp_vw_golf_83'],
}

# Display names for curated picks
DISPLAY_NAMES = {
    '49_coupe': 'FORD 49',
    'cobra': 'SVT COBRA',
    'ford_gt': 'FORD GT',
    'focus_wrc': 'FOCUS WRC',
    'f150': 'F-150 FLARESIDE',
    'gt_simulation_a_a7r': 'RX-7 A-spec LM',
    'gt_simulation_a_ian': 'EUNOS ROADSTER',
    'gt_simulation_hnsnn': 'NSX TypeS Zero',
    'gt_simulation_c_30n': 'CAMARO Z28 30th',
    'gt_simulation_d_pgr': 'VIPER GTS-R',
    'gt4_ac_0014': 'AC 427 S/C 66',
    'gt4_alfa0001': 'ALFA ROMEO GTA 65',
    'gt4_asl_0001': 'ARTA GARAeya 03',
    'gt4_bmw_0002': 'BMW 120i 04',
    'gt4_ford0014': 'FORD GT 04',
    'mc3_vp_350z_04': 'NISSAN 350Z',
    'mc3_vp_charger_69': 'CHARGER 69',
    'mc3_vp_belair_57': 'BELAIR 57',
    'mc3_vp_skyline_02': 'SKYLINE R34',
    'mc3_vp_corvette_68': 'CORVETTE 68',
    'mcla_vp_aud_r8_08': 'AUDI R8',
    'mcla_vp_chv_camaross_69': 'CAMARO SS 69',
    'mcla_vp_lam_miura_71': 'LAMBORGHINI MIURA',
    'mcla_vp_mit_eclipse_99': 'MITSUBISHI ECLIPSE',
    'mcla_vp_vw_golf_83': 'VW GOLF GTI',
}

# Physics stats per source game (simplified tier system)
GAME_STATS = {
    'ford-racing-2': {'power': 1.0, 'top': 0.95, 'grip': 1.0, 'steer': 1.05, 'loose': 1.0, 'drive': 'rwd'},
    'gran-turismo': {'power': 1.0, 'top': 1.0, 'grip': 1.0, 'steer': 1.02, 'loose': 1.0, 'drive': 'rwd'},
    'gran-turismo-4': {'power': 1.05, 'top': 1.0, 'grip': 1.0, 'steer': 1.02, 'loose': 1.0, 'drive': 'rwd'},
    'midnight-club-3-remix': {'power': 1.1, 'top': 1.0, 'grip': 0.98, 'steer': 1.02, 'loose': 1.0, 'drive': 'rwd'},
    'midnight-club-los-angeles': {'power': 1.15, 'top': 1.05, 'grip': 0.98, 'steer': 1.0, 'loose': 1.0, 'drive': 'rwd'},
}

GAME_PRICES = {
    'ford-racing-2': 3000,
    'gran-turismo': 8000,
    'gran-turismo-4': 8000,
    'midnight-club-3-remix': 12000,
    'midnight-club-los-angeles': 15000,
}


def find_fr3d_path(game, car_id):
    """Find .fr3d file in frankenrace repo."""
    base = FRANKENRACE_ROOT / 'assets3d' / 'cars' / game
    p = base / f'{car_id}.fr3d'
    if p.exists():
        return p
    return None


def find_glb_path(game, car_id):
    """Find .glb file in carmodels repo (fallback)."""
    base = CARMODELS_ROOT / 'dealership' / 'public' / game
    # Try various patterns
    for pattern in [f'{car_id}.glb', f'{car_id.upper()}.glb']:
        p = base / pattern
        if p.exists():
            return p
    for subdir in ['simulation', 'previews', 'native']:
        for pattern in [f'{car_id}.glb', f'{car_id.upper()}.glb']:
            p = base / subdir / pattern
            if p.exists():
                return p
    return None


def convert_fr3d_car(path, car_id):
    """Convert a .fr3d car to voxel data using the fixed pipeline."""
    print(f'  [fr3d] {path.name}')
    car = read_fr3d_car(path)
    triangles = fr3d_to_triangles(car)
    triangles = transform_fr3d_coordinates(triangles)
    bounds = compute_bounds(triangles)

    triangles, L, W, H = scale_to_grid(triangles, bounds, VOXELS_PER_METER)
    grid = VoxelGrid(L, W, H)
    rasterize_triangles(triangles, grid, precision=0.01)
    palette, color_map = sample_colors(triangles, grid)

    # Use fr3d material-based classification (more accurate)
    classify_fr3d_materials(grid, color_map, palette, triangles)

    filled = fill_interior(grid)
    cavities = flood_fill_cavities(grid)
    holes = fill_surface_holes(grid)
    strays = remove_thin_protrusions(grid)
    denoised = mode_filter_colors(grid, passes=2)
    smoothed = smooth_surface_colors(grid, palette, passes=1)
    dark_cleaned = remove_isolated_dark_voxels(grid, palette)
    body_indices, accent_indices = identify_body_accent_colors(palette, color_map, grid)
    rle_data = grid.to_rle()

    solid = sum(1 for f in grid.flags if f > 0)
    print(f'    {L}x{W}x{H}, {solid} voxels (+{filled} filled, +{cavities} cavities, +{holes} holes, -{strays} strays, {denoised} denoised, {smoothed} smoothed, {dark_cleaned} dark-cleaned), {len(palette)} colors')
    print(f'    body: {sorted(body_indices)}, acc: {sorted(accent_indices)}')

    return {
        'sx': L, 'sy': W, 'sz': H,
        'palette': palette,
        'body': sorted(body_indices),
        'acc': sorted(accent_indices),
        'data': rle_data,
    }, len(triangles)


def convert_glb_car(path, car_id):
    """Convert a .glb car to voxel data using the fixed pipeline."""
    print(f'  [glb] {path.name}')
    data = path.read_bytes()
    doc, binary = read_glb(data)
    triangles = extract_geometry(doc, binary)
    triangles = transform_coordinates(triangles)
    bounds = compute_bounds(triangles)

    triangles, L, W, H = scale_to_grid(triangles, bounds, VOXELS_PER_METER)
    grid = VoxelGrid(L, W, H)
    rasterize_triangles(triangles, grid, precision=0.01)
    palette, color_map = sample_colors(triangles, grid)
    classify_voxels(grid, color_map, palette)
    filled = fill_interior(grid)
    cavities = flood_fill_cavities(grid)
    holes = fill_surface_holes(grid)
    strays = remove_thin_protrusions(grid)
    denoised = mode_filter_colors(grid, passes=2)
    smoothed = smooth_surface_colors(grid, palette, passes=1)
    dark_cleaned = remove_isolated_dark_voxels(grid, palette)
    body_indices, accent_indices = identify_body_accent_colors(palette, color_map, grid)
    rle_data = grid.to_rle()

    solid = sum(1 for f in grid.flags if f > 0)
    print(f'    {L}x{W}x{H}, {solid} voxels (+{filled} filled, +{cavities} cavities, +{holes} holes, -{strays} strays, {denoised} denoised, {smoothed} smoothed, {dark_cleaned} dark-cleaned), {len(palette)} colors')
    print(f'    body: {sorted(body_indices)}, acc: {sorted(accent_indices)}')

    return {
        'sx': L, 'sy': W, 'sz': H,
        'palette': palette,
        'body': sorted(body_indices),
        'acc': sorted(accent_indices),
        'data': rle_data,
    }, len(triangles)


def make_paints(body_indices, accent_indices, palette):
    """Generate 5 paint variants with working remaps."""
    def rgb_to_hex(rgb):
        r, g, b = rgb
        return (r << 16) | (g << 8) | b

    def hex_to_rgb(h):
        return ((h >> 16) & 255, (h >> 8) & 255, h & 255)

    import colorsys

    def hue_shift(hex_color, shift):
        r, g, b = hex_to_rgb(hex_color)
        h, s, v = colorsys.rgb_to_hsv(r / 255.0, g / 255.0, b / 255.0)
        h = (h + shift) % 1.0
        r2, g2, b2 = colorsys.hsv_to_rgb(h, s, v)
        return (int(r2 * 255) << 16) | (int(g2 * 255) << 8) | int(b2 * 255)

    body_color = rgb_to_hex(palette[body_indices[0]]) if body_indices else 0x888888
    acc_color = rgb_to_hex(palette[accent_indices[0]]) if accent_indices else 0xffffff

    def make_remap(b_hex, a_hex):
        remap = {}
        for idx in body_indices:
            remap[idx] = b_hex
        for idx in accent_indices:
            remap[idx] = a_hex
        return remap

    return [
        {'name': 'Factory', 'body': body_color, 'acc': acc_color, 'remap': {}},
        {'name': 'Rally', 'body': body_color, 'acc': 0xf0ede4, 'remap': make_remap(body_color, 0xf0ede4)},
        {'name': 'Midnight', 'body': 0x1d1d24, 'acc': acc_color, 'remap': make_remap(0x1d1d24, acc_color)},
        {'name': 'Sunset', 'body': hue_shift(body_color, 0.08), 'acc': 0xf6c42d, 'remap': make_remap(hue_shift(body_color, 0.08), 0xf6c42d)},
        {'name': 'Mint', 'body': 0x3fa66b, 'acc': 0xf0ede4, 'remap': make_remap(0x3fa66b, 0xf0ede4)},
    ]


def js_escape(s):
    return s.replace('\\', '\\\\').replace("'", "\\'")


def main():
    all_car_data = {}
    all_specs = []

    for game, car_ids in CURATED_PICKS.items():
        print(f'\n=== {game} ===')
        stats = GAME_STATS.get(game, {'power': 1.0, 'top': 1.0, 'grip': 1.0, 'steer': 1.0, 'loose': 1.0, 'drive': 'rwd'})
        price = GAME_PRICES.get(game, 8000)

        for car_id in car_ids:
            # Try fr3d first, fall back to glb
            fr3d_path = find_fr3d_path(game, car_id)
            glb_path = find_glb_path(game, car_id)

            result = None
            source_format = None
            if fr3d_path:
                result, tri_count = convert_fr3d_car(fr3d_path, car_id)
                source_format = 'fr3d'
            elif glb_path:
                result, tri_count = convert_glb_car(glb_path, car_id)
                source_format = 'glb'
            else:
                print(f'  SKIP {car_id}: not found in either repo')
                continue

            car_data, _ = result if isinstance(result, tuple) else (result, None)
            all_car_data[car_id] = car_data

            paints = make_paints(car_data['body'], car_data['acc'], car_data['palette'])
            name = DISPLAY_NAMES.get(car_id, car_id.replace('_', ' ').upper())

            all_specs.append({
                'id': car_id,
                'name': name,
                'tag': game,
                'price': price,
                'source': game,
                'code': car_id,
                **stats,
                'voxelData': car_id,
                'paints': paints,
            })

    # Generate js/cars_imported.js
    lines = [
        "'use strict';",
        "// Generated by tools/import_unified.py — do not edit manually.",
        "// Sources: frankenrace (.fr3d) + carmodels (.glb)",
        "",
        "const IMPORTED_CARS = {};",
        "",
    ]
    for car_id, data in all_car_data.items():
        palette_str = ', '.join(f'0x{r:02x}{g:02x}{b:02x}' for r, g, b in data['palette'])
        data_str = ', '.join(str(v) for v in data['data'])
        body_str = ', '.join(str(i) for i in data['body'])
        acc_str = ', '.join(str(i) for i in data['acc'])
        lines.append(f"IMPORTED_CARS['{car_id}'] = {{")
        lines.append(f"  sx: {data['sx']}, sy: {data['sy']}, sz: {data['sz']},")
        lines.append(f"  palette: [{palette_str}],")
        lines.append(f"  body: [{body_str}],")
        lines.append(f"  acc: [{acc_str}],")
        lines.append(f"  data: [{data_str}],")
        lines.append("};")
        lines.append("")

    output = '\n'.join(lines)
    out_path = RACER_ROOT / 'js' / 'cars_imported.js'
    out_path.write_text(output)
    print(f'\nWrote {out_path} ({len(output)} bytes, {len(all_car_data)} cars)')

    # Generate spec entries
    spec_lines = [
        "",
        "// ---------- imported cars (generated by tools/import_unified.py) ----------",
        "const IMPORTED_CAR_SPECS = [",
    ]
    for spec in all_specs:
        paints_js = ', '.join(
            f"{{ name: '{js_escape(p['name'])}', body: 0x{p['body']:06x}, acc: 0x{p['acc']:06x}, remap: {{{', '.join(f'{k}: 0x{v:06x}' for k, v in p.get('remap', {}).items())}}} }}"
            for p in spec['paints']
        )
        spec_lines.append(f"  {{ id: '{js_escape(spec['id'])}', name: '{js_escape(spec['name'])}', tag: '{js_escape(spec['tag'])}',")
        spec_lines.append(f"    price: {spec['price']}, source: '{js_escape(spec['source'])}', code: '{js_escape(spec['code'])}',")
        spec_lines.append(f"    power: {spec['power']}, top: {spec['top']}, grip: {spec['grip']}, steer: {spec['steer']}, loose: {spec['loose']}, drive: '{js_escape(spec['drive'])}',")
        spec_lines.append(f"    voxelData: '{js_escape(spec['voxelData'])}', paints: [{paints_js}] }},")
    spec_lines.append("];")
    spec_lines.append("")

    spec_path = RACER_ROOT / 'tools' / 'imported_specs.js.txt'
    spec_path.write_text('\n'.join(spec_lines))
    print(f'Wrote {spec_path}')

    print(f'\nDone: {len(all_car_data)} cars imported')


if __name__ == '__main__':
    main()
