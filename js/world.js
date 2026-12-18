
// ---------- world: ground texture, water, scenery ----------
import { clamp, hashf, hash2, shadeCol, mixCol, makeCanvas, fbm, vnoise, BAYER } from './util.js';
import { _sq } from './state.js';
import { SURFS, SURF, STEP, PolyIndex, buildTrack, trackQuery, trackQueryNear, trackQueryLocal } from './tracks.js';
import { ROADS, TOD } from './countries.js';
import { TUFT_PAINTERS, FIELD_PAINTERS, roadPainter, paintRoadEdge, paintLake, paintGorgeRiver, paintNormalRiver } from './terrain_painters.js';
import { SceneryPlacement } from './scenery_placement.js';

export const CS = 128;

export function strSeed(s) { let h = 2166136261; for (let i = 0; i < s.length; i++) h = Math.imul(h ^ s.charCodeAt(i), 16777619); return h >>> 0; }

export function buildTerrain(stage) {
  const c = stage.country, th = c.theme;
  const tr = buildTrack(stage.script, c.surf, c.width);
  const tod = TOD[stage.tod] || TOD.day;
  const W = {
    stage, country: c, theme: th, track: tr, seed: strSeed(stage.id) & 0xffff, night: !!tod.lights, tod,
    chunks: new Map(), chunkQueue: [], rivers: [], models: [], modelIdx: {},
    ox: [], oy: [], orot: [], om: [], ofl: [], or: [], ohx: [], ohy: [],
  };
  // rivers under bridges and fords
  for (const m of tr.marks) if (m.t === 'bridge' || m.t === 'ford' || m.t === 'gorge') {
    const gorge = m.t === 'gorge';
    const px = tr.x[m.i], py = tr.y[m.i], a = tr.a[m.i], nx = -Math.sin(a), ny = Math.cos(a), tx = Math.cos(a), ty = Math.sin(a);
    const ph = hashf(m.i, 3, W.seed) * 6, pts = [];
    const pt = (u) => { const wig = Math.sin(u / 95 + ph) * 34 * clamp(Math.abs(u) / 220, 0, 1); return [px + nx * u + tx * wig, py + ny * u + ty * wig]; };
    let lo = 0, hi = 0;
    for (const dir of [-1, 1]) {
      let u = 0;
      for (; Math.abs(u) < 760; u += dir * 12) {
        const p = pt(u + dir * 12), j = tr.index.nearest(p[0], p[1]);
        if (j >= 0 && Math.abs(j - m.i) > 70 && tr.index.d2 < 150 * 150) break;
      }
      if (dir < 0) lo = u; else hi = u;
    }
    const xs = [], ys = [], ws = [];
    for (let u = lo; u <= hi; u += 10) { const p = pt(u); xs.push(p[0]); ys.push(p[1]); const e = Math.min(u - lo, hi - u); ws.push(gorge ? 58 * Math.min(1, e / 150) : m.t === 'ford' ? 20 : 23 + (e < 30 ? (30 - e) * 0.9 : 0)); }
    const rv = { x: Float32Array.from(xs), y: Float32Array.from(ys), w: Float32Array.from(ws), n: xs.length, mark: m, bridge: m.t === 'bridge' || gorge, gorge, span: gorge ? 20 : 14 }; // a gorge is a dry ravine with a thin river at the bottom: off the bridge the car falls in
    rv.index = new PolyIndex(rv.x, rv.y, rv.n, 60, 64);
    m.river = rv; W.rivers.push(rv);
  }
  return W;
}

export function buildWorld(stage) {
  const W = buildTerrain(stage);
  new SceneryPlacement(W, riverAt, lakeAt).run();
  return W;
}

// ----- water -----
export function riverAt(W, x, y) { // -> depth into the river (>0 inside), sets W._rv
  let best = -1e9; W._rv = null;
  for (const rv of W.rivers) {
    const i = rv.index.nearest(x, y); if (i < 0) continue;
    const d = rv.w[i] - Math.sqrt(rv.index.d2);
    if (d > best) { best = d; W._rv = rv; }
  }
  return best;
}
export function lakeAt(W, x, y, ad) {
  const th = W.theme; if (th.lake >= 1) return -1;
  const l = fbm(x / th.lakeScale, y / th.lakeScale, W.seed + 3, 3);
  return l - (ad < 120 ? (120 - ad) / 120 * 0.5 : 0) - th.lake;
}
// surface under a point for the physics
export function surfaceAt(W, x, y, hintFi, out) {
  const tr = W.track;
  const q = hintFi != null ? trackQueryLocal(tr, x, y, hintFi, 24, _sq) : trackQuery(tr, x, y, _sq);
  out.fi = q.fi; out.d = q.d; out.ad = q.ad; out.i = q.i;
  const half = q.i >= 0 ? tr.w[q.i] : 0;
  out.half = half;
  out.on = q.i >= 0 && q.ad <= half;
  out.edge = q.i >= 0 ? q.ad - half : 1e9;
  out.water = 0;
  let surf;
  if (out.on) surf = tr.surf[q.i];
  else if (out.edge < 7) surf = (W.theme.kerbs && Math.abs(tr.k[q.i]) > 1 / 90) ? SURF.tarmac : -1; // shoulder
  else surf = SURF.rough;
  if (W.rivers.length) {
    const rd = riverAt(W, x, y);
    if (rd > 0) {
      const rv = W._rv;
      if (out.on && rv.bridge && Math.abs(q.fi - rv.mark.i) < rv.span) surf = SURF.wood;
      else if (rv.gorge) { if (rd > 4) out.water = 2; }
      else if (out.on || !rv.bridge || rd < 5) out.water = 1;
      else out.water = 2;
    }
  }
  if (!out.on && W.theme.lake < 1 && out.edge > 20) {
    const l = lakeAt(W, x, y, q.ad);
    if (l > 0) { if (W.theme.frozen) surf = SURF.ice; else out.water = l > 0.006 ? 2 : 1; }
  }
  out.shoulder = surf === -1;
  out.surf = surf === -1 ? tr.surf[q.i] : surf;
  return out;
}

// ----- ground chunks -----
export function paintChunk(W, cx, cy) {
  const S = CS + 2, x0 = cx * CS - 1, y0 = cy * CS - 1;
  const data = new Uint8ClampedArray(S*S*4);
  const th = W.theme, tr = W.track, seed = W.seed;
  // ===== SAMPLE GRID: precompute terrain samples at 8px intervals =====
  const G = 8, gn = Math.ceil(S / G) + 2;
  const hs = new Float32Array(gn * gn), pt = new Float32Array(gn * gn), lk = new Float32Array(gn * gn), fr = new Float32Array(gn * gn), ni = new Int32Array(gn * gn);
  let anyTrack = false;
  for (let gy = 0; gy < gn; gy++) for (let gx = 0; gx < gn; gx++) {
    const wx = x0 + gx * G, wy = y0 + gy * G, k = gy * gn + gx;
    hs[k] = (fbm((wx - 9) / 170, (wy - 9) / 170, seed + 1, 3) - fbm((wx + 9) / 170, (wy + 9) / 170, seed + 1, 3)) * 16;
    pt[k] = fbm(wx / 300, wy / 300, seed + 2, 3);
    lk[k] = th.lake < 1 ? fbm(wx / th.lakeScale, wy / th.lakeScale, seed + 3, 3) : 0;
    fr[k] = fbm(wx / 260, wy / 260, seed + 4, 2);
    ni[k] = tr.index.nearest(wx, wy); if (ni[k] >= 0) anyTrack = true;
  }
  let anyRiver = false;
  for (const rv of W.rivers) { if (!rv.index.cellEmpty(x0, y0) || !rv.index.cellEmpty(x0 + S, y0) || !rv.index.cellEmpty(x0, y0 + S) || !rv.index.cellEmpty(x0 + S, y0 + S) || !rv.index.cellEmpty(x0 + S / 2, y0 + S / 2)) anyRiver = true; }
  const q = { i: -1, fi: 0, d: 0, ad: 1e9 };
  const roadP = th.road, roadCol = (key) => (roadP[key] || roadP[Object.keys(roadP)[0]]).c, kerbs = !!th.kerbs, frozen = !!th.frozen;
  const forestThr = th.forest.thr, tuft = th.tuft, tc0 = th.tuftC[0], tc1 = th.tuftC[1];
  const startI = tr.startI, finishI = tr.finishI, splits = tr.splits;
  const jumps = tr.marks.filter(m => m.t === 'jump').map(m => m.i);
  const iceC = ROADS.ice.c;
  // scratch context for the painters: one object per chunk, not one per pixel.
  // all fields are declared up front so the object keeps a single hidden class
  const pc = { wx: 0, wy: 0, hp: 0, dth: 0, zone: 0, ptv: 0, l: 0, riv: 0, ad: 0, half: 0, au: 0, hv: 0, s: 0, edge: 0, sedge: 0, key: '', ti: 0, seed, th, iceC, roadCol, tc0, tc1, frozen, kerbs, q, tr };
  // ===== PER-PIXEL RENDERING LOOP =====
  for (let py = 0; py < S; py++) {
    const wy = y0 + py, gyf = py / G, gy = gyf | 0, fy = gyf - gy;
    for (let px = 0; px < S; px++) {
      const wx = x0 + px, gxf = px / G, gx = gxf | 0, fx = gxf - gx;
      const k = gy * gn + gx, k2 = k + gn;
      const w00 = (1 - fx) * (1 - fy), w10 = fx * (1 - fy), w01 = (1 - fx) * fy, w11 = fx * fy;
      const hsv = hs[k] * w00 + hs[k + 1] * w10 + hs[k2] * w01 + hs[k2 + 1] * w11;
      const ptv = pt[k] * w00 + pt[k + 1] * w10 + pt[k2] * w01 + pt[k2 + 1] * w11;
      const frv = fr[k] * w00 + fr[k + 1] * w10 + fr[k2] * w01 + fr[k2 + 1] * w11;
      const hp = hash2(wx, wy, seed);
      const dth = BAYER[(wx & 3) | ((wy & 3) << 2)] / 16 - 0.47;
      pc.wx = wx; pc.wy = wy; pc.hp = hp; pc.dth = dth;
      // --- track distance ---
      let ad = 1e9, half = 0, ti = -1;
      if (anyTrack) {
        const n0 = ni[(fy > 0.5 ? k2 : k) + (fx > 0.5 ? 1 : 0)];
        if (n0 >= 0) {
          let bi = n0, bd = 1e18;
          const a = n0 - 4 < 0 ? 0 : n0 - 4, b = n0 + 4 >= tr.n ? tr.n - 1 : n0 + 4;
          for (let i = a; i <= b; i++) { const dx = tr.x[i] - wx, dy = tr.y[i] - wy, d = dx * dx + dy * dy; if (d < bd) { bd = d; bi = i; } }
          trackQueryNear(tr, wx, wy, bi, q);
          ad = q.ad; ti = q.i; half = tr.w[ti];
        }
      }
      // --- base ground: color ramps, zones, fields, tufts ---
      let ramp = th.ground, zone = 0;
      if (frv + dth * 0.05 > forestThr + 0.03) { ramp = th.floor; zone = 1; }
      else if (ptv + dth * 0.04 > th.patch) { ramp = th.ground2; zone = 2; }
      let idx = 1.5 + hsv * th.hill + dth * 1.15 + ((hp & 255) / 255 - 0.5) * 0.7;
      let col = ramp[idx < 0 ? 0 : idx > 3 ? 3 : idx | 0];
      if (zone === 2 && th.field && ad > half + 26 && FIELD_PAINTERS[th.field]) {
        const fieldResult = FIELD_PAINTERS[th.field](pc);
        if (fieldResult !== null) col = fieldResult;
      } else if (TUFT_PAINTERS[tuft]) {
        pc.zone = zone; pc.ptv = ptv;
        const tuftResult = TUFT_PAINTERS[tuft](pc);
        if (tuftResult !== null) col = tuftResult;
      }
      // --- lakes: frozen ice or liquid water with shorelines ---
      let wet = 0;
      if (th.lake < 1) {
        const l = lk[k] * w00 + lk[k + 1] * w10 + lk[k2] * w01 + lk[k2 + 1] * w11 - (ad < 120 ? (120 - ad) / 120 * 0.5 : 0) - th.lake;
        pc.l = l;
        const lakeResult = paintLake(pc);
        if (lakeResult) {
          if (lakeResult.col !== null) col = lakeResult.col;
          if (lakeResult.wet) wet = lakeResult.wet;
        }
      }
      // --- rivers: gorge cliffs or normal water ---
      let riv = -1e9, rvo = null;
      if (anyRiver) {
        riv = riverAt(W, wx, wy); rvo = W._rv;
        if (riv > -8 && rvo.gorge) {
          pc.riv = riv;
          const gorgeResult = paintGorgeRiver(pc);
          if (gorgeResult) {
            if (gorgeResult.col !== null) col = gorgeResult.col;
            if (gorgeResult.wet) wet = gorgeResult.wet;
          }
        } else if (riv > -8) {
          pc.riv = riv;
          const riverResult = paintNormalRiver(pc);
          if (riverResult) {
            if (riverResult.col !== null) col = riverResult.col;
            if (riverResult.wet) wet = riverResult.wet;
          }
        }
      }
      // --- road surface: tarmac, cobble, ice, gravel, dirt, sand, snow, mud, wood ---
      if (ti >= 0 && ad < half + 9) {
        const sid = tr.surf[ti], key = SURFS[sid].key, u = q.d, s = q.fi * STEP;
        const loose = sid === SURF.gravel || sid === SURF.dirt || sid === SURF.sand || sid === SURF.snow || sid === SURF.mud;
        const e = loose ? (vnoise(wx / 9, wy / 9, seed + 11) - 0.5) * 6 : 0;
        const edge = ad + e - half;
        const deck = riv > -5 && rvo && rvo.bridge && Math.abs(q.fi - rvo.mark.i) < rvo.span;
        if (edge <= 0 || (deck && ad <= half)) {
          const au = Math.abs(u), hv = hp & 255;
          pc.ad = ad; pc.half = half; pc.au = au; pc.hv = hv; pc.s = s; pc.edge = edge; pc.key = key;
          col = roadPainter(key, deck)(pc);
          if (wet && !deck) { // ford
            col = mixCol(col, th.water[2], 0.62); if (((wx + wy * 2) % 9) === 0 && (hp & 1)) col = 0xeaf4f8;
          }
          // painted lines
          const dfS = q.fi - startI, dfF = q.fi - finishI;
          if ((dfS > -1.6 && dfS < 0) || (dfF > -1.6 && dfF < 0)) col = ((((u + 200) / 3) | 0) + (((s + 0.5) / 3) | 0)) & 1 ? 0x18181c : 0xf2f0ea;
          for (let j = 0; j < splits.length; j++) { const d = q.fi - splits[j]; if (d > -0.7 && d < 0) col = 0xf6c62c; }
          for (let j = 0; j < jumps.length; j++) { const d = q.fi - jumps[j]; if (d > -4 && d <= 0) col = shadeCol(col, 1.1 + (d + 4) * 0.035); else if (d > 0 && d < 3.5) col = shadeCol(col, 0.72 + d * 0.06); }
        } else if (!wet) {
          const sedge = ad - half;
          pc.sedge = sedge; pc.edge = edge; pc.key = key; pc.ti = ti;
          const edgeResult = paintRoadEdge(pc);
          if (edgeResult !== null) col = edgeResult;
        }
      }
      const p = (py * S + px) * 4;
      data[p] = col >> 16; data[p + 1] = (col >> 8) & 255; data[p + 2] = col & 255; data[p + 3] = 255;
    }
  }
  return data;
}

export function renderChunk(W, cx, cy, pixels = paintChunk(W, cx, cy)) {
  const S = CS + 2, x0 = cx * CS - 1, y0 = cy * CS - 1;
  const cv = makeCanvas(S, S), ctx = cv.getContext('2d');
  ctx.putImageData(new ImageData(pixels, S, S), 0, 0);
  return { cv, ctx, x0, y0, cx, cy, used: 0 };
}
export const chunkKey = (cx, cy) => (cx + 4096) * 8192 + (cy + 4096);
export function getChunk(W, cx, cy, make) {
  const k = chunkKey(cx, cy);
  let ch = W.chunks.get(k);
  if (!ch && make) { ch = renderChunk(W, cx, cy); W.chunks.set(k, ch); }
  return ch;
}
// paint a mark on the ground (skid marks, ruts)
export function stampGround(W, x, y, size, css) {
  const cx = Math.floor(x / CS), cy = Math.floor(y / CS);
  const ch = W.chunks.get(chunkKey(cx, cy)); if (!ch) return;
  ch.ctx.fillStyle = css;
  ch.ctx.fillRect(Math.round(x - ch.x0 - size / 2), Math.round(y - ch.y0 - size / 2), size, size);
}
export function trimChunks(W, max) {
  if (W.chunks.size <= max) return;
  const arr = [...W.chunks.entries()].sort((a, b) => a[1].used - b[1].used);
  for (let i = 0; i < arr.length - max; i++) { arr[i][1].cv.width = 0; W.chunks.delete(arr[i][0]); }
}

// Build terrain just beyond the visible rectangle. The synchronous path
// remains available on teleports, a stalled worker, or a restrictive CSP.
export function startTerrainWorker(W) {
  if (typeof Worker === 'undefined') return;
  try {
    const worker = new Worker(new URL('./terrain_worker.js', import.meta.url), { type: 'module' });
    const pending = new Set();
    W.stopTerrain = () => { worker.terminate(); W.prefetch = null; };
    worker.onerror = W.stopTerrain;
    worker.onmessage = ({data: {cx, cy, pixels}}) => {
      const key = chunkKey(cx, cy);
      pending.delete(key);
      // Never overwrite a chunk carrying tyre marks.
      if (!W.chunks.has(key)) {
        const chunk = renderChunk(W, cx, cy, pixels);
        chunk.used = W.lastFrame;
        W.chunks.set(key, chunk);
      }
    };
    worker.postMessage({ stage: W.stage.id });
    W.prefetch = (cx, cy) => {
      const key = chunkKey(cx, cy);
      if (pending.size >= 64 || pending.has(key) || W.chunks.has(key)) return;
      pending.add(key);
      worker.postMessage({cx, cy});
    };
  } catch { W.stopTerrain?.(); }
}
