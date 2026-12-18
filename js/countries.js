
// ---------- countries, themes, stages ----------
// ramps run dark -> light. Road palettes are per surface.
import { STAGE_SCRIPTS } from './scripts.js';
import { SURFS, SURF } from './tracks.js';


export const ROADS = {
  tarmac: { c: [0x34363d, 0x3d4047, 0x464950, 0x50535b], line: 0xd9d6c6 },
  cobble: { c: [0x6a665f, 0x7c776e, 0x8e897e, 0xa09a8e] },
  wood: { c: [0x6b4a30, 0x7c5838, 0x8a6240, 0x9a7048] },
  ice: { c: [0x8fb8d4, 0xa6cbe2, 0xbcdaec, 0xd4e9f5] },
};
export const COUNTRIES = [
  {
    id: 'fi', name: 'Finland', rally: 'Lakeland Rally', surf: 'gravel', width: 50, blurb: 'Fast gravel through pine forest. Flat out over the crests.',
    theme: {
      ground: [0x3d7838, 0x498841, 0x569849, 0x66a852], ground2: [0x6c9840, 0x7da848, 0x90b852, 0xa2c65e], floor: [0x2c5a31, 0x356737, 0x3e743d, 0x488243],
      patch: 0.56, tuft: 'grass', tuftC: [0x86c060, 0x2f6431], hill: 0.5,
      road: { gravel: { c: [0x8a7c66, 0x9f9177, 0xb0a287, 0xc2b497] } },
      water: [0x235a94, 0x2e6fae, 0x4589c4], shore: [0x6f8246, 0xb5a777], lake: 0.6, lakeScale: 520,
      forest: { thr: 0.44, dens: 0.6, m: [['pine0', 3], ['pine1', 4], ['pine2', 3], ['spruce0', 3], ['spruce1', 2], ['birch0', 2], ['birch1', 1.5]] },
      open: { dens: 0.07, m: [['birch0', 3], ['birch1', 2], ['boulder1', 2], ['boulder2', 1], ['bush_fi', 4], ['berry', 3], ['pine0', 1]] },
      side: { dens: 0.22, m: [['boulder0', 3], ['bush_fi', 3], ['berry', 3], ['boulder1', 1], ['logs', 0.25]] },
      village: { houses: [['cabin_red', 4], ['cabin_yellow', 3], ['sauna', 2], ['barn_red', 1.5]], props: [['mailbox', 2], ['logs', 2], ['parked0', 1], ['parked2', 1], ['bench', 1]], fence: 'fence' },
      herd: [['moose', 1]], herdEvery: 190, campEvery: 420, lakeProps: [['dock', 1], ['boat', 2]], rail: 'rail_wood',
    },
    stages: [
      { id: 'fi1', name: 'Koivula', tod: 'day', weather: 'clear', blurb: 'A short, fast opener with five crests.' },
      { id: 'fi2', name: 'Mustalampi', tod: 'sunset', weather: 'clear', blurb: 'Two wooden bridges between the lakes.' },
      { id: 'fi3', name: 'Hirvikangas', tod: 'day', weather: 'fog', blurb: 'Long, fast and misty. Trust the notes.' },
    ],
  },
  {
    id: 'it', name: 'Italy', rally: 'Rally dei Colli', surf: 'tarmac', width: 46, blurb: 'Grippy tarmac between vineyards and stone villages.',
    theme: {
      ground: [0x7f9443, 0x90a34c, 0xa2b256, 0xb3c062], ground2: [0xb3955a, 0xc3a566, 0xd1b573, 0xdec482], floor: [0x64803d, 0x738e45, 0x829c4d, 0x91aa56],
      patch: 0.54, tuft: 'grass', tuftC: [0xc8d47a, 0x66803a], hill: 0.6, field: 'vine',
      road: {},
      water: [0x2a6a8a, 0x3a84a4, 0x58a2bc], shore: [0x8f9a52, 0xcdbb8a], lake: 0.72, lakeScale: 600,
      forest: { thr: 0.52, dens: 0.34, m: [['olive0', 4], ['olive1', 4], ['cypress0', 2], ['cypress1', 2], ['stonepine', 1.5], ['poplar', 1]] },
      open: { dens: 0.06, m: [['cypress0', 3], ['cypress1', 3], ['olive0', 2], ['haystack', 1.5], ['stonepine', 1], ['poplar', 1.5]] },
      side: { dens: 0.2, m: [['wall', 3], ['cypress0', 1.2], ['vine', 4], ['bale', 0.6]] },
      village: { houses: [['villa', 3], ['villa_pink', 3], ['farm_it', 2], ['church', 0.7]], props: [['umbrella', 2], ['scooter', 2], ['bench', 1.5], ['lamp', 2], ['parked1', 1], ['parked3', 1], ['fountain', 0.3]], fence: 'wall' },
      herd: [['goat', 1]], herdEvery: 170, campEvery: 420, rail: 'rail_stone', kerbs: true,
    },
    stages: [
      { id: 'it1', name: 'Vigna Alta', tod: 'day', weather: 'clear', blurb: 'Vineyard lanes with a cobbled village in the middle.' },
      { id: 'it2', name: 'Borgo San Lupo', tod: 'day', weather: 'clear', blurb: 'Square corners through two old towns.' },
      { id: 'it3', name: 'Passo del Falco', tod: 'sunset', weather: 'clear', blurb: 'Hairpin after hairpin as the sun goes down.' },
    ],
  },
  {
    id: 'ke', name: 'Kenya', rally: 'Savanna Rally', surf: 'dirt', width: 56, blurb: 'Wide red dirt, river crossings and big sky.',
    theme: {
      ground: [0xb39344, 0xc3a34e, 0xd1b25a, 0xdec068], ground2: [0x96562f, 0xab6638, 0xbd7642, 0xcc864e], floor: [0x8f9240, 0x9fa148, 0xafb052, 0xbfbe5e],
      patch: 0.58, tuft: 'grass', tuftC: [0xeed68a, 0x8a7434], hill: 0.35,
      road: { dirt: { c: [0xa25430, 0xb7663a, 0xc77646, 0xd58854] } },
      water: [0x2f6a66, 0x3f8478, 0x62a08a], shore: [0x7a8a3a, 0x9a6a3c], lake: 0.74, lakeScale: 500,
      forest: { thr: 0.56, dens: 0.2, m: [['acacia0', 3], ['acacia1', 4], ['acacia2', 3], ['baobab', 0.8], ['drybush', 3]] },
      open: { dens: 0.11, m: [['acacia1', 2.5], ['acacia0', 1], ['drybush', 4], ['savgrass', 6], ['termite', 2], ['redrock1', 1.5], ['redrock2', 1], ['kopje', 0.45], ['baobab', 0.5]] },
      side: { dens: 0.26, m: [['savgrass', 6], ['drybush', 3], ['redrock0', 3], ['redrock1', 1]] },
      village: { houses: [['hut0', 4], ['hut1', 4], ['stall', 2]], props: [['pots', 2], ['barrel', 1], ['thorn', 3], ['parked4', 0.6], ['stall', 1]], fence: 'thorn' },
      herd: [['zebra', 4], ['wildebeest', 4], ['gazelle', 4], ['giraffe', 2.5], ['elephant', 1.8], ['buffalo', 1.5], ['ostrich', 1.5], ['rhino', 0.7]], herdEvery: 38, rail: 'rail_wood',
      trek: { m: 'wildebeest', m2: 'zebra', mix: 0.18, n: 75, rows: 3, gap: 12, skip: 0.15, count: 2 }, shoreBirds: 'flamingo',
      camp: [['jeep', 3], ['hut0', 1], ['stall', 1], ['pots', 1], ['barrel', 1]], campEvery: 300, cliff: [0x70381f, 0x8e4c2a, 0xb26c3e, 0xdca468],
    },
    stages: [
      { id: 'ke1', name: 'Acacia Plains', tod: 'day', weather: 'clear', blurb: 'Long straights. Keep it pinned and watch the kinks.' },
      { id: 'ke2', name: 'Mto Mwekundu', tod: 'day', weather: 'clear', blurb: 'Three river fords. Lift before the water.' },
      { id: 'ke3', name: 'Kopje Run', tod: 'sunset', weather: 'clear', blurb: 'The long one, into a red evening.' },
    ],
  },
  {
    id: 'se', name: 'Sweden', rally: 'Rally Vinterland', surf: 'snow', width: 50, blurb: 'Snow and ice. Slow in, sideways out.',
    theme: {
      ground: [0xc6d6e8, 0xd9e5f2, 0xe9f1f9, 0xf7fbff], ground2: [0xb9cbe0, 0xcbdaeb, 0xdce7f3, 0xebf2f9], floor: [0xb4c6dc, 0xc6d5e7, 0xd7e3f0, 0xe6eef7],
      patch: 0.6, tuft: 'snow', tuftC: [0xffffff, 0xaec2da], hill: 0.9,
      road: { snow: { c: [0x90a5c0, 0xa5b8cf, 0xbac9db, 0xcedae8] } },
      water: [0x8fb8d4, 0xa6cbe2, 0xbcdaec], shore: [0xd4e2ee, 0xe6eff7], lake: 0.62, lakeScale: 520, frozen: true,
      forest: { thr: 0.46, dens: 0.55, m: [['snowspruce0', 3], ['snowspruce1', 4], ['snowspruce2', 3], ['snowpine', 3], ['barebirch0', 1.5], ['barebirch1', 1.5]] },
      open: { dens: 0.05, m: [['barebirch0', 3], ['barebirch1', 3], ['snowrock1', 2], ['snowrock2', 1], ['snowdrift', 4], ['snowspruce0', 1], ['snowman', 0.15]] },
      side: { dens: 0.3, m: [['snowpole', 5], ['snowdrift', 3], ['snowrock0', 2]] },
      village: { houses: [['cottage_snow', 4], ['cottage_blue', 3], ['icehut', 1]], props: [['woodpile', 3], ['snowman', 1.5], ['parked0', 1], ['parked3', 1], ['lamp', 1.5]], fence: 'fence' },
      herd: [['reindeer', 1]], herdEvery: 150, campEvery: 420, lakeProps: [['icehut', 1]], rail: 'rail_wood',
    },
    stages: [
      { id: 'se1', name: 'Frostviken', tod: 'day', weather: 'clear', blurb: 'Packed snow under a low sun.' },
      { id: 'se2', name: 'Isfjärden', tod: 'day', weather: 'snow', blurb: 'Straight across a frozen lake. Sheet ice.' },
      { id: 'se3', name: 'Norrsken', tod: 'night', weather: 'snow', blurb: 'Night, snowfall, and headlights.' },
    ],
  },
  {
    id: 'wa', name: 'Wales', rally: 'Rali Cymru', surf: 'mud', width: 46, blurb: 'Narrow, wet forest tracks. Mud all the way.',
    theme: {
      ground: [0x2e6833, 0x39783a, 0x468841, 0x54974a], ground2: [0x64663a, 0x747441, 0x848249, 0x949052], floor: [0x234f2c, 0x2b5b32, 0x346838, 0x3d753f],
      patch: 0.55, tuft: 'grass', tuftC: [0x7ab858, 0x245228], hill: 0.7,
      road: { mud: { c: [0x473829, 0x574432, 0x67523b, 0x776045] } },
      water: [0x2f4f5a, 0x3d6470, 0x55808c], shore: [0x4a6a3a, 0x6a5a40], lake: 0.68, lakeScale: 480,
      forest: { thr: 0.47, dens: 0.55, m: [['sitka0', 4], ['sitka1', 4], ['oak0', 2], ['oak1', 1.5], ['oak2', 1]] },
      open: { dens: 0.08, m: [['gorse', 4], ['heather', 5], ['fern', 5], ['oak1', 1], ['sheep_a', 1.5], ['sheep_b', 1.5], ['rock_jp', 1]] },
      side: { dens: 0.3, m: [['fern', 5], ['gorse', 2], ['wall', 2.5], ['hedge', 1.5], ['logs', 0.5], ['rock_jp', 1]] },
      village: { houses: [['cottage_stone', 4], ['cottage_white', 3], ['chapel', 1]], props: [['phonebox', 1], ['bench', 2], ['gate', 1.5], ['parked2', 1], ['parked4', 1], ['lamp', 1.5]], fence: 'wall' },
      herd: [['sheep_a', 1], ['sheep_b', 1]], herdEvery: 130, campEvery: 460, rail: 'rail_stone',
    },
    stages: [
      { id: 'wa1', name: 'Coed Mawr', tod: 'day', weather: 'rain', blurb: 'Twisting forest mud in the rain.' },
      { id: 'wa2', name: 'Bwlch y Defaid', tod: 'day', weather: 'fog', blurb: 'Open moor in the cloud. Mind the sheep.' },
      { id: 'wa3', name: 'Castell Du', tod: 'dusk', weather: 'rain', blurb: 'The long wet one, past the black castle.' },
    ],
  },
  {
    id: 'ma', name: 'Morocco', rally: 'Rallye des Dunes', surf: 'sand', width: 54, blurb: 'Soft sand, rocky piste and mud-brick towns.',
    theme: {
      ground: [0xd4a464, 0xe1b472, 0xecc280, 0xf5d090], ground2: [0xb38357, 0xc09063, 0xcc9e6f, 0xd7ac7c], floor: [0x9a9a4a, 0xaaa852, 0xbab65c, 0xc8c468],
      patch: 0.58, tuft: 'ripple', tuftC: [0xfbe0a8, 0xc09458], hill: 1.0,
      road: { sand: { c: [0xc09866, 0xcea873, 0xdab681, 0xe6c590] }, dirt: { c: [0x9c7650, 0xab855c, 0xb99468, 0xc6a375] } },
      water: [0x2a7a8a, 0x3a94a4, 0x5ab0bc], shore: [0x6a9a4a, 0xd9b87a], lake: 0.8, lakeScale: 420,
      forest: { thr: 0.6, dens: 0.32, m: [['palm0', 3], ['palm1', 4], ['palm2', 3], ['agave', 2], ['dunegrass', 2]] },
      open: { dens: 0.075, m: [['dunegrass', 6], ['sandrock1', 2], ['sandrock2', 1.5], ['agave', 2], ['mesa', 0.45], ['palm1', 0.8], ['palm0', 0.4]] },
      side: { dens: 0.2, m: [['dunegrass', 5], ['sandrock0', 3], ['barrel', 0.6], ['sandrock1', 1]] },
      village: { houses: [['kasbah', 3], ['kasbah_small', 4], ['kasbah_white', 3], ['ktower', 1]], props: [['pots', 3], ['stall', 2], ['well', 0.6], ['palm1', 2], ['wall_sand', 3], ['tent', 1], ['camel', 1]], fence: 'wall_sand' },
      herd: [['camel', 2], ['goat', 2.5], ['gazelle', 1]], herdEvery: 80, rail: 'rail_stone',
      trek: { m: 'camel', n: 11, rows: 1, gap: 17, lead: true, count: 2 },
      camp: [['tent', 3], ['camel', 2], ['pots', 1.5], ['jeep', 0.8]], campEvery: 300, cliff: [0x8a6238, 0xa87a48, 0xc89a62, 0xf0d09a],
    },
    stages: [
      { id: 'ma1', name: 'Erg Sahra', tod: 'day', weather: 'clear', blurb: 'Open dunes. Momentum is everything.' },
      { id: 'ma2', name: 'Oued Kasbah', tod: 'day', weather: 'clear', blurb: 'Through the palm grove and two walled towns.' },
      { id: 'ma3', name: 'Bab el Atlas', tod: 'sunset', weather: 'sand', blurb: 'A sandstorm rolls in over the long piste.' },
    ],
  },
  {
    id: 'jp', name: 'Japan', rally: 'Touge Rally', surf: 'tarmac', width: 44, blurb: 'Mountain-pass tarmac under the cherry blossom.',
    theme: {
      ground: [0x387842, 0x44874a, 0x529854, 0x62a85e], ground2: [0x7aa04e, 0x8ab058, 0x9abe62, 0xaacc6e], floor: [0x2a5c36, 0x33693d, 0x3c7644, 0x45834b],
      patch: 0.6, tuft: 'petal', tuftC: [0xf8c8d8, 0x2a5c36], hill: 0.8, field: 'rice',
      road: {},
      water: [0x2a6a7a, 0x3a8494, 0x58a2ac], shore: [0x5a8a4a, 0x9a9a7a], lake: 0.7, lakeScale: 460,
      forest: { thr: 0.46, dens: 0.5, m: [['cedar0', 3], ['cedar1', 3], ['sakura0', 2], ['sakura1', 2.5], ['sakura2', 2], ['maple0', 1], ['maple1', 1], ['bamboo', 2]] },
      open: { dens: 0.06, m: [['sakura1', 3], ['sakura2', 2], ['bush_jp', 4], ['rock_jp', 2], ['bamboo', 2], ['maple0', 1]] },
      side: { dens: 0.3, m: [['rail', 6], ['bush_jp', 3], ['sign_jp', 0.6], ['pole_jp', 1], ['lantern', 0.8], ['nobori', 0.8]] },
      village: { houses: [['minka', 4], ['minka_small', 4], ['shop_jp', 2], ['pagoda', 0.5]], props: [['vending', 2.5], ['lantern', 3], ['keitruck', 1.5], ['nobori', 2], ['pole_jp', 2], ['bench', 1], ['torii', 0.4]], fence: 'rail' },
      herd: [['sika', 1]], herdEvery: 170, campEvery: 460, rail: 'rail', kerbs: true,
    },
    stages: [
      { id: 'jp1', name: 'Sakura Ridge', tod: 'day', weather: 'clear', blurb: 'Blossom season on the ridge road.' },
      { id: 'jp2', name: 'Kawa Valley', tod: 'dusk', weather: 'rain', blurb: 'Rain in the valley. Two bridges, one town.' },
      { id: 'jp3', name: 'Midnight Touge', tod: 'night', weather: 'clear', blurb: 'The final stage. The whole pass, in the dark.' },
    ],
  },
];
export const STAGES = [], STAGE_BY_ID = {};
COUNTRIES.forEach((c, ci) => c.stages.forEach((s, si) => { s.country = c; s.ci = ci; s.si = si; s.no = STAGES.length; s.script = STAGE_SCRIPTS[s.id]; STAGES.push(s); STAGE_BY_ID[s.id] = s; }));
// rivals: pace factor against par, lower is quicker
export const RIVALS = [
  { name: 'A. Virtanen', flag: 'fi', pace: 1.06 }, { name: 'L. Moretti', flag: 'it', pace: 1.11 }, { name: 'K. Odhiambo', flag: 'ke', pace: 1.17 },
  { name: 'E. Lindqvist', flag: 'se', pace: 1.24 }, { name: 'G. Pryce', flag: 'wa', pace: 1.32 }, { name: 'Y. Benali', flag: 'ma', pace: 1.42 }, { name: 'H. Sato', flag: 'jp', pace: 1.55 },
];
export const POINTS = [25, 18, 15, 12, 10, 8, 6, 4];
export const TOD = {
  day: { amb: null },
  sunset: { amb: [255, 196, 150], glow: [255, 140, 60, 0.16] },
  dusk: { amb: [150, 150, 200], lights: true, dark: 0.45 },
  night: { amb: [84, 92, 150], lights: true, dark: 1 },
};
