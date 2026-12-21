# Jev customization audit results

Audit protocol: `tools/judge_customization.py` grades 3 rendered sheets per car (700 px tiles, 19 binary checks at the calibrated 0.5 boundary). The target gate is 5 consecutive fresh 20-car sets averaging >= 95% (first sets >= 90%).

| Run | Cars | Score | Notes |
| --- | --- | --- | --- |
| Baseline seed 1 | 20 | 35.79% | Initial audit, before the main fixes. |
| `set1-v2` | 20 | 41.32% | After window/livery protection, paint-mask and wheel-arch work. |
| 4-car probe series | 4 | 60.5 -> 80.26% peak | Representative probe cars `gt4_lnca0003, gt4_suzk0010, gt4_mits0020, f150`; used to iterate on changes. |
| `set1-v3` | 20 | **58.42%** (222/380) | Start of the follow-up work. |

| Refitted mounts and effects | 20 | 63.42% (241/380) | Same seed and rubric. |
| Lower trim and plate adjustments | 20 | 64.21% (244/380) | Same seed and rubric. |
| Final, original rubric | 20 | **62.89% (239/380)** | [Per-car failures and scores](evidence/summary.json) |
| Final, matched references and measurements | 20 | **68.95% (262/380)** | [Separate diagnostic scores](evidence/paired-summary.json) |

**Blocked on visual quality.** The first group has not cleared 90%. No fresh group counts toward the five required 95% results. The highest intermediate score does not replace the final build's score.

## Follow-up measurements

The first catalog pass flagged 226 suspect fits. After fitting mount points to the car, the follow-up scan found no disconnected components in 99,280 isolated body and accessory fits on 1,241 non-bike vehicles. After moving the hatch wing supports, the 20,480 fits on all 256 hatchbacks were checked again. The test samples triangles at half-voxel intervals and accepts a chain of adjacent voxels leading to the car's surface samples. This can miss fine gaps, clipping or a bad joint on one side of an otherwise connected assembly.

The wheel sweep exercised all 16 rim families with cyclic changes to the other options. Across 19,856 wheel sets the largest displacement of the wheel-face bounds from a measured hub in the side view was 0.158 voxel. This check does not establish lateral clearance or test every combination.

For [the same 20 cars](evidence/set1.txt), [the recorded measurements](evidence/measurements.txt) found zero detached body accessory voxels in the combined views and no changed samples in 167,368 window probes. The window check uses synthetic tagged glass and a grid of vertical side samples above the beltline. Baked textures, factory windshield banners and actual sloping glazing still need visual inspection.

### Matched reference calibration

The original 19 questions and probability boundary are unchanged. The optional paired run supplies the same camera poses in factory trim and the measurements produced with each sheet. Six untouched cars passed 113/114 checks. In an isolated diagnostic build with the accessories lifted by 72% of the car height, wheel faces shifted up by 20 voxels and a stripe painted across the side glass, the six cars passed 13/114. This controls for gross failures. It does not validate subtle seam judgments. Both runs used `typesafe/jev-1.16-20261216` through OpenRouter.

## Earlier work

- Stance: wheel-arch lips no longer get pushed or tilted with the wheel (removed body "horns"); drop is capped at 2.4 voxels and arch-zone vertices stay wrapped around the tyre.
- Wheel generator: fixed the spoke-width bug (`Spoke` multiplied angular width by the start radius), rebuilt all 16 families around a dark bowl, brighter spokes and thin lip so rims read as wheels instead of flat grey discs or bright holes; toned down the brake rotor backdrop.
- Generated-part flags: vent interiors/recesses no longer use the projector's glass flag 127 (they were rendering as pale blue-grey slabs and picking up window tint); darkened interior colours/gloss.
- Paint/shading: underglow now washes the lower body and only hints at the ground; tyre smoke removed from the static turntable; exhaust flames made visible again (early return when neon was off) and extended behind the tail; lamp blackout softened.
- Body kit: new low wide roof scoop, flatter carbon hood + darker vents, cleaner power dome, shorter pickup tailgate cap, compact hugging side skirts, slimmer fender arches/flares with subtle bolts, roof-edge lip for hatch active spoiler, tighter side-exit pipes, cleaner mirrors, plates with dark carrier + solid proud + block glyphs, compact tow hook, dark grilles, decal size clamped so liveries stay on the panel.
- Plate carriers sit higher on hatchbacks. Some imported cars still show a baked factory graphic around the carrier.

## Remaining gaps

Jev rejected the body blending and overall coherence checks on all 20 cars under both protocols. In the paired check it also rejected 17 side kits, 11 front trim blends, 10 rear trim blends and the Opel Astra Touring Car decal check. The latter combines placement, legibility and window coverage. It does not identify a specific window defect.

## Visual evidence

The Golf's wing supports move off the rear glass onto the roof. The Sirion's number and chevrons stay on the doors, and the studio shadow now follows the car.

- Golf sport wing on [main](evidence/golf-main.png) and [after fitting](evidence/golf-fitted.png).
- Sirion graphics at [2828299](evidence/sirion-before.png) and [after fitting](evidence/sirion-fitted.png).

## Reproduce from the repository root

Use an empty directory for each batch. Grading requires `OPENROUTER_API_KEY` and sends the rendered images to the model.

```sh
dotnet build csharp/Racer.sln -c Release
game=csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll
dotnet "$game" --attachments
dotnet "$game" --wheel-audit
ids=$(cat research/customization-audit/evidence/set1.txt)
out=$(mktemp -d)
dotnet "$game" --audit "$out/fitted" --measure --cars "$ids"
dotnet "$game" --audit "$out/stock" --stock --cars "$ids"
python3 tools/judge_customization.py --dir "$out/fitted" --set set1 --seed 1
python3 tools/judge_customization.py --dir "$out/fitted" --set set1 --seed 1 --reference "$out/stock"
```

The model can vary on repeat calls. `--reuse` accepts only a cached response for the exact request, including image bytes, instructions and any reference evidence.
