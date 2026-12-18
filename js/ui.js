import { clamp, sign, cssCol, fmtTime } from './util.js';
import { G, V, cam } from './state.js';
import { CARS, CAR_BY_ID, carModel } from './cars.js';
import { drawStackLive, drawStackShadowLive, carPreview } from './stack.js';
import { Audio2 } from './audio.js';
import { Save } from './career.js';
import { drive } from './main.js';
import { drawMap } from './navigation.js';
import { topSpeed } from './sim.js';
import { places, shops, races, distance, nearby, position, won, unlocked, price, resale, buy, sell,
  nextRace, bankStreet, resetStreet } from './street.js';

export const UI = (() => {
  const $ = id => document.getElementById(id);
  const U = {};
  let screen = '', touchMode = false, settingsFrom = 'title', confirmReset = false;
  let toastT = 0, selected, selling = false, ang = .5, dealerCat = '', dealerQuery = '';
  const CATEGORIES = [['', 'All'], ['tuner', 'Tuner'], ['muscle', 'Muscle'], ['sport', 'Sport'], ['exotic', 'Exotic'], ['truck', 'Truck'], ['bike', 'Bike']];
  const CAT_LABEL = Object.fromEntries(CATEGORIES);
  const esc = s => String(s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  const dealerCars = () => {
    const q = dealerQuery.trim().toLowerCase();
    return CARS.filter(c => (!dealerCat || c.category === dealerCat) && (!q || c.name.toLowerCase().includes(q) || c.category.includes(q)));
  };
  const keys = {}, tb = {};
  const set = () => Save.d.set;
  const autoAccel = () => !!set().auto;
  const cash = n => '$' + n.toLocaleString('en-US');
  const speed = n => Math.round(n * 3.6 / 7.5 * (set().mph ? .621371 : 1));
  const owned = () => CARS.filter(c => Save.d.owned[c.id]);
  const wins = () => races.filter(r => won(Save.d, r)).length;
  const button = (action, text, cls = '', disabled = false) =>
    `<button class="btn ${cls}" data-a="${action}" ${disabled ? 'disabled' : ''}>${text}</button>`;
  const bar = (title, back, extra = `<span class="credits">${cash(Save.d.credits)}</span>`) =>
    `<header class="bar"><button class="back" aria-label="Back" data-a="${back}">←</button><h2>${title}</h2>${extra}</header>`;
  const dialog = body => `<section class="screen"><div class="panel dlg">${body}</div></section>`;

  function drawCar(cv, id, paint, a) {
    const m = carModel(id, paint);
    if (!m.asset.mesh) return;
    const c = cv.getContext('2d');
    c.imageSmoothingEnabled = false;
    c.clearRect(0, 0, cv.width, cv.height);
    const { x, y, scale } = carPreview(m, cv.width, cv.height);
    c.globalAlpha = .4;
    drawStackShadowLive(c, m, x, y, a, 0, scale);
    c.globalAlpha = 1;
    drawStackLive(c, m, x, y, a, { scale });
  }

  function showroom(dealer) {
    const cars = dealer ? dealerCars() : owned();
    if (cars.length && !cars.includes(selected)) selected = cars[0];
    const car = cars.length ? selected : null, id = car?.id, d = Save.d;
    const filters = dealer ? `<div class="dbar">
      <input id="dealer-search" type="search" value="${esc(dealerQuery)}" placeholder="Search ${CARS.length} vehicles…" aria-label="Search vehicles" autocomplete="off" spellcheck="false">
      <div class="dchips">${CATEGORIES.map(([cat, label]) =>
        `<button class="chip ${dealerCat === cat ? 'on' : ''}" data-a="dcat" data-v="${cat}" aria-pressed="${dealerCat === cat}">${label}</button>`).join('')}</div>
    </div>` : '';
    if (!car) {
      return `<section class="screen">${bar('Dealer', 'leave')}
        <div class="scroll"><div class="wrap">${filters}
          <div class="panel dlg"><h2>No cars found</h2><p>No cars match “${esc(dealerQuery)}”.</p>${button('dclear', 'Clear search', 'go')}</div>
        </div></div></section>`;
    }
    const paint = d.paint[id] || 0;
    const swatches = car.paints.map((p, i) =>
      `<button class="swatch ${i === paint ? 'on' : ''}" data-a="paint" data-v="${i}"
        aria-label="${p.name}" aria-pressed="${i === paint}" style="background:${cssCol(p.body)}"></button>`).join('');
    const controls = dealer
      ? button('buy', d.owned[id] ? 'In garage' : 'Buy · ' + cash(price(car)), 'go', d.owned[id] || d.credits < price(car)) +
        (d.owned[id] ? button('home', 'GPS to garage') : d.credits < price(car) ? `<p>Earn ${cash(price(car) - d.credits)} more to buy this car.</p>` : '')
      : selling
        ? `<p>Sell ${esc(car.name)} for ${cash(resale(car))}?</p>` + button('sell', 'Confirm sale') + button('cancel', 'Keep car', 'go')
        : `<div class="sw">${swatches}</div>` + button('switch', d.car === id ? 'Drive out' : 'Switch & drive', 'go') +
          button('askSell', cars.length > 1 ? 'Sell · ' + cash(resale(car)) : 'Keep one car', '', cars.length < 2);
    return `<section class="screen">${bar(dealer ? 'Dealer' : 'Garage', 'leave')}
      <div class="scroll"><div class="wrap">${filters}<div class="gar">
        <div class="turn">
          <button class="arr" aria-label="Previous car" data-a="prev" ${cars.length < 2 ? 'disabled' : ''}>‹</button>
          <canvas id="turn" width="432" height="324"></canvas>
          <button class="arr" aria-label="Next car" data-a="next" ${cars.length < 2 ? 'disabled' : ''}>›</button>
        </div>
        <div class="ginfo"><div class="pix">${cars.indexOf(car)+1} / ${cars.length} · ${dealer ? 'Showroom' : d.car === id ? 'Active car' : 'Owned'}</div>
          <h3>${esc(car.name)}</h3><p>${speed(topSpeed(car))} ${set().mph ? 'mph' : 'km/h'} · ${car.drive.toUpperCase()} · ${CAT_LABEL[car.category] || 'Street'} · ${car.paints[paint].name}</p>
          <div class="actions">${controls}</div>
        </div>
      </div></div></div></section>`;
  }

  const screens = {
    title() {
      const d = Save.d;
      return `<section class="screen clear" id="s-title">
        <div class="logo"><h1>2-5 Racer</h1><div class="dust"><i></i><i></i><i></i><i></i><span class="plate">STREET</span></div></div>
        <canvas id="hero" width="600" height="450"></canvas>
        <div class="tmenu"><div class="tstat"><b>${CAR_BY_ID[d.car].name}</b><b>${cash(d.credits)}</b><b>${wins()}/3 wins</b></div>
          ${button('drive', 'Free roam <small>Port Sol · ' + (wins() === 3 ? 'City champion' : nextRace(d).name) + '</small>', 'go')}
          <div class="row">${button('help','Controls','sm')}${button('settings','Settings','sm')}</div>
        </div></section>`;
    },
    help() {
      return dialog(`<h2>How to drive</h2>
        <div class="keys">${touchMode ? '<kbd>Arrows</kbd>Steer<kbd>Gas</kbd>Accelerate<kbd>Brake</kbd>Hold to reverse<kbd>Handbrake</kbd>Slide around a turn' :
          '<kbd>WASD / ↑↓←→</kbd>Drive and reverse<kbd>Space</kbd>Handbrake<kbd>R</kbd>Recover car<kbd>C</kbd>Camera<kbd>Esc</kbd>Pause'}
          <kbd>M / Map</kbd>Set a destination<kbd>E / Enter</kbd>Join a nearby race</div>
        <p>Follow the gold arrow. Beat both rivals through the checkpoints to open the next race. Every finish pays.</p>
        <p>Drive into the blue dealer bay to buy cars. Switch, paint or sell them at the green garage.</p>
        ${button('go', 'Drive', 'go')}`);
    },
    pause() {
      return dialog(`<span class="pix">${G.run.event?.name || 'Free roam'}</span><h2>Paused</h2>
        ${button('resume','Resume','go')}${G.run.event ? button('restart','Restart race') + button('quit','Leave race') : button('map','City map')}
        ${button('settings','Settings')}${button('title','Main menu')}`);
    },
    map() {
      const d = Save.d;
      return `<section class="screen">${bar('City map', 'resume')}
        <div class="scroll"><div class="wrap city"><canvas id="atlas" width="480" height="480"></canvas>
          <div class="destinations"><h3>Set GPS · ${wins()}/3 wins</h3>${places.map((p,i) => {
            const open = unlocked(d, p), best = d.street[p.id];
            const info = !open ? 'Win ' + races[i-1].name : p.gates ?
              cash(p.prize) + (best ? ' · Best P' + best.place + ' · ' + fmtTime(best.time) : ' · ' + p.gates.length + ' gates')
              : p === shops[0] ? 'Switch, sell or paint' : 'Buy a car';
            return `<button data-a="nav" data-v="${i}" style="border-color:${p.color}" ${open ? '' : 'disabled'}>
              <b>${p.gates ? p.id + ' · ' : ''}${p.name}</b><span>${info}</span></button>`;
          }).join('')}</div>
        </div></div></section>`;
    },
    results() {
      const { event, reward, t } = G.run;
      const next = races[races.indexOf(event) + 1];
      return dialog(`<span class="pix">${event.name} · ${fmtTime(t)}</span><h2>${['','1st','2nd','3rd'][reward.place]} place</h2>
        <strong class="credits">+${cash(reward.pay)} · Balance ${cash(Save.d.credits)}</strong>
        <p>${reward.firstWin ? next ? next.name + ' unlocked' : 'City champion! You won all three races.' :
          reward.place === 1 ? 'Race won' : 'Finish first to win this race.'}</p>
        ${button('quit','Free roam','go')}${button('restart','Race again')}`);
    },
    garage: () => showroom(false),
    dealer: () => showroom(true),
    settings(from) {
      if (from) settingsFrom = from;
      const s = set(), seg = (key, opts, val) => {
        const cur = String(val !== undefined ? val : s[key]);
        return '<div class="seg">' + opts.map(o => { const on = cur === String(o[0]); return '<button data-a="set" data-k="' + key + '" data-v="' + o[0] + '" class="' + (on ? 'on' : '') + '" aria-pressed="' + on + '">' + o[1] + '</button>'; }).join('') + '</div>';
      };
      const auto = autoAccel() ? 1 : 0;
      return '<section class="screen">' + bar('Settings', settingsFrom === 'pause' ? 'pause' : 'title', '<span></span>') + '<div class="scroll"><div class="set">' +
        '<div class="panel opt"><div><b>Volume</b></div><input id="vol" type="range" min="0" max="1" step="0.05" value="' + s.vol + '" aria-label="Volume"></div>' +
        '<div class="panel opt"><div><b>Menu music</b></div>' + seg('music', [[1, 'On'], [0, 'Off']]) + '</div>' +
        '<div class="panel opt"><div><b>Camera</b><span>Fixed keeps north up. Steady follows travel. Tight follows the nose.</span></div>' + seg('cam', [['fixed', 'Fixed'], ['chase', 'Steady'], ['tight', 'Tight']]) + '</div>' +
        '<div class="panel opt"><div><b>Auto accelerate</b><span>The car drives itself forward. You steer and brake</span></div>' + seg('auto', [[1, 'On'], [0, 'Off']], auto) + '</div>' +
        '<div class="panel opt"><div><b>Speed in</b></div>' + seg('mph', [[0, 'km/h'], [1, 'mph']]) + '</div>' +
        '<div class="panel opt"><div><b>Vibration</b><span>On phones that support it</span></div>' + seg('vib', [[1, 'On'], [0, 'Off']]) + '</div>' +
        '<div class="panel opt"><div><b>Shadows</b><span>Turn off if the game runs slowly</span></div>' + seg('gfx', [[1, 'On'], [0, 'Off']]) + '</div>' +
        '<div class="panel opt"><div><b>Full screen</b></div><button class="btn sm" data-a="full">Toggle</button></div>' +
        (settingsFrom === 'pause' ? '' : '<div class="panel opt"><div><b>Erase progress</b><span>' + (confirmReset ? 'This deletes every street result, car and credit.' : 'Restart your street career') + '</span></div>' + (confirmReset ? '<button class="btn sm" data-a="noerase">Keep</button><button class="btn sm" style="background:var(--bad);border-color:var(--bad);color:#2a0606" data-a="erase">Erase</button>' : '<button class="btn sm" data-a="askerase">Erase</button>') + '</div>') +
        '<p class="note" style="padding:6px 14px">Progress saves in this browser after every race or purchase' + (Save.cloud && Save.cloud.on ? ', and to your Claude account so other devices can pick it up.' : '.') + '</p></div></div></section>';
    },
  };

  function show(name, arg) {
    screen = name;
    $('hud').hidden = !!name;
    if (!Save.ok) toast('Saving unavailable');
    $('ui').innerHTML = name ? screens[name](arg) : '';
    Audio2.music(name === 'title' || name === 'settings');
    if (name) {
      Audio2.silence();
      for (const b of document.querySelectorAll('.tb.on')) b.classList.remove('on');
      for (const k in tb) tb[k] = 0;
    }
    if (name === 'map') drawMap($('atlas'), G.run);
    if (name === 'dealer') {
      const search = $('dealer-search');
      if (search) search.oninput = e => {
        const pos = e.target.selectionStart;
        dealerQuery = e.target.value;
        const list = dealerCars();
        if (list.length && !list.includes(selected)) selected = list[0];
        show('dealer');
        const next = $('dealer-search');
        if (next) { next.focus(); try { next.setSelectionRange(pos, pos); } catch {} }
      };
    }
    if (name === 'settings') $('vol').oninput = e => {
      set().vol = +e.target.value;
      Audio2.setVol(set().vol);
      Save.store();
    };
  }
  function pause() {
    if (G.state !== 'race') return;
    G.state = 'paused';
    show('pause');
  }
  function resume() {
    show('');
    G.state = 'race';
    G.last = performance.now();
  }
  U.enter = place => {
    G.state = 'paused';
    dealerCat = '';
    dealerQuery = '';
    selected = place === shops[0] ? CAR_BY_ID[Save.d.car] : CARS.find(c => !Save.d.owned[c.id]) || CARS[0];
    selling = false;
    show(place.id);
  };
  U.finish = run => {
    bankStreet(Save.d, run);
    Save.store();
    G.state = 'results';
    show('results');
  };
  function recover() {
    if (G.run.state === 'count') return;
    resetStreet(G.run);
    toast(G.run.event ? 'Recovered · +1 s' : 'Back at garage');
  }
  function interact() {
    if (G.state !== 'race' || G.run.event) return;
    const place = nearby(G.run.car);
    if (!place || !unlocked(Save.d, place)) return;
    if (place.gates) drive(place);
    else U.enter(place);
  }
  function map() {
    if (!G.run || G.run.event || (G.state !== 'race' && screen !== 'pause')) return;
    G.state = 'paused';
    show('map');
  }
  function act(a, v, el) {
    if (G.state === 'loading') return;
    Audio2.init();
    Audio2.click();
    const d = Save.d;
    switch (a) {
      case 'title': drive(null, undefined, true); break;
      case 'drive': if (!d.intro) show('help'); else drive(); break;
      case 'help': show('help'); break;
      case 'go': d.intro = true; Save.store(); drive(); break;
      case 'resume': resume(); break;
      case 'pause': show('pause'); break;
      case 'map': map(); break;
      case 'nav': G.run.target = places[+v]; resume(); break;
      case 'restart': drive(G.run.event); break;
      case 'quit': drive(null, G.run.car); break;
      case 'prev':
      case 'next': {
        const list = screen === 'garage' ? owned() : dealerCars();
        if (!list.length) break;
        selected = list[(list.indexOf(selected) + list.length + (a === 'prev' ? -1 : 1)) % list.length];
        selling = false;
        show(screen);
        break;
      }
      case 'dcat': {
        dealerCat = v || '';
        const list = dealerCars();
        if (list.length && !list.includes(selected)) selected = list[0];
        show('dealer');
        break;
      }
      case 'dclear': {
        dealerCat = '';
        dealerQuery = '';
        selected = CARS.find(c => !Save.d.owned[c.id]) || CARS[0];
        show('dealer');
        break;
      }
      case 'paint': d.paint[selected.id] = +v; Save.store(); show(screen); break;
      case 'buy':
        if (buy(d, selected)) {
          Save.store();
          Audio2.buy();
          show(screen);
          toast('Delivered to garage');
        }
        break;
      case 'askSell': selling = true; show(screen); break;
      case 'cancel': selling = false; show(screen); break;
      case 'sell':
        if (selling && sell(d, selected)) {
          Save.store();
          U.enter(shops[0]);
          toast('Car sold');
        }
        break;
      case 'switch': d.car = selected.id; Save.store(); drive(); break;
      case 'leave': drive(null, shops.find(p => p.id === screen)); break;
      case 'home': drive(null, shops[1]).then(() => { G.run.target = shops[0]; }); break;
      case 'settings': confirmReset = false; show('settings', screen); break;
      case 'set': {
        const y = document.querySelector('.scroll').scrollTop;
        set()[el.dataset.k] = isNaN(+v) ? v : +v;
        Save.store();
        applySettings();
        show('settings');
        document.querySelector('.scroll').scrollTop = y;
        break;
      }
      case 'askerase': confirmReset = true; show('settings'); break;
      case 'noerase': confirmReset = false; show('settings'); break;
      case 'erase': Save.reset(); confirmReset = false; applySettings(); drive(null, undefined, true); toast('Progress erased'); break;
      case 'full': try { if (document.fullscreenElement) document.exitFullscreen(); else $('stage').requestFullscreen().catch(() => toast('Full screen is not available here')); } catch (e) { toast('Full screen is not available here'); } break;
    }
  }
  function applySettings() {
    const s = set();
    Audio2.setVol(s.vol); Audio2.setMusic(s.music);
    cam.fixed = s.cam === 'fixed'; cam.tight = s.cam === 'tight'; V.quality = s.gfx ? 1 : 0;
    $('h-unit').textContent = s.mph ? 'mph' : 'km/h';
    const auto = autoAccel();
    $('touch').classList.toggle('auto', auto);
    $('touch').hidden = !touchMode;
    $('h-reset').hidden = !touchMode;
  }

  U.hud = (game, dt) => {
    if (toastT > 0 && (toastT -= dt) <= 0) $('toast').classList.remove('on');
    if (!game.run || game.state === 'loading') return;
    pollPad();
    const d = Save.d;
    if ($('turn') && selected) {
      ang += dt * .55;
      drawCar($('turn'), selected.id, d.paint[selected.id], ang);
    }
    const hero = $('hero');
    if (hero && !hero.dataset.drawn && carModel(d.car).asset.mesh) {
      drawCar(hero, d.car, d.paint[d.car], 2.62);
      hero.dataset.drawn = '1';
    }
    if (game.state !== 'race') return;
    const run = game.run, { event, car, target } = run;
    const near = !event && nearby(car);
    const open = near && unlocked(d, near);
    $('h-ss').textContent = event ? event.name + ' · P' + position(run) + '/3' : 'Free roam · ' + wins() + '/3 wins';
    $('h-time').textContent = event ? fmtTime(run.t) : cash(d.credits);
    $('h-speed').textContent = speed(car.speed);
    $('h-gear').textContent = car.vf < -1 ? 'R' : car.gear;
    $('h-prog').hidden = !event;
    if (event) $('h-prog').firstElementChild.style.width = 100 * run.gate / event.gates.length + '%';
    $('h-count').hidden = run.state !== 'count';
    $('h-count').textContent = Math.ceil(run.count);
    let label = target.name;
    if (event) {
      const next = event.gates[run.gate + 1];
      const prev = event.gates[run.gate - 1] || event;
      const turn = next && (target.x-prev.x)*(next.y-target.y) - (target.y-prev.y)*(next.x-target.x);
      const cue = !next ? 'Finish' : turn > 0 ? 'Right' : turn < 0 ? 'Left' : 'Straight';
      label = (run.gate + 1) + '/' + event.gates.length + ' · ' + cue;
    }
    $('h-notes').textContent = label + ' · ' + Math.round(distance(car, target) / 7.5) + ' m';
    $('h-notes').style.color = target.color || '#ffd23f';
    $('action').hidden = !near;
    if (near) {
      $('action').disabled = !open;
      $('action').textContent = !open ? 'Win ' + races[+near.id - 2].name :
        (touchMode ? '' : 'E · ') + (near.gates ? near.name + ' · ' + cash(near.prize) : 'Enter ' + near.name);
    }
    $('gps').disabled = !!event;
    $('gps-label').hidden = !!event;
    $('gps-label').textContent = touchMode ? 'Map' : 'Map · M';
    drawMap($('h-map'), run);
  };
  U.loading = on => { $('loading').hidden = !on; if (on) Audio2.silence(); };
  function toast(t) { const e = $('toast'); e.textContent = t; e.classList.add('on'); toastT = 1.8; }
  U.toast = toast;
  U.haptic = (ms) => { if (set().vib && touchMode && navigator.vibrate) { try { navigator.vibrate(ms); } catch (e) { /* no haptics */ } } };
  // ----- input -----
  let pad = { steer: 0, thr: 0, brk: 0, hb: false, on: false }, padPrev = {};
  function pollPad() {
    pad.on = false;
    if (!navigator.getGamepads) return;
    let gp = null; try { for (const g of navigator.getGamepads()) if (g && g.connected) { gp = g; break; } } catch (e) { return; }
    if (!gp) return;
    const dz = (v) => Math.abs(v) < 0.14 ? 0 : (v - sign(v) * 0.14) / 0.86, b = (i) => gp.buttons[i] ? gp.buttons[i].value : 0, pr = (i) => gp.buttons[i] && gp.buttons[i].pressed;
    pad.on = true;
    pad.steer = dz(gp.axes[0] || 0) + (pr(15) ? 1 : 0) - (pr(14) ? 1 : 0);
    pad.thr = Math.max(b(7), pr(0) ? 1 : 0); pad.brk = Math.max(b(6), pr(2) ? 1 : 0); pad.hb = pr(1) || pr(5);
    const edge = (i) => { const now = pr(i), was = padPrev[i]; padPrev[i] = now; return now && !was; };
    if (edge(9)) { if (G.state === 'race') pause(); else if (screen === 'pause') resume(); }
    if (edge(3) && G.state === 'race') recover();
    if (edge(4)) interact();
    if (edge(8)) { if (screen === 'map') resume(); else map(); }
    const dir = Number(edge(13) || edge(15)) - Number(edge(12) || edge(14));
    if (dir && screen) {
      const options = [...$('ui').querySelectorAll('button:not(:disabled)')];
      if (!options.length) return;
      const index = options.indexOf(document.activeElement);
      options[(index + dir + options.length) % options.length].focus();
    }
    if (edge(0) && screen) { const f = document.activeElement && document.activeElement.dataset && document.activeElement.dataset.a ? document.activeElement : $('ui').querySelector('.btn.go'); if (f) f.click(); }
  }
  U.readInput = (inp) => {
    const auto = autoAccel();
    let steer = (keys.right || tb.right ? 1 : 0) - (keys.left || tb.left ? 1 : 0);
    let brk = keys.down || tb.brake ? 1 : 0, thr = keys.up || tb.gas ? 1 : 0, hb = !!(keys.hb || tb.hb);
    if (pad.on) { if (Math.abs(pad.steer) > Math.abs(steer)) steer = clamp(pad.steer, -1, 1); thr = Math.max(thr, pad.thr); brk = Math.max(brk, pad.brk); hb = hb || pad.hb; }
    if (auto && !brk && !hb) thr = 1;
    if (auto && hb) thr = Math.max(thr, 0.6);
    inp.steer = steer; inp.thr = thr; inp.brk = brk; inp.hb = hb;
  };
  const KEYMAP = { ArrowLeft: 'left', KeyA: 'left', ArrowRight: 'right', KeyD: 'right', ArrowUp: 'up', KeyW: 'up', ArrowDown: 'down', KeyS: 'down', Space: 'hb', ShiftLeft: 'hb', ShiftRight: 'hb' };
  function bindInput() {
    window.addEventListener('keydown', (e) => {
      const typing = e.target && (e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA');
      if (typing) {
        if (e.code === 'Escape') e.target.blur();
        return;
      }
      const k = KEYMAP[e.code];
      const racing = G.state === 'race';
      if (k && racing) { keys[k] = true; e.preventDefault(); }
      if (e.repeat) return;
      if (G.state === 'loading') return;
      if (screen === 'help' && e.code === 'Escape') return show('title');
      if (e.code === 'Escape' || e.code === 'KeyP') { if (racing) pause(); else if (G.state === 'paused' && screen === 'pause') resume(); else if (screen && screen !== 'title') { const b = $('ui').querySelector('.back'); if (b) b.click(); } }
      else if (e.code === 'KeyM') { if (screen === 'map') resume(); else map(); }
      else if (racing && (e.code === 'KeyE' || e.code === 'Enter')) { e.preventDefault(); interact(); }
      else if (e.code === 'KeyR' && racing) { recover(); }
      else if (e.code === 'KeyC' && racing) { set().cam = ({ fixed: 'chase', chase: 'tight', tight: 'fixed' })[set().cam] || 'chase'; Save.store(); applySettings(); toast(({ chase: 'Steady camera', tight: 'Tight camera', fixed: 'Fixed camera' })[set().cam]); }
      Audio2.init();
    });
    window.addEventListener('keyup', (e) => { const k = KEYMAP[e.code]; if (k) keys[k] = false; });
    window.addEventListener('blur', () => { for (const k in keys) keys[k] = false; for (const k in tb) tb[k] = 0; });
    document.addEventListener('visibilitychange', () => { if (document.hidden) { if (G.state === 'race') pause(); Audio2.suspend(true); } else Audio2.suspend(false); });
    $('ui').addEventListener('click', (e) => { const el = e.target.closest('[data-a]'); if (el && !el.disabled) act(el.dataset.a, el.dataset.v, el); });
    $('action').onclick = interact;
    $('gps').onclick = map;
    $('h-pause').addEventListener('click', () => { Audio2.init(); pause(); });
    $('h-reset').addEventListener('click', () => { if (G.state === 'race') { recover(); } });
    const setTouch = () => { if (!touchMode) { touchMode = true; applySettings(); } };
    window.addEventListener('touchstart', setTouch, { passive: true });
    if (window.matchMedia && matchMedia('(pointer:coarse)').matches) touchMode = true;
    // steering pad: one thumb can slide between the two arrows
    const steerIds = {};
    const steerAt = (x) => { const l = $('t-left').getBoundingClientRect(), r = $('t-right').getBoundingClientRect(); const mid = (l.right + r.left) / 2; return x < mid ? 'left' : 'right'; };
    const refreshSteer = () => { tb.left = tb.right = 0; for (const id in steerIds) tb[steerIds[id]] = 1; $('t-left').classList.toggle('on', !!tb.left); $('t-right').classList.toggle('on', !!tb.right); };
    for (const id of ['t-left', 't-right']) {
      const el = $(id);
      el.addEventListener('pointerdown', (e) => { e.preventDefault(); Audio2.init(); try { el.setPointerCapture(e.pointerId); } catch (x) { /* fine */ } steerIds[e.pointerId] = steerAt(e.clientX); refreshSteer(); });
      el.addEventListener('pointermove', (e) => { if (steerIds[e.pointerId]) { steerIds[e.pointerId] = steerAt(e.clientX); refreshSteer(); } });
      for (const ev of ['pointerup', 'pointercancel', 'lostpointercapture']) el.addEventListener(ev, (e) => { delete steerIds[e.pointerId]; refreshSteer(); });
    }
    for (const [id, k] of [['t-brake', 'brake'], ['t-gas', 'gas'], ['t-hb', 'hb']]) {
      const el = $(id);
      el.addEventListener('pointerdown', (e) => { e.preventDefault(); Audio2.init(); try { el.setPointerCapture(e.pointerId); } catch (x) { /* fine */ } tb[k] = 1; el.classList.add('on'); });
      for (const ev of ['pointerup', 'pointercancel', 'lostpointercapture']) el.addEventListener(ev, () => { tb[k] = 0; el.classList.remove('on'); });
    }
    $('stage').addEventListener('contextmenu', (e) => e.preventDefault());
  }

  U.boot = () => {
    Save.load();
    bindInput();
    applySettings();
    Save.initCloud(() => { applySettings(); if (screen === 'title') show('title'); });
  };
  U.show = show;
  U.setTouch = v => { touchMode = v; applySettings(); };
  return U;
})();
