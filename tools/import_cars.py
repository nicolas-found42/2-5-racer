#!/usr/bin/env python3
"""Batch import cars from carmodels repo into 2-5-racer.

Reads a manifest of cars to import, converts each GLB to voxel data,
and generates js/cars_imported.js plus car spec entries.

Usage:
    python3 tools/import_cars.py

Manifest format (tools/import-manifest.json):
{
  "cars": [
    {
      "game": "ford-racing-2",
      "code": "FOCUS_WRC",
      "id": "focus_wrc",
      "name": "Focus WRC",
      "tag": "World Rally Championship winner.",
      "L": 28, "W": 14, "H": 12,
      "price": 18000,
      "power": 1.02, "top": 0.98, "grip": 1.05, "steer": 1.08, "loose": 1.10,
      "drive": "awd"
    }
  ]
}
"""

import json
import sys
from pathlib import Path

# Add tools dir to path for glb_to_voxel import
sys.path.insert(0, str(Path(__file__).parent))
from glb_geometry import read_glb, extract_geometry, transform_coordinates, compute_bounds
from glb_to_voxel import convert_glb_to_voxel

CARMODELS_ROOT = Path('/Users/nicolas/Documents/github/carmodels')
RACER_ROOT = Path(__file__).parent.parent


def get_car_metadata(code, game):
    """Look up car metadata from carmodels catalog."""
    catalog_path = CARMODELS_ROOT / 'dealership/dealership/catalog.json'
    if not catalog_path.exists():
        return None
    catalog = json.loads(catalog_path.read_text())
    for entry in catalog:
        entry_code = entry.get('code', '')
        entry_game = entry.get('game', '')
        if entry_game != game:
            continue
        # Direct match
        if entry_code == code:
            return entry
        # GT1: catalog has GT_SIMULATION__A_A7R, manifest has _a-a7r
        if game == 'gran-turismo':
            # Extract raw from catalog code and compare
            raw = entry_code.split('__')[-1] if '__' in entry_code else entry_code
            raw_file = '_' + raw.replace('_', '-').lower()
            if raw_file == code:
                return entry
        # MC3: catalog has MC3_VP_XXX
        if game == 'midnight-club-3-remix' and code in entry_code:
            return entry
    return None


def map_physics_stats(meta):
    """Map catalog metadata to game physics stats."""
    if not meta:
        return {'power': 1.0, 'top': 1.0, 'grip': 1.0, 'steer': 1.0, 'loose': 1.0, 'drive': 'rwd'}
    
    def safe_float(v, default):
        if v is None:
            return default
        try:
            return float(v)
        except (ValueError, TypeError):
            return default
    
    bhp = safe_float(meta.get('bhp'), 200)
    kg = safe_float(meta.get('kg'), 1200)
    top_speed = safe_float(meta.get('topSpeed'), 200)
    agility = safe_float(meta.get('agility'), 0.5)
    speed_rating = safe_float(meta.get('speed'), 0.5)
    weight_rating = safe_float(meta.get('weight'), 0.5)
    body_style = meta.get('bodyStyle') or 'coupe'
    
    # Power-to-weight ratio
    pwr = bhp / kg if kg > 0 else 0.15
    power = 0.8 + 0.5 * min(1, max(0, (pwr - 0.03) / (0.35 - 0.03)))
    
    # Top speed
    top = 0.8 + 0.5 * min(1, max(0, (top_speed - 100) / (350 - 100)))
    
    # Steering (agility is already 0-1)
    steer = 0.9 + 0.25 * agility
    
    # Grip (inverse of speed rating)
    grip = 1.15 - 0.3 * speed_rating
    
    # Loose ground (inverse of weight rating)
    loose = 1.2 - 0.4 * weight_rating
    
    # Drivetrain from body style
    drive_map = {
        'hatch': 'fwd', 'wagon': 'fwd', 'sedan': 'fwd', 'hatchback': 'fwd',
        'coupe': 'rwd', 'convertible': 'rwd',
        'suv': 'awd', 'truck': 'awd', 'van': 'awd', 'pickup': 'awd',
    }
    drive = drive_map.get(body_style.lower(), 'rwd')
    
    return {
        'power': round(power, 2),
        'top': round(top, 2),
        'grip': round(grip, 2),
        'steer': round(steer, 2),
        'loose': round(loose, 2),
        'drive': drive,
    }


def map_price(meta):
    """Map catalog group to price tier."""
    if not meta:
        return 8000
    group = meta.get('group', 'SPORT').upper()
    price_map = {
        'CLASSIC': 3000,
        'SPORT': 8000,
        'SUPER': 15000,
        'HYPER': 26000,
        'RALLY': 12000,
        'TRUCK': 10000,
    }
    return price_map.get(group, 8000)


def find_glb_path(game, code):
    """Find the GLB file path for a car based on game and code."""
    base = CARMODELS_ROOT / 'dealership/public' / game
    
    # Try direct path first
    direct = base / f'{code}.glb'
    if direct.exists():
        return direct
    
    # Game-specific path patterns
    if game == 'gran-turismo':
        p = base / 'simulation' / f'{code}.glb'
        if p.exists():
            return p
    elif game == 'gran-turismo-4':
        p = base / 'previews' / f'{code}.glb'
        if p.exists():
            return p
    elif game == 'midnight-club-3-remix':
        # Catalog code is MC3_VP_XXX, file is vp_xxx.glb in previews/
        if code.startswith('MC3_VP_'):
            fname = code.replace('MC3_VP_', 'vp_').lower() + '.glb'
            p = base / 'previews' / fname
            if p.exists():
                return p
        p = base / 'previews' / f'{code}.glb'
        if p.exists():
            return p
    
    # Try common subdirectories
    for subdir in ['simulation', 'previews', 'native']:
        p = base / subdir / f'{code}.glb'
        if p.exists():
            return p
    
    return None


def js_escape(s):
    """Escape a string for use in a JS single-quoted string literal."""
    return s.replace('\\', '\\\\').replace("'", "\\'")


def convert_car(car_spec):
    """Convert a single car and return its JS data + spec."""
    game = car_spec['game']
    code = car_spec['code']
    car_id = car_spec['id']

    glb_path = find_glb_path(game, code)
    if glb_path is None or not glb_path.exists():
        print(f'  Skipping {code}: GLB not found for {game}')
        return None

    print(f'  Converting {code} ({game})...')

    # Run conversion
    data = glb_path.read_bytes()
    doc, binary = read_glb(data)
    triangles = extract_geometry(doc, binary)
    triangles = transform_coordinates(triangles)
    bounds = compute_bounds(triangles)

    # Import the full conversion
    from glb_geometry import scale_to_grid, VOXELS_PER_METER
    from voxel_cleanup import fill_interior
    from voxel_colors import sample_colors, classify_voxels, identify_body_accent_colors
    from voxel_grid import VoxelGrid, rasterize_triangles

    triangles, L, W, H = scale_to_grid(triangles, bounds, VOXELS_PER_METER)
    grid = VoxelGrid(L, W, H)
    rasterize_triangles(triangles, grid, precision=0.1)
    palette, color_map = sample_colors(triangles, grid)
    classify_voxels(grid, color_map, palette)
    filled = fill_interior(grid)
    body_indices, accent_indices = identify_body_accent_colors(palette, color_map, grid)
    rle_data = grid.to_rle()

    solid_count = sum(1 for f in grid.flags if f > 0)
    print(f'    {L}x{W}x{H} grid, {solid_count} voxels (+{filled} filled), {len(palette)} colors, {len(rle_data)//3} RLE runs')
    print(f'    body indices: {sorted(body_indices)}, accent indices: {sorted(accent_indices)}')

    # Generate paint schemes. Each paint remaps body/accent palette indices
    # to new colors. The remap dict maps palette_index -> new_hex_color.
    def rgb_to_hex(rgb):
        r, g, b = rgb
        return (r << 16) | (g << 8) | b

    def hex_to_rgb(h):
        return ((h >> 16) & 255, (h >> 8) & 255, h & 255)

    # Get the original body/accent colors from the palette
    body_color = rgb_to_hex(palette[sorted(body_indices)[0]]) if body_indices else 0x888888
    acc_color = rgb_to_hex(palette[sorted(accent_indices)[0]]) if accent_indices else 0xffffff

    import colorsys

    def hue_shift(hex_color, shift):
        r, g, b = hex_to_rgb(hex_color)
        h, s, v = colorsys.rgb_to_hsv(r / 255.0, g / 255.0, b / 255.0)
        h = (h + shift) % 1.0
        r2, g2, b2 = colorsys.hsv_to_rgb(h, s, v)
        return (int(r2 * 255) << 16) | (int(g2 * 255) << 8) | int(b2 * 255)

    def make_remap(body_hex, acc_hex):
        """Build a remap dict: palette_index -> new_hex_color."""
        remap = {}
        for idx in body_indices:
            remap[idx] = body_hex
        for idx in accent_indices:
            remap[idx] = acc_hex
        return remap

    paints = [
        {'name': 'Factory', 'body': body_color, 'acc': acc_color, 'remap': {}},
        {'name': 'Rally', 'body': body_color, 'acc': 0xf0ede4, 'remap': make_remap(body_color, 0xf0ede4)},
        {'name': 'Midnight', 'body': 0x1d1d24, 'acc': acc_color, 'remap': make_remap(0x1d1d24, acc_color)},
        {'name': 'Sunset', 'body': hue_shift(body_color, 0.08), 'acc': 0xf6c42d, 'remap': make_remap(hue_shift(body_color, 0.08), 0xf6c42d)},
        {'name': 'Mint', 'body': 0x3fa66b, 'acc': 0xf0ede4, 'remap': make_remap(0x3fa66b, 0xf0ede4)},
    ]

    # Get metadata for physics stats
    meta = get_car_metadata(code, game)
    stats = map_physics_stats(meta)
    price = car_spec.get('price') or map_price(meta)
    name = car_spec.get('name') or (meta.get('name') if meta else code)
    tag = car_spec.get('tag') or (meta.get('bodyStyle', 'Race car') if meta else 'Imported race car')

    car_data = {
        'sx': L, 'sy': W, 'sz': H,
        'palette': palette,
        'body': sorted(body_indices),
        'acc': sorted(accent_indices),
        'data': rle_data,
    }

    car_spec_out = {
        'id': car_id,
        'name': name,
        'tag': tag,
        'price': price,
        'source': game,
        'code': code,
        **stats,
        'voxelData': car_id,
        'paints': paints,
    }

    return car_data, car_spec_out


def generate_js_output(all_car_data, all_specs):
    """Generate the complete js/cars_imported.js file."""
    lines = [
        "'use strict';",
        "// Generated by tools/import_cars.py — do not edit manually.",
        "// Source: carmodels repository (GLB models from racing games)",
        "",
        "const IMPORTED_CARS = {};",
        "",
    ]

    for car_id, data in all_car_data.items():
        palette_str = ', '.join(f'0x{r:02x}{g:02x}{b:02x}' for r, g, b in data['palette'])
        data_str = ', '.join(str(v) for v in data['data'])
        body_str = ', '.join(str(i) for i in data.get('body', []))
        acc_str = ', '.join(str(i) for i in data.get('acc', []))
        lines.append(f"IMPORTED_CARS['{car_id}'] = {{")
        lines.append(f"  sx: {data['sx']}, sy: {data['sy']}, sz: {data['sz']},")
        lines.append(f"  palette: [{palette_str}],")
        lines.append(f"  body: [{body_str}],")
        lines.append(f"  acc: [{acc_str}],")
        lines.append(f"  data: [{data_str}],")
        lines.append("};")
        lines.append("")

    output = '\n'.join(lines)
    output_path = RACER_ROOT / 'js/cars_imported.js'
    output_path.write_text(output)
    print(f'\nWrote {output_path} ({len(output)} bytes, {len(all_car_data)} cars)')

    # Also generate spec entries for 11_cars.js
    spec_lines = [
        "",
        "// ---------- imported cars (generated by tools/import_cars.py) ----------",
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

    spec_output = '\n'.join(spec_lines)
    spec_path = RACER_ROOT / 'tools/imported_specs.js.txt'
    spec_path.write_text(spec_output)
    print(f'Wrote {spec_path} (spec entries to paste into js/11_cars.js)')


def main():
    manifest_path = RACER_ROOT / 'tools/import-manifest.json'
    if not manifest_path.exists():
        print(f'Manifest not found: {manifest_path}')
        print('Creating default manifest...')
        default_manifest = {
            "cars": [
                {"game": "ford-racing-2", "code": "FOCUS_WRC", "id": "focus_wrc", "name": "Focus WRC", "L": 28, "W": 14, "H": 12},
                {"game": "ford-racing-2", "code": "COBRA", "id": "cobra", "name": "Cobra", "L": 28, "W": 14, "H": 11},
                {"game": "ford-racing-2", "code": "FORD_GT", "id": "ford_gt", "name": "Ford GT", "L": 29, "W": 14, "H": 11},
                {"game": "ford-racing-2", "code": "GRAN_TORINO", "id": "gran_torino", "name": "Gran Torino", "L": 30, "W": 14, "H": 12},
                {"game": "gran-turismo", "code": "_a-a7r", "id": "alpha_a7r", "name": "Alpha A7R", "L": 26, "W": 13, "H": 11},
            ]
        }
        manifest_path.write_text(json.dumps(default_manifest, indent=2))
        print(f'Created {manifest_path}')
    
    manifest = json.loads(manifest_path.read_text())
    print(f'Importing {len(manifest["cars"])} cars...')
    
    all_car_data = {}
    all_specs = []
    
    for car_spec in manifest['cars']:
        result = convert_car(car_spec)
        if result:
            car_data, spec = result
            all_car_data[car_spec['id']] = car_data
            all_specs.append(spec)
    
    if all_car_data:
        generate_js_output(all_car_data, all_specs)
        print(f'\nSuccessfully imported {len(all_car_data)} cars.')
        print('Next steps:')
        print('  1. Paste spec entries from tools/imported_specs.js.txt into js/11_cars.js')
        print('  2. Add buildImportedCarVox() and update carModel() in js/11_cars.js')
        print('  3. Add <script src="js/cars_imported.js"></script> to index.html')
    else:
        print('\nNo cars were imported.')


if __name__ == '__main__':
    main()
