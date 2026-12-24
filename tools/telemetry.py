#!/usr/bin/env python3
"""Look up a simulation step in a Drive Lab recording, F7 export or scripted drive."""
import argparse
import gzip
import json
import math
import sys
import zlib
from collections import deque
from itertools import islice
from pathlib import Path


def rows(path, skip=0):
    opener = gzip.open if path.suffix == ".gz" else open
    with opener(path, "rt", encoding="utf-8") as file:
        for line in islice(file, skip, None):
            yield json.loads(line)


def event_tick(folder, name, occurrence):
    for event in rows(folder / "events.jsonl"):
        if name.casefold() in event["events"].casefold().split(", "):
            occurrence -= 1
            if occurrence == 0:
                return event["tick"]
    raise ValueError(f"No matching {name} occurrence. Use --events to see the index.")


def compact(row):
    keys = ("tick", "frame", "seconds", "events", "speedKmh", "gear", "driftDeg", "forwardG", "rightG", "hits")
    return {key: row[key] for key in keys} | {"input": row["input"]}


def lookup(folder, first, tick, frame, around):
    path = folder / "telemetry.jsonl"
    if not path.exists():
        path = folder / "telemetry.jsonl.gz"
    before = deque(maxlen=around)
    selected, after = None, []
    skip = max(0, tick - first - around) if tick is not None else 0
    for row in rows(path, skip):
        if row["frame"] == frame or row["tick"] == tick:
            # drive.csv describes the end of the frame. Several ticks may share it.
            if selected and around:
                before.append(compact(selected))
            selected = row
            if tick is not None and not around:
                break
        elif selected:
            if len(after) < around:
                after.append(compact(row))
            if len(after) == around:
                break
        elif around:
            before.append(compact(row))
    if not selected:
        raise ValueError("No sample for that tick, time or frame in this recording")
    return {"sample": selected, "before": list(before), "after": after}


def inspect(args):
    folder = args.folder
    session = json.loads((folder / "session.json").read_text())
    if session["schema"] != 1:
        raise ValueError("Unsupported telemetry schema")
    summary_file = folder / "summary.json"
    summary = json.loads(summary_file.read_text()) if summary_file.exists() else None
    if not summary or summary["interrupted"]:
        print("Warning: recording still open or interrupted. Data may be incomplete.", file=sys.stderr)
    if args.events:
        for event in rows(folder / "events.jsonl"):
            print(json.dumps(event))
        return
    tick = args.tick
    if args.event:
        tick = event_tick(folder, args.event, args.occurrence)
    elif args.snapshot:
        tick = json.loads((folder / "snapshot.json").read_text())["tick"]
    elif args.seconds is not None:
        if not math.isfinite(args.seconds) or args.seconds < 0:
            raise ValueError("Time must be finite and non-negative")
        tick = max(1, math.ceil(args.seconds * session["hz"] - 1e-8))
    result = {"session": session, "summary": summary}
    if tick is not None or args.frame is not None:
        result.update(lookup(folder, session["firstTick"], tick, args.frame, args.around))
    print(json.dumps(result, indent=2))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path, help="directory containing session.json")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--tick", type=int)
    mode.add_argument("--frame", type=int, help="last physics sample of this frame")
    mode.add_argument("--seconds", type=float, help="first step ending at or after this simulation time")
    mode.add_argument("--snapshot", action="store_true", help="step selected at F7")
    mode.add_argument("--event", help="case-insensitive name such as Impact, Marker, Abs or Gate")
    mode.add_argument("--events", action="store_true", help="print the event index as JSON lines")
    parser.add_argument("--occurrence", type=int, help="match number for --event, starting at 1")
    parser.add_argument("--around", type=int, default=0, help="include up to 120 steps on each side")
    args = parser.parse_args()
    if args.occurrence is not None and (not args.event or args.occurrence < 1):
        parser.error("--occurrence needs --event and a positive number")
    args.occurrence = args.occurrence or 1
    if args.around and (not 0 <= args.around <= 120 or
                        not (args.event or args.snapshot or any(v is not None for v in (args.tick, args.frame, args.seconds)))):
        parser.error("--around needs a single sample selection and a radius of 0 to 120 ticks")
    try:
        inspect(args)
    except (OSError, ValueError, KeyError, EOFError, OverflowError, TypeError, zlib.error) as exc:
        parser.error(f"Cannot read recording: {exc}")


if __name__ == "__main__":
    main()
