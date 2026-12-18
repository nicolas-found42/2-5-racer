
// ---------- sprite stacking ----------
// Every slice is turned by the same angle, squashed vertically (the camera tilt),
// then lifted one pixel per level. Scenery is baked once per angle into an atlas;
// cars are stacked live every frame so they can roll, pitch and jump.
import { TAU, makeCanvas } from './util.js';
import { V } from './state.js';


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
    const sil = makeCanvas(strip.width, strip.height), sx = sil.getContext('2d');
    sx.drawImage(strip, 0, 0); sx.globalCompositeOperation = 'source-in'; sx.fillStyle = '#000'; sx.fillRect(0, 0, sil.width, sil.height);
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

// live stack with outline, for things that turn smoothly
// Canvas size is computed per-model from strip dimensions + slice count.
// Larger models (2x resolution imports) get proportionally larger canvases.
const _stackCanvases = {};
export function getStackCanvas(m) {
  const key = m.sw + 'x' + m.sh + 'x' + m.n;
  if (_stackCanvases[key]) return _stackCanvases[key];
  // Half-diagonal of a slice + stack height + shadow offset + outline margin
  const halfDiag = Math.ceil(Math.hypot(m.sw, m.sh) / 2);
  const cw = Math.max(96, halfDiag * 2 + Math.ceil(m.n * SH_DX) + 8);
  const ch = Math.max(96, halfDiag * 2 + m.n + Math.ceil(m.n * SH_DY) + 8);
  const cx = Math.ceil(cw / 2), cy = Math.ceil(ch * 0.62);
  const scr = makeCanvas(cw, ch), scrx = scr.getContext('2d');
  const sil = makeCanvas(cw, ch), silx = sil.getContext('2d');
  _stackCanvases[key] = { scr, scrx, sil, silx, cw, ch, cx, cy };
  return _stackCanvases[key];
}
export function drawStackLive(ctx, m, sx, sy, ang, o) {
  o = o || {};
  const { sw, sh, n, strip } = m;
  const { scr: _scr, scrx: _scrx, sil: _sil, silx: _silx, cw, ch, cx, cy } = getStackCanvas(m);
  const c = Math.cos(ang), s = Math.sin(ang);
  const roll = o.roll || 0, pitch = o.pitch || 0, sc = o.scale || 1;
  _scrx.setTransform(1, 0, 0, 1, 0, 0); _scrx.clearRect(0, 0, cw, ch); _scrx.imageSmoothingEnabled = false;
  for (let k = 0; k < n; k++) {
    // roll shifts upper slices across the car, pitch along it
    const lx = pitch * k, ly = roll * k;
    const ox = lx * c - ly * s, oy = (lx * s + ly * c) * SQ;
    _scrx.setTransform(c * sc, s * SQ * sc, -s * sc, c * SQ * sc, cx + ox, cy - k * (o.spread || 1) + oy);
    _scrx.drawImage(strip, k * sw, 0, sw, sh, -sw / 2, -sh / 2, sw, sh);
  }
  const X = Math.round(sx) - cx, Y = Math.round(sy) - cy;
  if (o.silhouette) {
    _silx.globalCompositeOperation = 'copy'; _silx.drawImage(_scr, 0, 0);
    _silx.globalCompositeOperation = 'source-in'; _silx.fillStyle = o.silhouette; _silx.fillRect(0, 0, cw, ch);
    ctx.drawImage(_sil, X, Y);
    return;
  }
  if (o.outline !== false) {
    _silx.globalCompositeOperation = 'copy'; _silx.drawImage(_scr, 0, 0);
    _silx.globalCompositeOperation = 'source-in'; _silx.fillStyle = OUTLINE_CSS; _silx.fillRect(0, 0, cw, ch);
    ctx.drawImage(_sil, X - 1, Y); ctx.drawImage(_sil, X + 1, Y); ctx.drawImage(_sil, X, Y - 1); ctx.drawImage(_sil, X, Y + 1);
  }
  ctx.drawImage(_scr, X, Y);
}
export function drawStackShadowLive(ctx, m, sx, sy, ang, lift) {
  const { sw, sh, n } = m;
  if (!m.sil) {
    m.sil = makeCanvas(m.strip.width, m.strip.height); const x = m.sil.getContext('2d');
    x.drawImage(m.strip, 0, 0); x.globalCompositeOperation = 'source-in'; x.fillStyle = '#000'; x.fillRect(0, 0, m.sil.width, m.sil.height);
  }
  const c = Math.cos(ang), s = Math.sin(ang);
  lift = lift || 0;
  for (let k = 0; k < n; k += 2) {
    ctx.setTransform(c, s * SQ, -s, c * SQ, Math.round(sx + (k + lift) * SH_DX), Math.round(sy + (k + lift) * SH_DY));
    ctx.drawImage(m.sil, k * sw, 0, sw, sh, -sw / 2, -sh / 2, sw, sh);
  }
  ctx.setTransform(1, 0, 0, 1, 0, 0);
}
