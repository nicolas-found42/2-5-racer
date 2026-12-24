#!/usr/bin/env -S uv run --quiet --script
# /// script
# requires-python = ">=3.12"
# dependencies = ["pillow==13.0.0"]
# ///
"""Playtest five cars from each source game, headless and muted, and keep only the telemetry.

  tools/playtest.py run                 the five curated cars of every game: telemetry, findings, pictures from every angle, videos, charts
  tools/playtest.py run --pick fresh    five cars per game that have been tested least, to work through the catalog
  tools/playtest.py run --cars a,b      only these cars (add --no-media for numbers alone, about 5 seconds a car)
  tools/playtest.py report [--run N]    findings and feel numbers of a run again
  tools/playtest.py compare A B         what changed between two runs of the same cars
  tools/playtest.py strip CAR street 14 17 --fps 10    redraw any part of a drive from every angle
  tools/playtest.py note CAR 2 "nervous, and the rear steps out without a sound"    keep a player's verdict, 1 to 5, with the run
  tools/playtest.py done                finished reviewing: delete every picture and video, keep the database

Everything lives in artifacts/playtest, which Git ignores. Starting a run deletes the pictures of the one before it. The folder may
never pass 20 GB: a run that gets there is stopped. Query playtest.sqlite through the `telemetry` view, which is in real units.
"""

import argparse
import bisect
import collections
import csv
import json
import math
import os
import re
import shutil
import sqlite3
import statistics
import subprocess
import sys
import time
from pathlib import Path

from car_sources import CURATED_PICKS

ROOT = Path(__file__).resolve().parent.parent
HOME = ROOT / 'artifacts' / 'playtest'
DLL = ROOT / 'csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll'
LIMIT = 20 * 10**9  # everything, while working
DB_LIMIT = 2 * 10**9  # samples of the oldest runs go first; their metrics and findings stay
# Samples are stored as whole numbers, value * scale, because SQLite packs small integers into 1-3 bytes where a REAL always takes 8.
SCALE = {'t': 60, 'gear': 1, 'surface': 1, 'hits': 1, 'rpm': 1, 'in_hb': 1, 'progress_m': 10,
         'snd_bright_hz': 1, 'snd_note_hz': 10, 'smoke': 1, 'eye_road_ahead': 1, 'eye_hidden_pct': 10, 'cam_z_m': 1000, 'car_z_m': 1000, 'snd_click': 1000,
         'spin_rl': 10, 'spin_rr': 10, 'spin_fl': 10, 'spin_fr': 10}

ENV = os.environ | {'RACER_MUTE': '1', 'SDL_VIDEO_DRIVER': 'dummy', 'SDL_AUDIO_DRIVER': 'dummy', 'DOTNET_NOLOGO': '1',
                    'PATH': str(Path.home() / 'Library/Application Support/dotnetup/dotnet') + os.pathsep + os.environ['PATH']}


def game_of(car):
    for prefix, game in (('gt_simulation_', 'gran-turismo'), ('gt4_', 'gran-turismo-4'), ('mc3_', 'midnight-club-3-remix'),
                         ('mcla_', 'midnight-club-los-angeles')):
        if car.startswith(prefix):
            return game
    return 'ford-racing-2'


# ----- storage -----
def size_of(folder):
    total = 0
    for base, _, files in os.walk(folder):
        for f in files:
            try:
                total += os.stat(os.path.join(base, f)).st_size
            except FileNotFoundError:
                pass  # a worker removed it while we looked
    return total


def purge(home=None):
    """Delete every picture, video and working file. The database is the only thing outside these two folders."""
    for name in ('media', 'work'):
        shutil.rmtree((home or HOME) / name, ignore_errors=True)


def open_db(path=None):
    path = path or HOME / 'playtest.sqlite'
    path.parent.mkdir(parents=True, exist_ok=True)
    db = sqlite3.connect(path)
    if db.execute('PRAGMA user_version').fetchone()[0] < 1:  # inputs were whole numbers until controllers were tested too
        if db.execute("SELECT 1 FROM sqlite_master WHERE name = 'samples'").fetchone():
            db.execute('UPDATE samples SET in_steer = in_steer * 100, in_brk = in_brk * 100')
            db.execute('DROP VIEW IF EXISTS telemetry')
        db.execute('PRAGMA user_version = 1')
        db.commit()
    db.executescript('''
        CREATE TABLE IF NOT EXISTS runs(id INTEGER PRIMARY KEY, started TEXT, revision TEXT, note TEXT);
        CREATE TABLE IF NOT EXISTS cars(id INTEGER PRIMARY KEY, run INTEGER, car TEXT, game TEXT, name TEXT, spec TEXT, UNIQUE(run, car));
        CREATE TABLE IF NOT EXISTS metrics(car INTEGER, name TEXT, value REAL, PRIMARY KEY(car, name)) WITHOUT ROWID;
        CREATE TABLE IF NOT EXISTS findings(car INTEGER, area TEXT, detail TEXT);
        CREATE TABLE IF NOT EXISTS notes(run INTEGER, car TEXT, rating INTEGER, note TEXT);
        CREATE TABLE IF NOT EXISTS scenarios(id INTEGER PRIMARY KEY, name TEXT UNIQUE);''')
    return db


def store_samples(db, car_row, columns, rows):
    """rows: (scenario, [values or None])."""
    db.execute(f"CREATE TABLE IF NOT EXISTS samples(car INTEGER, scenario INTEGER, {', '.join(c + ' INTEGER' for c in columns)})")
    db.execute('CREATE INDEX IF NOT EXISTS samples_car ON samples(car, scenario)')
    have = {row[1] for row in db.execute('PRAGMA table_info(samples)')}
    if fresh := [c for c in columns if c not in have]:  # telemetry has grown since this database was made: older runs read NULL there
        for c in fresh:
            db.execute(f'ALTER TABLE samples ADD COLUMN {c} INTEGER')
        db.execute('DROP VIEW IF EXISTS telemetry')
    real = ', '.join(f's.{c} / {SCALE.get(c, 100)}.0 AS {c}' for c in columns)
    db.execute(f'''CREATE VIEW IF NOT EXISTS telemetry AS SELECT c.run, c.game, c.car, n.name AS scenario, {real}
        FROM samples s JOIN cars c ON c.id = s.car JOIN scenarios n ON n.id = s.scenario''')
    ids = {}
    for name in dict.fromkeys(s for s, _ in rows):
        db.execute('INSERT OR IGNORE INTO scenarios(name) VALUES(?)', (name,))
        ids[name] = db.execute('SELECT id FROM scenarios WHERE name = ?', (name,)).fetchone()[0]
    scales = [SCALE.get(c, 100) for c in columns]
    names = ', '.join(columns)
    db.executemany(f"INSERT INTO samples(car, scenario, {names}) VALUES({', '.join('?' * (len(columns) + 2))})",
                   ((car_row, ids[s], *(None if v is None else round(v * k) for v, k in zip(vals, scales))) for s, vals in rows))


def trim(db, path=None, limit=DB_LIMIT):
    """Drop the raw samples of the oldest runs until the database fits, always keeping the newest run whole."""
    path = path or HOME / 'playtest.sqlite'
    if not db.execute("SELECT 1 FROM sqlite_master WHERE name = 'samples'").fetchone():
        return
    while path.stat().st_size > limit:
        runs = [r for (r,) in db.execute('SELECT DISTINCT run FROM cars WHERE id IN (SELECT DISTINCT car FROM samples) ORDER BY run')]
        if len(runs) < 2:
            return
        print(f'Database over {limit / 1e9:g} GB: dropping the raw samples of run {runs[0]} (its metrics and findings stay)')
        db.execute('DELETE FROM samples WHERE car IN (SELECT id FROM cars WHERE run = ?)', (runs[0],))
        db.commit()
        db.execute('VACUUM')


# ----- numbers a player would feel -----
def measure(data, spec):
    """data: scenario -> column -> list. Returns metric name -> value."""
    m = {}
    g = 9.80665

    def reach(d, mps):
        return next((t for t, v in zip(d['t'], d['speed_mps']) if v >= mps), None)

    d = data['launch']
    m['0_60_s'], m['0_100_s'] = reach(d, 26.8224), reach(d, 44.704)
    m['quarter_s'] = next((t for t, x in zip(d['t'], d['x_m']) if x >= 402.336), None)
    m['top_mph'] = max(d['speed_mps']) * 2.23694
    m['launch_wheelspin_pct'] = 100 * max(max(d[k][:180]) for k in ('slip_rl', 'slip_rr', 'slip_fl', 'slip_fr'))
    m['gear_hunts'] = sum(1 for a, b in zip(d['gear'], d['gear'][1:]) if b < a)
    for mph in (60, 100):
        d = data[f'brake{mph}']
        stop = next((i for i, v in enumerate(d['vf_mps']) if v < 0.3), None)  # after that the held brake key means reverse
        if stop and d['speed_mps'][0] > mph * 0.44704 * 0.97:
            m[f'brake{mph}_m'] = math.hypot(d['x_m'][stop] - d['x_m'][0], d['y_m'][stop] - d['y_m'][0])

    for mph in (10, 30, 60, 100):
        for side in 'LR':
            d, p = data[f'step{mph}{side}'], f'step{mph}{side}_'
            t, yaw = d['t'], [abs(y) for y in d['yaw_rate_dps']]
            hold, late = bisect.bisect(t, 3.5) - 1, bisect.bisect(t, 2.5)
            steady = max(1e-3, statistics.fmean(yaw[late:hold]))
            m[p + 'yaw_dps'] = steady
            m[p + 'lat_g'] = statistics.fmean(abs(a) for a in d['ay_g'][late:hold])
            m[p + 'radius_m'] = statistics.fmean(d['speed_mps'][late:hold]) / math.radians(steady)
            m[p + 'respond_s'] = next((x for x, y in zip(t, yaw) if y >= 0.9 * steady), None)
            m[p + 'overshoot_pct'] = 100 * (max(yaw[:hold]) / steady - 1)
            m[p + 'slide_deg'] = max(abs(s) for s in d['slip_angle_deg'][:hold])
            m[p + 'settle_s'] = max((x - 3.5 for x, y in zip(t[hold:], yaw[hold:]) if y > 0.1 * steady), default=0)
            sign = -1 if side == 'L' else 1
            m[p + 'swingback_pct'] = 100 * max(0.0, max(-sign * y for y in d['yaw_rate_dps'][hold:])) / steady
            m[p + 'speed_kept_pct'] = 100 * d['speed_mps'][hold] / max(0.1, d['speed_mps'][0])
            # The key is held still, so every reversal of the road wheels is the steering assist fidgeting.
            m[p + 'wheel_fidgets'] = reversals(d['steer_deg'][30:hold], 0.5)
    m['left_right_diff_pct'] = 100 * abs(m['step60L_yaw_dps'] - m['step60R_yaw_dps']) / m['step60R_yaw_dps']

    m['half_stick_grip_pct'] = 100 * statistics.fmean(abs(a) for a in data['half60']['ay_g'][120:178]) / max(0.01, m['step60R_lat_g'])
    d = data['tap60']
    m['tap60_turn_deg'] = d['heading_deg'][-1] - d['heading_deg'][0]
    d = data['slalom50']
    yaw, key = d['yaw_rate_dps'], d['in_steer']
    m['slalom_lag_s'] = max(range(0, 36), key=lambda k: sum(a * b for a, b in zip(key, yaw[k:]))) / 60
    m['slalom_slide_deg'] = max(abs(s) for s in d['slip_angle_deg'])

    def slide(name, start, stop):
        return max(abs(s) for t, s in zip(data[name]['t'], data[name]['slip_angle_deg']) if start <= t <= stop)

    m['power35_slide_deg'] = slide('power35', 0, 3)
    m['lift60_slide_before_deg'], m['lift60_slide_deg'] = slide('lift60', 1, 2), slide('lift60', 2, 4)
    m['trail60_slide_deg'] = slide('trail60', 1, 4)
    m['handbrake_slide_deg'] = slide('handbrake45', 0, 1.5)
    d = data['handbrake45']
    m['handbrake_recover_s'] = max((t - 0.9 for t, s in zip(d['t'], d['slip_angle_deg']) if t > 0.9 and abs(s) > 8), default=0)
    d = data['coast60']
    m['coast_decel_g'] = (d['speed_mps'][0] - d['speed_mps'][180]) / 3 / g
    d = data['reverse']
    m['reverse_mph'] = -min(d['vf_mps']) * 2.23694
    m['reverse_yaw_dps'] = d['yaw_rate_dps'][195]  # a quarter second into the turn: held longer, some cars whip right round and roll forward

    d = data['street']
    n = len(d['t'])
    m['street_progress_m'] = max(d['progress_m'])
    m['street_mean_mph'] = statistics.fmean(d['speed_mps']) * 2.23694
    m['street_crashes'] = d['hits'][-1]
    m['street_off_road_pct'] = 100 * sum(e > 0 for e in d['past_edge_m']) / n
    m['street_off_line_m'] = math.sqrt(statistics.fmean(x * x for x in d['off_line_m']))
    m['street_slide_deg'] = max(abs(s) for s in d['slip_angle_deg'])
    m['street_steer_taps_per_s'] = sum(a == 0 and b != 0 or a * b < 0 for a, b in zip(d['in_steer'], d['in_steer'][1:])) / d['t'][-1]
    m['street_shifts_per_min'] = 60 * sum(a != b for a, b in zip(d['gear'], d['gear'][1:])) / d['t'][-1]
    m['cam_lag_deg'] = max(abs(x) for x in d['cam_lag_deg'])
    fast = [abs(w) for w, v in zip(d['wheel_steer_deg'], d['speed_mps']) if v > 20]
    m['wheel_steer_at_speed_deg'] = max(fast, default=None)
    # The steering assist may point the front wheels away from the key the player is holding.
    for name, key in (('street', 'wheels_against_key_pct'), ('pad', 'pad_wheels_against_pct')):
        x = data[name]
        held = [i for i in range(15, len(x['t'])) if x['speed_mps'][i] > 8 and all(abs(s) > 0.3 and s * x['in_steer'][i] > 0 for s in x['in_steer'][i - 15:i + 1])]
        m[key] = 100 * sum(x['wheel_steer_deg'][i] * x['in_steer'][i] < -2 * abs(x['in_steer'][i]) for i in held) / len(held) if held else None
    # A rim that turns more than half a spoke gap between frames looks still or backwards. 36 degrees is that for five spokes.
    moving = [abs(w) for w, v in zip(d['spin_fl'], d['speed_mps']) if v > 2]
    m['wheel_strobe_pct'] = 100 * sum(math.degrees(w) / 60 > 36 for w in moving) / max(1, len(moving))

    tyres = [[x for x in (d[k][i] for k in ('gap_rl_cm', 'gap_rr_cm', 'gap_fl_cm', 'gap_fr_cm')) if x is not None] for i in range(n)]
    on = [i for i in range(n) if tyres[i] and d['past_edge_m'][i] < -1.5]
    if on:
        m['tyre_sunk_pct'] = 100 * sum(min(tyres[i]) < -4 for i in on) / len(on)
        m['tyre_deepest_cm'] = min(min(tyres[i]) for i in on)
        m['tyre_float_pct'] = 100 * sum(max(tyres[i]) > 8 for i in on) / len(on)
        m['tyre_highest_cm'] = max(max(tyres[i]) for i in on)
        nose = [x for i in on for x in (d['gap_nose_cm'][i], d['gap_tail_cm'][i]) if x is not None]
        m['bumper_lowest_cm'] = min(nose, default=None)
    off = [statistics.fmean(tyres[i]) for i in range(n) if tyres[i] and d['past_edge_m'][i] > 1.5]
    m['off_road_float_cm'] = statistics.median(off) if off else None
    d = data['shakedown']
    m['shakedown_wheel_deg'] = max(abs(w) for w in d['wheel_steer_deg'])

    m |= sense(data)
    for w in spec['wheels']:
        if w['Exists']:
            m[f"wheel_{w['Name']}_spin_pct"] = 100 * w['Spin']
            m[f"wheel_{w['Name']}_leak_pct"] = 100 * w['Leak']
            if w['Name'][0] == 'F':
                m[f"wheel_{w['Name']}_steer_pct"] = 100 * w['Steer']
    return {k: v for k, v in m.items() if v is not None}


def sense(data):
    """What a person notices without being able to name the number: sound, delay, shake, lost sight, false signals, forgiveness."""
    m = {}
    mean = statistics.fmean

    def split(d, value, yes, no):
        a, b = [v for v, y in zip(value, yes) if y], [v for v, x in zip(value, no) if x]
        return mean(a) - mean(b) if len(a) >= 30 and len(b) >= 30 else None

    # Hearing. The launch goes from idle to redline, so it shows the whole voice.
    d = data['launch']
    heard = [i for i, v in enumerate(d['snd_note_hz']) if v is not None and i > 12]
    if heard:
        low, high = min(heard, key=lambda i: d['rpm'][i]), max(heard, key=lambda i: d['rpm'][i])
        m['voice_low_hz'], m['voice_high_hz'] = d['snd_note_hz'][low], d['snd_note_hz'][high]
        m['voice_bright_hz'] = d['snd_bright_hz'][high]

    d = data['street']
    n = len(d['t'])
    speed, slide = d['speed_mps'], [abs(s) for s in d['slip_angle_deg']]
    edge = d['past_edge_m']
    wheel = [max(d[k][i] for k in ('slip_rl', 'slip_rr', 'slip_fl', 'slip_fr')) for i in range(n)]
    m['hear_slide_db'] = split(d, d['snd_db'], [s > 10 and v > 8 for s, v in zip(slide, speed)], [s < 3 and v > 8 for s, v in zip(slide, speed)])
    m['hear_verge_db'] = split(d, d['snd_db'], [e > 1 and v > 10 for e, v in zip(edge, speed)], [e < -1 and v > 10 for e, v in zip(edge, speed)])
    m['sound_click'] = max(d['snd_click'])

    # Delay between pressing a direction from neutral and the picture changing by an amount an eye picks up.
    waits = []
    view = [h - lag for h, lag in zip(d['heading_deg'], d['cam_lag_deg'])]
    for i in range(30, n - 45):
        if d['in_steer'][i] and not any(d['in_steer'][i - 15:i]) and speed[i] > 8:
            waits.append(next((k for k in range(45) if abs(d['cam_lag_deg'][i + k] - d['cam_lag_deg'][i - 1]) > 0.7 or abs(view[i + k] - view[i - 1]) > 0.7), 45) / 60)
    m['see_steer_s'] = statistics.median(waits) if waits else None

    # Shake. A second difference at 60 Hz is the jolt from one frame to the next, which is what makes a ride look rough.
    def jolts(values):
        return [abs(a - 2 * b + c) for a, b, c in zip(values, values[1:], values[2:])]
    moved = [math.hypot(b - a, d_ - c) > 5 for a, b, c, d_ in zip(d['x_m'], d['x_m'][1:], d['y_m'], d['y_m'][1:])]
    m['rescues'] = sum(moved)  # the driver puts a wedged car back on the road, which is no fault of the suspension
    pops = [0 if any(moved[max(0, i - 1):i + 3]) else p for i, p in enumerate(jolts(d['car_z_m']))]
    m['road_pop_cm'] = 100 * max(pops)
    m['road_pops_per_min'] = 60 * sum(b > 0.02 for b in pops) / d['t'][-1]
    m['view_jolt_dps2'] = sorted(jolts(view))[int(0.99 * (n - 2))] * 3600
    m['view_sways_per_min'] = 60 * reversals(view, 3) / d['t'][-1]

    # Sight.
    m['car_hidden_pct'] = 100 * sum(h > 40 for h in d['eye_hidden_pct']) / n
    m['car_contrast'] = statistics.median(d['eye_contrast'])
    rolling = [r for r, v in zip(d['eye_road_ahead'], speed) if v > 8]
    m['road_ahead_seen_pct'] = 100 * mean(rolling) if rolling else None
    m['shimmer_pct'] = max(d['eye_shimmer_pct'])
    flow = {k: [f for f, v in zip(d['road_flow_hps'], speed) if f is not None and abs(v - k) < 1.5] for k in (13, 26)}
    m['flow_60_vs_30'] = statistics.median(flow[26]) / statistics.median(flow[13]) if all(len(x) > 5 for x in flow.values()) else None

    # Signals that say something untrue: smoke with the tyres gripping.
    calm = [i for i in range(1, n) if wheel[i] < 0.12 and slide[i] < 4 and speed[i] > 3]
    m['false_smoke_pct'] = 100 * sum(d['smoke'][i] > d['smoke'][i - 1] for i in calm) / max(1, len(calm))

    # Patience and forgiveness: the same road for someone slower and clumsier.
    v = data['novice']
    m['stuck_s'] = sum(s < 1 and t > 4 for s, t in zip(speed, d['t'])) / 60
    m['novice_stuck_s'] = sum(s < 1 and t > 4 for s, t in zip(v['speed_mps'], v['t'])) / 60
    m['novice_crashes'] = v['hits'][-1]
    m['novice_off_road_pct'] = 100 * sum(e > 0 for e in v['past_edge_m']) / len(v['t'])
    m['novice_progress_pct'] = 100 * max(v['progress_m']) / max(1, max(d['progress_m']))
    p = data['pad']
    m['pad_mean_mph'], m['pad_crashes'] = mean(p['speed_mps']) * 2.23694, p['hits'][-1]
    m['pad_off_road_pct'] = 100 * sum(e > 0 for e in p['past_edge_m']) / len(p['t'])
    m['pad_slide_deg'] = max(abs(s) for s in p['slip_angle_deg'])
    return m


def same_car(name, media):
    """Whether a Forza file name such as CHE_CamaroSS_69 shares a model word with the car's own name. A renamed twin (350Z, Fairlady Z) reads as another car."""
    name = re.sub(r"'\d\d", '', name.lower())
    parts = [p for p in media.split('_')[1:-1] if not p.isdigit()]
    words = {w.lower() for p in parts for w in [p, *re.findall(r'[A-Z]+(?![a-z])\d*|[A-Z][a-z]+|\d+', p)]}
    plain = re.sub('[^a-z0-9]', '', name)
    return any(w in re.findall('[a-z0-9]+', name) or len(w) > 2 and w in plain for w in words)


def twins(per_car):
    """Pairs that drive the same: every handling number, scaled by how much the run varies on it, within a whisker of each other."""
    keys = [k for k in FEEL[:15] if all(k in m for m in per_car.values())]
    spread = {k: statistics.pstdev(m[k] for m in per_car.values()) or 1 for k in keys}
    cars, out = list(per_car), {}
    for a in cars:
        near = sorted((math.sqrt(statistics.fmean(((per_car[a][k] - per_car[b][k]) / spread[k]) ** 2 for k in keys)), b) for b in cars if b != a) if keys else []
        if near and near[0][0] < 0.15:
            out[a] = near[0][1]
    return out


def reversals(values, dead):
    """How often a trace changes direction by more than `dead`."""
    count, way, turn = 0, 0, values[0]
    for v in values:
        if way >= 0 and v > turn or way <= 0 and v < turn:
            way = way or (1 if v > turn else -1)
            turn = v
        elif abs(v - turn) > dead:
            count, way, turn = count + 1, -way, v
    return count


def judge(m, spec):
    """Absolute checks: (area, sentence). What is odd only next to the other cars is found by `outliers`."""
    out = []

    def say(when, area, text):
        if when:
            out.append((area, text))

    for w in spec['wheels']:
        name = w['Name']
        if not w['Exists']:
            continue
        say(w['Spin'] < 0.15, 'wheels', f"{name} rim does not visibly rotate ({100 * w['Spin']:.0f}% of its pixels change, {w['Vertices']} rigged vertices)")
        say(name[0] == 'F' and w['Steer'] < 0.25, 'wheels', f"{name} does not visibly steer ({100 * w['Steer']:.0f}% of its pixels change)")
        say(w['Leak'] > 0.04, 'wheels', f"{name}: bodywork around the wheel rotates with it")
    say(all(not w['Exists'] for w in spec['wheels']), 'wheels', 'no wheels are measured for this car, so none are animated')
    say(m.get('wheel_steer_at_speed_deg', 90) < 6, 'wheels', f"front wheels never turn past {m.get('wheel_steer_at_speed_deg', 0):.1f}° above 45 mph, so steering looks dead")
    say(m.get('wheels_against_key_pct', 0) > 15, 'wheels', f"front wheels point the other way {m.get('wheels_against_key_pct', 0):.0f}% of the time a direction is held")
    say(m['wheel_strobe_pct'] > 40, 'wheels', f"wheels strobe (look still or backwards) for {m['wheel_strobe_pct']:.0f}% of the drive")
    say(m.get('tyre_sunk_pct', 0) > 5, 'ground', f"tyres sink over 4 cm into the road {m.get('tyre_sunk_pct', 0):.0f}% of the time, {-m.get('tyre_deepest_cm', 0):.0f} cm at worst")
    say(m.get('tyre_float_pct', 0) > 5, 'ground', f"a tyre hangs over 8 cm above the road {m.get('tyre_float_pct', 0):.0f}% of the time, {m.get('tyre_highest_cm', 0):.0f} cm at worst")
    say(m.get('off_road_float_cm', 0) > 8, 'ground', f"floats {m.get('off_road_float_cm', 0):.0f} cm above the ground off the road")
    say(m.get('bumper_lowest_cm', 0) < -2, 'ground', f"bumper goes {-m.get('bumper_lowest_cm', 0):.0f} cm into the road")

    for key, ref, label, unit in (('0_60_s', 'ref_0_60_s', '0-60', 's'), ('0_100_s', 'ref_0_100_s', '0-100', 's'), ('quarter_s', 'ref_quarter_s', 'quarter mile', 's'),
                                  ('brake60_m', 'ref_brake60_m', '60-0', 'm'), ('brake100_m', 'ref_brake100_m', '100-0', 'm'), ('step60R_lat_g', 'ref_lat60_g', '60 mph grip', 'g')):
        if key in m and spec[ref] > 0:
            say(abs(m[key] / spec[ref] - 1) > 0.15, 'forza', f"{label} is {m[key]:.2f} {unit}, Forza 4 has {spec[ref]:.2f} ({100 * (m[key] / spec[ref] - 1):+.0f}%)")
    base = spec['mesh_wheelbase_m']
    say(base and abs(spec['wheelbase_m'] / base - 1) > 0.12, 'forza', f"drives as a {spec['forza_media']} with a {spec['wheelbase_m']:.2f} m wheelbase; the model's is {base:.2f} m")
    say(not same_car(spec['name'], spec['forza_media']), 'forza', f"borrows the physics of another car: {spec['forza_media']}")
    say(spec['catalog_drive'] != spec['forza_drive'], 'forza', f"shown as {spec['catalog_drive']} but drives as {spec['forza_drive']}")

    for mph in (30, 60, 100):
        p = f'step{mph}R_'
        say(m[p + 'slide_deg'] > 45, 'handling', f'spins from holding the steering at {mph} mph')
        say(m[p + 'overshoot_pct'] > 35, 'handling', f"{mph} mph turn-in overshoots by {m[p + 'overshoot_pct']:.0f}% before it settles")
        say(m.get(p + 'respond_s', 0) > 0.5 and m[p + 'slide_deg'] <= 45, 'handling', f"sluggish: {m.get(p + 'respond_s', 0):.2f} s to answer the steering at {mph} mph")
        say(m[p + 'settle_s'] > 0.8, 'handling', f"keeps turning {m[p + 'settle_s']:.1f} s after the key is released at {mph} mph")
        say(m[p + 'swingback_pct'] > 25, 'handling', f"swings back the other way by {m[p + 'swingback_pct']:.0f}% on release at {mph} mph")
        say(m[p + 'wheel_fidgets'] > 3, 'handling', f"front wheels saw back and forth {m[p + 'wheel_fidgets']:.0f} times at {mph} mph with the key held still")
    say(m['left_right_diff_pct'] > 3, 'handling', f"turns {m['left_right_diff_pct']:.0f}% differently left and right")
    say(m['lift60_slide_deg'] > max(15, 2 * m['lift60_slide_before_deg']), 'handling', f"lifting off in a 60 mph corner throws it to {m['lift60_slide_deg']:.0f}° of slide")
    say(m['trail60_slide_deg'] > 20, 'handling', f"braking in a 60 mph corner throws it to {m['trail60_slide_deg']:.0f}° of slide")
    say(m['power35_slide_deg'] > 45, 'handling', 'spins when full throttle meets full steering at 35 mph')
    say(m['handbrake_slide_deg'] < 12, 'handling', f"handbrake barely slides it ({m['handbrake_slide_deg']:.0f}°)")
    say(m['handbrake_recover_s'] > 2.5, 'handling', f"takes {m['handbrake_recover_s']:.1f} s to straighten after the handbrake")
    say(m['slalom_slide_deg'] > 30, 'handling', f"loses the tail in a 50 mph slalom ({m['slalom_slide_deg']:.0f}°)")
    say(m['gear_hunts'] > 0, 'handling', f"drops a gear {m['gear_hunts']:.0f} times during a full-throttle run")
    say(m['reverse_yaw_dps'] > 0, 'handling', 'steers the wrong way in reverse')
    say(m['reverse_mph'] < 5, 'handling', f"hardly reverses ({m['reverse_mph']:.0f} mph)")
    say(m.get('see_steer_s', 0) > 0.2, 'human', f"{1000 * m.get('see_steer_s', 0):.0f} ms pass between pressing a direction and seeing anything happen")
    say(m.get('hear_slide_db', 9) < 1.5, 'human', f"sliding is silent: {m.get('hear_slide_db', 0):+.1f} dB against gripping")
    say(m.get('hear_verge_db', 9) < 1.5, 'human', f"leaving the road sounds the same as staying on it ({m.get('hear_verge_db', 0):+.1f} dB)")
    say(m['sound_click'] > 0.6, 'human', 'the sound clicks or pops')
    say(m['road_pops_per_min'] > 6, 'human', f"the car jumps from one frame to the next {m['road_pops_per_min']:.0f} times a minute, {m['road_pop_cm']:.0f} cm at worst")
    say(m['view_sways_per_min'] > 40, 'human', f"the view sways {m['view_sways_per_min']:.0f} times a minute, which is tiring")
    say(m['car_hidden_pct'] > 2, 'human', f"scenery hides the car {m['car_hidden_pct']:.0f}% of the time")
    say(m['car_contrast'] < 0.3, 'human', f"the car melts into the road (contrast {m['car_contrast']:.2f})")
    say(m.get('road_ahead_seen_pct', 100) < 85, 'human', f"the next two seconds of road are out of sight {100 - m.get('road_ahead_seen_pct', 100):.0f}% of the time")
    say(m['shimmer_pct'] > 0.5, 'human', f"{m['shimmer_pct']:.1f}% of the picture flickers between two surfaces")
    say(m.get('flow_60_vs_30', 2) < 1.6, 'human', f"60 mph looks only {m.get('flow_60_vs_30', 0):.1f} times as fast as 30")
    say(m['false_smoke_pct'] > 5, 'human', f"tyres smoke while they grip ({m['false_smoke_pct']:.0f}% of calm frames)")
    say(m['rescues'] > 0, 'human', f"wedged against scenery ({m['rescues']:.0f}x): neither gas nor reverse frees it, only a reset")
    say(m['stuck_s'] > 3, 'human', f"stood stuck for {m['stuck_s']:.0f} s")
    say(m['novice_progress_pct'] < 70, 'human', f"unforgiving: a clumsier player gets only {m['novice_progress_pct']:.0f}% as far")
    say(m['novice_crashes'] > m['street_crashes'] + 2, 'human', f"unforgiving: a clumsier player crashes {m['novice_crashes']:.0f} times, a careful one {m['street_crashes']:.0f}")
    say(m['street_crashes'] > 0, 'street', f"the same careful driver crashed it {m['street_crashes']:.0f} times")
    say(m['street_off_road_pct'] > 15, 'street', f"ran off the road {m['street_off_road_pct']:.0f}% of the time")
    return out


FEEL = ['0_60_s', 'brake60_m', 'step30R_lat_g', 'step60R_lat_g', 'step60R_respond_s', 'step60R_overshoot_pct', 'step60R_settle_s', 'step100R_slide_deg',
        'tap60_turn_deg', 'slalom_lag_s', 'slalom_slide_deg', 'lift60_slide_deg', 'trail60_slide_deg', 'power35_slide_deg', 'handbrake_slide_deg',
        'street_mean_mph', 'street_off_line_m', 'street_steer_taps_per_s', 'street_off_road_pct', 'street_crashes', 'tyre_sunk_pct', 'tyre_deepest_cm']


SENSES = ['see_steer_s', 'hear_slide_db', 'hear_verge_db', 'voice_low_hz', 'voice_high_hz', 'road_pops_per_min', 'road_pop_cm', 'view_jolt_dps2',
          'view_sways_per_min', 'car_hidden_pct', 'car_contrast', 'road_ahead_seen_pct', 'shimmer_pct', 'flow_60_vs_30', 'false_smoke_pct', 'stuck_s', 'rescues',
          'pad_mean_mph', 'pad_crashes', 'pad_off_road_pct', 'pad_wheels_against_pct', 'half_stick_grip_pct', 'novice_progress_pct', 'novice_crashes', 'novice_off_road_pct', 'wheels_against_key_pct', 'wheel_strobe_pct', 'frame_ms', 'frame_p95_ms']


FEEL += ['step30R_swingback_pct', 'step60R_swingback_pct', 'step100R_swingback_pct', 'step60R_slide_deg', 'step30R_slide_deg']


def outliers(per_car):
    """Cars far from the rest of the run on a handling number, by median and median deviation."""
    out = {car: [] for car in per_car}
    for name in FEEL:
        vals = {c: m[name] for c, m in per_car.items() if name in m}
        if len(vals) < 8:
            continue
        mid = statistics.median(vals.values())
        spread = max(1.4826 * statistics.median(abs(v - mid) for v in vals.values()), 0.04 * abs(mid), 1e-6)
        for car, v in vals.items():
            if abs(v - mid) / spread > 3.5:
                out[car].append(('unusual', f'{name} is {v:.2f}; the typical car here is {mid:.2f}'))
    return out


# ----- pictures of the numbers -----
def charts(path, title, mine, everyone):
    from PIL import Image, ImageDraw, ImageFont
    panels = [('launch', 'speed_mps', 'Full throttle: speed (m/s)', 25), ('brake60', 'speed_mps', '60-0: speed (m/s)', 5),
              ('step30R', 'yaw_rate_dps', '30 mph, hold right 3.5 s: yaw rate (°/s)', 6), ('step60R', 'yaw_rate_dps', '60 mph, hold right 3.5 s: yaw rate (°/s)', 6),
              ('step60R', 'slip_angle_deg', '60 mph, hold right: slide angle (°)', 6), ('step60R', 'steer_deg', '60 mph, hold right: road wheels (°)', 6),
              ('step100R', 'yaw_rate_dps', '100 mph, hold right: yaw rate (°/s)', 6), ('slalom50', 'yaw_rate_dps', '50 mph slalom: yaw rate (°/s)', 7),
              ('lift60', 'slip_angle_deg', 'Lift off at 2 s in a 60 mph corner: slide (°)', 5), ('trail60', 'slip_angle_deg', 'Brake at 1 s in a 60 mph corner: slide (°)', 4),
              ('power35', 'slip_angle_deg', 'Full throttle and steering at 35 mph: slide (°)', 5), ('handbrake45', 'slip_angle_deg', 'Handbrake turn at 45 mph: slide (°)', 5)]
    w, h, bar = 480, 250, 40
    img = Image.new('RGB', (4 * w, 3 * h + bar), '#101116')
    draw, font = ImageDraw.Draw(img), ImageFont.load_default(14)
    draw.text((10, 10), f'{title}   orange: this car   grey: every other car in the run', '#ffffff', font)
    for i, (scenario, col, label, seconds) in enumerate(panels):
        x0, y0 = i % 4 * w + 46, i // 4 * h + bar + 26
        pw, ph = w - 60, h - 52
        own = mine[scenario]
        end = bisect.bisect(own['t'], seconds)
        lines = [d[scenario][col][:end] for d in everyone]
        flat = sorted(v for line in lines for v in line)
        # One car in a spin must not flatten everybody else's line.
        lo, hi = min(flat[len(flat) // 100], min(own[col][:end])), max(flat[-1 - len(flat) // 100], max(own[col][:end]))
        hi = max(hi, lo + 1e-3)
        draw.text((x0 - 36, y0 - 22), label, '#dddddd', font)
        draw.rectangle((x0, y0, x0 + pw, y0 + ph), outline='#333640')
        for v in (lo, hi):
            draw.text((x0 - 42, y0 + ph * (hi - v) / (hi - lo) - 7), f'{v:.0f}', '#9a9da8', font)
        if lo < 0 < hi:
            y = y0 + ph * hi / (hi - lo)
            draw.line((x0, y, x0 + pw, y), '#4a4e5c')
        draw.text((x0 + pw - 28, y0 + ph + 3), f'{seconds} s', '#9a9da8', font)
        for line, colour, width in [*((x, '#565a68', 1) for x in lines), (own[col][:end], '#ff9a3c', 3)]:
            pts = [(x0 + pw * k / max(1, end - 1), y0 + ph * min(1, max(0, (hi - v) / (hi - lo)))) for k, v in enumerate(line)]
            draw.line(pts, colour, width)
    img.save(path)


# ----- commands -----
def load_csv(path):
    with open(path, newline='') as f:
        reader = csv.reader(f)
        columns = next(reader)[1:]
        rows = [(r[0], [float(x) if x else None for x in r[1:]]) for r in reader]
    data = {}
    for scenario, vals in rows:
        for c, v in zip(columns, vals):
            data.setdefault(scenario, {}).setdefault(c, []).append(v)
    return columns, rows, data


def pick(db, how, per_game):
    if how == 'curated':
        return [c for cars in CURATED_PICKS.values() for c in cars[:per_game]]
    catalog = json.loads((ROOT / 'csharp/src/Racer.Core/Assets/catalog.json').read_text())['cars']
    seen = dict(db.execute('SELECT car, COUNT(*) FROM cars GROUP BY car'))
    chosen = []
    for game in CURATED_PICKS:
        pool = [c['id'] for c in catalog if game_of(c['id']) == game]
        # Spread the picks over the game's list instead of taking neighbours, which are often trims of one model.
        pool = [pool[i * 37 % len(pool)] for i in range(len(pool))] if len(pool) % 37 else pool
        chosen += sorted(pool, key=lambda c: seen.get(c, 0))[:per_game]
    return chosen


def build():
    r = subprocess.run(['dotnet', 'build', str(ROOT / 'csharp/src/Racer.Game'), '-c', 'Release', '-v', 'q', '-p:RunAnalyzers=false'], env=ENV, capture_output=True, text=True)
    if r.returncode:
        sys.exit('The game does not build:\n' + '\n'.join(sorted({x for x in r.stdout.splitlines() if 'error' in x})))


def work_through(jobs, commands):
    """Run commands side by side, stopping everything if the folder reaches the storage limit. Returns the names that failed."""
    waiting, running, failed = list(commands.items()), {}, []
    try:
        while waiting or running:
            while waiting and len(running) < jobs:
                name, cmd = waiting.pop(0)
                log = open(HOME / 'work' / f'{name}.log', 'w')
                # Scratch files go in the counted folder too, so nothing escapes the limit or the clean-up.
                running[name] = (subprocess.Popen(cmd, env=ENV | {'TMPDIR': str(HOME / 'work')}, stdout=log, stderr=log), log, time.monotonic())
            time.sleep(0.25)
            if (used := size_of(HOME)) > LIMIT:
                raise SystemExit(f'Stopped: {used / 1e9:.1f} GB used, the limit is {LIMIT / 1e9:.0f} GB')
            for name, (p, log, began) in list(running.items()):
                if p.poll() is None and time.monotonic() - began > 600:
                    p.kill()
                    p.wait()
                if p.poll() is None:
                    continue
                log.close()
                del running[name]
                if p.returncode:
                    failed.append(name)
                    print(f'  FAIL {name}\n' + (HOME / 'work' / f'{name}.log').read_text()[-1500:])
                else:
                    print(f'  ok   {name}  {time.monotonic() - began:.0f}s', flush=True)
    finally:
        for p, log, _ in running.values():
            p.kill()
            p.wait()
            log.close()
    return failed


def run(args):
    db = open_db()
    cars = args.cars.split(',') if args.cars else pick(db, args.pick, args.per_game)
    build()
    purge()
    (HOME / 'work').mkdir(parents=True)
    media = HOME / 'media'
    media.mkdir()
    video = shutil.which('ffmpeg') and not args.no_video
    if not video and not args.no_media and not args.no_video:
        print('ffmpeg is not installed, so there will be pictures but no videos')
    flags = ['--assist', args.assist] + (['--no-media'] if args.no_media else []) + ([] if video else ['--no-video'])
    began = time.monotonic()
    try:
        failed = work_through(args.jobs, {c: ['dotnet', str(DLL), '--playtest', str(HOME / 'work' / c), '--car', c, *flags] for c in cars})
        done = [c for c in cars if c not in failed]
        rev = subprocess.run(['git', 'describe', '--always', '--dirty'], cwd=ROOT, capture_output=True, text=True).stdout.strip()
        run_id = db.execute("INSERT INTO runs(started, revision, note) VALUES(datetime('now'), ?, ?)", (rev, f'assist {args.assist}. {args.note}')).lastrowid
        everything, metrics, specs, rows_of = {}, {}, {}, {}
        for car in done:
            work = HOME / 'work' / car
            specs[car] = json.loads((work / 'car.json').read_text())
            columns, rows, everything[car] = load_csv(work / 'telemetry.csv')
            rows_of[car] = db.execute('INSERT INTO cars(run, car, game, name, spec) VALUES(?, ?, ?, ?, ?)',
                                      (run_id, car, game_of(car), specs[car]['name'], json.dumps(specs[car]))).lastrowid
            store_samples(db, rows_of[car], columns, rows)
            metrics[car] = measure(everything[car], specs[car])
            db.executemany('INSERT INTO metrics VALUES(?, ?, ?)', ((rows_of[car], k, v) for k, v in metrics[car].items()))
        odd = outliers(metrics)
        for a, b in twins(metrics).items():
            odd[a].append(('character', f'drives almost exactly like {specs[b]["name"]}'))
        # Two cars whose engines reach the same note at redline sound like the same car.
        notes = {c: round(m['voice_high_hz'] / 4) for c, m in metrics.items() if 'voice_high_hz' in m}
        for c, note in notes.items():
            same = sum(x == note for x in notes.values()) - 1
            if same >= max(2, len(notes) // 5):
                odd[c].append(('character', f'has the same engine voice as {same} of the other {len(notes) - 1} cars'))
        for car in done:
            db.executemany('INSERT INTO findings VALUES(?, ?, ?)', ((rows_of[car], *f) for f in judge(metrics[car], specs[car]) + odd[car]))
            if not args.no_media:
                (HOME / 'work' / car).rename(media / car)
                (media / car / 'telemetry.csv').unlink()
                charts(media / car / 'charts.png', f"{specs[car]['name']} ({car})", everything[car], [everything[c] for c in done if c != car])
        # Smoothness is timed alone, one car per game, because anything running beside it would be measured too.
        for car in {game_of(c): c for c in reversed(done)}.values():
            r = subprocess.run(['dotnet', str(DLL), '--playtest', '-', '--car', car, '--pace'], env=ENV | {'TMPDIR': str(HOME / 'work')}, capture_output=True, text=True, timeout=60)
            if r.returncode:
                print(f'  could not time {car}: {r.stderr[-300:]}')
                continue
            pace = json.loads(r.stdout.splitlines()[-1])
            db.executemany('INSERT INTO metrics VALUES(?, ?, ?)', ((rows_of[car], k, v) for k, v in pace.items()))
            if pace['frame_p95_ms'] > 16.7:
                db.execute('INSERT INTO findings VALUES(?, ?, ?)', (rows_of[car], 'human', f"drops below 60 fps at 1440x900: {pace['frame_ms']:.1f} ms a frame, {pace['frame_p95_ms']:.1f} ms one frame in 20"))
        db.commit()
        trim(db)
    finally:
        shutil.rmtree(HOME / 'work', ignore_errors=True)
    report(db, run_id)
    print(f'\n{len(done)} of {len(cars)} cars in {time.monotonic() - began:.0f} s. Pictures {size_of(media) / 1e6:.0f} MB in {media}, '
          f"database {(HOME / 'playtest.sqlite').stat().st_size / 1e6:.0f} MB.")
    if not args.no_media:
        print(QUESTIONS)
        print('When you have looked at them, run: tools/playtest.py done')
    return 1 if failed else 0


QUESTIONS = '''
Now play it. Look at walkaround, moments_angles, street_chase, the _sound pictures and charts for each car, then answer as a player:
  First second   What do I notice before I think? Is the car sitting on the road, and is it the car I picked?
  Hands          Do I trust it? Does the same key press always do the same thing, or am I fighting it or waiting for it?
  Ears           Eyes shut, could I tell speed, gear, grip and which car this is?
  Stomach        Does the view sway, hop or stutter? Would I still want to be here in twenty minutes?
  Fairness       When it went wrong, was it my mistake, and could I see it coming and recover?
  Character      Would I know this car from the last one, and does it live up to its name?
  Again          Do I want another go?
Save each verdict with: tools/playtest.py note CAR 1-5 "..."'''


def report(db, run_id=None):
    run_id = run_id or db.execute('SELECT MAX(id) FROM runs').fetchone()[0]
    row = db.execute('SELECT started, revision, note FROM runs WHERE id = ?', (run_id,)).fetchone()
    if not row:
        sys.exit('There is no such run')
    cars = db.execute('SELECT id, car, name, game, spec FROM cars WHERE run = ? ORDER BY id', (run_id,)).fetchall()
    print(f"\nRun {run_id}, {row[0]} UTC, {row[1]} {row[2] or ''}")
    # What nearly every car has wrong is the game's fault, and is said once.
    shapes = [(re.sub(r'[-+]?[0-9.]+', '#', d), a, d, c)
              for a, d, c in db.execute('SELECT area, detail, c.id FROM findings f JOIN cars c ON c.id = f.car WHERE c.run = ?', (run_id,))]
    common = collections.Counter(s for s, _ in {(s, c) for s, _, _, c in shapes})
    print('\n== Whole game (at least 60% of the cars; the figures are one example)')
    for shape, count in common.most_common():
        if count >= len(cars) * 0.6 and len(cars) > 1:
            area, detail = next((a, d) for s, a, d, _ in shapes if s == shape)
            print(f'  {area:<10}{count} of {len(cars)}: {detail}')
    game = None
    for cid, car, name, g, spec in cars:
        if g != game:
            game = g
            print(f'\n== {game}')
        spec = json.loads(spec)
        print(f"{name} ({car}) on {spec['forza_media']}: {spec['power_kw'] / 0.7457:.0f} hp, {spec['mass_kg']:.0f} kg, {spec['forza_drive']}")
        for area, detail in db.execute('SELECT area, detail FROM findings WHERE car = ?', (cid,)):
            if common[re.sub(r'[-+]?[0-9.]+', '#', detail)] < len(cars) * 0.6:
                print(f'  {area:<10}{detail}')
        for rating, note in db.execute('SELECT rating, note FROM notes WHERE run = ? AND car = ?', (run_id, car)):
            print(f"  {'played':<10}{f'{rating}/5 ' if rating else ''}{note}")
    for rating, note in db.execute("SELECT rating, note FROM notes WHERE run = ? AND car = 'game'", (run_id,)):
        print(f'\nPlayed, the game as a whole: {rating}/5 {note}')
    print('\nBy driven wheels, same driver and same road (middle car):')
    names = ['street_mean_mph', 'street_crashes', 'street_off_road_pct', 'wheels_against_key_pct', 'pad_mean_mph', 'pad_crashes', 'pad_off_road_pct']
    print(f"  {'':<10}" + ''.join(f'{n:>24}' for n in names))
    for drive in ('fwd', 'awd', 'rwd'):
        found = [[v for v, spec in db.execute('SELECT value, spec FROM metrics m JOIN cars c ON c.id = m.car WHERE c.run = ? AND m.name = ?', (run_id, n))
                  if json.loads(spec)['forza_drive'] == drive] for n in names]
        if found[0]:
            print(f'  {drive} x{len(found[0]):<5}' + ''.join(f'{statistics.median(v):>24.1f}' for v in found))
    print('\nAcross the run (lowest, median, highest):')
    for name in FEEL + SENSES:
        vals = sorted(v for (v,) in db.execute('SELECT value FROM metrics m JOIN cars c ON c.id = m.car WHERE c.run = ? AND m.name = ?', (run_id, name)))
        if vals:
            print(f'  {name:<26}{vals[0]:>9.2f}{statistics.median(vals):>9.2f}{vals[-1]:>9.2f}')


def compare(db, a, b):
    def load(r):
        return {(c, n): v for c, n, v in db.execute('SELECT c.car, m.name, m.value FROM metrics m JOIN cars c ON c.id = m.car WHERE c.run = ?', (r,))}

    def findings(r):
        return dict(db.execute('SELECT f.area, COUNT(*) FROM findings f JOIN cars c ON c.id = f.car WHERE c.run = ? GROUP BY f.area', (r,)))
    old, new = load(a), load(b)
    shared = sorted({c for c, _ in old} & {c for c, _ in new})
    if not shared:
        sys.exit('Those runs share no cars')
    print(f'{len(shared)} cars in both runs. Median, run {a} -> run {b}:')
    for name in FEEL + SENSES:
        x, y = [old[c, name] for c in shared if (c, name) in old], [new[c, name] for c in shared if (c, name) in new]
        if x and y:
            print(f'  {name:<26}{statistics.median(x):>9.2f} -> {statistics.median(y):.2f}')
    fa, fb = findings(a), findings(b)
    print('Findings (all cars): ' + ', '.join(f'{k} {fa.get(k, 0)} -> {fb.get(k, 0)}' for k in sorted(fa | fb)))


def strip(args):
    build()
    out = HOME / 'media' / args.car
    shutil.rmtree(HOME / 'work', ignore_errors=True)
    (HOME / 'work').mkdir(parents=True)
    try:
        failed = work_through(1, {args.car: ['dotnet', str(DLL), '--playtest', str(out), '--car', args.car, '--strip', args.scenario, '--assist', args.assist,
                                             '--from', str(args.start), '--to', str(args.stop), '--fps', str(args.fps)]})
    finally:
        shutil.rmtree(HOME / 'work', ignore_errors=True)
    print(out)
    return 1 if failed else 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest='cmd', required=True)
    p = sub.add_parser('run')
    p.add_argument('--cars')
    p.add_argument('--pick', choices=['curated', 'fresh'], default='curated')
    p.add_argument('--per-game', type=int, default=5)
    p.add_argument('--jobs', type=int, default=max(1, (os.cpu_count() or 4) // 3))
    p.add_argument('--no-media', action='store_true')
    p.add_argument('--no-video', action='store_true')
    p.add_argument('--note', default='')
    p.add_argument('--assist', choices=['full', 'light', 'off'], default='light', help='steering assist')
    p = sub.add_parser('report')
    p.add_argument('--run', type=int)
    p = sub.add_parser('compare')
    p.add_argument('a', type=int)
    p.add_argument('b', type=int)
    p = sub.add_parser('strip')
    p.add_argument('car')
    p.add_argument('scenario', choices=['shakedown', 'street', 'novice', 'pad'])
    p.add_argument('start', type=float)
    p.add_argument('stop', type=float)
    p.add_argument('--fps', type=float, default=10)
    p.add_argument('--assist', choices=['full', 'light', 'off'], default='light', help='steering assist')
    p = sub.add_parser('note')
    p.add_argument('car', help='a car, or "game" for the whole thing')
    p.add_argument('rating', type=int, choices=range(1, 6))
    p.add_argument('text')
    sub.add_parser('done')
    args = ap.parse_args()
    if args.cmd == 'run':
        return run(args)
    if args.cmd == 'strip':
        return strip(args)
    if args.cmd == 'done':
        freed = size_of(HOME / 'media') + size_of(HOME / 'work')
        purge()
        print(f'Deleted {freed / 1e6:.0f} MB of pictures and videos. The telemetry stays in {HOME / "playtest.sqlite"}')
        return 0
    db = open_db()
    if args.cmd == 'note':
        last = db.execute('SELECT MAX(id) FROM runs').fetchone()[0]
        if args.car != 'game' and not db.execute('SELECT 1 FROM cars WHERE run = ? AND car = ?', (last, args.car)).fetchone():
            sys.exit(f'{args.car} was not in run {last}')
        db.execute('INSERT INTO notes VALUES(?, ?, ?, ?)', (last, args.car, args.rating, args.text))
        db.commit()
        return 0
    return report(db, args.run) if args.cmd == 'report' else compare(db, args.a, args.b)


if __name__ == '__main__':
    sys.exit(main())
