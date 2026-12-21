"""Grade customization audit renders of random cars with Jev (TypeSafe) through OpenRouter.

Each car is rendered by `Racer --audit <dir> --cars ...` into three 2x2 sheets:
  <car>-1.png  body: stock reference, street kit, full kit front, full kit rear
  <car>-2.png  chassis/extras: full kit side, wheels & stance, front extras, rear extras
  <car>-3.png  paint/livery: paint & finish, vinyl layers, decals & number, tint/lights/effects

Jev answers a binary defect-free rubric (19 original checks plus 19 detail checks). Following the calibrated 0.5 boundary, a check
passes when its Noul probability is >= 0.5; the car score is the percentage of passed checks and the
set score is the mean across cars.

Usage:
  /bin/zsh -c 'export OPENROUTER_API_KEY; python3 tools/judge_customization.py --dir <dir> --set 1 --seed 1'
"""

import argparse
import base64
import concurrent.futures
import hashlib
import json
import os
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

MODEL = "typesafe/jev-1.16"
RETURNED_MODEL = MODEL + "-20261216"
ENDPOINT = "https://openrouter.ai/api/v1/decisions"

STATE = (
    "Three 2x2 audit sheets of the same low-poly, flat-shaded voxel racing-game car in a plain grey studio. "
    "Each tile has a label at the top-left. "
    "Image 1: tile 1 stock reference (no added parts), tile 2 street kit front 3/4, tile 3 full kit front 3/4, tile 4 full kit rear 3/4. "
    "Image 2: tile 1 full kit side, tile 2 wheels, tyres, brakes and stance, tile 3 front extras on a stock car "
    "(grille, mirrors, headlight covers, wipers, tow hook, bonnet pins), tile 4 rear extras on a stock car "
    "(licence plate, plate frame, tail-light covers, aerial, exhaust tips). "
    "Image 3: tile 1 paint and finish, tile 2 vinyl layers, tile 3 decals and race number, tile 4 window tint, lamps and effects. "
    "The tile labels name the fitted parts; the stock tile is the reference for the base car. "
    "Judge ONLY the added aftermarket parts and paint/livery changes against the stock reference. "
    "Ignore the base car's stylized low-poly voxel art style, factory racing livery/texture, flat lighting and plain background. "
    "A part is attached if its base visibly joins/touches the car; it is floating only with a clear visible air gap. "
    "Clipping means a part visibly cuts or pokes awkwardly through bodywork, glass, wheels or another part where it should not. "
    "Do not invent defects in regions too small to see; answer from what is visibly shown."
)

ORIGINAL = {
    "body_attached": "In image 1 tiles 2-4, every added body part (bumpers, skirts, hood, spoiler, fenders, roof part, canards) is visibly attached to the car; no part floats or hovers.",
    "body_fits": "In image 1 tiles 2-4, the added body parts fit this car's contours and body type, clear the wheels, arches, lights and glass, and are not wildly oversized or undersized.",
    "body_blends": "In image 1 tiles 2-4, the added body parts meet and blend with the body cleanly, without visible gaps, awkward cuts through bodywork, stray fragments or crude slabs stuck on.",
    "street_kit_clean": "In image 1 tile 2, the street kit (front lip, side skirts, rear lip, spoiler, rims) looks cleanly fitted and coherent.",
    "wheels_attached": "In image 2 tile 2, every wheel, rim and tyre sits properly in its arch and is visibly mounted on the car; none floats or is detached.",
    "wheels_fits": "In image 2 tile 2, the wheel, tyre and stance proportions and positions are plausible for this car and clear the body, arches and ground.",
    "wheels_clean": "In image 2 tile 2, the rims, tyres, brakes and stance look cleanly rendered and integrated, not like flat discs, bright blobs or parts clipping through bodywork.",
    "side_kit_clean": "In image 2 tile 1, the full side view of the body kit (skirts, fender flares, wing, bumpers) looks cleanly fitted and flush.",
    "front_extras_attached": "In image 2 tile 3, every added front extra (grille, mirrors, headlight covers, wipers, tow hook, bonnet pins) is visibly mounted on the car; none floats detached.",
    "front_extras_fits": "In image 2 tile 3, the front extras are positioned and sized correctly for this car's nose, doors, hood and windshield.",
    "front_extras_blends": "In image 2 tile 3, the front extras join the car cleanly without gaps, awkward overlap, crude boxy slabs or stray pieces.",
    "rear_extras_attached": "In image 2 tile 4, every added rear extra (licence plate, plate frame, tail-light covers, aerial, exhaust tips) is visibly mounted on the car; none floats detached.",
    "rear_extras_fits": "In image 2 tile 4, the rear extras are positioned and sized correctly for this car's tailgate/bumper and roof.",
    "rear_extras_blends": "In image 2 tile 4, the rear extras join the car cleanly without gaps, awkward overlap, crude boxy slabs or stray pieces.",
    "paint_clean": "In image 3 tile 1, the paint and finish cover the body panels evenly with no spill onto windows, glass, lamps or trim and no obvious artifacts.",
    "vinyl_clean": "In image 3 tile 2, the vinyl layers align cleanly to the body panels and do not cover windows or glass.",
    "decals_clean": "In image 3 tile 3, the decals and race number stay on body panels, do not cover windows or glass, and are not broken or misplaced.",
    "tint_lights_clean": "In image 3 tile 4, the window tint, lamp finishes and effects affect the correct surfaces and look clean without artifacts.",
    "overall_coherent": "Across all three images, the customized versions of this car look like a coherent, cleanly fitted, polished game customization with no glaring visual defects.",
}
DETAILS = {
    "lip_contour": "Image 1 tile 2: the front lip follows the bumper corners without shelf-like overhangs or a missing centre section.",
    "rocker_returns": "Image 2 tile 1: both ends of the visible skirt transition into the wheel openings without end gaps, spikes or hanging tabs.",
    "arch_profile": "Image 2 tile 1: the added arch lips maintain a continuous curve around both tyres without jagged steps or tyre intersections.",
    "panel_tone": "Image 1 tiles 2-4: body-colour extensions match the adjoining painted panels in shading and hue, apart from deliberate contrasting trim.",
    "hood_seat": "Image 1 tile 3: hood additions sit on the bonnet plane, clear of the windshield, with no exposed underside or stray cuts.",
    "wing_support": "Image 1 tile 4: spoiler feet or lip sit on a plausible support and do not intersect or duplicate a factory wing.",
    "roof_mount": "Image 2 tile 1: the roof accessory sits at a sensible angle on the roof skin, with no detached mounts or glass penetration.",
    "rear_valance": "Image 1 tile 4: the rear bumper extension follows the lower body without covering the tail lamps or slicing through the tyres.",
    "wheel_concentric": "Image 2 tile 2: the visible rim lips, centres and tyre sidewalls share the same axle centres.",
    "rim_depth": "Image 2 tile 2: the wheel faces show a distinct lip, centre and spoke or dish depth without flat opaque blobs.",
    "brake_clearance": "Image 2 tile 2: visible brake hardware stays inside the rims and behind the wheel faces, without protruding or covering the spokes.",
    "nose_opening": "Image 2 tile 3: the grille follows the front opening without obscuring the factory plate or headlamps.",
    "mirror_roots": "Image 2 tile 3: mirror stalks join the door or pillar cleanly without a second mirror sticking through.",
    "windshield_edges": "Image 2 tile 3: wipers sit on the windshield and bonnet pins stay on the hood, without loose strips crossing the roof or pillars.",
    "plate_readability": "Image 2 tile 4: the rear plate has a readable, uninterrupted face and an aligned frame on the rear panel, clear of the wing and lamps.",
    "exhaust_exit": "Image 2 tile 4: exhaust outlets emerge at the lower bumper or sill, visibly clear of the ground and plate.",
    "number_contrast": "Image 3 tile 3: every added race digit is legible at this scale, separated from the decal and distinguishable from factory lettering.",
    "glass_boundary": "Image 3 tiles 1-3: added graphics and paint stop at side glazing and windshield edges including steeply sloped glass.",
    "lamp_detail": "Image 3 tile 4: lens highlights or markings remain distinct within the lamps and the lighting effect does not stain surrounding paint.",
}
QUESTIONS = ORIGINAL | DETAILS
PASS_AT = 0.5


def breakdown(passed):
    return {name: {"passed": sum(passed[k] for k in group), "total": len(group)}
            for name, group in (("original", ORIGINAL), ("details", DETAILS))}


def load_key():
    key = os.environ.get("OPENROUTER_API_KEY")
    if not key:
        raise SystemExit("OPENROUTER_API_KEY missing; run through /bin/zsh -c 'export OPENROUTER_API_KEY; ...'")
    return key


def image_part(path):
    data = base64.b64encode(path.read_bytes()).decode("ascii")
    return {"type": "image_url", "image_url": {"url": f"data:image/png;base64,{data}"}}


def payload(images, car_id, car_name, reference=None):
    state = [
        {"type": "text", "text": f"Car: {car_name} ({car_id})."},
        {"type": "text", "text": STATE},
    ]
    for i, img in enumerate(images, 1):
        state.append({"type": "text", "text": f"Audit sheet image {i} of 3:"})
        state.append(image_part(img))
    if reference:
        notes = (images[0].parent / f"{car_id}-measurements.txt").read_text().splitlines()
        if len(notes) != 12:
            raise ValueError(f"missing measurements for {car_id}")
        state.append({"type": "text", "text":
            "The three additional sheets below are original factory views in the identical poses. "
            "Ignore their tile labels. Compare each tile above with its corresponding factory tile below. "
            "Rate only differences introduced by customization. If unchanged there is no added defect. "
            "Independent measurements from the inspected build, in tile order, follow. "
            "A detached voxel has no chain of adjacent accessory voxels to a stock surface sample. "
            "Wheel error compares wheel face centres against measured hubs. Window probes test tagged glass "
            "and vertical door samples above the beltline. They do not test all glass or prove correct blending. "
            "Check the actual images for defects even where measurements are clean.\n" + "\n".join(notes)})
        for i in range(1, 4):
            state.append(image_part(reference / f"{car_id}-{i}.png"))
    questions = {k: {"type": "noul", "instructions": v} for k, v in QUESTIONS.items()}
    return json.dumps({"model": MODEL, "state": state, "questions": questions}).encode("utf-8")


def validate(raw):
    if not isinstance(raw, dict) or raw.get("model") != RETURNED_MODEL:
        raise ValueError(f"expected Jev build {RETURNED_MODEL}")
    answers = raw.get("answers")
    if not isinstance(answers, dict) or answers.keys() != QUESTIONS.keys():
        raise ValueError("answer keys mismatch")
    for k, a in answers.items():
        if not isinstance(a, dict) or a.get("type") != "noul" or type(a.get("noul")) not in (int, float) or not 0 <= a["noul"] <= 1:
            raise ValueError(f"invalid Jev probability for {k}")


def call_jev(key, body, car_id, retries=5):
    last = None
    for attempt in range(retries):
        req = urllib.request.Request(ENDPOINT, data=body, headers={"Authorization": "Bearer " + key, "Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(req, timeout=240) as resp:
                out = json.loads(resp.read().decode("utf-8"))
            validate(out)
            return out
        except urllib.error.HTTPError as err:
            detail = err.read().decode("utf-8", "replace")[:500]
            last = f"HTTP {err.code}: {detail}"
            if err.code not in (408, 409, 425, 429, 500, 502, 503, 504):
                break
        except (urllib.error.URLError, TimeoutError, json.JSONDecodeError) as err:
            last = f"{type(err).__name__}: {err}"
        time.sleep(min(30, 2 ** (attempt + 1)))
    raise RuntimeError(f"Jev call failed for {car_id}: {last}")


def score_answers(answers):
    probs = {k: answers[k]["noul"] for k in QUESTIONS}
    passed = {k: bool(probs[k] >= PASS_AT) for k in QUESTIONS}
    score = 100.0 * sum(passed.values()) / len(passed)
    return score, probs, passed


def find_cars(directory):
    cars = {}
    for p in sorted(directory.glob("*-1.png")):
        car_id = p.name[:-6]
        imgs = [directory / f"{car_id}-{i}.png" for i in (1, 2, 3)]
        if not all(x.exists() for x in imgs):
            raise SystemExit(f"missing audit image for {car_id}: expected {car_id}-1/2/3.png")
        cars[car_id] = imgs
    if not cars:
        raise SystemExit(f"no <car>-1.png audit images in {directory}")
    return cars


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--dir", required=True, help="directory containing <car>-1.png, -2.png, -3.png")
    ap.add_argument("--reference", type=Path, help="matched --stock directory, requires --measure on inspected sheets")
    ap.add_argument("--set", default=None, help="set label for the summary")
    ap.add_argument("--seed", default=None)
    ap.add_argument("--concurrency", type=int, default=4)
    ap.add_argument("--pass-score", type=float, default=90.0)
    ap.add_argument("--target-score", type=float, default=95.0)
    ap.add_argument("--reuse", action="store_true", help="reuse matching raw judgement files in <dir>/judgements")
    args = ap.parse_args()
    key = load_key()
    directory = Path(args.dir)
    cars = find_cars(directory)
    catalog_path = Path(__file__).resolve().parent.parent / "csharp/src/Racer.Core/Assets/catalog.json"
    names = {c["id"]: c["name"] for c in json.loads(catalog_path.read_text())["cars"]}
    prefix = "paired-" if args.reference else ""
    jdir = directory / (prefix + "judgements")
    jdir.mkdir(exist_ok=True)

    def work(item):
        car_id, imgs = item
        body = payload(imgs, car_id, names[car_id], args.reference)
        digest = hashlib.sha256(body).hexdigest()
        raw_path = jdir / (car_id + "-" + digest + ".json")
        if args.reuse and raw_path.exists():
            try:
                cached = json.loads(raw_path.read_text())
                validate(cached)
                if cached.get("request_sha256") == digest:
                    return car_id, cached
            except (OSError, ValueError):
                pass
        raw = call_jev(key, body, car_id)
        raw["request_sha256"] = digest
        raw_path.write_text(json.dumps(raw, indent=2))
        return car_id, raw

    results, errors = {}, {}
    with concurrent.futures.ThreadPoolExecutor(max_workers=args.concurrency) as pool:
        futures = {pool.submit(work, item): item[0] for item in cars.items()}
        for fut in concurrent.futures.as_completed(futures):
            car_id = futures[fut]
            try:
                cid, raw = fut.result()
                results[cid] = raw
                print("judged", cid, flush=True)
            except Exception as err:
                errors[car_id] = str(err)
                print("ERROR", car_id, err, flush=True)
    if errors:
        for car_id, err in errors.items():
            print(f"FAIL {car_id}: {err}", file=sys.stderr)
        raise SystemExit(f"{len(errors)} Jev call(s) failed; no complete set score written")

    scored = []
    for car_id in sorted(results):
        raw = results[car_id]
        score, probs, passed = score_answers(raw["answers"])
        fails = [k for k in QUESTIONS if not passed[k]]
        scored.append({
            "car": car_id, "name": names.get(car_id, car_id), "score": round(score, 2),
            "passed": sum(passed.values()), "total": len(QUESTIONS), "fails": fails,
            "sections": breakdown(passed), "probabilities": probs,
            "request_sha256": raw["request_sha256"],
            "usage": raw.get("usage", {}), "model": raw.get("model"), "id": raw.get("id"),
        })
    failing = [r for r in scored if 100 * r["passed"] / r["total"] < args.pass_score]
    total_pass = sum(r["passed"] for r in scored)
    total_checks = len(scored) * len(QUESTIONS)
    set_score = 100.0 * total_pass / total_checks
    sections = {
        name: {field: sum(row["sections"][name][field] for row in scored) for field in ("passed", "total")}
        for name in ("original", "details")
    }
    summary = {
        "sections": sections,
        "reference": str(args.reference) if args.reference else None,
        "set": args.set, "seed": args.seed, "model_requested": MODEL,
        "model_returned": sorted({r["model"] for r in scored}),
        "dir": str(directory), "count": len(scored), "rubric_checks": len(QUESTIONS),
        "pass_boundary": PASS_AT,
        "set_score": round(set_score, 2), "check_pass_rate": round(100.0 * total_pass / total_checks, 2),
        "pass_threshold": args.pass_score, "target_threshold": args.target_score,
        "passed": set_score >= args.pass_score, "reached_target": set_score >= args.target_score,
        "cars": scored, "failing": [r["car"] for r in failing],
        "usage": {
            "input_tokens": sum(r["usage"].get("input_tokens", 0) for r in scored),
            "output_tokens": sum(r["usage"].get("output_tokens", 0) for r in scored),
            "cost": round(sum(r["usage"].get("cost", 0) or 0 for r in scored), 6),
        },
    }
    (directory / (prefix + "summary.json")).write_text(json.dumps(summary, indent=2))
    lines = [
        f"# Customization audit {args.set or ''}".rstrip(),
        "",
        f"- Model: `{MODEL}` (returned {', '.join('`' + m + '`' for m in summary['model_returned'])})",
        f"- Cars: {len(scored)}; rubric checks per car: {len(QUESTIONS)}; pass boundary: p >= {PASS_AT}",
        f"- Set score: **{set_score:.2f}%** (passed checks {total_pass}/{total_checks}); pass >= {args.pass_score:g}%, target >= {args.target_score:g}%",
        *(f"- {name.title()} checks passed: {counts['passed']}/{counts['total']}" for name, counts in sections.items()),
        f"- Usage: {summary['usage']['input_tokens']} input tokens, {summary['usage']['output_tokens']} output tokens, ${summary['usage']['cost']}",
        "",
        "| Car | Score | Passed | Failing checks |",
        "| --- | ---: | ---: | --- |",
    ]
    for r in sorted(scored, key=lambda r: r["score"]):
        lines.append(f"| `{r['car']}` | {r['score']:.1f}% | {r['passed']}/{r['total']} | {', '.join(r['fails']) or '—'} |")
    (directory / (prefix + "summary.md")).write_text("\n".join(lines) + "\n")
    print(f"SET SCORE {set_score:.2f}% ({total_pass}/{total_checks} checks, {len(scored)} cars) -> {'PASS' if summary['passed'] else 'FAIL'}")
    for r in sorted(scored, key=lambda r: r["score"])[:6]:
        print(f"  weak {r['car']}: {r['score']:.1f}% fails: {', '.join(r['fails'][:8])}")


if __name__ == "__main__":
    main()
