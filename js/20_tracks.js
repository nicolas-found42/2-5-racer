'use strict';

// ---------- surfaces ----------
// lat: sideways grip, trac: traction under power, drag: rolling resistance, bump: shake
const SURFS = [
  { id: 0, key: 'tarmac', name: 'Tarmac', lat: 1.0, trac: 1.0, drag: 0.02, bump: 0, dust: 0 },
  { id: 1, key: 'gravel', name: 'Gravel', lat: 0.55, trac: 0.86, drag: 0.07, bump: 0.25, dust: 1 },
  { id: 2, key: 'dirt', name: 'Red dirt', lat: 0.53, trac: 0.84, drag: 0.08, bump: 0.3, dust: 1 },
  { id: 3, key: 'sand', name: 'Sand', lat: 0.5, trac: 0.74, drag: 0.16, bump: 0.2, dust: 1 },
  { id: 4, key: 'snow', name: 'Snow', lat: 0.4, trac: 0.66, drag: 0.1, bump: 0.1, dust: 1 },
  { id: 5, key: 'ice', name: 'Ice', lat: 0.21, trac: 0.42, drag: 0.02, bump: 0, dust: 0 },
  { id: 6, key: 'mud', name: 'Mud', lat: 0.47, trac: 0.68, drag: 0.2, bump: 0.3, dust: 1 },
  { id: 7, key: 'cobble', name: 'Cobbles', lat: 0.84, trac: 0.92, drag: 0.05, bump: 0.5, dust: 0 },
  { id: 8, key: 'wood', name: 'Bridge', lat: 0.86, trac: 0.95, drag: 0.04, bump: 0.4, dust: 0 },
  { id: 9, key: 'rough', name: 'Off road', lat: 0.5, trac: 0.6, drag: 0.75, bump: 1, dust: 1 },
  { id: 10, key: 'water', name: 'Water', lat: 0.5, trac: 0.6, drag: 1.4, bump: 0.3, dust: 0 },
];
const SURF = {}; SURFS.forEach(s => SURF[s.key] = s.id);
const STEP = 4;

// nearest-sample lookup over a polyline
class PolyIndex {
  constructor(px, py, n, radius, cell) {
    this.px = px; this.py = py; this.n = n; this.r = radius; this.cell = cell || 64;
    let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
    for (let i = 0; i < n; i++) { if (px[i] < x0) x0 = px[i]; if (px[i] > x1) x1 = px[i]; if (py[i] < y0) y0 = py[i]; if (py[i] > y1) y1 = py[i]; }
    this.x0 = x0 - radius - 1; this.y0 = y0 - radius - 1;
    const c = this.cell;
    this.gw = Math.ceil((x1 + radius + 1 - this.x0) / c) + 1; this.gh = Math.ceil((y1 + radius + 1 - this.y0) / c) + 1;
    const cnt = new Int32Array(this.gw * this.gh + 1);
    const each = (fn) => {
      for (let i = 0; i < n; i++) {
        const ax = Math.floor((px[i] - radius - this.x0) / c), bx = Math.floor((px[i] + radius - this.x0) / c);
        const ay = Math.floor((py[i] - radius - this.y0) / c), by = Math.floor((py[i] + radius - this.y0) / c);
        for (let gy = ay; gy <= by; gy++) for (let gx = ax; gx <= bx; gx++) fn(gy * this.gw + gx, i);
      }
    };
    each((k) => { cnt[k + 1]++; });
    for (let i = 0; i < this.gw * this.gh; i++) cnt[i + 1] += cnt[i];
    this.start = cnt; this.items = new Int32Array(cnt[this.gw * this.gh]);
    const fill = new Int32Array(this.gw * this.gh);
    each((k, i) => { this.items[cnt[k] + fill[k]++] = i; });
    this.d2 = 0;
  }
  nearest(x, y) {
    const gx = Math.floor((x - this.x0) / this.cell), gy = Math.floor((y - this.y0) / this.cell);
    if (gx < 0 || gy < 0 || gx >= this.gw || gy >= this.gh) return -1;
    const k = gy * this.gw + gx, a = this.start[k], b = this.start[k + 1];
    if (a === b) return -1;
    let best = -1, bd = 1e18;
    const px = this.px, py = this.py, it = this.items;
    for (let j = a; j < b; j++) { const i = it[j], dx = px[i] - x, dy = py[i] - y, d = dx * dx + dy * dy; if (d < bd) { bd = d; best = i; } }
    this.d2 = bd;
    return best;
  }
  cellEmpty(x, y) {
    const gx = Math.floor((x - this.x0) / this.cell), gy = Math.floor((y - this.y0) / this.cell);
    if (gx < 0 || gy < 0 || gx >= this.gw || gy >= this.gh) return true;
    const k = gy * this.gw + gx; return this.start[k] === this.start[k + 1];
  }
}

// ---------- stage script -> centre line ----------
// s<len> straight · l<deg>,<radius> / r<deg>,<radius> bends · w<width> · t<surface>
// j jump · c split · b bridge · g bridge over a ravine · f ford · v<len> village · x<len> crowd · m<model>,<side>,<offset> landmark
function buildTrack(script, baseSurf, baseW) {
  const X = [], Y = [], A = [], K = [], W = [], S = [];
  let x = 0, y = 0, a = -Math.PI / 2, wT = baseW || 50, w = wT, surf = SURF[baseSurf || 'gravel'];
  const marks = [], zones = [], arcs = [];
  const push = (k) => { w += clamp(wT - w, -0.5, 0.5); X.push(x); Y.push(y); A.push(a); K.push(k); W.push(w / 2); S.push(surf); };
  const straight = (len) => { const n = Math.max(1, Math.round(len / STEP)); for (let i = 0; i < n; i++) { x += Math.cos(a) * STEP; y += Math.sin(a) * STEP; push(0); } };
  const arc = (dir, deg, r) => {
    const tot = deg * Math.PI / 180, n = Math.max(1, Math.round(tot * r / STEP)), da = dir * tot / n, ch = 2 * r * Math.sin(Math.abs(da) / 2);
    const i0 = X.length;
    for (let i = 0; i < n; i++) { a += da / 2; x += Math.cos(a) * ch; y += Math.sin(a) * ch; a += da / 2; push(dir / r); }
    arcs.push({ i0, i1: X.length - 1, dir, deg, r });
  };
  push(0);
  straight(200);
  const startI = X.length - 1;
  for (const tok of script.trim().split(/\s+/)) {
    const c = tok[0], arg = tok.slice(1), p = arg.split(',');
    const i = X.length - 1;
    if (c === 's') straight(+arg);
    else if (c === 'l') arc(-1, +p[0], +p[1]);
    else if (c === 'r') arc(1, +p[0], +p[1]);
    else if (c === 'w') wT = +arg;
    else if (c === 't') surf = SURF[arg];
    else if (c === 'j') marks.push({ t: 'jump', i });
    else if (c === 'c') marks.push({ t: 'split', i });
    else if (c === 'b') marks.push({ t: 'bridge', i });
    else if (c === 'f') marks.push({ t: 'ford', i });
    else if (c === 'g') marks.push({ t: 'gorge', i });
    else if (c === 'v') zones.push({ t: 'village', i0: i, i1: i + Math.round(+arg / STEP) });
    else if (c === 'x') zones.push({ t: 'crowd', i0: i, i1: i + Math.round(+arg / STEP) });
    else if (c === 'm') marks.push({ t: 'land', i, model: p[0], side: p[1] === 'l' ? -1 : 1, off: +(p[2] || 60) });
  }
  const finishI = X.length - 1;
  straight(420);
  const n = X.length;
  const tr = {
    n, x: Float32Array.from(X), y: Float32Array.from(Y), a: Float32Array.from(A), k: Float32Array.from(K), w: Float32Array.from(W), surf: Uint8Array.from(S),
    marks, zones, arcs, startI, finishI, length: (finishI - startI) * STEP,
  };
  let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
  for (let i = 0; i < n; i++) { x0 = Math.min(x0, X[i]); x1 = Math.max(x1, X[i]); y0 = Math.min(y0, Y[i]); y1 = Math.max(y1, Y[i]); }
  tr.bbox = [x0, y0, x1, y1];
  tr.index = new PolyIndex(tr.x, tr.y, n, 130, 64);
  tr.splits = marks.filter(m => m.t === 'split').map(m => m.i);
  tr.notes = buildNotes(tr);
  return tr;
}

const _tq = { i: -1, fi: 0, d: 0, ad: 1e9 };
// nearest point on the centre line. out.d is signed: positive to the right of travel.
function trackQuery(tr, x, y, o) {
  o = o || _tq;
  const i = tr.index.nearest(x, y);
  if (i < 0) { o.i = -1; o.ad = 1e9; o.d = 1e9; return o; }
  return trackQueryNear(tr, x, y, i, o);
}
function trackQueryNear(tr, x, y, i, o) {
  const px = tr.x, py = tr.y;
  let best = 1e18, bi = i, bt = 0, bs = 1;
  for (let s = i - 1; s <= i; s++) {
    if (s < 0 || s + 1 >= tr.n) continue;
    const ax = px[s], ay = py[s], bx = px[s + 1] - ax, by = py[s + 1] - ay;
    const l2 = bx * bx + by * by;
    let t = ((x - ax) * bx + (y - ay) * by) / l2; t = t < 0 ? 0 : t > 1 ? 1 : t;
    const dx = x - ax - bx * t, dy = y - ay - by * t, d = dx * dx + dy * dy;
    if (d < best) { best = d; bi = s; bt = t; bs = (bx * dy - by * dx) >= 0 ? 1 : -1; }
  }
  o.i = bi; o.fi = bi + bt; o.ad = Math.sqrt(best); o.d = o.ad * bs;
  return o;
}
// search only near a known index: keeps progress from jumping across to a neighbouring bit of road
function trackQueryLocal(tr, x, y, around, span, o) {
  const a = Math.max(0, Math.floor(around) - span), b = Math.min(tr.n - 1, Math.floor(around) + span);
  let best = 1e18, bi = a;
  for (let i = a; i <= b; i++) { const dx = tr.x[i] - x, dy = tr.y[i] - y, d = dx * dx + dy * dy; if (d < best) { best = d; bi = i; } }
  return trackQueryNear(tr, x, y, bi, o);
}
function trackPoint(tr, fi, off, out) {
  fi = clamp(fi, 0, tr.n - 1.001);
  const i = Math.floor(fi), t = fi - i;
  const a = tr.a[i] + angDiff(tr.a[i + 1], tr.a[i]) * t;
  out.x = lerp(tr.x[i], tr.x[i + 1], t) - Math.sin(a) * off;
  out.y = lerp(tr.y[i], tr.y[i + 1], t) + Math.cos(a) * off;
  out.a = a;
  return out;
}

// ---------- pace notes ----------
function buildNotes(tr) {
  const notes = [];
  for (const a of tr.arcs) {
    if (a.deg < 16) continue;
    let sev = a.r < 44 ? 1 : a.r < 66 ? 2 : a.r < 100 ? 3 : a.r < 150 ? 4 : a.r < 230 ? 5 : 6;
    if (a.deg < 35 && sev < 6) sev = Math.min(6, sev + 1);
    const hp = a.deg >= 140 && a.r < 56, sq = !hp && a.deg >= 75 && a.deg <= 110 && a.r < 50;
    notes.push({ i: a.i0, i1: a.i1, kind: 'turn', dir: a.dir, sev, long: a.deg > 95 && !hp && sev > 1, hp, sq });
  }
  for (const m of tr.marks) {
    if (m.t === 'jump') notes.push({ i: m.i, kind: 'jump' });
    if (m.t === 'bridge' || m.t === 'gorge') notes.push({ i: m.i - 14, kind: 'bridge' });
    if (m.t === 'ford') notes.push({ i: m.i - 12, kind: 'water' });
  }
  notes.push({ i: tr.finishI, kind: 'finish' });
  notes.sort((a, b) => a.i - b.i);
  // "into": a turn right after another
  for (let k = 1; k < notes.length; k++) if (notes[k].kind === 'turn' && notes[k - 1].kind === 'turn' && notes[k].i - notes[k - 1].i1 < 14) notes[k].into = true;
  return notes;
}
// what the co-driver says
const NUM_WORD = ['', 'one', 'two', 'three', 'four', 'five', 'six'];
function noteText(n) {
  if (n.kind === 'jump') return 'over crest';
  if (n.kind === 'bridge') return 'bridge';
  if (n.kind === 'water') return 'caution, water';
  if (n.kind === 'finish') return 'flat out to the finish';
  const d = n.dir < 0 ? 'left' : 'right';
  if (n.hp) return 'hairpin ' + d;
  if (n.sq) return 'square ' + d;
  return d + ' ' + NUM_WORD[n.sev] + (n.long ? ', long' : '');
}
