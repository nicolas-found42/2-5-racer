
// ---------- frame renderer ----------
import { TAU, clamp, sign, angDiff, cssCol, makeCanvas } from './util.js';
import { V, cam, P, PMAX, debris } from './state.js';
import { SQ, SH_DX, SH_DY, drawBaked, drawBakedShadow, drawStackLive, drawStackShadowLive } from './stack.js';
import { CS, getChunk, trimChunks, stampGround } from './world.js';
import { OB_GONE } from './world_constants.js';
import { drawMarkers, drawSigns } from './navigation.js';



export function resizeView(cssW, cssH, dpr) {
  const portrait = cssH >= cssW;
  const targetH = V.zoomH || (portrait ? 480 : (cssH < 520 ? 304 : 468)); // game pixels of height shown: lower is closer in
  let k = Math.max(1, Math.round(cssH / targetH * dpr));
  // One logical pixel of overscan on each edge allows subpixel camera motion.
  let W = Math.ceil(cssW * dpr / k) + 2, H = Math.ceil(cssH * dpr / k) + 2;
  while (W * H > 700000) { k++; W = Math.ceil(cssW * dpr / k) + 2; H = Math.ceil(cssH * dpr / k) + 2; }
  V.k = k; V.W = W; V.H = H; V.portrait = portrait;
  V.ay = Math.round(H * 0.7);
  const cv = V.cv;
  cv.width = Math.round(cssW*dpr); cv.height = Math.round(cssH*dpr);
  cv.style.width = cssW + 'px'; cv.style.height = cssH + 'px';
  cv.style.left = cv.style.top = '0';
  V.ctx = cv.getContext('2d', { alpha: false }); V.ctx.imageSmoothingEnabled = false;
  V.sh = makeCanvas(W, H); V.shx = V.sh.getContext('2d'); V.shx.imageSmoothingEnabled = false;
  V.playerSprite = makeCanvas(1, 1);
  V.lt = makeCanvas(W, H); V.ltx = V.lt.getContext('2d');
  V.scale = k / dpr;
}

export function updateCam(run, dt, snap) {
  const car = run.car;
  let tgt, rate;
  const moving = car.speed > 28 && car.vf > 0, va = moving ? Math.atan2(car.vy, car.vx) : car.a;
  if (cam.fixed) {
    // fixed view: north stays up. When the car swings round to a new direction the picture leans into the turn,
    // up to 10 degrees, then settles back as the car holds its new line. Small steering moves do nothing.
    if (cam.dir == null || snap) cam.dir = va;
    cam.dir += angDiff(va, cam.dir) * Math.min(1, dt * 0.75);
    const d = angDiff(va, cam.dir), lean = sign(d) * clamp((Math.abs(d) - 0.1) * 0.3, 0, 0.175);
    tgt = -Math.PI / 2 + (moving ? lean : 0); rate = 2.4;
  }
  else {
    tgt = car.a + angDiff(va, car.a) * (cam.tight ? .1 : .6);
    rate = cam.tight ? 10 : 5;
  }
  let err = angDiff(tgt, cam.ang);
  let turn = err * (snap ? 1 : Math.min(1, dt * rate));
  cam.ang += turn;
  // never look more than about a quarter turn away from where the car is going
  if (!cam.fixed && moving) { const off = angDiff(cam.ang, va), lim = 1.4; if (Math.abs(off) > lim) cam.ang = va + sign(off) * (lim + (Math.abs(off) - lim) * Math.max(0, 1 - dt * 5)); }
  let tx, ty;
  if (cam.fixed) {
    // the car sits on the side of the screen it is coming from, so most of the picture is road ahead
    const f = clamp(car.speed / 140, 0, 1) * (car.vf < 0 ? 0 : 1), phi = -Math.PI / 2 - cam.ang, cs = Math.cos(phi), sn = Math.sin(phi);
    const ux = Math.cos(va), uy = Math.sin(va), dsx = cs * ux - sn * uy, dsy = sn * ux + cs * uy; // travel direction on screen
    const u = dsx * f * V.W * 0.09, v = ((V.ay - V.H / 2) + dsy * f * V.H * 0.08) / SQ; // close to the middle, a little toward where it came from
    tx = cs * u + sn * v; ty = -sn * u + cs * v;
  } else { const la = V.portrait ? 0.16 : 0.24; tx = car.vx * la; ty = car.vy * la; }
  const lr = cam.fixed ? 1.6 : 2.2;
  cam.lx += (tx - cam.lx) * (snap ? 1 : Math.min(1, dt * lr)); cam.ly += (ty - cam.ly) * (snap ? 1 : Math.min(1, dt * lr));
  cam.x = car.x + cam.lx; cam.y = car.y + cam.ly;
  cam.shake = Math.max(0, cam.shake - dt * 3.2);
  const bump = car.bump * 0.9;
  const sh = cam.shake * cam.shake * 7 + bump;
  cam.sx = (Math.random() - 0.5) * sh; cam.sy = (Math.random() - 0.5) * sh;
}
export function camMatrix() {
  let phi = -Math.PI / 2 - cam.ang;
  if (cam.fixed && Math.abs(phi) < 0.004) phi = 0; // dead level: no slow shearing of the ground while the lean settles
  const cs = Math.cos(phi), sn = Math.sin(phi);
  cam.cs = cs; cam.sn = sn; cam.phi = phi;
  cam.a = cs; cam.c = -sn; cam.b = sn * SQ; cam.d = cs * SQ;
  const e = V.W / 2 + cam.sx - (cam.a * cam.x + cam.c * cam.y), f = V.ay + cam.sy - (cam.b * cam.x + cam.d * cam.y);
  // Keep world and scenery aligned, applying the remainder in physical pixels.
  cam.e = Math.round(e); cam.f = Math.round(f);
  cam.fx = e - cam.e; cam.fy = f - cam.f;
}
const scrX = (x, y) => cam.a * x + cam.c * y + cam.e;
const scrY = (x, y) => cam.b * x + cam.d * y + cam.f;

// ----- particles -----
// kind 0 puff (fades, grows), 1 chip (solid, falls)
export function spawnP(kind, x, y, z, vx, vy, vz, life, size, grow, col) {
  let i = P.n < PMAX ? P.n++ : (Math.random() * PMAX) | 0;
  P.kind[i] = kind; P.x[i] = x; P.y[i] = y; P.z[i] = z; P.vx[i] = vx; P.vy[i] = vy; P.vz[i] = vz; P.life[i] = life; P.max[i] = life; P.size[i] = size; P.grow[i] = grow; P.col[i] = col;
}
export function stepParticles(dt) {
  for (let i = 0; i < P.n; i++) {
    P.life[i] -= dt;
    if (P.life[i] <= 0) { const l = --P.n; if (i !== l) { P.kind[i] = P.kind[l]; P.x[i] = P.x[l]; P.y[i] = P.y[l]; P.z[i] = P.z[l]; P.vx[i] = P.vx[l]; P.vy[i] = P.vy[l]; P.vz[i] = P.vz[l]; P.life[i] = P.life[l]; P.max[i] = P.max[l]; P.size[i] = P.size[l]; P.grow[i] = P.grow[l]; P.col[i] = P.col[l]; i--; } continue; }
    P.x[i] += P.vx[i] * dt; P.y[i] += P.vy[i] * dt; P.z[i] += P.vz[i] * dt;
    if (P.kind[i] === 1) { P.vz[i] -= 300 * dt; if (P.z[i] < 0) { P.z[i] = 0; P.vz[i] *= -0.3; P.vx[i] *= 0.5; P.vy[i] *= 0.5; } }
    else { P.vx[i] *= 1 - 2.2 * dt; P.vy[i] *= 1 - 2.2 * dt; P.size[i] += P.grow[i] * dt; }
  }
}
const _puffs = {};
export function puffSprite(col, r) {
  const key = col + ':' + r;
  let s = _puffs[key];
  if (!s) {
    const d = r * 2 + 1; s = makeCanvas(d, d); const x = s.getContext('2d'); x.fillStyle = col;
    for (let yy = 0; yy < d; yy++) for (let xx = 0; xx < d; xx++) { const dx = xx - r, dy = yy - r; if (dx * dx + dy * dy <= r * r + r * 0.8) x.fillRect(xx, yy, 1, 1); }
    _puffs[key] = s;
  }
  return s;
}
export function drawParticles(ctx) {
  for (let i = 0; i < P.n; i++) {
    const sx = scrX(P.x[i], P.y[i]), sy = scrY(P.x[i], P.y[i]) - P.z[i];
    if (sx < -12 || sy < -12 || sx > V.W + 12 || sy > V.H + 12) continue;
    const t = P.life[i] / P.max[i];
    if (P.kind[i] === 1) { ctx.globalAlpha = 1; ctx.fillStyle = P.col[i]; const s = P.size[i] | 0 || 1; ctx.fillRect(sx | 0, sy | 0, s, s); }
    else {
      const r = Math.max(1, Math.min(9, P.size[i] | 0));
      ctx.globalAlpha = Math.round(Math.min(1, t * 1.6) * 5) / 5 * 0.62;
      const s = puffSprite(P.col[i], r);
      ctx.drawImage(s, (sx | 0) - r, (sy | 0) - Math.round(r * 0.8));
    }
  }
  ctx.globalAlpha = 1;
}

// ----- debris (knocked props) -----
export function stepDebris(dt) {
  for (let i = debris.length - 1; i >= 0; i--) {
    const d = debris[i];
    d.life -= dt; d.x += d.vx * dt; d.y += d.vy * dt; d.z += d.vz * dt; d.vz -= 420 * dt; d.rot += d.w * dt;
    if (d.z < 0) { d.z = 0; d.vz *= -0.45; d.vx *= 0.6; d.vy *= 0.6; d.w *= 0.6; if (Math.abs(d.vz) < 20) d.vz = 0; }
    if (d.life <= 0) debris.splice(i, 1);
  }
}

// ----- lights -----
let _glow = null, _cone = null;
export function glowSprite() {
  if (_glow) return _glow;
  _glow = makeCanvas(96, 96); const x = _glow.getContext('2d');
  const g = x.createRadialGradient(48, 48, 2, 48, 48, 48); g.addColorStop(0, 'rgba(255,225,160,0.95)'); g.addColorStop(0.35, 'rgba(255,200,120,0.45)'); g.addColorStop(1, 'rgba(255,180,90,0)');
  x.fillStyle = g; x.fillRect(0, 0, 96, 96);
  return _glow;
}
export function coneSprite() {
  if (_cone) return _cone;
  _cone = makeCanvas(260, 200); const x = _cone.getContext('2d');
  const g = x.createRadialGradient(10, 100, 4, 10, 100, 250); g.addColorStop(0, 'rgba(255,246,214,1)'); g.addColorStop(0.5, 'rgba(255,240,200,0.6)'); g.addColorStop(1, 'rgba(255,236,190,0)');
  x.fillStyle = g; x.beginPath(); x.moveTo(6, 92); x.lineTo(260, 4); x.lineTo(260, 196); x.lineTo(6, 108); x.closePath(); x.fill();
  // soft edges
  x.globalCompositeOperation = 'destination-in';
  const g2 = x.createLinearGradient(0, 0, 0, 200); g2.addColorStop(0, 'rgba(0,0,0,0)'); g2.addColorStop(0.3, 'rgba(0,0,0,1)'); g2.addColorStop(0.7, 'rgba(0,0,0,1)'); g2.addColorStop(1, 'rgba(0,0,0,0)');
  x.fillStyle = g2; x.fillRect(0, 0, 260, 200);
  return _cone;
}
const GLOWS = [['lamp', 60, 16], ['lantern', 36, 8], ['vending', 40, 7], ['cabin', 46, 6], ['cottage', 46, 6], ['sauna', 36, 5], ['villa', 50, 8], ['farm', 46, 6], ['church', 50, 8], ['hut', 36, 5], ['kasbah', 46, 7], ['ktower', 40, 10], ['minka', 50, 6], ['shop', 50, 8], ['pagoda', 50, 12], ['chapel', 46, 7], ['gazebo', 44, 8], ['service', 54, 8]];
export function modelGlow(m) {
  if (m.glow !== undefined) return m.glow;
  m.glow = null;
  for (const g of GLOWS) if (m.name.startsWith(g[0])) { m.glow = g; break; }
  return m.glow;
}

// ----- the frame -----
const _ord = [], _key = new Float32Array(4096), _dx = new Float32Array(4096), _dy = new Float32Array(4096);
const _item = [];
export function renderFrame(G, dt) {
  const ctx = V.ctx, W = V.W, H = V.H, world = G.W, run = G.run;
  V.frame++;
  camMatrix();
  const th = world.theme;
  ctx.setTransform(V.k, 0, 0, V.k, Math.round((cam.fx-1)*V.k), Math.round((cam.fy-1)*V.k));
  ctx.fillStyle = cssCol(th.ground[1]); ctx.fillRect(0, 0, W, H);
  // --- ground ---
  // centre of the screen in world space
  const cyS = (H / 2 - V.ay) / SQ;
  const wcx = cam.x + cam.sn * cyS, wcy = cam.y + cam.cs * cyS;
  const vr = Math.hypot(W / 2, H / 2 / SQ) + 4;
  const c0x = Math.floor((wcx - vr) / CS), c1x = Math.floor((wcx + vr) / CS), c0y = Math.floor((wcy - vr) / CS), c1y = Math.floor((wcy + vr) / CS);
  ctx.transform(cam.a, cam.b, cam.c, cam.d, cam.e, cam.f);
  const half = CS / 2, cr = CS * 0.72;
  for (let cy = c0y; cy <= c1y; cy++) for (let cx = c0x; cx <= c1x; cx++) {
    const mx = cx * CS + half, my = cy * CS + half;
    const sx = scrX(mx, my), sy = scrY(mx, my);
    if (sx < -cr || sx > W + cr || sy < -cr || sy > H + cr) continue;
    const ch = getChunk(world, cx, cy, true);
    ch.used = V.frame;
    ctx.drawImage(ch.cv, ch.x0, ch.y0);
  }
  if (G.state !== 'attract') drawMarkers(ctx, run);
  ctx.setTransform(V.k, 0, 0, V.k, Math.round((cam.fx-1)*V.k), Math.round((cam.fy-1)*V.k));
  if ((V.frame & 127) === 0) trimChunks(world, 260);
  // --- gather sprites ---
  const GC = world.GC;
  const gx0 = Math.max(0, Math.floor((wcx - vr - 40 - world.gx0) / GC)), gx1 = Math.min(world.ggw - 1, Math.floor((wcx + vr + 40 - world.gx0) / GC));
  const gy0 = Math.max(0, Math.floor((wcy - vr - 40 - world.gy0) / GC)), gy1 = Math.min(world.ggh - 1, Math.floor((wcy + vr + 40 - world.gy0) / GC));
  let n = 0;
  const ox = world.ox, oy = world.oy, om = world.om, ofl = world.ofl, models = world.models;
  for (let gy = gy0; gy <= gy1; gy++) for (let gx = gx0; gx <= gx1; gx++) {
    const c = gy * world.ggw + gx;
    for (let j = world.gstart[c]; j < world.gstart[c + 1]; j++) {
      const o = world.gitems[j];
      if (om[o] < 0 || (ofl[o] & OB_GONE)) continue;
      const sx = scrX(ox[o], oy[o]), sy = scrY(ox[o], oy[o]);
      const b = models[om[o]].bake;
      if (sx < -b.ax || sx > W + b.ax || sy < -12 || sy > H + b.ay) continue;
      if (n >= 4000) break;
      _item[n] = o; _dx[n] = sx; _dy[n] = sy; _key[n] = sy; _ord[n] = n; n++;
    }
  }
  const nObj = n;
  // dynamic things: cars (-1), rivals (-100 and below), debris (-3 - index)
  const car = run.car;
  const csx = scrX(car.x, car.y), csy = scrY(car.x, car.y);
  _item[n] = -1; _dx[n] = csx; _dy[n] = csy; _key[n] = csy + 3; _ord[n] = n; n++;
  for (let j = 0; j < run.rivals.length; j++) {
    const r = run.rivals[j], x = scrX(r.x, r.y), y = scrY(r.x, r.y);
    if (x < -32 || x > W + 32 || y < -32 || y > H + 32) continue;
    _item[n] = -100 - j; _dx[n] = x; _dy[n] = y; _key[n] = y + 3; _ord[n] = n++;
  }
  for (let i = 0; i < debris.length; i++) { const d = debris[i]; _item[n] = -3 - i; _dx[n] = scrX(d.x, d.y); _dy[n] = scrY(d.x, d.y); _key[n] = _dy[n]; _ord[n] = n; n++; }
  _ord.length = n;
  _ord.sort((p, q) => _key[p] - _key[q]);
  // --- shadows ---
  const dark = world.tod.dark || 0;
  if (V.quality > 0) {
    const sx2 = V.shx; sx2.setTransform(1, 0, 0, 1, 0, 0); sx2.clearRect(0, 0, W, H);
    for (let i = 0; i < nObj; i++) { const o = _item[i]; drawBakedShadow(sx2, models[om[o]], _dx[i], _dy[i], world.orot[o] + cam.phi); }
    for (let i = 0; i < debris.length; i++) { const d = debris[i]; drawBakedShadow(sx2, d.m, scrX(d.x, d.y) + d.z * SH_DX, scrY(d.x, d.y) + d.z * SH_DY, d.rot + cam.phi); }
    for (const r of run.rivals) drawStackShadowLive(sx2, r.model, scrX(r.x,r.y), scrY(r.x,r.y), r.a + cam.phi, 0);
    if (car.sink < 0.2) drawStackShadowLive(sx2, car.model, csx, csy, car.a + cam.phi, car.z);
    ctx.globalAlpha = dark ? .16 : .3;
    ctx.drawImage(V.sh, 0, 0);
    ctx.globalAlpha = 1;
  }
  // --- sprites back to front ---
  let playerLayer;
  for (let q = 0; q < n; q++) {
    const i = _ord[q], o = _item[i];
    if (o >= 0) {
      const m = models[om[o]];
      drawBaked(ctx, m, _dx[i], _dy[i], world.orot[o] + cam.phi);
    } else if (o === -1) {
      if (car.sink > 0.2) continue;
      const jig = car.bump > 0.2 && (V.frame & 2) ? 1 : 0;
      playerLayer = drawStackLive(ctx, car.model, csx, csy - car.z - jig, car.a + cam.phi, {
        roll: car.roll, pitch: car.pitch + (car.air ? clamp(car.vz / 900, -0.12, 0.12) : 0),
        spread: 1 - car.squash * 0.25, capture: V.playerSprite, road: true, dark,
      });
    } else if (o <= -100) {
      const r = run.rivals[-100 - o];
      drawStackLive(ctx, r.model, _dx[i], _dy[i], r.a + cam.phi, { road: true, dark });
    } else {
      const d = debris[-3 - o];
      if (d.life < 0.5 && (V.frame & 1)) continue;
      drawBaked(ctx, d.m, _dx[i], _dy[i] - d.z, d.rot + cam.phi);
    }
  }
  drawParticles(ctx);
  // the car shows faintly through whatever stands in front of it
  if (playerLayer && car.sink < 0.2) {
    ctx.globalAlpha = 0.3;
    ctx.drawImage(V.playerSprite, playerLayer.x, playerLayer.y, playerLayer.size, playerLayer.size);
    ctx.globalAlpha = 1;
  }
  // --- light ---
  const tod = world.tod;
  if (tod.amb) {
    const lx = V.ltx;
    lx.setTransform(1, 0, 0, 1, 0, 0); lx.globalCompositeOperation = 'source-over';
    lx.fillStyle = 'rgb(' + tod.amb[0] + ',' + tod.amb[1] + ',' + tod.amb[2] + ')'; lx.fillRect(0, 0, W, H);
    if (tod.lights) {
      lx.globalCompositeOperation = 'lighter';
      const gs = glowSprite();
      for (let i = 0; i < nObj; i++) {
        const o = _item[i], g = modelGlow(models[om[o]]); if (!g) continue;
        const r = g[1]; lx.globalAlpha = 0.8; lx.drawImage(gs, _dx[i] - r, _dy[i] - g[2] - r * 0.8, r * 2, r * 1.6);
      }
      lx.globalAlpha = 1;
      // headlights lie on the ground
      const cs = Math.cos(car.a), sn = Math.sin(car.a);
      lx.setTransform(cam.a * cs + cam.c * sn, cam.b * cs + cam.d * sn, -cam.a * sn + cam.c * cs, -cam.b * sn + cam.d * cs, csx, csy);
      lx.drawImage(coneSprite(), 8, -100);
      lx.setTransform(1, 0, 0, 1, 0, 0);
      lx.globalAlpha = 0.55; lx.drawImage(gs, csx - 40, csy - 36, 80, 64); lx.globalAlpha = 1;
      if (car.brk > 0.1) { lx.globalAlpha = 0.5; lx.fillStyle = '#ff3020'; lx.beginPath(); lx.arc(csx - Math.cos(car.a + cam.phi) * 16, csy - Math.sin(car.a + cam.phi) * 16 * SQ, 14, 0, TAU); lx.fill(); lx.globalAlpha = 1; }
    }
    ctx.globalCompositeOperation = 'multiply'; ctx.drawImage(V.lt, 0, 0); ctx.globalCompositeOperation = 'source-over';
    if (tod.glow) { const g = ctx.createLinearGradient(0, 0, W, H * 0.6); g.addColorStop(0, 'rgba(' + tod.glow[0] + ',' + tod.glow[1] + ',' + tod.glow[2] + ',' + tod.glow[3] + ')'); g.addColorStop(1, 'rgba(255,120,60,0)'); ctx.fillStyle = g; ctx.fillRect(0, 0, W, H); }
  }
  if (G.state !== 'attract') drawSigns(ctx, run, scrX, scrY);
}

export function carEffects(G, dt) {
  const { car, state } = G.run;
  const ca = Math.cos(car.a), sa = Math.sin(car.a);
  const sliding = car.slip > 26;
  const wheelspin = car.thr > .5 && car.speed < 100 && state !== 'count';
  if (sliding && car.speed > 50 && Math.random() < .6) {
    spawnP(0, car.x - ca * 11, car.y - sa * 11, 2, car.vx * .2, car.vy * .2, 10, .5, 2, 6, '#e2e2e2');
  }
  if (car.speed > 15 && (sliding || wheelspin || car.hb || car.brk > .5)) {
    for (const side of [-5.5, 5.5]) for (const along of [-9, 9]) if (along < 0 || sliding) {
      stampGround(G.W, car.x + ca * along - sa * side, car.y + sa * along + ca * side, 2, 'rgba(18,18,22,.35)');
    }
  }
}
