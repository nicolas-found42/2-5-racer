
// model gallery for checking art: open with #gallery or #gallery:car:2
import { makeCanvas } from './util.js';
import { CARS, carModel } from './cars.js';
import { MODEL_DEFS, getModel } from './models.js';
import { bakeModel, drawBaked, drawBakedShadow, drawStackLive, drawStackShadowLive, carPreview } from './stack.js';

const CARS_PER_PAGE = 24;

export async function runGallery() {
  const parts = location.hash.slice(1).split(':').slice(1);
  const last = parts.at(-1);
  const hasPage = last && /^\d+$/.test(last);
  const page = Math.max(1, hasPage ? parseInt(last, 10) : 1);
  const q = (hasPage ? parts.slice(0, -1) : parts).join(':');
  const names = Object.keys(MODEL_DEFS);
  const list = names.filter(n => !q || q.split(',').some(p => n.startsWith(p)));
  const cv = document.getElementById('game');
  const Z = 3, cell = 76, cols = 12;
  const items = [];
  const showCars = !q || q.includes('car');
  const totalPages = Math.max(1, Math.ceil(CARS.length / CARS_PER_PAGE));
  const clampedPage = Math.min(page, totalPages);
  if (showCars) {
    const start = (clampedPage - 1) * CARS_PER_PAGE;
    CARS.slice(start, start + CARS_PER_PAGE).forEach(c =>
      c.paints.forEach((p, pi) => items.push({ car: carModel(c.id, pi), name: c.name, paint: p.name }))
    );
  }
  list.forEach(name => items.push({ m: getModel(name, location.hash.includes('night')), name }));
  await Promise.all(items.map(({ car, m }) => (car || m).asset?.ready));
  const rows = Math.max(1, Math.ceil(items.length / cols));
  const off = makeCanvas(cols * cell, rows * (cell + 8) * 2);
  const ctx = off.getContext('2d'); ctx.imageSmoothingEnabled = false;
  ctx.fillStyle = '#5a9a48'; ctx.fillRect(0, 0, off.width, off.height);
  ctx.font = '7px monospace';
  items.forEach((it, i) => {
    if (it.car) return;
    bakeModel(it.m, it.m.Nang);
    for (let pass = 0; pass < 2; pass++) {
      const x = (i % cols) * cell + cell / 2, y = (Math.floor(i / cols) * 2 + pass) * (cell + 8) + cell - 8;
      const ang = pass ? 2.2 : 0.5;
      ctx.globalAlpha = 0.3;
      drawBakedShadow(ctx, it.m, x, y, ang);
      ctx.globalAlpha = 1;
      drawBaked(ctx, it.m, x, y, ang);
      ctx.fillStyle = '#000'; if (!pass) ctx.fillText(it.name, x - cell / 2 + 2, y + 14);
    }
  });
  cv.width = off.width * Z; cv.height = off.height * Z;
  const c2 = cv.getContext('2d'); c2.imageSmoothingEnabled = false; c2.drawImage(off, 0, 0, cv.width, cv.height);
  // Keep the car artwork at preview resolution on the final canvas.
  c2.textAlign = 'center';
  c2.fillStyle = '#111823';
  c2.font = 'bold 15px monospace';
  items.forEach(({ car, name, paint }, i) => {
    if (!car) return;
    const w = cell * Z, h = (cell + 8) * Z;
    const frame = carPreview(car, w, h - 24);
    const x = (i % cols) * w + frame.x, y = Math.floor(i / cols) * h * 2;
    for (const [pass, ang] of [0.5, 2.2].entries()) {
      const cy = y + pass * (h + 24) + frame.y;
      c2.globalAlpha = 0.3;
      drawStackShadowLive(c2, car, x, cy, ang, 0, frame.scale);
      c2.globalAlpha = 1;
      drawStackLive(c2, car, x, cy, ang, frame);
    }
    c2.fillText(name, x, y + h - 2, w - 8);
    c2.fillText(paint, x, y + h + 16);
  });
  const ui = document.getElementById('ui');
  if (ui && showCars && totalPages > 1) {
    const start = (clampedPage - 1) * CARS_PER_PAGE + 1;
    const end = Math.min(CARS.length, clampedPage * CARS_PER_PAGE);
    const go = p => {
      window.__ready = false;
      location.hash = '#gallery' + (q ? ':' + q : '') + ':' + p;
      runGallery();
    };
    ui.innerHTML = `<div style="position:fixed;right:12px;bottom:12px;z-index:9;pointer-events:auto;display:flex;align-items:center;gap:8px;padding:8px 12px;border-radius:4px;background:rgba(17,19,26,.9);border:1px solid rgba(255,255,255,.2);font:600 14px var(--body)">
      <button id="gal-prev" class="btn sm" ${clampedPage <= 1 ? 'disabled' : ''}>Prev</button>
      <span>Page ${clampedPage} / ${totalPages} (${start}–${end} of ${CARS.length})</span>
      <button id="gal-next" class="btn sm" ${clampedPage >= totalPages ? 'disabled' : ''}>Next</button>
    </div>`;
    document.getElementById('gal-prev').onclick = () => go(clampedPage - 1);
    document.getElementById('gal-next').onclick = () => go(clampedPage + 1);
  }
  window.__ready = true;
}

