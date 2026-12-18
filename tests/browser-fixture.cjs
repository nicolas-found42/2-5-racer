// Fulfil only this checkout's assets inside the isolated browser. No game
// server or localhost URL for a second, audible preview to discover.
const { readFile } = require('node:fs/promises');
const path = require('node:path');
const root = path.resolve(__dirname, '..');
const origin = 'https://racer.test';
const types = { '.html': 'text/html', '.css': 'text/css', '.js': 'text/javascript', '.json': 'application/json', '.woff2': 'font/woff2' };

async function asset(url) {
  const request = new URL(url);
  const file = path.resolve(root, '.' + decodeURIComponent(request.pathname));
  if (request.origin !== origin || !file.startsWith(root + path.sep)) throw Error('Outside test site');
  return { body: await readFile(file), contentType: types[path.extname(file)] || 'application/octet-stream' };
}

// Chrome's --mute-audio alone does not isolate the device speech service.
function silence() {
  for (const name of ['AudioContext', 'webkitAudioContext', 'speechSynthesis']) {
    Object.defineProperty(window, name, { value: undefined });
  }
}
module.exports = { asset, silence, url: origin + '/index.html' };
