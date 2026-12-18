// Exports the data the C# port shares with the browser game, so both read the same numbers.
//   csharp/src/Racer.Core/Assets/catalog.json    car stats and mesh dimensions
//   csharp/src/Racer.Core/Assets/scenery.bin     voxel grids for the city's props and buildings
//   csharp/tests/Racer.Tests/Golden/*.json       reference traces the C# tests compare against
// Run from the repo root: node tools/export_csharp_data.mjs
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

// buildWorld() turns voxel models into canvases. Only the placement lists matter here, so stub the DOM.
const fakeCtx = { createImageData: (w, h) => ({ data: new Uint8ClampedArray(w * h * 4) }), putImageData() {} };
globalThis.document = { createElement: () => ({ width: 0, height: 0, getContext: () => fakeCtx }) };

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const assets = join(root, 'csharp/src/Racer.Core/Assets'), golden = join(root, 'csharp/tests/Racer.Tests/Golden');
mkdirSync(assets, { recursive: true }); mkdirSync(golden, { recursive: true });
const js = f => import(join(root, 'js', f));
const { CAR_SPECS } = await js('cars_catalog.js');
const { IMPORTED_CARS, CAR_DENSITY } = await js('cars_data.js');
const { STARTER_CAR, ATTRACT_CAR } = await js('cars.js');
const { buildWorld } = await js('world.js');
const { MODEL_DEFS } = await js('models.js');
const { defaultSave } = await js('career.js');
const street = await js('street.js');
const { stepStreet, roam, startRace } = street;

// ---- catalog ----
const cars = CAR_SPECS.map(s => ({ ...s, ...IMPORTED_CARS[s.id] }));
writeFileSync(join(assets, 'catalog.json'), JSON.stringify({ density: CAR_DENSITY, starter: STARTER_CAR, attract: ATTRACT_CAR, cars }));

// ---- world placement and the voxel models it uses ----
const W = buildWorld();
const names = W.models.map(m => m.name);
const chunks = [];
const u32 = n => { const b = Buffer.alloc(4); b.writeUInt32LE(n); return b; };
const f32 = n => { const b = Buffer.alloc(4); b.writeFloatLE(n); return b; };
const str = s => Buffer.concat([u32(Buffer.byteLength(s)), Buffer.from(s)]);
chunks.push(Buffer.from('VOX1'), u32(names.length));
for (const name of names) {
  const d = MODEL_DEFS[name], v = d.build(!!W.night);
  const col = d.col || 0, box = Array.isArray(col);
  chunks.push(str(name), u32(d.N || 48), u32(box ? 2 : col > 0 ? 1 : 0), f32(box ? col[0] : +col || 0), f32(box ? col[1] : 0),
    u32((d.knock ? 1 : 0) | (d.shadow === false ? 2 : 0) | (d.outline === false ? 4 : d.outline === 'soft' ? 8 : 0)), f32(d.grain || 0),
    u32(v.sx), u32(v.sy), u32(v.sz), Buffer.from(v.c.buffer, v.c.byteOffset, v.c.byteLength), Buffer.from(v.f));
}
writeFileSync(join(assets, 'scenery.bin'), Buffer.concat(chunks));
const arr = a => Array.from(a);
writeFileSync(join(golden, 'world.json'), JSON.stringify({ models: names, on: W.on, GC: W.GC, gx0: W.gx0, gy0: W.gy0, ggw: W.ggw, ggh: W.ggh,
  ox: arr(W.ox), oy: arr(W.oy), orot: arr(W.orot), om: arr(W.om), ofl: arr(W.ofl), or: arr(W.or), ohx: arr(W.ohx), ohy: arr(W.ohy), gstart: arr(W.gstart), gitems: arr(W.gitems) }));

// ---- scripted drives on flat pavement (no scenery), sampled every 10 steps ----
const pavement = { GC: 96, gx0: 0, gy0: 0, ggw: 0, ggh: 0 };
const snap = car => ({ x: car.x, y: car.y, a: car.a, vx: car.vx, vy: car.vy, w: car.w, steer: car.steer, speed: car.speed, vf: car.vf, slip: car.slip, rpm: car.rpm, gear: car.gear, roll: car.roll, pitch: car.pitch });
function drive(run, script, steps) {
  const out = [];
  for (let i = 0; i < steps; i++) {
    stepStreet(run, script(i));
    if (i % 10 === 9) out.push({ i: i + 1, state: run.state, t: run.t, gate: run.gate, car: snap(run.car), rivals: run.rivals.map(r => ({ x: r.x, y: r.y, a: r.a, speed: r.speed, gate: r.gate, finished: !!r.finished })) });
  }
  return out;
}
const scripts = {
  freeroam: i => ({ steer: i > 200 && i < 320 ? 1 : i > 500 && i < 560 ? -1 : 0, thr: i < 700 ? 1 : 0, brk: i >= 700 ? 1 : 0, hb: i > 260 && i < 300 }),
  race: i => ({ steer: Math.sin(i / 90) * 0.6, thr: 1, brk: 0, hb: false }),
};
const data = defaultSave();
const sims = {};
sims.freeroam = drive(roam(pavement, data), scripts.freeroam, 1200);
for (const race of street.races) sims['race' + race.id] = drive(startRace(pavement, data, race), scripts.race, 1800);
writeFileSync(join(golden, 'sim.json'), JSON.stringify(sims));
console.log(`catalog ${cars.length} cars, ${names.length} scenery models, ${W.on} placed objects`);
