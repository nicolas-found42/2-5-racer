import { makeCanvas, hashf } from './util.js';
import { SceneryPlacement } from './scenery_placement.js';
import { BLOCK, SIZE, shops } from './street.js';

export const CS = 128;
const HALF = 56;
function isPark(x, y) {
  return y < SIZE - BLOCK && (x / BLOCK + y / BLOCK * 3) % 7 === 2;
}

export function buildWorld() {
  const W = {
    theme: { ground: [0, 0x263954] }, seed: 37, night: true,
    tod: { amb: [203, 197, 232], dark: .32, lights: true, glow: [255, 160, 113, .08] },
    chunks: new Map(), models: [], modelIdx: {},
    ox: [], oy: [], orot: [], om: [], ofl: [], or: [], ohx: [], ohy: [],
  };
  const scenery = new SceneryPlacement(W);
  const add = scenery.add.bind(scenery);
  for (let y = 0; y < SIZE; y += BLOCK) for (let x = 0; x < SIZE; x += BLOCK) {
    const shop = shops.find(p => p.x === x + BLOCK / 2 && p.y === y + BLOCK);
    const downtown = y < BLOCK * 2, docks = y === SIZE - BLOCK;
    const park = isPark(x, y);
    for (let j = 0; j < 4; j++) for (let i = 0; i < 4; i++) {
      const u = x + 99 + i * 62, v = y + 99 + j * 62;
      if (shop && j >= 2 && (i === 1 || i === 2)) continue;
      const r = hashf(u, v, 29);
      if (shop && j === 3) {
        add('shop_jp', u, v, 0);
      } else if (park || (docks && j > 1)) {
        add(docks ? 'keitruck' : 'palm2', u, v, 0);
        if (park) add('palm0', u + 16, v + 12, 1);
      } else {
        const type = docks ? 5 : downtown ? 3 + Math.floor(2 * r) : Math.floor(3 * r);
        if (!downtown && !docks && r < .17) {
          add('villa_pink', u, v, 0);
          add('palm1', u + 18, v + 13, 1);
        } else add('block' + type, u, v, 0);
      }
    }
    for (let j = 0; j < 2; j++) for (const side of [65, BLOCK - 65]) {
      for (const t of [82, 130, 192, 254, 302]) {
        if (shop && !j && side > 192 && t === 192) continue;
        const model = t === 130 || t === 254 ? 'lamp' : 'palm' + Math.floor(scenery.rnd() * 3);
        add(model, x + (j ? side : t), y + (j ? t : side), j * Math.PI / 2);
      }
    }
    if (shop) {
      add('block5', shop.x, shop.y - 150, 0);
      for (const side of [-1, 1]) add('lamp', shop.x + side * 31, shop.y - 115, Math.PI / 2);
      for (const side of [-1, 1]) {
        add(side === 1 ? 'vending' : 'service', shop.x + side * 46, shop.y - 96, 0);
        add('cone', shop.x + side * 35, shop.y - 60, 0);
      }
    }
  }
  scenery.finalize();
  return W;
}

// Paint overlapping tiles in world coordinates so roads meet at tile seams.
function cityChunk(cx, cy) {
  const size = CS + 2, x0 = cx * CS - 1, y0 = cy * CS - 1;
  const cv = makeCanvas(size, size), ctx = cv.getContext('2d');
  ctx.save();
  ctx.translate(-x0, -y0);
  function rect(color, x, y, w, h) {
    ctx.fillStyle = color;
    ctx.fillRect(x, y, w, h);
  }
  rect('#236687', x0, y0, size, size);
  rect('#777c8b', -72, -72, SIZE + 144, SIZE + 144);
  for (let y = Math.floor((y0 - 72) / BLOCK) * BLOCK; y < y0 + size + 72; y += BLOCK) {
    for (let x = Math.floor((x0 - 72) / BLOCK) * BLOCK; x < x0 + size + 72; x += BLOCK) {
      if (x < 0 || y < 0 || x > SIZE || y > SIZE) continue;
      if (x < SIZE && y < SIZE) {
        rect('#b9bab6', x + HALF, y + HALF, BLOCK - HALF*2, BLOCK - HALF*2);
        rect('#929397', x + 59, y + 59, BLOCK - 118, BLOCK - 118);
        for (let i = 64; i < 324; i += 16) {
          rect('#848590', x + i, y + 59, 1, BLOCK - 118);
          rect('#848590', x + 59, y + i, BLOCK - 118, 1);
        }
        const park = isPark(x, y);
        rect(park ? '#497960' : '#696879', x + 74, y + 74, BLOCK - 148, BLOCK - 148);
      }
      rect('#464a59', x - HALF, y - HALF, HALF*2, HALF*2);
      for (let j = 0; j < 2; j++) {
        if ((j ? y : x) === SIZE) continue;
        ctx.save();
        ctx.translate(x, y);
        if (j) ctx.rotate(Math.PI / 2);
        rect('#464a59', HALF, -HALF, BLOCK - HALF*2, HALF*2);
        for (const side of [-1, 1]) {
          rect('#343948', HALF, side * 53 - 3, BLOCK - HALF*2, 6);
          rect('#ccc9bd', HALF, side * 48, BLOCK - HALF*2, 1);
          rect('#ebac48', 80, side * 2, BLOCK - 160, 1);
          for (let t = 88; t < BLOCK - 84; t += 32) rect('#bfc1c6', t, side * 25, 14, 1);
        }
        for (const t of [59, BLOCK - 71]) {
          for (let k = -47; k < 48; k += 8) rect('#a6a8b0', t, k, 12, 4);
        }
        ctx.restore();
      }
    }
  }
  for (const p of shops) {
    rect('#303849', p.x - 36, p.y - 110, 72, 55);
    rect(p.color, p.x - 33, p.y - 106, 66, 48);
    rect('#344553', p.x - 30, p.y - 103, 60, 45);
    for (const i of [-1, 1]) rect(p.color, p.x + 31*i, p.y - 62, 2, 15);
  }
  // Reflect light along the quay and mark the sea wall at the driving limit.
  for (let x = 0; x < SIZE; x += 24) {
    rect('#dfbf72', x, SIZE + 65, 12, 4);
    rect('#2e3c4f', x + 12, SIZE + 65, 12, 4);
  }
  for (let y = y0; y < y0 + size; y += 2) for (let x = x0; x < x0 + size; x += 2) {
    const r = hashf(x, y, 12);
    if (y > SIZE + 72 && r < .025) rect('#6abfc460', x, y, 10, 2);
    if (r < .22) rect(r < .11 ? '#00000010' : '#ffffff0c', x, y, 2, 2);
  }
  ctx.restore();
  return { cv, ctx, x0, y0, cx, cy, used: 0 };
}
export const chunkKey = (cx, cy) => (cx + 4096) * 8192 + (cy + 4096);
export function getChunk(W, cx, cy, make) {
  const k = chunkKey(cx, cy);
  let ch = W.chunks.get(k);
  if (!ch && make) { ch = cityChunk(cx, cy); W.chunks.set(k, ch); }
  return ch;
}
// paint a mark on the ground (skid marks, ruts)
export function stampGround(W, x, y, size, css) {
  const cx = Math.floor(x / CS), cy = Math.floor(y / CS);
  const ch = W.chunks.get(chunkKey(cx, cy)); if (!ch) return;
  ch.ctx.fillStyle = css;
  ch.ctx.fillRect(Math.round(x - ch.x0 - size / 2), Math.round(y - ch.y0 - size / 2), size, size);
}
export function trimChunks(W, max) {
  if (W.chunks.size <= max) return;
  const arr = [...W.chunks.entries()].sort((a, b) => a[1].used - b[1].used);
  for (let i = 0; i < arr.length - max; i++) { arr[i][1].cv.width = 0; W.chunks.delete(arr[i][0]); }
}
