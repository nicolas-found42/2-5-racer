"""Check real Godot recordings and the lookup tool against the independent frame CSV."""
import csv
import gzip
import json
import math
import subprocess
import sys
from pathlib import Path

WHEELS = ("fl", "fr", "rl", "rr")


def query(folder, *args, fails=False):
    result = subprocess.run([sys.executable, "tools/telemetry.py", folder, *args],
                            text=True, capture_output=True, check=False)
    if fails:
        assert result.returncode == 2 and "error:" in result.stderr, result.stderr
        return
    assert result.returncode == 0, result.stderr
    if "--events" in args:
        return [json.loads(line) for line in result.stdout.splitlines()]
    return json.loads(result.stdout)


def check_lab(lab):
    launch = max((lab / "sessions").iterdir())
    runs = sorted(launch.glob("run-*"))
    archive, fresh = runs[-2:]
    manual = max(lab.glob("*/snapshot.json")).parent
    saved = query(manual, "--snapshot")
    assert saved["sample"] == json.loads((manual / "snapshot.json").read_text())
    marked = query(archive, "--event", "marker", "--around", "1")
    assert marked["session"]["runId"] == saved["session"]["runId"] != query(fresh)["session"]["runId"]
    assert marked["sample"]["events"] == "Marker" and marked["sample"]["lab"]["timeScale"] == .5
    assert marked["before"] and marked["after"]
    summary = marked["summary"]
    assert summary["lastTick"] == summary["samples"] > 3600 + marked["sample"]["tick"]
    assert not summary["interrupted"]
    with gzip.open(archive / "telemetry.jsonl.gz") as data:
        for tick, line in enumerate(data, start=1):
            row = json.loads(line)
            assert row["tick"] == tick and row["carId"] == "ford_gt"
            if tick == saved["sample"]["tick"]:
                assert row == saved["sample"]
    assert tick == summary["samples"]
    assert query(fresh, "--tick", "1")["sample"]["carId"] != "ford_gt"
    print(f"Lab archive OK: {tick} contiguous ticks, marker {marked['sample']['tick']}, F7 and new car verified")


def check_impact(crash):
    incident = query(crash, "--event", "Impact", "--around", "2")
    hit = incident["sample"]
    contact = hit["contact"]
    assert contact["normalMps"] == hit["impactMps"] > 0
    assert math.isclose(math.hypot(contact["normalEast"], contact["normalSouth"]), 1)
    assert math.hypot(hit["eastM"] - contact["eastM"], hit["southM"] - contact["southM"]) < 6
    assert incident["before"][-1]["hits"] == 0 and hit["hits"] == 1
    assert incident["before"][-1]["speedKmh"] > hit["speedKmh"] and len(incident["after"]) == 2
    with (crash / "drive.csv").open() as data:
        frame = next(row for row in csv.DictReader(data) if int(row["hits"]))
    assert hit["frame"] == int(frame["frame"])
    end = query(crash, "--frame", frame["frame"])["sample"]
    assert end["tick"] >= hit["tick"] and abs(end["speedKmh"] - float(frame["kmh"])) <= .00051
    if end["tick"] > hit["tick"]:
        assert end["contact"] is None
    assert query(crash, "--seconds", str(hit["seconds"]))["sample"] == hit
    for args in (("--event", "Impact", "--occurrence", "2"), ("--tick", "0"), ("--seconds", "nan"),
                 ("--frame", "9999"), ("--tick", "1", "--around", "121")):
        query(crash, *args, fails=True)
    print(f"Crash OK: tick {hit['tick']}, CSV frame {hit['frame']}, contact {hit['impactMps']:.2f} m/s")


def check_power(drift):
    moment = query(drift, "--event", "Handbrake", "--around", "1")
    hand = moment["sample"]
    prev = query(drift, "--tick", str(moment["before"][0]["tick"]))["sample"]
    assert prev["power"]["axleNm"] > 0 and hand["power"]["axleNm"] == 0
    assert prev["rl"]["brakeNm"] == 0 and prev["rl"]["normalizedSlip"] > 0
    assert hand["rl"]["normalizedSlip"] > 0 and hand["rr"]["brakeNm"] > 0 and hand["fr"]["brakeNm"] == 0
    assert hand["input"]["handbrake"] and hand["rl"]["brakeNm"] > 0 and hand["fl"]["brakeNm"] == 0
    slide = query(drift, "--event", "slide")["sample"]
    assert abs(slide["driftDeg"]) >= 12 and slide["rl"]["peakRatio"] > 0
    assert slide["rl"]["longN"] != 0 and slide["rl"]["lateralN"] != 0
    cuts = 0
    with (drift / "telemetry.jsonl").open() as data:
        for line in data:
            row = json.loads(line)
            p = row["power"]
            assert math.isclose(sum(row[w]["driveNm"] for w in WHEELS), p["axleNm"], abs_tol=1e-8)
            if p["tractionCut"] > 0:
                factors = ("shiftEngagement", "revScale", "governorScale", "slideScale", "recoveryScale", "ratio", "torqueScale")
                expected = p["requestedNm"] * (1 - p["tractionCut"]) * math.prod(p[k] for k in factors)
                assert math.isclose(p["axleNm"], expected) and p["requestedNm"] > 0
                cuts += 1
    assert cuts > 0
    print(f"Drift OK: {cuts} torque cuts reconstructed, drive torque and rear braking verified")


def check_race(race):
    info = query(race)
    events = query(race, "--events")
    assert info["session"]["hz"] == 120 and info["summary"]["events"] == len(events)
    assert events[0]["events"] == "Start" and "Finish" in events[-1]["events"]
    assert info["summary"]["absSeconds"] > 0
    pulse = query(race, "--event", "Abs")["sample"]
    assert any(pulse[w]["absMs"] > 0 for w in WHEELS)
    assert not query(race, "--tick", "1")["sample"]["solved"]
    finish = query(race, "--event", "Gate", "--occurrence", str(events[-1]["gates"]))["sample"]
    assert finish["tick"] == info["summary"]["samples"] and finish["state"] == "Done"
    assert finish["gates"] == finish["gateCount"] > 0 and "lab" not in finish
    print(f"Race OK: {finish['tick']} steps, {len(events)} indexed event rows, ABS and all {finish['gates']} gates")


if __name__ == "__main__":
    check_lab(Path(sys.argv[1]))
    check_impact(Path(sys.argv[2]))
    check_power(Path(sys.argv[3]))
    check_race(Path(sys.argv[4]))
