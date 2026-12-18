// Exercise the same generated data, paint masks and framing as the browser.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { decodeMesh } from '../js/car_mesh.js';
import { CARS, carModel } from '../js/cars.js';
import { IMPORTED_CARS } from '../js/cars_data.js';
import { carPreview, SQ, SH_DX, SH_DY } from '../js/stack.js';

assert.ok(CARS.length >= 25);
assert.deepEqual(Object.keys(IMPORTED_CARS).sort(), CARS.map(c => c.id).sort());
for (const { id, paints } of CARS) {
  const m = carModel(id);
  const { cells, colors, sx, sy, sz } = m;
  assert.ok(m.sw >= 25 && m.sw <= 45, id + ' road scale');
  assert.ok(cells.length && cells.length % 4 === 0);
  const file = new URL('../data/cars/' + id + '.bin', import.meta.url);
  const raw = new Uint8Array(gunzipSync(readFileSync(file)));
  const { vertices, indices } = decodeMesh(raw.buffer);
  assert.ok(indices.length && indices.every(i => i < vertices.length / 10), id + ' triangle indices');
  // Dense meshes used to lose faces visible between the sampled headings.
  // This fixture also exercises indices beyond the 16-bit range.
  if (id === 'mcla_vp_mit_eclipse_99') {
    assert.equal(indices.length, 111302 * 3, 'Eclipse source triangle count');
    assert.ok(indices.some(i => i > 65535));
  }
  for (let i = 0; i < vertices.length; i += 10) {
    assert.ok(vertices[i] <= sx && vertices[i+1] <= sy && vertices[i+2] <= sz, id + ' mesh bounds');
  }
  const used = new Set();
  let top = 0, bottom = 0, side = 0;
  for (let i = 0; i < cells.length; i += 4) {
    const x = cells[i], y = cells[i + 1], z = cells[i + 2], index = cells[i + 3];
    assert.ok(x < sx && y < sy && z < sz && index < colors.length, id + ' cell bounds');
    assert.ok(!i || z >= cells[i - 2], id + ' slice order');
    used.add(index);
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
    assert.equal(variant.cells, cells);
    for (const i of used) {
      if (i < IMPORTED_CARS[id].body) assert.equal(variant.colors[i], colors[i], id + ' trim');
    }
    variants.add(Array.from(used, i => variant.colors[i]).join());
  }
  assert.equal(variants.size, 5, id + ' distinct paints on occupied cells');
}
console.log(`PASS ${CARS.length} meshes, ${CARS.length * 5} paints, road scale and preview bounds`);
