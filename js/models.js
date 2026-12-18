
// ---------- scenery models ----------
// def(name, options, build): build(night) returns a Vox. Options:
//   N     how many baked angles (round things need few)
//   col   collider: number = circle radius, [hx,hy] = box half sizes, 0/undefined = none
//   knock true when the car can send it flying
import { Vox } from './vox.js';
import { TAU, clamp, lerp, hashf, hash2, mulberry32, shadeCol, mixCol, makeCanvas, smooth, fbm, vnoise } from './util.js';
import { CAR_BY_ID, buildImportedCarVox } from './cars.js';
import { IMPORTED_CARS } from './cars_data.js';


export const MODEL_DEFS = {};
export function def(name, o, build) { o.build = build; o.name = name; MODEL_DEFS[name] = o; }
const _models = {};
export function getModel(name, night) {
  const d = MODEL_DEFS[name];
  if (!d) throw new Error('no model ' + name);
  const key = d.night ? name + (night ? ':n' : ':d') : name;
  let m = _models[key];
  if (!m) {
    const v = d.build(!!night);
    m = v.toModel({ grain: d.grain || 0 });
    m.name = name; m.def = d; m.outline = d.outline; m.shadow = d.shadow;
    m.h = m.n; m.col = d.col || 0; m.knock = !!d.knock; m.Nang = d.N || 48;
    _models[key] = m;
  }
  return m;
}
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

// ----- shared props -----
def('cone', { N: 1, col: 2, knock: true }, () => { const v = new Vox(6, 6, 7); v.box(0, 0, 0, 6, 6, 1, 0xd8571d); v.cyl(3, 3, 1, 7, t => 2.3 - t * 1.9, (x, y, z) => z === 3 || z === 4 ? 0xf5f1e6 : 0xf06a1e); return v; });
def('tyres', { N: 1, col: 3.5, knock: true }, () => { const v = new Vox(8, 8, 8); v.cyl(4, 4, 0, 8, 3.4, (x, y, z) => z % 2 ? 0x1b1b20 : 0x2b2b33); v.cyl(4, 4, 7, 8, 1.5, 0x101014); v.paint((x, y, z, c, top, side) => side && (z === 2 || z === 5) && hashf(x, y, 2) < 0.5 ? 0xf0ede4 : null); return v; });
def('tyres_red', { N: 1, col: 3.5, knock: true }, () => { const v = new Vox(8, 8, 8); v.cyl(4, 4, 0, 8, 3.4, (x, y, z) => z % 4 < 2 ? 0xd8322c : 0xf0ede4); v.cyl(4, 4, 7, 8, 1.5, 0x101014); return v; });
def('bale', { N: 32, col: 4.5, knock: true }, () => { const v = new Vox(11, 7, 6); v.box(0, 0, 0, 11, 7, 6, speck([[0xd9b451, 5], [0xc49a3a, 3], [0xecd27a, 2]], 3)); v.paint((x, y, z, c, t, s) => (x === 3 || x === 7) && (t || s) ? 0x8a6a2a : null); return v; });
def('barrel', { N: 1, col: 3, knock: true }, () => { const v = new Vox(7, 7, 8); v.cyl(3.5, 3.5, 0, 8, 2.9, (x, y, z) => z === 2 || z === 5 ? 0x8a3b22 : 0xc6562e); v.cyl(3.5, 3.5, 7, 8, 2, 0x9a4526); return v; });
def('barrel_blue', { N: 1, col: 3, knock: true }, () => { const v = new Vox(7, 7, 8); v.cyl(3.5, 3.5, 0, 8, 2.9, (x, y, z) => z === 2 || z === 5 ? 0x1f4f8a : 0x2f74c0); v.cyl(3.5, 3.5, 7, 8, 2, 0x265d9c); return v; });
def('tape', { N: 48, outline: false, shadow: false }, () => { const v = new Vox(16, 1, 7); v.box(0, 0, 0, 1, 1, 7, 0xf0ede4); v.box(15, 0, 0, 16, 1, 7, 0xf0ede4); for (let x = 1; x < 15; x++) v.set(x, 0, 5, (x >> 1) % 2 ? 0xd9372e : 0xf5f1e6, 2); return v; });
def('chev', { N: 48, col: 2, knock: true }, () => { const v = new Vox(13, 2, 11); v.box(1, 0, 0, 2, 2, 5, 0x6a6a72); v.box(11, 0, 0, 12, 2, 5, 0x6a6a72); v.box(0, 0, 4, 13, 2, 11, (x, y, z) => ((x + Math.abs(z - 7) + 40) % 5 < 2) ? 0x1b1b20 : 0xf6c62c, 3); return v; });
def('chev_red', { N: 48, col: 2, knock: true }, () => { const v = new Vox(13, 2, 11); v.box(1, 0, 0, 2, 2, 5, 0x6a6a72); v.box(11, 0, 0, 12, 2, 5, 0x6a6a72); v.box(0, 0, 4, 13, 2, 11, (x, y, z) => ((x + Math.abs(z - 7) + 40) % 5 < 2) ? 0xd9372e : 0xf5f1e6, 3); return v; });
def('caution', { N: 32, col: 1.5, knock: true }, () => { const v = new Vox(9, 2, 14); v.box(4, 0, 0, 5, 2, 7, 0x6a6a72); for (let z = 6; z < 13; z++) { const hw = Math.round((12 - z) * 0.62); for (let x = 4 - hw; x <= 4 + hw; x++) v.set(x, 0, z, (x === 4 && z > 7 && z < 11) || (x === 4 && z === 7) ? 0x1b1b20 : (x === 4 - hw || x === 4 + hw || z === 6 ? 0xd9372e : 0xf6c62c), 3); for (let x = 4 - hw; x <= 4 + hw; x++) v.set(x, 1, z, 0xb9b9c2); } return v; });
def('board', { N: 32, col: 1.5, knock: true }, () => { const v = new Vox(9, 2, 13); v.box(1, 0, 0, 2, 2, 6, 0x6a6a72); v.box(7, 0, 0, 8, 2, 6, 0x6a6a72); v.box(0, 0, 5, 9, 2, 13, (x, y, z) => (z === 5 || z === 12 || x === 0 || x === 8) ? 0x1b1b20 : ((x === 2 || x === 4 || x === 6) && z > 6 && z < 11 ? 0x1b1b20 : 0xf6c62c), 3); return v; });
def('cp_flag', { N: 32, col: 1.5 }, () => { const v = new Vox(3, 9, 22); v.box(1, 0, 0, 2, 1, 22, 0xd8d8de); v.box(1, 1, 14, 2, 9, 21, (x, y, z) => ((y >> 1) + (z >> 1)) % 2 ? 0xf6c62c : 0x1b1b20, 3); return v; });
export function vArch(span, colA, colB, check) {
  const v = new Vox(6, span + 10, 27);
  for (const y of [0, span + 5]) { v.box(0, y, 0, 6, y + 5, 26, (x, yy, z) => (z >> 2) % 2 ? colA : colB); v.box(0, y, 0, 6, y + 5, 2, 0x2b2b33); }
  v.box(1, 0, 19, 5, span + 10, 26, (x, y, z) => check ? ((((y >> 1) + (z >> 1)) % 2) ? 0x1b1b20 : 0xf5f1e6) : (z === 19 || z === 25 ? colB : (y % 12 < 6 ? colA : shadeCol(colA, 0.86))), 3);
  v.box(1, 0, 26, 5, span + 10, 27, colB);
  return v;
}
def('arch_start', { N: 96 }, () => vArch(58, 0x2fae5c, 0xf5f1e6, false));
def('arch_finish', { N: 96 }, () => vArch(58, 0xd9372e, 0xf5f1e6, true));
def('arch_split', { N: 96 }, () => vArch(58, 0xf6c62c, 0x1b1b20, false));
for (let i = 0; i < 8; i++) {
  def('p' + i + 'a', { N: 16, col: 1.5 }, () => vPerson(i, false));
  def('p' + i + 'b', { N: 16, col: 1.5 }, () => vPerson(i, true));
}
def('marshal_a', { N: 16, col: 1.5 }, () => vPerson(1, false, { shirt: 0xf58a1f, hat: 0xf5f1e6, legs: 0x2b2b33 }));
def('marshal_b', { N: 16, col: 1.5 }, () => vPerson(1, true, { shirt: 0xf58a1f, hat: 0xf5f1e6, legs: 0x2b2b33, flag: 0xf6c62c }));
export const HOARD = [[0xd9372e, 0xf5f1e6], [0x2456c9, 0xf6c62c], [0x1b1b20, 0x7be04a], [0xf6c62c, 0x1b1b20], [0xf5f1e6, 0x1ba39c], [0xf08a2c, 0x23262e]];
HOARD.forEach((h, i) => def('hoard' + i, { N: 48, col: [10, 1.5] }, () => {
  const v = new Vox(20, 2, 8);
  v.box(0, 0, 0, 20, 2, 7, (x, y, z) => {
    if (z === 0) return 0x3a3a42;
    const u = (x + i * 3) % 20;
    if (i % 3 === 0) return (u > 3 && u < 16 && z > 1 && z < 6 && (u % 4 !== 3) && (z !== 3 || u % 4 === 0)) ? h[1] : h[0];
    if (i % 3 === 1) return ((u + z) % 8 < 4) ? h[0] : h[1];
    return (z > 1 && z < 6 && u > 2 && u < 17 && ((u - 3) % 5 < 3)) ? h[1] : h[0];
  }, 3);
  return v;
}));
[[0xd9372e, 0xf5f1e6], [0x2456c9, 0xf5f1e6], [0xf6c62c, 0x23262e]].forEach((g, i) => def('gazebo' + i, { N: 32, col: [8, 8] }, () => {
  const v = new Vox(18, 18, 16);
  for (const [x, y] of [[1, 1], [16, 1], [1, 16], [16, 16]]) v.box(x, y, 0, x + 1, y + 1, 9, 0xd8d8de);
  for (let k = 0; k < 6; k++) v.box(k * 1.5 | 0, k * 1.5 | 0, 9 + k, 18 - (k * 1.5 | 0), 18 - (k * 1.5 | 0), 10 + k, (x, y) => ((x + y) >> 2) % 2 ? g[0] : g[1]);
  v.box(6, 6, 0, 12, 12, 4, 0x8a6a48); // table
  return v;
}));
def('van', { N: 48, col: [14, 7] }, () => {
  const v = new Vox(28, 13, 14), W = 0xeeeae0;
  v.box(0, 0, 1, 28, 13, 12, W); v.cut(24, 0, 7, 28, 13, 12); v.cut(23, 0, 9, 24, 13, 12);
  v.paint((x, y, z, c, top, side) => { if (z === 1) return 0x2b2b33; if (side && !top && z >= 4 && z <= 5 && x < 22) return 0xd9372e; if (x >= 20 && x <= 23 && z >= 7 && z <= 10 && side) return 0x2c3d57; return null; });
  for (const wx of [3, 20]) for (const y of [0, 12]) v.box(wx, y, 0, wx + 5, y + 1, 3, 0x16161b);
  v.box(8, 2, 12, 20, 11, 13, 0x3a3a42);
  return v;
});
def('service', { N: 48, col: [11, 9] }, () => { // service awning with tool chests
  const v = new Vox(24, 20, 14);
  for (const [x, y] of [[1, 1], [22, 1], [1, 18], [22, 18]]) v.box(x, y, 0, x + 1, y + 1, 11, 0xd8d8de);
  v.box(0, 0, 11, 24, 20, 12, (x, y) => (x >> 2) % 2 ? 0x2456c9 : 0xf5f1e6);
  v.box(3, 3, 12, 21, 17, 13, (x, y) => (x >> 2) % 2 ? 0x2456c9 : 0xf5f1e6);
  v.box(3, 3, 0, 9, 6, 5, 0xd9372e); v.box(15, 13, 0, 21, 17, 4, 0x3a3a42); v.cyl(17, 5, 0, 3, 2.5, 0x16161b);
  return v;
});
[0x7c8794, 0xb33a30, 0x2f5fa8, 0xd8d2c0, 0x3d6b4a].forEach((c, i) => {
  const parkedIds = ['49_coupe', 'cobra', 'ford_gt', 'focus_wrc', 'f150'];
  const id = parkedIds[i % parkedIds.length];
  def('parked' + i, { N: 48, col: [20, 10] }, () => {
    const sp = CAR_BY_ID[id];
    return buildImportedCarVox(IMPORTED_CARS[sp.voxelData], 0, true, sp);
  });
});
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
export const FLAGS = { fi: [[0xf5f5f5, 0x2456a9, 0xf5f5f5], 0], it: [[0x2f9b4f, 0xf5f5f5, 0xd0362e], 1], ke: [[0x1b1b1b, 0xb82a25, 0x2a7a3a], 0], se: [[0x2c6bb3, 0xf5cf2e, 0x2c6bb3], 0], wa: [[0xf5f5f5, 0x2f9b4f], 0, 0xd0362e], ma: [[0xc4302b], 0, 0x2a7a3a], jp: [[0xf5f5f5], 0, 0xc4302b] };
for (const k in FLAGS) def('flag_' + k, { N: 32, col: 1 }, () => vFlag(FLAGS[k][0], FLAGS[k][1], FLAGS[k][2]));
def('fence', { N: 48, col: [8, 1], knock: false }, () => { const v = new Vox(16, 1, 6); for (const x of [0, 5, 10, 15]) v.box(x, 0, 0, x + 1, 1, 6, 0x7a5a3c); v.box(0, 0, 2, 16, 1, 3, 0x93704a); v.box(0, 0, 4, 16, 1, 5, 0x93704a); return v; });
def('fence_white', { N: 48, col: [8, 1] }, () => { const v = new Vox(16, 1, 6); for (const x of [0, 5, 10, 15]) v.box(x, 0, 0, x + 1, 1, 6, 0xe8e4d8); v.box(0, 0, 2, 16, 1, 3, 0xf5f1e6); v.box(0, 0, 4, 16, 1, 5, 0xf5f1e6); return v; });
def('wall', { N: 48, col: [8, 2] }, () => { const v = new Vox(16, 3, 6); v.box(0, 0, 0, 16, 3, 5, speck([[0x8d8a82, 4], [0xa5a299, 3], [0x76736c, 2], [0x9a8f7c, 1]], 4)); v.box(0, 1, 5, 16, 2, 6, speck([[0x8d8a82, 1], [0x6f6c66, 1]], 2)); return v; });
def('wall_sand', { N: 48, col: [8, 2] }, () => { const v = new Vox(16, 3, 7); v.box(0, 0, 0, 16, 3, 7, speck([[0xc79a66, 4], [0xd6ab78, 3], [0xb3855a, 2]], 4)); return v; });
def('hedge', { N: 48, col: [8, 3] }, () => { const v = new Vox(16, 5, 8); v.box(0, 0, 0, 16, 5, 7, leaf(0x2f5a2c, 0x3f7436, 0x55903f, 5)); v.box(0, 1, 7, 16, 4, 8, leaf(0x3f7436, 0x55903f, 0x6aa648, 6)); return v; });
def('rail', { N: 48, col: [8, 1] }, () => { const v = new Vox(16, 2, 5); for (const x of [1, 8, 14]) v.box(x, 1, 0, x + 1, 2, 4, 0x6a6a72); v.box(0, 0, 2, 16, 1, 5, (x, y, z) => z === 3 ? 0xb8bcc4 : 0xe6e8ee); return v; });
def('rail_wood', { N: 48, col: [8, 1.5] }, () => { const v = new Vox(16, 2, 7); for (const x of [0, 7, 15]) v.box(x, 0, 0, x + 1, 2, 7, 0x6b4a30); v.box(0, 0, 5, 16, 2, 6, 0x8a6240); v.box(0, 0, 2, 16, 1, 3, 0x8a6240); return v; });
def('rail_stone', { N: 48, col: [8, 2] }, () => { const v = new Vox(16, 3, 7); v.box(0, 0, 0, 16, 3, 6, speck([[0x9d968a, 4], [0xb5ae9f, 3], [0x857f74, 2]], 4)); for (const x of [0, 7, 14]) v.box(x, 0, 6, x + 2, 3, 7, 0xb5ae9f); return v; });
def('lamp', { N: 16, col: 1.2, night: true }, (night) => { const v = new Vox(8, 4, 20); v.box(1, 1, 0, 3, 3, 19, 0x3a3a42); v.box(1, 1, 18, 7, 3, 20, 0x3a3a42); v.box(4, 0, 17, 8, 4, 18, night ? 0xffe6a0 : 0xd8d8de, night ? 2 : 1); return v; });
def('logs', { N: 48, col: [9, 5] }, () => { const v = new Vox(20, 10, 8); for (let r = 0; r < 3; r++) for (let k = 0; k < 4 - r; k++) { const y = 1 + r * 1.2 + k * 2.4, z = r * 2.2; for (let x = 0; x < 20; x++) for (let dy = 0; dy < 2; dy++) for (let dz = 0; dz < 2; dz++) v.set(x, y + dy, z + dz, x === 0 || x === 19 ? 0xd9b98a : (hashf(x, k, r) < 0.3 ? 0x6b4a30 : 0x7c5838)); } return v; });
def('bench', { N: 32, col: [5, 2], knock: true }, () => { const v = new Vox(10, 4, 5); v.box(0, 0, 2, 10, 4, 3, 0x8a6240); v.box(0, 0, 3, 10, 1, 5, 0x8a6240); for (const x of [1, 8]) v.box(x, 0, 0, x + 1, 4, 2, 0x3a3a42); return v; });
def('umbrella', { N: 16, col: 2 }, () => { const v = new Vox(14, 14, 13); v.box(6, 6, 0, 8, 8, 10, 0xd8d8de); v.cyl(7, 7, 10, 13, t => 6.5 - t * 5, (x, y) => (Math.floor((Math.atan2(y - 6.5, x - 6.5) + Math.PI) / TAU * 8) % 2) ? 0xd9372e : 0xf5f1e6); v.cyl(7, 7, 0, 5, 3, 0xe8e4d8); return v; });
def('helipad', { N: 1 }, () => new Vox(1, 1, 1));

// ----- Finland -----
const FI_G = [0x1f4a34, 0x2b6040, 0x3d7a4c];
for (let i = 0; i < 3; i++) def('pine' + i, { N: 16, col: 2.2, grain: 0.06 }, () => vConifer({ r: 6 + i, h: 24 + i * 4, th: 6 + i, tiers: 3 + (i > 0), c: FI_G, seed: 11 + i }));
for (let i = 0; i < 2; i++) def('spruce' + i, { N: 16, col: 2.2, grain: 0.06 }, () => vConifer({ r: 5 + i, h: 30 + i * 6, th: 3, tiers: 6 + i, c: [0x183d30, 0x22523b, 0x2f6947], seed: 21 + i }));
for (let i = 0; i < 2; i++) def('birch' + i, { N: 24, col: 1.8, grain: 0.05 }, () => vBroad({ r: 6 + i, h: 24 + i * 3, cr: 6, tr: 1.2, trunk: 0xe9e6dc, birch: 1, c: [0x5f9a3a, 0x7fb548, 0xa5cf5a], seed: 31 + i, blobs: 3 }));
const GRANITE = [0x77777c, 0x8e8e92, 0xa9a9ad];
for (let i = 0; i < 3; i++) def('boulder' + i, { N: 32, col: 3.5 + i * 1.5, grain: 0.05 }, () => vRock({ r: 4 + i * 2, h: 3 + i * 1.5, c: GRANITE, seed: 40 + i, moss: 0.25 }));
def('bush_fi', { N: 16, grain: 0.06 }, () => vBush({ r: 4, h: 5, c: [0x2f6a38, 0x3f8443, 0x5a9e4a], seed: 3 }));
def('berry', { N: 16, grain: 0.06 }, () => vBush({ r: 3, h: 3, c: [0x35603a, 0x457a40, 0x4f8a45], seed: 4, flower: 0x6a5acd }));
def('cabin_red', { N: 96, col: [13, 9], night: true }, (n) => vHouse({ w: 24, d: 16, wallH: 8, roof: 'gable', wall: 0xa8342c, trim: 0xf2efe6, band: 1, roofC: 0x3a3a42, door: 0xf2efe6, chimney: 1, seed: 1 }, n));
def('cabin_yellow', { N: 96, col: [11, 8], night: true }, (n) => vHouse({ w: 20, d: 14, wallH: 8, roof: 'gable', wall: 0xe0b548, trim: 0xf2efe6, band: 1, roofC: 0x5a3a34, door: 0x6b4a30, chimney: 1, seed: 2 }, n));
def('sauna', { N: 96, col: [7, 6], night: true }, (n) => vHouse({ w: 12, d: 10, wallH: 6, roof: 'gable', wall: 0x6b4a30, roofC: 0x2f2f36, door: 0x3a2a1e, chimney: 1, chimC: 0x55555c, seed: 3, floors: 1 }, n));
def('barn_red', { N: 96, col: [16, 10] }, () => { const v = vHouse({ w: 30, d: 18, wallH: 10, roof: 'gable', wall: 0x8f2f28, roofC: 0x4a4a52, door: 0xf2efe6, floors: 0, seed: 4 }, false); v.box(13, 18, 0, 19, 19, 8, (x, y, z) => (x === 13 || x === 18 || z === 7 || x - 13 === z || 18 - x === z) ? 0xf2efe6 : 0x7a2822); return v; });
def('mailbox', { N: 16, col: 1, knock: true }, () => { const v = new Vox(3, 4, 8); v.box(1, 1, 0, 2, 2, 5, 0x6b4a30); v.box(0, 0, 5, 3, 4, 8, 0xe0b548); return v; });
def('moose', { N: 32, col: 4 }, () => vQuad({ L: 10, W: 4, leg: 6, h: 11, neck: 3, lean: 0.7, body: 0x5a4030, legC: 0x8a7460, headL: 4, headH: 3, extra: (v, x0, y0, hx, hz) => { v.box(hx, y0 - 1, hz + 3, hx + 2, y0 + 5, hz + 4, 0xc9b28a); v.set(hx, y0 - 1, hz + 4, 0xc9b28a); v.set(hx, y0 + 4, hz + 4, 0xc9b28a); } }));
def('dock', { N: 48, shadow: false }, () => { const v = new Vox(26, 8, 3); v.box(0, 0, 1, 26, 8, 2, (x) => x % 3 === 0 ? 0x7a5a3c : 0x93704a); for (const x of [1, 12, 24]) for (const y of [0, 7]) v.box(x, y, 0, x + 1, y + 1, 3, 0x5a4030); return v; });
def('boat', { N: 48, shadow: false }, () => { const v = new Vox(14, 6, 3); v.box(1, 0, 0, 13, 6, 2, 0xe8e4d8); v.cut(2, 1, 1, 12, 5, 2); v.box(0, 2, 0, 1, 4, 2, 0xe8e4d8); v.box(13, 1, 0, 14, 5, 2, 0xe8e4d8); v.box(5, 0, 1, 6, 6, 2, 0x93704a); v.paint((x, y, z, c, top, side) => side && !top ? 0x2f74c0 : null); return v; });

// ----- Italy -----
for (let i = 0; i < 2; i++) def('cypress' + i, { N: 12, col: 2, grain: 0.06 }, () => { const h = 28 + i * 7, v = new Vox(9, 9, h + 1); v.cyl(4.5, 4.5, 0, 3, 1.1, 0x5a4030); v.ell(4.5, 4.5, h / 2 + 1.5, 3.2 + i * 0.4, 3.2 + i * 0.4, h / 2 - 1, leaf(0x1f3f2a, 0x2a5234, 0x38683f, 60 + i)); return v; });
for (let i = 0; i < 2; i++) def('olive' + i, { N: 24, col: 2, grain: 0.06 }, () => vBroad({ r: 6 + i, h: 13 + i * 2, cr: 4, tr: 1.6, trunk: 0x6a5a48, c: [0x66785a, 0x84956f, 0xa3b28a], seed: 62 + i, blobs: 5 }));
def('stonepine', { N: 24, col: 2, grain: 0.05 }, () => { const v = new Vox(26, 26, 30); v.cyl(13, 13, 0, 22, 1.5, 0x7a5238); v.ell(13, 13, 24, 11, 11, 4, leaf(0x2c5a34, 0x3a7040, 0x4d8a4a, 64)); v.ell(10, 15, 25.5, 6, 6, 3, leaf(0x3a7040, 0x4d8a4a, 0x5f9c52, 65)); return v; });
def('poplar', { N: 12, col: 2, grain: 0.06 }, () => { const v = new Vox(11, 11, 36); v.cyl(5.5, 5.5, 0, 8, 1.2, 0x8a7a66); v.ell(5.5, 5.5, 21, 4, 4, 14, leaf(0x4d7a34, 0x659640, 0x86b450, 66)); return v; });
def('vine', { N: 48, col: 0 }, () => { const v = new Vox(18, 3, 6); for (const x of [0, 9, 17]) v.box(x, 1, 0, x + 1, 2, 6, 0x7a6a56); v.box(0, 0, 2, 18, 3, 5, (x, y, z) => hashf(x, y, z) < 0.78 ? (hashf(x, z, 3) < 0.3 ? 0x7da542 : 0x5c8a38) : (hashf(x, z, 8) < 0.5 ? 0x5a3a6a : -1)); return v; });
def('villa', { N: 96, col: [14, 10], night: true }, (n) => vHouse({ w: 26, d: 18, wallH: 12, roof: 'hip', pitch: 0.5, wall: 0xe6c27a, roofC: 0xb8562e, tiles: 1, door: 0x5a3a26, shutter: 0x3f6a4a, chimney: 1, chimC: 0xcfa466, seed: 7 }, n));
def('villa_pink', { N: 96, col: [11, 9], night: true }, (n) => vHouse({ w: 20, d: 16, wallH: 12, roof: 'hip', pitch: 0.5, wall: 0xe0a58a, roofC: 0xa84a2a, tiles: 1, door: 0x3f6a4a, shutter: 0x3f6a4a, seed: 8 }, n));
def('farm_it', { N: 96, col: [15, 8], night: true }, (n) => vHouse({ w: 28, d: 14, wallH: 7, roof: 'gable', wall: 0xcdb48a, brick: 1, roofC: 0xb8562e, tiles: 1, door: 0x5a3a26, seed: 9 }, n));
def('church', { N: 96, col: [14, 8], night: true }, (n) => {
  const v = vHouse({ w: 26, d: 14, wallH: 11, roof: 'gable', wall: 0xe8dcc0, roofC: 0xb8562e, tiles: 1, door: 0x5a3a26, seed: 10, floors: 1 }, n);
  const t = new Vox(28, 16, 34);
  for (let i = 0; i < v.c.length; i++) if (v.f[i]) { const x = i % v.sx, y = Math.floor(i / v.sx) % v.sy, z = Math.floor(i / (v.sx * v.sy)); t.set(x, y, z, v.c[i], v.f[i]); }
  t.box(1, 4, 0, 9, 12, 26, (x, y, z) => (z > 19 && z < 24 && (x === 1 || x === 8 || y === 4 || y === 11) && ((x + y) % 4 > 1)) ? 0x2c2c33 : 0xe8dcc0);
  for (let k = 0; k < 5; k++) t.box(1 + k, 4 + k, 26 + k, 9 - k, 12 - k, 27 + k, 0xb8562e);
  t.set(5, 8, 31, 0xe8c85a); t.set(5, 8, 32, 0xe8c85a); t.set(4, 8, 32, 0xe8c85a); t.set(6, 8, 32, 0xe8c85a); t.set(5, 8, 33, 0xe8c85a);
  return t;
});
def('fountain', { N: 1, col: 6 }, () => { const v = new Vox(14, 14, 9); v.cyl(7, 7, 0, 3, 6.5, 0xb5ae9f); v.cyl(7, 7, 2, 3, 5.3, 0x4f9fcf); v.cyl(7, 7, 0, 7, 1.3, 0xc9c2b2); v.cyl(7, 7, 6, 7, 2.6, 0xc9c2b2); v.set(7, 7, 7, 0xbfe4f5, 2); v.set(6, 6, 7, 0xbfe4f5, 2); return v; });
def('scooter', { N: 32, col: 2, knock: true }, () => { const v = new Vox(10, 3, 7); v.box(0, 1, 0, 3, 2, 3, 0x16161b); v.box(7, 1, 0, 10, 2, 3, 0x16161b); v.box(1, 0, 2, 8, 3, 4, 0x8fd0c4); v.box(1, 0, 4, 5, 3, 5, 0x3a3a42); v.box(7, 1, 3, 8, 2, 7, 0x8fd0c4); v.box(7, 0, 6, 8, 3, 7, 0x3a3a42); return v; });
def('haystack', { N: 1, col: 5 }, () => { const v = new Vox(12, 12, 9); v.cyl(6, 6, 0, 9, t => 5.5 - t * t * 2.5, speck([[0xd9b451, 5], [0xc49a3a, 3], [0xecd27a, 2]], 3)); return v; });

// ----- Kenya -----
for (let i = 0; i < 3; i++) def('acacia' + i, { N: 24, col: 2, grain: 0.06 }, () => vAcacia({ r: 10 + i * 2, h: 15 + i * 3, c: [0x4f6a2c, 0x6a8a38, 0x8aa648], seed: 70 + i }));
def('baobab', { N: 24, col: 5, grain: 0.05 }, () => {
  const v = new Vox(26, 26, 30), tk = speck([[0x8a7868, 4], [0x9c8a78, 3], [0x76655a, 2]], 3), rnd = mulberry32(8);
  v.cyl(13, 13, 0, 18, t => 5 - t * 1.2 + (t < 0.15 ? 1 : 0), tk);
  for (let i = 0; i < 7; i++) { const a = i / 7 * TAU + rnd() * 0.4, d = 7 + rnd() * 3; v.line(13, 13, 17, 13 + Math.cos(a) * d, 13 + Math.sin(a) * d, 22 + rnd() * 4, 0x8a7868); v.ell(13 + Math.cos(a) * d, 13 + Math.sin(a) * d, 24 + rnd() * 3, 3, 3, 1.8, leaf(0x5a7a34, 0x76963f, 0x92b04c, i)); }
  return v;
});
const REDROCK = [0x9a4f32, 0xb5633c, 0xcf7c4a];
for (let i = 0; i < 3; i++) def('redrock' + i, { N: 32, col: 3.5 + i * 2, grain: 0.05 }, () => vRock({ r: 4 + i * 2.5, h: 3 + i * 2.5, c: REDROCK, seed: 80 + i }));
def('kopje', { N: 48, col: 12, grain: 0.05 }, () => { const v = new Vox(34, 34, 20), col = speck([[0x9a6a4a, 4], [0xb58058, 4], [0xcf9a6a, 2]], 4), rnd = mulberry32(5); for (let i = 0; i < 9; i++) { const a = rnd() * TAU, d = rnd() * 8, r = 5 + rnd() * 5; v.ell(17 + Math.cos(a) * d, 17 + Math.sin(a) * d, i < 4 ? 0 : 6 + rnd() * 4, r, r * 0.9, 5 + rnd() * 6, col); } return v; });
def('termite', { N: 1, col: 3 }, () => { const v = new Vox(10, 10, 13); v.cyl(5, 5, 0, 12, t => 4 - t * 3.2, speck([[0xa85a38, 4], [0xbd6c44, 3]], 2)); v.cyl(3, 6, 0, 7, t => 2.2 - t * 1.6, 0xa85a38); return v; });
def('drybush', { N: 16, grain: 0.08 }, () => vBush({ r: 4, h: 4, c: [0x8a7a3c, 0xa8964a, 0xc4b060], seed: 6 }));
def('savgrass', { N: 16, outline: 'soft', shadow: false }, () => vGrass({ h: 6, n: 12, spread: 3, c: [0xc9b060, 0xa89648], seed: 2 }));
for (let i = 0; i < 2; i++) def('hut' + i, { N: 1, col: 7 + i, night: true }, (n) => { const r = 7 + i, S = r * 2 + 4, v = new Vox(S, S, 16); v.cyl(S / 2, S / 2, 0, 6, r - 1, (x, y, z) => (Math.abs(x - S / 2) < 1.5 && y > S / 2 && z < 5) ? (n ? 0xffd77a : 0x3a2a1e) : (hashf(x, y, z) < 0.2 ? 0xa86a44 : 0xb97a50)); v.cyl(S / 2, S / 2, 6, 15, t => r + 1.5 - t * (r + 1), speck([[0xb39a5a, 4], [0xc9b06a, 3], [0x9a8248, 2]], 9)); return v; });
def('zebra', { N: 32, col: 3.5 }, () => vQuad({ L: 9, W: 4, leg: 4, h: 8, neck: 4, lean: 0.4, body: 0xf0ede4, headL: 3, pattern: (x, y, z) => (x + (z >> 1)) % 2 ? 0x1f1f24 : 0xf0ede4, head: 0x2a2a30 }));
def('giraffe', { N: 32, col: 3.5 }, () => vQuad({ L: 9, W: 4, leg: 8, h: 13, neck: 12, lean: 0.35, body: 0xd9a84a, headL: 3, pattern: (x, y, z) => hashf(x >> 1, z >> 1, y) < 0.45 ? 0x8a5a2c : 0xd9a84a, legC: 0xe6c88a }));
def('wildebeest', { N: 32, col: 3.5 }, () => vQuad({ L: 9, W: 4, leg: 4, h: 8, neck: 2, lean: 0.6, body: 0x4f463e, legC: 0x2c2723, head: 0x1f1c1a, headL: 3, headH: 3, pattern: (x, y, z) => z >= 7 && x < 6 ? 0x3a332d : (x > 6 && (x & 1) ? 0x2c2723 : 0x4f463e), extra: (v, x0, y0, hx, hz) => { v.set(hx + 1, y0, hz + 3, 0xd8ceb8); v.set(hx + 1, y0 + 3, hz + 3, 0xd8ceb8); v.box(hx + 1, y0 + 1, hz - 2, hx + 2, y0 + 3, hz, 0xc8beaa); } }));
def('gazelle', { N: 32, col: 2.5 }, () => vQuad({ L: 7, W: 3, leg: 4, h: 7, neck: 3, lean: 0.4, body: 0xc98f4a, legC: 0xe8d2a6, headL: 2, pattern: (x, y, z) => z === 4 ? 0xf2e8d4 : z === 5 ? 0x3a2a1c : 0xc98f4a, extra: (v, x0, y0, hx, hz) => { v.set(hx, y0, hz + 2, 0x2a2420); v.set(hx, y0 + 2, hz + 2, 0x2a2420); v.set(hx, y0, hz + 3, 0x2a2420); v.set(hx, y0 + 2, hz + 3, 0x2a2420); v.box(x0, y0, 5, x0 + 1, y0 + 3, 7, 0xf2e8d4); } }));
def('rhino', { N: 32, col: 6 }, () => vQuad({ L: 12, W: 6, leg: 3, h: 9, neck: 1, body: 0x8f897c, legC: 0x7a7468, headL: 5, headH: 4, extra: (v, x0, y0, hx, hz) => { v.box(hx + 4, y0 + 2, hz + 4, hx + 5, y0 + 4, hz + 7, 0xe6dcc0); v.box(hx + 2, y0 + 2, hz + 4, hx + 3, y0 + 4, hz + 5, 0xe6dcc0); v.set(hx, y0 + 1, hz + 4, 0x7a7468); v.set(hx, y0 + 4, hz + 4, 0x7a7468); } }));
def('buffalo', { N: 32, col: 4.5 }, () => vQuad({ L: 10, W: 5, leg: 4, h: 9, neck: 1, body: 0x2e2a28, legC: 0x211e1c, headL: 3, headH: 3, extra: (v, x0, y0, hx, hz) => { v.box(hx + 1, y0 - 1, hz + 3, hx + 2, y0 + 6, hz + 4, 0xb8ae98); v.set(hx + 1, y0 - 1, hz + 4, 0xd8ceb8); v.set(hx + 1, y0 + 5, hz + 4, 0xd8ceb8); } }));
def('ostrich', { N: 32, col: 2.5 }, () => vQuad({ L: 4, W: 3, leg: 6, h: 10, neck: 7, lean: 0.3, body: 0x1f1f24, legC: 0xe6b8a8, neckC: 0xe6b8a8, head: 0xe6b8a8, headL: 2, headH: 1, extra: (v, x0, y0) => { v.box(x0, y0, 7, x0 + 1, y0 + 3, 9, 0xf0ede4); } }));
def('flamingo', { N: 32, col: 0, shadow: false }, () => vQuad({ L: 3, W: 2, leg: 5, h: 8, neck: 5, lean: 0.35, body: 0xf08aa0, legC: 0xf8b4c0, neckC: 0xf6a2b4, head: 0xf8c0cc, headL: 2, headH: 1, extra: (v, x0, y0, hx, hz) => { v.set(hx + 2, y0, hz, 0x2a2420); } }));
def('goat', { N: 32, col: 2.5 }, () => vQuad({ L: 6, W: 3, leg: 3, h: 6, neck: 2, lean: 0.5, body: 0xe2d8c4, legC: 0x6a5a48, headL: 2, pattern: (x, y, z) => hashf(x >> 1, z >> 1, 5) < 0.3 ? 0x7a5a3c : 0xe2d8c4, extra: (v, x0, y0, hx, hz) => { v.set(hx, y0, hz + 2, 0x4a4038); v.set(hx, y0 + 2, hz + 2, 0x4a4038); } }));
def('sika', { N: 32, col: 2.5 }, () => vQuad({ L: 8, W: 3, leg: 4, h: 8, neck: 3, lean: 0.45, body: 0xa8683a, legC: 0x8a5630, headL: 2, pattern: (x, y, z) => z >= 6 && hashf(x, z, 3) < 0.3 ? 0xf2e8d4 : 0xa8683a, extra: (v, x0, y0, hx, hz) => { v.box(x0, y0, 5, x0 + 1, y0 + 3, 7, 0xf2e8d4); v.set(hx, y0, hz + 2, 0xd8ceb8); v.set(hx, y0 + 2, hz + 2, 0xd8ceb8); } }));
def('campfire', { N: 1, col: 2, shadow: false }, () => { const v = new Vox(6, 6, 5); v.cyl(3, 3, 0, 1, 2.8, (x, y) => (x + y) & 1 ? 0x6a6a70 : 0x8a8a90); v.box(2, 2, 1, 4, 4, 2, 0x4a2f1c); v.box(2, 2, 2, 4, 4, 3, 0xf06a1e); v.set(3, 3, 3, 0xffd23f); v.set(2, 2, 3, 0xf6a02c); return v; });
def('jeep', { N: 48, col: [9, 5] }, () => { const v = new Vox(18, 10, 10); v.box(0, 1, 2, 18, 9, 6, 0x6a7a44); v.box(5, 1, 6, 14, 9, 7, 0x586838); for (const x of [5, 13]) for (const y of [1, 8]) v.box(x, y, 6, x + 1, y + 1, 10, 0x3a3a40); v.box(5, 1, 9, 14, 9, 10, 0xd8ceb0); for (const x of [2, 13]) for (const y of [0, 8]) v.box(x, y, 0, x + 4, y + 2, 4, 0x1b1b20); v.box(17, 2, 3, 18, 8, 5, 0xe6e2d6); v.box(0, 3, 3, 1, 7, 7, 0x1b1b20); return v; });
def('elephant', { N: 32, col: 7 }, () => vQuad({ L: 14, W: 8, leg: 5, h: 13, neck: 1, body: 0x7a7a80, headL: 5, headH: 6, extra: (v, x0, y0, hx, hz) => { v.box(hx + 4, y0 + 3, 2, hx + 6, y0 + 5, hz + 3, 0x6c6c72); v.box(hx + 1, y0 - 1, hz + 1, hx + 3, y0 + 1, hz + 6, 0x6c6c72); v.box(hx + 1, y0 + 7, hz + 1, hx + 3, y0 + 9, hz + 6, 0x6c6c72); v.set(hx + 5, y0 + 2, hz, 0xf0ede4); v.set(hx + 5, y0 + 5, hz, 0xf0ede4); } }));
def('stall', { N: 48, col: [8, 5] }, () => { const v = new Vox(18, 12, 12); for (const [x, y] of [[0, 0], [17, 0], [0, 11], [17, 11]]) v.box(x, y, 0, x + 1, y + 1, 9, 0x7a5a3c); v.box(0, 0, 9, 18, 12, 10, (x) => (x >> 1) % 2 ? 0xd9483b : 0xf2c230); v.box(1, 6, 0, 17, 11, 4, 0x93704a); for (let x = 2; x < 16; x += 2) v.set(x, 8, 4, [0xd9483b, 0xf2c230, 0x3fa66b, 0xf08a2c][(x >> 1) % 4]); return v; });
def('thorn', { N: 48, col: [8, 2] }, () => { const v = new Vox(16, 4, 5); v.box(0, 0, 0, 16, 4, 4, (x, y, z) => hashf(x, y, z) < 0.7 ? (hashf(x, z, 1) < 0.5 ? 0x7a6a48 : 0x93805a) : -1); return v; });

// ----- Sweden -----
const SN_G = [0x1c3f3a, 0x265247, 0x346b58];
for (let i = 0; i < 3; i++) def('snowspruce' + i, { N: 16, col: 2.2, grain: 0.05 }, () => vConifer({ r: 5 + i, h: 26 + i * 5, th: 3, tiers: 5 + i, c: SN_G, seed: 90 + i, snow: 0.62 }));
def('snowpine', { N: 16, col: 2.2, grain: 0.05 }, () => vConifer({ r: 7, h: 26, th: 8, tiers: 3, c: SN_G, seed: 94, snow: 0.7 }));
for (let i = 0; i < 2; i++) def('barebirch' + i, { N: 24, col: 1.5, outline: 'soft' }, () => vBare({ h: 20 + i * 4, seed: 95 + i, birch: 1, snow: 0.3 }));
for (let i = 0; i < 3; i++) def('snowrock' + i, { N: 32, col: 3.5 + i * 1.5 }, () => vRock({ r: 4 + i * 2, h: 3 + i * 1.5, c: [0x6a7078, 0x808690, 0x9aa0aa], seed: 97 + i, snow: 0.85 }));
def('cottage_snow', { N: 96, col: [13, 9], night: true }, (n) => vHouse({ w: 24, d: 16, wallH: 8, roof: 'gable', wall: 0xa8342c, trim: 0xf2efe6, band: 1, roofC: 0x3a3a42, door: 0xf2efe6, chimney: 1, seed: 11, snow: 0.92 }, n));
def('cottage_blue', { N: 96, col: [10, 8], night: true }, (n) => vHouse({ w: 18, d: 14, wallH: 8, roof: 'gable', wall: 0x4a6a8a, trim: 0xf2efe6, band: 1, roofC: 0x3a3a42, door: 0xf2efe6, chimney: 1, seed: 12, snow: 0.92 }, n));
def('snowman', { N: 16, col: 3, knock: true }, () => { const v = new Vox(8, 8, 13); v.ell(4, 4, 3, 3.6, 3.6, 3.2, 0xf4f8fc); v.ell(4, 4, 7.5, 2.7, 2.7, 2.4, 0xf4f8fc); v.ell(4, 4, 10.8, 1.9, 1.9, 1.8, 0xf4f8fc); v.set(4, 6, 11, 0xf08a2c); v.set(3, 5, 11, 0x1b1b20); v.set(5, 5, 11, 0x1b1b20); v.box(2, 2, 12, 6, 6, 13, 0x1b1b20); v.box(3, 3, 12, 5, 5, 13, 0x2a2a30); v.set(4, 6, 8, 0x1b1b20); v.set(4, 6, 6, 0x1b1b20); return v; });
def('reindeer', { N: 32, col: 3.5 }, () => vQuad({ L: 8, W: 4, leg: 4, h: 8, neck: 3, lean: 0.5, body: 0x8a7460, legC: 0x5a4a3c, headL: 3, extra: (v, x0, y0, hx, hz) => { for (const y of [y0 - 1, y0 + 3]) { v.set(hx, y, hz + 2, 0xd9c8a8); v.set(hx, y, hz + 3, 0xd9c8a8); v.set(hx - 1, y, hz + 4, 0xd9c8a8); v.set(hx + 1, y, hz + 4, 0xd9c8a8); } v.box(x0, y0, 5, x0 + 1, y0 + 3, 8, 0xf0ede4); } }));
def('icehut', { N: 48, col: [5, 5] }, () => vHouse({ w: 9, d: 9, wallH: 7, roof: 'gable', wall: 0xd98a2c, roofC: 0x3a3a42, door: 0x5a3a26, floors: 0, snow: 0.9 }, false));
def('snowpole', { N: 1, col: 1, knock: true, shadow: false }, () => { const v = new Vox(4, 4, 12); v.box(1, 1, 0, 3, 3, 12, (x, y, z) => z > 8 ? 0x1b1b20 : (z > 5 ? 0xf6c62c : 0xf06a1e)); return v; });
def('woodpile', { N: 48, col: [7, 4] }, () => { const v = new Vox(14, 7, 8); v.box(0, 1, 0, 14, 6, 6, (x, y, z) => hashf(x, z, 4) < 0.35 ? 0xd9b98a : 0x7c5838); v.box(0, 0, 6, 14, 7, 7, 0xf4f8fc); v.box(1, 1, 7, 13, 6, 8, 0xf4f8fc); return v; });
def('snowdrift', { N: 24, outline: 'soft', shadow: false }, () => { const v = new Vox(16, 12, 5); v.ell(8, 6, 0, 7.5, 5.5, 4, (x, y, z) => hashf(x, y, 3) < 0.2 ? 0xdfeaf6 : 0xf7fbff); return v; });

// ----- Wales -----
for (let i = 0; i < 3; i++) def('oak' + i, { N: 24, col: 2.4, grain: 0.06 }, () => vBroad({ r: 9 + i * 2, h: 20 + i * 3, cr: 7 + i, tr: 1.8, c: [0x2f5a2c, 0x41763a, 0x5a9244], seed: 100 + i, blobs: 5 }));
for (let i = 0; i < 2; i++) def('sitka' + i, { N: 16, col: 2.2, grain: 0.06 }, () => vConifer({ r: 5 + i, h: 30 + i * 5, th: 4, tiers: 6, c: [0x14362c, 0x1c4636, 0x275a42], seed: 104 + i }));
def('gorse', { N: 16, grain: 0.06 }, () => vBush({ r: 5, h: 5, c: [0x35603a, 0x457a40, 0x4f8a45], seed: 14, flower: 0xf2c230 }));
def('fern', { N: 16, outline: 'soft', shadow: false }, () => vGrass({ h: 5, n: 14, spread: 4, c: [0x4f8a3a, 0x6aa648], seed: 5 }));
def('heather', { N: 16, grain: 0.06, shadow: false }, () => vBush({ r: 4, h: 3, c: [0x5a4a5a, 0x6a5068, 0x4f6a4a], seed: 15, flower: 0xa868b8 }));
def('sheep_a', { N: 32, col: 2.5, knock: true }, () => vQuad({ L: 6, W: 4, leg: 2, h: 6, neck: 1, body: 0xf0ede4, legC: 0x2a2a30, head: 0x2a2a30, headL: 2, headH: 2 }));
def('sheep_b', { N: 32, col: 2.5, knock: true }, () => vQuad({ L: 6, W: 4, leg: 2, h: 6, neck: 0, body: 0xe6e2d6, legC: 0x2a2a30, head: 0x2a2a30, headL: 2, headH: 2 }));
def('cottage_stone', { N: 96, col: [13, 8], night: true }, (n) => vHouse({ w: 24, d: 14, wallH: 8, roof: 'gable', wall: 0xa39d90, brick: 1, roofC: 0x4a5560, door: 0x8a2a2a, chimney: 1, chimC: 0x8a857a, seed: 13 }, n));
def('cottage_white', { N: 96, col: [11, 8], night: true }, (n) => vHouse({ w: 20, d: 14, wallH: 8, roof: 'gable', wall: 0xeeeade, roofC: 0x4a5560, door: 0x2f5a8a, chimney: 1, chimC: 0x8a857a, seed: 14 }, n));
def('chapel', { N: 96, col: [9, 12], night: true }, (n) => vHouse({ w: 16, d: 22, wallH: 12, roof: 'hip', wall: 0x8f8a80, brick: 1, roofC: 0x4a5560, door: 0x5a3a26, seed: 15, floors: 1 }, n));
def('phonebox', { N: 32, col: 2.5 }, () => { const v = new Vox(6, 6, 14); v.box(0, 0, 0, 6, 6, 13, (x, y, z) => (z > 2 && z < 11 && ((x > 0 && x < 5) || (y > 0 && y < 5))) ? 0x4a5a6a : 0xc4302b); v.box(1, 1, 13, 5, 5, 14, 0xc4302b); return v; });
def('castle', { N: 96, col: [13, 13] }, () => {
  const st = speck([[0x7c7a74, 4], [0x8f8d86, 4], [0x6a6862, 2]], 6), v = new Vox(28, 28, 34);
  v.box(1, 1, 0, 27, 27, 22, st); v.cut(4, 4, 18, 24, 24, 22);
  for (let x = 1; x < 27; x++) for (let y = 1; y < 27; y++) if ((x === 1 || x === 26 || y === 1 || y === 26) && ((x + y) % 4 < 2)) v.set(x, y, 22, st);
  v.cyl(6, 6, 0, 30, 5, st); for (let a = 0; a < 8; a++) v.set(6 + Math.cos(a / 8 * TAU) * 4.4, 6 + Math.sin(a / 8 * TAU) * 4.4, 30, st);
  v.cut(18, 20, 10, 28, 28, 23); v.cut(22, 14, 15, 28, 28, 23); // ruined corner
  v.paint((x, y, z, c, top, side) => side && !top && z > 5 && z < 9 && (x + y) % 9 === 0 ? 0x1b1b20 : (top && hashf(x, y, 3) < 0.12 ? 0x5a7a3a : null));
  return v;
});
def('gate', { N: 48, col: [8, 1], knock: true }, () => { const v = new Vox(16, 1, 7); v.box(0, 0, 0, 1, 1, 7, 0x6b4a30); v.box(15, 0, 0, 16, 1, 7, 0x6b4a30); for (const z of [1, 3, 5]) v.box(1, 0, z, 15, 1, z + 1, 0x8a8f96); v.line(1, 0, 1, 14, 0, 5, 0x8a8f96); return v; });
def('turbine', { N: 48, col: 2 }, () => { const v = new Vox(30, 5, 40); v.cyl(15, 2.5, 0, 34, t => 1.8 - t * 0.7, 0xeeeeee); v.box(13, 1, 33, 18, 4, 36, 0xe2e2e2); for (let k = 0; k < 13; k++) { v.set(15 + k, 0, 35 + Math.round(k * 0.3), 0xf5f5f5); v.set(15 - k, 0, 35 + Math.round(k * 0.3), 0xf5f5f5); v.set(15, 0, 34 - k, 0xf5f5f5); } return v; });

// ----- Morocco -----
for (let i = 0; i < 3; i++) def('palm' + i, { N: 24, col: 1.8 }, () => vPalm({ h: 18 + i * 5, seed: 110 + i, dates: i === 1 }));
const SANDST = [0xb88350, 0xcf9a62, 0xe2b47a];
for (let i = 0; i < 3; i++) def('sandrock' + i, { N: 32, col: 3.5 + i * 2, grain: 0.05 }, () => vRock({ r: 4 + i * 2.5, h: 3 + i * 2, c: SANDST, seed: 113 + i }));
def('mesa', { N: 48, col: 13, grain: 0.04 }, () => { const v = new Vox(34, 30, 20); const c = (x, y, z) => (z % 5 === 2) ? 0xa86a44 : (hashf(x, y, z) < 0.3 ? 0xcf9a62 : 0xc48c58); v.ell(17, 15, 0, 15, 13, 9, c); v.box(7, 6, 0, 27, 24, 17, c); v.ell(17, 15, 14, 11, 9, 4, c); v.cut(6, 5, 12, 10, 12, 20); v.cut(24, 18, 9, 28, 25, 20); return v; });
def('dunegrass', { N: 16, outline: 'soft', shadow: false }, () => vGrass({ h: 5, n: 10, spread: 3, c: [0x9aa058, 0xb5b46a], seed: 7 }));
def('agave', { N: 16, col: 2 }, () => vGrass({ h: 6, n: 12, spread: 4, c: [0x5f9a8a, 0x4a8274], seed: 8 }));
def('kasbah', { N: 96, col: [13, 10], night: true }, (n) => vHouse({ w: 24, d: 18, wallH: 13, roof: 'flat', cren: 1, wall: 0xc98d5c, roofC: 0xb07a4c, door: 0x2f6f7a, glass: 0x3a2a22, seed: 16 }, n));
def('kasbah_small', { N: 96, col: [9, 8], night: true }, (n) => vHouse({ w: 16, d: 14, wallH: 8, roof: 'flat', wall: 0xd9a070, roofC: 0xc08a5a, door: 0x2f6f7a, glass: 0x3a2a22, seed: 17 }, n));
def('kasbah_white', { N: 96, col: [10, 8], night: true }, (n) => vHouse({ w: 18, d: 14, wallH: 9, roof: 'flat', wall: 0xf0e6d2, roofC: 0xdccfb6, door: 0x2456a9, glass: 0x3a2a22, seed: 18 }, n));
def('ktower', { N: 96, col: [7, 7], night: true }, (n) => { const v = vHouse({ w: 12, d: 12, wallH: 24, roof: 'flat', cren: 1, wall: 0xbd8050, roofC: 0xa87044, door: 0x3a2a22, glass: 0x3a2a22, floors: 4, seed: 19 }, n); v.paint((x, y, z, c, top, side) => side && !top && z > 19 && z < 23 && (x + y + z) % 2 === 0 ? 0xa86a40 : null); return v; });
def('minaret', { N: 48, col: [4, 4] }, () => { const v = new Vox(10, 10, 40); v.box(1, 1, 0, 9, 9, 28, (x, y, z) => (z > 20 && z < 25 && (x + y) % 3 === 0) ? 0x2f8a7a : 0xe8dcc0); v.box(0, 0, 28, 10, 10, 29, 0xe8dcc0); v.box(3, 3, 29, 7, 7, 34, 0xe8dcc0); v.ell(5, 5, 35, 2.6, 2.6, 2.6, 0x2f8a7a); v.set(5, 5, 38, 0xe8c85a); v.set(5, 5, 39, 0xe8c85a); return v; });
def('tent', { N: 48, col: [9, 6] }, () => { const v = new Vox(22, 14, 10); for (let k = 0; k < 7; k++) v.box(k, k, k, 22 - k, 14 - k, k + 1, (x, y) => (x >> 1) % 3 === 0 ? 0x8a2f2a : (x >> 1) % 3 === 1 ? 0x2a2a30 : 0xd9c8a0); v.cut(8, 12, 0, 14, 14, 4); return v; });
def('camel', { N: 32, col: 4 }, () => vQuad({ L: 10, W: 4, leg: 6, h: 10, neck: 6, lean: 0.5, body: 0xc9a066, headL: 3, extra: (v, x0, y0) => { v.box(x0 + 3, y0, 10, x0 + 7, y0 + 3, 12, 0xc9a066); v.box(x0 + 4, y0, 12, x0 + 6, y0 + 3, 13, 0xb88a52); v.box(x0 + 3, y0 - 1, 8, x0 + 7, y0 + 4, 10, 0xb8342c); } }));
def('well', { N: 1, col: 4 }, () => { const v = new Vox(10, 10, 12); v.cyl(5, 5, 0, 4, 4.5, speck([[0xb5a58a, 3], [0xc9b99c, 3]], 3)); v.cyl(5, 5, 3, 4, 3.2, 0x2a4a6a); v.box(1, 4, 4, 2, 6, 11, 0x6b4a30); v.box(8, 4, 4, 9, 6, 11, 0x6b4a30); v.box(1, 4, 10, 9, 6, 11, 0x6b4a30); return v; });
def('pots', { N: 16, col: 2.5, knock: true }, () => { const v = new Vox(8, 8, 6); v.ell(2.5, 2.5, 2, 2.2, 2.2, 2.4, 0xb8562e); v.ell(5.5, 4.5, 1.5, 1.8, 1.8, 2, 0x2f6f7a); v.ell(3, 6, 1.2, 1.4, 1.4, 1.6, 0xd9a84a); return v; });

// ----- Japan -----
for (let i = 0; i < 3; i++) def('sakura' + i, { N: 24, col: 2.2, grain: 0.05 }, () => vBroad({ r: 8 + i * 2, h: 17 + i * 3, cr: 6 + i, tr: 1.5, trunk: 0x4a3a32, c: [0xe890b0, 0xf5b5cc, 0xfde0ea], seed: 120 + i, blobs: 5 }));
for (let i = 0; i < 2; i++) def('maple' + i, { N: 24, col: 2.2, grain: 0.06 }, () => vBroad({ r: 8 + i, h: 18 + i * 3, cr: 6, tr: 1.5, trunk: 0x4a3a32, c: i ? [0xc8502a, 0xe2762e, 0xf2a53a] : [0xa82a2a, 0xcf3f30, 0xe8683a], seed: 124 + i, blobs: 5 }));
for (let i = 0; i < 2; i++) def('cedar' + i, { N: 16, col: 2.4, grain: 0.06 }, () => vConifer({ r: 5 + i, h: 34 + i * 6, th: 10, tiers: 5, c: [0x1f4032, 0x2a5540, 0x386a4c], seed: 127 + i, trunk: 0x6a3f2c }));
def('bamboo', { N: 24, col: 3, grain: 0.05 }, () => { const v = new Vox(14, 14, 28), rnd = mulberry32(9); for (let i = 0; i < 9; i++) { const x = 2 + rnd() * 10, y = 2 + rnd() * 10, h = 18 + rnd() * 9, lx = (rnd() - 0.5) * 3, ly = (rnd() - 0.5) * 3; for (let z = 0; z < h; z++) v.set(x + lx * z / h, y + ly * z / h, z, z % 5 === 4 ? 0x5a8a3a : 0x86b84a); v.ell(x + lx, y + ly, h, 2.2, 2.2, 2.2, leaf(0x5a9a3a, 0x7ab648, 0x9ad25a, i)); } return v; });
def('torii', { N: 96, col: 0 }, () => { const v = new Vox(4, 30, 26), R = 0xd0382c; for (const y of [3, 25]) { v.cyl(2, y + 0.5, 0, 22, 1.3, R); v.cyl(2, y + 0.5, 0, 2, 1.8, 0x2a2a30); } v.box(1, 1, 17, 3, 29, 19, R); v.box(0, 0, 21, 4, 30, 23, R); v.box(0, 0, 23, 4, 30, 24, 0x2a2a30); v.box(1, 14, 19, 3, 16, 21, R); return v; });
export function vJpHouse(o, n) {
  return vHouse({ w: o.w, d: o.d, wallH: o.h, roof: 'hip', pitch: 0.5, wall: o.wall || 0xe6dcc6, timber: 0x4a3a2e, roofC: o.roofC || 0x3d4a58, tiles: 1, door: 0x4a3a2e, glass: 0xf2ead6, seed: o.seed }, n);
}
def('minka', { N: 96, col: [14, 9], night: true }, (n) => vJpHouse({ w: 26, d: 16, h: 8, seed: 21 }, n));
def('minka_small', { N: 96, col: [10, 8], night: true }, (n) => vJpHouse({ w: 18, d: 14, h: 7, seed: 22, roofC: 0x55606e }, n));
def('shop_jp', { N: 96, col: [9, 8], night: true }, (n) => { const v = vHouse({ w: 16, d: 14, wallH: 12, roof: 'flat', wall: 0xd8d4c8, roofC: 0x8a8a8e, door: 0x2f5a8a, seed: 23 }, n); v.box(1, 15, 6, 17, 16, 8, (x) => (x >> 1) % 2 ? 0xd0382c : 0xf5f1e6, 3); return v; });
def('pagoda', { N: 96, col: [9, 9], night: true }, (n) => {
  const v = new Vox(26, 26, 40), R = 0xc4382c, RF = 0x3d4a58;
  for (let f = 0; f < 3; f++) {
    const z = f * 11, ins = 5 + f * 2;
    v.box(ins, ins, z, 26 - ins, 26 - ins, z + 8, (x, y, zz) => ((x + y) % 4 === 0 && zz - z > 2 && zz - z < 6) ? (n ? 0xffd77a : 0xf2ead6) : R);
    for (let k = 0; k < 4; k++) { const e = ins - 4 + k * 1.6; v.box(Math.round(e), Math.round(e), z + 8 + k, Math.round(26 - e), Math.round(26 - e), z + 9 + k, (x, y, zz) => (x + y + zz) % 3 === 0 ? shadeCol(RF, 0.86) : RF); }
  }
  v.box(12, 12, 33, 14, 14, 40, 0xe8c85a);
  return v;
});
def('lantern', { N: 16, col: 2, night: true }, (n) => { const v = new Vox(7, 7, 12), S = 0x9a968c; v.box(2, 2, 0, 5, 5, 1, S); v.box(3, 3, 1, 4, 4, 6, S); v.box(1, 1, 6, 6, 6, 7, S); v.box(2, 2, 7, 5, 5, 9, (x, y) => (x === 3 || y === 3) ? (n ? 0xffd77a : 0x3a3a42) : S, n ? 2 : 1); v.box(0, 0, 9, 7, 7, 10, S); v.box(2, 2, 10, 5, 5, 11, S); v.set(3, 3, 11, S); return v; });
def('vending', { N: 32, col: [3, 2.5], night: true }, (n) => { const v = new Vox(7, 5, 12); v.box(0, 0, 0, 7, 5, 12, (x, y, z) => (y === 4 && z > 4 && z < 11 && x > 0 && x < 6) ? (z % 2 ? [0xd0382c, 0x2f74c0, 0xf2c230, 0x3fa66b, 0xf08a2c][x - 1] : 0xf5f5f5) : (z < 1 ? 0x3a3a42 : 0xd9e4ee), n ? 2 : 1); if (n) v.paint((x, y, z, c, top) => (y !== 4 || top) ? shadeCol(c, 0.55) : null); return v; });
def('keitruck', { N: 48, col: [10, 5.5] }, () => { const v = new Vox(20, 11, 11), W = 0xf0ede4; v.box(0, 0, 1, 20, 11, 5, W); v.box(13, 0, 5, 20, 11, 10, W); v.cut(19, 0, 8, 20, 11, 10); v.box(0, 0, 5, 13, 1, 6, W); v.box(0, 10, 5, 13, 11, 6, W); v.box(0, 0, 5, 1, 11, 6, W); v.paint((x, y, z, c, top, side) => { if (z === 1) return 0x2b2b33; if (x >= 15 && z >= 6 && z <= 8 && side) return 0x2c3d57; return null; }); for (const wx of [2, 14]) for (const y of [0, 10]) v.box(wx, y, 0, wx + 4, y + 1, 3, 0x16161b); v.box(3, 2, 5, 9, 9, 7, 0x93704a); return v; });
def('sign_jp', { N: 32, col: 1.5, knock: true }, () => { const v = new Vox(9, 2, 18); v.box(4, 0, 0, 5, 2, 11, 0xd8d8de); v.box(0, 0, 10, 9, 2, 18, (x, y, z) => (x === 0 || x === 8 || z === 10 || z === 17) ? 0xf5f5f5 : ((x === 4 && z > 11 && z < 16) || (z === 14 && x > 2 && x < 7) ? 0xf5f5f5 : 0x2456a9), 3); return v; });
def('pole_jp', { N: 24, col: 1.3 }, () => { const v = new Vox(12, 4, 32); v.box(5, 1, 0, 7, 3, 32, 0x6a6660); v.box(0, 1, 27, 12, 3, 28, 0x6a6660); v.box(2, 1, 23, 10, 3, 24, 0x6a6660); v.box(4, 0, 18, 8, 4, 22, 0x8a8a90); return v; });
def('nobori', { N: 32, col: 1, knock: true }, () => { const v = new Vox(2, 5, 20); v.box(0, 0, 0, 1, 1, 20, 0x3a3a42); v.box(0, 1, 6, 1, 5, 19, (x, y, z) => (z % 4 === 0) ? 0xf5f5f5 : 0xd0382c, 3); return v; });
def('rock_jp', { N: 32, col: 4, grain: 0.05 }, () => vRock({ r: 5, h: 4, c: [0x6a6a66, 0x80807a, 0x96968e], seed: 130, moss: 0.4 }));
def('bush_jp', { N: 16, grain: 0.06 }, () => vBush({ r: 4, h: 4, c: [0x2f6a38, 0x3f8443, 0x5a9e4a], seed: 131, flower: 0xf5b5cc }));
def('trophy', { N: 96, shadow: false }, () => { const v = new Vox(14, 14, 22), G = 0xe8c040, D = 0xb8902a; v.box(3, 3, 0, 11, 11, 3, 0x3a2a22); v.cyl(7, 7, 3, 8, 1.5, D); v.cyl(7, 7, 8, 18, t => 2.5 + t * 3.5, (x, y, z) => hashf(x, y, z) < 0.2 ? 0xfff0a0 : G); v.cyl(7, 7, 17, 18, 5, 0x8a6a1a); for (let z = 11; z < 17; z++) { v.set(0 + (z < 13 || z > 15 ? 1 : 0), 7, z, G); v.set(13 - (z < 13 || z > 15 ? 1 : 0), 7, z, G); } return v; });
