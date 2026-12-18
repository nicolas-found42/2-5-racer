#!/usr/bin/env node
// Run with playwright-core and Chrome installed.
// node tests/race-performance.cjs 4 1 1200 1 2 3
const { chromium } = require('playwright-core');
const assert = require('node:assert/strict');
const { asset, silence, url } = require('./browser-fixture.cjs');
const [slowdown = '4', copies = '1', frames = '1200', ...stages] = process.argv.slice(2);
assert.ok(+frames > 100 && +copies >= 1 && +slowdown >= 1);

async function setup(browser) {
  const page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
  page.on('pageerror', error => { console.error(error); process.exitCode = 1; });
  const session = await page.context().newCDPSession(page);
  await page.addInitScript(silence);
  await page.context().route('https://racer.test/**', async route => {
    const response = await asset(route.request().url()).catch(() => ({ status: 404 }));
    await route.fulfill(response);
  });
  await page.goto(new URL('#test', url).href, { waitUntil: 'domcontentloaded' });
  await page.waitForFunction(() => window.__dbg?.G.state === 'attract');
  await page.evaluate(() => {
    if (window.AudioContext || window.webkitAudioContext || window.speechSynthesis) throw Error('Audio enabled');
    __dbg.G.film = true;
  });
  return { page, session };
}

async function prepare({page, session}, id) {
  await session.send('Emulation.setCPUThrottlingRate', { rate: 1 });
  await page.evaluate(async id => {
    const { Save } = await import('./js/career.js');
    const { drive } = await import('./js/main.js');
    const { races } = await import('./js/street.js');
    Save.d.car = 'mcla_vp_mit_eclipse_99';
    await drive(races.find(r => r.id === id));
    const { G } = __dbg;
    G.run.count = 0;
    if (![G.run.car, ...G.run.rivals].every(c => c.model.asset.mesh)) throw Error('Missing test car');
    Save.d.set.auto = 1;
  }, id);
  await session.send('Emulation.setCPUThrottlingRate', { rate: +slowdown });
}

function run({page}) {
  return page.evaluate(async frames => {
    const { G, V } = __dbg;
    const samples = [];
    const startFrame = V.frame;
    let prev, start;
    // Exercise the real requestAnimationFrame loop. Keep both rivals
    // visible even when a real rival would have fallen behind.
    G.film = false;
    for (let i = -120; i <= frames; i++) {
      await new Promise(requestAnimationFrame);
      const now = performance.now();
      if (i === 0) start = now;
      if (i > 0) samples.push(now-prev);
      prev = now;
      const car = G.run.car;
      G.run.rivals.forEach((r,j) => {
        r.finished = true;
        Object.assign(r, { x:car.x+(j ? 42 : -42), y:car.y-30, a:car.a+.33 });
      });
      if (G.state !== 'race' || !V.quality || document.hidden) throw Error('Invalid race sample');
    }
    G.film = true;
    samples.sort((a,b) => a-b);
    const percentile = p => +samples[Math.floor(frames*p)].toFixed(2);
    return {
      size:[V.cv.width,V.cv.height], draws:V.frame-startFrame,
      fps:+(1000*frames/(prev-start)).toFixed(2), median:percentile(.5),
      p95:percentile(.95), p99:percentile(.99), max:samples.at(-1).toFixed(2),
      late:samples.filter(x => x > 1000/120).length,
    };
  }, +frames);
}

(async () => {
  const browser = await chromium.launch({channel:'chrome', headless:true, args:['--mute-audio','--disable-frame-rate-limit','--disable-gpu-vsync']});
  try {
    console.log({chrome:browser.version(),slowdown,copies,frames});
    const sessions = await Promise.all(Array.from({length:+copies}, () => setup(browser)));
    for (const stage of stages.length ? stages : ['1','2','3']) {
      await Promise.all(sessions.map(s => prepare(s, stage)));
      const results = await Promise.all(sessions.map(run));
      console.log(stage, JSON.stringify(results));
      for (const result of results) {
        assert.deepEqual(result.size, [1920,1080]);
        assert.ok(result.draws >= +frames);
        if (result.fps < 120) process.exitCode = 1;
      }
    }
  } finally { await browser.close(); }
})();
