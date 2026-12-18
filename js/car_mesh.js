// Orthographic car rasterizer. Resolve coverage and visibility at subpixels
// before reducing to the final sprite. All paints share a single mesh.
import { makeCanvas } from './util.js';

// Versioned mesh bytes are shared by all paints. Keep the last validated copy
// available if the asset server goes offline, including across page reloads.
async function unpack(response, version) {
  const compressed = await response.arrayBuffer();
  if (globalThis.crypto?.subtle) {
    const hash = await crypto.subtle.digest('SHA-256', compressed);
    const prefix = Array.from(new Uint8Array(hash, 0, 8), b => b.toString(16).padStart(2, '0')).join('');
    if (prefix !== version) throw new Error('Car mesh checksum mismatch');
  }
  if (typeof DecompressionStream === 'function') {
    const stream = new Response(compressed).body.pipeThrough(new DecompressionStream('gzip'));
    return decodeMesh(await new Response(stream).arrayBuffer());
  }
  const { gunzipSync } = await import('./vendor/gunzip.js');
  return decodeMesh(gunzipSync(new Uint8Array(compressed)).buffer);
}

export async function loadMesh(id, version) {
  const url = new URL('../data/cars/' + id + '.bin?v=' + version, import.meta.url);
  let cache;
  try {
    cache = await caches.open('racer-car-meshes');
    const hit = await cache.match(url);
    if (hit) return await unpack(hit, version);
  } catch { /* Private browsing or a corrupt cache. Try the source. */ }
  for (let attempt = 0; ; attempt++) {
    try {
      const response = await fetch(url, { cache: attempt ? 'reload' : 'default', signal: AbortSignal.timeout(10000) });
      if (!response.ok) throw new Error('Missing mesh ' + id);
      const copy = cache && response.clone();
      const mesh = await unpack(response, version);
      if (cache) await cache.put(url, copy).catch(() => {});
      return mesh;
    } catch (error) {
      if (attempt) throw error;
    }
  }
}

export function decodeMesh(buffer) {
  const data = new DataView(buffer);
  const count = data.getUint32(4, true), length = data.getUint32(8, true), opaque = data.getUint32(12, true);
  const shadow = data.getUint32(16, true);
  if (data.getUint32(0) !== 0x43415233 || !shadow || shadow % 3 || !count || !length || length % 3 || opaque > length || opaque % 3 ||
      buffer.byteLength !== 20 + shadow + length * 4 + count * 18 + 1024 + 1024 ** 2) {
    throw new Error('Invalid CAR3 mesh');
  }
  const bytes = new Uint8Array(buffer);
  const indices = count > 65535 ? new Uint32Array(length) : new Uint16Array(length);
  let index = 0;
  for (let i = 0, p = 20; i < length; i++, p++) {
    const d = bytes[p] | bytes[p+length] << 8 | bytes[p+2*length] << 16 | bytes[p+3*length] << 24;
    index += (d >>> 1) ^ -(d & 1);
    if (index < 0 || index >= count) throw new Error('Invalid car index');
    indices[i] = index;
  }
  // Byte-plane deltas of XYZ16, UV16, RGB8, coat, flags and normal.
  let p = 20 + length * 4;
  const attrs = new Uint8Array(18);
  const vertices = new Float32Array(count * 13);
  for (let i = 0; i < vertices.length; i += 13, p++) {
    for (let j = 0; j < 18; j++) attrs[j] += bytes[p + j * count];
    for (let j = 0; j < 5; j++) vertices[i+j] = (attrs[j*2] + attrs[j*2+1]*256) / (j < 3 ? 128 : 64);
    for (let j = 0; j < 5; j++) vertices[i+5+j] = attrs[10+j];
    for (let j = 0; j < 3; j++) vertices[i+10+j] = attrs[15+j] / 127.5 - 1;
  }
  p += 17 * count;
  const palette = new Uint8Array(buffer, p, 1024);
  const atlas = new Uint8Array(buffer, p + 1024, 1024 * 1024);
  const samples = new Uint8Array(buffer, p + 1024 + atlas.length);
  const n = shadow / 3;
  const cells = new Uint8Array(n*3);
  for (let i = 0; i < n; i++) {
    cells[i*3] = samples[i];
    cells[i*3+1] = samples[i+n];
    cells[i*3+2] = samples[i+2*n];
  }
  return { vertices, indices, opaque, palette, atlas, cells };
}

// Resolve explicitly. Canvas drawImage can use a single bilinear tap even
// with high smoothing, skipping most of the samples on thin bright edges.
const SS = 3;
// A one-pixel tent filter smooths changes in coverage as a narrow strip
// moves across the sample grid. Resolve RGB with premultiplied coverage.
function resolve(samples, size, image, left, top, right, bottom) {
  const out = image.data;
  out.fill(0);
  for (let y = top; y <= bottom; y++) {
    for (let x = left; x <= right; x++) {
      let r = 0, g = 0, b = 0, weight = 0;
      const center = ((y * SS + 1) * size * SS + x * SS + 1) * 4;
      for (let row = -2; row <= 2; row++) {
        let p = center + row * size * SS * 4 - 8;
        for (let col = -2; col <= 2; col++, p += 4) {
          if (!samples[p+3]) continue;
          const w = (3 - Math.abs(row)) * (3 - Math.abs(col)) * samples[p+3] / 255;
          weight += w;
          r += samples[p] * w;
          g += samples[p+1] * w;
          b += samples[p+2] * w;
        }
      }
      const i = (y * size + x) * 4;
      if (weight) {
        out[i] = r / weight;
        out[i+1] = g / weight;
        out[i+2] = b / weight;
      }
      out[i+3] = 255 * weight / 81;
    }
  }
}

const targets = new Map();
let projected = new Float32Array(0);
export function projectMesh(m, ang, { roll = 0, pitch = 0, spread = 1, scale = m.worldScale, dark = 0 }, sq) {
  const { vertices: v, indices, palette, atlas } = m.asset.mesh;
  const ss = SS * scale;
  const radius = Math.hypot(m.sx, m.sy) / 2 + m.sz;
  const width = Math.ceil((radius * scale + 1) / 16) * 32;
  const size = width * SS;
  if (!targets.has(width)) {
    const canvas = makeCanvas(width, width), ctx = canvas.getContext('2d');
    targets.set(width, { canvas, ctx, image: ctx.createImageData(width, width),
      pixels: new Uint8ClampedArray(size * size * 4), depth: new Float32Array(size * size) });
  }
  const { canvas, ctx, image, depth, pixels } = targets.get(width);
  pixels.fill(0);
  depth.fill(-Infinity);
  const up = Math.sqrt(1 - sq * sq);
  const c = Math.cos(ang), s = Math.sin(ang);
  if (projected.length < v.length) projected = new Float32Array(v.length);
  let left = size, top = size, right = 0, bottom = 0;
  for (let i = 0; i < v.length; i += 13) {
    const z = v[i+2], x = v[i] - m.sx/2 + pitch*z, y = v[i+1] - m.sy/2 + roll*z;
    const across = x*s + y*c;
    projected[i] = size/2 + ss*(x*c - y*s);
    projected[i+1] = size/2 + ss*(across*sq - z*up*spread);
    projected[i+2] = across*up + z*sq*spread;
    const nx = v[i+10]*c - v[i+11]*s, ny = v[i+10]*s + v[i+11]*c, nz = v[i+12];
    const light = Math.max(0, -.35*nx - .38*ny + .86*nz);
    const eye = ny*up + nz*sq, facing = Math.abs(eye);
    const horizon = Math.min(1, Math.max(0, (2*eye*nz - sq + .16)/.66));
    const sky = horizon*horizon*(3-2*horizon);
    const sun = Math.max(0, 2*eye*(-.35*nx - .38*ny + .86*nz) + .38*up - .86*sq)**32;
    projected[i+6] = sky*(1-dark*.85);
    projected[i+3] = .73 + .36*light;
    projected[i+4] = v[i+8]/255 * (22*sun + 7*sky) * (1-dark*.7);
    projected[i+5] = .55 + .35*(1-Math.min(1,facing))**3;
    left = Math.min(left, projected[i]);
    right = Math.max(right, projected[i]);
    top = Math.min(top, projected[i+1]);
    bottom = Math.max(bottom, projected[i+1]);
  }
  for (let t = 0; t < indices.length; t += 3) {
    const a = indices[t]*13, b = indices[t+1]*13, d = indices[t+2]*13;
    const ax = projected[a], ay = projected[a+1];
    const bx = projected[b] - ax, by = projected[b+1] - ay;
    const dx = projected[d] - ax, dy = projected[d+1] - ay;
    const det = bx*dy - by*dx;
    if (Math.abs(det) < 1e-8) continue;
    const x0 = Math.ceil(ax + Math.min(0,bx,dx) - .5), x1 = ax + Math.max(0,bx,dx) - .5;
    const y0 = Math.ceil(ay + Math.min(0,by,dy) - .5), y1 = ay + Math.max(0,by,dy) - .5;
    // The high bit marks paintable faces. Zero means untextured in the
    // low bits, otherwise they store the alpha cutoff plus one.
    const flags = v[a+9], mode = flags & 127;
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
      const px = x+.5-ax, py = y+.5-ay;
      const wb = (px*dy - py*dx)/det, wd = (py*bx - px*by)/det, wa = 1-wb-wd;
      if (Math.min(wa,wb,wd) < -1e-7) continue;
      const j = x + size*y;
      const z = projected[a+2]*wa + projected[b+2]*wb + projected[d+2]*wd;
      // Stable order for coincident front and back faces despite float32 rounding.
      if (z <= depth[j] + .0001) continue;
      let texel = 0;
      if (mode && mode !== 127) {
        const u = (v[a+3]*wa + v[b+3]*wb + v[d+3]*wd) | 0;
        const w = (v[a+4]*wa + v[b+4]*wb + v[d+4]*wd) | 0;
        texel = atlas[(w & 1023)*1024 + (u & 1023)] * 4;
        if (palette[texel+3] < mode-1) continue;
      }
      depth[j] = z;
      const gloss = projected[a+4]*wa + projected[b+4]*wb + projected[d+4]*wd;
      const light = projected[a+3]*wa + projected[b+3]*wb + projected[d+3]*wd;
      const offset = j * 4;
      const glass = mode === 127;
      const alpha = glass ? projected[a+5]*wa + projected[b+5]*wb + projected[d+5]*wd : 1;
      const sky = glass ? projected[a+6]*wa + projected[b+6]*wb + projected[d+6]*wd : 0;
      const under = (1-alpha) * pixels[offset+3]/255;
      for (let channel = 0; channel < 3; channel++) {
        const k = 5 + channel;
        const tint = v[a+k]*wa + v[b+k]*wb + v[d+k]*wd;
        const shaded = gloss + sky*(.045+.05*channel)*255 + light*tint*(mode && !glass ? palette[texel+channel]/255 : 1);
        pixels[offset+channel] = (shaded*alpha + under*pixels[offset+channel]) / (alpha+under);
      }
      pixels[offset+3] = 255*(alpha+under);
      if (flags >= 128 && m.paint) {
        const r = pixels[offset], g = pixels[offset+1], b = pixels[offset+2];
        const max = Math.max(r,g,b);
        const [fr,fg,fb,min] = m.tint;
        if (max > min && Math.max(Math.abs(r/max-fr), Math.abs(g/max-fg), Math.abs(b/max-fb)) < .3) {
          const light = .38 + (.3*r + .59*g + .11*b)/255;
          pixels[offset] = (m.paint >> 16)*light;
          pixels[offset+1] = (m.paint >> 8 & 255)*light;
          pixels[offset+2] = (m.paint & 255)*light;
        }
      }
    }
  }
  resolve(pixels, width, image,
    Math.max(1, Math.floor(left/SS)-1), Math.max(1, Math.floor(top/SS)-1),
    Math.min(width-2, Math.ceil(right/SS)), Math.min(width-2, Math.ceil(bottom/SS)));
  ctx.putImageData(image, 0, 0);
  return { canvas, image };
}
