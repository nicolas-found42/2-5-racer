import { loadMesh } from './car_mesh.js';
import { IMPORTED_CARS, CAR_DENSITY } from './cars_data.js';
import { CAR_SPECS } from './cars_catalog.js';

// Keep save indices stable. Mesh material flags identify paintable surfaces.
function paints(id) {
  const factory = IMPORTED_CARS[id].factory;
  return [
    { name: 'Factory', body: factory, acc: 0x222836 },
    { name: 'Scarlet', body: 0xe44626, acc: 0xf0ede4 },
    { name: 'Midnight', body: 0x242940, acc: 0x222836 },
    { name: 'Sunset', body: 0xf39034, acc: 0xf6c42d },
    { name: 'Mint', body: 0x3fa66b, acc: 0xf0ede4 },
  ];
}

export const CARS = CAR_SPECS.map(spec => ({ ...spec, paints: paints(spec.id) }));
export const CAR_BY_ID = {}; CARS.forEach(c => CAR_BY_ID[c.id] = c);
export const STARTER_CAR = 'mcla_vp_vw_golf_83';
export const ATTRACT_CAR = 'ford_gt';

const models = new Map();
const worldScale = 7.5 / CAR_DENSITY;

// Keep stage and preview consumers waiting for the full mesh. Share one
// retry prompt if an outage affects several parked cars at the same time.
let retry;
function waitForRetry() {
  if (retry) return retry;
  retry = new Promise(resolve => {
    const dialog = document.createElement('dialog');
    dialog.className = 'dlg panel';
    dialog.setAttribute('aria-labelledby', 'mesh-error');
    dialog.innerHTML = '<h2 id="mesh-error">Car unavailable</h2>' +
      '<p>Check your connection and try loading the car again.</p>' +
      '<button class="btn go">Retry</button>';
    const resume = () => dialog.close();
    dialog.querySelector('button').onclick = resume;
    window.addEventListener('online', resume);
    dialog.onclose = () => {
      window.removeEventListener('online', resume);
      dialog.remove();
      retry = null;
      resolve();
    };
    document.body.append(dialog);
    dialog.showModal();
  });
  return retry;
}

async function prepareMesh(id, asset) {
  while (!asset.mesh) {
    try {
      asset.mesh = await loadMesh(id, asset.version);
    } catch (error) {
      console.warn('Unable to load ' + id, error);
      await waitForRetry();
    }
  }
}

export function carModel(id, paintIdx = 0) {
  const paints = CAR_BY_ID[id].paints;
  if (!paints[paintIdx]) paintIdx = 0;
  const key = id + ':' + paintIdx;
  const asset = IMPORTED_CARS[id];
  if (typeof window !== 'undefined' && !asset.ready) {
    asset.ready = prepareMesh(id, asset);
  }
  if (models.has(key)) return models.get(key);
  const { sx, sy, sz } = asset;
  const paint = paints[paintIdx];
  const f = asset.factory, fr = f >> 16, fg = f >> 8 & 255, fb = f & 255;
  const max = Math.max(1, fr, fg, fb);
  const tint = [fr/max, fg/max, fb/max, Math.max(23, max*.44)];
  const m = { name: key, asset, tint, paint: paintIdx ? paint.body : 0, sx, sy, sz, worldScale,
    sw: Math.ceil(sx * worldScale), sh: Math.ceil(sy * worldScale), n: Math.ceil(sz * worldScale) };
  models.set(key, m);
  return m;
}
