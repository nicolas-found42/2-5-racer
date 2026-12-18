
// ---------- sprite stacking ----------
// Every slice is turned by the same angle, squashed vertically (the camera tilt),
// then lifted according to its height. Scenery is baked once per angle into an atlas;
// cars project their mesh live so they can roll, pitch and jump.
import { roadSprite } from './car_gpu.js';
import { projectMesh } from './car_mesh.js';
import { TAU, makeCanvas } from './util.js';

export const SQ = 0.72;
export const OUTLINE = [22, 20, 34];
export const OUTLINE_CSS = 'rgb(' + OUTLINE.join(',') + ')';
export const SH_DX = 0.55, SH_DY = 0.3;

export function bakeModel(m, N) {
  if (m.bake && m.bake.N === N) return m.bake;
  const { sw, sh, n, strip } = m;
  const R = Math.ceil(Math.hypot(sw, sh) / 2) + 1;
  const cw = 2 * R + 2, ch = Math.ceil(2 * R * SQ) + n + 3;
  const ax = R + 1, ay = ch - 2 - Math.ceil(R * SQ);
  const cols = Math.max(1, Math.min(N, Math.floor(1024 / cw)));
  const rows = Math.ceil(N / cols);
  const atlas = makeCanvas(cols * cw, rows * ch);
  const ctx = atlas.getContext('2d');
  ctx.imageSmoothingEnabled = false;
  for (let i = 0; i < N; i++) {
    const a = i / N * TAU, c = Math.cos(a), s = Math.sin(a);
    const ox = (i % cols) * cw + ax, oy = Math.floor(i / cols) * ch + ay;
    if (m.asset) {
      drawStackLive(ctx, m, ox, oy, a, { outline: false });
      continue;
    }
    for (let k = 0; k < n; k++) {
      ctx.setTransform(c, s * SQ, -s, c * SQ, ox, oy - k);
      ctx.drawImage(strip, k * sw, 0, sw, sh, -sw / 2, -sh / 2, sw, sh);
    }
  }
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  // harden alpha and outline the finished stack once
  const W = atlas.width, H = atlas.height;
  const img = ctx.getImageData(0, 0, W, H), d = img.data;
  const solid = new Uint8Array(W * H);
  for (let i = 0, p = 3; i < W * H; i++, p += 4) { if (d[p] > 110) { solid[i] = 1; d[p] = 255; } else d[p] = 0; }
  if (m.outline !== false) {
    const oa = m.outline === 'soft' ? 120 : 215;
    for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) {
      const i = y * W + x;
      if (!solid[i] && (solid[i - 1] || solid[i + 1] || solid[i - W] || solid[i + W])) {
        const p = i * 4; d[p] = OUTLINE[0]; d[p + 1] = OUTLINE[1]; d[p + 2] = OUTLINE[2]; d[p + 3] = oa;
      }
    }
  }
  ctx.putImageData(img, 0, 0);
  // shadow atlas: the silhouettes pushed sideways as they rise
  let shadow = null;
  if (m.shadow !== false) {
    let sil;
    if (strip) {
      sil = makeCanvas(strip.width, strip.height);
      const sx = sil.getContext('2d');
      sx.drawImage(strip, 0, 0); sx.globalCompositeOperation = 'source-in'; sx.fillStyle = '#000'; sx.fillRect(0, 0, sil.width, sil.height);
    }
    const ext = Math.ceil(n * SH_DX) + 1, exty = Math.ceil(n * SH_DY) + 1;
    const scw = 2 * R + 2 + ext, sch = Math.ceil(2 * R * SQ) + 2 + exty;
    const sax = R + 1, say = Math.ceil(R * SQ) + 1;
    const scols = Math.max(1, Math.min(N, Math.floor(1024 / scw))), srows = Math.ceil(N / scols);
    const sat = makeCanvas(scols * scw, srows * sch), c2 = sat.getContext('2d');
    c2.imageSmoothingEnabled = false;
    const step = n > 14 ? 2 : 1;
    for (let i = 0; i < N; i++) {
      const a = i / N * TAU, c = Math.cos(a), s = Math.sin(a);
      const ox = (i % scols) * scw + sax, oy = Math.floor(i / scols) * sch + say;
      if (m.asset) {
        drawStackShadowLive(c2, m, ox, oy, a);
        continue;
      }
      for (let k = 0; k < n; k += step) {
        c2.setTransform(c, s * SQ, -s, c * SQ, ox + Math.round(k * SH_DX), oy + Math.round(k * SH_DY));
        c2.drawImage(sil, k * sw, 0, sw, sh, -sw / 2, -sh / 2, sw, sh);
      }
    }
    shadow = { atlas: sat, cw: scw, ch: sch, ax: sax, ay: say, cols: scols };
  }
  m.bake = { atlas, cw, ch, ax, ay, cols, N, shadow };
  return m.bake;
}

export function bakeIndex(b, ang) {
  const i = Math.round(ang / TAU * b.N) % b.N;
  return i < 0 ? i + b.N : i;
}
export function drawBaked(ctx, m, sx, sy, ang) {
  const b = m.bake, i = bakeIndex(b, ang);
  ctx.drawImage(b.atlas, (i % b.cols) * b.cw, ((i / b.cols) | 0) * b.ch, b.cw, b.ch, Math.round(sx) - b.ax, Math.round(sy) - b.ay, b.cw, b.ch);
}
export function drawBakedShadow(ctx, m, sx, sy, ang) {
  const b = m.bake, s = b.shadow; if (!s) return;
  const i = bakeIndex(b, ang);
  ctx.drawImage(s.atlas, (i % s.cols) * s.cw, ((i / s.cols) | 0) * s.ch, s.cw, s.ch, Math.round(sx) - s.ax, Math.round(sy) - s.ay, s.cw, s.ch);
}

const UP = Math.sqrt(1 - SQ * SQ);
// Fit the whole turn, including antennae and the displaced shadow. Cache
// the extrema once per shell so changing paint cannot shift the preview.
const bounds = new WeakMap();
export function carPreview(m, width, height) {
  const { sx, sy } = m;
  const { cells } = m.asset.mesh;
  if (!bounds.has(cells)) {
    let top = 0, bottom = 0, side = 0;
    for (let i = 0; i < cells.length; i += 3) {
      const r = Math.hypot(cells[i] - (sx - 1) / 2, cells[i + 1] - (sy - 1) / 2);
      const z = cells[i + 2];
      top = Math.max(top, r * SQ + z * UP);
      bottom = Math.max(bottom, r * SQ + z * SH_DY);
      side = Math.max(side, r + z * SH_DX);
    }
    bounds.set(cells, { top, bottom, side });
  }
  const { top, bottom, side } = bounds.get(cells);
  const scale = .9 * Math.min(width / (2 * side + 4), height / (top + bottom + 4));
  return { x: width / 2, y: (height + (top - bottom) * scale) / 2, scale };
}

let scratch;
function projectShadow(m, ang) {
  const { sx, sy, sz } = m;
  const { cells } = m.asset.mesh;
  const required = 2 * Math.ceil(Math.hypot(sx, sy) / 2 + sz + 3);
  if (!scratch || scratch.size < required) {
    const size = required;
    const canvas = makeCanvas(size, size), ctx = canvas.getContext('2d');
    const image = ctx.createImageData(size, size);
    scratch = { canvas, ctx, image, size, pixels: new Uint32Array(image.data.buffer) };
  }
  const { canvas, ctx, image, pixels, size } = scratch;
  pixels.fill(0);
  const c = Math.cos(ang), s = Math.sin(ang);
  for (let i = 0; i < cells.length; i += 3) {
    const x = cells[i] - (sx - 1) / 2, y = cells[i + 1] - (sy - 1) / 2, z = cells[i + 2];
    const u = (size / 2 + x * c - y * s + z * SH_DX) | 0;
    const v = (size / 2 + (x * s + y * c) * SQ + z * SH_DY) | 0;
    const j = u + v * size - size - 1;
    pixels[j] = pixels[j + 1] = pixels[j + size] = pixels[j + size + 1] = 0xff000000;
  }
  ctx.putImageData(image, 0, 0);
  return canvas;
}

let outline;
export function drawStackLive(ctx, m, sx, sy, ang, options = {}) {
  if (!m.asset.mesh) return;
  const gpu = options.road && roadSprite(m, ang, options, SQ);
  const sprite = gpu || projectMesh(m, ang, options, SQ).canvas;
  const size = gpu ? 64 : sprite.width;
  const x = Math.round(sx) - size/2, y = Math.round(sy) - size/2;
  ctx.save();
  ctx.imageSmoothingEnabled = true;
  if (options.outline !== false) {
    if (!outline || outline.width !== sprite.width) outline = makeCanvas(sprite.width, sprite.height);
    const layer = outline.getContext('2d');
    layer.globalCompositeOperation = 'copy';
    layer.drawImage(sprite, 0, 0);
    layer.globalCompositeOperation = 'source-in';
    layer.fillStyle = OUTLINE_CSS;
    layer.fillRect(0, 0, sprite.width, sprite.height);
    for (const [dx,dy] of [[-1,0],[1,0],[0,-1],[0,1]]) ctx.drawImage(outline,x+dx,y+dy,size,size);
  }
  ctx.drawImage(sprite,x,y,size,size);
  ctx.restore();
  const capture = options.capture;
  if (capture) {
    if (capture.width !== sprite.width) capture.width = capture.height = sprite.width;
    const copy = capture.getContext('2d');
    copy.globalCompositeOperation = 'copy';
    copy.drawImage(sprite,0,0);
    return {x,y,size};
  }
}

export function drawStackShadowLive(ctx, m, sx, sy, ang, lift = 0, scale = m.worldScale) {
  const sprite = projectShadow(m, ang);
  const size = sprite.width * scale;
  ctx.drawImage(sprite, Math.round(sx + lift * SH_DX) - size / 2, Math.round(sy + lift * SH_DY) - size / 2, size, size);
}
