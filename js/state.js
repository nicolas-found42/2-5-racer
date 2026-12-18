'use strict';
// Shared mutable state across modules. Imported by any module that needs
// access to the game loop state, view/camera, particles, or weather.

export const G = {
  state: 'boot', W: null, run: null, ghost: null, ghostRec: null,
  time: 0, attract: false, acc: 0, last: 0, chunkBudget: 2,
  loadToken: 0, input: { steer: 0, thr: 0, brk: 0, hb: false }, fps: 60,
  film: false, auto: 0, slowT: 0,
};

export const V = {
  cv: null, ctx: null, W: 320, H: 480, k: 2, ay: 0,
  sh: null, shx: null, lt: null, ltx: null, playerSprite: null,
  frame: 0, quality: 1, portrait: false, scale: 1, zoomH: 0,
};

export const cam = {
  x: 0, y: 0, ang: -Math.PI / 2, lx: 0, ly: 0, shake: 0, sx: 0, sy: 0,
  fixed: false, tight: false, a: 1, b: 0, c: 0, d: 1, e: 0, f: 0,
  cs: 1, sn: 0, phi: 0, dir: null, fx: 0, fy: 0,
};

// Particle system
export const PMAX = 420;
export const P = {
  n: 0,
  x: new Float32Array(PMAX), y: new Float32Array(PMAX), z: new Float32Array(PMAX),
  vx: new Float32Array(PMAX), vy: new Float32Array(PMAX), vz: new Float32Array(PMAX),
  life: new Float32Array(PMAX), max: new Float32Array(PMAX),
  size: new Float32Array(PMAX), grow: new Float32Array(PMAX),
  col: new Array(PMAX), kind: new Uint8Array(PMAX),
};

// Debris from knocked props
export const debris = [];

// Weather particles
export const wx = {
  n: 0, kind: '',
  x: new Float32Array(160), y: new Float32Array(160), s: new Float32Array(160),
};

// Shared scratch objects for query results (avoids allocations in hot loops)
export const _tq = { i: -1, fi: 0, d: 0, ad: 1e9 };
export const _sq = { i: -1, fi: 0, d: 0, ad: 1e9, half: 0, on: false, edge: 0, water: 0, surf: 0, shoulder: false };
export const _S = { fi: 0, d: 0, ad: 0, i: 0, half: 0, on: false, edge: 0, water: 0, surf: 0, shoulder: false };
export const _bp = { x: 0, y: 0, a: 0 };
