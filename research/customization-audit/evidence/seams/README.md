# Body panel audit, passes 10–22

[Issue #29](https://github.com/nicolas-found42/2-5-racer/issues/29) remains open. Both scores fell from the [previous PR head](../extended/README.md). The final pass missed the first 90% gate by 56 original checks and 83 expanded checks. No new random set qualifies for the five consecutive 95% passes.

## Matched renders

The same installed options and cameras show the Sirion, Mitsubishi and Lancia. Look at the ends of both sills and the raised outer corners under the Lancia’s rear plate.

**Before at 9fe9c05**

![A dark notch ahead of the Sirion sill, a sharp step behind the Mitsubishi door and projecting Lancia bar ends](before.png)

**After pass 22**

![Continuous skirt and arch shoulders on both silver cars and a curved red rear bar on the Lancia](after.png)

The [shop views](shop.png) show both sides of the Sirion with the winglet rail and box flares. Buying, restoring stock and refitting produced matching car crops. The shop capture was taken on pass 21. Pass 22 removed an experimental mirror replacement. The isolated rail and grille renders match pass 21 byte for byte.

## Independent grades

Both requests used the [same 20 IDs](../set1.txt) and byte-identical copies of all 60 sheets per pass. Jev returned `typesafe/jev-1.16-20261216`. Each check passes at probability 0.5 or higher. Neither request included measurements or reference assistance. The original column is a separate request to the 19-check grader. Its result can differ from the original subset of the 38-check request, which scored 287/380 on pass 22.

| Pass | Original / 380 | Expanded / 760 | Change evaluated |
| ---: | ---: | ---: | --- |
| 9 | 291 (76.58%) | 610 (80.26%) | Previous head |
| 10 | 287 (75.53%) | 603 (79.34%) | Swept highlights and measured shoulders |
| 11 | 288 (75.79%) | 608 (80.00%) | Turn arch ends into the skirt |
| 12 | 293 (77.11%) | 596 (78.42%) | Taper lower trim and try contact lighting |
| 13 | 288 (75.79%) | 598 (78.68%) | Remove camera-dependent lighting, refine front lip and bumper returns |
| 14 | 288 (75.79%) | 610 (80.26%) | Join both arches and the skirt into one surface per side |
| 15 | 289 (76.05%) | 604 (79.47%) | Separate pinched edges and seat fasteners on the bevel |
| 16 | 288 (75.79%) | 614 (80.79%) | Fit the rear bar and spat lip to the lower bumper |
| 17 | 293 (77.11%) | 598 (78.68%) | Smooth the rear bar across exhaust recesses |
| 18 | 283 (74.47%) | 596 (78.42%) | Try mirror covers at the factory mounts |
| 19 | 280 (73.68%) | 593 (78.03%) | Fit covers to the sampled housing depth |
| 20 | 279 (73.42%) | 590 (77.63%) | Account for asymmetric voxel bounds |
| 21 | 282 (74.21%) | 594 (78.16%) | Widen the inner shoulder behind the arch lip |
| 22 | 286 (75.26%) | 601 (79.08%) | Remove bulky mirror covers and retain the panel changes |

[Per-car grades](grades.jsonl) use `legacyN` for the original request and `roundN` for the expanded request. All 26 runs rejected body blending and overall coherence on every car. In the expanded grade, failed arch profiles fell from 14 to 12 and failed skirt returns from 18 to 17. Front extra blending failures rose from 9 to 11. The separate mirror location on the Mitsubishi still needs work.

A supplementary comparison showed the side crops from passes 9 and 21 to Jev in both orders. The first version was preferred consistently on three cars, the revised one on two, with 15 inconclusive. This comparison contributed no acceptance points.

## What the geometry checks cover

- All six new regression cases failed against 9fe9c05 and passed on the revised renderer. In the 900 × 540 Sirion side pose, the test counted 25 dark pixels at the old sill return and zero after the change. The test uses the silver door on the same scanline as a brightness reference.
- A separate catalog sweep used the same position and edge checks as the three-car regression. It paired skirt styles 1–5 with flare styles 2–4 at height 3 and offset 2 on 1,208 eligible cars. All 18,120 combinations had one connected painted component per side and two faces per edge. Utility running boards, separate trim and the joint to the stock shell are outside this test. It cannot rule out self-intersections or a visible ridge.
- The [measurements](measurements.txt) show zero detached accessory voxels in 120 views and no changes among 167,368 synthetic window probes. These samples do not cover every window or prove a clean visual join.

## Reproduce

Run from the repository root with the car data installed. Grading uses OpenRouter access and sends the sheets to Jev. Scores can vary between requests.

```sh
dotnet test csharp/Racer.sln -c Release
g=csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll
out=$(mktemp -d)
mkdir -p "$out/expanded" "$out/legacy" "$out/original/tools"
ln -s "$PWD/csharp" "$out/original/csharp"
git show 921d09b:tools/judge_customization.py > "$out/original/tools/judge_customization.py"
dotnet "$g" --audit "$out/expanded" --cars "$(cat research/customization-audit/evidence/set1.txt)" --cell 700 --measure
cp "$out/expanded/"*-[123].png "$out/legacy/"
python3 tools/judge_customization.py --dir "$out/expanded" --set set1 --seed 1 --concurrency 5
python3 "$out/original/tools/judge_customization.py" --dir "$out/legacy" --set set1 --seed 1 --concurrency 5
dotnet "$g" --view "$out/sill.png" --car gt4_daih0015 --look skirts=4,fenders=3 --angle .12 --elev .22 --size 900x540
```
