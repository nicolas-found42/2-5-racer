// Orthographic car rasterizer. Resolve coverage and visibility at subpixels
// before reducing to the final sprite. All paints share a single mesh.
import { makeCanvas } from './util.js';

export async function loadMesh(id) {
  const url = new URL('../data/cars/' + id + '.bin', import.meta.url);
  const response = await fetch(url, { signal: AbortSignal.timeout(10000) });
  if (!response.ok) throw new Error('Missing mesh ' + id);
  const stream = response.body.pipeThrough(new DecompressionStream('gzip'));
  return decodeMesh(await new Response(stream).arrayBuffer());
}

export function decodeMesh(buffer) {
  const data = new DataView(buffer);
  const count = data.getUint32(0, true), length = data.getUint32(4, true);
  const Index = count > 65535 ? Uint32Array : Uint16Array;
  if (length % 3 || buffer.byteLength !== 8 + Index.BYTES_PER_ELEMENT * length + count * 15 + 1024 + 1024 ** 2) {
    throw new Error('Invalid car mesh length');
  }
  const indices = new Index(buffer, 8, length);
  // Each 15-byte vertex has XYZ at 1/128 cell and normalized UV16,
  // followed by three color multipliers, a highlight and material flags.
  const vertices = new Float32Array(count * 10);
  let p = 8 + indices.byteLength;
  for (let i = 0; i < vertices.length; i += 10, p += 15) {
    for (let j = 0; j < 3; j++) vertices[i+j] = data.getUint16(p+2*j, true) / 128;
    vertices[i+3] = data.getUint16(p+6, true) / 64;
    vertices[i+4] = data.getUint16(p+8, true) / 64;
    for (let j = 0; j < 3; j++) vertices[i+5+j] = data.getUint8(p+10+j) / .8;
    vertices[i+8] = data.getUint8(p+13);
    vertices[i+9] = data.getUint8(p+14);
  }
  const palette = new Uint8Array(buffer, p, 1024);
  const atlas = new Uint8Array(buffer, p + 1024, 1024 * 1024);
  return { vertices, indices, palette, atlas };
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
          const w = (3 - Math.abs(row)) * (3 - Math.abs(col));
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
export function projectMesh(m, ang, { roll = 0, pitch = 0, spread = 1, scale = m.worldScale }, sq) {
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
  for (let i = 0; i < v.length; i += 10) {
    const z = v[i+2], x = v[i] - m.sx/2 + pitch*z, y = v[i+1] - m.sy/2 + roll*z;
    const across = x*s + y*c;
    projected[i] = size/2 + ss*(x*c - y*s);
    projected[i+1] = size/2 + ss*(across*sq - z*up*spread);
    projected[i+2] = across*up + z*sq*spread;
    left = Math.min(left, projected[i]);
    right = Math.max(right, projected[i]);
    top = Math.min(top, projected[i+1]);
    bottom = Math.max(bottom, projected[i+1]);
  }
  for (let t = 0; t < indices.length; t += 3) {
    const a = indices[t]*10, b = indices[t+1]*10, d = indices[t+2]*10;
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
      if (mode) {
        const u = (v[a+3]*wa + v[b+3]*wb + v[d+3]*wd) | 0;
        const w = (v[a+4]*wa + v[b+4]*wb + v[d+4]*wd) | 0;
        texel = atlas[(w & 1023)*1024 + (u & 1023)] * 4;
        if (palette[texel+3] < mode-1) continue;
      }
      depth[j] = z;
      const gloss = v[a+8]*wa + v[b+8]*wb + v[d+8]*wd;
      const offset = j * 4;
      for (let channel = 0; channel < 3; channel++) {
        const k = 5 + channel;
        const tint = v[a+k]*wa + v[b+k]*wb + v[d+k]*wd;
        pixels[offset+channel] = gloss + tint*(mode ? palette[texel+channel]/255 : 1);
      }
      pixels[offset+3] = 255;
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
