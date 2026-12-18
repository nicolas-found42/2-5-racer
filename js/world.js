
// ---------- world: ground texture, water, scenery ----------
import { TAU, clamp, lerp, sign, angDiff, smooth, hashf, hash2, mulberry32, shadeCol, mixCol, cssCol, makeCanvas, fbm, vnoise } from './util.js';
import { G, V, _tq, _sq } from './state.js';
import { Vox } from './vox.js';
import { SURFS, SURF, STEP, PolyIndex, buildTrack, trackQuery, trackQueryNear, trackQueryLocal, trackPoint, buildNotes } from './tracks.js';
import { ROADS, COUNTRIES, TOD } from './countries.js';
import { getModel, MODEL_DEFS } from './models.js';
import { CAR_BY_ID, buildImportedCarVox } from './cars.js';
import { IMPORTED_CARS } from './cars_data.js';
import { bakeModel, drawBaked, drawBakedShadow, drawStackLive, drawStackShadowLive, SQ, SH_DX, SH_DY } from './stack.js';


export const CS = 128;
export const BAYER = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
export const ALIGNED = { rail: 1, wall: 1, hedge: 1, fence: 1, fence_white: 1, wall_sand: 1, vine: 1, thorn: 1, rail_wood: 1, rail_stone: 1, gate: 1 };
export const OB_CIRCLE = 1, OB_BOX = 2, OB_KNOCK = 4, OB_ANIM = 8, OB_GONE = 16;

export function strSeed(s) { let h = 2166136261; for (let i = 0; i < s.length; i++) h = Math.imul(h ^ s.charCodeAt(i), 16777619); return h >>> 0; }

export function buildWorld(stage) {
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
  placeScenery(W);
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
export function renderChunk(W, cx, cy) {
  const S = CS + 2, x0 = cx * CS - 1, y0 = cy * CS - 1;
  const cv = makeCanvas(S, S), ctx = cv.getContext('2d');
  const img = ctx.createImageData(S, S), data = img.data;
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
      if (zone === 2 && th.field && ad > half + 26) {
        if (th.field === 'vine') {
          const hc = hash2(wx >> 8, wy >> 8, seed + 5), an = (hc & 3) * 0.6 + 0.2;
          const v = ((wx * Math.cos(an) + wy * Math.sin(an)) % 9 + 9) % 9;
          if (v < 3.2) col = (hp & 3) === 0 ? 0x86a842 : (hp & 12) === 0 ? 0x4c7230 : 0x5f8a38;
        } else if (th.field === 'rice') {
          const ux = ((wx % 46) + 46) % 46, uy = ((wy % 34) + 34) % 34;
          if (ux > 2 && uy > 2) col = (hp & 15) < 3 ? 0x7fba58 : ((hp >> 4) & 31) === 0 ? 0xcfe6ee : 0x6fa0a8;
          else col = 0x6a7a3a;
        }
      } else if (tuft === 'grass' || tuft === 'petal') {
        const hc = hash2(wx >> 3, wy >> 3, seed + 9);
        if ((hc & 7) < 5) {
          const dx = (wx & 7) - (((hc >> 3) & 3) + 1), dy = (wy & 7) - (((hc >> 5) & 3) + 2);
          if ((dy === 0 && (dx === 0 || dx === 2)) || (dy === -1 && dx === 1)) col = zone === 1 ? th.floor[3] : tc0;
          else if (dy === 1 && dx === 1) col = tc1;
        }
        if (tuft === 'petal' && (hp & 255) < 4) col = tc0;
        else if (zone === 2 && (hp & 1023) < 5) col = [0xf2e24a, 0xf4f4f4, 0xe86a6a][hp >> 12 & 1 ? 0 : (hp >> 13 & 1) + 1];
      } else if (tuft === 'snow') {
        if ((hp & 255) < 3) col = 0xffffff; else if (((hp >> 8) & 255) < 3) col = tc1;
      } else if (tuft === 'ripple') {
        if (zone === 0) { const v = ((wy + Math.sin(wx * 0.06 + ptv * 24) * 3.5 + ptv * 90) % 8 + 8) % 8; if (v < 1) col = tc1; else if (v < 2 && (hp & 1)) col = tc0; }
        else if ((hp & 255) < 10) col = 0x8a6444; else if (((hp >> 8) & 255) < 8) col = 0xe4c090;
      }
      // --- lakes: frozen ice or liquid water with shorelines ---
      let wet = 0;
      if (th.lake < 1) {
        const l = lk[k] * w00 + lk[k + 1] * w10 + lk[k2] * w01 + lk[k2 + 1] * w11 - (ad < 120 ? (120 - ad) / 120 * 0.5 : 0) - th.lake;
        if (l > -0.014) {
          if (l > 0) {
            wet = 2;
            if (frozen) {
              const iv = vnoise(wx / 34, wy / 34, seed + 6);
              col = iceC[(1 + iv * 2.4 + dth) | 0];
              if (vnoise(wx / 20, wy / 20, seed + 8) > 0.7 - dth * 0.1) col = 0xf0f6fc;
              else if (((wx * 3 + wy * 7 + (hash2(wx >> 5, wy >> 5, seed) & 31)) % 41) === 0) col = 0xe8f4fb;
            } else {
              col = l < 0.0016 ? 0xeaf4f8 : l < 0.010 + dth * 0.004 ? th.water[2] : l < 0.026 + dth * 0.008 ? th.water[1] : th.water[0];
              if (l > 0.004 && ((wx + wy * 3 + ((hash2(wx >> 4, wy >> 4, seed + 2) & 7))) % 19) === 0 && (hp & 3) === 0) col = shadeCol(col, 1.25);
            }
          } else col = l > -0.006 + dth * 0.004 ? th.shore[1] : (((hp & 7) < 4) ? th.shore[0] : col);
        }
      }
      // --- rivers: gorge cliffs or normal water ---
      let riv = -1e9, rvo = null;
      if (anyRiver) {
        riv = riverAt(W, wx, wy); rvo = W._rv;
        if (riv > -8 && rvo.gorge) {
          const cl = th.cliff || th.ground2, jag = riv + (vnoise(wx / 7, wy / 7, seed + 21) - 0.5) * 6;
          if (riv > 0) {
            wet = 2;
            if (jag < 3) col = cl[3];
            else if (jag < 47) { const band = (jag / 4.7) | 0; col = shadeCol(cl[band & 1], 1 - band * 0.058); if ((hp & 7) === 0) col = shadeCol(col, 0.84); }
            else if (jag < 49.5) col = shadeCol(cl[0], 0.38);
            else { col = jag < 52 ? th.water[2] : th.water[1]; if (((wx * 2 + wy + (hash2(wx >> 4, wy >> 4, seed + 2) & 7)) % 13) === 0) col = 0xe4f0f4; }
          } else if (riv > -4 + dth * 2) col = (hp & 3) ? cl[2] : cl[3];
        } else if (riv > -8) {
          if (riv > 0) { wet = 2; col = riv < 2.5 ? 0xe4f0f4 : riv < 8 + dth * 3 ? th.water[2] : riv < 15 + dth * 4 ? th.water[1] : th.water[0]; if (riv > 3 && ((wx * 2 + wy + (hash2(wx >> 4, wy >> 4, seed + 2) & 7)) % 17) === 0 && (hp & 3) === 0) col = shadeCol(col, 1.25); }
          else col = riv > -3.5 + dth * 2 ? th.shore[1] : ((hp & 3) < 2 ? th.shore[0] : col);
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
          if (deck) {
            const wc = ROADS.wood.c, pl = Math.floor(s);
            col = (pl % 5 === 0) ? wc[0] : wc[1 + (hash2(Math.floor(pl / 5), 0, seed) % 3)];
            if (ad > half - 3) col = wc[0]; else if (hv < 14) col = shadeCol(col, 0.88);
          } else if (key === 'tarmac') {
            const c = ROADS.tarmac.c;
            col = hv < 22 ? c[0] : hv < 44 ? c[2] : hv < 49 ? c[3] : c[1];
            if (vnoise(wx / 40, wy / 40, seed + 12) > 0.66) col = shadeCol(col, 0.9);
            if (Math.abs(au - half * 0.45) < 3.2 && ((hp >> 8) & 3) === 0) col = c[0];
            if (ad > half - 3.4 && ad < half - 1.4 && ((hp >> 10) & 15) > 0) col = ROADS.tarmac.line;
            if (au < 0.95 && (s % 26) < 13 && ((hp >> 10) & 15) > 1) col = th.field === 'rice' ? 0xe0b040 : ROADS.tarmac.line;
          } else if (key === 'cobble') {
            const c = ROADS.cobble.c, ox = (wy >> 2) & 1 ? 2 : 0;
            col = (((wx + ox) & 3) === 0 || (wy & 3) === 0) ? c[0] : c[1 + hash2((wx + ox) >> 2, wy >> 2, seed) % 3];
          } else if (key === 'ice') {
            const iv = vnoise(wx / 30, wy / 30, seed + 6);
            col = iceC[(0.6 + iv * 3 + dth) | 0];
            if (((wx * 3 + wy * 5 + (hash2(wx >> 5, wy >> 5, seed) & 31)) % 37) === 0) col = 0xeef7fc;
            if (ad > half - 3) col = 0xf4f8fc;
          } else {
            const c = roadCol(key);
            let ri = 2 + dth * 0.9;
            const rut = Math.abs(au - half * 0.42);
            if (rut < half * 0.13) ri -= 1.0; else if (au < half * 0.15) ri += 0.8;
            if (edge > -4.5) ri -= 0.9;
            if (hv < 16) ri -= 1; else if (hv < 30) ri += 1;
            col = c[ri < 0 ? 0 : ri > 3 ? 3 : ri | 0];
            if (key === 'mud') {
              const pv = vnoise(wx / 13, wy / 13, seed + 7);
              if (pv > 0.7 + dth * 0.04) col = ((hp >> 9) & 31) === 0 ? 0x9aa6ae : pv > 0.76 ? 0x2c2620 : 0x3a3026;
            } else if (key === 'snow') {
              if (rut < half * 0.1 && (hv & 3) === 0) col = 0x9fb4cc;
              if (hv > 250) col = 0xffffff;
            } else if (key === 'gravel' || key === 'dirt') {
              if (((hp >> 8) & 255) < 5) col = 0x5a544c;
            }
          }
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
          if (key === 'tarmac' || key === 'cobble') {
            if (kerbs && key === 'tarmac' && Math.abs(tr.k[ti]) > 1 / 90 && sedge < 5.5) col = ((q.fi * STEP / 7) | 0) & 1 ? 0xd9372e : 0xf0ede4;
            else if (sedge < 3 + dth * 3) col = (hp & 3) ? 0x8f8a72 : 0xa39d84;
          } else if (key === 'snow') {
            col = edge < 5 ? (edge > 3.2 ? 0xb9cbe0 : 0xffffff) : col;
          } else if (key !== 'ice') {
            const c = roadCol(key);
            if (edge / 7 < 0.5 + dth * 1.3) col = c[(hp & 3) === 0 ? 1 : 0];
          }
        }
      }
      const p = (py * S + px) * 4;
      data[p] = col >> 16; data[p + 1] = (col >> 8) & 255; data[p + 2] = col & 255; data[p + 3] = 255;
    }
  }
  ctx.putImageData(img, 0, 0);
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

// ----- scenery placement -----
export function placeScenery(W) {
  const tr = W.track, th = W.theme, rnd = mulberry32(W.seed * 7 + 13), P = { x: 0, y: 0, a: 0 }, Q = { i: -1, fi: 0, d: 0, ad: 1e9 };
  const occ = new Map();
  const occKey = (cx, cy) => cx * 100003 + cy;
  const mIdx = (name) => {
    let i = W.modelIdx[name];
    if (i === undefined) { i = W.models.length; W.models.push(getModel(name, W.night)); W.modelIdx[name] = i; }
    return i;
  };
  const free = (x, y, r) => {
    const gx = Math.floor(x / 32), gy = Math.floor(y / 32);
    for (let yy = gy - 1; yy <= gy + 1; yy++) for (let xx = gx - 1; xx <= gx + 1; xx++) {
      const l = occ.get(occKey(xx, yy)); if (!l) continue;
      for (let j = 0; j < l.length; j += 3) { const dx = l[j] - x, dy = l[j + 1] - y, rr = l[j + 2] + r; if (dx * dx + dy * dy < rr * rr) return false; }
    }
    return true;
  };
  const hasGorge = W.rivers.some(r => r.gorge);
  const add = (name, x, y, rot, o) => {
    const m = name ? getModel(name, W.night) : null;
    let fl = 0, r = 0, hx = 0, hy = 0;
    const col = o && o.col !== undefined ? o.col : (m ? m.col : 0);
    if (Array.isArray(col)) { fl |= OB_BOX; hx = col[0]; hy = col[1]; r = Math.hypot(hx, hy); }
    else if (col > 0) { fl |= OB_CIRCLE; r = col; }
    const fr = Math.max(r * 0.9, o && o.space || 2.5);
    if (Number.isNaN(x) || Number.isNaN(y)) return -1;
    if (hasGorge && !(o && o.force) && riverAt(W, x, y) > -5 && W._rv.gorge) return -1;
    if (!(o && o.force) && !free(x, y, fr)) return -1;
    if (m && m.knock) fl |= OB_KNOCK;
    if (o && o.anim) fl |= OB_ANIM;
    const k = occKey(Math.floor(x / 32), Math.floor(y / 32));
    let l = occ.get(k); if (!l) { l = []; occ.set(k, l); }
    l.push(x, y, Array.isArray(col) ? Math.min(hx, hy) + 2 : fr);
    if (Array.isArray(col) && Math.max(hx, hy) > 8) { // long boxes reserve their ends too
      const c = Math.cos(rot), s = Math.sin(rot), ex = hx > hy ? hx * 0.6 : 0, ey = hx > hy ? 0 : hy * 0.6;
      for (const sg of [-1, 1]) { const qx = x + (ex * c - ey * s) * sg, qy = y + (ex * s + ey * c) * sg, kk = occKey(Math.floor(qx / 32), Math.floor(qy / 32)); let ll = occ.get(kk); if (!ll) { ll = []; occ.set(kk, ll); } ll.push(qx, qy, Math.min(hx, hy) + 2); }
    }
    W.ox.push(x); W.oy.push(y); W.orot.push(rot); W.om.push(m ? mIdx(name) : -1); W.ofl.push(fl); W.or.push(r); W.ohx.push(hx); W.ohy.push(hy);
    return W.ox.length - 1;
  };
  const pick = (list) => { let t = 0; for (const e of list) t += e[1]; let r = rnd() * t; for (const e of list) { r -= e[1]; if (r <= 0) return e[0]; } return list[0][0]; };
  const hw = (i) => tr.w[clamp(Math.round(i), 0, tr.n - 1)];
  const at = (fi, off) => trackPoint(tr, clamp(fi, 0, tr.n - 1.001), off, P);
  const curvAt = (i) => Math.abs(tr.k[clamp(Math.round(i), 0, tr.n - 1)]);
  const person = (x, y, rot) => { const k = (rnd() * 8) | 0; mIdx('p' + k + 'a'); mIdx('p' + k + 'b'); return add('p' + k + 'a', x, y, rot, { anim: 1, space: 2.2 }); };
  const faceRoad = (side, a) => side > 0 ? a - Math.PI : a;
  const arch = (name, i) => {
    at(i, 0); add(name, P.x, P.y, P.a, { force: 1, col: 0 });
    for (const sd of [-1, 1]) { at(i, sd * 34.5); add(null, P.x, P.y, 0, { force: 1, col: 3.2 }); }
  };
  const crowd = (i0, i1, side, deep) => {
    for (let i = i0; i < i1; i += 4) {
      const h = hw(i);
      if (curvAt(i) > 1 / 60) continue;
      at(i + 2, side * (h + 7));
      add(rnd() < 0.55 ? 'hoard' + ((rnd() * 6) | 0) : 'tape', P.x, P.y, P.a + (side > 0 ? Math.PI : 0), {});
      for (let r = 0; r < (deep || 2); r++) for (let k = 0; k < 4; k++) if (rnd() < 0.72) { at(i + k + rnd(), side * (h + 12 + r * 5 + rnd() * 2)); person(P.x, P.y, faceRoad(side, P.a) + (rnd() - 0.5) * 0.5); }
      if (rnd() < 0.16) { at(i + 2, side * (h + 26 + rnd() * 5)); add('flag_' + W.country.id, P.x, P.y, P.a + Math.PI / 2, {}); }
      if (rnd() < 0.1) { at(i + 2, side * (h + 40 + rnd() * 10)); add('parked' + ((rnd() * 5) | 0), P.x, P.y, P.a + (rnd() - 0.5) * 0.6, {}); }
      if (rnd() < 0.05) { at(i + 2, side * (h + 36 + rnd() * 6)); add('gazebo' + ((rnd() * 3) | 0), P.x, P.y, P.a, {}); }
    }
  };
  // ===== START/FINISH: arches, crowds, service park =====
  arch('arch_start', tr.startI); arch('arch_finish', tr.finishI);
  crowd(tr.startI - 34, tr.startI + 22, -1, 3); crowd(tr.startI - 34, tr.startI + 22, 1, 3);
  crowd(tr.finishI - 30, tr.finishI + 50, -1, 3); crowd(tr.finishI - 30, tr.finishI + 50, 1, 3);
  { // service park behind the start, time control after the finish
    const i = tr.startI - 30, h = hw(i);
    at(i, -(h + 52)); add('service', P.x, P.y, P.a, {}); at(i + 9, -(h + 50)); add('van', P.x, P.y, P.a + 0.2, {});
    at(i, h + 50); add('gazebo0', P.x, P.y, P.a, {}); at(i + 8, h + 54); add('van', P.x, P.y, P.a + Math.PI - 0.15, {});
    at(tr.finishI + 62, -(hw(tr.finishI) + 14)); add('gazebo2', P.x, P.y, P.a, {});
    at(tr.finishI + 62, hw(tr.finishI) + 12); add('marshal_a', P.x, P.y, P.a, { anim: 1 }); mIdx('marshal_b');
    for (const sd of [-1, 1]) for (let k = 0; k < 3; k++) { at(tr.startI - 4 - k * 9, sd * (hw(tr.startI) + 3)); add('cone', P.x, P.y, 0, {}); }
  }
  // ===== SPLIT POINTS: flags and marshals =====
  for (const si of tr.splits) {
    for (const sd of [-1, 1]) { at(si, sd * (hw(si) + 5)); add('cp_flag', P.x, P.y, P.a + (sd > 0 ? Math.PI / 2 : -Math.PI / 2), { force: 1 }); }
    at(si - 3, hw(si) + 11); add('marshal_a', P.x, P.y, faceRoad(1, P.a), { anim: 1 }); mIdx('marshal_b');
  }
  // ===== CROWD ZONES =====
  for (const z of tr.zones) if (z.t === 'crowd') { crowd(z.i0, z.i1, -1, 2); crowd(z.i0, z.i1, 1, 2); }
  // ===== TRACK MARKS: jumps, bridges, fords, landmarks =====
  for (const m of tr.marks) {
    if (m.t === 'jump') for (const sd of [-1, 1]) { at(m.i - 16, sd * (hw(m.i) + 6)); add('caution', P.x, P.y, P.a + Math.PI / 2, {}); }
    if (m.t === 'bridge' || m.t === 'gorge') {
      const ex = m.t === 'gorge' ? 8 : 0;
      for (let i = m.i - 12 - ex; i <= m.i + 8 + ex; i += 4) for (const sd of [-1, 1]) { at(i + 2, sd * (hw(i) + 1.5)); add(th.rail, P.x, P.y, P.a + (sd > 0 ? Math.PI : 0), { force: 1 }); }
    }
    if (m.t === 'ford') for (const sd of [-1, 1]) { at(m.i - 18, sd * (hw(m.i) + 6)); add('board', P.x, P.y, P.a + Math.PI / 2, {}); }
    if (m.t === 'land') { at(m.i, m.side * (hw(m.i) + m.off)); add(m.model, P.x, P.y, faceRoad(m.side, P.a), { force: 1 }); }
  }
  // ===== CORNER MARKINGS: chevrons, tyres, tape, spectators =====
  const tarmac = W.country.surf === 'tarmac';
  for (const n of tr.notes) if (n.kind === 'turn') {
    const mid = (n.i + n.i1) / 2, out = -n.dir;
    if (n.sev <= 3) {
      const cnt = n.hp ? 4 : 3;
      for (let k = 0; k < cnt; k++) { const fi = mid + (k - (cnt - 1) / 2) * 4.2; at(fi, out * (hw(fi) + 9)); add(n.sev === 1 ? 'chev_red' : 'chev', P.x, P.y, P.a + (n.dir > 0 ? 0 : Math.PI), {}); }
    }
    if (n.sev <= 2) {
      for (let k = -1; k <= 1; k++) { at(mid + k * 2.4, n.dir * (hw(mid) + 3.5)); add(tarmac ? 'tyres_red' : (k ? 'tyres' : 'bale'), P.x, P.y, P.a, {}); }
      if (rnd() < 0.6) { // fans love a hairpin
        const i0 = Math.round(mid - 5);
        for (let i = i0; i < i0 + 10; i += 3) { at(i, out * (hw(i) + 22)); add('tape', P.x, P.y, P.a, {}); for (let k = 0; k < 4; k++) if (rnd() < 0.7) { at(i + rnd() * 3, out * (hw(i) + 27 + rnd() * 7)); person(P.x, P.y, faceRoad(out, P.a)); } }
      }
    }
    if (n.sev <= 4 && tarmac && rnd() < 0.5) { at(n.i - 6, out * (hw(n.i) + 3)); add('cone', P.x, P.y, 0, {}); at(n.i - 3, out * (hw(n.i) + 3)); add('cone', P.x, P.y, 0, {}); }
  }
  // ===== VILLAGES: houses, fences, props, people =====
  for (const z of tr.zones) if (z.t === 'village') {
    for (const side of [-1, 1]) {
      let s = z.i0 * STEP + rnd() * 20;
      while (s < z.i1 * STEP) {
        const name = pick(th.village.houses), m = getModel(name, W.night);
        const len = m.def.col ? m.def.col[0] * 2 : m.sw, dep = m.def.col ? m.def.col[1] * 2 : m.sh;
        const fi = (s + len / 2) / STEP, h = hw(fi);
        if (curvAt(fi) < 1 / 90 && curvAt(fi - 4) < 1 / 90 && curvAt(fi + 4) < 1 / 90) {
          at(fi, side * (h + 13 + dep / 2 + rnd() * 5));
          add(name, P.x, P.y, faceRoad(side, P.a), {});
        }
        const gap = 8 + rnd() * 26;
        // something in the gap
        if (gap > 14) {
          const gf = (s + len + gap / 2) / STEP;
          if (rnd() < 0.6) { at(gf, side * (h + 9)); add(th.village.fence, P.x, P.y, P.a, {}); }
          if (rnd() < 0.7) { at(gf + rnd() * 2, side * (h + 20 + rnd() * 16)); add(pick(th.village.props), P.x, P.y, P.a + (rnd() - 0.5), {}); }
        }
        if (rnd() < 0.5) { at((s + rnd() * len) / STEP, side * (h + 6.5)); add(pick(th.village.props), P.x, P.y, faceRoad(side, P.a), {}); }
        if (rnd() < 0.5) { at((s + rnd() * len) / STEP, side * (h + 7.5)); person(P.x, P.y, faceRoad(side, P.a)); }
        s += len + gap;
      }
    }
  }
  // ===== BIOME SCATTER: forest, open, roadside =====
  const R = 520, F = th.forest, O = th.open, SD = th.side;
  const inVillage = (i) => { for (const z of tr.zones) if (z.t === 'village' && i >= z.i0 - 6 && i <= z.i1 + 6) return true; return false; };
  const inZone = (i) => { for (const z of tr.zones) if (i >= z.i0 - 10 && i <= z.i1 + 10) return true; return i < tr.startI + 30 || i > tr.finishI - 34; };
  const dry = (x, y, minEdge) => { if (W.rivers.length && riverAt(W, x, y) > -8) return false; trackQuery(tr, x, y, Q); if (Q.i >= 0 && Q.ad - tr.w[Q.i] < minEdge) return false; return lakeAt(W, x, y, Q.i >= 0 ? Q.ad : 1e9) < -0.012; };
  const group = (x, y, name, n, spread, ha) => { let c = 0; for (let k = 0; k < n * 3 && c < n; k++) { const gx = x + (rnd() - 0.5) * spread, gy = y + (rnd() - 0.5) * spread; if (dry(gx, gy, 20) && add(name, gx, gy, ha + (rnd() - 0.5) * 1.2, { space: 5 }) >= 0) c++; } };
  // ===== TREK COLUMNS: migrations and caravans =====
  W.spots = [];
  if (th.trek) {
    const T = th.trek, runs = []; let r0 = -1;
    for (let i = tr.startI + 40; i < tr.finishI - 40; i++) { const ok = curvAt(i) < 1 / 300 && !inZone(i); if (ok && r0 < 0) r0 = i; if ((!ok || i === tr.finishI - 41) && r0 >= 0) { runs.push([i - r0, r0, i]); r0 = -1; } }
    runs.sort((a, b) => b[0] - a[0]);
    for (const run of runs.slice(0, T.count || 1)) {
      const side = rnd() < 0.5 ? -1 : 1, back = rnd() < 0.5, cols = Math.min(Math.ceil(T.n / T.rows), Math.floor((run[0] - 8) * STEP / T.gap));
      const f0 = (run[1] + run[2]) / 2 - cols * T.gap / STEP / 2; W.spots.push({ t: 'trek', i: Math.round((run[1] + run[2]) / 2) });
      for (let c = 0; c < cols; c++) for (let r = 0; r < T.rows; r++) {
        if (rnd() < (T.skip || 0)) continue;
        const fi = f0 + (c * T.gap + (rnd() - 0.5) * T.gap * 0.5) / STEP; at(fi, side * (hw(fi) + 24 + r * 10 + rnd() * 5));
        if (dry(P.x, P.y, 16)) add(rnd() < (T.mix || 0) ? T.m2 : T.m, P.x, P.y, P.a + (back ? Math.PI : 0) + (rnd() - 0.5) * 0.3, { space: 4 });
      }
      if (T.lead) { const fi = back ? f0 - 3 : f0 + cols * T.gap / STEP + 3; at(fi, side * (hw(fi) + 26)); person(P.x, P.y, P.a + (back ? Math.PI : 0)); }
    }
  }
  // ===== HERDS: animals near the road =====
  if (th.herd && th.herdEvery) for (let fi = tr.startI + 16 + rnd() * th.herdEvery; fi < tr.finishI - 16; fi += th.herdEvery * (0.6 + rnd() * 0.8)) {
    if (inZone(fi)) continue;
    const side = rnd() < 0.5 ? -1 : 1, name = pick(th.herd), big = /elephant|rhino|giraffe|moose/.test(name);
    at(fi, side * (hw(fi) + 36 + rnd() * 90));
    group(P.x, P.y, name, big ? 2 + ((rnd() * 4) | 0) : 5 + ((rnd() * 8) | 0), big ? 90 : 64, rnd() * TAU);
  }
  // ===== CAMPS: people around campfires =====
  if (th.campEvery) for (let fi = tr.startI + 60 + rnd() * th.campEvery; fi < tr.finishI - 40; fi += th.campEvery * (0.7 + rnd() * 0.6)) {
    if (inZone(fi) || curvAt(fi) > 1 / 120) continue;
    const side = rnd() < 0.5 ? -1 : 1, list = th.camp || [['parked0', 1], ['parked1', 1], ['parked2', 1], ['parked3', 1], ['gazebo0', 1], ['gazebo1', 0.7]];
    at(fi, side * (hw(fi) + 40 + rnd() * 16)); const cx = P.x, cy = P.y;
    if (!dry(cx, cy, 30) || !free(cx, cy, 16)) continue;
    add('campfire', cx, cy, 0, {}); W.spots.push({ t: 'camp', i: Math.round(fi) });
    const n = 3 + ((rnd() * 3) | 0), a0 = rnd() * TAU;
    for (let k = 0; k < n; k++) { const a = a0 + k * TAU / n + (rnd() - 0.5) * 0.5, r = 19 + rnd() * 7, px = cx + Math.cos(a) * r, py = cy + Math.sin(a) * r; if (dry(px, py, 22)) add(pick(list), px, py, a + Math.PI / 2 + (rnd() - 0.5) * 0.4, {}); }
    for (let k = 0; k < 5; k++) { const a = rnd() * TAU, r = 6 + rnd() * 4; person(cx + Math.cos(a) * r, cy + Math.sin(a) * r, a + Math.PI); }
  }
  // ===== ROADSIDE SCATTER: main biome placement loop =====
  for (let fi = 2; fi < tr.n - 2; fi += 5) {
    const h = hw(fi), vil = inVillage(fi);
    for (let off = -R; off <= R; off += 20) {
      const o2 = off + (rnd() - 0.5) * 18;
      if (Math.abs(o2) < h + 4) continue;
      at(fi + (rnd() - 0.5) * 4.5, o2);
      const x = P.x, y = P.y, ta = P.a;
      trackQuery(tr, x, y, Q);
      const edge = Q.i >= 0 ? Q.ad - tr.w[Q.i] : Math.abs(o2) - h;
      if (edge < 4) continue;
      if (Q.i >= 0 && Math.abs(Q.fi - fi) > 30 && edge < 60) { if (rnd() < 0.5) continue; }
      // water
      if (W.rivers.length && riverAt(W, x, y) > -6) continue;
      const lv = lakeAt(W, x, y, Q.i >= 0 ? Q.ad : 1e9);
      if (lv > -0.012) {
        const e2 = Q.i >= 0 ? Q.ad - tr.w[Q.i] : 999;
        // pink birds wade at the shore; ice fishers and their huts sit out on a frozen lake
        if (th.shoreBirds && lv < 0.005 && e2 > 26 && rnd() < 0.16) { const nb = 3 + ((rnd() * 6) | 0), ha = rnd() * TAU; for (let k = 0; k < nb; k++) { const bx = x + (rnd() - 0.5) * 30, by = y + (rnd() - 0.5) * 30, l2 = lakeAt(W, bx, by, 1e9); if (l2 > -0.02 && l2 < 0.006) add(th.shoreBirds, bx, by, ha + (rnd() - 0.5) * 2, { space: 3 }); } }
        if (th.frozen && lv > 0.004 && e2 > 16 && e2 < 150 && rnd() < 0.045) { const nm = pick([['icehut', 3], ['snowman', 1], ['parked0', 0.7], ['woodpile', 0.8]]); if (add(nm, x, y, rnd() * TAU, { space: 8 }) >= 0 && nm === 'icehut') for (let k = 0; k < 2; k++) person(x + (rnd() - 0.5) * 22, y + (rnd() - 0.5) * 22, rnd() * TAU); }
        continue;
      }
      const side = o2 > 0 ? 1 : -1;
      if (edge < 15) {
        if (vil || rnd() > SD.dens) continue;
        const name = pick(SD.m);
        if (ALIGNED[name]) {
          if (curvAt(fi) > 1 / 110 && name !== 'rail') continue;
          at(fi, side * (h + 4.5)); add(name, P.x, P.y, ta + (side > 0 ? Math.PI : 0), {});
        } else if (name === 'snowpole') { at(fi, side * (h + 2)); add(name, P.x, P.y, 0, {}); }
        else add(name, x, y, rnd() * TAU, { space: 3 });
        continue;
      }
      if (vil && edge < 70) continue;
      const fv = fbm(x / 260, y / 260, W.seed + 4, 2);
      const fall = 1 - 0.55 * smooth(clamp((edge - 140) / 360, 0, 1));
      if (fv > F.thr + 0.03) {
        if (rnd() < F.dens * fall) add(pick(F.m), x, y, rnd() * TAU, { space: 5 });
      } else {
        const r = rnd();
        if (r < O.dens * fall) add(pick(O.m), x, y, rnd() * TAU, { space: 4 });
        else if (th.herd && edge > 60 && r > 0.9965) {
          const name = pick(th.herd), n = 3 + ((rnd() * 5) | 0), ha = rnd() * TAU;
          for (let k = 0; k < n; k++) add(name, x + (rnd() - 0.5) * 60, y + (rnd() - 0.5) * 60, ha + (rnd() - 0.5) * 1.5, { space: 7 });
        }
      }
    }
  }
  // ===== FINALIZE: freeze into typed arrays + spatial grid =====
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
