#!/usr/bin/env -S uv run --quiet --no-project --with numpy==2.5.5 --with pillow==13.0.0 python -I
"""Fetches the city's materials (Poly Haven, CC0) and packs them for the game.

  tools/world_textures.py [layer ...]     (default: all)

Sources are kept in artifacts/world-src. For each layer it writes data/world/materials/<layer>.color.jpg and <layer>.surface.jpg:
colour, then normal x, normal y and roughness in one picture. data/world/materials/sources.json records what each came from.
"""

import hashlib
import json
import sys
import urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageFile

ROOT = Path(__file__).resolve().parent.parent
CACHE, OUT = ROOT / "artifacts/world-src/polyhaven", ROOT / "data/world/materials"
SIZE = 1024
ImageFile.MAXBLOCK = SIZE * SIZE * 4  # a detailed picture can outgrow the encoder's default buffer

# Layer (see Layer.cs): Poly Haven asset.
SOURCES = {
    "asphalt": "asphalt_05",
    "sidewalk": "concrete_floor_worn_001",
    "kerb": "brushed_concrete",
    "lot": "worn_asphalt",
    "grass": "grass_ground",
    "concrete": "concrete_wall_008",
    "brick": "red_brick_03",
    "darkbrick": "worn_brick_wall",
    "stucco": "white_stucco",
    "plaster": "rough_plaster_03",
    "stone": "white_sandstone_blocks_02",
    "metal": "blue_metal_plate",
    "corrugated": "corrugated_iron_02",
    "gravel": "tarred_gravel",
    "bark": "bark_platanus",
    "palmbark": "palm_bark",
    "tile": "rectangular_facade_tiles",
}

# Layers the city paints in its own colours keep only their detail, around this grey.
TINTED = {"concrete": 0.78, "stucco": 0.88, "metal": 0.72, "corrugated": 0.72, "tile": 0.78, "plaster": 0.80, "kerb": 0.62, "sidewalk": 0.60, "asphalt": 0.33, "lot": 0.38, "gravel": 0.45}


def get(url: str) -> bytes:
    with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "texture-fetch/1.0"}), timeout=60) as r:
        return r.read()


def fetch(asset: str) -> dict[str, Path]:
    """Diffuse, OpenGL normal and packed AO/roughness/metal maps, checked against the API's MD5."""
    folder = CACHE / asset
    folder.mkdir(parents=True, exist_ok=True)
    listing = folder / "files.json"
    if not listing.exists():
        listing.write_bytes(get(f"https://api.polyhaven.com/files/{asset}"))
    files = json.loads(listing.read_text())
    info = folder / "info.json"
    if not info.exists():
        info.write_bytes(get(f"https://api.polyhaven.com/info/{asset}"))
    out = {}
    for kind, key, ext in (("color", "Diffuse", "jpg"), ("normal", "nor_gl", "png"), ("arm", "arm", "jpg")):
        f = files[key]["1k"][ext]
        path = folder / f"{kind}.{ext}"
        if not path.exists():
            path.write_bytes(get(f["url"]))
        if hashlib.md5(path.read_bytes(), usedforsecurity=False).hexdigest() != f["md5"]:
            path.unlink()
            raise SystemExit(f"{asset} {kind} does not match its checksum")
        out[kind] = path
    return out


def picture(path: Path) -> np.ndarray:
    im = Image.open(path)
    if im.mode.startswith("I"):  # 16-bit
        a = np.asarray(im, dtype=np.float32) / 65535
        return np.repeat(a[..., None], 3, 2) if a.ndim == 2 else a
    return np.asarray(im.convert("RGB").resize((SIZE, SIZE), Image.Resampling.LANCZOS), dtype=np.float32) / 255


def save(name: str, a: np.ndarray, quality: int) -> None:
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(OUT / name, quality=quality, subsampling=0, optimize=True)


def even(c: np.ndarray) -> np.ndarray:
    """Take out slow changes in brightness, which would show as repeats on a long wall or road."""
    y = c @ np.float32([0.2126, 0.7152, 0.0722])
    f = np.fft.fft2(np.log(np.maximum(y, 1e-3)))
    k = np.hypot(np.fft.fftfreq(SIZE)[:, None] * SIZE, np.fft.fftfreq(SIZE)[None] * SIZE)
    slow = np.fft.ifft2(f * np.exp(-((k / 3.0) ** 2)) * (k > 0)).real
    return c * np.exp(-0.75 * slow)[..., None]


def waves() -> None:
    """Small wind waves on the bay: many sine waves that all fit the tile."""
    rng = np.random.default_rng(5)
    u = np.arange(SIZE) / SIZE * 2 * np.pi
    x, y = np.meshgrid(u, u)
    gx, gy = np.zeros((SIZE, SIZE), np.float32), np.zeros((SIZE, SIZE), np.float32)
    for _ in range(140):
        k = 2.0 ** rng.uniform(1.0, 5.6)
        a = rng.normal(0.6, 0.55)
        kx, ky = round(k * np.cos(a)), round(k * np.sin(a))
        if kx == ky == 0:
            continue
        s = np.cos(kx * x + ky * y + rng.uniform(0, 6.283)) * np.hypot(kx, ky) ** -0.35
        gx += (s * kx / np.hypot(kx, ky)).astype(np.float32)
        gy += (s * ky / np.hypot(kx, ky)).astype(np.float32)
    scale = 0.16 / np.sqrt(np.mean(gx**2 + gy**2))
    n = np.dstack([-gx * scale, -gy * scale, np.ones_like(gx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    save("water.color.jpg", np.broadcast_to(np.float32([0.10, 0.15, 0.17]), (SIZE, SIZE, 3)), 80)
    save("water.surface.jpg", np.dstack([n[..., 0] * 0.5 + 0.5, n[..., 1] * 0.5 + 0.5, np.full((SIZE, SIZE), 0.07)]), 90)


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    book = OUT / "sources.json"
    sources = json.loads(book.read_text()) if book.exists() else {}
    layers = sys.argv[1:] or [*SOURCES, "water"]
    with ThreadPoolExecutor(6) as pool:
        list(pool.map(fetch, {SOURCES[x] for x in layers if x in SOURCES}))
    for layer in layers:
        if layer == "water":
            waves()
            sources[layer] = {"made by": "tools/world_textures.py"}
            continue
        asset = SOURCES[layer]
        maps = fetch(asset)
        normal, arm = picture(maps["normal"]), picture(maps["arm"])
        # The game's v runs with world y, which points the other way from an OpenGL normal map's.
        color = even(picture(maps["color"]))
        if layer == "metal":  # keep the panel's scuffs, not its blue
            color = color.mean(2, keepdims=True).repeat(3, 2) ** 0.6
        if layer in TINTED:
            color = color / color.mean((0, 1)) * TINTED[layer]
        save(f"{layer}.color.jpg", color * (0.6 + 0.4 * arm[..., :1]), 88)
        save(f"{layer}.surface.jpg", np.dstack([normal[..., 0], normal[..., 1], arm[..., 1]]), 88)
        i = json.loads((CACHE / asset / "info.json").read_text())
        sources[layer] = {"asset": asset, "page": f"https://polyhaven.com/a/{asset}", "license": "CC0-1.0", "authors": list(i["authors"]), "metres": [d / 1000 for d in i["dimensions"][:2]]}
        print(layer, asset, sources[layer]["metres"], sources[layer]["authors"])
    book.write_text(json.dumps(sources, indent=1, sort_keys=True) + "\n")


if __name__ == "__main__":
    main()
