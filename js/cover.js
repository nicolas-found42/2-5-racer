
// ---------- share picture ----------
// A shared link's card picture is a capture of this page made by an automated browser. Such a browser is shown the key art
// (made by tools/thumb) over the game; people never see it. "#cover" in the address forces it, for checking.
import { makeCanvas } from './util.js';


let COVER_ART = null;
fetch('data/cover.b64').then(r => r.text()).then(b64 => { COVER_ART = 'data:image/jpeg;base64,' + b64.trim(); });
(function () {
  let want = false;
  try {
    const h = location.hash || '', auto = navigator.webdriver === true || /Headless/i.test(navigator.userAgent || '');
    want = /cover/.test(h) || (auto && location.protocol !== 'file:' && !/^(localhost|127\.)/.test(location.hostname) && !/test/.test(h));
  } catch (e) { want = false; }
  if (!want) return;
  const d = document.createElement('div');
  d.id = 'cover';
  d.style.cssText = 'position:fixed;inset:0;z-index:99999;background:#11131a url(' + COVER_ART + ') center/cover no-repeat';
  document.body.appendChild(d);
  const off = () => { d.remove(); for (const ev of ['pointerdown', 'keydown', 'touchstart', 'wheel']) removeEventListener(ev, off, true); };
  for (const ev of ['pointerdown', 'keydown', 'touchstart', 'wheel']) addEventListener(ev, off, true);
})();
