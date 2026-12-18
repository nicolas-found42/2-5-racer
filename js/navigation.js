import { BLOCK, SIZE, places, shops, distance, angle } from './street.js';
import { TAU, clamp } from './util.js';

// Route along the current road to a cross street. Shops sit halfway along
// horizontal blocks and need a final approach from one of their ends.
export function route(car, target) {
  const grid = v => clamp(Math.round(v / BLOCK) * BLOCK, 0, SIZE);
  const x = grid(car.x), y = grid(car.y);
  const horizontal = Math.abs(car.y - y) <= Math.abs(car.x - x);
  const tx = shops.includes(target) ? grid(clamp(x, target.x - BLOCK / 2, target.x + BLOCK / 2)) : target.x;
  const bend = horizontal ? { x: tx, y } : { x, y: target.y };
  const points = [car, bend, { x: tx, y: target.y }, target];
  if (horizontal && y === target.y) return [car, target];
  return points.filter((p, i) => !i || i === 3 || distance(p, car) > 42);
}

export function drawMap(cv, run) {
  const ctx = cv.getContext('2d'), scale = cv.width / (SIZE + 420);
  ctx.setTransform(scale, 0, 0, scale, 210 * scale, 210 * scale);
  ctx.fillStyle = '#101622';
  ctx.fillRect(-210, -210, SIZE + 420, SIZE + 420);
  ctx.fillStyle = '#244661';
  ctx.fillRect(-210, SIZE + 88, SIZE + 420, 122);
  ctx.fillStyle = '#475469';
  for (let i = 0; i <= SIZE; i += BLOCK) {
    ctx.fillRect(-28, i - 28, SIZE + 56, 56);
    ctx.fillRect(i - 28, -28, 56, SIZE + 56);
  }
  const { car, target, event } = run;
  const color = target.color || '#ffd23f';
  const path = route(car, target);
  if (event) path.push(...event.gates.slice(run.gate + 1));
  ctx.beginPath();
  for (const p of path) ctx.lineTo(p.x, p.y);
  ctx.strokeStyle = color;
  ctx.lineWidth = 32;
  ctx.stroke();
  function dot(p, r, fill) {
    ctx.beginPath();
    ctx.arc(p.x, p.y, r, 0, TAU);
    ctx.fillStyle = fill;
    ctx.fill();
  }
  if (!event) for (const p of places) dot(p, 62, p.color);
  dot(target, 100, color);
  dot(target, 46, '#111827');
  if (!event && cv.id === 'atlas') {
    ctx.font = 'bold 92px monospace';
    ctx.textAlign = 'center';
    for (const p of places) {
      const y = p.y - (shops.includes(p) ? 148 : 0);
      if (shops.includes(p)) {
        ctx.strokeStyle = p.color;
        ctx.lineWidth = 16;
        ctx.beginPath();
        ctx.moveTo(p.x, y);
        ctx.lineTo(p.x, p.y);
        ctx.stroke();
      }
      dot({x:p.x, y}, 76, p.color);
      ctx.fillStyle = '#141828';
      ctx.fillText(p.gates ? p.id : p.name[0], p.x, y + 32);
    }
  }
  for (const r of run.rivals) dot(r, 47, '#ff6349');
  ctx.translate(car.x, car.y);
  ctx.rotate(car.a);
  ctx.fillStyle = '#fff';
  ctx.strokeStyle = '#0a0c11';
  ctx.lineWidth = 16;
  ctx.beginPath();
  ctx.moveTo(133, 0);
  ctx.lineTo(-90, 89);
  ctx.lineTo(-58, 0);
  ctx.lineTo(-90, -89);
  ctx.closePath();
  ctx.stroke();
  ctx.fill();
}

export function drawMarkers(ctx, run) {
  const { car, target, event } = run;
  const color = target.color || '#ffd23f';
  ctx.save();
  for (const p of event ? [target] : places) {
    if (distance(p, car) > 900 || shops.includes(p)) continue;
    ctx.save();
    ctx.translate(p.x, p.y);
    ctx.fillStyle = p.color || color;
    ctx.strokeStyle = ctx.fillStyle;
    ctx.lineWidth = 4;
    ctx.beginPath();
    ctx.arc(0, 0, 78, 0, TAU);
    ctx.stroke();
    ctx.globalAlpha = .14;
    ctx.fill();
    ctx.globalAlpha = 1;
    const next = event && event.gates[run.gate + 1];
    if (next) {
      ctx.rotate(angle(p, next));
      for (const x of [-13, 9]) {
        ctx.beginPath();
        ctx.moveTo(x - 9, -22);
        ctx.lineTo(x + 12, 0);
        ctx.lineTo(x - 9, 22);
        ctx.lineWidth = 9;
        ctx.stroke();
      }
    } else if (event) {
      ctx.font = 'bold 14px monospace';
      ctx.textAlign = 'center';
      ctx.fillText('FINISH', 0, 5);
    }
    ctx.restore();
  }
  const aim = route(car, target)[1];
  if (distance(car, target) > 80) {
    ctx.translate(car.x, car.y);
    ctx.rotate(angle(car, aim));
    ctx.fillStyle = color;
    ctx.beginPath();
    ctx.moveTo(64, 0);
    ctx.lineTo(43, -12);
    ctx.lineTo(48, 0);
    ctx.lineTo(43, 12);
    ctx.fill();
  }
  ctx.restore();
}

// Keep signs upright when the chase camera rotates past a storefront.
export function drawSigns(ctx, run, scrX, scrY) {
  if (run.event) return;
  ctx.save();
  ctx.font = 'bold 11px monospace';
  ctx.textAlign = 'center';
  for (const p of places) {
    if (distance(run.car, p) > 800) continue;
    const y = p.y - (p.gates ? 0 : 83);
    const u = Math.round(scrX(p.x, y)), v = Math.round(scrY(p.x, y)) - 18;
    ctx.fillStyle = '#101622';
    ctx.fillRect(u - 26, v - 12, 52, 18);
    ctx.fillStyle = p.color;
    ctx.fillRect(u - 26, v + 6, 52, 2);
    ctx.fillText(p.gates ? 'RACE ' + p.id : p.name.toUpperCase(), u, v + 1);
  }
  ctx.restore();
}
