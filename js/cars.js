import { loadMesh } from './car_mesh.js';
import { IMPORTED_CARS, CAR_DENSITY } from './cars_data.js';

// Keep save indices stable. Mesh material flags identify paintable surfaces.
function paints(id) {
  const factory = IMPORTED_CARS[id].factory;
  return [
    { name: 'Factory', body: factory, acc: 0x222836 },
    { name: 'Rally', body: 0xe44626, acc: 0xf0ede4 },
    { name: 'Midnight', body: 0x242940, acc: 0x222836 },
    { name: 'Sunset', body: 0xf39034, acc: 0xf6c42d },
    { name: 'Mint', body: 0x3fa66b, acc: 0xf0ede4 },
  ];
}

export const CARS = [{ id: '49_coupe', name: 'FORD 49', tag: 'ford-racing-2',
    price: 3000, source: 'ford-racing-2', code: '49_coupe',
    power: 1.0, top: 0.95, grip: 1.0, steer: 1.05, loose: 1.0, drive: 'rwd',
    paints: paints('49_coupe') },
  { id: 'cobra', name: 'SVT COBRA', tag: 'ford-racing-2',
    price: 3000, source: 'ford-racing-2', code: 'cobra',
    power: 1.0, top: 0.95, grip: 1.0, steer: 1.05, loose: 1.0, drive: 'rwd',
    paints: paints('cobra') },
  { id: 'ford_gt', name: 'FORD GT', tag: 'ford-racing-2',
    price: 3000, source: 'ford-racing-2', code: 'ford_gt',
    power: 1.0, top: 0.95, grip: 1.0, steer: 1.05, loose: 1.0, drive: 'rwd',
    paints: paints('ford_gt') },
  { id: 'focus_wrc', name: 'FOCUS WRC', tag: 'ford-racing-2',
    price: 3000, source: 'ford-racing-2', code: 'focus_wrc',
    power: 1.0, top: 0.95, grip: 1.0, steer: 1.05, loose: 1.0, drive: 'rwd',
    paints: paints('focus_wrc') },
  { id: 'f150', name: 'F-150 FLARESIDE', tag: 'ford-racing-2',
    price: 3000, source: 'ford-racing-2', code: 'f150',
    power: 1.0, top: 0.95, grip: 1.0, steer: 1.05, loose: 1.0, drive: 'rwd',
    paints: paints('f150') },
  { id: 'gt_simulation_a_a7r', name: 'RX-7 A-spec LM', tag: 'gran-turismo',
    price: 8000, source: 'gran-turismo', code: 'gt_simulation_a_a7r',
    power: 1.0, top: 1.0, grip: 1.0, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('gt_simulation_a_a7r') },
  { id: 'gt_simulation_a_ian', name: 'EUNOS ROADSTER', tag: 'gran-turismo',
    price: 8000, source: 'gran-turismo', code: 'gt_simulation_a_ian',
    power: 1.0, top: 1.0, grip: 1.0, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('gt_simulation_a_ian') },
  { id: 'gt_simulation_hnsnn', name: 'NSX TypeS Zero', tag: 'gran-turismo',
    price: 8000, source: 'gran-turismo', code: 'gt_simulation_hnsnn',
    power: 1.0, top: 1.0, grip: 1.0, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('gt_simulation_hnsnn') },
  { id: 'gt_simulation_c_30n', name: 'CAMARO Z28 30th', tag: 'gran-turismo',
    price: 8000, source: 'gran-turismo', code: 'gt_simulation_c_30n',
    power: 1.0, top: 1.0, grip: 1.0, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('gt_simulation_c_30n') },
  { id: 'gt_simulation_d_pgr', name: 'VIPER GTS-R', tag: 'gran-turismo',
    price: 8000, source: 'gran-turismo', code: 'gt_simulation_d_pgr',
    power: 1.0, top: 1.0, grip: 1.0, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('gt_simulation_d_pgr') },
  { id: 'gt4_ac_0014', name: 'AC 427 S/C 66', tag: 'gran-turismo-4',
    price: 8000, source: 'gran-turismo-4', code: 'gt4_ac_0014',
    power: 1.05, top: 1.0, grip: 1.0, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('gt4_ac_0014') },
  { id: 'gt4_alfa0001', name: 'ALFA ROMEO GTA 65', tag: 'gran-turismo-4',
    price: 8000, source: 'gran-turismo-4', code: 'gt4_alfa0001',
    power: 1.05, top: 1.0, grip: 1.0, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('gt4_alfa0001') },
  { id: 'gt4_asl_0001', name: 'ARTA GARAeya 03', tag: 'gran-turismo-4',
    price: 8000, source: 'gran-turismo-4', code: 'gt4_asl_0001',
    power: 1.05, top: 1.0, grip: 1.0, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('gt4_asl_0001') },
  { id: 'gt4_bmw_0002', name: 'BMW 120i 04', tag: 'gran-turismo-4',
    price: 8000, source: 'gran-turismo-4', code: 'gt4_bmw_0002',
    power: 1.05, top: 1.0, grip: 1.0, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('gt4_bmw_0002') },
  { id: 'gt4_ford0014', name: 'FORD GT 04', tag: 'gran-turismo-4',
    price: 8000, source: 'gran-turismo-4', code: 'gt4_ford0014',
    power: 1.05, top: 1.0, grip: 1.0, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('gt4_ford0014') },
  { id: 'mc3_vp_350z_04', name: 'NISSAN 350Z', tag: 'midnight-club-3-remix',
    price: 12000, source: 'midnight-club-3-remix', code: 'mc3_vp_350z_04',
    power: 1.1, top: 1.0, grip: 0.98, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('mc3_vp_350z_04') },
  { id: 'mc3_vp_charger_69', name: 'CHARGER 69', tag: 'midnight-club-3-remix',
    price: 12000, source: 'midnight-club-3-remix', code: 'mc3_vp_charger_69',
    power: 1.1, top: 1.0, grip: 0.98, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('mc3_vp_charger_69') },
  { id: 'mc3_vp_belair_57', name: 'BELAIR 57', tag: 'midnight-club-3-remix',
    price: 12000, source: 'midnight-club-3-remix', code: 'mc3_vp_belair_57',
    power: 1.1, top: 1.0, grip: 0.98, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('mc3_vp_belair_57') },
  { id: 'mc3_vp_skyline_02', name: 'SKYLINE R34', tag: 'midnight-club-3-remix',
    price: 12000, source: 'midnight-club-3-remix', code: 'mc3_vp_skyline_02',
    power: 1.1, top: 1.0, grip: 0.98, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('mc3_vp_skyline_02') },
  { id: 'mc3_vp_corvette_68', name: 'CORVETTE 68', tag: 'midnight-club-3-remix',
    price: 12000, source: 'midnight-club-3-remix', code: 'mc3_vp_corvette_68',
    power: 1.1, top: 1.0, grip: 0.98, steer: 1.02, loose: 1.0, drive: 'rwd',
    paints: paints('mc3_vp_corvette_68') },
  { id: 'mcla_vp_aud_r8_08', name: 'AUDI R8', tag: 'midnight-club-los-angeles',
    price: 15000, source: 'midnight-club-los-angeles', code: 'mcla_vp_aud_r8_08',
    power: 1.15, top: 1.05, grip: 0.98, steer: 1.0, loose: 1.0, drive: 'rwd',
    paints: paints('mcla_vp_aud_r8_08') },
  { id: 'mcla_vp_chv_camaross_69', name: 'CAMARO SS 69', tag: 'midnight-club-los-angeles',
    price: 15000, source: 'midnight-club-los-angeles', code: 'mcla_vp_chv_camaross_69',
    power: 1.15, top: 1.05, grip: 0.98, steer: 1.0, loose: 1.0, drive: 'rwd',
    paints: paints('mcla_vp_chv_camaross_69') },
  { id: 'mcla_vp_lam_miura_71', name: 'LAMBORGHINI MIURA', tag: 'midnight-club-los-angeles',
    price: 15000, source: 'midnight-club-los-angeles', code: 'mcla_vp_lam_miura_71',
    power: 1.15, top: 1.05, grip: 0.98, steer: 1.0, loose: 1.0, drive: 'rwd',
    paints: paints('mcla_vp_lam_miura_71') },
  { id: 'mcla_vp_mit_eclipse_99', name: 'MITSUBISHI ECLIPSE', tag: 'midnight-club-los-angeles',
    price: 15000, source: 'midnight-club-los-angeles', code: 'mcla_vp_mit_eclipse_99',
    power: 1.15, top: 1.05, grip: 0.98, steer: 1.0, loose: 1.0, drive: 'rwd',
    paints: paints('mcla_vp_mit_eclipse_99') },
  { id: 'mcla_vp_vw_golf_83', name: 'VW GOLF GTI', tag: 'midnight-club-los-angeles',
    price: 15000, source: 'midnight-club-los-angeles', code: 'mcla_vp_vw_golf_83',
    power: 1.15, top: 1.05, grip: 0.98, steer: 1.0, loose: 1.0, drive: 'rwd',
    paints: paints('mcla_vp_vw_golf_83') },
];
export const CAR_BY_ID = {}; CARS.forEach(c => CAR_BY_ID[c.id] = c);
// First imported car is the free starter
CARS[0].price = 0;
export const STARTER_CAR = CARS[0].id;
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
