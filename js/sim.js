import { clamp, sign } from './util.js';
import { OB_CIRCLE, OB_KNOCK, OB_GONE } from './world_constants.js';
import { CAR_BY_ID, carModel } from './cars.js';

export const DT = 1 / 120;
export const topSpeed = spec => 360 * spec.top;

// Collision
const CAR_COLLISION_RADIUS = 6.2;  // car collision circle radius
const CAR_COLLISION_POINTS = [-8, 0, 8]; // collision test points along car length
const COLLISION_RESTITUTION = 0.22; // bounce factor
const COLLISION_TANGENT_KEEP = 0.86; // tangential velocity retention
const COLLISION_KNOCK_SPEED = 12;  // minimum speed to knock props
const COLLISION_HEAVY_THRESHOLD = 3.2; // radius above which props are "heavy"
const COLLISION_CRASH_IMPULSE = 25; // minimum impulse for crash effect
const COLLISION_HIT_COOLDOWN = 0.25; // cooldown between hit effects
export function makeCar(carId, paint) {
  const spec = CAR_BY_ID[carId];
  return {
    spec, model: carModel(carId, paint || 0), x: 0, y: 0, a: 0, vx: 0, vy: 0, w: 0, z: 0, vz: 0,
    steer: 0, thr: 0, brk: 0, hb: false, fi: 0, slip: 0, speed: 0, vf: 0, vl: 0, surf: 0, on: true, water: 0, edge: 0,
    air: false, roll: 0, pitch: 0, squash: 0, rpm: 0, gear: 1, shiftT: 0, sink: 0, hitT: 0, bump: 0, d: 0, bite: 0, slide: 0,
  };
}

// Steering moves the nose. Tyre grip brings the velocity around behind it.
// Retain speed through ordinary turns, but bleed it off in a sustained drift.
export function stepCar(run, car, input, dt, fx) {
  const { steer, thr, brk, hb } = input, spec = car.spec;
  const forward = car.vx * Math.cos(car.a) + car.vy * Math.sin(car.a);
  const lateral = car.vy * Math.cos(car.a) - car.vx * Math.sin(car.a);
  const limit = topSpeed(spec);
  const speed = Math.abs(forward);
  car.thr = thr;
  car.brk = brk;
  car.hb = hb;
  car.steer += (steer - car.steer) * dt * (steer ? 11 : 18);
  const yaw = 3.65 * spec.steer * Math.min(1, speed / 58) / (1 + (speed / 264) ** 2);
  car.w += (car.steer * yaw * (hb ? 1.52 : 1) * sign(forward) - car.w) * dt * 17;
  car.a += car.w * dt;

  const throttle = thr * spec.power * 186 * (1 - .7 * speed / limit);
  const brake = brk * (forward > 0 ? 330 : 92);
  let v = forward + (throttle - brake) * dt;
  const drag = (hb ? 180 : !thr && !brk ? 33 : 0) + Math.abs(car.w) * speed * .055;
  v = clamp(v - sign(v) * Math.min(Math.abs(v), dt * drag), -76, limit);
  const side = (lateral - forward * car.w * dt) * Math.exp(-dt * (hb ? 3 : 24 * spec.grip));
  const c = Math.cos(car.a), s = Math.sin(car.a);
  car.vx = c * v - s * side;
  car.vy = s * v + c * side;
  car.x += car.vx * dt;
  car.y += car.vy * dt;
  car.vf = v;
  car.vl = side;
  car.slip = Math.abs(side);
  car.speed = Math.hypot(v, side);
  car.roll += (-.047 * car.w - car.roll) * dt * 10;
  car.pitch += (.06 * (brk - thr) - car.pitch) * dt * 10;
  const ratio = Math.abs(v) / limit * 4.99;
  const gear = Math.floor(ratio) + 1;
  car.shiftT = gear !== car.gear ? .11 : Math.max(0, car.shiftT - dt);
  car.gear = gear;
  car.rpm += (.24 + .76 * (ratio % 1) - car.rpm) * dt * 10;
  car.hitT = Math.max(0, car.hitT - dt);
  collideCar(run, car, fx);
}

const _carC = CAR_COLLISION_POINTS;
export function collideCar(run, car, fx) {
  const W = run.W, GC = W.GC;
  const gx0 = Math.floor((car.x - 34 - W.gx0) / GC), gx1 = Math.floor((car.x + 34 - W.gx0) / GC);
  const gy0 = Math.floor((car.y - 34 - W.gy0) / GC), gy1 = Math.floor((car.y + 34 - W.gy0) / GC);
  const ca = Math.cos(car.a), sa = Math.sin(car.a), CR = CAR_COLLISION_RADIUS;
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
            if (car.speed > COLLISION_KNOCK_SPEED) {
              W.ofl[o] |= OB_GONE;
              const heavy = W.or[o] > COLLISION_HEAVY_THRESHOLD;
              car.vx *= heavy ? 0.9 : 0.97; car.vy *= heavy ? 0.9 : 0.97;
              if (fx) fx.knock(run, o, car);
              break;
            }
          }
          car.x += nx * pen; car.y += ny * pen;
          const vn = car.vx * nx + car.vy * ny;
          if (vn < 0) {
            const tx = -ny, ty = nx, vt = car.vx * tx + car.vy * ty;
            const e = COLLISION_RESTITUTION;
            car.vx = tx * vt * COLLISION_TANGENT_KEEP - nx * vn * e; car.vy = ty * vt * COLLISION_TANGENT_KEEP - ny * vn * e;
            const imp = -vn;
            // glancing blows turn the nose away
            const cr = (ca * ny - sa * nx);
            car.w += clamp(cr * imp * 0.012 * (k - 1 || 0.5), -2.5, 2.5);
            if (imp > COLLISION_CRASH_IMPULSE && car.hitT <= 0) { car.hitT = COLLISION_HIT_COOLDOWN; run.hits++; if (fx) fx.crash(car, imp, px - nx * CR, py - ny * CR, W.om[o]); }
          }
        }
      }
    }
  }
}
