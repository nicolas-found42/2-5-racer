"""Source catalog defaults and mesh lookup for the car importer."""

from pathlib import Path

FRANKENRACE_ROOT = Path(__file__).resolve().parents[2] / 'frankenrace'
RACER_ROOT = Path(__file__).parent.parent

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
    'ford-racing-2': {'power': 1.0, 'top': 0.95, 'grip': 1.0, 'steer': 1.05, 'drive': 'rwd'},
    'gran-turismo': {'power': 1.0, 'top': 1.0, 'grip': 1.0, 'steer': 1.02, 'drive': 'rwd'},
    'gran-turismo-4': {'power': 1.05, 'top': 1.0, 'grip': 1.0, 'steer': 1.02, 'drive': 'rwd'},
    'midnight-club-3-remix': {'power': 1.1, 'top': 1.0, 'grip': 0.98, 'steer': 1.02, 'drive': 'rwd'},
    'midnight-club-los-angeles': {'power': 1.15, 'top': 1.05, 'grip': 0.98, 'steer': 1.0, 'drive': 'rwd'},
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
