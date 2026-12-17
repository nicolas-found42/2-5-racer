'use strict';

// ---------- voxel volumes that become sprite stacks ----------
// A Vox is a small 3D grid. toModel() cuts it into flat slices (one per z level),
// shades the visible faces, and lays the slices side by side in one strip canvas:
// ground slice on the left, top slice on the right.
class Vox {
  constructor(sx, sy, sz) {
    this.sx = sx; this.sy = sy; this.sz = sz;
    this.c = new Uint32Array(sx * sy * sz);
    this.f = new Uint8Array(sx * sy * sz); // 0 empty, 1 solid, 2 emissive (no shading), 3 flat (no side shading)
  }
  in(x, y, z) { return x >= 0 && y >= 0 && z >= 0 && x < this.sx && y < this.sy && z < this.sz; }
  i(x, y, z) { return x + this.sx * (y + this.sy * z); }
  get(x, y, z) { return this.in(x, y, z) ? this.f[this.i(x, y, z)] : 0; }
  col(x, y, z) { return this.c[this.i(x, y, z)]; }
  set(x, y, z, c, fl) {
    x |= 0; y |= 0; z |= 0;
    if (!this.in(x, y, z)) return;
    const i = this.i(x, y, z);
    if (typeof c === 'function') { c = c(x, y, z); if (c == null || c < 0) return; }
    this.c[i] = c; this.f[i] = fl || 1;
  }
  del(x, y, z) { if (this.in(x, y, z)) this.f[this.i(x | 0, y | 0, z | 0)] = 0; }
  box(x0, y0, z0, x1, y1, z1, c, fl) { // half open
    for (let z = z0; z < z1; z++) for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) this.set(x, y, z, c, fl);
    return this;
  }
  cut(x0, y0, z0, x1, y1, z1) {
    for (let z = z0; z < z1; z++) for (let y = y0; y < y1; y++) for (let x = x0; x < x1; x++) this.del(x, y, z);
    return this;
  }
  ell(cx, cy, cz, rx, ry, rz, c, fl) {
    for (let z = Math.floor(cz - rz); z <= Math.ceil(cz + rz); z++)
      for (let y = Math.floor(cy - ry); y <= Math.ceil(cy + ry); y++)
        for (let x = Math.floor(cx - rx); x <= Math.ceil(cx + rx); x++) {
          const dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry, dz = (z + 0.5 - cz) / rz;
          if (dx * dx + dy * dy + dz * dz <= 1) this.set(x, y, z, c, fl);
        }
    return this;
  }
  // vertical cylinder / cone: r may be a number or a function of t (0 at z0, 1 at z1)
  cyl(cx, cy, z0, z1, r, c, fl) {
    for (let z = z0; z < z1; z++) {
      const t = z1 - z0 > 1 ? (z - z0) / (z1 - z0 - 1) : 0;
      const rr = typeof r === 'function' ? r(t) : r;
      if (rr <= 0) continue;
      for (let y = Math.floor(cy - rr); y <= Math.ceil(cy + rr); y++)
        for (let x = Math.floor(cx - rr); x <= Math.ceil(cx + rr); x++) {
          const dx = x + 0.5 - cx, dy = y + 0.5 - cy;
          if (dx * dx + dy * dy <= rr * rr) this.set(x, y, z, c, fl);
        }
    }
    return this;
  }
  line(x0, y0, z0, x1, y1, z1, c, fl) {
    const n = Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0), Math.abs(z1 - z0), 1) * 2;
    for (let k = 0; k <= n; k++) { const t = k / n; this.set(Math.round(lerp(x0, x1, t)), Math.round(lerp(y0, y1, t)), Math.round(lerp(z0, z1, t)), c, fl); }
    return this;
  }
  // repaint visible voxels: fn(x,y,z,colour,top,side) -> new colour or undefined
  paint(fn) {
    for (let z = 0; z < this.sz; z++) for (let y = 0; y < this.sy; y++) for (let x = 0; x < this.sx; x++) {
      const i = this.i(x, y, z); if (!this.f[i]) continue;
      const top = !this.get(x, y, z + 1);
      const side = !this.get(x - 1, y, z) || !this.get(x + 1, y, z) || !this.get(x, y - 1, z) || !this.get(x, y + 1, z);
      if (!top && !side) continue;
      const r = fn(x, y, z, this.c[i], top, side);
      if (r != null) { if (r < 0) this.f[i] = 0; else this.c[i] = r; }
    }
    return this;
  }
  // snow on every upward face
  snow(amount, seed) {
    return this.paint((x, y, z, c, top) => (top && hashf(x, y, (seed || 7) + z) < amount) ? (hashf(x + 9, y, z) < 0.25 ? 0xdfeaf6 : 0xf7fbff) : null);
  }
  toModel(o) {
    o = o || {};
    const { sx, sy, sz } = this;
    const sw = sx + 2, sh = sy + 2;
    const strip = makeCanvas(sw * sz, sh);
    const ctx = strip.getContext('2d');
    const img = ctx.createImageData(sw * sz, sh);
    const d = img.data;
    const grain = o.grain || 0, lx = -0.55, ly = -0.83;
    let top = 0;
    for (let z = 0; z < sz; z++) for (let y = 0; y < sy; y++) for (let x = 0; x < sx; x++) {
      const i = this.i(x, y, z), fl = this.f[i]; if (!fl) continue;
      if (z > top) top = z;
      let c = this.c[i];
      if (fl !== 2) {
        const up = !this.get(x, y, z + 1);
        let nx = 0, ny = 0;
        if (!this.get(x - 1, y, z)) nx -= 1; if (!this.get(x + 1, y, z)) nx += 1;
        if (!this.get(x, y - 1, z)) ny -= 1; if (!this.get(x, y + 1, z)) ny += 1;
        let f;
        if (up) {
          f = 1.0;
          // contact shadow where a taller neighbour stands next to this top face
          let tall = 0;
          if (this.get(x - 1, y, z + 1)) tall++; if (this.get(x + 1, y, z + 1)) tall++;
          if (this.get(x, y - 1, z + 1)) tall++; if (this.get(x, y + 1, z + 1)) tall++;
          if (tall) f = 0.86;
          if (fl !== 3 && (nx || ny)) { const l = Math.hypot(nx, ny) || 1; f += 0.07 * (nx * lx + ny * ly) / l; }
        } else if (fl === 3) {
          f = 0.9;
        } else {
          const l = Math.hypot(nx, ny) || 1;
          f = 0.74 + 0.15 * (nx * lx + ny * ly) / l;
        }
        if (!o.noGround && z < 2 && !up) f *= 0.9;
        if (grain) f *= 1 + (hashf(x, y, z * 31 + 5) - 0.5) * grain;
        c = shadeCol(c, f);
      }
      const p = ((y + 1) * sw * sz + z * sw + x + 1) * 4;
      d[p] = (c >> 16) & 255; d[p + 1] = (c >> 8) & 255; d[p + 2] = c & 255; d[p + 3] = 255;
    }
    ctx.putImageData(img, 0, 0);
    return { strip, sw, sh, n: top + 1 };
  }
}
