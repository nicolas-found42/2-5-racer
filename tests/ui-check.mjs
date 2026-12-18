#!/usr/bin/env node
// Headless Chrome checks for responsive UI layout, touch targets, accessible toggle state, and HUD collisions.
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import fs from 'node:fs/promises';
import fixture from './browser-fixture.cjs';
import net from 'node:net';
import os from 'node:os';
import path from 'node:path';
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

async function freePort() {
  return new Promise((resolve, reject) => {
    const s = net.createServer();
    s.once('error', reject);
    s.listen(0, '127.0.0.1', () => {
      const port = s.address().port;
      s.close(() => resolve(port));
    });
  });
}

async function findChrome() {
  const candidates = [
    process.env.CHROME_PATH,
    '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
    '/Applications/Chromium.app/Contents/MacOS/Chromium',
    '/usr/bin/google-chrome',
    '/usr/bin/chromium',
    '/usr/bin/chromium-browser',
    'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe',
  ].filter(Boolean);
  for (const candidate of candidates) {
    try { await fs.access(candidate); return candidate; } catch {}
  }
  throw new Error('Chrome/Chromium not found; set CHROME_PATH');
}

class CDP {
  constructor(ws) {
    this.ws = ws;
    this.nextId = 0;
    this.pending = new Map();
    this.errors = [];
    ws.onmessage = event => {
      const msg = JSON.parse(event.data);
      if (msg.id && this.pending.has(msg.id)) {
        const p = this.pending.get(msg.id);
        this.pending.delete(msg.id);
        clearTimeout(p.timer);
        if (msg.error) p.reject(new Error(msg.error.message));
        else p.resolve(msg.result);
      } else if (msg.method === 'Fetch.requestPaused') {
        this.fulfill(msg.params).catch(e => this.errors.push(e.message));
      } else if (msg.method === 'Runtime.exceptionThrown') {
        this.errors.push(msg.params.exceptionDetails.exception?.description || msg.params.exceptionDetails.text);
      }
    };
  }
  async fulfill({ requestId, request }) {
    const file = await fixture.asset(request.url).catch(() => null);
    return this.send('Fetch.fulfillRequest', {
      requestId, responseCode: file ? 200 : 404,
      responseHeaders: file ? [{ name: 'Content-Type', value: file.contentType }] : [],
      body: file?.body.toString('base64'),
    });
  }
  send(method, params = {}) {
    return new Promise((resolve, reject) => {
      const id = ++this.nextId;
      const timer = setTimeout(() => {
        this.pending.delete(id);
        reject(new Error(`CDP timeout: ${method}`));
      }, 30000);
      this.pending.set(id, { resolve, reject, timer });
      this.ws.send(JSON.stringify({ id, method, params }));
    });
  }
  async evaluate(expression, timeout = 30000) {
    const result = await this.send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true, timeout });
    if (result.exceptionDetails) {
      throw new Error(`page eval failed: ${result.exceptionDetails.exception?.description || result.exceptionDetails.text}`);
    }
    return result.result.value;
  }
  async viewport(width, height, mobile) {
    await this.send('Emulation.setDeviceMetricsOverride', { width, height, deviceScaleFactor: 1, mobile });
    await sleep(120);
  }
  async waitFor(expression, timeout = 20000) {
    const started = Date.now();
    while (Date.now() - started < timeout) {
      try {
        if (await this.evaluate(`(() => { try { return !!(${expression}); } catch { return false; } })()`)) return;
      } catch {}
      await sleep(100);
    }
    throw new Error(`timeout waiting for: ${expression}`);
  }
  close() {
    try { this.ws.close(); } catch {}
  }
}

async function stopChild(child) {
  if (!child || child.exitCode !== null) return;
  await new Promise(resolve => {
    const timer = setTimeout(() => { child.kill('SIGKILL'); resolve(); }, 3000);
    child.once('exit', () => { clearTimeout(timer); resolve(); });
    child.kill('SIGTERM');
  });
}

let chrome;
let cdp;
let profileDir;

try {
  const chromePath = await findChrome();
  const cdpPort = await freePort();
  profileDir = await fs.mkdtemp(path.join(os.tmpdir(), 'racer-ui-chrome-'));
  let chromeErr = '';
  chrome = spawn(chromePath, [
    '--headless=new', '--disable-gpu', '--no-first-run', '--no-default-browser-check',
    '--disable-extensions', '--disable-background-networking', '--disable-sync',
    '--mute-audio', '--hide-scrollbars',
    `--remote-debugging-port=${cdpPort}`, `--user-data-dir=${profileDir}`, 'about:blank',
  ], { stdio: ['ignore', 'ignore', 'pipe'] });
  chrome.stderr.setEncoding('utf8');
  chrome.stderr.on('data', d => { chromeErr += d; });

  let pageTarget;
  const t0 = Date.now();
  while (Date.now() - t0 < 10000 && !pageTarget) {
    try {
      const list = await (await fetch(`http://127.0.0.1:${cdpPort}/json`)).json();
      pageTarget = list.find(t => t.type === 'page' && t.webSocketDebuggerUrl);
    } catch {}
    if (!pageTarget) await sleep(100);
  }
  assert.ok(pageTarget, `Chrome did not expose a page target: ${chromeErr.slice(0, 500)}`);

  const ws = new WebSocket(pageTarget.webSocketDebuggerUrl);
  await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = reject; });
  cdp = new CDP(ws);
  await cdp.send('Runtime.enable');
  await cdp.send('Page.enable');
  await cdp.send('Network.enable');
  await cdp.send('Network.setCacheDisabled', { cacheDisabled: true });
  await cdp.send('Fetch.enable', { patterns: [{ urlPattern: 'https://racer.test/*' }] });
  await cdp.send('Page.addScriptToEvaluateOnNewDocument', { source: '(' + fixture.silence + ')()' });
  await cdp.send('Page.navigate', { url: fixture.url });
  await cdp.waitFor('window.__dbg && __dbg.G && __dbg.G.state === "attract"', 20000);
  await cdp.evaluate('Promise.race([document.fonts.ready.then(() => true), new Promise(r => setTimeout(() => r(true), 4000))])');

  // Typography is self-hosted: every face loads from this checkout and nothing is
  // fetched from a font CDN, so the condensed display type survives offline.
  await cdp.evaluate(`Promise.all([...document.fonts].map(f => f.load().catch(() => null)))`);
  const fontFaces = await cdp.evaluate(`(() => {
    const faces = [...document.fonts].map(f => ({ family: f.family.replace(/["']/g, ''), weight: f.weight, status: f.status }));
    const remote = performance.getEntriesByType('resource').map(r => r.name)
      .filter(url => !url.startsWith('https://racer.test/'));
    const wanted = [
      ['Saira Extra Condensed', '800'], ['Saira Extra Condensed', '900'],
      ['Barlow Semi Condensed', '400'], ['Barlow Semi Condensed', '500'],
      ['Barlow Semi Condensed', '600'], ['Barlow Semi Condensed', '700'], ['Silkscreen', '400'],
    ];
    return {
      loaded: faces.filter(f => f.status === 'loaded').length,
      remote,
      missing: wanted.filter(([family, weight]) => !faces.some(f => f.family === family && f.weight === weight && f.status === 'loaded')),
    };
  })()`);
  assert.deepEqual(fontFaces.missing, [], 'font faces did not load: ' + JSON.stringify(fontFaces.missing));
  assert.deepEqual(fontFaces.remote, [], 'third-party requests: ' + JSON.stringify(fontFaces.remote));
  assert.ok(await cdp.evaluate(`document.fonts.check('900 16px "Saira Extra Condensed"') && document.fonts.check('500 16px "Barlow Semi Condensed"') && document.fonts.check('400 12px "Silkscreen"')`));
  console.log(`PASS self-hosted fonts loaded (${fontFaces.loaded} faces), no third-party requests`);

  assert.ok(await cdp.evaluate('!window.AudioContext && !window.webkitAudioContext && !window.speechSynthesis'));
  // Bind the game's ES modules only in this isolated test page.
  await cdp.evaluate(`(async () => {
    const { Save, defaultSave } = await import('./js/career.js');
    const { UI } = await import('./js/ui.js');
    Object.assign(window, { Save, defaultSave, UI });
  })()`);
  const resetSave = () => cdp.evaluate(`(() => { localStorage.clear(); Save.d = defaultSave(); Save.store(); return true; })()`);
  const dialogRect = () => cdp.evaluate(`(() => {
    const el = document.querySelector('.dlg');
    const r = el.getBoundingClientRect();
    return { l: +r.left.toFixed(1), r: +r.right.toFixed(1), w: +r.width.toFixed(1), vw: innerWidth };
  })()`);
  const assertDialog = (rect, label) => {
    assert.ok(rect.l >= -0.5, `${label}: left ${rect.l} is outside viewport`);
    assert.ok(rect.r <= rect.vw + 0.5, `${label}: right ${rect.r} exceeds viewport ${rect.vw}`);
    assert.ok(Math.abs(rect.l - (rect.vw - rect.r)) <= 1.5, `${label}: not centered (left ${rect.l}, right inset ${(rect.vw - rect.r).toFixed(1)})`);
  };

  // An uncached download fails both automatic attempts. The picker and
  // shadows must only see a fulfilled promise once the full mesh is ready.
  await cdp.evaluate(`(async () => {
    const { IMPORTED_CARS } = await import('./js/cars_data.js');
    const { carModel } = await import('./js/cars.js');
    const id = Object.keys(IMPORTED_CARS).find(key => !IMPORTED_CARS[key].ready);
    const request = window.fetch;
    let failures = 0;
    window.fetch = (url, options) => {
      if (String(url).includes('/' + id + '.bin') && ++failures <= 2) return Promise.resolve(new Response(null, { status: 503 }));
      return request(url, options);
    };
    window.recovering = carModel(id);
    window.recovering.asset.ready.then(() => { window.recovered = true; window.fetch = request; });
  })()`);
  await cdp.waitFor('document.querySelector("dialog[open] #mesh-error")');
  assert.ok(await cdp.evaluate('!window.recovered && !recovering.asset.mesh'));
  await cdp.evaluate('document.querySelector("dialog[open] button").click()');
  await cdp.waitFor('window.recovered && recovering.asset.mesh && !document.querySelector("#mesh-error")');
  console.log('PASS test audio disabled and mesh available after retry');

  // At 36 px/m the source Cobra has a narrow grey line over blue glass.
  // Check peak red along its slope. Missing trim falls to 31, and the old
  // cell overdraw reached 171. The direct source projection spans 52–72.
  const trim = await cdp.evaluate(`(async () => {
    const { CARS, carModel } = await import('./js/cars.js');
    const { drawStackLive } = await import('./js/stack.js');
    const canvas = document.createElement('canvas');
    canvas.width = 240;
    canvas.height = 180;
    const ctx = canvas.getContext('2d', { willReadFrequently: true });
    // A detached pane exposes any transparency without a cabin behind it.
    const pane = {
      sx: 32, sy: 32, sz: 1, worldScale: 1, tint: [1, 1, 1, 0],
      asset: { mesh: {
        vertices: new Float32Array([ [0,0], [32,0], [16,32] ].flatMap(([x,y]) =>
          [x,y,0, 0,0, 20,40,60, 0,127, 0,0,1])),
        indices: new Uint16Array([0,1,2]), opaque: 0,
        palette: new Uint8Array(1024), atlas: new Uint8Array(1024*1024),
      } },
    };
    for (const road of [false, true]) {
      ctx.clearRect(0, 0, 240, 180);
      drawStackLive(ctx, pane, 120, 90, 0, { road, outline: false });
      const [r,,b,a] = ctx.getImageData(120,90,1,1).data;
      if (a !== 255 || b <= r) throw new Error('Expected opaque blue glass, alpha=' + a + ' road=' + road);
    }
    const missing = [];
    const sample = [
      ...CARS.slice(0, 25),
      ...['f350', 'crown_victoria', 'gt_simulation_a_f3n', 'gt_simulation_s_s4n',
        'gt4_dodg0009', 'gt4_jay_0001', 'mc3_vp_ducati_ss1000_04', 'mc3_vp_c_escalade_04',
        'mcla_vp_duc_999r_06', 'mcla_vpd_pon_gto_66'].map(id => CARS.find(c => c.id === id)).filter(Boolean),
    ];
    for (const { id, paints } of sample) {
      const model = carModel(id);
      await model.asset.ready;
      if (!model.asset.mesh) missing.push(id);
      const seen = new Set();
      for (let i = 0; i < paints.length; i++) {
        ctx.clearRect(0, 0, 240, 180);
        drawStackLive(ctx, carModel(id, i), 120, 117, Math.PI / 4, { scale: 1, outline: false });
        seen.add(canvas.toDataURL());
      }
      if (seen.size !== paints.length) throw new Error(id + ' duplicate rendered paints');
    }
    ctx.clearRect(0, 0, 240, 180);
    drawStackLive(ctx, carModel('gt4_ac_0014'), 120, 117, Math.PI / 4, { scale: 1, outline: false });
    const peaks = [];
    for (let x = 109; x <= 117; x++) {
      const y = Math.floor(112 - (x - 104) * .65);
      const d = ctx.getImageData(x, y - 1, 1, 3).data;
      peaks.push(Math.max(d[0], d[4], d[8]));
    }
    // The player silhouette must survive a ghost reusing the raster buffer.
    const capture = document.createElement('canvas');
    const pose = { roll: .22, pitch: -.3, spread: .75, outline: false };
    const player = carModel('mcla_vp_mit_eclipse_99');
    ctx.clearRect(0, 0, 240, 180);
    const { x, y } = drawStackLive(ctx, player, 120, 117, .4, { ...pose, capture });
    const expected = canvas.toDataURL();
    drawStackLive(ctx, carModel('mcla_vp_aud_r8_08'), 120, 117, .8, pose);
    ctx.clearRect(0, 0, 240, 180);
    ctx.drawImage(capture, x, y);
    if (expected !== canvas.toDataURL()) throw new Error('player sprite changed after ghost');
    return { missing, peaks };
  })()`);
  assert.deepEqual(trim.missing, []);
  assert.ok(trim.peaks.every(v => v >= 40 && v <= 85), 'fragmented windshield trim ' + trim.peaks);
  console.log('PASS all meshes loaded, distinct rendered paints, Cobra trim peaks', trim.peaks.join(','));

  // Title branding fits at 320 and 390.
  for (const [w, h] of [[320, 568], [390, 844]]) {
    await resetSave();
    await cdp.viewport(w, h, true);
    await cdp.evaluate(`UI.setTouch(true); UI.show('title');`);
    const title = await cdp.evaluate(`(() => {
      const box = sel => { const r = document.querySelector(sel).getBoundingClientRect(); return { l: +r.left.toFixed(1), r: +r.right.toFixed(1), w: +r.width.toFixed(1), vw: innerWidth }; };
      return { plate: box('.logo .plate'), h1: box('.logo h1'), dust: box('.logo .dust') };
    })()`);
    assert.ok(title.plate.r <= title.plate.vw + 0.5, `title ${w}: STREET plate right ${title.plate.r} > ${title.plate.vw}`);
    assert.ok(title.plate.l >= -0.5, `title ${w}: STREET plate left ${title.plate.l} < 0`);
    assert.ok(title.h1.r <= title.h1.vw + 0.5, `title ${w}: wordmark right ${title.h1.r} > ${title.h1.vw}`);
    assert.ok(title.dust.r <= title.dust.vw + 0.5, `title ${w}: dust right ${title.dust.r} > ${title.dust.vw}`);
    assert.ok(title.dust.l >= -0.5, `title ${w}: dust left ${title.dust.l} < 0`);
    // The hero mesh must upscale like the pixel city, and the wordmark must not
    // stack a synthetic italic on top of its own 9° skew.
    const titleStyle = await cdp.evaluate(`(() => {
      const hero = getComputedStyle(document.getElementById('hero'));
      const h1 = getComputedStyle(document.querySelector('.logo h1'));
      return { render: hero.imageRendering, filter: hero.filter, style: h1.fontStyle, transform: h1.transform };
    })()`);
    assert.ok(['pixelated', 'crisp-edges'].includes(titleStyle.render), `title ${w}: hero image-rendering is ${titleStyle.render}`);
    assert.equal(titleStyle.filter, 'none', `title ${w}: hero still carries a soft drop shadow`);
    assert.equal(titleStyle.style, 'normal', `title ${w}: wordmark adds synthetic italic to its skew`);
  }

  // Help and Pause dialogs stay inside and centered on mobile widths.
  for (const [w, h] of [[390, 844], [320, 568]]) {
    await cdp.viewport(w, h, true);
    await cdp.evaluate(`UI.setTouch(true); UI.show('help');`);
    assertDialog(await dialogRect(), `help dialog ${w}`);
  }

  // Settings Camera row, aria-pressed states, and minimum touch targets.
  for (const [w, h] of [[390, 844], [320, 568]]) {
    await resetSave();
    await cdp.viewport(w, h, true);
    await cdp.evaluate(`UI.setTouch(true); UI.show('settings', 'title');`);
    const s = await cdp.evaluate(`(() => {
      const opt = [...document.querySelectorAll('.opt')].find(o => o.querySelector('b')?.innerText === 'Camera');
      const div = opt.querySelector(':scope > div:first-child');
      const span = div.querySelector('span');
      const seg = opt.querySelector('.seg');
      const segR = seg.getBoundingClientRect();
      const buttons = [...document.querySelectorAll('.opt .seg button, .opt .btn.sm')].map(b => {
        const r = b.getBoundingClientRect();
        return { text: (b.innerText || '').trim(), w: +r.width.toFixed(1), h: +r.height.toFixed(1) };
      });
      const pressed = [...document.querySelectorAll('.opt .seg button')].map(b => ({
        k: b.dataset.k, v: b.dataset.v, on: b.classList.contains('on'), pressed: b.getAttribute('aria-pressed'),
      }));
      return {
        divW: +div.getBoundingClientRect().width.toFixed(1),
        spanW: +span.getBoundingClientRect().width.toFixed(1),
        lines: span.getClientRects().length,
        segL: +segR.left.toFixed(1), segR: +segR.right.toFixed(1), vw: innerWidth,
        buttons, pressed,
      };
    })()`);
    assert.ok(s.divW >= 200, `settings ${w}: Camera description column ${s.divW}px < 200px`);
    assert.ok(s.spanW >= 200, `settings ${w}: Camera description text width ${s.spanW}px < 200px`);
    assert.ok(s.lines <= 3, `settings ${w}: Camera description wraps to ${s.lines} lines`);
    assert.ok(s.segL >= -0.5 && s.segR <= s.vw + 0.5, `settings ${w}: Camera segmented control overflows (${s.segL}..${s.segR} / ${s.vw})`);
    for (const b of s.buttons) {
      assert.ok(b.w >= 44 && b.h >= 44, `settings ${w}: "${b.text}" target is ${b.w}x${b.h}, below 44x44`);
    }
    assert.ok(s.pressed.some(b => b.pressed === 'true'), `settings ${w}: no aria-pressed=true segment found`);
    for (const b of s.pressed) {
      assert.equal(b.pressed, String(b.on), `settings ${w}: ${b.k}=${b.v} aria-pressed=${b.pressed} does not match selected=${b.on}`);
    }
  }
  // Toggling a setting updates aria-pressed.
  await cdp.viewport(390, 844, true);
  await resetSave();
  await cdp.evaluate(`UI.setTouch(true); UI.show('settings', 'title');`);
  await cdp.evaluate(`document.querySelector('.opt .seg button[data-k="music"][data-v="0"]').click()`);
  await sleep(60);
  const musicPressed = await cdp.evaluate(`[...document.querySelectorAll('.opt .seg button[data-k="music"]')].map(b => [b.dataset.v, b.getAttribute('aria-pressed')])`);
  assert.deepEqual(musicPressed, [['1', 'false'], ['0', 'true']]);

  // Drive through the live input and fixed-step loop, including city collisions.
  await resetSave();
  await cdp.viewport(1280, 760, false);
  const journey = await cdp.evaluate(`(async () => {
    const { G } = __dbg;
    const { stepGame } = await import('./js/main.js');
    const { races, shops, angle, distance, nearby } = await import('./js/street.js');
    const { angDiff } = await import('./js/util.js');
    const click = action => document.querySelector('[data-a="' + action + '"]').click();
    const key = (code, down) => window.dispatchEvent(new KeyboardEvent(down ? 'keydown' : 'keyup', { code }));
    const settle = async () => {
      while (G.state === 'loading') await new Promise(requestAnimationFrame);
      UI.hud(G, .016);
    };
    G.film = true;
    UI.show('title');
    click('drive');
    click('go');
    await settle();
    key('KeyW', true);
    for (let i = 0; i < 100; i++) stepGame(1/60);
    key('KeyW', false);
    const results = [];
    for (const race of races) {
      // Only free-roam transfers between starts are staged.
      if (race !== races[0]) Object.assign(G.run.car, { x: race.x, y: race.y });
      if (nearby(G.run.car) !== race) throw Error('Missed start ' + race.name);
      UI.hud(G, .016);
      document.getElementById('action').click();
      await settle();
      const { run } = G;
      if (run.event !== race) throw Error('Failed to start ' + race.name);
      for (let i = 0; i < 1800 && G.state === 'race'; i++) {
        const car = run.car;
        const e = angDiff(angle(car, run.target), car.a + .14 * car.w);
        const v = Math.abs(e) > .24 ? 117 : Math.min(268, Math.sqrt(126 ** 2 + 460 * Math.max(0, distance(car, run.target) - 115)));
        key('KeyA', e < -.06);
        key('KeyD', e > .06);
        key('KeyW', car.speed < v);
        key('KeyS', car.speed > v + 10);
        stepGame(8/120);
      }
      for (const code of ['KeyA','KeyD','KeyW','KeyS']) key(code, false);
      if (!run.reward) throw Error('Stuck ' + race.name + ' at ' + run.gate);
      results.push([run.gate, run.reward.place, run.hits, Save.d.credits]);
      click('quit');
      await settle();
    }
    for (const shop of [shops[1], shops[0]]) {
      Object.assign(G.run.car, { x: shop.x, y: shop.y, a: -Math.PI/2 });
      key('KeyW', true);
      for (let i = 0; i < 75 && G.state === 'race'; i++) stepGame(1/60);
      key('KeyW', false);
      if (G.state !== 'paused') throw Error('Missed ' + shop.name);
      if (shop === shops[1]) {
        click('buy');
        click('home');
      } else {
        click('next');
        document.querySelectorAll('.swatch')[3].click();
        click('switch');
      }
      await settle();
    }
    const id = G.run.car.spec.id;
    Save.d = defaultSave();
    Save.load();
    const saved = [id, Save.d.car, Save.d.paint[id], Save.d.credits];
    document.getElementById('action').click();
    click('askSell');
    click('cancel');
    click('askSell');
    click('sell');
    const sold = [Save.d.car, Save.d.credits, Object.keys(Save.d.owned).length];
    G.film = false;
    return { results, saved, sold };
  })()`);
  assert.deepEqual(journey.results, [[5,1,0,3200], [6,1,0,8400], [9,1,0,16800]]);
  assert.deepEqual(journey.saved, ['49_coupe', '49_coupe', 3, 13800]);
  assert.deepEqual(journey.sold, ['mcla_vp_vw_golf_83', 15600, 1]);
  console.log('PASS Chrome career, drive-in shops, buy, paint, switch, save and sell', journey);

  // Garage paint swatches: targets and selected-state semantics.
  await resetSave();
  await cdp.evaluate(`(async()=>{ UI.setTouch(true); UI.enter((await import('./js/street.js')).shops[0]); })()`);
  const garage = await cdp.evaluate(`([...document.querySelectorAll('.swatch')].map(b => {
    const r = b.getBoundingClientRect();
    return { label: b.getAttribute('aria-label'), on: b.classList.contains('on'), pressed: b.getAttribute('aria-pressed'), w: +r.width.toFixed(1), h: +r.height.toFixed(1) };
  }))`);
  assert.equal(garage.length, 5);
  for (const sw of garage) {
    assert.ok(sw.w >= 44 && sw.h >= 44, `garage: ${sw.label} is ${sw.w}x${sw.h}, below 44x44`);
    assert.equal(sw.pressed, String(sw.on), `garage: ${sw.label} aria-pressed=${sw.pressed}, selected=${sw.on}`);
  }
  assert.equal(garage.filter(s => s.pressed === 'true').length, 1);
  await cdp.evaluate(`document.querySelectorAll('.swatch')[1].click()`);
  await sleep(60);
  const garageAfter = await cdp.evaluate(`[...document.querySelectorAll('.swatch')].map(b => [b.classList.contains('on'), b.getAttribute('aria-pressed')])`);
  assert.deepEqual(garageAfter[1], [true, 'true']);
  assert.deepEqual(garageAfter[0], [false, 'false']);

  // Dealer search and in-universe category filters across all 1,262 vehicles.
  await cdp.evaluate(`(async()=>{ UI.enter((await import('./js/street.js')).shops[1]); })()`);
  await sleep(60);
  const dealerInfo = await cdp.evaluate(`(() => {
    const chips = [...document.querySelectorAll('.chip')].map(b => {
      const r = b.getBoundingClientRect();
      return { text: b.textContent, w: +r.width.toFixed(1), h: +r.height.toFixed(1), pressed: b.getAttribute('aria-pressed') };
    });
    const uiText = document.getElementById('ui').innerText;
    const counter = document.querySelector('.ginfo .pix').textContent;
    document.querySelector('.chip[data-v="muscle"]').click();
    const muscleCounter = document.querySelector('.ginfo .pix').textContent;
    const input = document.getElementById('dealer-search');
    input.value = 'Crown Victoria';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    const foundName = document.querySelector('.ginfo h3').textContent;
    const foundCounter = document.querySelector('.ginfo .pix').textContent;
    const input2 = document.getElementById('dealer-search');
    input2.value = 'zzzz-no-such-car';
    input2.dispatchEvent(new Event('input', { bubbles: true }));
    const emptyText = document.querySelector('.dlg h2')?.textContent;
    document.querySelector('[data-a="dclear"]').click();
    const clearedCounter = document.querySelector('.ginfo .pix').textContent;
    return { chips, uiText, counter, muscleCounter, foundName, foundCounter, emptyText, clearedCounter };
  })()`);
  assert.equal(dealerInfo.chips.length, 7);
  for (const ch of dealerInfo.chips) assert.ok(ch.h >= 44, `dealer chip ${ch.text} height ${ch.h} < 44`);
  assert.ok(!/\b(FR2|GT1|GT4|MC3|MCLA|Ford Racing|Gran Turismo|Midnight Club)\b/i.test(dealerInfo.uiText), dealerInfo.uiText);
  assert.ok(dealerInfo.counter.includes('/ 1262'), dealerInfo.counter);
  assert.ok(/\/ \d+/.test(dealerInfo.muscleCounter) && !dealerInfo.muscleCounter.includes('/ 1262'), dealerInfo.muscleCounter);
  assert.equal(dealerInfo.foundName, 'Ford Crown Victoria');
  assert.ok(dealerInfo.foundCounter.includes('1 / 1'), dealerInfo.foundCounter);
  assert.equal(dealerInfo.emptyText, 'No cars found');
  assert.ok(dealerInfo.clearedCounter.includes('/ 1262'), dealerInfo.clearedCounter);
  console.log('PASS dealer search & category filters across 1262 vehicles (zero source-game traces)');

  // HUD at 320 with auto-accelerate off: no touch overlaps, no Reset/notes collision.
  await resetSave();
  await cdp.evaluate(`(() => {
    Save.d.set.auto = 0; Save.d.intro = true; Save.store();
    UI.setTouch(true);
    UI.show('title'); document.querySelector('[data-a=drive]').click();
  })()`);
  await cdp.waitFor(`window.__dbg.G.state === 'race' && document.getElementById('loading').hidden && !document.getElementById('hud').hidden`, 20000);
  await cdp.waitFor(`document.querySelector('#h-notes').textContent.includes('Harbor Run')`);
  const measureHud = () => cdp.evaluate(`(() => {
    const visible = el => {
      const r = el.getBoundingClientRect();
      return r.width > 0 && r.height > 0 && getComputedStyle(el).display !== 'none' && !el.closest('[hidden]');
    };
    const rect = el => {
      const r = el.getBoundingClientRect();
      return { l: +r.left.toFixed(1), r: +r.right.toFixed(1), t: +r.top.toFixed(1), b: +r.bottom.toFixed(1), w: +r.width.toFixed(1), h: +r.height.toFixed(1) };
    };
    const pads = [...document.querySelectorAll('#touch .tb')].filter(visible).map(el => ({ id: el.id, ...rect(el) }));
    const overlaps = [];
    for (let i = 0; i < pads.length; i++) {
      for (let j = i + 1; j < pads.length; j++) {
        const a = pads[i], b = pads[j];
        const ox = Math.min(a.r, b.r) - Math.max(a.l, b.l);
        const oy = Math.min(a.b, b.b) - Math.max(a.t, b.t);
        if (ox > 0.5 && oy > 0.5) overlaps.push([a.id, b.id, +ox.toFixed(1), +oy.toFixed(1)]);
      }
    }
    const reset = rect(document.getElementById('h-reset'));
    const notes = rect(document.getElementById('h-notes'));
    const collides = Math.min(reset.r, notes.r) - Math.max(reset.l, notes.l) > 0.5 &&
      Math.min(reset.b, notes.b) - Math.max(reset.t, notes.t) > 0.5;
    const labels = ['#h-ss', '#h-unit', '#h-reset', '#gps-label', '#t-brake span', '#t-gas span', '#t-hb span'];
    const undersized = labels.filter(sel => parseFloat(getComputedStyle(document.querySelector(sel)).fontSize) < 11);
    return { vw: innerWidth, vh: innerHeight, pads, overlaps, reset, notes, collides, undersized };
  })()`);
  for (const [w, h] of [[320, 568], [350, 568], [390, 844], [568, 320]]) {
    await cdp.viewport(w, h, true);
    await sleep(200);
    const hud = await measureHud();
    assert.deepEqual(hud.undersized, [], `hud ${w}: labels below 11px`);
    assert.equal(hud.pads.length, 5, `hud ${w}: expected 5 touch pads with auto=off, saw ${hud.pads.length}`);
    for (const p of hud.pads) {
      assert.ok(p.l >= -0.5 && p.r <= hud.vw + 0.5 && p.t >= -0.5 && p.b <= hud.vh + 0.5,
        `hud ${w}: ${p.id} outside viewport (${p.l},${p.t}..${p.r},${p.b} / ${hud.vw}x${hud.vh})`);
      assert.ok(p.w >= 44 && p.h >= 44, `hud ${w}: ${p.id} is ${p.w}x${p.h}, below 44x44`);
    }
    assert.deepEqual(hud.overlaps, [], `hud ${w}: overlapping touch pads ${JSON.stringify(hud.overlaps)}`);
    assert.equal(hud.collides, false, `hud ${w}: Reset ${JSON.stringify(hud.reset)} overlaps notes ${JSON.stringify(hud.notes)}`);
    assert.ok(hud.reset.h >= 44, `hud ${w}: Reset height ${hud.reset.h} < 44`);
  }

  // Pause dialog inside viewport while a stage is active.
  await cdp.viewport(320, 568, true);
  await cdp.evaluate(`document.getElementById('h-pause').click(); true`);
  await cdp.waitFor(`document.getElementById('ui').innerText.toLowerCase().includes('paused')`, 5000);
  const pauseRect = await dialogRect();
  assertDialog(pauseRect, 'pause dialog 320');
  assert.equal(cdp.errors.length, 0, `page errors: ${cdp.errors.join(' | ')}`);

  console.log('PASS ui-check: title fit, dialogs, settings wrapping, 44px targets, aria-pressed, HUD touch layout and 11px label floor');
} finally {
  cdp?.close();
  await stopChild(chrome);
  if (profileDir) await fs.rm(profileDir, { recursive: true, force: true });
}
