#!/usr/bin/env node
// Verifies the live-reload dev server: static serving, injection, path safety, SSE reload, busy port, shutdown.
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import fs from 'node:fs/promises';
import http from 'node:http';
import net from 'node:net';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const SERVER = path.join(ROOT, 'dev-server.mjs');

function startServer(dir, args = []) {
  const child = spawn(process.execPath, [path.join(dir, 'dev-server.mjs'), ...args], {
    cwd: dir,
    stdio: ['ignore', 'pipe', 'pipe'],
  });
  let stdout = '';
  let stderr = '';
  child.stdout.setEncoding('utf8');
  child.stderr.setEncoding('utf8');
  child.stdout.on('data', d => { stdout += d; });
  child.stderr.on('data', d => { stderr += d; });
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error(`server start timeout\n${stdout}${stderr}`)), 5000);
    const check = () => {
      const m = stdout.match(/http:\/\/[^\s]+/);
      if (!m) return;
      clearTimeout(timer);
      const url = new URL(m[0]);
      resolve({ child, port: Number(url.port), getOutput: () => ({ stdout, stderr }) });
    };
    child.stdout.on('data', check);
    child.once('exit', code => {
      clearTimeout(timer);
      reject(new Error(`server exited ${code}\n${stdout}${stderr}`));
    });
  });
}

async function stopChild(child) {
  if (!child || child.exitCode !== null) return;
  await new Promise(resolve => {
    const timer = setTimeout(() => { child.kill('SIGKILL'); resolve(); }, 3000);
    child.once('exit', () => { clearTimeout(timer); resolve(); });
    child.kill('SIGTERM');
  });
}

function request(port, rawPath, method = 'GET') {
  return new Promise((resolve, reject) => {
    const req = http.request({ hostname: '127.0.0.1', port, path: rawPath, method }, res => {
      const chunks = [];
      res.on('data', c => chunks.push(c));
      res.on('end', () => resolve({
        status: res.statusCode,
        headers: res.headers,
        body: Buffer.concat(chunks).toString('utf8'),
      }));
    });
    req.setTimeout(4000, () => req.destroy(new Error(`request timeout: ${rawPath}`)));
    req.on('error', reject);
    req.end();
  });
}

function openSSE(port) {
  return new Promise((resolve, reject) => {
    const req = http.request({
      hostname: '127.0.0.1',
      port,
      path: '/__dev/reload',
      headers: { Accept: 'text/event-stream' },
    }, res => {
      if (res.statusCode !== 200) return reject(new Error(`SSE status ${res.statusCode}`));
      res.setEncoding('utf8');
      let buf = '';
      const waiters = [];
      res.on('data', chunk => {
        buf += chunk;
        for (const w of [...waiters]) {
          if (!w.pred(buf)) continue;
          waiters.splice(waiters.indexOf(w), 1);
          clearTimeout(w.timer);
          w.resolve();
        }
      });
      const waitFor = (pred, ms = 4000) => new Promise((res2, rej2) => {
        if (pred(buf)) return res2();
        const w = { pred, resolve: res2 };
        w.timer = setTimeout(() => {
          waiters.splice(waiters.indexOf(w), 1);
          rej2(new Error(`SSE timeout, received: ${JSON.stringify(buf)}`));
        }, ms);
        waiters.push(w);
      });
      const close = () => req.destroy();
      resolve({ waitFor, close });
    });
    req.on('error', reject);
    req.end();
  });
}

function canConnect(port) {
  return new Promise(resolve => {
    const socket = net.connect({ host: '127.0.0.1', port });
    socket.setTimeout(1000, () => { socket.destroy(); resolve(false); });
    socket.once('connect', () => { socket.destroy(); resolve(true); });
    socket.once('error', () => resolve(false));
  });
}

let mainServer;
let tmpDir;
try {
  mainServer = await startServer(ROOT, ['--port', '0']);
  const { port } = mainServer;

  const index = await request(port, '/index.html');
  assert.equal(index.status, 200);
  assert.match(index.headers['content-type'], /text\/html/);
  assert.match(index.body, /2-5-racer/);
  assert.match(index.body, /__dev\/reload/);
  assert.match(index.body, /EventSource/);

  const rootPath = await request(port, '/');
  assert.equal(rootPath.status, 200);
  assert.match(rootPath.body, /2-5-racer/);

  const css = await request(port, '/css/style.css');
  assert.equal(css.status, 200);
  assert.match(css.headers['content-type'], /text\/css/);
  assert.doesNotMatch(css.body, /__dev\/reload/);
  const cssDisk = await fs.readFile(path.join(ROOT, 'css/style.css'));

  const font = await request(port, '/css/fonts/saira-extra-condensed-900.woff2');
  assert.equal(font.status, 200);
  assert.match(font.headers['content-type'], /font\/woff2/);
  const fontDisk = await fs.readFile(path.join(ROOT, 'css/fonts/saira-extra-condensed-900.woff2'));
  assert.equal(Number(font.headers['content-length']), fontDisk.length);

  const head = await request(port, '/css/style.css', 'HEAD');
  assert.equal(head.status, 200);
  assert.equal(head.body, '');
  assert.equal(Number(head.headers['content-length']), cssDisk.length);

  const missing = await request(port, '/missing-file-xyz.js');
  assert.equal(missing.status, 404);

  for (const rawPath of ['/../package.json', '/%2e%2e/package.json', '/css/../../README.md', '/%2e%2e/%2e%2e/etc/passwd']) {
    const r = await request(port, rawPath);
    assert.equal(r.status, 403, `expected 403 for ${rawPath}, got ${r.status}`);
    assert.doesNotMatch(r.body, /root:|\[core\]|2-5-racer/);
  }

  for (const dotPath of ['/.git/config', '/.env', '/.DS_Store']) {
    const r = await request(port, dotPath);
    assert.equal(r.status, 403, `expected 403 for ${dotPath}, got ${r.status}`);
    assert.doesNotMatch(r.body, /\[core\]|SECRET|Bud1/);
  }

  const post = await request(port, '/', 'POST');
  assert.equal(post.status, 405);
  assert.match(String(post.headers.allow), /GET/);

  tmpDir = await fs.mkdtemp(path.join(os.tmpdir(), 'racer-dev-'));
  await fs.copyFile(SERVER, path.join(tmpDir, 'dev-server.mjs'));
  await fs.writeFile(path.join(tmpDir, 'index.html'), '<!doctype html><html><body><h1>fixture</h1></body></html>');
  const stylePath = path.join(tmpDir, 'style.css');
  await fs.writeFile(stylePath, 'body{color:red}\n');
  const fixture = await startServer(tmpDir, ['--port', '0']);
  try {
    const page = await request(fixture.port, '/');
    assert.equal(page.status, 200);
    assert.match(page.body, /fixture/);
    assert.match(page.body, /__dev\/reload/);

    const sse = await openSSE(fixture.port);
    try {
      await sse.waitFor(text => text.includes(': connected'));
      await fs.writeFile(stylePath, 'body{color:blue}\n');
      await sse.waitFor(text => text.includes('event: reload') && text.includes('style.css'));
    } finally {
      sse.close();
    }
  } finally {
    await stopChild(fixture.child);
  }

  const busy = await new Promise(resolve => {
    const child = spawn(process.execPath, [SERVER, '--port', String(port)], {
      cwd: ROOT,
      stdio: ['ignore', 'pipe', 'pipe'],
    });
    let out = '';
    let err = '';
    child.stdout.on('data', d => { out += d; });
    child.stderr.on('data', d => { err += d; });
    const timer = setTimeout(() => { child.kill('SIGKILL'); resolve({ code: 'timeout', out, err }); }, 4000);
    child.once('exit', code => { clearTimeout(timer); resolve({ code, out, err }); });
  });
  assert.equal(busy.code, 1);
  assert.match(busy.err, /already in use/i);

  await stopChild(mainServer.child);
  assert.equal(await canConnect(port), false, 'port should be released after shutdown');

  console.log('PASS dev-server-check: static serving, HTML injection, path safety, SSE reload, busy port, clean shutdown');
} finally {
  await stopChild(mainServer?.child);
  if (tmpDir) await fs.rm(tmpDir, { recursive: true, force: true });
}
