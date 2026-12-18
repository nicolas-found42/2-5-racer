
// ---------- game loop ----------
import { TAU, clamp, lerp, sign, angDiff, smooth, cssCol, makeCanvas, fmtTime, hashf, mulberry32 } from './util.js';
import { G, V, cam, P, debris, wx } from './state.js';
import { SURFS, SURF, STEP, buildTrack } from './tracks.js';
import { COUNTRIES, STAGES, STAGE_BY_ID, TOD } from './countries.js';
import { CARS, CAR_BY_ID, STARTER_CAR, ATTRACT_CAR, carModel } from './cars.js';
import { PARS } from './pars.js';
import { getModel, MODEL_DEFS } from './models.js';
import { bakeModel, drawBaked, drawStackLive, drawStackShadowLive, SQ, SH_DX, SH_DY } from './stack.js';
import { buildWorld, CS, chunkKey, getChunk, stampGround, trimChunks, surfaceAt, riverAt, lakeAt } from './world.js';
import { makeCar, placeCar, stepCar, collideCar, makeRun, resetCar, stepRun, softenSteer, gripAtSpeed, botDrive, botTime, packGhost, unpackGhost, DT, GRAV, BOTP } from './sim.js';
import { resizeView, updateCam, camMatrix, renderFrame, carEffects, spawnP, stepParticles, stepDebris, initWeather, drawWeather, dustCol } from './render.js';
import { Audio2 } from './audio.js';
import { UI } from './ui.js';
import { Save, nextStage, bankRun } from './career.js';
import { loadVoicePack } from './voice.js';


const hasUI = true; // UI is always imported in the module graph

export const FX = {
  land(car, v) { cam.shake = Math.min(1, cam.shake + v / 260); const col = dustCol(G.W, car.surf); for (let k = 0; k < 10; k++) { const a = Math.random() * TAU; spawnP(0, car.x + Math.cos(a) * 8, car.y + Math.sin(a) * 8, 1, Math.cos(a) * 50 + car.vx * 0.2, Math.sin(a) * 50 + car.vy * 0.2, 6, 0.6, 3, 8, col); } Audio2.thud(Math.min(1, v / 160)); if (G.run.car === car && hasUI) UI.haptic(20); },
  jump(car) { Audio2.whoosh(); },
  splash(car, big) { for (let k = 0; k < 26; k++) { const a = Math.random() * TAU, s = 30 + Math.random() * 90; spawnP(1, car.x, car.y, 2, Math.cos(a) * s, Math.sin(a) * s, 80 + Math.random() * 120, 0.7, Math.random() < 0.4 ? 2 : 1, 0, Math.random() < 0.5 ? '#eaf4fa' : cssCol(G.W.theme.water[2])); } Audio2.splash(); },
  knock(run, o, car) {
    const W = run.W, m = W.models[W.om[o]];
    bakeModel(m, m.Nang);
    const a = Math.random() * TAU;
    debris.push({ m, x: W.ox[o], y: W.oy[o], z: 1, vx: car.vx * 0.9 + Math.cos(a) * 40, vy: car.vy * 0.9 + Math.sin(a) * 40, vz: 90 + Math.random() * 80, rot: W.orot[o], w: (Math.random() - 0.5) * 14, life: 2.2 });
    if (debris.length > 24) debris.shift();
    Audio2.knock(); cam.shake = Math.min(1, cam.shake + 0.15);
  },
  crash(car, imp, x, y, mi) {
    cam.shake = Math.min(1, cam.shake + imp / 200);
    const m = mi >= 0 ? G.W.models[mi] : null, leafy = m && /pine|spruce|birch|oak|sitka|cedar|sakura|maple|olive|cypress|acacia|palm|bush|hedge|poplar|bamboo/.test(m.name);
    for (let k = 0; k < 8; k++) { const a = Math.random() * TAU, s = 30 + Math.random() * 70; spawnP(1, x, y, 4 + Math.random() * 8, Math.cos(a) * s, Math.sin(a) * s, 60 + Math.random() * 60, 0.7, 1, 0, leafy ? (m.name.startsWith('sakura') ? '#f5b5cc' : m.name.startsWith('snow') ? '#ffffff' : '#4f8a45') : (k % 2 ? '#f6c62c' : '#d8d8d8')); }
    Audio2.crash(Math.min(1, imp / 180)); if (hasUI) UI.haptic(40);
  },
  beep(n) { if (G.attract) return; Audio2.beep(n); if (hasUI) UI.count(n); },
  split(run, i) { if (G.attract) return; Audio2.chime(); if (hasUI) UI.split(run, i); },
  finish(run) { if (G.attract) return; Audio2.finish(); if (hasUI) UI.finish(run); },
  msg(t) { if (hasUI && !G.attract) UI.toast(t); },
};

export function loadStage(stageId, carId, paint, opts) {
  opts = opts || {};
  const token = ++G.loadToken;
  G.state = 'loading';
  const stage = STAGE_BY_ID[stageId];
  return new Promise((resolve) => {
    const prog = (p, t) => { if (hasUI && !opts.quiet) UI.loading(p, t); };
    prog(0.02, 'Laying out the stage');
    const player = carModel(carId, paint);
    const ghost = opts.ghost && carModel(opts.ghost.car || carId, opts.ghost.paint || 0);
    setTimeout(async () => {
      if (token !== G.loadToken) return;
      const W = buildWorld(stage);
      // Parked models are baked only once. Include them in the same load as the racers.
      await Promise.all([player.asset.ready, ghost?.asset.ready, ...W.models.map(m => m.asset?.ready)]);
      let mi = 0;
      const bakeSome = () => {
        if (token !== G.loadToken) return;
        const t0 = performance.now();
        while (mi < W.models.length && performance.now() - t0 < 14) { const m = W.models[mi++]; bakeModel(m, m.Nang); }
        prog(0.15 + 0.6 * mi / W.models.length, 'Stacking the scenery');
        if (mi < W.models.length) return setTimeout(bakeSome, 0);
        // free the previous world
        if (G.W && G.W !== W) for (const ch of G.W.chunks.values()) ch.cv.width = 0;
        G.W = W; G.run = makeRun(W, carId, paint, opts.mode);
        G.attract = !!opts.attract;
        P.n = 0; debris.length = 0; G.acc = 0;
        initWeather(stage.weather);
        updateCam(G.run, 0.016, true);
        // ground around the start
        const car = G.run.car; let k = 0; const list = [];
        for (let cy = -4; cy <= 4; cy++) for (let cx = -4; cx <= 4; cx++) list.push([Math.floor(car.x / CS) + cx, Math.floor(car.y / CS) + cy]);
        list.sort((a, b) => Math.hypot(a[0] * CS - car.x, a[1] * CS - car.y) - Math.hypot(b[0] * CS - car.x, b[1] * CS - car.y));
        const gen = () => {
          if (token !== G.loadToken) return;
          const t1 = performance.now();
          while (k < list.length && performance.now() - t1 < 14) { getChunk(W, list[k][0], list[k][1], true); k++; }
          prog(0.75 + 0.25 * k / list.length, 'Painting the ground');
          if (k < list.length) return setTimeout(gen, 0);
          G.ghost = null; G.ghostRec = null;
          if (opts.ghost) { const rec = unpackGhost(opts.ghost.data); if (rec) { G.ghostRec = rec; G.ghost = { x: rec[0] / 2, y: rec[1] / 2, a: rec[2] / 100, model: ghost }; } }
          G.state = opts.attract ? 'attract' : 'race';
          resolve(W);
        };
        gen();
      };
      bakeSome();
    }, 30);
  });
}

export function stepGame(dt) {
  const run = G.run;
  G.time += dt;
  G.acc += Math.min(dt, 0.1);
  const inp = G.input, car0 = run.car;
  // the physics runs in fixed steps; the picture shows a blend of the last two steps so it never stutters against the screen's own rhythm
  if (car0._lerp) { if (car0.x === car0._lx && car0.y === car0._ly) { car0.x = car0._rx; car0.y = car0._ry; car0.a = car0._ra; } car0._lerp = false; } // untouched since the last picture: put the true position back (a reset in between keeps its own)
  while (G.acc >= DT) {
    G.acc -= DT;
    car0._px = car0.x; car0._py = car0.y; car0._pa = car0.a;
    if (G.attract || G.auto) botDrive(run, G.auto || 0.8, inp); else if (hasUI) { UI.readInput(inp); softenSteer(run, inp); }
    if (G.attract && run.state === 'count') run.count = Math.min(run.count, 0.5);
    stepRun(run, inp, FX);
    if (G.attract && run.state === 'done' && run.doneT > 2.5) { G.run = makeRun(G.W, run.car.spec.id, 0); debris.length = 0; return; }
  }
  if (G.ghostRec && run.state !== 'count') {
    const f = (run.t * 10), i = Math.floor(f) * 3, r = G.ghostRec;
    if (i + 5 < r.length) { const t = f - Math.floor(f); G.ghost.x = lerp(r[i], r[i + 3], t) / 2; G.ghost.y = lerp(r[i + 1], r[i + 4], t) / 2; G.ghost.a = r[i + 2] / 100 + angDiff(r[i + 5] / 100, r[i + 2] / 100) * t; }
  }
  if (G.run === run && car0._px != null) {
    const al = G.acc / DT, jump = Math.hypot(car0.x - car0._px, car0.y - car0._py) > 20;
    if (!jump) { car0._rx = car0.x; car0._ry = car0.y; car0._ra = car0.a; car0._lerp = true; car0.x = lerp(car0._px, car0.x, al); car0.y = lerp(car0._py, car0.y, al); car0.a = car0._pa + angDiff(car0.a, car0._pa) * al; car0._lx = car0.x; car0._ly = car0.y; }
  }
  carEffects(G, dt);
  stepParticles(dt); stepDebris(dt);
  updateCam(run, dt, false);
  Audio2.update(run, dt, G);
}

export function frame(now) {
  requestAnimationFrame(frame);
  if (G.film) return; // the trailer tool draws each picture itself (test/film.js)
  const dt = Math.min(0.1, (now - G.last) / 1000 || 0.016); G.last = now;
  G.fps += (1 / Math.max(dt, 0.001) - G.fps) * 0.05;
  if (!G.W || !G.run) { if (hasUI) UI.hud(G, dt); return; }
  if (G.state === 'race' || G.state === 'attract') stepGame(dt);
  // a slow phone drops the shadow pass by itself
  if (G.state === 'race' && V.quality > 0) { G.slowT = G.fps < 38 ? (G.slowT || 0) + dt : 0; if (G.slowT > 4) { V.quality = 0; G.slowT = 0; } }
  renderFrame(G, dt);
  if (hasUI) UI.hud(G, dt);
}

export function boot() {
  V.cv = document.getElementById('game');
  const rs = () => { const r = V.cv.parentElement.getBoundingClientRect(); resizeView(Math.max(200, r.width), Math.max(200, r.height), Math.min(3, window.devicePixelRatio || 1)); };
  window.addEventListener('resize', rs); rs();
  if (window.ResizeObserver) new ResizeObserver(rs).observe(V.cv.parentElement);
  if (hasUI) UI.boot();
  requestAnimationFrame(frame);
}
// Conditional entry points based on URL hash
if (location.hash.startsWith('#gallery')) {
  import('./gallery.js').then(m => m.runGallery());
} else {
  boot();
  // Cover art is loaded on demand
  if (location.hash.startsWith('#cover') || navigator.webdriver) {
    import('./cover.js');
  }
}

// hooks for the test scripts
window.__dbg = {
  G,
  tick(dt) { if (G.W && G.run) { if (G.state === 'race' || G.state === 'attract') stepGame(dt); renderFrame(G, dt); } if (hasUI) UI.hud(G, dt); }, load: (s, c, p, o) => loadStage(s, c || STARTER_CAR, p || 0, o),
  sim(sec, bot) { const run = G.run, inp = G.input; const n = Math.round(sec * 120); for (let i = 0; i < n; i++) { if (bot !== false) botDrive(run, bot || 0.9, inp); if (run.state === 'count') run.count = 0; stepRun(run, inp, FX); if (i % 2 === 0) { carEffects(G, 1 / 60); stepParticles(1 / 60); stepDebris(1 / 60); updateCam(run, 1 / 60, false); } } },
  // a clumsy player: on/off steering and pedals, late reactions, for difficulty checks
  digital(stageId, carId, skill, lag) {
    const run = makeRun(buildWorld(STAGE_BY_ID[stageId]), carId || STARTER_CAR, 0), b = { steer: 0, thr: 0, brk: 0, hb: false }, inp = { steer: 0, thr: 0, brk: 0, hb: false }, q = [];
    let n = 0, stuck = 0; run.botLag = lag / 120;
    while (run.state !== 'done' && n < 120 * 300) {
      botDrive(run, skill, b); const dith = 0.12 + 0.88 * Math.abs(((n / 18) % 1) * 2 - 1); q.push([Math.abs(b.steer) > dith ? sign(b.steer) : 0, b.brk > 0.3 ? 1 : 0]); // taps at about 7 a second
      const o = q.length > lag ? q.shift() : [0, 0];
      inp.steer = o[0]; inp.brk = o[1]; inp.thr = o[1] ? 0 : 1; inp.hb = false; softenSteer(run, inp);
      stepRun(run, inp, null); n++;
      if (run.state === 'run' && run.car.speed < 4) { if (++stuck > 360) { resetCar(run, 0); stuck = 0; } } else stuck = 0;
    }
    return { t: run.finishT, par: PARS[stageId], ratio: +(run.finishT / PARS[stageId]).toFixed(2), hits: run.hits, resets: run.resets, done: run.state === 'done' };
  },
  botTime, botDrive, stepRun, STAGES, CARS, cam, V,
  prof: { render: () => renderFrame(G, 0.016), step: () => { for (let i = 0; i < 2; i++) stepRun(G.run, G.input, FX); }, hud: () => UI.hud(G, 0.016) },
};
