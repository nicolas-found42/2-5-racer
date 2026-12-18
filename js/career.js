
// ---------- saved progress and championship rules ----------
import { clamp, hashf } from './util.js';
import { COUNTRIES, STAGES, RIVALS, POINTS } from './countries.js';
import { CARS, CAR_BY_ID, STARTER_CAR } from './cars.js';
import { PARS } from './pars.js';
import { packGhost } from './sim.js';


export const SAVE_KEY = '2-5-racer.save.v1', GHOST_KEY = '2-5-racer.ghost.';
export const MEDAL_NAMES = ['', 'Bronze', 'Silver', 'Gold'];
export const MEDAL_PAY = [0, 300, 700, 1200];
export const RALLY_PAY = [3000, 2200, 1600, 1100, 800, 400, 200, 100];
export const UNLOCK_POS = 5;
export function defaultSave() {
  return {
    v: 1, credits: 0, owned: { [STARTER_CAR]: 1 }, car: STARTER_CAR, paint: {}, best: {}, paidMedal: {}, paidRally: {}, seen: {}, scoreV: 3, open: 0,
    set: { vol: 0.8, music: 1, voice: 1, notes: 1, cam: 'fixed', camV: 2, auto: null, vib: 1, gfx: 1, mph: 0, ghost: 1, steer: 'buttons', assist: 1 },
    stats: { runs: 0, dist: 0, air: 0, hits: 0, time: 0 }, stamp: 0,
  };
}
export const Save = {
  d: defaultSave(), ok: true, cloud: null,
  load() {
    try {
      const s = localStorage.getItem(SAVE_KEY);
      if (s) this.merge(JSON.parse(s));
    } catch (e) { this.ok = false; }
  },
  merge(o) {
    if (!o || o.v !== 1) return;
    const d = defaultSave();
    for (const k in o) if (k === 'set' || k === 'stats') Object.assign(d[k], o[k]); else d[k] = o[k];
    if (!d.set.camV) { d.set.camV = 2; d.set.cam = 'fixed'; } // version 3 made the fixed view the default
    this.d = d;
    if (!(o.scoreV >= 3)) { // version 9 changed the handling: old times no longer compare, so they are cleared. Open rallies, cars and credits stay.
      let open = d.open || 0;
      try { for (let ci = 1; ci < COUNTRIES.length && unlocked(ci); ci++) open = Math.max(open, ci); } catch (e) { /* keep what we have */ }
      d.open = open; d.best = {}; d.scoreV = 3;
      try { for (const s of STAGES) localStorage.removeItem(GHOST_KEY + s.id); localStorage.setItem(SAVE_KEY, JSON.stringify(d)); } catch (e) { /* ignore */ }
    }
  },
  store() {
    this.d.stamp = Date.now();
    try { localStorage.setItem(SAVE_KEY, JSON.stringify(this.d)); this.ok = true; } catch (e) { this.ok = false; }
    if (this.cloud) this.cloud.push();
  },
  ghost(id) { try { const s = localStorage.getItem(GHOST_KEY + id); return s ? JSON.parse(s) : null; } catch (e) { return null; } },
  setGhost(id, g) { try { localStorage.setItem(GHOST_KEY + id, JSON.stringify(g)); } catch (e) { /* storage full or blocked: the ghost is a nicety */ } },
  // optional account save: each player's own private document, when the page is granted a database
  async initCloud(onPull) {
    try {
      if (!window.claude || !window.claude.use) return;
      const [db, user] = await Promise.all([window.claude.use('db'), window.claude.use('user')]);
      if (!db || !user) return;
      const id = await user.id(); if (!id) return;
      const ref = db.doc('data/users/' + id + '/save');
      const c = { on: false, busy: false, dirty: false, timer: 0 };
      c.push = () => { if (!c.on) return; c.dirty = true; clearTimeout(c.timer); c.timer = setTimeout(c.flush, 1500); };
      c.flush = async () => {
        if (c.busy || !c.dirty) return;
        c.busy = true; c.dirty = false;
        try { await ref.set(JSON.parse(JSON.stringify(Save.d))); } catch (e) { if (e && (e.code === 'invalid_argument' || e.code === 'revoked' || e.code === 'not_granted' || e.code === 'quota_exceeded')) c.on = false; }
        c.busy = false; if (c.dirty && c.on) c.push();
      };
      const snap = await ref.get();
      c.on = true; this.cloud = c;
      const o = snap.exists ? snap.data() : null;
      if (o && o.v === 1 && (o.stamp || 0) > (this.d.stamp || 0)) {
        this.merge(JSON.parse(JSON.stringify(o)));
        try { localStorage.setItem(SAVE_KEY, JSON.stringify(this.d)); } catch (e) { /* local copy is optional here */ }
        if (onPull) onPull();
      } else if (this.d.stamp) c.push();
    } catch (e) { /* no account save in this view */ }
  },
  reset() {
    const set = this.d.set;
    try { for (const s of STAGES) localStorage.removeItem(GHOST_KEY + s.id); } catch (e) { /* ignore */ }
    this.d = defaultSave(); this.d.set = set; this.store();
  },
};

export function parOf(stage) { return PARS[stage.id]; }
export function medalTimes(stage) { const p = parOf(stage); return [p * 1.4, p * 1.2, p * 1.07]; } // bronze, silver, gold
export function medalFor(stage, t) { const m = medalTimes(stage); return t <= m[2] ? 3 : t <= m[1] ? 2 : t <= m[0] ? 1 : 0; }
export function rivalTime(stage, ri) {
  const r = RIVALS[ri], p = parOf(stage);
  const wob = (hashf(ri * 7 + 1, stage.no * 13 + 5, 99) - 0.5) * 0.05;
  // every driver has a home rally
  const home = r.flag === stage.country.id ? -0.025 : 0;
  return p * (r.pace + wob + home);
}
export function rankRows(rows) {
  rows.sort((a, b) => a.t - b.t);
  rows.forEach((r, i) => { r.pos = i + 1; r.gap = r.t - rows[0].t; });
  return rows;
}
export function stageBoard(stage, myT) {
  const rows = RIVALS.map((r, i) => ({ name: r.name, flag: r.flag, t: rivalTime(stage, i) }));
  if (myT != null) rows.push({ name: 'You', you: true, t: myT });
  return rankRows(rows);
}
// classification over the stages of a rally the player has finished
export function rallyBoard(country) {
  const best = Save.d.best, done = country.stages.filter(s => best[s.id]);
  if (!done.length) return null;
  const rows = RIVALS.map((r, i) => ({ name: r.name, flag: r.flag, t: done.reduce((a, s) => a + rivalTime(s, i), 0) }));
  rows.push({ name: 'You', you: true, t: done.reduce((a, s) => a + best[s.id].t, 0) });
  rankRows(rows);
  return { rows, complete: done.length === country.stages.length, done: done.length, pos: rows.find(r => r.you).pos };
}
export function rallyPos(country) { const b = rallyBoard(country); return b && b.complete ? b.pos : 0; }
export function unlocked(ci) { if (ci === 0 || ci <= (Save.d.open || 0)) return true; const p = rallyPos(COUNTRIES[ci - 1]); return p > 0 && p <= UNLOCK_POS; }
export function seasonBoard() {
  const pts = {}; RIVALS.forEach(r => pts[r.name] = 0); pts.You = 0;
  let rallies = 0;
  for (const c of COUNTRIES) { const b = rallyBoard(c); if (!b || !b.complete) continue; rallies++; b.rows.forEach(r => pts[r.name] += POINTS[r.pos - 1] || 0); }
  const rows = Object.keys(pts).map(n => ({ name: n, you: n === 'You', pts: pts[n], flag: (RIVALS.find(r => r.name === n) || {}).flag }));
  rows.sort((a, b) => b.pts - a.pts || (a.you ? -1 : 1));
  rows.forEach((r, i) => r.pos = i + 1);
  return { rows, rallies, pos: rows.find(r => r.you).pos, complete: rallies === COUNTRIES.length };
}
export function nextStage() {
  for (let ci = 0; ci < COUNTRIES.length; ci++) { if (!unlocked(ci)) break; for (const s of COUNTRIES[ci].stages) if (!Save.d.best[s.id]) return s; }
  // everything driven: point at the weakest rally the player can still improve
  let worst = null, wp = 0;
  for (let ci = 0; ci < COUNTRIES.length; ci++) { if (!unlocked(ci)) break; const p = rallyPos(COUNTRIES[ci]); if (p > wp) { wp = p; worst = COUNTRIES[ci]; } }
  return (worst || COUNTRIES[0]).stages[0];
}
export function medalCount() { let n = 0, g = 0; for (const s of STAGES) { const b = Save.d.best[s.id]; if (b && b.medal) { n++; if (b.medal === 3) g++; } } return { n, g }; }

// bank a finished run; returns what changed, for the results screen
export function bankRun(run) {
  const stage = run.W.stage, c = stage.country, d = Save.d, t = run.finishT;
  const prev = d.best[stage.id] || null;
  const posBefore = rallyPos(c), seasonBefore = seasonBoard();
  const out = { t, prev: prev ? prev.t : null, newBest: !prev || t < prev.t, medal: medalFor(stage, t), pay: [], credits: 0, unlockedNext: false };
  const add = (label, n) => { if (n > 0) { out.pay.push([label, n]); out.credits += n; } };
  add('Stage finished', 150);
  if (run.hits === 0 && run.resets === 0) add('Clean run', 100);
  const paid = d.paidMedal[stage.id] || 0;
  if (out.medal > paid) { add(MEDAL_NAMES[out.medal] + ' medal', MEDAL_PAY[out.medal] - MEDAL_PAY[paid]); d.paidMedal[stage.id] = out.medal; }
  const nextWasOpen = unlocked(stage.ci + 1);
  if (out.newBest) {
    d.best[stage.id] = { t, splits: run.splitT.slice(), medal: Math.max(out.medal, prev ? prev.medal : 0), car: run.car.spec.id };
    Save.setGhost(stage.id, { data: packGhost(run.rec), car: run.car.spec.id, paint: d.paint[run.car.spec.id] || 0, t });
  } else if (out.medal > prev.medal) prev.medal = out.medal;
  const posAfter = rallyPos(c);
  out.rallyPos = posAfter; out.rallyDone = posAfter > 0; out.rallyJust = posAfter > 0 && posBefore === 0;
  if (posAfter > 0) {
    const paidR = d.paidRally[c.id] || 9;
    if (posAfter < paidR) { add(c.rally + ' P' + posAfter, RALLY_PAY[posAfter - 1] - (paidR <= 8 ? RALLY_PAY[paidR - 1] : 0)); d.paidRally[c.id] = posAfter; }
  }
  out.unlockedNext = !nextWasOpen && stage.ci + 1 < COUNTRIES.length && unlocked(stage.ci + 1);
  const sb = seasonBoard();
  out.champion = sb.complete && sb.pos === 1 && !(seasonBefore.complete && seasonBefore.pos === 1);
  out.seasonDone = sb.complete && !seasonBefore.complete;
  d.credits += out.credits;
  d.stats.runs++; d.stats.dist += run.W.track.length / 7.5 / 1000; d.stats.air += run.airT; d.stats.hits += run.hits; d.stats.time += t;
  Save.store();
  out.board = stageBoard(stage, t);
  out.stagePos = out.board.find(r => r.you).pos;
  return out;
}
