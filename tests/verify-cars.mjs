// Verify all car models can be built by the game's carModel() function.
// Run with: node tests/verify-cars.mjs

import { readFileSync } from 'fs';
import { join, dirname } from 'path';
import { fileURLToPath } from 'url';

const __dirname = dirname(fileURLToPath(import.meta.url));
const root = join(__dirname, '..');

// Proper canvas mock
function createMockCanvas(w = 300, h = 150) {
  const ctx = {
    canvas: null,
    createImageData: (w, h) => ({ data: new Uint8ClampedArray(w * h * 4), width: w, height: h }),
    putImageData: () => {},
    drawImage: () => {},
    getImageData: (x, y, w, h) => ({ data: new Uint8ClampedArray(w * h * 4), width: w, height: h }),
    setTransform: () => {},
    clearRect: () => {},
    fillRect: () => {},
    imageSmoothingEnabled: false,
    globalCompositeOperation: 'source-over',
    fillStyle: '',
  };
  const canvas = {
    width: w, height: h,
    getContext: () => ctx,
    style: {},
  };
  ctx.canvas = canvas;
  return canvas;
}

const document = {
  getElementById: () => null,
  querySelectorAll: () => [],
  createElement: (tag) => {
    if (tag === 'canvas') return createMockCanvas();
    return { getContext: () => ({}) };
  },
};
const location = { hash: '' };
const window = {};

// Load game files and concatenate
const files = [
  'js/00_util.js',
  'js/10_vox.js',
  'js/cars_imported.js',
  'js/11_cars.js',
];

let combined = '';
for (const f of files) {
  combined += readFileSync(join(root, f), 'utf8') + '\n';
}

// Append code to export the needed variables
combined += `
;globalThis.__test = { CARS, carModel, IMPORTED_CARS: typeof IMPORTED_CARS !== 'undefined' ? IMPORTED_CARS : null };
`;

// Evaluate in a function scope with mocks
const func = new Function('document', 'location', 'window', combined);
func(document, location, window);

const { CARS, carModel, IMPORTED_CARS } = globalThis.__test;

console.log('Testing car model building...\n');

if (!CARS) {
  console.error('ERROR: CARS array not found');
  process.exit(1);
}
if (!carModel) {
  console.error('ERROR: carModel function not found');
  process.exit(1);
}

console.log(`Found ${CARS.length} cars total`);
console.log(`  Original cars: ${CARS.filter(c => !c.voxelData).length}`);
console.log(`  Imported cars: ${CARS.filter(c => c.voxelData).length}`);
console.log('');

let passed = 0;
let failed = 0;

for (const car of CARS) {
  for (let paint = 0; paint < car.paints.length; paint++) {
    try {
      const model = carModel(car.id, paint);
      if (!model || !model.strip || !model.sw || !model.sh || !model.n) {
        console.error(`  FAIL ${car.id}:${paint} — invalid model object`);
        failed++;
      } else {
        passed++;
      }
    } catch (e) {
      console.error(`  FAIL ${car.id}:${paint} — ${e.message}`);
      failed++;
    }
  }
}

console.log('');
console.log(`Results: ${passed} passed, ${failed} failed`);

// Also verify IMPORTED_CARS data
if (IMPORTED_CARS) {
  const importedIds = Object.keys(IMPORTED_CARS);
  console.log(`\nIMPORTED_CARS: ${importedIds.length} entries`);
  let dataFailed = 0;
  for (const id of importedIds) {
    const data = IMPORTED_CARS[id];
    if (!data.sx || !data.sy || !data.sz || !data.palette || !data.data) {
      console.error(`  FAIL ${id} — missing required fields`);
      dataFailed++;
    }
  }
  if (dataFailed === 0) {
    console.log(`  All ${importedIds.length} entries have required fields`);
  } else {
    failed += dataFailed;
  }
} else {
  console.error('\nERROR: IMPORTED_CARS not found');
  failed++;
}

console.log('');
if (failed > 0) {
  console.error(`${failed} failures`);
  process.exit(1);
} else {
  console.log('All car models build successfully!');
  process.exit(0);
}
