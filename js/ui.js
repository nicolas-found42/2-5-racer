
// ---------- menus, HUD, input ----------
import { TAU, clamp, lerp, sign, angDiff, smooth, cssCol, makeCanvas, fmtTime, fmtDelta, hashf } from './util.js';
import { G, V, cam, debris } from './state.js';
import { SURFS, SURF, STEP, buildTrack, trackPoint } from './tracks.js';
import { COUNTRIES, STAGES, STAGE_BY_ID, RIVALS, TOD } from './countries.js';
import { CARS, CAR_BY_ID, STARTER_CAR, ATTRACT_CAR, carModel } from './cars.js';
import { PARS } from './pars.js';
import { getModel, MODEL_DEFS, FLAGS } from './models.js';
import { bakeModel, drawBaked, drawBakedShadow, drawStackLive, drawStackShadowLive, carPreview, SQ } from './stack.js';
import { buildWorld, CS, chunkKey, getChunk } from './world.js';
import { makeRun, resetCar, stepRun, botDrive, softenSteer, packGhost, unpackGhost, DT } from './sim.js';
import { resizeView, updateCam, renderFrame, carEffects, spawnP, stepParticles, stepDebris, initWeather, dustCol } from './render.js';
import { Audio2 } from './audio.js';
import { loadVoicePack, VOICE_PACK } from './voice.js';
import { Save, defaultSave, parOf, medalTimes, medalFor, rivalTime, rankRows, stageBoard, rallyBoard, rallyPos, unlocked, seasonBoard, nextStage, medalCount, bankRun, MEDAL_NAMES, MEDAL_PAY, RALLY_PAY, UNLOCK_POS } from './career.js';
import { loadStage } from './main.js';


export const UI = (() => {
  const $ = (id) => document.getElementById(id);
  const U = {};
  let screen = '', touchMode = false, results = null, curCountry = 0, garageIdx = 0, garageFrom = 'title', settingsFrom = 'title', ang = 0;
  let noteIdx = 0, saidTo = -1, voiced = -1, noteKey = '', countT = 0, toastT = 0, deltaT = 0, surfT = 0, lastSurf = -1, mapBase = null, mapT = 0, confirmReset = false;
  const keys = {}, tb = { left: 0, right: 0, brake: 0, gas: 0, hb: 0 };
  const set = () => Save.d.set;
  const autoAccel = () => { const a = set().auto; return a == null ? touchMode : !!a; };
  const fmtCr = (n) => Math.round(n).toLocaleString('en-GB');
  const ICON_BACK = '<svg viewBox="0 0 24 24"><path d="M15 4 6 12l9 8" fill="none" stroke="currentColor" stroke-width="3"/></svg>';
  const ICON_FWD = '<svg viewBox="0 0 24 24"><path d="M9 4l9 8-9 8" fill="none" stroke="currentColor" stroke-width="3"/></svg>';
  const flagBand = (id) => { const f = FLAGS[id]; let cols = f[0].slice(); if (f[2] != null && cols.length < 3) cols = cols.length === 1 ? [cols[0], f[2], cols[0]] : [cols[0], f[2], cols[1]]; return cols.map(c => '<i style="background:' + cssCol(c) + '"></i>').join(''); };
  const medalDot = (m) => '<span class="medal m' + (m || 0) + '"></span>';
  const SEV_COL = ['', '#ff5a5a', '#ff8a3c', '#ffd23f', '#b7e04a', '#5fd98a', '#8fe0e0'];
  // the voice keeps to what can catch you out: ones, twos, hairpins, square corners, crests, water, bridges, the finish
  const voiceQuiet = (n) => n.kind === 'turn' && !n.hp && !n.sq && n.sev > 2;
  const voiceKey = (n) => n.kind === 'jump' ? 'crest' : n.kind === 'bridge' ? 'bridge' : n.kind === 'water' ? 'water' : n.kind === 'finish' ? 'finish' : (n.dir < 0 ? 'l' : 'r') + (n.hp ? 'hp' : n.sq ? 'sq' : n.sev + (n.long ? 'l' : ''));
  const TOD_NAME = { day: 'Day', sunset: 'Sunset', dusk: 'Dusk', night: 'Night' }, WX_NAME = { clear: 'Clear', rain: 'Rain', snow: 'Snowfall', fog: 'Fog', sand: 'Sandstorm' };
  const kmOf = (len) => len / 7.5 / 1000;

  // ----- stage mini maps -----
  const _mini = {};
  function miniOf(stage) {
    if (_mini[stage.id]) return _mini[stage.id];
    const tr = buildTrack(stage.script, stage.country.surf, stage.country.width), pts = [];
    for (let i = tr.startI; i <= tr.finishI; i += 4) pts.push(tr.x[i], tr.y[i]);
    let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
    for (let i = 0; i < pts.length; i += 2) { x0 = Math.min(x0, pts[i]); x1 = Math.max(x1, pts[i]); y0 = Math.min(y0, pts[i + 1]); y1 = Math.max(y1, pts[i + 1]); }
    return _mini[stage.id] = { pts, x0, y0, x1, y1, len: tr.length, notes: tr.notes.length };
  }
  function drawMini(cv, stage, pad, lw) {
    const m = miniOf(stage), c = cv.getContext('2d'), W = cv.width, H = cv.height;
    c.clearRect(0, 0, W, H);
    const sc = Math.min((W - pad * 2) / (m.x1 - m.x0 || 1), (H - pad * 2) / (m.y1 - m.y0 || 1));
    const ox = (W - (m.x1 - m.x0) * sc) / 2, oy = (H - (m.y1 - m.y0) * sc) / 2;
    c.lineJoin = c.lineCap = 'round';
    for (const [col, w] of [['rgba(0,0,0,.6)', lw + 3], ['#f3f0e6', lw]]) {
      c.strokeStyle = col; c.lineWidth = w; c.beginPath();
      for (let i = 0; i < m.pts.length; i += 2) { const x = ox + (m.pts[i] - m.x0) * sc, y = oy + (m.pts[i + 1] - m.y0) * sc; if (i) c.lineTo(x, y); else c.moveTo(x, y); }
      c.stroke();
    }
    const dot = (i, col) => { c.fillStyle = col; c.beginPath(); c.arc(ox + (m.pts[i] - m.x0) * sc, oy + (m.pts[i + 1] - m.y0) * sc, lw * 1.5, 0, TAU); c.fill(); };
    dot(0, '#46d98a'); dot(m.pts.length - 2, '#ff5a5a');
    return { sc, ox, oy, m };
  }
  async function drawCar(cv, id, paint, a) {
    const m = carModel(id, paint);
    // The turntable redraws every frame. Only queue the one-shot rally picker.
    if (!m.asset.mesh && cv.id === 'turn' && !m.asset.failed) return;
    if (!m.asset.mesh) await m.asset.ready;
    if (!cv.isConnected) return;
    const c = cv.getContext('2d'); c.imageSmoothingEnabled = false; c.clearRect(0, 0, cv.width, cv.height);
    const { x, y, scale } = carPreview(m, cv.width, cv.height);
    c.globalAlpha = 0.3; drawStackShadowLive(c, m, x, y, a, 0, scale); c.globalAlpha = 1;
    drawStackLive(c, m, x, y, a, { scale });
  }

  // ----- screens -----
  function show(name, arg) {
    screen = name;
    const ui = $('ui');
    $('hud').hidden = !(name === '' || name === 'pause');
    if (name === '') { ui.innerHTML = ''; return; }
    const pauseSettings = name === 'settings' && (arg === 'pause' || (!arg && settingsFrom === 'pause'));
    if (G.W && !G.attract && G.state !== 'loading' && name !== 'pause' && name !== 'results' && !pauseSettings) toAttract();
    if (toastT > 0.05 && name !== 'pause') toastT = 0.05;
    ui.innerHTML = SCREENS[name](arg);
    if (AFTER[name]) AFTER[name](arg);
    const first = ui.querySelector('.btn.go') || ui.querySelector('button');
    if (first && !touchMode) first.focus({ preventScroll: true });
    Audio2.music(name !== 'pause');
  }
  const bar = (title, back, extra) => '<div class="bar"><button class="back" data-a="' + back + '" aria-label="Back">' + ICON_BACK + '</button><h2>' + title + '</h2>' + (extra || '<div class="credits num">' + fmtCr(Save.d.credits) + '<small>CR</small></div>') + '</div>';
  const boardRows = (rows, timeFmt) => '<table class="board"><tbody>' + rows.map(r => '<tr class="' + (r.you ? 'you' : '') + '"><td>' + r.pos + '</td><td>' + (r.flag ? '<span class="fl">' + flagBand(r.flag) + '</span>' : '<span class="fl"><i style="background:#15171c"></i></span>') + r.name + '</td>' + timeFmt(r) + '</tr>').join('') + '</tbody></table>';
  const timeCells = (r) => '<td class="t">' + fmtTime(r.t) + '</td><td class="g">' + (r.gap > 0 ? '+' + r.gap.toFixed(2) : '') + '</td>';

  const SCREENS = {
    title() {
      const ns = nextStage(), mc = medalCount(), drove = Object.keys(Save.d.best).length;
      return '<section class="screen clear" id="s-title"><div class="logo"><h1>2-5-racer</h1><div class="dust"><i></i><i></i><i></i><i></i><span class="plate">RALLY</span></div>' +
        '<p>Seven countries, twenty-one stages, ' + CARS.length + ' cars. Every tree, house and car is a stack of flat pixel slices.</p></div>' +
        '<div class="tmenu"><button class="btn go" data-a="drive" data-v="' + ns.id + '">' + (drove ? 'Continue' : 'Start rally') + '<small>SS' + (ns.si + 1) + ' ' + ns.name + ' · ' + ns.country.name + '</small></button>' +
        '<div class="row"><button class="btn sm" data-a="rallies">Rallies</button><button class="btn sm" data-a="garage">Garage</button><button class="btn sm" data-a="settings">Settings</button></div>' +
        '<div class="tstat"><span><b>' + drove + '</b>/21 stages</span><span><b>' + mc.n + '</b> medals</span><span><b>' + fmtCr(Save.d.credits) + '</b> credits</span>' + (Save.ok ? '' : '<span style="color:var(--bad)">This browser is blocking saves</span>') + '</div></div></section>';
    },
    rallies() {
      const sb = seasonBoard();
      let h = '<section class="screen">' + bar('Championship', 'title') + '<div class="scroll"><div class="wrap"><div class="rgrid">';
      COUNTRIES.forEach((c, ci) => {
        const open = unlocked(ci), pos = rallyPos(c), b = Save.d.best;
        h += '<button class="plate rally' + (open ? '' : ' locked') + '" data-a="' + (open ? 'rally' : 'locked') + '" data-v="' + ci + '"><div class="band">' + flagBand(c.id) + '</div><div class="in"><div class="no">' + (ci + 1) + '</div><div class="nm"><b>' + c.name + '</b><span>' + c.rally + ' · ' + SURFS[SURF[c.surf]].name + '</span></div>' +
          '<div class="rt">' + (open ? '<div class="dots">' + c.stages.map(s => '<i class="m' + (b[s.id] ? (b[s.id].medal || 0) : '') + '"></i>').join('') + '</div><div class="pos">' + (pos ? 'P' + pos : c.stages.filter(s => b[s.id]).length + '/3') + '</div>' : '<div class="pos">Top ' + UNLOCK_POS + ' in ' + COUNTRIES[ci - 1].name + '</div>') + '</div></div></button>';
      });
      h += '</div><div class="panel side"><h3>Season standings' + (sb.rallies ? ' after ' + sb.rallies + ' of 7 rallies' : '') + '</h3>' +
        (sb.rallies ? boardRows(sb.rows, r => '<td class="t">' + r.pts + ' pts</td>') : '<p class="note">Finish all three stages of a rally to score points. A top-' + UNLOCK_POS + ' result opens the next country.</p>') + '</div></div></div></section>';
      return h;
    },
    rally(ci) {
      curCountry = ci;
      const c = COUNTRIES[ci], b = Save.d.best, rb = rallyBoard(c), car = CAR_BY_ID[Save.d.car];
      let h = '<section class="screen">' + bar(c.rally, 'rallies') + '<div class="scroll"><div class="wrap"><div class="plate rhead"><div class="band">' + flagBand(c.id) + '</div><div class="in"><div><b>' + c.name + '</b><p>' + c.blurb + '</p></div><span class="tag">' + SURFS[SURF[c.surf]].name + '</span></div></div><div class="cols"><div class="stages">';
      c.stages.forEach((s, si) => {
        const m = miniOf(s), mt = medalTimes(s), bs = b[s.id];
        h += '<div class="panel stg"><canvas width="152" height="152" data-mini="' + s.id + '"></canvas><div class="mid"><span class="pix ss">SS' + (si + 1) + ' · ' + kmOf(m.len).toFixed(1) + ' km</span><b>' + s.name + '</b><div class="meta">' + TOD_NAME[s.tod] + ' · ' + WX_NAME[s.weather] + ' · ' + s.blurb + '</div>' +
          '<div class="best num">' + (bs ? medalDot(bs.medal) + fmtTime(bs.t) : '<span style="color:var(--mute)">Not driven</span>') + '</div>' +
          '<div class="tg num"><span>' + medalDot(3) + ' ' + fmtTime(mt[2]) + '</span><span>' + medalDot(2) + ' ' + fmtTime(mt[1]) + '</span><span>' + medalDot(1) + ' ' + fmtTime(mt[0]) + '</span></div></div>' +
          '<button class="btn go sm" data-a="drive" data-v="' + s.id + '">Drive</button></div>';
      });
      h += '</div><div style="display:flex;flex-direction:column;gap:10px"><button class="panel carpick" data-a="garage" data-v="rally"><canvas width="64" height="48" id="pickcar"></canvas><div style="text-align:left;flex:1"><b>' + car.name + '</b><span>Change car or paint</span></div>' + ICON_FWD.replace('<svg', '<svg width="18" height="18"') + '</button>' +
        '<div class="panel side"><h3>Classification' + (rb ? (rb.complete ? '' : ' after ' + rb.done + ' of 3 stages') : '') + '</h3>' + (rb ? boardRows(rb.rows, timeCells) : '<p class="note">Seven rivals are waiting. Drive a stage to get on the board.</p>') +
        (rb && rb.complete ? '<p class="note">' + (rb.pos <= UNLOCK_POS ? (ci + 1 < COUNTRIES.length ? COUNTRIES[ci + 1].name + ' is open. ' : '') + 'Drive any stage again to improve your total.' : 'You need a top-' + UNLOCK_POS + ' finish to open ' + (COUNTRIES[ci + 1] ? COUNTRIES[ci + 1].name : 'the finale') + '. Improve any stage time.') + '</p>' : '') + '</div></div></div></div></div></section>';
      return h;
    },
    garage(from) {
      if (from) { garageFrom = from; garageIdx = Math.max(0, CARS.findIndex(c => c.id === Save.d.car)); }
      const c = CARS[garageIdx], owned = !!Save.d.owned[c.id], cur = Save.d.car === c.id, p = Save.d.paint[c.id] || 0;
      const st = (label, v) => '<div class="stat"><span>' + label + '</span><div class="tr"><i style="width:' + Math.round(clamp(v, 0.05, 1) * 100) + '%"></i></div></div>';
      return '<section class="screen">' + bar('Garage', garageFrom === 'rally' ? 'rally' : 'title') + '<div class="scroll"><div class="wrap"><div class="gar"><div class="turn"><button class="arr" data-a="gprev" aria-label="Previous car">' + ICON_BACK + '</button><canvas id="turn" width="240" height="180"></canvas><button class="arr" data-a="gnext" aria-label="Next car">' + ICON_FWD + '</button></div>' +
        '<div class="ginfo"><span class="pix" style="color:var(--hot)">' + (garageIdx + 1) + ' / ' + CARS.length + ' · ' + ({ fwd: 'Front-wheel drive', rwd: 'Rear-wheel drive', awd: 'All-wheel drive' })[c.drive] + '</span><h3>' + c.name + '</h3><p>' + c.tag + '</p>' +
        st('Power', (c.power - 0.7) / 0.55) + st('Top speed', (c.top - 0.75) / 0.38) + st('Grip', (c.grip - 0.85) / 0.25) + st('Steering', (c.steer - 0.85) / 0.3) + st('Loose ground', (c.loose - 0.85) / 0.47) +
        '<div class="sw">' + c.paints.map((pt, i) => '<button class="swatch' + (i === p ? ' on' : '') + '" data-a="paint" data-v="' + i + '" aria-label="Paint ' + (i + 1) + '" aria-pressed="' + (i === p) + '" style="background:' + cssCol(pt.body) + '"><i style="background:' + cssCol(pt.acc) + '"></i></button>').join('') + '</div>' +
        '<div class="acts">' + (owned ? '<button class="btn go" data-a="gselect"' + (cur ? ' disabled' : '') + '>' + (cur ? 'Your car' : 'Drive this car') + '</button>' : '<button class="btn go" data-a="gbuy"' + (Save.d.credits >= c.price ? '' : ' disabled') + '>Buy<small>' + fmtCr(c.price) + ' credits' + (Save.d.credits >= c.price ? '' : ' · ' + fmtCr(c.price - Save.d.credits) + ' short') + '</small></button>') + '</div></div></div></div></div></section>';
    },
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
        '<div class="panel opt"><div><b>Co-driver voice</b><span>' + 'Calls hairpins, square corners, crests, water and bridges' + '</span></div>' + seg('voice', [[1, 'On'], [0, 'Off']]) + '</div>' +
        '<div class="panel opt"><div><b>Pace notes</b><span>Arrows for the corners ahead: 1 is tightest, 6 is flat</span></div>' + seg('notes', [[1, 'On'], [0, 'Off']]) + '</div>' +
        '<div class="panel opt"><div><b>Camera</b><span>Fixed keeps north up and leans a little with the car. Steady follows the road. Tight stays locked behind the car</span></div>' + seg('cam', [['fixed', 'Fixed'], ['chase', 'Steady'], ['tight', 'Tight']]) + '</div>' +
        '<div class="panel opt"><div><b>Auto accelerate</b><span>The car drives itself forward. You steer and brake</span></div>' + seg('auto', [[1, 'On'], [0, 'Off']], auto) + '</div>' +
        '<div class="panel opt"><div><b>Ghost car</b><span>Race your own best run</span></div>' + seg('ghost', [[1, 'On'], [0, 'Off']]) + '</div>' +
        '<div class="panel opt"><div><b>Speed in</b></div>' + seg('mph', [[0, 'km/h'], [1, 'mph']]) + '</div>' +
        '<div class="panel opt"><div><b>Vibration</b><span>On phones that support it</span></div>' + seg('vib', [[1, 'On'], [0, 'Off']]) + '</div>' +
        '<div class="panel opt"><div><b>Shadows</b><span>Turn off if the game runs slowly</span></div>' + seg('gfx', [[1, 'On'], [0, 'Off']]) + '</div>' +
        '<div class="panel opt"><div><b>Full screen</b></div><button class="btn sm" data-a="full">Toggle</button></div>' +
        (settingsFrom === 'pause' ? '' : '<div class="panel opt"><div><b>Erase progress</b><span>' + (confirmReset ? 'This deletes every time, medal, car and credit.' : 'Start the championship again from nothing') + '</span></div>' + (confirmReset ? '<button class="btn sm" data-a="noerase">Keep</button><button class="btn sm" style="background:var(--bad);border-color:var(--bad);color:#2a0606" data-a="erase">Erase</button>' : '<button class="btn sm" data-a="askerase">Erase</button>') + '</div>') +
        '<p class="note" style="padding:6px 14px">Progress saves in this browser after every stage' + (Save.cloud && Save.cloud.on ? ', and to your Claude account so other devices can pick it up.' : '.') + '</p></div></div></section>';
    },
    help(stageId) {
      const auto = autoAccel();
      return '<section class="screen"><div class="panel dlg"><h2>How to drive</h2>' +
        (touchMode ? '<div class="keys"><kbd>Left pad</kbd><span>Steer. Slide your thumb between the two arrows</span><kbd>Brake</kbd><span>Slow down. Hold when stopped to reverse</span><kbd>Handbrake</kbd><span>Kick the tail out for hairpins</span>' + (auto ? '<kbd>Gas</kbd><span>The car accelerates by itself. Change this in Settings</span>' : '<kbd>Gas</kbd><span>Accelerate</span>') + '</div>'
          : '<div class="keys"><kbd>Arrows / WASD</kbd><span>Steer, accelerate, brake and reverse</span><kbd>Space</kbd><span>Handbrake, for hairpins</span><kbd>R</kbd><span>Put the car back on the road</span><kbd>C</kbd><span>Switch camera</span><kbd>Esc</kbd><span>Pause</span></div><p>A gamepad works too.</p>') +
        '<p>The cards at the top are pace notes. The number is how tight the corner is: 1 is a hairpin, 6 is nearly straight.</p><button class="btn go" data-a="go" data-v="' + stageId + '">Go</button></div></section>';
    },
    pause() {
      const st = G.W.stage;
      return '<section class="screen"><div class="panel dlg"><span class="pix" style="color:var(--hot)">SS' + (st.si + 1) + ' ' + st.name + '</span><h2>Paused</h2><button class="btn go" data-a="resume">Resume</button><button class="btn" data-a="restart">Restart stage</button><button class="btn" data-a="settings" data-v="pause">Settings</button><button class="btn" data-a="quit">Leave stage</button></div></section>';
    },
    results(o) {
      const st = G.W.stage, c = st.country, mt = medalTimes(st);
      const medalChip = o.medal ? '<span class="chip ' + ['', 'bronze', 'silver', 'gold'][o.medal] + '">' + MEDAL_NAMES[o.medal] + ' medal</span>' : '<span class="chip">No medal · bronze is ' + fmtTime(mt[0]) + '</span>';
      const delta = o.prev == null ? '<span class="chip good">First time set</span>' : o.newBest ? '<span class="chip good">New best ' + fmtDelta(o.t - o.prev) + '</span>' : '<span class="chip bad">' + fmtDelta(o.t - o.prev) + ' off your best</span>';
      let news = '';
      if (o.rallyJust) news += '<div class="news">' + c.rally + ' classified: P' + o.rallyPos + ' of 8.' + (o.unlockedNext ? ' ' + COUNTRIES[st.ci + 1].name + ' is now open.' : (o.rallyPos > UNLOCK_POS && st.ci + 1 < COUNTRIES.length ? ' You need top ' + UNLOCK_POS + ' to open ' + COUNTRIES[st.ci + 1].name + '.' : '')) + '</div>';
      else if (o.unlockedNext) news += '<div class="news">You are up to P' + o.rallyPos + '. ' + COUNTRIES[st.ci + 1].name + ' is now open.</div>';
      if (o.champion) news += '<div class="news">You are the 2-5-racer champion.</div>';
      const nextM = o.medal < 3 ? 'Next: ' + MEDAL_NAMES[o.medal + 1].toLowerCase() + ' at ' + fmtTime(mt[o.medal]) : 'Every medal on this stage is yours';
      const nxt = nextAfter(st);
      return '<section class="screen">' + bar('Stage complete', 'rally') + '<div class="scroll"><div class="wrap"><div class="plate rtime"><span class="pix">SS' + (st.si + 1) + ' · ' + st.name + ' · ' + c.name + '</span><div class="big">' + fmtTime(o.t) + '</div><div class="sub">' + medalChip + delta + '<span class="chip">P' + o.stagePos + ' of 8</span></div></div>' + news +
        '<div class="res"><div class="panel side"><h3>Stage times</h3>' + boardRows(o.board, timeCells) + '</div><div style="display:flex;flex-direction:column;gap:10px"><div class="panel pay"><h3 class="pix" style="color:var(--mute);margin:0 0 4px;font-weight:400">Prize money</h3>' + o.pay.map(p => '<div><span>' + p[0] + '</span><span class="num">+' + fmtCr(p[1]) + '</span></div>').join('') + '<div><span>Total</span><span class="num">+' + fmtCr(o.credits) + ' CR</span></div></div><p class="note" style="margin:0">' + nextM + (G.run.penalty ? ' · includes ' + G.run.penalty + 's of penalties' : '') + '</p>' +
        '<div class="acts">' + (o.champion || o.seasonDone ? '<button class="btn go" data-a="champ">Season finale</button>' : nxt ? '<button class="btn go" data-a="drive" data-v="' + nxt.id + '">Next stage<small>' + nxt.name + '</small></button>' : '<button class="btn go" data-a="rally" data-v="' + st.ci + '">Rally board</button>') + '<button class="btn" data-a="drive" data-v="' + st.id + '">Retry</button></div></div></div></div></div></section>';
    },
    champ() {
      const sb = seasonBoard(), win = sb.pos === 1;
      return '<section class="screen">' + bar(win ? 'Champion' : 'Season complete', 'rallies', '<span></span>') + '<div class="scroll"><div class="wrap"><div class="gar"><div class="turn"><canvas id="turn" width="96" height="72"></canvas></div><div class="ginfo"><span class="pix" style="color:var(--hot)">Seven rallies · twenty-one stages</span><h3>' + (win ? 'You won the title' : 'P' + sb.pos + ' in the championship') + '</h3><p>' + (win ? 'Every country, every surface, quicker than all seven rivals. The gold medals are still out there if you want them.' : 'The season is run. Improve any rally result to climb the table and take the title.') + '</p><div class="acts"><button class="btn go" data-a="rallies">Championship</button></div></div></div><div class="panel side"><h3>Final standings</h3>' + boardRows(sb.rows, r => '<td class="t">' + r.pts + ' pts</td>') + '</div></div></div></section>';
    },
  };
  const AFTER = {
    rally(ci) { document.querySelectorAll('[data-mini]').forEach(cv => drawMini(cv, STAGE_BY_ID[cv.dataset.mini], 14, 4)); drawCar($('pickcar'), Save.d.car, Save.d.paint[Save.d.car] || 0, 0.5); },
    settings() { const v = $('vol'); v.addEventListener('input', () => { set().vol = +v.value; Audio2.setVol(+v.value); Save.store(); }); },
  };
  function nextAfter(st) {
    const c = st.country;
    if (st.si + 1 < c.stages.length) return c.stages[st.si + 1];
    if (st.ci + 1 < COUNTRIES.length && unlocked(st.ci + 1)) return COUNTRIES[st.ci + 1].stages[0];
    return null;
  }

  // ----- actions -----
  function act(a, v, el) {
    Audio2.init();
    switch (a) {
      case 'title': Audio2.back(); show('title'); break;
      case 'rallies': Audio2.click(); show('rallies'); break;
      case 'rally': Audio2.click(); show('rally', v != null && v !== '' && !isNaN(+v) ? +v : curCountry); break;
      case 'locked': Audio2.deny(); toast('Finish top ' + UNLOCK_POS + ' in ' + COUNTRIES[+v - 1].name); break;
      case 'garage': Audio2.click(); show('garage', v || 'title'); break;
      case 'gprev': Audio2.click(); garageIdx = (garageIdx + CARS.length - 1) % CARS.length; show('garage'); break;
      case 'gnext': Audio2.click(); garageIdx = (garageIdx + 1) % CARS.length; show('garage'); break;
      case 'paint': Audio2.click(); Save.d.paint[CARS[garageIdx].id] = +v; Save.store(); show('garage'); break;
      case 'gselect': Audio2.click(); Save.d.car = CARS[garageIdx].id; Save.store(); show('garage'); break;
      case 'gbuy': { const c = CARS[garageIdx]; if (Save.d.credits >= c.price) { Save.d.credits -= c.price; Save.d.owned[c.id] = 1; Save.d.car = c.id; Save.store(); Audio2.buy(); show('garage'); } else Audio2.deny(); } break;
      case 'settings': Audio2.click(); confirmReset = false; show('settings', v || 'title'); break;
      case 'set': {
        const k = el.dataset.k; set()[k] = isNaN(+v) ? v : +v; Save.store(); applySettings(); Audio2.click(); show('settings'); if (k === 'voice' && +v === 1) Audio2.call(['ready', 'crest', 'lhp']);
      } break;
      case 'askerase': confirmReset = true; show('settings'); break;
      case 'noerase': confirmReset = false; show('settings'); break;
      case 'erase': Save.reset(); confirmReset = false; applySettings(); show('title'); toast('Progress erased'); break;
      case 'full': try { if (document.fullscreenElement) document.exitFullscreen(); else $('stage').requestFullscreen().catch(() => toast('Full screen is not available here')); } catch (e) { toast('Full screen is not available here'); } break;
      case 'drive': Audio2.click(); if (!Save.d.seen.help) show('help', v); else startStage(v); break;
      case 'go': Save.d.seen.help = 1; Save.store(); startStage(v); break;
      case 'resume': resume(); break;
      case 'pause': if (settingsFrom === 'pause') { show('pause'); } break;
      case 'restart': startStage(G.W.stage.id); break;
      case 'quit': show('rally', G.W.stage.ci); break;
      case 'champ': Audio2.medal(3); show('champ'); break;
    }
  }
  function applySettings() {
    const s = set();
    Audio2.setVol(s.vol); Audio2.setMusic(s.music); Audio2.setVoice(s.voice);
    cam.fixed = s.cam === 'fixed'; cam.tight = s.cam === 'tight'; V.quality = s.gfx ? 1 : 0;
    $('h-unit').textContent = s.mph ? 'mph' : 'km/h';
    const auto = autoAccel();
    $('touch').classList.toggle('auto', auto);
    $('touch').hidden = !touchMode;
    $('h-reset').hidden = !touchMode;
  }
  function toAttract() {
    G.attract = true; G.run = makeRun(G.W, ATTRACT_CAR, 0); G.ghost = null; G.ghostRec = null; G.state = 'attract'; debris.length = 0; results = null;
    $('hud').hidden = true;
  }
  function startStage(id) {
    const st = STAGE_BY_ID[id];
    results = null;
    show(''); $('hud').hidden = true;
    $('l-ss').textContent = st.country.rally + ' · SS' + (st.si + 1) + ' · ' + kmOf(miniOf(st).len).toFixed(1) + ' km · ' + TOD_NAME[st.tod] + ' · ' + WX_NAME[st.weather];
    $('l-name').textContent = st.name; $('l-blurb').textContent = st.blurb; $('l-bar').style.width = '0'; $('loading').hidden = false;
    Audio2.music(false); Audio2.silence();
    const g = set().ghost ? Save.ghost(id) : null;
    const same = G.W && G.W.stage.id === id && G.W.bakedAll;
    const done = () => {
      $('loading').hidden = true; $('hud').hidden = false;
      noteIdx = 0; saidTo = -1; voiced = -1; noteKey = ''; lastSurf = -1; surfT = 0; deltaT = 0;
      $('h-notes').innerHTML = ''; $('h-delta').hidden = true; $('h-count').hidden = true; $('h-wrong').hidden = true;
      $('h-ss').textContent = 'SS' + (st.si + 1) + ' ' + st.name;
      // split ticks on the progress bar
      const tr = G.W.track, pr = $('h-prog'); pr.querySelectorAll('b').forEach(b => b.remove());
      for (const s of tr.splits) { const b = document.createElement('b'); b.style.left = ((s - tr.startI) / (tr.finishI - tr.startI) * 100) + '%'; pr.appendChild(b); }
      mapBase = makeCanvas(84, 84); mapBase.info = drawMini(mapBase, st, 8, 2);
      applySettings();
      G.W.bakedAll = true;
    };
    loadStage(id, Save.d.car, Save.d.paint[Save.d.car] || 0, { ghost: g }).then(done);
  }
  function pause() { if (G.state !== 'race' || G.run.state === 'done') return; G.state = 'paused'; Audio2.silence(); show('pause'); }
  function resume() { if (G.state !== 'paused') return; show(''); G.state = 'race'; G.last = performance.now(); }

  // ----- HUD -----
  function arrowSVG(n) {
    if (n.kind !== 'turn') {
      const p = n.kind === 'jump' ? 'M6 30 Q22 2 38 30' : n.kind === 'water' ? 'M4 20q5-7 9 0t9 0 9 0 9 0M4 30q5-7 9 0t9 0 9 0 9 0' : n.kind === 'bridge' ? 'M4 16h36M4 30h36M12 16v14M22 16v14M32 16v14' : 'M8 8h28v28H8z';
      return '<svg viewBox="0 0 44 44"><path d="' + p + '" fill="none" stroke="currentColor" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/></svg>';
    }
    const deg = n.hp ? 172 : n.sq ? 90 : [150, 115, 85, 60, 38, 20][n.sev - 1], a = deg * Math.PI / 180, d = n.dir;
    // stem up, then an arc toward the turn
    const r = n.hp ? 8 : 12, cx = 22 + d * r - d * (n.hp ? 4 : 0), y0 = 24;
    const ex = cx - d * r * Math.cos(a), ey = y0 - r * Math.sin(a);
    const tx = d * Math.sin(a), ty = -Math.cos(a); // direction at the end
    const hx = ex + tx * 9, hy = ey + ty * 9;
    const sx = cx - d * r;
    return '<svg viewBox="0 0 44 44"><path d="M' + sx + ' 40V' + y0 + 'A' + r + ' ' + r + ' 0 0 ' + (d > 0 ? 1 : 0) + ' ' + ex.toFixed(1) + ' ' + ey.toFixed(1) + 'L' + hx.toFixed(1) + ' ' + hy.toFixed(1) + '" fill="none" stroke="currentColor" stroke-width="5" stroke-linejoin="round"/>' +
      '<path d="M' + (hx + tx * 7).toFixed(1) + ' ' + (hy + ty * 7).toFixed(1) + 'L' + (hx - ty * 7).toFixed(1) + ' ' + (hy + tx * 7).toFixed(1) + 'L' + (hx + ty * 7).toFixed(1) + ' ' + (hy - tx * 7).toFixed(1) + 'z" fill="currentColor"/></svg>';
  }
  function noteCard(n, cls) {
    const col = n.kind === 'turn' ? SEV_COL[n.hp ? 1 : n.sev] : n.kind === 'finish' ? '#ffffff' : '#ffd23f';
    let big, small = '';
    if (n.kind === 'turn') { big = n.hp ? 'HP' : n.sq ? 'SQ' : String(n.sev); small = (n.dir < 0 ? 'left' : 'right') + (n.long ? ' long' : '') + (n.hp ? ' hairpin' : n.sq ? ' square' : ''); }
    else { big = ({ jump: 'Crest', water: 'Water', bridge: 'Bridge', finish: 'Finish' })[n.kind]; }
    return '<div class="pn ' + (cls || '') + '" style="--c:' + col + '">' + (n.kind === 'finish' ? '' : arrowSVG(n)) + '<div>' + big + (small ? '<small>' + small + '</small>' : '') + '</div></div>';
  }
  function setText(el, value) { if (el.textContent !== String(value)) el.textContent = value; }
  U.hud = (G, dt) => {
    ang += dt * 0.9;
    const tc = $('turn');
    if (tc) { if (screen === 'champ') { const m = getModel('trophy'); bakeModel(m, 96); const c = tc.getContext('2d'); c.clearRect(0, 0, 96, 72); drawBaked(c, m, 48, 52, ang); } else drawCar(tc, CARS[garageIdx].id, Save.d.paint[CARS[garageIdx].id] || 0, ang); }
    if (toastT > 0) { toastT -= dt; if (toastT <= 0) $('toast').classList.remove('on'); }
    pollPad();
    if (!G.run || $('hud').hidden) return;
    const run = G.run, car = run.car, tr = G.W.track;
    setText($('h-time'), fmtTime(run.state === 'done' ? run.finishT : run.t + run.penalty));
    const kmh = car.speed / 7.5 * 3.6;
    setText($('h-speed'), Math.round(set().mph ? kmh * 0.621 : kmh));
    setText($('h-gear'), car.vf < -2 ? 'R' : car.gear);
    $('h-prog').firstElementChild.style.width = clamp((car.fi - tr.startI) / (tr.finishI - tr.startI) * 100, 0, 100) + '%';
    if (countT > 0) { countT -= dt; if (countT <= 0) $('h-count').hidden = true; }
    if (deltaT > 0) { deltaT -= dt; if (deltaT <= 0) $('h-delta').hidden = true; }
    const wrong = run.wrongT > 1.2; if (wrong && $('h-wrong').hidden) Audio2.call(['wrong']);
    $('h-wrong').hidden = !wrong;
    // surface call-outs
    if (car.on && car.surf !== lastSurf && run.state === 'run') { if (lastSurf >= 0 && car.surf < 9) { $('h-surf').textContent = SURFS[car.surf].name; $('h-surf').hidden = false; surfT = 2.2; } lastSurf = car.surf; }
    if (surfT > 0) { surfT -= dt; if (surfT <= 0) $('h-surf').hidden = true; }
    // pace notes
    if (set().notes && run.state !== 'done') {
      const notes = tr.notes;
      while (noteIdx < notes.length && (notes[noteIdx].i1 != null ? Math.min(notes[noteIdx].i + 6, notes[noteIdx].i1) : notes[noteIdx].i) < car.fi) noteIdx++;
      const look = (car.speed * 2.3 + 90) / STEP;
      const a = notes[noteIdx], b = notes[noteIdx + 1];
      const showA = a && a.i - car.fi < look, showB = showA && b && b.i - car.fi < look * 1.6;
      const key = (showA ? noteIdx : -1) + ':' + (showB ? 1 : 0);
      if (key !== noteKey) {
        noteKey = key;
        $('h-notes').innerHTML = (showA ? noteCard(a) : '') + (showB ? noteCard(b, 'nx') : '');
        // each corner is called once: on its own, or as the "into" on the end of the call before it. Ordinary corners stay on the cards only
        if (showA) {
          const t = [];
          if (noteIdx > saidTo) { saidTo = noteIdx; if (!voiceQuiet(a)) { t.push(voiceKey(a)); voiced = noteIdx; } }
          if (showB && b.into && b.kind === 'turn' && noteIdx + 1 > saidTo && !voiceQuiet(b)) { if (voiced === noteIdx) t.push('into'); t.push(voiceKey(b)); saidTo = voiced = noteIdx + 1; }
          if (t.length) Audio2.call(t);
        }
      }
    } else if (noteKey !== '') { noteKey = ''; $('h-notes').innerHTML = ''; }
    // map
    mapT -= dt;
    if (mapT <= 0 && mapBase) {
      mapT = 0.1; const c = $('h-map').getContext('2d'), inf = mapBase.info;
      c.clearRect(0, 0, 84, 84); c.drawImage(mapBase, 0, 0);
      c.fillStyle = '#ff5a1f'; c.strokeStyle = '#fff'; c.lineWidth = 1.5; c.beginPath(); c.arc(inf.ox + (car.x - inf.m.x0) * inf.sc, inf.oy + (car.y - inf.m.y0) * inf.sc, 3.5, 0, TAU); c.fill(); c.stroke();
    }
    // results after a breath
    if (run.state === 'done' && results && run.doneT > 1.7 && screen === '') { show('results', results); if (results.medal) Audio2.medal(results.medal); }
  };
  U.count = (n) => { const e = $('h-count'); e.hidden = false; e.textContent = n === 0 ? 'GO' : n; e.className = n === 0 ? 'go pop' : 'pop'; void e.offsetWidth; countT = n === 0 ? 0.9 : 1.2; };
  U.split = (run, i) => {
    const best = Save.d.best[run.W.stage.id], e = $('h-delta'), t = run.splitT[i];
    if (best && best.splits && best.splits[i] != null) { const d = t - best.splits[i]; e.textContent = fmtDelta(d); e.className = d <= 0 ? 'good' : 'bad'; }
    else { e.textContent = 'Split ' + (i + 1); e.className = 'neu'; }
    e.hidden = false; deltaT = 3.2;
  };
  U.finish = (run) => { if (G.attract) return; results = bankRun(run); $('h-notes').innerHTML = ''; noteKey = ''; toast('Finish'); Audio2.call([results.medal === 3 ? 'done_gold' : results.newBest && results.prev != null ? 'done_best' : results.medal === 2 ? 'done_silver' : results.medal === 1 ? 'done_bronze' : 'done_ok']); };
  function toast(t) { const e = $('toast'); e.textContent = t; e.classList.add('on'); toastT = 1.8; }
  U.toast = toast;
  U.haptic = (ms) => { if (set().vib && touchMode && navigator.vibrate) { try { navigator.vibrate(ms); } catch (e) { /* no haptics */ } } };
  U.loading = (p, t) => { $('l-bar').style.width = Math.round(p * 100) + '%'; $('l-text').textContent = t; };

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
    if (edge(9)) { if (G.state === 'race') pause(); else if (G.state === 'paused') resume(); }
    if (edge(3) && G.state === 'race') resetCar(G.run, 0);
    if (edge(0) && screen && screen !== 'pause') { const f = document.activeElement && document.activeElement.dataset && document.activeElement.dataset.a ? document.activeElement : $('ui').querySelector('.btn.go'); if (f) f.click(); }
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
      const k = KEYMAP[e.code];
      const racing = G.state === 'race';
      if (k && (racing || G.state === 'paused')) { keys[k] = true; e.preventDefault(); }
      if (e.repeat) return;
      if (e.code === 'Escape' || e.code === 'KeyP') { if (racing) pause(); else if (G.state === 'paused' && screen === 'pause') resume(); else if (screen && screen !== 'title') { const b = $('ui').querySelector('.back'); if (b) b.click(); } }
      else if (e.code === 'KeyR' && racing) { resetCar(G.run, 0); toast('Car reset'); }
      else if (e.code === 'KeyC' && racing) { set().cam = ({ fixed: 'chase', chase: 'tight', tight: 'fixed' })[set().cam] || 'chase'; Save.store(); applySettings(); toast(({ chase: 'Steady camera', tight: 'Tight camera', fixed: 'Fixed camera' })[set().cam]); }
      Audio2.init();
    });
    window.addEventListener('keyup', (e) => { const k = KEYMAP[e.code]; if (k) keys[k] = false; });
    window.addEventListener('blur', () => { for (const k in keys) keys[k] = false; for (const k in tb) tb[k] = 0; });
    document.addEventListener('visibilitychange', () => { if (document.hidden) { if (G.state === 'race') pause(); Audio2.suspend(true); } else Audio2.suspend(false); });
    $('ui').addEventListener('click', (e) => { const el = e.target.closest('[data-a]'); if (el && !el.disabled) act(el.dataset.a, el.dataset.v, el); });
    $('h-pause').addEventListener('click', () => { Audio2.init(); pause(); });
    $('h-reset').addEventListener('click', () => { if (G.state === 'race') { resetCar(G.run, 0); toast('Car reset'); } });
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
    show('title');
    Save.initCloud(() => { applySettings(); if (screen === 'title') show('title'); else toast('Progress loaded from your account'); });
    const ns = nextStage();
    loadStage(ns.id, ATTRACT_CAR, 0, { attract: true, quiet: true }).then(() => { G.W.bakedAll = true; });
  };
  U.show = show; U.startStage = startStage; U.isTouch = () => touchMode; U.setTouch = (v) => { touchMode = v; applySettings(); };
  return U;
})();
