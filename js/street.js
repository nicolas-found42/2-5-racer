// Street coordinates are shared by the road painter, GPS, gates and rivals.
import { clamp } from './util.js';
import { makeCar, stepCar, DT } from './sim.js';
import { CAR_BY_ID, carModel } from './cars.js';

export const BLOCK = 384, SIZE = 6 * BLOCK;
const point = ([x, y]) => ({ x: x * BLOCK, y: y * BLOCK });
export const distance = (a, b) => Math.hypot(a.x - b.x, a.y - b.y);
export const angle = (a, b) => Math.atan2(b.y - a.y, b.x - a.x);
export const shops = [
  { id: 'garage', name: 'Garage', color: '#63edca', ...point([1.5, 4]) },
  { id: 'dealer', name: 'Dealer', color: '#7fcaff', ...point([3.5, 4]) },
];
function race(name, number, prize, speed, points) {
  const [start, ...gates] = points.map(point);
  return { id: String(number), name, color: '#ffd23f', ...start, gates, speed, prize };
}
export const races = [
  race('Harbor Run', 1, 3200, 138, [[2,4],[4,4],[5,4],[5,6],[3,6],[1,6]]),
  race('Market Mile', 2, 5200, 182, [[1,5],[1,3],[1,1],[3,1],[3,3],[5,3],[5,1]]),
  race('Skyline Cup', 3, 8400, 228, [[5,0],[3,0],[0,0],[0,3],[2,3],[2,5],[4,5],[6,5],[6,2],[3,2]]),
];
export const places = [...races, ...shops];
export const won = (data, race) => data.street[race.id]?.place === 1;
export const unlocked = (data, place) => !place.gates || place === races[0] || won(data, races[races.indexOf(place) - 1]);
export const nextRace = data => races.find(r => !won(data, r)) || shops[0];
export const price = car => car.price;
export const resale = car => price(car) * 0.6;

export function buy(data, car) {
  if (data.owned[car.id] || price(car) > data.credits) return false;
  data.credits -= price(car);
  data.owned[car.id] = 1;
  return true;
}
export function sell(data, car) {
  const other = Object.keys(data.owned).find(id => id !== car.id && data.owned[id] && CAR_BY_ID[id]);
  if (!other || !data.owned[car.id]) return false;
  delete data.owned[car.id];
  delete data.paint[car.id];
  data.credits += resale(car);
  if (data.car === car.id) data.car = other;
  return true;
}

export function roam(W, data, location = shops[0]) {
  const car = makeCar(data.car, data.paint[data.car]);
  Object.assign(car, { x: location.x, y: location.y, a: location.a || 0 });
  return { W, car, state: 'free', t: 0, hits: 0, target: nextRace(data), rivals: [] };
}
export function nearby(car) {
  return places.find(p => distance(car, p) < (p.gates ? 104 : 88));
}
export function inBay(car) {
  return shops.find(p => Math.abs(car.x - p.x) < 34 && car.y < p.y - 62 && car.y > p.y - 108);
}
export function resetStreet(run) {
  if (run.state === 'count' || run.state === 'done') return;
  const { car, event, gate } = run;
  const p = event ? (gate ? event.gates[gate - 1] : event) : shops[0];
  if (event) run.t += 1;
  Object.assign(car, { x: p.x, y: p.y, a: event ? angle(p, event.gates[gate]) : 0,
    vx: 0, vy: 0, speed: 0, vf: 0, w: 0, steer: 0, _lerp: false });
}

// Follow offset lanes, rounding the last 64 units of each approach with
// a quadratic bend. Distances along the route drive both timing and pose.
function lane(event, offset) {
  const nodes = [event, ...event.gates], path = [];
  let length = 0;
  function append(x, y) {
    const prev = path.at(-1);
    if (prev) length += Math.hypot(x - prev.x, y - prev.y);
    path.push({ x, y, length });
  }
  for (let i = 0; i < nodes.length; i++) {
    const p = nodes[i];
    const a = i ? angle(nodes[i - 1], p) : angle(p, nodes[1]);
    const b = i + 1 < nodes.length ? angle(p, nodes[i + 1]) : a;
    const turn = Math.sin(b - a);
    const radius = 64 - offset * turn;
    const x = p.x - offset * (Math.sin(a) + turn * Math.cos(a));
    const y = p.y + offset * (Math.cos(a) - turn * Math.sin(a));
    if (!turn) append(x, y);
    else for (let j = 0; j <= 16; j++) {
      const t = j / 16, u = 1 - t;
      append(x + radius * (t*t*Math.cos(b) - u*u*Math.cos(a)),
             y + radius * (t*t*Math.sin(b) - u*u*Math.sin(a)));
    }
  }
  return path;
}

export function startRace(W, data, event) {
  const run = roam(W, data, event);
  run.event = event;
  run.car.a = angle(event, event.gates[0]);
  run.state = 'count';
  run.count = 3;
  run.gate = 0;
  run.target = event.gates[0];
  run.rivals = ['cobra', 'ford_gt'].map((id, i) => {
    const path = lane(event, i ? 28 : -28);
    return { ...path[0], a: run.car.a, path, segment: 1, travel: 0, gate: 0,
      speed: 0, pace: event.speed * (i ? 0.88 : 1), model: carModel(id, i ? 3 : 1) };
  });
  return run;
}

const inside = (p, gate) => distance(p, gate) < 80;
function driveRival(r, gates) {
  if (r.finished) return;
  const path = r.path;
  const toBend = path[r.segment].length - r.travel;
  const corner = r.segment + 1 < path.length && distance(path[r.segment], path[r.segment + 1]) < 20;
  const limit = corner ? Math.sqrt(88 ** 2 + 240 * toBend) : r.pace;
  r.speed = Math.min(r.speed + 105 * DT, r.pace, limit);
  r.travel += r.speed * DT;
  while (r.segment < path.length - 1 && path[r.segment].length < r.travel) r.segment++;
  const p = path[r.segment - 1], q = path[r.segment];
  const t = (r.travel - p.length) / (q.length - p.length);
  r.x = p.x + t * (q.x - p.x);
  r.y = p.y + t * (q.y - p.y);
  r.a = angle(p, q);
  if (inside(r, gates[r.gate])) r.finished = ++r.gate === gates.length;
}

export function position(run) {
  const d = distance(run.car, run.target);
  return 1 + run.rivals.filter(r => r.gate > run.gate ||
    (r.gate === run.gate && distance(r, run.target) < d)).length;
}
export function bankStreet(data, run) {
  if (run.state !== 'done' || run.reward) return;
  const { event, t } = run;
  const place = 1 + run.rivals.filter(r => r.finished).length;
  const pay = Math.round(event.prize * [0, 1, .6, .35][place]);
  const previous = data.street[event.id];
  data.credits += pay;
  data.street[event.id] = { place: Math.min(previous?.place ?? 3, place), time: Math.min(previous?.time ?? Infinity, t) };
  run.reward = { place, pay, firstWin: place === 1 && previous?.place !== 1 };
}

export function stepStreet(run, input, fx) {
  if (run.state === 'done') return;
  if (run.state === 'count') {
    const n = Math.ceil(run.count);
    run.count -= DT;
    if (Math.ceil(run.count) !== n) fx?.beep(n - 1);
    if (run.count <= 0) run.state = 'run';
    return;
  }
  run.t += DT;
  const { car, event } = run;
  stepCar(run, car, input, DT, fx);
  for (const axis of ['x', 'y']) {
    const bound = clamp(car[axis], -62, SIZE + 62);
    if (bound !== car[axis]) { car[axis] = bound; car['v' + axis] *= -0.2; }
  }
  if (!event) return;
  for (const r of run.rivals) driveRival(r, event.gates);
  if (!inside(car, run.target)) return;
  if (++run.gate === event.gates.length) {
    run.state = 'done';
    fx?.finish(run);
  } else {
    run.target = event.gates[run.gate];
    fx?.split(run, run.gate - 1);
  }
}
