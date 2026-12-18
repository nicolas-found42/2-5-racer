
// ---------- car physics, stage rules, robot driver ----------
import { clamp, lerp, sign, angDiff, smooth, TAU, hashf } from './util.js';
import { SURFS, SURF, STEP, trackQuery, trackQueryNear, trackQueryLocal, trackPoint } from './tracks.js';
import { surfaceAt, riverAt, lakeAt } from './world.js';
import { CAR_BY_ID, carModel } from './cars.js';
import { G, _S, _bp } from './state.js';


export const DT = 1 / 120;
export const GRAV = 520;

export function makeCar(carId, paint) {
  const spec = CAR_BY_ID[carId];
  return {
    spec, model: carModel(carId, paint || 0), x: 0, y: 0, a: 0, vx: 0, vy: 0, w: 0, z: 0, vz: 0,
    steer: 0, thr: 0, brk: 0, hb: false, fi: 0, slip: 0, speed: 0, vf: 0, vl: 0, surf: 1, on: true, water: 0, edge: 0,
    air: false, roll: 0, pitch: 0, squash: 0, rpm: 0, gear: 1, shiftT: 0, sink: 0, hitT: 0, bump: 0, d: 0, bite: 0, slide: 0,
  };
}
export function placeCar(W, car, fi) {
  const P = trackPoint(W.track, fi, 0, {});
  car.x = P.x; car.y = P.y; car.a = P.a; car.vx = car.vy = car.w = car.z = car.vz = 0; car.fi = fi; car.air = false; car.sink = 0; car.steer = 0; car.slip = 0;
}

export function stepCar(run, car, inp, dt, fx) {
  const W = run.W, tr = W.track, sp = car.spec;
  // inputs, smoothed
  const st = clamp(inp.steer, -1, 1);
  const rate = (st === 0 || sign(st) !== sign(car.steer)) ? 9 : 5.5;
  car.steer += clamp(st - car.steer, -rate * dt, rate * dt);
  car.thr = inp.thr; car.brk = inp.brk; car.hb = !!inp.hb;
  const S = surfaceAt(W, car.x, car.y, car.fi, _S);
  car.fi = S.fi; car.on = S.on; car.edge = S.edge; car.d = S.d;
  const su = SURFS[S.surf];
  let lat = su.lat, trac = su.trac, drag = su.drag, bump = su.bump;
  if (S.shoulder) { lat *= 0.92; drag += 0.12; bump = Math.max(bump, 0.5); }
  if (su.dust) { lat *= sp.loose; trac = Math.min(1, trac * sp.loose); if (S.surf === SURF.rough || S.surf === SURF.sand) drag /= sp.loose; }
  if (run.wet && S.surf === SURF.tarmac) { lat *= 0.84; trac *= 0.92; }
  if (run.wet && S.surf === SURF.cobble) { lat *= 0.74; }
  car.water = S.water;
  if (S.water === 1) { drag += 1.1; }
  car.surf = S.surf; car.shoulder = S.shoulder;
  const ca = Math.cos(car.a), sa = Math.sin(car.a);
  let vf = car.vx * ca + car.vy * sa, vl = -car.vx * sa + car.vy * ca;
  const maxV = 269 * sp.top;
  if (car.air) {
    car.vz -= GRAV * dt; car.z += car.vz * dt;
    car.a += car.w * dt; car.w *= 1 - 1.5 * dt;
    if (car.z <= 0) {
      car.z = 0; car.air = false; car.squash = Math.min(1, -car.vz / 110);
      if (fx) fx.land(car, -car.vz);
      car.vz = 0;
    }
  } else {
    // drive
    if (car.thr > 0 && run.state !== 'count') {
      const r = vf / maxV;
      // like a real engine: full shove off the line, then the push falls away as speed builds and the air takes the rest, so the last quarter of the speed takes most of the time
      vf += (vf < 0 ? 150 : 150 * Math.min(1, 62 / Math.max(vf, 1)) * Math.max(0, 1 - r * r)) * sp.power * trac * car.thr * dt;
    }
    if (car.brk > 0) {
      // the brakes bite over a fifth of a second, then slow the car at a rate the surface allows
      car.bite = Math.min(1, car.bite + dt * 5);
      if (vf > 6) vf = Math.max(0, vf - 135 * Math.min(1, lat + 0.2) * car.brk * car.bite * dt);
      else if (run.state === 'run' || run.state === 'free') vf = Math.max(-80, vf - 130 * trac * car.brk * dt);
    }
    if (car.brk <= 0) car.bite = 0;
    if (car.hb) vf -= sign(vf) * Math.min(Math.abs(vf), 110 * lat * dt);
    vf -= vf * (0.01 + (drag > 0.5 ? drag * 1.6 : drag * 0.15)) * dt; // road surfaces cost a little top speed; off road and water cost a lot
    if (car.thr === 0 && car.brk === 0) vf -= sign(vf) * Math.min(Math.abs(vf), 14 * dt);
    // sideways grip
    const loose = su.dust || S.surf === SURF.ice ? 1 : (run.wet ? 0.5 : 0);
    let latMax = 640 * lat * sp.grip * gripAtSpeed(Math.abs(vf), loose);
    if (car.hb) latMax *= 0.3;
    // once the tyres let go they hold less than they did just before: a slide carries on until the car slows or straightens
    const stiff = (1.8 + 9 * lat * lat) * gripAtSpeed(Math.abs(vf), loose);
    car.slide = clamp(car.slide + (Math.abs(vl) * stiff > latMax ? 4 : -2.5) * dt, 0, 1);
    latMax *= 1 - (0.14 + 0.14 * loose) * car.slide;
    // power on with the wheel turned pushes the car wide on loose ground
    latMax *= 1 - 0.14 * loose * car.thr * clamp(Math.abs(car.steer) * 2, 0, 1);
    // braking with the wheel turned unloads the tail: it steps out and the car skids round, more the harder you turn
    const trail = car.brk > 0 && !car.hb ? car.brk * car.bite * clamp(Math.abs(car.steer) * 1.4, 0, 1) * clamp((Math.abs(vf) - 50) / 70, 0, 1) : 0;
    latMax *= 1 - 0.5 * trail;
    if (sp.drive === 'rwd') latMax *= 1 - 0.22 * car.thr * clamp(Math.abs(car.steer) * 2, 0, 1);
    // the tyres need a slip angle to turn the car: the body points into the corner and the car drifts a little, more on loose ground
    const dv = clamp(-vl * Math.min(1, stiff * dt), -latMax * dt, latMax * dt);
    // gripping tyres bend the car's path without costing much speed; only a real slide scrubs it off
    if (vf > 0) vf = Math.sqrt(vf * vf + (0.92 - 0.5 * car.slide) * (vl * vl - (vl + dv) * (vl + dv)));
    vl += dv;
    car.slip = Math.abs(vl);
    if (car.slip > 4) vf -= sign(vf) * Math.min(Math.abs(vf), car.slip * 0.4 * car.slide * dt * (1.4 - lat));
    // steering
    const av = Math.abs(vf);
    let yawMax = 3.35 * sp.steer * clamp(av / 70, 0, 1) / (1 + av / 430);
    if (car.hb) yawMax *= 1.35;
    yawMax *= 1 + 0.3 * trail;
    yawMax *= 1 + 0.15 * loose; // loose ground lets the tail come round
    if (sp.drive === 'fwd' && car.thr > 0.5) yawMax *= 0.93;
    const wt = car.steer * yawMax * (vf >= -1 ? 1 : -1);
    car.w += (wt - car.w) * Math.min(1, (13 - 5 * loose) * dt); // on loose ground the car is slower to start and to stop turning
    if (Math.abs(car.steer) < 0.15 && av > 40 && car.slip > 6) car.w += clamp(Math.atan2(vl, av), -0.6, 0.6) * 2.2 * dt * (0.4 + lat); // self-straighten
    car.a += car.w * dt;
    // bumps
    if (bump > 0 && av > 20) car.bump = bump * clamp(av / 160, 0, 1); else car.bump = 0;
    // body attitude for the stack
    const latAcc = -dv / dt;
    car.roll += (clamp(latAcc / 2400 + vl / 900, -0.22, 0.22) - car.roll) * Math.min(1, 10 * dt);
  }
  car.vx = ca * vf - sa * vl; car.vy = sa * vf + ca * vl;
  car.vf = vf; car.vl = vl;
  const pacc = (vf - (car._pvf || 0)) / dt; car._pvf = vf;
  car.pitch += (clamp(-pacc / 3200, -0.18, 0.18) - car.pitch) * Math.min(1, 8 * dt);
  car.squash *= 1 - 6 * dt;
  car.x += car.vx * dt; car.y += car.vy * dt;
  car.speed = Math.hypot(car.vx, car.vy);
  // crests
  if (!car.air && S.on && car.speed > 115) {
    const pf = car._pfi || car.fi;
    for (const m of tr.marks) if (m.t === 'jump' && pf < m.i && car.fi >= m.i) {
      car.air = true; car.vz = Math.min(165, car.speed * 0.44 * (sp.buggy ? 1.12 : 1)); car.z = 0.1;
      if (fx) fx.jump(car);
    }
  }
  car._pfi = car.fi;
  // deep water
  if (S.water === 2 && !car.air) { car.sink += dt; car.vx *= 1 - 5 * dt; car.vy *= 1 - 5 * dt; if (fx && car.sink - dt <= 0) fx.splash(car, 2); }
  else car.sink = 0;
  // gears for sound and HUD
  const gr = clamp(Math.abs(vf) / maxV, 0, 1.05), ng = 5, g = Math.min(ng - 1, Math.floor(gr * ng * 0.999));
  if (g + 1 !== car.gear) { car.gear = g + 1; car.shiftT = 0.12; }
  car.shiftT = Math.max(0, car.shiftT - dt);
  const inG = gr * ng - g;
  const tgt = car.air ? 1 : (run.state === 'count' ? car.thr * 0.8 : 0.28 + inG * 0.72);
  car.rpm += (tgt - car.rpm) * Math.min(1, 9 * dt);
  car.hitT = Math.max(0, car.hitT - dt);
  if (!car.air) collideCar(run, car, fx);
}

const _carC = [-8, 0, 8];
export function collideCar(run, car, fx) {
  const W = run.W, GC = W.GC;
  const gx0 = Math.floor((car.x - 34 - W.gx0) / GC), gx1 = Math.floor((car.x + 34 - W.gx0) / GC);
  const gy0 = Math.floor((car.y - 34 - W.gy0) / GC), gy1 = Math.floor((car.y + 34 - W.gy0) / GC);
  const ca = Math.cos(car.a), sa = Math.sin(car.a), CR = 6.2;
  for (let gy = gy0; gy <= gy1; gy++) {
    if (gy < 0 || gy >= W.ggh) continue;
    for (let gx = gx0; gx <= gx1; gx++) {
      if (gx < 0 || gx >= W.ggw) continue;
      const c = gy * W.ggw + gx;
      for (let j = W.gstart[c]; j < W.gstart[c + 1]; j++) {
        const o = W.gitems[j], fl = W.ofl[o];
        if (!(fl & 3) || (fl & OB_GONE)) continue;
        const ox = W.ox[o], oy = W.oy[o], dx0 = ox - car.x, dy0 = oy - car.y, rr = W.or[o] + 16;
        if (dx0 * dx0 + dy0 * dy0 > rr * rr) continue;
        for (let k = 0; k < 3; k++) {
          const px = car.x + ca * _carC[k], py = car.y + sa * _carC[k];
          let nx, ny, pen;
          if (fl & OB_CIRCLE) {
            const dx = px - ox, dy = py - oy, d = Math.hypot(dx, dy), r = W.or[o] + CR;
            if (d >= r) continue;
            nx = d > 0.01 ? dx / d : 1; ny = d > 0.01 ? dy / d : 0; pen = r - d;
          } else {
            const rc = Math.cos(W.orot[o]), rs = Math.sin(W.orot[o]);
            const lx = (px - ox) * rc + (py - oy) * rs, ly = -(px - ox) * rs + (py - oy) * rc;
            const hx = W.ohx[o], hy = W.ohy[o];
            const qx = clamp(lx, -hx, hx), qy = clamp(ly, -hy, hy);
            let ex = lx - qx, ey = ly - qy, d = Math.hypot(ex, ey);
            if (d >= CR) continue;
            if (d < 0.01) { // centre inside: push out the short way
              const px1 = hx - Math.abs(lx), py1 = hy - Math.abs(ly);
              if (px1 < py1) { ex = sign(lx) || 1; ey = 0; pen = px1 + CR; } else { ex = 0; ey = sign(ly) || 1; pen = py1 + CR; }
            } else { ex /= d; ey /= d; pen = CR - d; }
            nx = ex * rc - ey * rs; ny = ex * rs + ey * rc;
          }
          if (fl & OB_KNOCK) {
            if (car.speed > 12) {
              W.ofl[o] |= OB_GONE;
              const heavy = W.or[o] > 3.2;
              car.vx *= heavy ? 0.9 : 0.97; car.vy *= heavy ? 0.9 : 0.97;
              if (fx) fx.knock(run, o, car);
              break;
            }
          }
          car.x += nx * pen; car.y += ny * pen;
          const vn = car.vx * nx + car.vy * ny;
          if (vn < 0) {
            const tx = -ny, ty = nx, vt = car.vx * tx + car.vy * ty;
            const e = 0.22;
            car.vx = tx * vt * 0.86 - nx * vn * e; car.vy = ty * vt * 0.86 - ny * vn * e;
            const imp = -vn;
            // glancing blows turn the nose away
            const cr = (ca * ny - sa * nx);
            car.w += clamp(cr * imp * 0.012 * (k - 1 || 0.5), -2.5, 2.5);
            if (imp > 25 && car.hitT <= 0) { car.hitT = 0.25; run.hits++; if (fx) fx.crash(car, imp, px - nx * CR, py - ny * CR, W.om[o]); }
          }
        }
      }
    }
  }
}

// ---------- a stage run ----------
export function makeRun(W, carId, paint, mode) {
  const run = {
    W, car: makeCar(carId, paint), t: 0, state: mode === 'free' ? 'free' : 'count', count: 3.6, mode: mode || 'race',
    split: 0, splitT: [], penalty: 0, hits: 0, resets: 0, wrongT: 0, tick: 0, rec: [], finishT: 0, doneT: 0, topSpeed: 0, airT: 0,
    wet: W.stage.weather === 'rain',
  };
  placeCar(W, run.car, W.track.startI - 9);
  return run;
}
export function resetCar(run, penalty) {
  const tr = run.W.track, car = run.car;
  let fi = clamp(car.fi - 3, tr.startI - 9, tr.finishI + 60);
  placeCar(run.W, car, fi);
  run.resets++;
  if (penalty && run.state === 'run') run.penalty += penalty;
}
export function stepRun(run, inp, fx) {
  const car = run.car, tr = run.W.track, dt = DT;
  run.tick++;
  if (run.state === 'count') {
    const pc = Math.ceil(run.count);
    run.count -= dt;
    if (fx && Math.ceil(run.count) !== pc && run.count > 0) fx.beep(Math.ceil(run.count));
    if (run.count <= 0) { run.state = 'run'; if (fx) fx.beep(0); }
  } else if (run.state === 'run') {
    run.t += dt;
  } else if (run.state === 'done') {
    run.doneT += dt;
    inp = { steer: clamp(-car.d * 0.03 - angDiff(car.a, tr.a[clamp(car.fi | 0, 0, tr.n - 1)]) * 2, -1, 1), thr: 0, brk: car.speed > 4 ? 0.7 : 0, hb: false };
  }
  const pfi = car.fi;
  stepCar(run, car, inp, dt, fx);
  if (run.state === 'run') {
    if (car.speed > run.topSpeed) run.topSpeed = car.speed;
    if (car.air) run.airT += dt;
    // splits
    if (run.split < tr.splits.length && car.fi >= tr.splits[run.split]) {
      run.splitT.push(run.t + run.penalty); run.split++;
      if (fx) fx.split(run, run.split - 1);
    }
    if (car.fi >= tr.finishI) {
      const f = car.fi - pfi > 1e-6 ? (tr.finishI - pfi) / (car.fi - pfi) : 1;
      run.finishT = run.t - dt * (1 - clamp(f, 0, 1)) + run.penalty;
      run.state = 'done'; run.doneT = 0;
      if (fx) fx.finish(run);
    }
    // wrong way
    const head = angDiff(car.a, tr.a[clamp(car.fi | 0, 0, tr.n - 1)]);
    if (Math.abs(head) > 2.0 && car.vf > 30) run.wrongT += dt; else run.wrongT = 0;
    if (run.tick % 12 === 0) run.rec.push(Math.round(car.x * 2), Math.round(car.y * 2), Math.round(car.a * 100));
  }
  // rescue
  if (car.sink > 0.55) { if (fx) fx.msg('Recovered +3s'); resetCar(run, 3); }
  else if (car.edge > 330) { if (fx) fx.msg('Recovered'); resetCar(run, 0); }
}

// ---------- robot driver ----------
// a full-lock press from a key or button is softened at speed, so a tap is a small correction. Nothing steers for the player.
export function softenSteer(run, inp) {
  if (Math.abs(inp.steer) === 1 && run.state === 'run') inp.steer *= 1 - 0.3 * clamp(run.car.speed / 260, 0, 1);
}
// tyres give up some of their bite at speed, so a fast corner makes the car run wide and slide
export function gripAtSpeed(v, loose) { return 1 - (0.3 + 0.16 * (loose || 0)) * smooth(clamp((v - 90) / 170, 0, 1)); }
export const BOTP = { look: 0.42, head: 0, marg: 0.86, margLo: 0.06, gain: 3.2 }; // the robot driver: how far ahead it looks, and how much of the grip it dares use
export function botDrive(run, skill, out) {
  const car = run.car, tr = run.W.track, sp = car.spec;
  skill = skill || 1;
  const v = car.speed;
  const lag = run.botLag || 0; // a driver who reacts late has to look further ahead and steer more gently
  const look = 20 + v * (BOTP.look + lag);
  // aim a little to the inside of what is coming
  const li = clamp(Math.round(car.fi + (look + 40) / STEP), 0, tr.n - 1);
  const kin = tr.k[li], hwid = tr.w[li];
  trackPoint(tr, car.fi + look / STEP, clamp(kin * 2600, -1, 1) * (hwid - 13) * 0.55, _bp);
  // steer by where the car is going, not where it points: in a drift the two differ
  const head = v > 40 && car.vf > 0 ? car.a + clamp(Math.atan2(car.vl, car.vf), -0.5, 0.5) * BOTP.head : car.a;
  const err = angDiff(Math.atan2(_bp.y - car.y, _bp.x - car.x), head);
  out.steer = clamp(err * BOTP.gain / (1 + lag * 6), -1, 1);
  // speed plan
  let allow = 1e9;
  const B = 135, i0 = Math.floor(car.fi);
  const wet = run.wet;
  for (let j = 0; j < 150; j++) {
    const i = i0 + j; if (i >= tr.n - 1) break;
    let k = 0; for (let m = -2; m <= 2; m++) k += Math.abs(tr.k[clamp(i + m, 0, tr.n - 1)]); k /= 5;
    const su = SURFS[tr.surf[i]];
    let lat = su.lat * (su.dust ? sp.loose : 1); if (wet && su.id === 0) lat *= 0.84;
    let vc = k > 0.0006 ? Math.sqrt(640 * lat * sp.grip * 0.86 * skill / k) : 1e9;
    const lo = su.dust || su.id === 5 ? 1 : (wet ? 0.5 : 0), g0 = 640 * lat * sp.grip * (1 - 0.14 * lo) * (BOTP.marg - BOTP.margLo * lo) * skill / k;
    if (vc < 1e8) for (let q = 0; q < 3; q++) vc = Math.sqrt(g0 * gripAtSpeed(vc, lo));
    if (k > 0.0006) { const yq = 3.35 * sp.steer * 0.8 / k; vc = Math.min(vc, 215 * (Math.sqrt(1 + 4 * yq / 430) - 1)); } // the steering lock runs out before the grip does in tight corners
    { const ka = tr.k[clamp(i - 7, 0, tr.n - 1)], kb = tr.k[clamp(i + 7, 0, tr.n - 1)]; if (ka * kb < 0 && Math.min(Math.abs(ka), Math.abs(kb)) > 1 / 260) vc *= 0.87; } // a flick from one side to the other needs room for the car to swing
    for (const m of tr.marks) if (m.t === 'ford' && Math.abs(i - m.i) < 6) vc = Math.min(vc, 150);
    const d = Math.max(0, j * STEP - v * lag);
    const va = Math.sqrt(vc * vc + 2 * B * Math.min(1, lat + 0.2) * 0.82 * Math.max(0, d - v * 0.12));
    if (va < allow) allow = va;
  }
  if (run.state === 'done') allow = 0;
  out.thr = v < allow ? 1 : 0;
  out.brk = v > allow + 8 ? 1 : 0;
  out.hb = false;
  if (Math.abs(err) > 0.9 && v > 60) { out.thr = 0.3; }
  // stuck: back up
  car._stuck = (v < 6 && run.state === 'run') ? (car._stuck || 0) + DT : 0;
  if (car._stuck > 1.2) { car._rev = 0.9; car._stuck = 0; }
  if (car._rev > 0) { car._rev -= DT; out.thr = 0; out.brk = 1; out.steer = -out.steer; }
  return out;
}
export function botTime(stage, carId, skill) {
  const W = buildWorld(stage), run = makeRun(W, carId, 0), inp = { steer: 0, thr: 0, brk: 0, hb: false };
  let n = 0;
  while (run.state !== 'done' && n < 120 * 400) { botDrive(run, skill, inp); stepRun(run, inp, null); n++; if (run.car.speed < 3 && run.state === 'run' && n % 1200 === 0 && run.car._lastFi === Math.round(run.car.fi)) resetCar(run, 0); if (n % 1200 === 0) run.car._lastFi = Math.round(run.car.fi); }
  return { t: run.finishT, hits: run.hits, resets: run.resets, done: run.state === 'done', top: run.topSpeed };
}

// ghost packing
export function packGhost(rec) {
  const a = new Int16Array(rec.length);
  let px = 0, py = 0, pa = 0;
  for (let i = 0; i < rec.length; i += 3) { a[i] = rec[i] - px; a[i + 1] = rec[i + 1] - py; a[i + 2] = rec[i + 2] - pa; px = rec[i]; py = rec[i + 1]; pa = rec[i + 2]; }
  // first sample is absolute and may not fit in 16 bits: store it apart
  const u8 = new Uint8Array(a.buffer); let s = '';
  for (let i = 0; i < u8.length; i++) s += String.fromCharCode(u8[i]);
  return rec[0] + ',' + rec[1] + ',' + rec[2] + '|' + btoa(s);
}
export function unpackGhost(str) {
  try {
    const [head, b] = str.split('|'), h = head.split(',').map(Number), s = atob(b);
    const u8 = new Uint8Array(s.length); for (let i = 0; i < s.length; i++) u8[i] = s.charCodeAt(i);
    const a = new Int16Array(u8.buffer), out = new Array(a.length);
    let px = h[0], py = h[1], pa = h[2];
    out[0] = px; out[1] = py; out[2] = pa;
    for (let i = 3; i < a.length; i += 3) { px += a[i]; py += a[i + 1]; pa += a[i + 2]; out[i] = px; out[i + 1] = py; out[i + 2] = pa; }
    return out;
  } catch (e) { return null; }
}
