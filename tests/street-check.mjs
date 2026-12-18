import assert from 'node:assert/strict';
import { CARS, STARTER_CAR } from '../js/cars.js';
import { defaultSave } from '../js/career.js';
import { DT } from '../js/sim.js';
import { races, shops, inBay, nearby, roam, startRace, stepStreet, resetStreet,
  bankStreet, buy, sell, price, unlocked, won, nextRace, distance, angle } from '../js/street.js';
import { angDiff } from '../js/util.js';

// Flat pavement for handling measurements. The Chrome check uses the full city.
const pavement = { GC: 96, gx0: 0, gy0: 0, ggw: 0, ggh: 0 };
const gas = { steer: 0, thr: 1, brk: 0, hb: false };
function turn(speed, hb) {
  const run = roam(pavement, defaultSave()), car = run.car;
  car.vx = speed;
  for (let i = 0; i < 40; i++) stepStreet(run, { ...gas, steer: 1, hb });
  const { a, slip } = car;
  for (let i = 0; i < 60; i++) stepStreet(run, gas);
  assert.ok(car.slip < 2);
  return { a, slip };
}
const slow = turn(95, false), fast = turn(245, false), drift = turn(245, true);
assert.ok(fast.a < slow.a && drift.a > fast.a && drift.slip > fast.slip);
const run = roam(pavement, defaultSave());
assert.equal(nearby(run.car), shops[0]);
for (let n = 0; n < 250; n++) stepStreet(run, gas);
assert.equal(run.state, 'free');
assert.ok(run.car.x > races[0].x + 40);
const start = run.car.x;
for (let n = 0; n < 120; n++) stepStreet(run, { ...gas, thr: 0, brk: 1 });
assert.ok(run.car.vf < 0 && run.car.x - start < 105);
console.log('Steering at 95 and 245 units/s, handbrake at 245', slow, fast, drift);
for (const shop of shops) {
  const bay = roam(pavement, defaultSave(), { ...shop, a: -Math.PI/2 });
  for (let i = 0; i < 116; i++) stepStreet(bay, gas);
  assert.equal(inBay(bay.car), shop);
}

const data = defaultSave(), starter = CARS.find(c => c.id === STARTER_CAR);
assert.equal(sell(data, starter), false);
assert.equal(buy(data, CARS[0]), false);
for (const race of races) {
  assert.equal(nextRace(data), race);
  assert.equal(unlocked(data, race), true);
  const next = races[races.indexOf(race)+1];
  if (next) assert.equal(unlocked(data, next), false);
  for (const lose of [true, false, true]) {
    const raceRun = startRace(pavement, data, race);
    const { car, rivals } = raceRun;
    for (let n = 0; n < 300; n++) stepStreet(raceRun, gas);
    assert.equal(distance(car, race), 0);
    Object.assign(car, race.gates.at(-1));
    while (raceRun.state === 'count') stepStreet(raceRun, gas);
    stepStreet(raceRun, gas);
    assert.equal(raceRun.gate, 0);
    resetStreet(raceRun);
    assert.equal(distance(car, race), 0);
    if (lose) {
      for (let i = 0; i < 120 / DT && !rivals.every(r => r.finished); i++) {
        stepStreet(raceRun, { ...gas, thr: 0 });
      }
      assert.ok(rivals.every(r => r.finished && r.gate === race.gates.length));
    }
    let input;
    for (let i = 0; i < 100 / DT && raceRun.state !== 'done'; i++) {
      if (i % 8 === 0) {
        const error = angDiff(angle(car, raceRun.target), car.a + .14 * car.w);
        const max = Math.sqrt(126 ** 2 + 460 * Math.max(0, distance(car, raceRun.target) - 115));
        const target = Math.abs(error) > .24 ? 117 : Math.min(268, max);
        input = { steer: Math.abs(error) > .06 ? Math.sign(error) : 0,
          thr: Number(car.speed < target), brk: Number(car.speed > target + 10), hb: false };
      }
      stepStreet(raceRun, input);
    }
    assert.equal(raceRun.state, 'done');
    const before = data.credits;
    bankStreet(data, raceRun);
    bankStreet(data, raceRun);
    assert.equal(raceRun.reward.place, lose ? 3 : 1);
    assert.equal(data.credits - before, Math.round(race.prize * (lose ? .35 : 1)));
    console.log(race.name, 'P' + raceRun.reward.place, raceRun.t.toFixed(2), '+$' + raceRun.reward.pay);
    if (next) assert.equal(unlocked(data, next), won(data, race));
  }
  assert.ok(won(data, race));
}
const credits = data.credits;
assert.ok(buy(data, CARS[0]));
assert.equal(buy(data, CARS[0]), false);
assert.equal(data.car, STARTER_CAR);
data.car = CARS[0].id;
data.paint[data.car] = 2;
assert.ok(sell(data, CARS[0]));
assert.equal(data.car, STARTER_CAR);
assert.equal(data.paint[CARS[0].id], undefined);
assert.equal(data.credits, credits - price(CARS[0]) * .4);
console.log('PASS street handling, ordered gates, rivals, payouts, ownership and resale');
