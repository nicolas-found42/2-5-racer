'use strict';
// Terrain painters: pure functions that compute pixel colors for ground chunks.
// Each painter takes a context object with the precomputed values it needs and
// returns a color integer, or null when the pixel keeps its current color.
// Water painters return { col, wet } instead; col may be null.

import { hash2, vnoise, shadeCol } from './util.js';
import { STEP } from './tracks.js';
import { ROADS } from './countries.js';

// ---------- Road surface painters ----------

function paintWoodDeck(ctx) {
  const { s, ad, half, hv, seed } = ctx;
  const wc = ROADS.wood.c, pl = Math.floor(s);
  let col = (pl % 5 === 0) ? wc[0] : wc[1 + (hash2(Math.floor(pl / 5), 0, seed) % 3)];
  if (ad > half - 3) col = wc[0]; else if (hv < 14) col = shadeCol(col, 0.88);
  return col;
}

function paintTarmac(ctx) {
  const { wx, wy, hp, ad, half, au, s, seed, th } = ctx;
  const c = ROADS.tarmac.c;
  const hv = hp & 255;
  let col = hv < 22 ? c[0] : hv < 44 ? c[2] : hv < 49 ? c[3] : c[1];
  if (vnoise(wx / 40, wy / 40, seed + 12) > 0.66) col = shadeCol(col, 0.9);
  if (Math.abs(au - half * 0.45) < 3.2 && ((hp >> 8) & 3) === 0) col = c[0];
  if (ad > half - 3.4 && ad < half - 1.4 && ((hp >> 10) & 15) > 0) col = ROADS.tarmac.line;
  if (au < 0.95 && (s % 26) < 13 && ((hp >> 10) & 15) > 1) col = th.field === 'rice' ? 0xe0b040 : ROADS.tarmac.line;
  return col;
}

function paintCobble(ctx) {
  const { wx, wy, seed } = ctx;
  const c = ROADS.cobble.c, ox = (wy >> 2) & 1 ? 2 : 0;
  return (((wx + ox) & 3) === 0 || (wy & 3) === 0) ? c[0] : c[1 + hash2((wx + ox) >> 2, wy >> 2, seed) % 3];
}

function paintIce(ctx) {
  const { wx, wy, dth, ad, half, seed, iceC } = ctx;
  const iv = vnoise(wx / 30, wy / 30, seed + 6);
  let col = iceC[(0.6 + iv * 3 + dth) | 0];
  if (((wx * 3 + wy * 5 + (hash2(wx >> 5, wy >> 5, seed) & 31)) % 37) === 0) col = 0xeef7fc;
  if (ad > half - 3) col = 0xf4f8fc;
  return col;
}

function paintLooseSurface(ctx) {
  const { wx, wy, hp, dth, ad, half, au, edge, key, seed, roadCol } = ctx;
  const c = roadCol(key);
  const hv = hp & 255;
  let ri = 2 + dth * 0.9;
  const rut = Math.abs(au - half * 0.42);
  if (rut < half * 0.13) ri -= 1.0; else if (au < half * 0.15) ri += 0.8;
  if (edge > -4.5) ri -= 0.9;
  if (hv < 16) ri -= 1; else if (hv < 30) ri += 1;
  let col = c[ri < 0 ? 0 : ri > 3 ? 3 : ri | 0];
  if (key === 'mud') {
    const pv = vnoise(wx / 13, wy / 13, seed + 7);
    if (pv > 0.7 + dth * 0.04) col = ((hp >> 9) & 31) === 0 ? 0x9aa6ae : pv > 0.76 ? 0x2c2620 : 0x3a3026;
  } else if (key === 'snow') {
    if (rut < half * 0.1 && (hv & 3) === 0) col = 0x9fb4cc;
    if (hv > 250) col = 0xffffff;
  } else if (key === 'gravel' || key === 'dirt') {
    if (((hp >> 8) & 255) < 5) col = 0x5a544c;
  }
  return col;
}

export const ROAD_PAINTERS = {
  wood: paintWoodDeck,
  tarmac: paintTarmac,
  cobble: paintCobble,
  ice: paintIce,
  // Loose surfaces share a common painter with per-key variations
  gravel: paintLooseSurface,
  dirt: paintLooseSurface,
  sand: paintLooseSurface,
  snow: paintLooseSurface,
  mud: paintLooseSurface,
};

// bridge decks paint wood; any other surface key falls back to the loose painter
export function roadPainter(key, deck) {
  if (deck) return paintWoodDeck;
  return ROAD_PAINTERS[key] || paintLooseSurface;
}

// ---------- Road edge/shoulder painters ----------

function paintTarmacEdge(ctx) {
  const { hp, dth, sedge, q, tr, ti, kerbs, key } = ctx;
  if (kerbs && key === 'tarmac' && Math.abs(tr.k[ti]) > 1 / 90 && sedge < 5.5)
    return ((q.fi * STEP / 7) | 0) & 1 ? 0xd9372e : 0xf0ede4;
  if (sedge < 3 + dth * 3) return (hp & 3) ? 0x8f8a72 : 0xa39d84;
  return null;
}

function paintSnowEdge(ctx) {
  const { edge } = ctx;
  return edge < 5 ? (edge > 3.2 ? 0xb9cbe0 : 0xffffff) : null;
}

function paintLooseEdge(ctx) {
  const { edge, dth, hp, key, roadCol } = ctx;
  if (key === 'ice') return null;
  const c = roadCol(key);
  if (edge / 7 < 0.5 + dth * 1.3) return c[(hp & 3) === 0 ? 1 : 0];
  return null;
}

export function paintRoadEdge(ctx) {
  const { key } = ctx;
  if (key === 'tarmac' || key === 'cobble') return paintTarmacEdge(ctx);
  if (key === 'snow') return paintSnowEdge(ctx);
  return paintLooseEdge(ctx);
}

// ---------- Tuft painters ----------

const PETAL_COLS = [0xf2e24a, 0xf4f4f4, 0xe86a6a];
const petalCol = (hp) => PETAL_COLS[hp >> 12 & 1 ? 0 : (hp >> 13 & 1) + 1];

// the blade pattern shared by grass and petal tufts
function grassBlades(ctx) {
  const { wx, wy, zone, th, tc0, tc1, seed } = ctx;
  const hc = hash2(wx >> 3, wy >> 3, seed + 9);
  let col = null;
  if ((hc & 7) < 5) {
    const dx = (wx & 7) - (((hc >> 3) & 3) + 1), dy = (wy & 7) - (((hc >> 5) & 3) + 2);
    if ((dy === 0 && (dx === 0 || dx === 2)) || (dy === -1 && dx === 1)) col = zone === 1 ? th.floor[3] : tc0;
    else if (dy === 1 && dx === 1) col = tc1;
  }
  return col;
}

function paintGrassTuft(ctx) {
  const { hp, zone } = ctx;
  let col = grassBlades(ctx);
  // meadow flowers: zone-2 patches get a sparse petal-color scatter on grass too
  if (zone === 2 && (hp & 1023) < 5) col = petalCol(hp);
  return col;
}

function paintPetalTuft(ctx) {
  const { hp, zone, tc0 } = ctx;
  let col = grassBlades(ctx);
  if ((hp & 255) < 4) col = tc0;
  else if (zone === 2 && (hp & 1023) < 5) col = petalCol(hp);
  return col;
}

function paintSnowTuft(ctx) {
  const { hp, tc1 } = ctx;
  if ((hp & 255) < 3) return 0xffffff;
  if (((hp >> 8) & 255) < 3) return tc1;
  return null;
}

function paintRippleTuft(ctx) {
  const { wx, wy, hp, zone, ptv, tc0, tc1 } = ctx;
  if (zone === 0) {
    const v = ((wy + Math.sin(wx * 0.06 + ptv * 24) * 3.5 + ptv * 90) % 8 + 8) % 8;
    if (v < 1) return tc1;
    if (v < 2 && (hp & 1)) return tc0;
  } else if ((hp & 255) < 10) return 0x8a6444;
  else if (((hp >> 8) & 255) < 8) return 0xe4c090;
  return null;
}

export const TUFT_PAINTERS = {
  grass: paintGrassTuft,
  petal: paintPetalTuft,
  snow: paintSnowTuft,
  ripple: paintRippleTuft,
};

// ---------- Field painters ----------

function paintVineField(ctx) {
  const { wx, wy, hp, seed } = ctx;
  const hc = hash2(wx >> 8, wy >> 8, seed + 5), an = (hc & 3) * 0.6 + 0.2;
  const v = ((wx * Math.cos(an) + wy * Math.sin(an)) % 9 + 9) % 9;
  if (v < 3.2) return (hp & 3) === 0 ? 0x86a842 : (hp & 12) === 0 ? 0x4c7230 : 0x5f8a38;
  return null;
}

function paintRiceField(ctx) {
  const { wx, wy, hp } = ctx;
  const ux = ((wx % 46) + 46) % 46, uy = ((wy % 34) + 34) % 34;
  if (ux > 2 && uy > 2) return (hp & 15) < 3 ? 0x7fba58 : ((hp >> 4) & 31) === 0 ? 0xcfe6ee : 0x6fa0a8;
  return 0x6a7a3a;
}

export const FIELD_PAINTERS = {
  vine: paintVineField,
  rice: paintRiceField,
};

// ---------- Water painters ----------

export function paintLake(ctx) {
  const { wx, wy, hp, dth, l, frozen, th, seed, iceC } = ctx;
  if (l <= -0.014) return null;
  if (l > 0) {
    if (frozen) {
      const iv = vnoise(wx / 34, wy / 34, seed + 6);
      let col = iceC[(1 + iv * 2.4 + dth) | 0];
      if (vnoise(wx / 20, wy / 20, seed + 8) > 0.7 - dth * 0.1) col = 0xf0f6fc;
      else if (((wx * 3 + wy * 7 + (hash2(wx >> 5, wy >> 5, seed) & 31)) % 41) === 0) col = 0xe8f4fb;
      return { col, wet: 2 };
    }
    let col = l < 0.0016 ? 0xeaf4f8 : l < 0.010 + dth * 0.004 ? th.water[2] : l < 0.026 + dth * 0.008 ? th.water[1] : th.water[0];
    if (l > 0.004 && ((wx + wy * 3 + ((hash2(wx >> 4, wy >> 4, seed + 2) & 7))) % 19) === 0 && (hp & 3) === 0) col = shadeCol(col, 1.25);
    return { col, wet: 2 };
  }
  // Shoreline
  const col = l > -0.006 + dth * 0.004 ? th.shore[1] : (((hp & 7) < 4) ? th.shore[0] : null);
  return { col, wet: 0 };
}

export function paintGorgeRiver(ctx) {
  const { wx, wy, hp, dth, riv, th, seed } = ctx;
  const cl = th.cliff || th.ground2, jag = riv + (vnoise(wx / 7, wy / 7, seed + 21) - 0.5) * 6;
  if (riv > 0) {
    if (jag < 3) return { col: cl[3], wet: 2 };
    if (jag < 47) {
      const band = (jag / 4.7) | 0;
      let col = shadeCol(cl[band & 1], 1 - band * 0.058);
      if ((hp & 7) === 0) col = shadeCol(col, 0.84);
      return { col, wet: 2 };
    }
    if (jag < 49.5) return { col: shadeCol(cl[0], 0.38), wet: 2 };
    let col = jag < 52 ? th.water[2] : th.water[1];
    if (((wx * 2 + wy + (hash2(wx >> 4, wy >> 4, seed + 2) & 7)) % 13) === 0) col = 0xe4f0f4;
    return { col, wet: 2 };
  }
  if (riv > -4 + dth * 2) return { col: (hp & 3) ? cl[2] : cl[3], wet: 0 };
  return null;
}

export function paintNormalRiver(ctx) {
  const { wx, wy, hp, dth, riv, th, seed } = ctx;
  if (riv > 0) {
    let col = riv < 2.5 ? 0xe4f0f4 : riv < 8 + dth * 3 ? th.water[2] : riv < 15 + dth * 4 ? th.water[1] : th.water[0];
    if (riv > 3 && ((wx * 2 + wy + (hash2(wx >> 4, wy >> 4, seed + 2) & 7)) % 17) === 0 && (hp & 3) === 0) col = shadeCol(col, 1.25);
    return { col, wet: 2 };
  }
  if (riv > -3.5 + dth * 2) return { col: th.shore[1], wet: 0 };
  if ((hp & 3) < 2) return { col: th.shore[0], wet: 0 };
  return null;
}
