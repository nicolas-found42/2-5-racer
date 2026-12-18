
// ---------- sound: everything is synthesised ----------
import { clamp, sign } from './util.js';
import { SURFS, SURF } from './tracks.js';
import { G } from './state.js';
import { VOICE_PACK, loadVoicePack } from './voice.js';


export const Audio2 = (() => {
  let ac = null, master, engGain, engFilt, o1, o2, o3, skidGain, skidFilt, rollGain, rollFilt, ambGain, ambFilt, crowdGain, musGain, noiseBuf;
  let vol = 0.8, musicOn = true, musicTimer = null, musStep = 0, musNext = 0, musWanted = false, ready = false;
  const A = {};
  function init() {
    if (ac) { if (ac.state === 'suspended') ac.resume(); return; }
    const AC = window.AudioContext || window.webkitAudioContext; if (!AC) return;
    try { ac = new AC(); } catch (e) { return; }
    master = ac.createGain(); master.gain.value = vol;
    const comp = ac.createDynamicsCompressor(); comp.threshold.value = -14; comp.ratio.value = 5;
    master.connect(comp); comp.connect(ac.destination);
    noiseBuf = ac.createBuffer(1, ac.sampleRate * 2, ac.sampleRate);
    const nd = noiseBuf.getChannelData(0); for (let i = 0; i < nd.length; i++) nd[i] = Math.random() * 2 - 1;
    const noise = () => { const s = ac.createBufferSource(); s.buffer = noiseBuf; s.loop = true; s.start(); return s; };
    // engine
    engGain = ac.createGain(); engGain.gain.value = 0; engFilt = ac.createBiquadFilter(); engFilt.type = 'lowpass'; engFilt.frequency.value = 500; engFilt.Q.value = 2.5;
    o1 = ac.createOscillator(); o1.type = 'sawtooth'; o2 = ac.createOscillator(); o2.type = 'square'; o3 = ac.createOscillator(); o3.type = 'sawtooth';
    const g1 = ac.createGain(); g1.gain.value = 0.5; const g2 = ac.createGain(); g2.gain.value = 0.35; const g3 = ac.createGain(); g3.gain.value = 0.3;
    o1.connect(g1); o2.connect(g2); o3.connect(g3); g1.connect(engFilt); g2.connect(engFilt); g3.connect(engFilt); engFilt.connect(engGain); engGain.connect(master);
    o1.start(); o2.start(); o3.start();
    // tyres
    skidGain = ac.createGain(); skidGain.gain.value = 0; skidFilt = ac.createBiquadFilter(); skidFilt.type = 'bandpass'; skidFilt.frequency.value = 1000; skidFilt.Q.value = 5;
    noise().connect(skidFilt); skidFilt.connect(skidGain); skidGain.connect(master);
    rollGain = ac.createGain(); rollGain.gain.value = 0; rollFilt = ac.createBiquadFilter(); rollFilt.type = 'lowpass'; rollFilt.frequency.value = 500;
    noise().connect(rollFilt); rollFilt.connect(rollGain); rollGain.connect(master);
    // weather and crowd
    ambGain = ac.createGain(); ambGain.gain.value = 0; ambFilt = ac.createBiquadFilter(); ambFilt.type = 'highpass'; ambFilt.frequency.value = 2500;
    noise().connect(ambFilt); ambFilt.connect(ambGain); ambGain.connect(master);
    crowdGain = ac.createGain(); crowdGain.gain.value = 0; const cf = ac.createBiquadFilter(); cf.type = 'bandpass'; cf.frequency.value = 1100; cf.Q.value = 0.8;
    const lfo = ac.createOscillator(); lfo.frequency.value = 7; const lg = ac.createGain(); lg.gain.value = 300; lfo.connect(lg); lg.connect(cf.frequency); lfo.start();
    noise().connect(cf); cf.connect(crowdGain); crowdGain.connect(master);
    musGain = ac.createGain(); musGain.gain.value = 0.5; musGain.connect(master);
    ready = true;
    if (musWanted) A.music(true);
  }
  function tone(f, t0, dur, type, g, f2, dest) {
    if (!ready) return;
    const o = ac.createOscillator(), gg = ac.createGain(); o.type = type || 'square'; o.frequency.setValueAtTime(f, t0);
    if (f2) o.frequency.exponentialRampToValueAtTime(f2, t0 + dur);
    gg.gain.setValueAtTime(0.0001, t0); gg.gain.exponentialRampToValueAtTime(g, t0 + 0.008); gg.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);
    o.connect(gg); gg.connect(dest || master); o.start(t0); o.stop(t0 + dur + 0.02);
  }
  function burst(t0, dur, g, type, f, q, f2, dest) {
    if (!ready) return;
    const s = ac.createBufferSource(); s.buffer = noiseBuf; s.loop = true;
    const fl = ac.createBiquadFilter(); fl.type = type; fl.frequency.setValueAtTime(f, t0); if (f2) fl.frequency.exponentialRampToValueAtTime(f2, t0 + dur); fl.Q.value = q || 1;
    const gg = ac.createGain(); gg.gain.setValueAtTime(g, t0); gg.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);
    s.connect(fl); fl.connect(gg); gg.connect(dest || master); s.start(t0, Math.random()); s.stop(t0 + dur + 0.02);
  }
  A.init = () => { init(); loadVoice(); if (!vbuf) A.primeVoice(); };
  A.setVol = (v) => { vol = v; if (master) master.gain.value = v; };
  A.click = () => { if (ready) tone(660, ac.currentTime, 0.05, 'square', 0.06, 880); };
  A.back = () => { if (ready) tone(520, ac.currentTime, 0.06, 'square', 0.05, 360); };
  A.deny = () => { if (ready) { tone(160, ac.currentTime, 0.12, 'sawtooth', 0.08); tone(120, ac.currentTime + 0.1, 0.14, 'sawtooth', 0.08); } };
  A.buy = () => { if (ready) [523, 659, 784, 1047].forEach((f, i) => tone(f, ac.currentTime + i * 0.07, 0.16, 'square', 0.07)); };
  A.beep = (n) => { if (ready) tone(n === 0 ? 880 : 440, ac.currentTime, n === 0 ? 0.5 : 0.16, 'square', 0.12); };
  A.chime = () => { if (ready) { tone(784, ac.currentTime, 0.12, 'triangle', 0.16); tone(1175, ac.currentTime + 0.09, 0.22, 'triangle', 0.16); } };
  A.finish = () => { if (ready) [523, 659, 784, 1047, 1319].forEach((f, i) => tone(f, ac.currentTime + i * 0.09, 0.3, 'triangle', 0.14)); };
  A.medal = (m) => { if (ready) { const b = [392, 440, 523][m - 1] || 392;[1, 1.25, 1.5, 2, 2.5, 3].forEach((k, i) => tone(b * k, ac.currentTime + i * 0.08, 0.35, 'square', 0.06)); } };
  A.thud = (v) => { if (ready) { tone(110, ac.currentTime, 0.2, 'sine', 0.35 * v + 0.08, 40); burst(ac.currentTime, 0.14, 0.2 * v + 0.04, 'lowpass', 700, 1, 200); } };
  A.crash = (v) => { if (ready) { burst(ac.currentTime, 0.3, 0.35 * v + 0.1, 'lowpass', 2400, 1, 300); tone(80, ac.currentTime, 0.22, 'sine', 0.4 * v + 0.1, 36); tone(310, ac.currentTime, 0.07, 'square', 0.07, 120); } };
  A.knock = () => { if (ready) { burst(ac.currentTime, 0.09, 0.2, 'bandpass', 1500, 2, 600); tone(240, ac.currentTime, 0.06, 'square', 0.06, 110); } };
  A.splash = () => { if (ready) burst(ac.currentTime, 0.5, 0.3, 'bandpass', 2600, 0.7, 700); };
  A.whoosh = () => { if (ready) burst(ac.currentTime, 0.35, 0.1, 'bandpass', 500, 1.5, 1600); };
  let crowdNear = 0;
  A.update = (run, dt, G) => {
    if (!ready) return;
    const car = run.car, t = ac.currentTime, quiet = G.state !== 'race';
    const gainM = quiet ? (G.state === 'attract' ? 0.25 : 0) : 1;
    const sp = car.spec, rpm = car.rpm;
    const base = (sp.drive === 'awd' ? 52 : sp.drive === 'fwd' ? 62 : 56);
    const f = base * (1 + rpm * 2.3) * (car.shiftT > 0 ? 0.9 : 1);
    o1.frequency.setTargetAtTime(f, t, 0.03); o2.frequency.setTargetAtTime(f * 0.5, t, 0.03); o3.frequency.setTargetAtTime(f * 1.505, t, 0.03);
    engFilt.frequency.setTargetAtTime(260 + rpm * 1500 + car.thr * 900, t, 0.05);
    engGain.gain.setTargetAtTime((0.045 + car.thr * 0.075 + rpm * 0.03) * gainM, t, 0.05);
    const su = SURFS[car.surf], slide = car.air ? 0 : clamp((car.slip - 18) / 90, 0, 1);
    if (su.dust) {
      skidFilt.frequency.setTargetAtTime(500, t, 0.05); skidFilt.Q.value = 0.7;
      skidGain.gain.setTargetAtTime(slide * 0.22 * gainM, t, 0.05);
      rollFilt.frequency.setTargetAtTime(car.surf === SURF.snow ? 300 : 520 + car.speed * 2, t, 0.1);
      rollGain.gain.setTargetAtTime((car.air ? 0 : clamp(car.speed / 260, 0, 1) * (car.surf === SURF.rough ? 0.3 : 0.17)) * gainM, t, 0.08);
    } else {
      skidFilt.frequency.setTargetAtTime(car.surf === SURF.ice ? 2200 : 950 + car.slip * 3, t, 0.05); skidFilt.Q.value = car.surf === SURF.ice ? 1 : 7;
      skidGain.gain.setTargetAtTime(slide * (car.surf === SURF.ice ? 0.08 : 0.2) * gainM, t, 0.04);
      rollFilt.frequency.setTargetAtTime(car.surf === SURF.cobble || car.surf === SURF.wood ? 260 : 380, t, 0.1);
      rollGain.gain.setTargetAtTime((car.air ? 0 : clamp(car.speed / 280, 0, 1) * (car.surf === SURF.cobble || car.surf === SURF.wood ? 0.3 : 0.07)) * gainM, t, 0.08);
    }
    const w = run.W.stage.weather;
    ambFilt.frequency.value = w === 'rain' ? 2600 : 500; ambFilt.type = w === 'rain' ? 'highpass' : 'lowpass';
    ambGain.gain.setTargetAtTime((w === 'rain' ? 0.05 : w === 'sand' ? 0.12 : w === 'snow' || w === 'fog' ? 0.04 : 0.012) * gainM, t, 0.3);
    // crowd: loud near the start, finish and fan zones
    const tr = run.W.track, fi = car.fi, dz = (i) => clamp(1 - Math.abs(fi - i) / 60, 0, 1);
    let near = Math.max(dz(tr.startI - 6), dz(tr.finishI + 10));
    for (const z of tr.zones) if (z.t === 'crowd') near = Math.max(near, dz((z.i0 + z.i1) / 2));
    crowdNear += (near - crowdNear) * Math.min(1, dt * 3);
    crowdGain.gain.setTargetAtTime(crowdNear * 0.11 * gainM, t, 0.1);
  };
  A.tap = () => { init(); if (!ac) return null; const d = ac.createMediaStreamDestination(); master.connect(d); return d.stream; }; // the trailer tool records the game's own sound
  A.silence = () => { if (!ready) return; const t = ac.currentTime; for (const g of [engGain, skidGain, rollGain, ambGain, crowdGain]) g.gain.setTargetAtTime(0, t, 0.05); };
  // a small looping groove for the menus
  const SCALE = [0, 3, 5, 7, 10, 12, 15, 17];
  const BASS = [0, 0, 7, 0, 5, 5, 3, 3], ARP = [0, 2, 4, 2, 5, 4, 2, 4, 1, 2, 4, 6, 5, 4, 2, 1];
  A.music = (on) => {
    musWanted = on;
    if (!ready) return;
    if (on && musicOn && !musicTimer) {
      musNext = ac.currentTime + 0.1;
      musicTimer = setInterval(() => {
        while (musNext < ac.currentTime + 0.25) {
          const s = musStep++, t = musNext, st = 60 / 104 / 4, bar = Math.floor(s / 16) % 8;
          const root = 110 * Math.pow(2, BASS[bar] / 12);
          if (s % 4 === 0 || s % 16 === 10) tone(root / 2, t, 0.22, 'triangle', 0.22, null, musGain);
          if (s % 2 === 0) tone(root * 2 * Math.pow(2, SCALE[ARP[(s / 2) % 16 | 0]] / 12), t, 0.14, 'square', 0.035, null, musGain);
          if (s % 4 === 2) burst(t, 0.04, 0.05, 'highpass', 7000, 1, null, musGain);
          if (s % 8 === 4) burst(t, 0.1, 0.09, 'bandpass', 1800, 1, null, musGain);
          if (s % 8 === 0) tone(120, t, 0.12, 'sine', 0.3, 45, musGain);
          musNext += st;
        }
      }, 80);
    } else if ((!on || !musicOn) && musicTimer) { clearInterval(musicTimer); musicTimer = null; }
  };
  A.setMusic = (on) => { musicOn = !!on; A.music(musWanted); };
  A.suspend = (s) => { if (ac) { if (s) ac.suspend(); else ac.resume(); } };
  // co-driver
  // The voice is the device's own speech voice. Pick the best English one it has, preferring British male voices.
  let voiceOn = true, voice = null, primed = false, lastSay = 0;
  const SS = window.speechSynthesis || null;
  const VOICE_RANK = [/Google UK English Male/i, /Daniel.*(Enhanced|Premium)/i, /Arthur/i, /Microsoft (Ryan|Thomas) Online/i, /Daniel/i, /Oliver/i, /Microsoft (Ryan|George|Thomas)/i, /Google UK English Female/i, /(Serena|Kate|Martha|Stephanie).*(Enhanced|Premium)/i, /Microsoft (Sonia|Libby|Maisie) Online/i, /Serena|Kate|Martha|Sonia|Libby|Hazel|Susan/i];
  function pickVoice() {
    let best = null, bs = -1;
    for (const v of SS.getVoices()) {
      if (!/^en/i.test(v.lang)) continue;
      let sc = /en[-_]GB/i.test(v.lang) ? 40 : /en[-_](AU|IE|NZ|ZA)/i.test(v.lang) ? 20 : 10;
      const r = VOICE_RANK.findIndex(x => x.test(v.name)); if (r >= 0) sc += 100 - r * 5;
      if (/Enhanced|Premium|Natural|Neural|Online/i.test(v.name)) sc += 8;
      if (/Compact|eSpeak|Albert|Bad News|Bells|Boing|Bubbles|Cellos|Jester|Organ|Trinoids|Whisper|Wobble|Zarvox|Fred|Junior|Ralph|Superstar|Good News|Bahh/i.test(v.name)) sc -= 60;
      if (sc > bs) { bs = sc; best = v; }
    }
    return best;
  }
  if (SS && SS.addEventListener) SS.addEventListener('voiceschanged', () => { voice = null; });
  A.setVoice = (on) => { voiceOn = !!on; if (!on) { try { if (SS) SS.cancel(); for (const x of vsrc) x.stop(); vsrc = []; vEnd = 0; } catch (e) { /* fine */ } } };
  // phones only let a page speak after a touch: say nothing, quietly, on the first one
  A.primeVoice = () => { if (primed || !SS) return; primed = true; try { const u = new SpeechSynthesisUtterance(' '); u.volume = 0; SS.speak(u); } catch (e) { /* no speech here */ } };
  A.voiceName = () => { try { if (!SS) return ''; if (!voice) voice = pickVoice(); return voice ? voice.name : ''; } catch (e) { return ''; } };
  // The recorded co-driver: one sound file holding every call, cut up by the table in VOICE_PACK.
  let vbuf = null, vgain = null, vsrc = [], vEnd = 0, vTried = false;
  async function loadVoice() {
    if (vTried || !ready) return; vTried = true;
    try {
      const pack = await loadVoicePack();
      if (!pack) return;
      const bin = atob(pack.mp3), u8 = new Uint8Array(bin.length); for (let i = 0; i < bin.length; i++) u8[i] = bin.charCodeAt(i);
      const done = (b) => { vbuf = b; vgain = ac.createGain(); vgain.gain.value = 1.0; vgain.connect(master); };
      const pr = ac.decodeAudioData(u8.buffer, done, () => { });
      if (pr && pr.catch) pr.catch(() => { });
    } catch (e) { /* the device voice takes over */ }
  }
  A.voiceKind = () => vbuf ? 'recorded' : (SS ? 'device' : 'none');
  // keys: names of recorded calls, said one after another. idle = only if the co-driver is not already talking
  A.call = (keys, idle) => {
    if (!voiceOn) return;
    if (!vbuf) { loadVoice(); const W = VOICE_PACK ? VOICE_PACK.words : {}; speak(keys.map(k => (W[k] || k).replace(/\.+$/, '')).join(', ') + '.', idle); return; }
    const now = ac.currentTime, busy = now < vEnd - 0.05;
    if (busy && idle) return;
    let t = now + 0.02;
    if (busy) {
      // corners coming faster than they can be said: drop the "into" and run the calls together; if the queue is far behind, start again
      if (vEnd - now > 1.8) { for (const x of vsrc) { try { x.stop(); } catch (e) { /* ended */ } } vsrc = []; }
      else { t = vEnd + 0.02; keys = keys.filter(k => k !== 'into'); }
    }
    for (const k of keys) {
      const c = VOICE_PACK ? VOICE_PACK.clips[k] : null; if (!c) continue;
      const src = ac.createBufferSource(); src.buffer = vbuf; src.connect(vgain);
      src.start(t, Math.max(0, c[0] - 0.02), c[1] + 0.06); vsrc.push(src);
      src.onended = () => { const i = vsrc.indexOf(src); if (i >= 0) vsrc.splice(i, 1); };
      t += c[1] - (k === 'into' ? 0.1 : 0.02);
    }
    vEnd = t;
  };
  A.voiceBusy = () => (vbuf && ac ? ac.currentTime < vEnd : !!(SS && (SS.speaking || SS.pending)));
  // fallback: the device's own speech voice
  function speak(text, idle) {
    if (!voiceOn || !SS) return;
    try {
      const busy = SS.speaking || SS.pending, now = performance.now();
      if (busy && idle) return;
      if (busy && (SS.pending || now - lastSay > 1100)) SS.cancel(); // a stale call is worse than a cut one
      if (!voice) voice = pickVoice();
      const u = new SpeechSynthesisUtterance(text);
      const g = voice && /Google/i.test(voice.name);
      u.rate = g ? 1.12 : 1.2; u.pitch = 1; u.volume = Math.min(1, 0.2 + vol * 0.8); if (voice) { u.voice = voice; u.lang = voice.lang; } else u.lang = 'en-GB';
      lastSay = now; SS.speak(u);
    } catch (e) { /* no speech here */ }
  }
  return A;
})();
