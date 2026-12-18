// Fails when a tracked text file grows past the repository's 1,000-line limit.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const MAX_LINES = 1000;
const BINARY = /\.(bin|png|jpe?g|gif|webp|glb|woff2?|ttf|icns|ico|mp3|ogg|wav)$/i;
const root = join(dirname(fileURLToPath(import.meta.url)), '..');

const files = execFileSync('git', ['ls-files', '-z'], { cwd: root, encoding: 'utf8' })
  .split('\0')
  .filter(file => file && !BINARY.test(file));
const tooLong = files
  .map(file => [file, readFileSync(join(root, file), 'utf8').split('\n').length - 1])
  .filter(([, lines]) => lines > MAX_LINES);

assert.deepEqual(tooLong, [], `Files over ${MAX_LINES} lines; split them:\n` +
  tooLong.map(([file, lines]) => `  ${file}: ${lines}`).join('\n'));
console.log(`PASS ${files.length} tracked text files are at most ${MAX_LINES} lines`);
