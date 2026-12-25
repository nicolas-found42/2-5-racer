#!/usr/bin/env python3
"""Repeatable Godot drives. One new output directory per run, always muted with a scratch career."""

import argparse
import hashlib
import json
import math
import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def compare(before, after):
    def read(folder, name):
        return json.loads((folder / name).read_text())

    if read(before, "script.json") != read(after, "script.json"):
        raise SystemExit("Different scenarios. Use --replay with the first run directory.")
    a, b = (read(folder, "result.json") for folder in (before, after))
    if a["driver"] != b["driver"]:
        raise SystemExit("Different rendering drivers")
    for key in ("frames", "gates", "hits", "peakKmh", "peakDriftDegrees", "simulationMs", "fps", "frameMs", "p95Ms", "peakMiB"):
        print(f"{key:20} {a[key]:10.4f} -> {b[key]:10.4f}  ({b[key] - a[key]:+.4f})")
    for f in [before / "drive.csv", *sorted(before.glob("*.png"))]:
        other = after / f.name
        same = other.exists() and hashlib.sha256(f.read_bytes()).digest() == hashlib.sha256(other.read_bytes()).digest()
        print(f"{f.name}  {'identical' if same else 'changed or missing'}")


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("mode", nargs="?", default="drive", choices=["drive", "crash", "drift", "route", "race", "challenge"])
    p.add_argument("--car", default="cobra")
    p.add_argument("--race", type=int, choices=[1, 2, 3], default=1)
    p.add_argument("--at", type=float, nargs=3, metavar=("EAST", "SOUTH", "HEADING"))
    p.add_argument("--point", action="append", type=float, nargs=2, metavar=("EAST", "SOUTH"))
    p.add_argument("--frames", type=int)
    p.add_argument("--views", nargs="+", choices=["front", "side", "top", "chase"], default=["chase"])
    p.add_argument("--hour", type=float, default=20)
    p.add_argument("--weather", choices=["clear", "haze", "fog"], default="haze")
    p.add_argument("--video", action="store_true", help="record a silent 30 fps MP4 with ffmpeg")
    p.add_argument("--telemetry", action="store_true", help="write telemetry.jsonl at 120 Hz, including wheel forces and events")
    p.add_argument("--physics", action="store_true", help="fast, no graphics or video")
    p.add_argument("--size", default="1280x800")
    p.add_argument("--out", type=Path)
    p.add_argument("--replay", type=Path, help="repeat the saved script exactly")
    p.add_argument("--compare", type=Path, nargs=2)
    a = p.parse_args()
    if a.compare:
        return compare(*a.compare)
    if a.out:
        a.out = a.out.resolve()
    if a.replay:
        script = json.loads((a.replay / "script.json").read_text())
    else:
        if a.physics and (a.video or a.views != ["chase"]):
            p.error("Choose rendered output or --physics")
        if a.point and (a.mode != "route" or len(a.point) < 2):
            p.error("Use route with at least two --point pairs in metres")
        if a.at and a.mode in ("route", "race", "challenge"):
            p.error("Routes and races have their own starts")
        if not 0 <= a.hour < 24 or (a.frames is not None and not max(2, len(a.views)) <= a.frames <= 72000):
            p.error("Expected hour in [0,24) and 2 to 72000 frames with at least one per view")
        if not all(math.isfinite(x) for xy in [a.at or [], *(a.point or [])] for x in xy):
            p.error("Coordinates must be finite")
        frames = a.frames or (36000 if a.mode in ("race", "route", "challenge") else 300)
        script = dict(Mode=a.mode, Car=a.car, Race=a.race, Frames=frames, At=a.at, Route=a.point,
                      Physics=a.physics, Video=a.video, Views=a.views, Hour=a.hour, Weather=a.weather, Size=a.size)
    size = script["Size"]
    if not re.fullmatch(r"\d{3,4}x\d{3,4}", size) or any(n % 2 or n < low or n > 4096 for n, low in zip(map(int, size.split("x")), (800, 520))):
        p.error("Use even dimensions between 800x520 and 4096x4096")
    if script["Video"] and not shutil.which("ffmpeg"):
        p.error("Install ffmpeg to use --video")
    os.chdir(ROOT)
    os.environ.update(RACER_MUTE="1", SDL_VIDEO_DRIVER="dummy", SDL_AUDIO_DRIVER="dummy")
    os.environ.setdefault("DOTNET_ROOT", str(Path(shutil.which("dotnet")).resolve().parent))
    engine = subprocess.check_output(["tools/godot.sh"], text=True).strip()
    subprocess.run(["dotnet", "build", "csharp/godot", "-v", "q"], check=True)
    parent = ROOT / "artifacts" / "drives"
    parent.mkdir(parents=True, exist_ok=True)
    out = a.out.resolve() if a.out else Path(tempfile.mkdtemp(dir=parent, prefix="run-"))
    if a.out:
        out.mkdir(parents=True, exist_ok=False)
    print(out, flush=True)
    (out / "script.json").write_text(json.dumps(script, indent=2))
    if script["Video"]:
        (out / "video").mkdir()
    if script["Physics"]:
        cmd = [engine, "--headless", "--audio-driver", "Dummy", "--path", "csharp/godot"]
    else:
        cmd = [sys.executable, "tools/godot_capture.py", engine, "--resolution", size]
    os.environ["RACER_CAPTURE_TIMEOUT"] = str(max(180, script["Frames"] // 2))
    cmd.extend(["--fixed-fps", "60", "--", "--play", str(out)])
    if a.telemetry:
        cmd.append("--telemetry")
    subprocess.run(cmd, check=True, timeout=int(os.environ["RACER_CAPTURE_TIMEOUT"]) + 15)
    if not json.loads((out / "result.json").read_text())["passed"]:
        raise SystemExit("Drive failed")
    if script["Video"]:
        subprocess.run(["ffmpeg", "-loglevel", "error", "-framerate", "30", "-i", out / "video/%06d.png",
                        "-an", "-pix_fmt", "yuv420p", out / "drive.mp4"], check=True)
        shutil.rmtree(out / "video")


if __name__ == "__main__":
    main()
