'use strict';

// ---------- cars ----------
// Model space: x runs rear (0) to nose (L-1), y across, z up.
const CARS = [
  { id: 'pikku', name: 'Pikku 1300', tag: 'Front-drive hatch. Light, honest, hard to upset.', price: 0,
    L: 26, W: 13, hood: 4, roof: 8, cab0: 1, cab1: 17, rakeF: 1.0, rakeR: 0.4, nose: 2, tail: 0, wr: 3, wf: 18, spoiler: 'lip',
    power: 0.80, top: 0.84, grip: 0.96, steer: 1.04, loose: 0.95, drive: 'fwd',
    paints: [
      { body: 0xf0ede4, acc: 0xe2452b, acc2: 0xf2a33a, style: 'side' },
      { body: 0xf6c42d, acc: 0x1d1d24, style: 'band' },
      { body: 0x3fa66b, acc: 0xf0ede4, style: 'center' },
      { body: 0xd9483b, acc: 0xf0ede4, style: 'split' },
      { body: 0x49b8d8, acc: 0xf6c42d, style: 'side' } ] },
  { id: 'volpe', name: 'Volpe GT', tag: 'Rear-drive coupe. Loves to go sideways.', price: 3500,
    L: 29, W: 13, hood: 4, roof: 7, cab0: 6, cab1: 18, rakeF: 1.3, rakeR: 1.7, nose: 3, tail: 0, wr: 4, wf: 21, spoiler: 'duck',
    power: 0.92, top: 0.93, grip: 0.92, steer: 1.10, loose: 0.9, drive: 'rwd',
    paints: [
      { body: 0xc7352e, acc: 0xf3efe6, style: 'twin' },
      { body: 0xf3efe6, acc: 0x2c5fb8, acc2: 0xc7352e, style: 'center' },
      { body: 0x23262e, acc: 0xe8b43a, style: 'side' },
      { body: 0x2e8f8a, acc: 0xf3efe6, style: 'band' },
      { body: 0xe07b2c, acc: 0x23262e, style: 'twin' } ] },
  { id: 'tundra', name: 'Tundra 4x4', tag: 'Tall, heavy, unstoppable on loose ground.', price: 8000,
    L: 28, W: 14, hood: 5, roof: 10, cab0: 1, cab1: 19, rakeF: 0.6, rakeR: 0.0, nose: 1, tail: 0, wr: 3, wf: 20, spoiler: 'rack', lift: 1,
    power: 0.90, top: 0.86, grip: 1.04, steer: 0.92, loose: 1.16, drive: 'awd',
    paints: [
      { body: 0x5d7a4a, acc: 0xe9e2cf, style: 'side' },
      { body: 0xd8c9a0, acc: 0x7a4a2c, style: 'band' },
      { body: 0xe9e2cf, acc: 0xd9483b, acc2: 0x2c5fb8, style: 'side' },
      { body: 0x3b3f4a, acc: 0xf6c42d, style: 'center' },
      { body: 0xb5532e, acc: 0xe9e2cf, style: 'split' } ] },
  { id: 'kestrel', name: 'Kestrel RS', tag: 'All-wheel-drive rally weapon. Grip everywhere.', price: 15000,
    L: 28, W: 14, hood: 4, roof: 8, cab0: 3, cab1: 19, rakeF: 1.5, rakeR: 1.0, nose: 3, tail: 0, wr: 3, wf: 20, spoiler: 'wing', scoop: 1,
    power: 1.05, top: 1.0, grip: 1.08, steer: 1.05, loose: 1.06, drive: 'awd',
    paints: [
      { body: 0x2456c9, acc: 0xf4d23c, style: 'split' },
      { body: 0xf0ede4, acc: 0x1ba39c, acc2: 0xd9483b, style: 'side' },
      { body: 0x8a2be2, acc: 0xf0ede4, style: 'band' },
      { body: 0xe2452b, acc: 0x1d1d24, style: 'center' },
      { body: 0x1d1d24, acc: 0x7be04a, style: 'side' } ] },
  { id: 'sabre', name: 'Sabre S4', tag: 'Mid-engined monster. Enormous power, tiny margin.', price: 26000,
    L: 30, W: 15, hood: 3, roof: 7, cab0: 9, cab1: 20, rakeF: 2.0, rakeR: 0.8, nose: 4, tail: 0, wr: 4, wf: 22, spoiler: 'bigwing', scoop: 1, wide: 1,
    power: 1.22, top: 1.1, grip: 1.03, steer: 1.12, loose: 1.0, drive: 'awd',
    paints: [
      { body: 0xf0ede4, acc: 0xd9483b, acc2: 0x2c5fb8, style: 'center' },
      { body: 0xf6c42d, acc: 0x1d1d24, style: 'split' },
      { body: 0xd9483b, acc: 0xf0ede4, style: 'twin' },
      { body: 0x1d2f6f, acc: 0xf08a2c, style: 'side' },
      { body: 0x2bb673, acc: 0xf0ede4, style: 'band' } ] },
  { id: 'hopper', name: 'Dune Hopper', tag: 'Long-travel buggy. Floats over sand and bumps.', price: 12000,
    L: 25, W: 15, hood: 3, roof: 8, wr: 2, wf: 18, buggy: 1,
    power: 0.98, top: 0.9, grip: 0.98, steer: 1.0, loose: 1.3, drive: 'rwd',
    paints: [
      { body: 0xf08a2c, acc: 0x1d1d24 }, { body: 0x49b8d8, acc: 0xf0ede4 }, { body: 0xd9483b, acc: 0xf6c42d },
      { body: 0x7be04a, acc: 0x1d1d24 }, { body: 0xf0ede4, acc: 0xd9483b } ] },
];
const CAR_BY_ID = {}; CARS.forEach(c => CAR_BY_ID[c.id] = c);

function buildCarVox(sp, pt, o) {
  o = o || {};
  const TY = 0x16161b, RIM = 0x9a9aa6, DK = 0x25252d, GL = 0x27364f, GLF = 0x3b5578, HEAD = 0xfff2b0, TAIL = 0xe0262c;
  const B = pt.body, L = sp.L, W = sp.W;
  if (sp.buggy) return buildBuggyVox(sp, pt);
  const lift = sp.lift || 0, z0 = 1 + lift, hood = sp.hood + lift, roof = sp.roof + lift;
  const v = new Vox(L, W, roof + 4);
  v.box(0, 0, z0, L, W, hood + 1, B);
  for (let z = 0; z <= hood; z++) { v.del(0, 0, z); v.del(0, W - 1, z); v.del(L - 1, 0, z); v.del(L - 1, W - 1, z); }
  if (sp.nose) v.cut(L - sp.nose, 0, hood, L, W, hood + 1);
  if (sp.nose > 2) v.cut(L - 1, 0, hood - 1, L, W, hood);
  if (sp.tail) v.cut(0, 0, hood, sp.tail, W, hood + 1);
  // cabin
  for (let z = hood + 1; z <= roof; z++) {
    const k = z - hood - 1;
    const xa = Math.round(sp.cab0 + sp.rakeR * k), xb = Math.round(sp.cab1 - sp.rakeF * k);
    const mid = Math.round((sp.cab0 + sp.cab1) / 2);
    for (let x = xa; x <= xb; x++) for (let y = 1; y <= W - 2; y++) {
      const ex = x === xa || x === xb, ey = y === 1 || y === W - 2;
      let c;
      if (z === roof) c = B;
      else if (ex && ey) c = B;
      else if (ey && x === mid) c = B;
      else if (x >= xb - 1 && !ey) c = GLF;
      else if (ex || ey) c = GL;
      else c = GL;
      v.set(x, y, z, c);
    }
  }
  // wheels
  for (const wx of [sp.wr, sp.wf]) for (const y of [0, W - 1]) {
    const h = 2 + lift;
    v.box(wx + 1, y, 0, wx + 4, y + 1, 1, TY);
    v.box(wx, y, 1, wx + 5, y + 1, h, TY);
    v.box(wx + 1, y, h, wx + 4, y + 1, h + 1, TY);
    v.set(wx + 2, y, 1 + (lift ? 1 : 0), RIM);
    const yi = y === 0 ? 1 : W - 2;
    v.box(wx + 1, yi, 0, wx + 4, yi + 1, 1, TY);
    // mud flap
    v.set(wx - 1, y, 0, 0xc23a30); v.set(wx - 1, y, 1, 0xc23a30);
    if (sp.wide) { v.box(wx - 1, y, h + 1, wx + 6, y + 1, h + 2, shadeCol(B, 0.82)); }
  }
  // livery
  const cy = (W - 1) / 2;
  v.paint((x, y, z, c, top, side) => {
    if (c !== B) return null;
    const a = pt.acc, a2 = pt.acc2 != null ? pt.acc2 : pt.acc;
    if (z === z0 && side) return DK;
    switch (pt.style) {
      case 'twin': if (top && (Math.abs(y - cy) > 0.9 && Math.abs(y - cy) < 3.1)) return a; break;
      case 'center': if (top) { const d = Math.abs(y - cy); if (d < 1.6) return a; if (d < 2.6) return a2; } break;
      case 'side': if (side && !top && z === z0 + 1) return a; if (side && !top && z === z0 + 2 && x < L * 0.6) return a2; if (top && z === roof) return shadeCol(B, 0.93); break;
      case 'split': { const lim = L * 0.42 + (z - z0) * 1.2; if (x < lim) return a; if (x < lim + 2 && (side || top)) return shadeCol(a, 1.35); } break;
      case 'band': if (top && ((x >= L - 8 && x <= L - 6) || (z === roof && x >= sp.cab0 + 3 && x <= sp.cab0 + 5))) return a; if (side && !top && x >= L - 8 && x <= L - 6) return a; break;
    }
    return null;
  });
  // door plates
  const dm = Math.round((sp.cab0 + sp.cab1) / 2) - 1;
  for (const y of [0, W - 1]) for (let x = dm - 1; x <= dm + 2; x++) for (let z = z0 + 1; z <= hood; z++) v.set(x, y, z, (x === dm + 1 && z === z0 + 2) || (x === dm && z === hood) ? 0x22222a : 0xf7f5ee);
  // lights
  const fz = hood - (sp.nose > 2 ? 2 : 1), fx = L - 1;
  for (const y of [1, 2, 3]) { v.set(fx, y, fz, HEAD, 2); v.set(fx, W - 1 - y, fz, HEAD, 2); }
  for (let y = 4; y <= W - 5; y++) v.set(fx, y, fz, DK);
  for (let y = 1; y <= W - 2; y++) v.set(fx, y, z0, DK);
  for (const y of [1, 2]) { v.set(0, y, hood - 1, TAIL, 2); v.set(0, W - 1 - y, hood - 1, TAIL, 2); if (hood - 2 > z0) { v.set(0, y, hood - 2, 0xa81d22, 2); v.set(0, W - 1 - y, hood - 2, 0xa81d22, 2); } }
  for (let y = 1; y <= W - 2; y++) v.set(0, y, z0, DK);
  v.set(0, Math.floor(cy), z0 + 1, 0xf7f5ee); v.set(0, Math.ceil(cy), z0 + 1, 0xf7f5ee);
  // rally lamp pod on the bonnet
  if (o.lamps !== false) for (const y of [3, 5, W - 6, W - 4]) v.set(L - 2 - (sp.nose > 2 ? 2 : 1), y, hood + (sp.nose ? 0 : 1), 0xfffbe0, 2);
  // aero
  const rz = roof;
  if (sp.spoiler === 'lip') v.box(sp.cab0 - 1, 2, rz, sp.cab0, W - 2, rz + 1, DK);
  if (sp.spoiler === 'duck') v.box(0, 1, hood + 1, 2, W - 1, hood + 2, shadeCol(B, 0.8));
  if (sp.spoiler === 'wing' || sp.spoiler === 'bigwing') {
    const wz = sp.spoiler === 'bigwing' ? roof : roof - 1, wl = sp.spoiler === 'bigwing' ? 4 : 3;
    v.box(0, 0, wz, wl, W, wz + 1, pt.acc);
    for (const y of [2, W - 3]) for (let z = hood + 1; z < wz; z++) v.set(1, y, z, DK);
    for (const y of [0, W - 1]) v.box(0, y, wz - 1, wl, y + 1, wz + 1, DK);
  }
  if (sp.spoiler === 'rack') {
    const xa = sp.cab0 + 2, xb = sp.cab1 - 4;
    v.box(xa, 2, rz + 1, xb, W - 2, rz + 2, 0x2c2c33);
    v.cyl(xa + 3.5, cy + 0.5, rz + 2, rz + 4, 2.6, TY);
    v.box(xb - 1, 2, rz + 2, xb, W - 2, rz + 3, 0xfffbe0, 2);
    // bull bar
    v.box(L - 1, 2, z0, L, W - 2, hood, 0x2c2c33);
  }
  if (sp.scoop) v.box(sp.cab1 - 6, Math.floor(cy), rz + 1, sp.cab1 - 4, Math.ceil(cy) + 1, rz + 2, DK);
  return v;
}

function buildBuggyVox(sp, pt) {
  const TY = 0x16161b, RIM = 0xb0b0ba, DK = 0x25252d, FR = 0x33333c, B = pt.body, L = sp.L, W = sp.W;
  const v = new Vox(L, W, 13);
  const cy = (W - 1) / 2;
  // tub
  v.box(3, 3, 2, L - 2, W - 3, 5, B);
  v.box(L - 6, 4, 2, L, W - 4, 4, B);
  v.box(L - 2, 5, 2, L, W - 5, 3, pt.acc);
  // seats and driver
  v.box(8, 4, 5, 11, W - 4, 7, DK);
  v.box(11, 5, 5, 13, 7, 8, 0x3b5578); v.set(12, 6, 8, 0xf0ede4); v.set(12, 5, 8, 0xf0ede4);
  // engine at the back
  v.box(1, 4, 2, 6, W - 4, 6, 0x55555f);
  v.box(2, 5, 6, 5, W - 5, 7, 0x8a8a96);
  v.set(0, 5, 4, 0x8a8a96); v.set(0, W - 6, 4, 0x8a8a96);
  // roll cage
  for (const y of [3, W - 4]) {
    v.line(7, y, 5, 8, y, 10, FR); v.line(15, y, 5, 13, y, 10, FR); v.line(8, y, 10, 13, y, 10, FR); v.line(8, y, 10, 3, y, 6, FR);
  }
  v.line(8, 3, 10, 8, W - 4, 10, FR); v.line(13, 3, 10, 13, W - 4, 10, FR);
  v.box(9, 4, 10, 13, W - 4, 11, pt.acc);
  // lamps on the cage
  for (const y of [4, 6, W - 7, W - 5]) v.set(13, y, 11, 0xfffbe0, 2);
  // big wheels outside the body
  for (const wx of [sp.wr, sp.wf]) for (const y of [0, W - 2]) {
    v.box(wx + 1, y, 0, wx + 5, y + 2, 1, TY);
    v.box(wx, y, 1, wx + 6, y + 2, 4, TY);
    v.box(wx + 1, y, 4, wx + 5, y + 2, 5, TY);
    const yo = y === 0 ? 0 : W - 1;
    v.set(wx + 2, yo, 2, RIM); v.set(wx + 3, yo, 2, RIM);
    // suspension arms
    v.box(wx + 2, y === 0 ? 2 : W - 3, 2, wx + 4, y === 0 ? 3 : W - 2, 3, FR);
  }
  v.set(0, 4, 3, 0xe0262c, 2); v.set(0, W - 5, 3, 0xe0262c, 2);
  v.set(L - 1, 5, 3, 0xfff2b0, 2); v.set(L - 1, W - 6, 3, 0xfff2b0, 2);
  // number board
  v.box(5, 5, 7, 6, W - 5, 10, 0xf7f5ee); v.set(5, 7, 8, DK);
  return v;
}

const _carModelCache = {};
function carModel(id, paintIdx) {
  const key = id + ':' + paintIdx;
  if (!_carModelCache[key]) {
    const sp = CAR_BY_ID[id];
    const m = buildCarVox(sp, sp.paints[paintIdx % sp.paints.length]).toModel({ noGround: true });
    m.name = key;
    _carModelCache[key] = m;
  }
  return _carModelCache[key];
}
