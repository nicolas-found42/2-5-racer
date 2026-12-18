// Exercise the same generated data, paint masks and framing as the browser.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { gunzipSync as fallbackGunzip } from '../js/vendor/gunzip.js';
import { createHash } from 'node:crypto';
import { decodeMesh } from '../js/car_mesh.js';
import { CARS, carModel } from '../js/cars.js';
import { IMPORTED_CARS } from '../js/cars_data.js';
import { carPreview, SQ, SH_DX, SH_DY } from '../js/stack.js';

assert.ok(CARS.length >= 1262);
assert.deepEqual(Object.keys(IMPORTED_CARS).sort(), CARS.map(c => c.id).sort());
for (const { id, paints } of CARS) {
  const m = carModel(id);
  const { sx, sy, sz } = m;
  assert.ok(m.sw >= 14 && m.sw <= 52, id + ' road scale (' + m.sw + ')');
  const file = new URL('../data/cars/' + id + '.bin', import.meta.url);
  const bytes = readFileSync(file);
  assert.equal(createHash('sha256').update(bytes).digest('hex').slice(0,16), m.asset.version);
  const raw = new Uint8Array(gunzipSync(bytes));
  assert.deepEqual(fallbackGunzip(bytes), raw, id + ' fallback decompression');
  m.asset.mesh = decodeMesh(raw.buffer);
  const { vertices, indices, cells, opaque } = m.asset.mesh;
  assert.ok(cells.length && cells.length % 3 === 0);
  for (let i = 0; i < indices.length; i++) {
    assert.equal(vertices[indices[i]*13+9] === 127, i >= opaque, id + ' glazing order');
  }
  assert.ok(indices.length && indices.every(i => i < vertices.length / 13), id + ' triangle indices');
  // Dense meshes used to lose faces visible between the sampled headings.
  // This fixture also exercises indices beyond the 16-bit range.
  if (id === 'mcla_vp_mit_eclipse_99') {
    assert.equal(indices.length, 111302 * 3, 'Eclipse source triangle count');
    assert.ok(indices.some(i => i > 65535));
  }
  for (let i = 0; i < vertices.length; i += 13) {
    assert.ok(vertices[i] <= sx && vertices[i+1] <= sy && vertices[i+2] <= sz, id + ' mesh bounds');
  }
  let top = 0, bottom = 0, side = 0;
  for (let i = 0; i < cells.length; i += 3) {
    const x = cells[i], y = cells[i + 1], z = cells[i + 2];
    assert.ok(x < sx && y < sy && z < sz, id + ' cell bounds');
    assert.ok(!i || z >= cells[i - 1], id + ' slice order');
    const r = Math.hypot(x - (sx - 1) / 2, y - (sy - 1) / 2);
    top = Math.max(top, r * SQ + z * Math.sqrt(1 - SQ * SQ));
    bottom = Math.max(bottom, r * SQ + z * SH_DY);
    side = Math.max(side, r + z * SH_DX);
  }
  for (const [w, h] of [[240, 180], [64, 48]]) {
    const { x, y, scale } = carPreview(m, w, h);
    assert.ok(y - top * scale >= 2 && y + bottom * scale <= h - 2, id + ' vertical clipping');
    assert.ok(x - side * scale >= 2 && x + side * scale <= w - 2, id + ' horizontal clipping');
  }
  const variants = new Set();
  for (let p = 0; p < paints.length; p++) {
    const variant = carModel(id, p);
    assert.equal(variant.asset.mesh, m.asset.mesh);
    variants.add(variant.paint);
  }
  assert.equal(variants.size, paints.length, id + ' independent paint choices');
}
console.log(`PASS ${CARS.length} meshes, fallback decompression, glazing order, road scale and preview bounds`);
