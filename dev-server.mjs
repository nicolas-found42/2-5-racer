#!/usr/bin/env node
// Zero-dependency static server with live reload for local UI work.
// Usage: node dev-server.mjs [--port 8000] [--host 127.0.0.1]

import http from 'node:http';
import fs from 'node:fs';
import fsp from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.dirname(fileURLToPath(import.meta.url));
const REAL_ROOT = fs.realpathSync(ROOT);
const arg = (name, fallback) => {
  const args = process.argv.slice(2);
  const eq = args.find(a => a.startsWith(`--${name}=`));
  if (eq) return eq.slice(name.length + 3);
  const i = args.indexOf(`--${name}`);
  return i >= 0 && args[i + 1] !== undefined ? args[i + 1] : fallback;
};
const rawPort = arg('port', process.env.PORT ?? '8000');
const port = Number(rawPort);
if (!Number.isInteger(port) || port < 0 || port > 65535) {
  console.error(`Invalid port: ${rawPort}`);
  process.exit(1);
}
const host = arg('host', process.env.HOST ?? '127.0.0.1');

const MIME = {
  '.html': 'text/html; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.mjs': 'text/javascript; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.md': 'text/plain; charset=utf-8',
  '.txt': 'text/plain; charset=utf-8',
  '.svg': 'image/svg+xml',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.gif': 'image/gif',
  '.webp': 'image/webp',
  '.woff2': 'font/woff2',
  '.ico': 'image/x-icon',
  '.mp3': 'audio/mpeg',
  '.wav': 'audio/wav',
};
const STATUS_TEXT = { 400: 'Bad request', 403: 'Forbidden', 404: 'Not found', 405: 'Method not allowed' };
const RELOAD_ROUTE = '/__dev/reload';
const RELOAD_SCRIPT = '<script data-dev-reload>(() => { let opened = false; const s = new EventSource("/__dev/reload"); s.addEventListener("open", () => { if (opened) location.reload(); opened = true; }); s.addEventListener("reload", () => location.reload()); })();</script>';

function sendText(res, status, text, extra = {}) {
  const body = Buffer.from(`${text}\n`);
  res.writeHead(status, {
    'Content-Type': 'text/plain; charset=utf-8',
    'Content-Length': body.length,
    'Cache-Control': 'no-store',
    ...extra,
  });
  res.end(body);
}

function injectReload(html) {
  const at = html.toLowerCase().lastIndexOf('</body>');
  return at < 0 ? html + RELOAD_SCRIPT : html.slice(0, at) + RELOAD_SCRIPT + html.slice(at);
}

async function resolveFile(rawPath) {
  let decoded;
  try { decoded = decodeURIComponent(rawPath); } catch { return { status: 400 }; }
  if (decoded.includes('\0') || !decoded.startsWith('/')) return { status: 400 };
  const parts = decoded.split('/').filter(Boolean);
  if (parts.some(p => p === '..' || p.startsWith('.'))) return { status: 403 };
  let target = path.resolve(REAL_ROOT, parts.join('/') || 'index.html');
  if (target !== REAL_ROOT && !target.startsWith(REAL_ROOT + path.sep)) return { status: 403 };
  let stat;
  try { stat = await fsp.stat(target); } catch { return { status: 404 }; }
  if (stat.isDirectory()) {
    target = path.join(target, 'index.html');
    try { stat = await fsp.stat(target); } catch { return { status: 404 }; }
  }
  if (!stat.isFile()) return { status: 404 };
  let real;
  try { real = await fsp.realpath(target); } catch { return { status: 404 }; }
  if (real !== REAL_ROOT && !real.startsWith(REAL_ROOT + path.sep)) return { status: 403 };
  return { status: 200, file: real, ext: path.extname(real).toLowerCase() };
}

async function serveStatic(req, res, rawPath) {
  const found = await resolveFile(rawPath);
  if (found.status !== 200) return sendText(res, found.status, STATUS_TEXT[found.status]);
  let body;
  try { body = await fsp.readFile(found.file); } catch { return sendText(res, 404, STATUS_TEXT[404]); }
  if (found.ext === '.html') body = Buffer.from(injectReload(body.toString('utf8')), 'utf8');
  res.writeHead(200, {
    'Content-Type': MIME[found.ext] || 'application/octet-stream',
    'Content-Length': body.length,
    'Cache-Control': 'no-store',
  });
  res.end(req.method === 'HEAD' ? undefined : body);
}

const clients = new Set();
function broadcast(name) {
  const payload = `event: reload\ndata: ${JSON.stringify(name)}\n\n`;
  for (const res of clients) {
    try { res.write(payload); } catch { clients.delete(res); }
  }
}

const server = http.createServer(async (req, res) => {
  if (req.method !== 'GET' && req.method !== 'HEAD') {
    return sendText(res, 405, STATUS_TEXT[405], { Allow: 'GET, HEAD' });
  }
  const raw = req.url || '/';
  const q = raw.indexOf('?');
  const rawPath = q === -1 ? raw : raw.slice(0, q);
  if (rawPath === RELOAD_ROUTE && req.method === 'GET') {
    res.writeHead(200, {
      'Content-Type': 'text/event-stream',
      'Cache-Control': 'no-cache, no-store',
      Connection: 'keep-alive',
      'X-Accel-Buffering': 'no',
    });
    res.write(': connected\n\n');
    clients.add(res);
    req.on('close', () => clients.delete(res));
    return;
  }
  try {
    await serveStatic(req, res, rawPath);
  } catch (err) {
    console.error(err);
    if (!res.headersSent) sendText(res, 500, 'Internal server error');
    else res.end();
  }
});

const pingTimer = setInterval(() => {
  for (const res of clients) {
    try { res.write(': ping\n\n'); } catch { clients.delete(res); }
  }
}, 20000);
pingTimer.unref();

let watcher;
let reloadTimer;
try {
  watcher = fs.watch(REAL_ROOT, { recursive: true }, (_event, filename) => {
    if (!filename) return;
    const rel = String(filename).replace(/\\/g, '/');
    if (rel.split('/').some(p => p.startsWith('.') || p === 'node_modules')) return;
    if (!/\.(html|css|js|mjs)$/i.test(rel)) return;
    clearTimeout(reloadTimer);
    reloadTimer = setTimeout(() => broadcast(rel), 80);
  });
  watcher.on('error', err => console.warn(`Watcher warning: ${err.message}`));
} catch (err) {
  console.warn(`Live reload watcher unavailable: ${err.message}`);
}

let closing = false;
function shutdown() {
  if (closing) return;
  closing = true;
  clearInterval(pingTimer);
  clearTimeout(reloadTimer);
  watcher?.close();
  for (const res of clients) res.end();
  clients.clear();
  server.close(() => process.exit(0));
  server.closeAllConnections?.();
  setTimeout(() => process.exit(0), 1000).unref();
}
process.once('SIGINT', shutdown);
process.once('SIGTERM', shutdown);

server.on('error', err => {
  watcher?.close();
  clearInterval(pingTimer);
  if (err.code === 'EADDRINUSE') console.error(`Port ${port} is already in use. Try --port ${port + 1}.`);
  else console.error(err.message);
  process.exit(1);
});

server.listen(port, host, () => {
  const addr = server.address();
  const shownPort = typeof addr === 'object' && addr ? addr.port : port;
  console.log(`2-5-racer dev server: http://${host}:${shownPort}`);
  console.log('Live reload is on. Press Ctrl+C to stop.');
});
