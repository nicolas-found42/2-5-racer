#!/usr/bin/env python3
"""Sanitize car display names and assign in-universe vehicle categories.

Removes all source-game identifiers, internal model codes, OCR typos,
region tags, and inconsistent year/casing styles from js/cars_catalog.js
so every vehicle in the dealership presents as part of one cohesive game.

Usage:
    python3 tools/sanitize_car_names.py --report   # preview changes & stats
    python3 tools/sanitize_car_names.py --write    # update js/cars_catalog.js
    python3 tools/sanitize_car_names.py --check    # verify js/cars_catalog.js is clean
"""

from __future__ import annotations

import argparse
import json
import re
import sys
from collections import Counter
from pathlib import Path

RACER_ROOT = Path(__file__).resolve().parent.parent
CATALOG_PATH = RACER_ROOT / 'js' / 'cars_catalog.js'
MESH_DATA_PATH = RACER_ROOT / 'js' / 'cars_data.js'
ROWS_PER_LINE = 2  # keeps the 1,262-car data files well under 1,000 lines
CATALOG_STATS = ('price', 'power', 'top', 'grip', 'steer', 'drive')
CATALOG_FIELDS = ('id', 'name', 'category', *CATALOG_STATS)
MESH_FIELDS = ('factory', 'sx', 'sy', 'sz', 'version')

# Explicit names for the 2 internal codes without a named *n sibling.
CODE_OVERRIDES = {
    'gt_simulation_a_odn': 'Mazda Roadster',
    'gt_simulation_c_67n': "Chevrolet Corvette Stingray '67",
    '49_coupe': "Ford '49 Coupe",
    '49_coupe_movie': "Ford '49 Coupe Special",
    'fortynine': 'Ford Forty-Nine Concept',
    'cobra': 'Ford SVT Mustang Cobra',
    'focus_wrc': 'Ford Focus WRC',
    'focus_fr200': 'Ford Focus FR200',
    'focus_svt': 'Ford Focus SVT',
    'f150': 'Ford F-150 Flareside 4x4',
    'f150_2004': "Ford F-150 FX4 '04",
    'f350': 'Ford F-350 XLT Sport',
    'f100_1956': "Ford F-100 '56",
    'f100_1965': "Ford F-100 '65",
    'crown_victoria': 'Ford Crown Victoria',
    'ex': 'Ford EX Concept',
    'explorer': 'Ford Explorer Sport Trac XLT',
    'fr500': 'Ford Mustang FR500',
    'gran_torino': "Ford Gran Torino '76",
    'mustang_68': "Ford Mustang '68",
    'mustang_68b': "Ford Mustang Fastback '68",
    'mustang_concept': 'Ford Mustang GT Concept',
    'powerstroke': 'Ford F-250 Power Stroke',
    'thunderbird': "Ford Thunderbird '55",
    'thunderbird_2002': "Ford Thunderbird '02",
    'thunderbird_movie': "Ford Thunderbird Special '02",
    'mcla_vp_chv_police_96': "Chevrolet Caprice Police '96",
    'mcla_vp_duc_999r_06': "Ducati 999R '06",
    'mcla_vp_duc_monster_s4r_07': "Ducati Monster S4R '07",
    'mcla_vp_kaw_ninja_zx14_06': "Kawasaki Ninja ZX-14 '06",
    'mcla_vpd_duc_1098_07': "Ducati 1098 '07",
    'mcla_vp_frd_boss302_69': "Ford Mustang Boss 302 '69",
    'mcla_vp_frd_gt_06': "Ford GT '06",
    'mcla_vp_vw_golf_83': "Volkswagen Golf GTI '83",
    'mcla_vp_vw_golf_07': "Volkswagen Golf R32 '07",
    'mcla_vp_vw_scirocco_88': "Volkswagen Scirocco '88",
    'mc3_vp_wcc_cfl_03': "West Coast Choppers CFL '03",
    'mc3_vp_wcc_eldiablo_r_03': "West Coast Choppers El Diablo Rigid '03",
    'mc3_vp_wcc_eldiablo_st_00': "West Coast Choppers El Diablo Softail '00",
    'mc3_vp_skully_01': "Chopper Skully '01",
    'mc3_vp_gto_68': "Pontiac GTO '68",
    'mc3_vp_gto_70': "Pontiac GTO '70",
    'mc3_vp_h2_03': "Hummer H2 '03",
    'mc3_vp_d_fx45_05': "Infiniti FX45 '05",
    'lightning_svt': 'Ford SVT F-150 Lightning',
    'gt4_org_0001': "Formula GP '04",
    'gt4_hond0020': "Honda HSC Concept '03",
    'gt4_ruf_0005': "RUF CTR Yellowbird '87",
    'gt4_niss0029': "Nissan Skyline GT-R Race Edition '01",
    'gt4_niss0088': "Nissan Skyline GT-R Pace Car '01",
}

# Preserve automotive acronyms, model codes, Roman numerals, and brand casing.
PRESERVE_TOKENS = {
    'ac': 'AC', 'amg': 'AMG', 'arta': 'ARTA', 'awd': 'AWD', 'bmw': 'BMW',
    'cfl': 'CFL', 'cr-x': 'CR-X', 'crx': 'CR-X', 'cvt': 'CVT', 'db7': 'DB7',
    'db9': 'DB9', 'dc2': 'DC2', 'dc5': 'DC5', 'dohc': 'DOHC', 'dtm': 'DTM',
    'dx': 'DX', 'e55': 'E55', 'eg': 'EG', 'ek': 'EK', 'es': 'ES', 'evo': 'Evo',
    'ex': 'EX', 'f-100': 'F-100', 'f-150': 'F-150', 'f-250': 'F-250', 'f-350': 'F-350',
    'fc': 'FC', 'fd': 'FD', 'ff': 'FF', 'fr': 'FR', 'fr200': 'FR200', 'fr500': 'FR500',
    'fwd': 'FWD', 'fx4': 'FX4', 'g35': 'G35', 'gc': 'GC', 'gd': 'GD', 'glx': 'GLX', 'gmc': 'GMC', 'hsc': 'HSC', 'ctr': 'CTR',
    'gs': 'GS', 'gs-r': 'GS-R', 'gs300': 'GS300', 'gsr': 'GSR', 'gt': 'GT',
    'gt-four': 'GT-Four', 'gt-r': 'GT-R', 'gt-s': 'GT-S', 'gt-t': 'GT-T',
    'gt-x': 'GT-X', 'gt1': 'GT1', 'gt2': 'GT2', 'gt3': 'GT3', 'gt40': 'GT40',
    'gta': 'GTA', 'gti': 'GTI', 'gto': 'GTO', 'gtr': 'GT-R', 'gts': 'GTS',
    'gts-r': 'GTS-R', 'gts-t': 'GTS-t', 'gts25': 'GTS25', 'gts25t': 'GTS25t',
    'gts4': 'GTS4', 'gtx': 'GTX', 'hf': 'HF', 'hks': 'HKS', 'hse': 'HSE',
    'hsv': 'HSV', 'ii': 'II', 'iii': 'III', 'iroc-z': 'IROC-Z', 'is200': 'IS200',
    'is300': 'IS300', 'iv': 'IV', 'ix': 'IX', 'jgtc': 'JGTC', 'le': 'LE',
    'lm': 'LM', 'lmp': 'LMP', 'ls': 'LS', 'lx': 'LX', 'm3': 'M3', 'm5': 'M5',
    'mgf': 'MGF', 'mr': 'MR', 'mr-s': 'MR-S', 'mr2': 'MR2', 'mx-5': 'MX-5',
    'na': 'NA', 'nb': 'NB', 'nc': 'NC', 'nismo': 'NISMO', 'nsx': 'NSX',
    'r31': 'R31', 'r32': 'R32', 'r33': 'R33', 'r34': 'R34', 'r8': 'R8',
    'rl': 'RL', 'rr': 'RR', 'rs': 'RS', 'rs-r': 'RS-R', 'rs200': 'RS200',
    'rs4': 'RS4', 'rs6': 'RS6', 'rsx': 'RSX', 'ruf': 'RUF', 'rwd': 'RWD',
    'rx-7': 'RX-7', 'rx-8': 'RX-8', 'rx7': 'RX-7', 'rx8': 'RX-8',
    's/c': 'S/C', 's13': 'S13', 's14': 'S14', 's15': 'S15', 's2000': 'S2000',
    's281': 'S281', 's3': 'S3', 's4': 'S4', 's4r': 'S4R', 's5': 'S5', 's6': 'S6',
    's600': 'S600', 's7': 'S7', 'sc': 'SC', 'sc300': 'SC300', 'sc430': 'SC430',
    'se': 'SE', 'si': 'Si', 'sir': 'SiR', 'sl': 'SL', 'sl500': 'SL500',
    'sl55': 'SL55', 'sl65': 'SL65', 'slk': 'SLK', 'slr': 'SLR', 'sr-xx': 'SR-XX',
    'sr4': 'SR4', 'srt': 'SRT', 'srt-4': 'SRT-4', 'srt4': 'SRT-4', 'ss': 'SS',
    'ss-ii': 'SS-II', 'ss1000': 'SS1000', 'st': 'ST', 'sti': 'STi', 'suv': 'SUV',
    'svt': 'SVT', 'svx': 'SVX', 'sx': 'SX', 't/a': 'T/A', 'tl': 'TL',
    'tr-xx': 'TR-XX', 'trd': 'TRD', 'tsx': 'TSX', 'tt': 'TT', 'tvr': 'TVR',
    'v': 'V', 'v-spec': 'V-Spec', 'v10': 'V10', 'v12': 'V12', 'v16': 'V16',
    'v6': 'V6', 'v8': 'V8', 'vi': 'VI', 'vii': 'VII', 'viii': 'VIII',
    'vr-4': 'VR-4', 'vr4': 'VR-4', 'vtec': 'VTEC', 'vvt-i': 'VVT-i', 'vw': 'VW',
    'wcc': 'WCC', 'wrc': 'WRC', 'wrx': 'WRX', 'x': 'X', 'x4': 'X4', 'xj': 'XJ',
    'xj220': 'XJ220', 'xk': 'XK', 'xkr': 'XKR', 'xlr-v': 'XLR-V', 'xlt': 'XLT',
    'xr8': 'XR8', 'z06': 'Z06', 'z28': 'Z28', 'z4': 'Z4', 'z8': 'Z8',
    'zr-1': 'ZR-1', 'zx-14': 'ZX-14', '180sx': '180SX', '240sx': '240SX',
    '280z': '280Z', '2wd': '2WD', '3000gt': '3000GT', '300c': '300C',
    '300zx': '300ZX', '350z': '350Z', '4wd': '4WD', '4x4': '4x4', '999r': '999R',
    'ae86': 'AE86', 'cl55': 'CL55', 'cl65': 'CL65', 'clk': 'CLK', 'clk55': 'CLK55',
    'clk63': 'CLK63', 'c63': 'C63', 'a3': 'A3', 'a4': 'A4', 'a6': 'A6',
    'cts-v': 'CTS-V', 'ctsv': 'CTS-V', 'gto': 'GTO', 'nsx-r': 'NSX-R',
    'mclaren': 'McLaren', 'alfaromeo': 'Alfa Romeo', 'amuse': 'Amuse',
    'mugen': 'Mugen', 'spoon': 'Spoon', 'mines': "Mine's", 'tommykaira': 'Tommykaira',
    'autobianchi': 'Autobianchi', 'citroen': 'Citroen', 'daihatsu': 'Daihatsu',
    'mitsubishi': 'Mitsubishi', 'volkswagen': 'Volkswagen', 'lamborghini': 'Lamborghini',
    'mercedes-benz': 'Mercedes-Benz', 'aston': 'Aston', 'chevrolet': 'Chevrolet',
    'pontiac': 'Pontiac', 'cadillac': 'Cadillac', 'chrysler': 'Chrysler',
    'plymouth': 'Plymouth', 'oldsmobile': 'Oldsmobile', 'lincoln': 'Lincoln',
    'mercury': 'Mercury', 'saleen': 'Saleen', 'shelby': 'Shelby', 'subaru': 'Subaru',
    'suzuki': 'Suzuki', 'toyota': 'Toyota', 'nissan': 'Nissan', 'mazda': 'Mazda',
    'honda': 'Honda', 'acura': 'Acura', 'infiniti': 'Infiniti', 'lexus': 'Lexus',
    'hyundai': 'Hyundai', 'peugeot': 'Peugeot', 'renault': 'Renault', 'lancia': 'Lancia',
    'fiat': 'Fiat', 'ferrari': 'Ferrari', 'pagani': 'Pagani', 'lotus': 'Lotus',
    'jaguar': 'Jaguar', 'mini': 'Mini', 'opel': 'Opel', 'vauxhall': 'Vauxhall',
    'volvo': 'Volvo', 'saab': 'Saab', 'audi': 'Audi', 'dodge': 'Dodge',
    'ford': 'Ford', 'buick': 'Buick', 'hummer': 'Hummer', 'jeep': 'Jeep',
    'ducati': 'Ducati', 'kawasaki': 'Kawasaki', 'aprilia': 'Aprilia',
}

# Prefix make when well-known models omit their manufacturer.
MAKE_INFERENCES = [
    (re.compile(r'^(350Z|300ZX|240SX|180SX|280Z|Skyline|Silvia|Fairlady|GT-R)\b', re.I), 'Nissan'),
    (re.compile(r'^(RX-7|RX-8|MX-5|Eunos|Demio|Savanna|Cosmo|Roadster)\b', re.I), 'Mazda'),
    (re.compile(r'^(Supra|AE86|Celica|Soarer|MR2|MR-S|Chaser|Trueno|Levin|Castrol Supra|Altezza)\b', re.I), 'Toyota'),
    (re.compile(r'^(NSX|Civic|Integra|Prelude|S2000|Accord|CR-X|Beat|Del Sol)\b', re.I), 'Honda'),
    (re.compile(r'^(Lancer|GTO|3000GT|Eclipse|FTO|Galant|Mirage)\b', re.I), 'Mitsubishi'),
    (re.compile(r'^(Impreza|Alcyone|Legacy|WRX)\b', re.I), 'Subaru'),
    (re.compile(r'^(Camaro|Corvette|Bel Air|Chevelle|Impala|Malibu|Cobalt|Monte Carlo|El Camino|Silverado|Tahoe|Suburban|SSR)\b', re.I), 'Chevrolet'),
    (re.compile(r'^(Charger|Challenger|Viper|RAM|SRT-4|Neon|Stealth|Intrepid)\b', re.I), 'Dodge'),
    (re.compile(r'^(Mustang|Focus|Taurus|Thunderbird|Gran Torino|Crown Victoria|Explorer|F-100|F-150|F-250|F-350|Boss 302|SVT Cobra|Ford)\b', re.I), 'Ford'),
    (re.compile(r'^(GTO|Firebird|Trans Am|Solstice|Grand Prix)\b', re.I), 'Pontiac'),
    (re.compile(r'^(Grand National|Riviera|GNX)\b', re.I), 'Buick'),
    (re.compile(r'^(Escalade|CTS-V|XLR-V|Sixteen|Cien|Fleetwood)\b', re.I), 'Cadillac'),
    (re.compile(r'^(Yukon|Sierra|Syclone|Typhoon)\b', re.I), 'GMC'),
    (re.compile(r'^(300C|Crossfire|ME Four-Twelve|PT Cruiser)\b', re.I), 'Chrysler'),
    (re.compile(r'^(Murcielago|Gallardo|Miura|Diablo|Countach)\b', re.I), 'Lamborghini'),
    (re.compile(r'^(SLR McLaren|SL500|SL55|SL65|CL55|CL65|CLK|S600|G55)\b', re.I), 'Mercedes-Benz'),
    (re.compile(r'^(DB7|DB9|Vantage|Vanquish)\b', re.I), 'Aston Martin'),
    (re.compile(r'^(S7|S281)\b', re.I), 'Saleen'),
    (re.compile(r'^(Range Rover|HSE|LR3)\b', re.I), 'Land Rover'),
    (re.compile(r'^(Monster|999R|1098|SS1000)\b', re.I), 'Ducati'),
    (re.compile(r'^(Ninja|ZX-14)\b', re.I), 'Kawasaki'),
    (re.compile(r'^(Mille|RSV)\b', re.I), 'Aprilia'),
    (re.compile(r'^(El Diablo|CFL)\b', re.I), 'West Coast Choppers'),
    (re.compile(r'^(Golf|Scirocco|Beetle|Jetta|Passat|R32)\b', re.I), 'Volkswagen'),
    (re.compile(r'^(R8|RS4|RS6|S4|S5|TT|Quattro)\b', re.I), 'Audi'),
]

# Source-game strings that must never appear in user-facing names or metadata.
FORBIDDEN_GAME_PATTERNS = re.compile(
    r'gran\s*turismo|granturismo|polyphony|forza|midnight\s*club|ford\s*racing|'
    r'\b(ford-racing-2|gran-turismo-4|gran-turismo|midnight-club-3-remix|midnight-club-los-angeles|'
    r'frankenrace|carmodels|fr2|gt4|mc3|mcla|dub)\b|^_[a-z0-9\-]+$',
    re.I,
)


def _format_token(tok: str) -> str:
    # Preserve leading/trailing parens or quotes while formatting inner word
    m = re.match(r'^([(\["\']*)(.*?)([)\],"\']*)$', tok)
    if not m:
        return tok
    pre, core, post = m.groups()
    if not core:
        return tok
    low = core.lower()
    if low in PRESERVE_TOKENS:
        return pre + PRESERVE_TOKENS[low] + post
    # Keep years like '98 or 1998
    if re.match(r"^'?\d{2,4}$", core):
        return pre + core + post
    # Keep model numbers / displacements like 2.5GT-T, 3.0i, 1600VE, 120i, 200SX
    if re.match(r'^\d+(\.\d+)?[a-zA-Z\-/]+$', core):
        parts = re.split(r'([\-/])', core)
        out = []
        for p in parts:
            if p in ('-', '/'):
                out.append(p)
            elif p.lower() in PRESERVE_TOKENS:
                out.append(PRESERVE_TOKENS[p.lower()])
            else:
                out.append(p)
        return pre + ''.join(out) + post
    # Hyphenated words
    if '-' in core and low not in PRESERVE_TOKENS:
        return pre + '-'.join(_format_token(p) for p in core.split('-')) + post
    # Slash words
    if '/' in core and low not in PRESERVE_TOKENS:
        return pre + '/'.join(_format_token(p) for p in core.split('/')) + post
    # ALL-CAPS words > 1 char -> Title Case
    if core.isupper() and len(core) > 1:
        return pre + core[0] + core[1:].lower() + post
    # Lowercase words -> Title Case (keep small connectors lowercase if desired, or capitalize)
    if core.islower():
        return pre + core[0].upper() + core[1:] + post
    return pre + core + post


def _extract_and_normalize_year(name: str) -> tuple[str, str | None]:
    """Extract a model year and return (name_without_year, "'YY" or None)."""
    # Leading 4-digit year: "2000 Ford Falcon XR8" -> ("Ford Falcon XR8", "'00")
    m = re.match(r'^(18|19|20)(\d{2})\s+(.+)$', name)
    if m:
        return m.group(3).strip(), "'" + m.group(2)
    # Leading 'YY year: "'55 THUNDERBIRD" -> ("THUNDERBIRD", "'55")
    m = re.match(r"^'(\d{2})\s+(.+)$", name)
    if m:
        return m.group(2).strip(), "'" + m.group(1)
    # Embedded 'YY year: "180SX '94 TypeX" or "Nissan 350Z '04"
    m = re.search(r"\s+'(\d{2})(?=\s|$)", name)
    if m:
        cleaned = (name[:m.start()] + name[m.end():]).strip()
        return cleaned, "'" + m.group(1)
    # Bare trailing 2-digit year on classic/short names like "CHARGER 69", "AC 427 S/C 66", "FORD GT 04"
    m = re.search(r'\s+(\d{2})$', name)
    if m:
        yy = int(m.group(1))
        if (yy >= 49 and yy <= 99) or (yy <= 12):
            # Avoid stripping model numbers like "F40", "S7", "911", "R34", "350Z", "00" on non-years
            prefix = name[:m.start()].strip()
            if not re.search(r'\b(Type|Mark|Mk|Series|Evo|Model|No\.?|#)$', prefix, re.I):
                return prefix, "'" + m.group(1)
    return name, None


def sanitize_single_name(car_id: str, raw_name: str, by_id: dict[str, dict]) -> str:
    """Clean one raw vehicle name without duplicate disambiguation."""
    if car_id in CODE_OVERRIDES:
        return CODE_OVERRIDES[car_id]

    name = (raw_name or '').strip()

    # 1. Resolve GT1 internal codes like "_c-30r" via their named street sibling "*n"
    if name.startswith('_') and car_id.endswith('r'):
        sibling = by_id.get(car_id[:-1] + 'n')
        if sibling and not sibling['name'].startswith('_'):
            base = sanitize_single_name(sibling['id'], sibling['name'], by_id)
            base_no_yr, yr = _extract_and_normalize_year(base)
            suffix = 'Race Mod' if not re.search(r'\b(Race|LM|Racer|JGTC|WRC)\b', base_no_yr, re.I) else 'Spec'
            return f'{base_no_yr} {suffix}' + (f' {yr}' if yr else '')

    # 2. Fix OCR typos, smashed tokens, and game-origin words
    replacements = [
        (r'\bEvolutionlll\b', 'Evolution III'),
        (r'\bEvolutionlv\b', 'Evolution IV'),
        (r'\bFC\s+lll\b', 'FC III'),
        (r'\bGARAeya\b', 'Garaiya'),
        (r'\bR32SKYLINE\b', 'Skyline R32'),
        (r'\bR33SKYLINE\b', 'Skyline R33'),
        (r'\bR34SKYLINE\b', 'Skyline R34'),
        (r'\bCONCEPTCAR\b', 'Concept Car'),
        (r'\bBELAIR\b', 'Bel Air'),
        (r'\bEldiablo\b', 'El Diablo'),
        (r'\bSs1000\b', 'SS1000'),
        (r'\bType([A-Z])\b', r'Type \1'),
        (r'\bVspec\b', 'V-Spec'),
        (r'\bby\s+Gran\s*Turismo\b', ''),
        (r'\bGran\s*Turismo\s*4?\b', ''),
        (r'\bDUB\s+Edition\b', 'Custom'),
        (r'\bDUB\b', 'Custom'),
        (r'\bMOVIE\b', 'Special'),
        (r'\(racer\)', 'Race Mod'),
        (r'\(PaceCar\)', 'Pace Car'),
        (r'"([^"]+)"', r'\1'),
        # Strip region-only parentheticals (keep chassis codes like MX-5 (NA))
        (r'\s*\((?:J|US|EU|UK|JP)\)', ''),
    ]
    for pat, repl in replacements:
        name = re.sub(pat, repl, name, flags=re.I)

    # Collapse duplicate brand prefix like "Mercedes-Benz Benz Patent..."
    name = re.sub(r'\bMercedes-Benz\s+Benz\b', 'Mercedes-Benz', name, flags=re.I)
    name = re.sub(r'\s+', ' ', name).strip()

    # 3. Extract & normalize year to consistent trailing "'YY"
    name, year = _extract_and_normalize_year(name)

    # 4. Token-level casing normalization
    tokens = [_format_token(t) for t in name.split(' ') if t]
    name = ' '.join(tokens)

    # 5. Infer missing make for well-known models
    for pat, make in MAKE_INFERENCES:
        if pat.search(name) and not name.lower().startswith(make.lower()):
            name = f'{make} {name}'
            break

    # Fix "VW " -> "Volkswagen " for consistency across all cars
    name = re.sub(r'^VW\s+', 'Volkswagen ', name)

    # Re-attach normalized trailing year
    if year:
        name = f'{name} {year}'

    return re.sub(r'\s+', ' ', name).strip()


def _has_any(text: str, terms: tuple[str, ...]) -> bool:
    """Match category terms on word boundaries so short tokens never substring-match."""
    for term in terms:
        if re.search(r'(?<![a-z0-9])' + re.escape(term) + r'(?![a-z0-9])', text):
            return True
    return False


def classify_category(spec: dict, clean_name: str) -> str:
    """Assign an in-universe street-racing dealership category."""
    low = clean_name.lower()
    cid = spec['id'].lower()
    power = spec.get('power', 1.0)
    top = spec.get('top', 1.0)

    # 1. Bikes & choppers
    if _has_any(low, (
        'ducati', 'kawasaki', 'aprilia', 'chopper', 'choppers', 'ninja',
        '999r', '1098', 'ss1000', 'monster s4r', 'el diablo', 'mille', 'skully',
    )) or 'bike' in cid:
        return 'bike'

    # 2. Trucks, pickups, SUVs, vans
    if _has_any(low, (
        'f-100', 'f-150', 'f-250', 'f-350', 'ram 1500', 'ram', 'yukon', 'escalade',
        'explorer', 'range rover', 'tahoe', 'silverado', 'suburban', 'hummer', 'h2',
        'pickup', 'truck', 'power stroke', 'element', 'cr-v', 'rav4', 'forester',
        'pajero', 'land cruiser', 'patrol', 'midget', 'ssr', 'syclone', 'typhoon',
        'el camino', 'lightning', 'tacoma', 'tundra', 'cheyenne', 'range stormer',
        'fx45', 'cube', 'odyssey', 'stepwgn', 'bb', 'xa', 'xb',
    )):
        return 'truck'

    # 3. Exotics, supercars, racecars, concepts
    if _has_any(low, (
        'lamborghini', 'ferrari', 'pagani', 'mclaren', 'saleen s7', 'ford gt', 'gt40',
        'audi r8', 'viper', 'tvr', 'ruf', 'lotus', 'aston martin', 'xj220', 'cien',
        'sixteen', 'concept', 'race mod', 'lm', 'jgtc', 'dtm', 'wrc', 'rally',
        'gt1', 'gt2', 'gt3', 'lmp', 'chaparral', 'auto union', 'nike one', 'tank car',
        'pescarolo', 'minolta', 'sauber', 'bentley speed', 'pennzoil', 'castrol',
        'calsonic', 'loctite', 'xanavi', 'motul', 'takata', 'arta', 'woodone',
        'au cerumo', 'esso', 'denso', 'raybrig', 'mobil 1', 'cusco', 'amuse',
        'hks', 'spoon', 'mugen', 'nismo', "mine's", 'tommykaira', 'garaiya',
        'speed 12', 'cerbera', 'tuscan', 'zonda', 'murcielago', 'gallardo', 'miura',
        'enzo', 'f1', 'formula', 'touring car', 'race car', 'super touring',
    )) or (power >= 1.18 and top >= 1.08):
        return 'exotic'

    # 4. Muscle & American classics
    if _has_any(low, (
        'mustang', 'camaro', 'charger', 'challenger', 'corvette', 'gto', 'chevelle',
        'gran torino', 'bel air', 'cobra', 'trans am', 'firebird', 'impala', 'malibu',
        'monte carlo', 'grand national', 'gnx', 'riviera', 'thunderbird', 'boss 302',
        'shelby', 'cuda', 'barracuda', 'road runner', 'superbird', 'hemi', 'nova',
        'buick', 'pontiac', 'plymouth', 'oldsmobile', 'mercury', 'lincoln',
        'crown victoria', 'caprice', '300c', 'ac 427', "ford '49", 'forty-nine',
        'taurus', 'saleen', 'falcon', 'commodore', 'monaro', 'hsv',
    )):
        return 'muscle'

    # 5. Tuners & JDM / hot hatches / sport compacts
    if _has_any(low, (
        'skyline', 'supra', 'rx-7', 'rx-8', 'mx-5', 'roadster', 'miata', 'nsx',
        'civic', 'integra', 'prelude', 's2000', 'cr-x', 'accord', 'impreza', 'wrx',
        'lancer', 'evolution', 'eclipse', '3000gt', 'fto', 'galant', '350z', '300zx',
        '240sx', '180sx', '280z', 'silvia', 'fairlady', 'ae86', 'trueno', 'levin',
        'celica', 'mr2', 'mr-s', 'soarer', 'chaser', 'altezza', 'golf', 'scirocco',
        'focus', 'cobalt', 'srt-4', 'neon', 'mini', 'cooper', 'vitz', 'yaris',
        'demio', 'cuore', 'sirion', 'copen', 'move', 'mira', 'alto', 'cappuccino',
        'beat', 'az-1', 'rsx', 'crx', 'starlet', 'corolla', 'sprinter',
        'pulsar', 'march', 'micra', 'fit', 'jazz', 'swift', 'colt', 'mirage',
        'subaru', 'mazda', 'honda', 'nissan', 'toyota', 'mitsubishi', 'suzuki',
        'daihatsu', 'acura',
    )):
        return 'tuner'

    # 6. Everything else: European/modern sports, coupes, sedans, luxury
    return 'sport'


def sanitize_catalog(specs: list[dict]) -> list[dict]:
    """Return sanitized, deduplicated, source-game-free catalog specs."""
    by_id = {s['id']: s for s in specs}

    # First pass: sanitize names
    prelim = []
    for s in specs:
        clean = sanitize_single_name(s['id'], s['name'], by_id)
        prelim.append((s, clean))

    # Second pass: disambiguate any duplicate display names (case-insensitive)
    counts = Counter(name.lower() for _, name in prelim)
    seen = Counter()
    roman = ['', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII']

    out = []
    for s, clean in prelim:
        key = clean.lower()
        final_name = clean
        if counts[key] > 1:
            idx = seen[key]
            seen[key] += 1
            if idx > 0:
                suffix = roman[idx] if idx < len(roman) else str(idx + 1)
                base_no_yr, yr = _extract_and_normalize_year(clean)
                final_name = f'{base_no_yr} ({suffix})' + (f' {yr}' if yr else '')

        cat = classify_category(s, final_name)
        out.append({
            'id': s['id'],
            'name': final_name,
            'category': cat,
            'price': s['price'],
            'power': s['power'],
            'top': s['top'],
            'grip': s['grip'],
            'steer': s['steer'],
            'drive': s['drive'],
        })

    return out


def wrap_rows(rows: list[list]) -> list[str]:
    """JSON-encode rows, ROWS_PER_LINE to a line, as the body of a JS array."""
    return [
        '  ' + ' '.join(f'{json.dumps(row)},' for row in rows[i:i + ROWS_PER_LINE])
        for i in range(0, len(rows), ROWS_PER_LINE)
    ]


def read_rows(text: str, name: str) -> list[list]:
    """Read the rows of `const <name> = [ ... ];` written by wrap_rows."""
    body = re.search(rf'^const {name} = \[\n(.*?)\n\];$', text, re.S | re.M)[1]
    return json.loads(f'[{body.rstrip(",")}]')


def load_catalog(path: Path = CATALOG_PATH) -> list[dict]:
    text = path.read_text()
    profiles = read_rows(text, 'PROFILES')
    return [
        dict(zip(CATALOG_FIELDS, [car_id, name, category, *profiles[profile]]))
        for car_id, name, category, profile in read_rows(text, 'CAR_ROWS')
    ]


def write_catalog(specs: list[dict], path: Path = CATALOG_PATH) -> None:
    """Write cars as rows that point at a shared stat profile.

    Most cars share one of a few dozen stat profiles (in order of first use),
    so the profile table keeps the catalog small and the rows scannable.
    """
    profiles: dict[tuple, int] = {}
    rows = [
        [s['id'], s['name'], s['category'], profiles.setdefault(tuple(s[k] for k in CATALOG_STATS), len(profiles))]
        for s in specs
    ]
    stats = ', '.join(CATALOG_STATS)
    lines = [
        '// Generated by tools/car_surface.py and sanitized by tools/sanitize_car_names.py',
        f'// Stat profiles: {stats}',
        'const PROFILES = [',
        *(f'  {json.dumps(list(profile))},' for profile in profiles),
        '];',
        '',
        '// Cars: id, name, category, profile index',
        'const CAR_ROWS = [',
        *wrap_rows(rows),
        '];',
        '',
        'export const CAR_SPECS = CAR_ROWS.map(([id, name, category, profile]) => {',
        f'  const [{stats}] = PROFILES[profile];',
        f'  return {{ id, name, category, {stats} }};',
        '});',
        '',
    ]
    path.write_text('\n'.join(lines))


def write_mesh_data(density: int, meshes: dict[str, dict], path: Path = MESH_DATA_PATH) -> None:
    """Write per-car mesh metadata (baked by tools/car_surface.py) as IMPORTED_CARS."""
    fields = ', '.join(MESH_FIELDS)
    rows = [[car_id, *(mesh[k] for k in MESH_FIELDS)] for car_id, mesh in meshes.items()]
    lines = [
        '// Generated by tools/car_surface.py',
        f'export const CAR_DENSITY = {density};',
        '',
        f'// Meshes: id, {fields}',
        'const MESH_ROWS = [',
        *wrap_rows(rows),
        '];',
        '',
        f'export const IMPORTED_CARS = Object.fromEntries(MESH_ROWS.map(([id, {fields}]) => [',
        f'  id, {{ {fields} }},',
        ']));',
        '',
    ]
    path.write_text('\n'.join(lines))


def check_catalog(specs: list[dict]) -> list[str]:
    errors = []
    seen = {}
    valid_cats = {'tuner', 'muscle', 'sport', 'exotic', 'truck', 'bike'}
    for s in specs:
        cid = s['id']
        name = s['name']
        if 'source' in s or 'tag' in s or 'code' in s:
            errors.append(f'{cid}: still contains source/tag/code metadata')
        if s.get('category') not in valid_cats:
            errors.append(f'{cid}: invalid category {s.get("category")!r}')
        if not name or name.startswith('_') or '_' in name:
            errors.append(f'{cid}: unsanitized name {name!r}')
        if FORBIDDEN_GAME_PATTERNS.search(name):
            errors.append(f'{cid}: source-game trace in name {name!r}')
        low = name.lower()
        if low in seen:
            errors.append(f'{cid}: duplicate name {name!r} (same as {seen[low]})')
        seen[low] = cid
    return errors


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--write', action='store_true', help='Write sanitized catalog to js/cars_catalog.js')
    ap.add_argument('--check', action='store_true', help='Verify js/cars_catalog.js passes all sanitization checks')
    ap.add_argument('--report', action='store_true', help='Print before/after summary and category counts')
    args = ap.parse_args()

    specs = load_catalog()
    if args.check:
        errs = check_catalog(specs)
        if errs:
            print(f'FAIL: {len(errs)} catalog issues:', file=sys.stderr)
            for e in errs[:25]:
                print('  ' + e, file=sys.stderr)
            sys.exit(1)
        print(f'PASS: {len(specs)} cars sanitized, unique, and free of source-game traces')
        return

    sanitized = sanitize_catalog(specs)
    errs = check_catalog(sanitized)
    if errs:
        print(f'ERROR: sanitized output still has {len(errs)} issues:', file=sys.stderr)
        for e in errs[:25]:
            print('  ' + e, file=sys.stderr)
        sys.exit(1)

    if args.write:
        write_catalog(sanitized)
        print(f'Wrote sanitized js/cars_catalog.js ({len(sanitized)} cars)')

    if args.report or not args.write:
        changed = sum(1 for a, b in zip(specs, sanitized) if a['name'] != b['name'])
        cats = Counter(s['category'] for s in sanitized)
        print(f'Total: {len(sanitized)} cars | Names cleaned: {changed} | Categories: {dict(cats)}')
        print('\nSample before -> after:')
        shown = 0
        for a, b in zip(specs, sanitized):
            if a['name'] != b['name']:
                print(f"  {a['id']}: {a['name']!r} -> {b['name']!r} [{b['category']}]")
                shown += 1
                if shown >= 30:
                    break


if __name__ == '__main__':
    main()
