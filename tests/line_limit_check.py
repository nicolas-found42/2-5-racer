"""Fail when a tracked text file grows past 1,000 lines."""

import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
MAX_LINES = 1000
BINARY_EXTENSIONS = {
    '.bin', '.png', '.jpg', '.jpeg', '.gif', '.webp', '.glb',
    '.woff', '.woff2', '.ttf', '.icns', '.ico', '.mp3', '.ogg', '.wav',
}


def main():
    files = subprocess.check_output(['git', 'ls-files', '-z'], cwd=ROOT).decode().split('\0')
    paths = [ROOT / file for file in files if file and Path(file).suffix.lower() not in BINARY_EXTENSIONS]
    oversized = []
    for path in filter(Path.exists, paths): # a file deleted but not yet staged is still listed
        with path.open(encoding='utf-8') as source:
            count = sum(1 for _ in source)
        if count > MAX_LINES:
            oversized.append(f'{path.relative_to(ROOT)}: {count}')
    if oversized:
        raise SystemExit(f'Files over {MAX_LINES} lines:\n' + '\n'.join(oversized))
    print(f'PASS {len(paths)} tracked text files are at most {MAX_LINES} lines')


if __name__ == '__main__':
    main()
