
// ---------- scenery models ----------
// def(name, options, build): build(night) returns a Vox. Options:
//   N     how many baked angles (round things need few)
//   col   collider: number = circle radius, [hx,hy] = box half sizes, 0/undefined = none
//   knock true when the car can send it flying
import { Vox } from './vox.js';
import { TAU, clamp, lerp, hashf, hash2, mulberry32, shadeCol, mixCol, makeCanvas, smooth, fbm, vnoise } from './util.js';
import { CAR_BY_ID, buildImportedCarVox } from './cars.js';
import { IMPORTED_CARS } from './cars_data.js';


// colour helpers for builders
export function speck(cols, seed) { // weighted random pick per voxel: [[colour, weight], ...]
  let tot = 0; for (const c of cols) tot += c[1];
  return (x, y, z) => { let r = hashf(x * 7 + z * 3, y * 5 - z, seed || 1) * tot; for (const c of cols) { r -= c[1]; if (r <= 0) return c[0]; } return cols[0][0]; };
}
export function leaf(dark, mid, light, seed) { return speck([[dark, 3], [mid, 5], [light, 2]], seed); }

// ----- trees -----
export function vConifer(o) {
  const r = o.r, S = r * 2 + 3, c = S / 2, v = new Vox(S, S, o.h + 1);
  v.cyl(c, c, 0, o.th + 2, o.tr || 1.3, o.trunk || 0x5a3c27);
  const step = (o.h - o.th) / o.tiers, fol = leaf(o.c[0], o.c[1], o.c[2], o.seed);
  for (let t = 0; t < o.tiers; t++) {
    const z0 = Math.round(o.th + t * step), z1 = Math.min(o.h + 1, Math.round(z0 + step * 1.5) + 1);
    const rb = r * (1 - t / o.tiers * 0.62);
    v.cyl(c, c, z0, z1, tt => rb * (1 - tt * 0.9) + 0.6, fol);
  }
  if (o.snow) v.snow(o.snow, o.seed);
  return v;
}
export function vBroad(o) {
  const r = o.r, S = r * 2 + 6, c = S / 2, v = new Vox(S, S, o.h + 2), rnd = mulberry32(o.seed || 3);
  const th = Math.round(o.h - o.cr * 1.4);
  v.cyl(c, c, 0, th + 2, o.tr || 1.5, o.trunk || 0x5e432c);
  if (o.birch) v.paint((x, y, z, col) => hashf(x, y, z + 4) < 0.22 ? 0x2a2a2a : null);
  const fol = leaf(o.c[0], o.c[1], o.c[2], o.seed);
  v.ell(c, c, o.h - o.cr, r, r, o.cr, fol);
  for (let i = 0; i < (o.blobs || 4); i++) {
    const a = rnd() * TAU, d = r * (0.35 + rnd() * 0.3), rr = r * (0.5 + rnd() * 0.25);
    v.ell(c + Math.cos(a) * d, c + Math.sin(a) * d, o.h - o.cr - 1 + rnd() * 3 - 1, rr, rr, o.cr * (0.6 + rnd() * 0.3), fol);
  }
  if (o.snow) v.snow(o.snow, o.seed);
  return v;
}
export function vBare(o) { // leafless winter tree
  const S = 22, c = 11, v = new Vox(S, S, o.h + 1), rnd = mulberry32(o.seed);
  const col = o.col || 0x6b5a4c;
  v.cyl(c, c, 0, Math.round(o.h * 0.55), 1.2, col);
  for (let i = 0; i < 7; i++) {
    const a = rnd() * TAU, z0 = o.h * (0.35 + rnd() * 0.3), len = 4 + rnd() * 5;
    v.line(c, c, z0, c + Math.cos(a) * len, c + Math.sin(a) * len, Math.min(o.h, z0 + len * 0.9), col);
  }
  v.line(c, c, o.h * 0.5, c, c, o.h, col);
  if (o.birch) v.paint((x, y, z) => hashf(x, y, z) < 0.6 ? 0xe9e6dc : 0x2e2e2e);
  if (o.snow) v.snow(o.snow, o.seed);
  return v;
}
export function vPalm(o) {
  const S = 30, c = 15, v = new Vox(S, S, o.h + 4), rnd = mulberry32(o.seed);
  const lean = (rnd() - 0.5) * 5, la = rnd() * TAU;
  for (let z = 0; z < o.h; z++) {
    const t = z / o.h, ox = Math.cos(la) * lean * t * t, oy = Math.sin(la) * lean * t * t;
    v.cyl(c + ox, c + oy, z, z + 1, z < 2 ? 1.7 : 1.1, z % 3 === 0 ? 0x7a5a38 : 0x93703f);
  }
  const tx = c + Math.cos(la) * lean, ty = c + Math.sin(la) * lean;
  const n = 9;
  for (let i = 0; i < n; i++) {
    const a = i / n * TAU + rnd() * 0.3, len = 9 + rnd() * 3;
    for (let k = 0; k <= len * 2; k++) {
      const d = k / 2, z = o.h + 1.5 - d * d * 0.055 + (d < 3 ? d * 0.4 : 1.2);
      const col = d > len - 2 ? 0x8fb04a : (i % 2 ? 0x3f7d3a : 0x4f9444);
      v.set(tx + Math.cos(a) * d, ty + Math.sin(a) * d, z, col);
      if (d > 2) { v.set(tx + Math.cos(a) * d - Math.sin(a), ty + Math.sin(a) * d + Math.cos(a), z - 1, col); v.set(tx + Math.cos(a) * d + Math.sin(a), ty + Math.sin(a) * d - Math.cos(a), z - 1, col); }
    }
  }
  v.ell(tx, ty, o.h, 1.6, 1.6, 1.5, 0x6b4a2a);
  if (o.dates) { v.set(tx + 1, ty, o.h - 2, 0xd98a2c); v.set(tx - 1, ty + 1, o.h - 2, 0xd98a2c); }
  return v;
}
export function vAcacia(o) {
  const S = o.r * 2 + 4, c = S / 2, v = new Vox(S, S, o.h + 3), rnd = mulberry32(o.seed);
  const tk = 0x6a5038;
  v.cyl(c, c, 0, Math.round(o.h * 0.5), 1.4, tk);
  for (let i = 0; i < 4; i++) { const a = i / 4 * TAU + rnd(), d = o.r * 0.55; v.line(c, c, o.h * 0.45, c + Math.cos(a) * d, c + Math.sin(a) * d, o.h - 1, tk); }
  const fol = leaf(o.c[0], o.c[1], o.c[2], o.seed);
  v.ell(c, c, o.h, o.r, o.r, 2.2, fol);
  for (let i = 0; i < 4; i++) { const a = rnd() * TAU, d = o.r * 0.5; v.ell(c + Math.cos(a) * d, c + Math.sin(a) * d, o.h + 0.6, o.r * 0.55, o.r * 0.55, 2, fol); }
  return v;
}
export function vRock(o) {
  const r = o.r, S = r * 2 + 4, c = S / 2, v = new Vox(S, S, Math.ceil(o.h) + 2), rnd = mulberry32(o.seed);
  const col = speck([[o.c[0], 3], [o.c[1], 5], [o.c[2], 2]], o.seed);
  v.ell(c, c, 0, r, r * (0.7 + rnd() * 0.3), o.h, col);
  for (let i = 0; i < 3; i++) { const a = rnd() * TAU, d = r * 0.45; v.ell(c + Math.cos(a) * d, c + Math.sin(a) * d, 0, r * 0.6, r * 0.55, o.h * (0.5 + rnd() * 0.6), col); }
  // chip some corners so it is not an egg
  for (let i = 0; i < 5; i++) { const a = rnd() * TAU, d = r * 0.95; v.cut(Math.round(c + Math.cos(a) * d - 1), Math.round(c + Math.sin(a) * d - 1), Math.round(o.h * 0.4), Math.round(c + Math.cos(a) * d + 2), Math.round(c + Math.sin(a) * d + 2), 99); }
  if (o.snow) v.snow(o.snow, o.seed);
  if (o.moss) v.paint((x, y, z, cc, top) => top && hashf(x, y, 77) < o.moss ? 0x6f8f3e : null);
  return v;
}
export function vBush(o) {
  const r = o.r, S = r * 2 + 4, c = S / 2, v = new Vox(S, S, o.h + 2), rnd = mulberry32(o.seed);
  const fol = leaf(o.c[0], o.c[1], o.c[2], o.seed);
  v.ell(c, c, o.h * 0.4, r, r, o.h * 0.65, fol);
  for (let i = 0; i < 3; i++) { const a = rnd() * TAU, d = r * 0.5; v.ell(c + Math.cos(a) * d, c + Math.sin(a) * d, o.h * 0.4, r * 0.6, r * 0.6, o.h * 0.6, fol); }
  if (o.flower != null) v.paint((x, y, z, cc, top) => top && hashf(x, y, z + 3) < 0.3 ? o.flower : null);
  if (o.snow) v.snow(o.snow, o.seed);
  return v;
}
export function vGrass(o) { // tufts and spiky plants
  const S = 12, c = 6, v = new Vox(S, S, o.h + 1), rnd = mulberry32(o.seed);
  for (let i = 0; i < (o.n || 9); i++) {
    const a = rnd() * TAU, d = rnd() * 2, len = o.h * (0.5 + rnd() * 0.5), sp = o.spread || 3;
    v.line(c + Math.cos(a) * d, c + Math.sin(a) * d, 0, c + Math.cos(a) * (d + sp), c + Math.sin(a) * (d + sp), len, rnd() < 0.5 ? o.c[0] : o.c[1]);
  }
  return v;
}

// ----- buildings -----
export function vHouse(o, night) {
  const w = o.w, d = o.d, H = o.wallH;
  const v = new Vox(w + 2, d + 2, H + Math.ceil(Math.min(w, d) / 2) + 6);
  const litC = 0xffd77a, glass = o.glass || 0x2c3d57;
  const lit = (x, y) => night && hashf(x, y, o.seed || 1) < 0.7;
  const wallFn = (x, y, z) => {
    const fx = x - 1, fy = y - 1;
    const onX = fy === 0 || fy === d - 1, onY = fx === 0 || fx === w - 1;
    if (z === 0) return shadeCol(o.wall, 0.72);
    if (o.band && z === H - 1) return o.trim;
    const floors = o.floors || (H > 9 ? 2 : 1);
    for (let f = 0; f < floors; f++) {
      const zb = 2 + f * 5;
      if (z >= zb && z <= zb + 2) {
        if (onX && !onY) {
          const front = fy === d - 1;
          if (front && f === 0 && Math.abs(fx - (o.doorX != null ? o.doorX : Math.floor(w / 2))) <= 1) continue;
          const u = (fx - 2) % 5;
          if (fx > 1 && fx < w - 2 && u < 2) return lit(fx + f * 9, front ? 1 : 2) ? litC : glass;
          if (o.shutter != null && fx > 1 && fx < w - 2 && (u === 4 || u === 2) && fx > 2) return o.shutter;
        }
        if (onY && !onX) { const u = (fy - 2) % 5; if (fy > 1 && fy < d - 2 && u < 2) return lit(fy + f * 9, fx ? 3 : 4) ? litC : glass; }
      }
    }
    if (o.timber && (onX || onY) && ((onX ? fx : fy) % 6 === 0 || z === 5)) return o.timber;
    if (o.brick && hashf(x + z * 3, y, 9) < 0.18) return shadeCol(o.wall, 0.9);
    return o.wall;
  };
  v.box(1, 1, 0, w + 1, d + 1, H, wallFn);
  // door on the front (+y)
  const dx = 1 + (o.doorX != null ? o.doorX : Math.floor(w / 2));
  v.box(dx - 1, d, 0, dx + 2, d + 1, 5, o.door || 0x5a3a26);
  if (night) v.set(dx, d, 5, litC, 2);
  const roofC = (x, y, z) => { const b = o.roofC; return (o.tiles && ((x + z) % 3 === 0)) ? shadeCol(b, 0.86) : (hashf(x, y, z) < 0.12 ? shadeCol(b, 1.1) : b); };
  let topZ = H;
  if (o.roof === 'gable') {
    for (let k = 0; ; k++) {
      const ya = k, yb = d + 1 - k; if (ya > yb) break;
      const z = H + k; topZ = z;
      for (let x = 0; x <= w + 1; x++) for (let y = ya; y <= yb; y++) {
        const surf = y === ya || y === yb || yb - ya <= 1;
        if (surf) v.set(x, y, z, roofC); else if (x >= 1 && x <= w) v.set(x, y, z, (x === 1 || x === w) ? o.wall : 0x333333);
      }
    }
  } else if (o.roof === 'hip') {
    for (let k = 0; ; k++) {
      const a = k, xb = w + 1 - k, yb = d + 1 - k; if (a > xb || a > yb) break;
      const z = H + Math.floor(k * (o.pitch || 1)); topZ = z;
      v.box(a, a, z, xb + 1, yb + 1, z + 1, roofC);
      if (o.pitch && o.pitch < 1 && k % 2 === 1) continue;
    }
  } else { // flat with parapet
    v.box(1, 1, H, w + 1, d + 1, H + 1, o.roofC);
    for (let x = 1; x <= w; x++) for (let y = 1; y <= d; y++) if (x === 1 || x === w || y === 1 || y === d) {
      if (!o.cren || ((x + y) % 3 !== 0)) v.set(x, y, H + 1, o.wall);
      v.set(x, y, H, o.wall);
    }
    topZ = H + 1;
  }
  if (o.chimney) { const cx = 1 + Math.floor(w * 0.72), cyy = 1 + Math.floor(d * 0.35); v.box(cx, cyy, H, cx + 2, cyy + 2, topZ + 2, o.chimC || 0x8a5a48); }
  if (o.snow) v.snow(o.snow, 5);
  return v;
}

// ----- people and animals -----
export const SHIRTS = [0xd9483b, 0x2f7fd0, 0xf2c230, 0x3fa66b, 0xf0ede4, 0x8a4fc9, 0xf08a2c, 0x35a8a0];
export const SKINS = [0xf0c8a0, 0xc68e5e, 0x8a5a3c, 0xe8b88c];
export const HAIRS = [0x2a211c, 0x6a4a2c, 0xd9b45a, 0x1a1a1f, 0xd9483b, 0x2f7fd0];
export const HOARD = [[0xd9372e, 0xf5f1e6], [0x2456c9, 0xf6c62c], [0x1b1b20, 0x7be04a], [0xf6c62c, 0x1b1b20], [0xf5f1e6, 0x1ba39c], [0xf08a2c, 0x23262e]];
export const FLAGS = { fi: [[0xf5f5f5, 0x2456a9, 0xf5f5f5], 0], it: [[0x2f9b4f, 0xf5f5f5, 0xd0362e], 1], ke: [[0x1b1b1b, 0xb82a25, 0x2a7a3a], 0], se: [[0x2c6bb3, 0xf5cf2e, 0x2c6bb3], 0], wa: [[0xf5f5f5, 0x2f9b4f], 0, 0xd0362e], ma: [[0xc4302b], 0, 0x2a7a3a], jp: [[0xf5f5f5], 0, 0xc4302b] };
export function vPerson(i, up, o) {
  o = o || {};
  const v = new Vox(5, 4, 12);
  const shirt = o.shirt != null ? o.shirt : SHIRTS[i % SHIRTS.length], skin = SKINS[(i * 3 + 1) % SKINS.length], hair = o.hat != null ? o.hat : HAIRS[(i * 5 + 2) % HAIRS.length];
  const legs = o.legs != null ? o.legs : [0x2b3350, 0x3a3a42, 0x5a4a3a, 0x28405a][i % 4];
  v.box(1, 1, 0, 2, 3, 3, legs); v.box(3, 1, 0, 4, 3, 3, legs);
  v.box(1, 1, 3, 4, 3, 7, shirt);
  v.box(1, 1, 7, 4, 3, 9, skin);
  v.box(1, 1, 9, 4, 3, 10, hair); v.set(1, 1, 8, hair); v.set(2, 1, 8, hair); v.set(3, 1, 8, hair);
  if (up) { for (let z = 6; z < 10; z++) { v.set(0, 2, z, z > 8 ? skin : shirt); v.set(4, 2, z, z > 8 ? skin : shirt); } }
  else { for (let z = 3; z < 7; z++) { v.set(0, 2, z, z < 4 ? skin : shirt); v.set(4, 2, z, z < 4 ? skin : shirt); } }
  if (o.flag != null && up) { v.set(4, 2, 10, 0x2a2a2a); v.box(4, 2, 10, 5, 4, 12, o.flag); }
  return v;
}
export function vQuad(o) { // four-legged animal along x
  const L = o.L, W = o.W, v = new Vox(L + 4, W + 2, o.h + o.neck + 6);
  const b = o.body, x0 = 1, y0 = 1;
  for (const lx of [x0 + 1, x0 + L - 2]) for (const ly of [y0, y0 + W - 1]) v.box(lx, ly, 0, lx + 2, ly + 1, o.leg, o.legC != null ? o.legC : b);
  v.box(x0, y0, o.leg, x0 + L, y0 + W, o.h, b);
  // neck and head toward +x
  const nx = x0 + L - 1;
  for (let k = 0; k < o.neck; k++) v.box(nx + Math.floor(k * (o.lean || 0.3)), y0 + (W > 2 ? 1 : 0), o.h + k - 1, nx + 1 + Math.floor(k * (o.lean || 0.3)), y0 + W - (W > 2 ? 1 : 0), o.h + k, o.neckC != null ? o.neckC : b);
  const hx = nx + Math.floor(o.neck * (o.lean || 0.3)), hz = o.h + o.neck - 2;
  v.box(hx, y0 + (W > 2 ? 1 : 0), hz, hx + (o.headL || 2), y0 + W - (W > 2 ? 1 : 0), hz + (o.headH || 2), o.head != null ? o.head : b);
  if (o.pattern) v.paint((x, y, z, c) => c === b ? o.pattern(x, y, z) : null);
  if (o.extra) o.extra(v, x0, y0, hx, hz);
  return v;
}


export function vArch(span, colA, colB, check) {
  const v = new Vox(6, span + 10, 27);
  for (const y of [0, span + 5]) { v.box(0, y, 0, 6, y + 5, 26, (x, yy, z) => (z >> 2) % 2 ? colA : colB); v.box(0, y, 0, 6, y + 5, 2, 0x2b2b33); }
  v.box(1, 0, 19, 5, span + 10, 26, (x, y, z) => check ? ((((y >> 1) + (z >> 1)) % 2) ? 0x1b1b20 : 0xf5f1e6) : (z === 19 || z === 25 ? colB : (y % 12 < 6 ? colA : shadeCol(colA, 0.86))), 3);
  v.box(1, 0, 26, 5, span + 10, 27, colB);
  return v;
}

export function vFlag(bands, vertical, dot) {
  const v = new Vox(2, 11, 24);
  v.box(0, 0, 0, 1, 1, 24, 0xd8d8de);
  v.box(0, 1, 15, 1, 11, 23, (x, y, z) => {
    const u = y - 1, w = z - 15;
    if (dot != null && Math.hypot(u - 4.5, w - 3.5) < 2.4) return dot;
    const k = vertical ? Math.floor(u / 10 * bands.length) : bands.length - 1 - Math.floor(w / 8 * bands.length);
    return bands[clamp(k, 0, bands.length - 1)];
  }, 3);
  return v;
}

export function vJpHouse(o, n) {
  return vHouse({ w: o.w, d: o.d, wallH: o.h, roof: 'hip', pitch: 0.5, wall: o.wall || 0xe6dcc6, timber: 0x4a3a2e, roofC: o.roofC || 0x3d4a58, tiles: 1, door: 0x4a3a2e, glass: 0xf2ead6, seed: o.seed }, n);
}
