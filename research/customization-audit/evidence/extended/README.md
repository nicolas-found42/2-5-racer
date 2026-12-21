# Customization audit with 38 checks

[Issue #29](https://github.com/nicolas-found42/2-5-racer/issues/29) remains open. These are nine development passes on the [same 20 cars](../set1.txt). None count towards the five fresh sets. The expanded gate requires 684/760 initially and 722/760 for each fresh set. The original gate still requires 342/380 and then 361/380.

## Scoring

Each original question keeps its wording. Nineteen additional questions cover individual joins, materials, wheel hardware, trim and graphics. All 38 have equal weight. The table splits a single request per car into two groups of 19. A separate run below repeats the original 19-question request because the answers can change with the question set. No run uses reference assistance.

| Stage | Original | Added | Total | Score | Change under review |
| --- | ---: | ---: | ---: | ---: | --- |
| base38 | 262 | 283 | 545 | 71.71% | Regrade the 60 sheets from 921d09b |
| round1 | 271 | 297 | 568 | 74.74% | Studio lighting, wheel faces, sill and arch profiles, roof bar |
| round2 | 276 | 308 | 584 | 76.84% | Plate faces, exhaust outlets, lens film, underglow |
| round3 | 287 | 310 | 597 | 78.55% | Restore full plate carrier, narrow lamp mask |
| round4 | 283 | 315 | 598 | 78.68% | Reflector fallback, vector numerals, outlined decals |
| round5 | 282 | 310 | 592 | 77.89% | Level arch ends and protect bright window reflections |
| round6 | 287 | 312 | 599 | 78.82% | Separate tint from paint exclusion, limit flare reach |
| round7 | 287 | 311 | 598 | 78.68% | Contoured grille frames with thinner slats |
| round8 | 289 | 313 | 602 | 79.21% | Restore paint on saturated pillars |
| round9 | 293 | 317 | 610 | 80.26% | Protect darker, low-saturation reflections as well |

The standalone grader at `921d09b` scored 288, 293 and 291 out of 380 on rounds 7, 8 and 9. The previous [panel fit run](../panel-fit/README.md) scored 255. The final version keeps the visible fix for red streaks on the Mirage even though this separate score fell by two points in the last round.

[Per-car grades](grades.jsonl) include input digests, probabilities, failed questions and model version. The standalone grader rounds recorded probabilities to four decimal places after scoring. The 38-question grader saves full precision. The separate factory-only control scored 591/760 and rejected 11 body blends and five front attachments. Some criteria explicitly require visible added parts, so the control is only useful for diagnosing individual checks. It contributes no points.

## Matched observations

The first image in each pair comes from the 921d09b build. The second uses round 9. Both use identical crops and camera settings.

- **Side views** — [Before](arches-before.png) and [after](arches-after.png). The Sirion and Mitsubishi show the reshaped arch ends, new wheel lips and light across the shoulders. The lower edge at the Sirion's front wheel still has a visible step.
- **Glass and numbers** — [Before](graphics-before.png) and [after](graphics-after.png). The Mirage no longer has the red wash through its side glass and windscreen. The Audi's 42 has a contrasting border and slanted strokes. The Astra still shows the factory 7 beside the added 8 and the Skyline's 13 overlaps the factory lettering.
- **Trim** — [Before](trim-before.png) and [after](trim-after.png). The Sirion's four slats are distinct above the X4 plate. The Mitsubishi has a legible rear plate and recessed exhaust openings.
- **Shop** — A scripted headless purchase, Stock restore and refit on the Sirion verified installed IDs. The 689 × 304 car crop at (235,185) on the 1152 × 720 shop screen matched exactly for factory versus restored, bought versus refitted and rail versus refitted rail. Both sides were captured.
- **Limits** — Jev rejected blending and overall coherence on all 20 cars, the skirt ends on 18 and arch profiles on 14. It accepted the glass, vinyl and decal criteria on all 20. It still rejected paint on the Mirage and gt4_niss0034. [Measurements](measurements.txt) recorded no detached body voxels across 120 views and no changes in 167,368 synthetic side-window probes. Neither test proves visual blending or complete glass coverage.

## Reproduce

Use the Release build and installed car data. The seed records the original selection. The input IDs determine the cars. Grading requires OpenRouter access, sends the three sheets per car and may vary between runs.

```sh
dotnet build csharp/Racer.sln -c Release
g=csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll
ids=$(cat research/customization-audit/evidence/set1.txt)
out=$(mktemp -d)
dotnet "$g" --audit "$out" --cars "$ids" --cell 700 --measure
python3 tools/judge_customization.py --dir "$out" --set set1 --seed 1 --concurrency 6
dotnet "$g" --view "$out/grille.png" --car gt4_daih0015 --look grille=1 --angle .62 --elev .22 --size 900x540
```

For the standalone comparison use the grader from 921d09b in the repository's tools directory and a fresh directory containing copies of only the 60 audit PNGs. Run the same arguments. For the control, use a new output directory and replace `--measure` with `--stock`. Keep the control separate from acceptance.
