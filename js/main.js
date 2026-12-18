import { TAU, lerp, angDiff } from './util.js';
import { G, V, cam, P, debris } from './state.js';
import { bakeModel } from './stack.js';
import { buildWorld } from './world.js';
import { DT } from './sim.js';
import { stepStreet, inBay, roam, startRace } from './street.js';
import { resizeView, updateCam, renderFrame, carEffects, spawnP, stepParticles, stepDebris } from './render.js';
import { Audio2 } from './audio.js';
import { UI } from './ui.js';
import { Save } from './career.js';

export const FX = {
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
    Audio2.crash(Math.min(1, imp / 180)); UI.haptic(40);
  },
  beep: n => Audio2.beep(n),
  split: () => Audio2.chime(),
  finish: () => Audio2.finish(),
};

export async function drive(event, location, title = false) {
  G.state = 'loading';
  UI.loading(true);
  const run = event ? startRace(G.W, Save.d, event) : roam(G.W, Save.d, location);
  await Promise.all([run.car, ...run.rivals].map(c => c.model.asset.ready));
  G.run = run;
  P.n = G.acc = debris.length = cam.shake = 0;
  G.state = title ? 'attract' : 'race';
  G.last = performance.now();
  updateCam(run, .016, true);
  UI.loading(false);
  UI.show(title ? 'title' : '');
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
    UI.readInput(inp);
    stepStreet(run, inp, FX);
    if (run.state === 'done') return UI.finish(run);
    const bay = !run.event && inBay(car0);
    if (bay) return UI.enter(bay);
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
  if (!G.W || !G.run) { UI.hud(G, dt); return; }
  if (G.state === 'race') stepGame(dt);
  if (G.state === 'attract') {
    cam.ang = -.55 + .15 * Math.sin(now / 5200);
    cam.x = G.run.car.x;
    cam.y = G.run.car.y;
  }
  renderFrame(G, dt);
  UI.hud(G, dt);
}

export function boot() {
  V.cv = document.getElementById('game');
  const rs = () => { const r = V.cv.parentElement.getBoundingClientRect(); resizeView(Math.max(200, r.width), Math.max(200, r.height), Math.min(3, window.devicePixelRatio || 1)); };
  window.addEventListener('resize', rs); rs();
  if (window.ResizeObserver) new ResizeObserver(rs).observe(V.cv.parentElement);
  UI.boot();
  UI.loading(true);
  const world = buildWorld();
  for (const m of world.models) bakeModel(m, m.Nang);
  G.W = world;
  drive(null, undefined, true);
  requestAnimationFrame(frame);
}
// Conditional entry points based on URL hash
if (location.hash.startsWith('#gallery')) {
  import('./gallery.js').then(m => m.runGallery());
} else {
  boot();
}

window.__dbg = { G, V, cam, tick(dt) {
  if (G.state === 'race') stepGame(dt);
  renderFrame(G, dt);
  UI.hud(G, dt);
} };
