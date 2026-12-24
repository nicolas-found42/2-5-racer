#!/usr/bin/env python3
"""Compile the GLSL in csharp/src/Racer.Game/Shaders to the Metal source the game loads.

    tools/shaders.py            compile what changed (needs `brew install shaderc spirv-cross`)
    tools/shaders.py --check    fail if a compiled shader is older than its source (needs no compiler)

SDL's GPU API fixes where each kind of resource must be bound, in SPIR-V sets and in Metal slots
(see SDL_CreateGPUShader in SDL_gpu.h). GLSL follows the SPIR-V rule; this script renumbers the Metal slots.
"""
import hashlib
import json
import re
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent / "csharp/src/Racer.Game/Shaders"
OUT = ROOT / "metal"
STAGES = {".vert", ".frag"}


def source_hash(path: Path) -> str:
    """Hash a shader together with everything it includes."""
    seen, queue, digest = set(), [path], hashlib.sha256()
    while queue:
        item = queue.pop(0)
        if item in seen:
            continue
        seen.add(item)
        text = item.read_text()
        digest.update(text.encode())
        queue += [ROOT / name for name in re.findall(r'^#include "([^"]+)"', text, re.M)]
    return digest.hexdigest()[:16]


def compile_one(path: Path, digest: str) -> str:
    with tempfile.TemporaryDirectory() as tmp:
        spv = Path(tmp) / "s.spv"
        subprocess.run(["glslc", "--target-env=vulkan1.1", "-I", str(ROOT), str(path), "-o", str(spv)], check=True)
        reflect = json.loads(subprocess.run(["spirv-cross", str(spv), "--reflect"], check=True, capture_output=True, text=True).stdout)
        msl = subprocess.run(["spirv-cross", str(spv), "--msl", "--msl-version", "20300"], check=True, capture_output=True, text=True).stdout
    vertex = path.suffix == ".vert"
    resources, uniforms = (0, 1) if vertex else (2, 3)
    textures = sorted(reflect.get("textures", []), key=lambda r: r["binding"])
    buffers = sorted(reflect.get("ssbos", []), key=lambda r: r["binding"])
    blocks = sorted(reflect.get("ubos", []), key=lambda r: r["binding"])
    for found, want in ((textures + buffers, resources), (blocks, uniforms)):
        for item in found:
            if item["set"] != want:
                raise SystemExit(f"{path.name}: {item['name']} is in set {item['set']}, SDL wants {want}")
    for i, item in enumerate(textures):
        msl = re.sub(rf"\b{item['name']} \[\[texture\(\d+\)\]\]", f"{item['name']} [[texture({i})]]", msl)
        msl = re.sub(rf"\b{item['name']}Smplr \[\[sampler\(\d+\)\]\]", f"{item['name']}Smplr [[sampler({i})]]", msl)
    for i, item in enumerate(blocks + buffers):
        msl, n = re.subn(rf"(\b{item['name']}& \w+) \[\[buffer\(\d+\)\]\]", rf"\1 [[buffer({i})]]", msl)
        if n != 1:
            raise SystemExit(f"{path.name}: could not place {item['name']}")
    head = f"// {path.name} {digest} samplers={len(textures)} buffers={len(buffers)} uniforms={len(blocks)}\n"
    lines = [line.rstrip() for line in msl.splitlines() if line.strip()]
    return head + re.sub(r"\n\s*([{}];?)(?=\n)", r" \1", "\n".join(lines)) + "\n"


def main() -> int:
    check = "--check" in sys.argv
    OUT.mkdir(exist_ok=True)
    stale, wanted = [], set()
    for path in sorted(p for p in ROOT.iterdir() if p.suffix in STAGES):
        target = OUT / (path.name + ".metal")
        wanted.add(target)
        digest = source_hash(path)
        if target.exists() and target.read_text().split(" ", 3)[2] == digest:
            continue
        if check:
            stale.append(path.name)
            continue
        target.write_text(compile_one(path, digest))
        print("compiled", path.name)
    for extra in set(OUT.iterdir()) - wanted:
        if check:
            stale.append(extra.name)
        else:
            extra.unlink()
    if stale:
        print("Run tools/shaders.py: out of date:", ", ".join(stale))
    return 1 if stale else 0


if __name__ == "__main__":
    sys.exit(main())
