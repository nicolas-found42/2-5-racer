'use strict';
// Scenery placement strategies. Each method handles one category of scenery.
// The class encapsulates all shared helpers (add, at, hw, etc.) so strategies
// can be developed and tested independently.

import { TAU, clamp, lerp, sign, angDiff, smooth, hashf, hash2, mulberry32, shadeCol, mixCol, cssCol, makeCanvas, fbm, vnoise } from './util.js';
import { SURFS, SURF, STEP, trackQuery, trackPoint } from './tracks.js';
import { getModel } from './models.js';
import { ALIGNED, OB_CIRCLE, OB_BOX, OB_KNOCK, OB_ANIM, OB_GONE } from './world_constants.js';

export class SceneryPlacement {
  constructor(W, riverAt, lakeAt) {
    this.W = W;
    this.riverAt = riverAt;
    this.lakeAt = lakeAt;
    this.tr = W.track;
    this.th = W.theme;
    this.rnd = mulberry32(W.seed * 7 + 13);
    this.P = { x: 0, y: 0, a: 0 };
    this.Q = { i: -1, fi: 0, d: 0, ad: 1e9 };
    this.occ = new Map();
    this.hasGorge = W.rivers.some(r => r.gorge);
    this.tarmac = W.country.surf === 'tarmac';
    this.R = 520;
    this.F = this.th.forest;
    this.O = this.th.open;
    this.SD = this.th.side;
  }

  occKey(cx, cy) { return cx * 100003 + cy; }

  mIdx(name) {
    const W = this.W;
    let i = W.modelIdx[name];
    if (i === undefined) { i = W.models.length; W.models.push(getModel(name, W.night)); W.modelIdx[name] = i; }
    return i;
  }

  free(x, y, r) {
    const gx = Math.floor(x / 32), gy = Math.floor(y / 32);
    for (let yy = gy - 1; yy <= gy + 1; yy++) for (let xx = gx - 1; xx <= gx + 1; xx++) {
      const l = this.occ.get(this.occKey(xx, yy)); if (!l) continue;
      for (let j = 0; j < l.length; j += 3) { const dx = l[j] - x, dy = l[j + 1] - y, rr = l[j + 2] + r; if (dx * dx + dy * dy < rr * rr) return false; }
    }
    return true;
  }

  add(name, x, y, rot, o) {
    const W = this.W;
    const m = name ? getModel(name, W.night) : null;
    let fl = 0, r = 0, hx = 0, hy = 0;
    const col = o && o.col !== undefined ? o.col : (m ? m.col : 0);
    if (Array.isArray(col)) { fl |= OB_BOX; hx = col[0]; hy = col[1]; r = Math.hypot(hx, hy); }
    else if (col > 0) { fl |= OB_CIRCLE; r = col; }
    const fr = Math.max(r * 0.9, o && o.space || 2.5);
    if (Number.isNaN(x) || Number.isNaN(y)) return -1;
    if (this.hasGorge && !(o && o.force) && this.riverAt(W, x, y) > -5 && W._rv.gorge) return -1;
    if (!(o && o.force) && !this.free(x, y, fr)) return -1;
    if (m && m.knock) fl |= OB_KNOCK;
    if (o && o.anim) fl |= OB_ANIM;
    const k = this.occKey(Math.floor(x / 32), Math.floor(y / 32));
    let l = this.occ.get(k); if (!l) { l = []; this.occ.set(k, l); }
    l.push(x, y, Array.isArray(col) ? Math.min(hx, hy) + 2 : fr);
    if (Array.isArray(col) && Math.max(hx, hy) > 8) {
      const c = Math.cos(rot), s = Math.sin(rot), ex = hx > hy ? hx * 0.6 : 0, ey = hx > hy ? 0 : hy * 0.6;
      for (const sg of [-1, 1]) { const qx = x + (ex * c - ey * s) * sg, qy = y + (ex * s + ey * c) * sg, kk = this.occKey(Math.floor(qx / 32), Math.floor(qy / 32)); let ll = this.occ.get(kk); if (!ll) { ll = []; this.occ.set(kk, ll); } ll.push(qx, qy, Math.min(hx, hy) + 2); }
    }
    W.ox.push(x); W.oy.push(y); W.orot.push(rot); W.om.push(m ? this.mIdx(name) : -1); W.ofl.push(fl); W.or.push(r); W.ohx.push(hx); W.ohy.push(hy);
    return W.ox.length - 1;
  }

  pick(list) {
    let t = 0; for (const e of list) t += e[1];
    let r = this.rnd() * t;
    for (const e of list) { r -= e[1]; if (r <= 0) return e[0]; }
    return list[0][0];
  }

  hw(i) { return this.tr.w[clamp(Math.round(i), 0, this.tr.n - 1)]; }

  at(fi, off) { return trackPoint(this.tr, clamp(fi, 0, this.tr.n - 1.001), off, this.P); }

  curvAt(i) { return Math.abs(this.tr.k[clamp(Math.round(i), 0, this.tr.n - 1)]); }

  person(x, y, rot) {
    const k = (this.rnd() * 8) | 0;
    this.mIdx('p' + k + 'a'); this.mIdx('p' + k + 'b');
    return this.add('p' + k + 'a', x, y, rot, { anim: 1, space: 2.2 });
  }

  faceRoad(side, a) { return side > 0 ? a - Math.PI : a; }

  arch(name, i) {
    const P = this.P;
    this.at(i, 0); this.add(name, P.x, P.y, P.a, { force: 1, col: 0 });
    for (const sd of [-1, 1]) { this.at(i, sd * 34.5); this.add(null, P.x, P.y, 0, { force: 1, col: 3.2 }); }
  }

  crowd(i0, i1, side, deep) {
    const P = this.P, rnd = this.rnd, W = this.W;
    for (let i = i0; i < i1; i += 4) {
      const h = this.hw(i);
      if (this.curvAt(i) > 1 / 60) continue;
      this.at(i + 2, side * (h + 7));
      this.add(rnd() < 0.55 ? 'hoard' + ((rnd() * 6) | 0) : 'tape', P.x, P.y, P.a + (side > 0 ? Math.PI : 0), {});
      for (let r = 0; r < (deep || 2); r++) for (let k = 0; k < 4; k++) if (rnd() < 0.72) { this.at(i + k + rnd(), side * (h + 12 + r * 5 + rnd() * 2)); this.person(P.x, P.y, this.faceRoad(side, P.a) + (rnd() - 0.5) * 0.5); }
      if (rnd() < 0.16) { this.at(i + 2, side * (h + 26 + rnd() * 5)); this.add('flag_' + W.country.id, P.x, P.y, P.a + Math.PI / 2, {}); }
      if (rnd() < 0.1) { this.at(i + 2, side * (h + 40 + rnd() * 10)); this.add('parked' + ((rnd() * 5) | 0), P.x, P.y, P.a + (rnd() - 0.5) * 0.6, {}); }
      if (rnd() < 0.05) { this.at(i + 2, side * (h + 36 + rnd() * 6)); this.add('gazebo' + ((rnd() * 3) | 0), P.x, P.y, P.a, {}); }
    }
  }

  inVillage(i) {
    for (const z of this.tr.zones) if (z.t === 'village' && i >= z.i0 - 6 && i <= z.i1 + 6) return true;
    return false;
  }

  inZone(i) {
    const tr = this.tr;
    for (const z of tr.zones) if (i >= z.i0 - 10 && i <= z.i1 + 10) return true;
    return i < tr.startI + 30 || i > tr.finishI - 34;
  }

  dry(x, y, minEdge) {
    const W = this.W, tr = this.tr, Q = this.Q;
    if (W.rivers.length && this.riverAt(W, x, y) > -8) return false;
    trackQuery(tr, x, y, Q);
    if (Q.i >= 0 && Q.ad - tr.w[Q.i] < minEdge) return false;
    return this.lakeAt(W, x, y, Q.i >= 0 ? Q.ad : 1e9) < -0.012;
  }

  group(x, y, name, n, spread, ha) {
    const rnd = this.rnd;
    let c = 0;
    for (let k = 0; k < n * 3 && c < n; k++) {
      const gx = x + (rnd() - 0.5) * spread, gy = y + (rnd() - 0.5) * spread;
      if (this.dry(gx, gy, 20) && this.add(name, gx, gy, ha + (rnd() - 0.5) * 1.2, { space: 5 }) >= 0) c++;
    }
  }

  // ===== Placement strategies =====

  placeStartFinish() {
    const tr = this.tr, P = this.P, rnd = this.rnd;
    this.arch('arch_start', tr.startI); this.arch('arch_finish', tr.finishI);
    this.crowd(tr.startI - 34, tr.startI + 22, -1, 3); this.crowd(tr.startI - 34, tr.startI + 22, 1, 3);
    this.crowd(tr.finishI - 30, tr.finishI + 50, -1, 3); this.crowd(tr.finishI - 30, tr.finishI + 50, 1, 3);
    // service park behind the start, time control after the finish
    const i = tr.startI - 30, h = this.hw(i);
    this.at(i, -(h + 52)); this.add('service', P.x, P.y, P.a, {});
    this.at(i + 9, -(h + 50)); this.add('van', P.x, P.y, P.a + 0.2, {});
    this.at(i, h + 50); this.add('gazebo0', P.x, P.y, P.a, {});
    this.at(i + 8, h + 54); this.add('van', P.x, P.y, P.a + Math.PI - 0.15, {});
    this.at(tr.finishI + 62, -(this.hw(tr.finishI) + 14)); this.add('gazebo2', P.x, P.y, P.a, {});
    this.at(tr.finishI + 62, this.hw(tr.finishI) + 12); this.add('marshal_a', P.x, P.y, P.a, { anim: 1 }); this.mIdx('marshal_b');
    for (const sd of [-1, 1]) for (let k = 0; k < 3; k++) { this.at(tr.startI - 4 - k * 9, sd * (this.hw(tr.startI) + 3)); this.add('cone', P.x, P.y, 0, {}); }
  }

  placeSplits() {
    const P = this.P;
    for (const si of this.tr.splits) {
      for (const sd of [-1, 1]) { this.at(si, sd * (this.hw(si) + 5)); this.add('cp_flag', P.x, P.y, P.a + (sd > 0 ? Math.PI / 2 : -Math.PI / 2), { force: 1 }); }
      this.at(si - 3, this.hw(si) + 11); this.add('marshal_a', P.x, P.y, this.faceRoad(1, P.a), { anim: 1 }); this.mIdx('marshal_b');
    }
  }

  placeCrowdZones() {
    for (const z of this.tr.zones) if (z.t === 'crowd') { this.crowd(z.i0, z.i1, -1, 2); this.crowd(z.i0, z.i1, 1, 2); }
  }

  placeTrackMarks() {
    const tr = this.tr, th = this.th, P = this.P;
    for (const m of tr.marks) {
      if (m.t === 'jump') for (const sd of [-1, 1]) { this.at(m.i - 16, sd * (this.hw(m.i) + 6)); this.add('caution', P.x, P.y, P.a + Math.PI / 2, {}); }
      if (m.t === 'bridge' || m.t === 'gorge') {
        const ex = m.t === 'gorge' ? 8 : 0;
        for (let i = m.i - 12 - ex; i <= m.i + 8 + ex; i += 4) for (const sd of [-1, 1]) { this.at(i + 2, sd * (this.hw(i) + 1.5)); this.add(th.rail, P.x, P.y, P.a + (sd > 0 ? Math.PI : 0), { force: 1 }); }
      }
      if (m.t === 'ford') for (const sd of [-1, 1]) { this.at(m.i - 18, sd * (this.hw(m.i) + 6)); this.add('board', P.x, P.y, P.a + Math.PI / 2, {}); }
      if (m.t === 'land') { this.at(m.i, m.side * (this.hw(m.i) + m.off)); this.add(m.model, P.x, P.y, this.faceRoad(m.side, P.a), { force: 1 }); }
    }
  }

  placeCornerMarkings() {
    const tr = this.tr, P = this.P, rnd = this.rnd, tarmac = this.tarmac;
    for (const n of tr.notes) if (n.kind === 'turn') {
      const mid = (n.i + n.i1) / 2, out = -n.dir;
      if (n.sev <= 3) {
        const cnt = n.hp ? 4 : 3;
        for (let k = 0; k < cnt; k++) { const fi = mid + (k - (cnt - 1) / 2) * 4.2; this.at(fi, out * (this.hw(fi) + 9)); this.add(n.sev === 1 ? 'chev_red' : 'chev', P.x, P.y, P.a + (n.dir > 0 ? 0 : Math.PI), {}); }
      }
      if (n.sev <= 2) {
        for (let k = -1; k <= 1; k++) { this.at(mid + k * 2.4, n.dir * (this.hw(mid) + 3.5)); this.add(tarmac ? 'tyres_red' : (k ? 'tyres' : 'bale'), P.x, P.y, P.a, {}); }
        if (rnd() < 0.6) {
          const i0 = Math.round(mid - 5);
          for (let i = i0; i < i0 + 10; i += 3) { this.at(i, out * (this.hw(i) + 22)); this.add('tape', P.x, P.y, P.a, {}); for (let k = 0; k < 4; k++) if (rnd() < 0.7) { this.at(i + rnd() * 3, out * (this.hw(i) + 27 + rnd() * 7)); this.person(P.x, P.y, this.faceRoad(out, P.a)); } }
        }
      }
      if (n.sev <= 4 && tarmac && rnd() < 0.5) { this.at(n.i - 6, out * (this.hw(n.i) + 3)); this.add('cone', P.x, P.y, 0, {}); this.at(n.i - 3, out * (this.hw(n.i) + 3)); this.add('cone', P.x, P.y, 0, {}); }
    }
  }

  placeVillages() {
    const tr = this.tr, th = this.th, P = this.P, rnd = this.rnd, W = this.W;
    for (const z of tr.zones) if (z.t === 'village') {
      for (const side of [-1, 1]) {
        let s = z.i0 * STEP + rnd() * 20;
        while (s < z.i1 * STEP) {
          const name = this.pick(th.village.houses), m = getModel(name, W.night);
          const len = m.def.col ? m.def.col[0] * 2 : m.sw, dep = m.def.col ? m.def.col[1] * 2 : m.sh;
          const fi = (s + len / 2) / STEP, h = this.hw(fi);
          if (this.curvAt(fi) < 1 / 90 && this.curvAt(fi - 4) < 1 / 90 && this.curvAt(fi + 4) < 1 / 90) {
            this.at(fi, side * (h + 13 + dep / 2 + rnd() * 5));
            this.add(name, P.x, P.y, this.faceRoad(side, P.a), {});
          }
          const gap = 8 + rnd() * 26;
          if (gap > 14) {
            const gf = (s + len + gap / 2) / STEP;
            if (rnd() < 0.6) { this.at(gf, side * (h + 9)); this.add(th.village.fence, P.x, P.y, P.a, {}); }
            if (rnd() < 0.7) { this.at(gf + rnd() * 2, side * (h + 20 + rnd() * 16)); this.add(this.pick(th.village.props), P.x, P.y, P.a + (rnd() - 0.5), {}); }
          }
          if (rnd() < 0.5) { this.at((s + rnd() * len) / STEP, side * (h + 6.5)); this.add(this.pick(th.village.props), P.x, P.y, this.faceRoad(side, P.a), {}); }
          if (rnd() < 0.5) { this.at((s + rnd() * len) / STEP, side * (h + 7.5)); this.person(P.x, P.y, this.faceRoad(side, P.a)); }
          s += len + gap;
        }
      }
    }
  }

  placeTreks() {
    const tr = this.tr, th = this.th, P = this.P, rnd = this.rnd, W = this.W;
    W.spots = [];
    if (!th.trek) return;
    const T = th.trek, runs = []; let r0 = -1;
    for (let i = tr.startI + 40; i < tr.finishI - 40; i++) { const ok = this.curvAt(i) < 1 / 300 && !this.inZone(i); if (ok && r0 < 0) r0 = i; if ((!ok || i === tr.finishI - 41) && r0 >= 0) { runs.push([i - r0, r0, i]); r0 = -1; } }
    runs.sort((a, b) => b[0] - a[0]);
    for (const run of runs.slice(0, T.count || 1)) {
      const side = rnd() < 0.5 ? -1 : 1, back = rnd() < 0.5, cols = Math.min(Math.ceil(T.n / T.rows), Math.floor((run[0] - 8) * STEP / T.gap));
      const f0 = (run[1] + run[2]) / 2 - cols * T.gap / STEP / 2; W.spots.push({ t: 'trek', i: Math.round((run[1] + run[2]) / 2) });
      for (let c = 0; c < cols; c++) for (let r = 0; r < T.rows; r++) {
        if (rnd() < (T.skip || 0)) continue;
        const fi = f0 + (c * T.gap + (rnd() - 0.5) * T.gap * 0.5) / STEP; this.at(fi, side * (this.hw(fi) + 24 + r * 10 + rnd() * 5));
        if (this.dry(P.x, P.y, 16)) this.add(rnd() < (T.mix || 0) ? T.m2 : T.m, P.x, P.y, P.a + (back ? Math.PI : 0) + (rnd() - 0.5) * 0.3, { space: 4 });
      }
      if (T.lead) { const fi = back ? f0 - 3 : f0 + cols * T.gap / STEP + 3; this.at(fi, side * (this.hw(fi) + 26)); this.person(P.x, P.y, P.a + (back ? Math.PI : 0)); }
    }
  }

  placeHerds() {
    const tr = this.tr, th = this.th, P = this.P, rnd = this.rnd;
    if (!th.herd || !th.herdEvery) return;
    for (let fi = tr.startI + 16 + rnd() * th.herdEvery; fi < tr.finishI - 16; fi += th.herdEvery * (0.6 + rnd() * 0.8)) {
      if (this.inZone(fi)) continue;
      const side = rnd() < 0.5 ? -1 : 1, name = this.pick(th.herd), big = /elephant|rhino|giraffe|moose/.test(name);
      this.at(fi, side * (this.hw(fi) + 36 + rnd() * 90));
      this.group(P.x, P.y, name, big ? 2 + ((rnd() * 4) | 0) : 5 + ((rnd() * 8) | 0), big ? 90 : 64, rnd() * TAU);
    }
  }

  placeCamps() {
    const tr = this.tr, th = this.th, P = this.P, rnd = this.rnd, W = this.W;
    if (!th.campEvery) return;
    for (let fi = tr.startI + 60 + rnd() * th.campEvery; fi < tr.finishI - 40; fi += th.campEvery * (0.7 + rnd() * 0.6)) {
      if (this.inZone(fi) || this.curvAt(fi) > 1 / 120) continue;
      const side = rnd() < 0.5 ? -1 : 1, list = th.camp || [['parked0', 1], ['parked1', 1], ['parked2', 1], ['parked3', 1], ['gazebo0', 1], ['gazebo1', 0.7]];
      this.at(fi, side * (this.hw(fi) + 40 + rnd() * 16)); const cx = P.x, cy = P.y;
      if (!this.dry(cx, cy, 30) || !this.free(cx, cy, 16)) continue;
      this.add('campfire', cx, cy, 0, {}); W.spots.push({ t: 'camp', i: Math.round(fi) });
      const n = 3 + ((rnd() * 3) | 0), a0 = rnd() * TAU;
      for (let k = 0; k < n; k++) { const a = a0 + k * TAU / n + (rnd() - 0.5) * 0.5, r = 19 + rnd() * 7, px = cx + Math.cos(a) * r, py = cy + Math.sin(a) * r; if (this.dry(px, py, 22)) this.add(this.pick(list), px, py, a + Math.PI / 2 + (rnd() - 0.5) * 0.4, {}); }
      for (let k = 0; k < 5; k++) { const a = rnd() * TAU, r = 6 + rnd() * 4; this.person(cx + Math.cos(a) * r, cy + Math.sin(a) * r, a + Math.PI); }
    }
  }

  placeRoadsideScatter() {
    const tr = this.tr, th = this.th, P = this.P, Q = this.Q, rnd = this.rnd, W = this.W;
    const R = this.R, F = this.F, O = this.O, SD = this.SD;
    for (let fi = 2; fi < tr.n - 2; fi += 5) {
      const h = this.hw(fi), vil = this.inVillage(fi);
      for (let off = -R; off <= R; off += 20) {
        const o2 = off + (rnd() - 0.5) * 18;
        if (Math.abs(o2) < h + 4) continue;
        this.at(fi + (rnd() - 0.5) * 4.5, o2);
        const x = P.x, y = P.y, ta = P.a;
        trackQuery(tr, x, y, Q);
        const edge = Q.i >= 0 ? Q.ad - tr.w[Q.i] : Math.abs(o2) - h;
        if (edge < 4) continue;
        if (Q.i >= 0 && Math.abs(Q.fi - fi) > 30 && edge < 60) { if (rnd() < 0.5) continue; }
        if (W.rivers.length && this.riverAt(W, x, y) > -6) continue;
        const lv = this.lakeAt(W, x, y, Q.i >= 0 ? Q.ad : 1e9);
        if (lv > -0.012) {
          const e2 = Q.i >= 0 ? Q.ad - tr.w[Q.i] : 999;
          if (th.shoreBirds && lv < 0.005 && e2 > 26 && rnd() < 0.16) { const nb = 3 + ((rnd() * 6) | 0), ha = rnd() * TAU; for (let k = 0; k < nb; k++) { const bx = x + (rnd() - 0.5) * 30, by = y + (rnd() - 0.5) * 30, l2 = this.lakeAt(W, bx, by, 1e9); if (l2 > -0.02 && l2 < 0.006) this.add(th.shoreBirds, bx, by, ha + (rnd() - 0.5) * 2, { space: 3 }); } }
          if (th.frozen && lv > 0.004 && e2 > 16 && e2 < 150 && rnd() < 0.045) { const nm = this.pick([['icehut', 3], ['snowman', 1], ['parked0', 0.7], ['woodpile', 0.8]]); if (this.add(nm, x, y, rnd() * TAU, { space: 8 }) >= 0 && nm === 'icehut') for (let k = 0; k < 2; k++) this.person(x + (rnd() - 0.5) * 22, y + (rnd() - 0.5) * 22, rnd() * TAU); }
          continue;
        }
        const side = o2 > 0 ? 1 : -1;
        if (edge < 15) {
          if (vil || rnd() > SD.dens) continue;
          const name = this.pick(SD.m);
          if (ALIGNED[name]) {
            if (this.curvAt(fi) > 1 / 110 && name !== 'rail') continue;
            this.at(fi, side * (h + 4.5)); this.add(name, P.x, P.y, ta + (side > 0 ? Math.PI : 0), {});
          } else if (name === 'snowpole') { this.at(fi, side * (h + 2)); this.add(name, P.x, P.y, 0, {}); }
          else this.add(name, x, y, rnd() * TAU, { space: 3 });
          continue;
        }
        if (vil && edge < 70) continue;
        const fv = fbm(x / 260, y / 260, W.seed + 4, 2);
        const fall = 1 - 0.55 * smooth(clamp((edge - 140) / 360, 0, 1));
        if (fv > F.thr + 0.03) {
          if (rnd() < F.dens * fall) this.add(this.pick(F.m), x, y, rnd() * TAU, { space: 5 });
        } else {
          const r = rnd();
          if (r < O.dens * fall) this.add(this.pick(O.m), x, y, rnd() * TAU, { space: 4 });
          else if (th.herd && edge > 60 && r > 0.9965) {
            const name = this.pick(th.herd), n = 3 + ((rnd() * 5) | 0), ha = rnd() * TAU;
            for (let k = 0; k < n; k++) this.add(name, x + (rnd() - 0.5) * 60, y + (rnd() - 0.5) * 60, ha + (rnd() - 0.5) * 1.5, { space: 7 });
          }
        }
      }
    }
  }

  finalize() {
    const W = this.W, rnd = this.rnd;
    const n = W.ox.length;
    W.on = n;
    W.ox = Float32Array.from(W.ox); W.oy = Float32Array.from(W.oy); W.orot = Float32Array.from(W.orot); W.om = Int16Array.from(W.om);
    W.ofl = Uint8Array.from(W.ofl); W.or = Float32Array.from(W.or); W.ohx = Float32Array.from(W.ohx); W.ohy = Float32Array.from(W.ohy);
    W.oph = new Uint8Array(n); for (let i = 0; i < n; i++) W.oph[i] = (rnd() * 255) | 0;
    const GC = 96; W.GC = GC;
    let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
    for (let i = 0; i < n; i++) { x0 = Math.min(x0, W.ox[i]); x1 = Math.max(x1, W.ox[i]); y0 = Math.min(y0, W.oy[i]); y1 = Math.max(y1, W.oy[i]); }
    W.gx0 = x0 - 1; W.gy0 = y0 - 1; W.ggw = Math.ceil((x1 - x0 + 2) / GC) + 1; W.ggh = Math.ceil((y1 - y0 + 2) / GC) + 1;
    const cnt = new Int32Array(W.ggw * W.ggh + 1);
    const cell = (i) => Math.floor((W.oy[i] - W.gy0) / GC) * W.ggw + Math.floor((W.ox[i] - W.gx0) / GC);
    for (let i = 0; i < n; i++) cnt[cell(i) + 1]++;
    for (let i = 0; i < W.ggw * W.ggh; i++) cnt[i + 1] += cnt[i];
    W.gstart = cnt; W.gitems = new Int32Array(n);
    const fill = new Int32Array(W.ggw * W.ggh);
    for (let i = 0; i < n; i++) { const c = cell(i); W.gitems[cnt[c] + fill[c]++] = i; }
  }

  // Orchestrator: runs all placement strategies in order
  run() {
    this.placeStartFinish();
    this.placeSplits();
    this.placeCrowdZones();
    this.placeTrackMarks();
    this.placeCornerMarkings();
    this.placeVillages();
    this.placeTreks();
    this.placeHerds();
    this.placeCamps();
    this.placeRoadsideScatter();
    this.finalize();
  }
}
