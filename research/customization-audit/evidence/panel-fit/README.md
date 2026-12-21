# Panel fit on the original 20 cars

[Issue #29](https://github.com/nicolas-found42/2-5-racer/issues/29) remains open. With 19 checks per car and a pass boundary of 0.5, the first gate requires 342/380. All runs below use the [original IDs](../set1.txt) and no reference assistance.

| Build and inputs | Passes | Score |
| --- | ---: | ---: |
| [Recorded pre-change result](../summary.json) | 249/380 | 65.53% |
| [First pass](candidate.json) before the tail and plate changes | 258/380 | 67.89% |
| [Final](final.json) at b8f275b | 255/380 | 67.11% |
| [Stock control](stock20.json) at b8f275b | 317/380 | 83.42% |

The model returned `typesafe/jev-1.16-20261216`. Each run records per-car probabilities and failures. The three new result files include SHA-256 digests of each car's three PNGs in sheet order. The seed is metadata. No fresh samples were drawn because the original set missed 90%. The five consecutive 95% runs remain outstanding.

The final run failed body blending and overall coherence on all 20 cars. Front and rear accessory blending each failed on 16. Stock failed 11 body blending checks and 8 front attachment checks despite the absence of added parts. This control shows that the grader can reject the source art. It does not establish a ceiling or justify a score adjustment.

## What the renders show

- **Sirion** — [Before](sirion-before.png) and [after](sirion-final.png). The slatted grille clears the X4 plate and lamps. The rail now reaches the box flares along both sides. The outer lip and arch trim still read as separate surfaces.
- **Shop** — On a Sirion, buy the slatted grille, restore Stock, then refit it. [The four frames](grille-shop.png) show the factory, purchased, restored and refitted states in order. Repeat with Winglet rail and Box flares, then rotate the preview to [check both sides](rail-shop.png). A temporary headless shop test checked installed option IDs at each step. The central 689 × 304 crop at (235,185) of the 1152 × 720 shop image matched pixel for pixel after restoring the grille and refitting the grille and the rail combination.
- **Astra** — [Before](astra-before.png) and [after](astra-final.png). The factory wing used to carry the plate and tailpipes. Its lower tail landmark moved from 38 to 7 voxels, placing the plate on the rear panel and the pipes under the bumper.
- **Astra and Skyline** — [Before](numbers-before.png) and [after](numbers-final.png). The number backing improves contrast over lettering. The Astra still has its factory 7 beside the new 8. The Skyline's 13 covers part of the factory lettering. The added graphics stayed below the windows in these views. Jev still rejected the Skyline and RX-7 decal views. The Mitsubishi Mirage race livery on `gt_simulation_mmgrr` also failed paint and vinyl checks.

[Combined measurements](measurements.txt) found no detached body voxels in 120 views or changed samples in 167,368 window probes. The probes use synthetic glass. A contact in an adjacent voxel cannot establish continuous seams, and wheel centre error cannot establish lateral clearance under every stance.

## Reproduce

Run from the repository root with the car data installed. Use a fresh output directory per run. Grading sends the sheets to OpenRouter and scores can vary.

```sh
dotnet build csharp/Racer.sln -c Release
g=csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll
ids=$(cat research/customization-audit/evidence/set1.txt)
out=$(mktemp -d)
dotnet "$g" --audit "$out" --cars "$ids" --cell 700 --measure
python3 tools/judge_customization.py --dir "$out" --set set1 --seed 1 --concurrency 6
stock=$(mktemp -d)
dotnet "$g" --audit "$stock" --cars "$ids" --cell 700 --stock
python3 tools/judge_customization.py --dir "$stock" --set stock20 --seed 1 --concurrency 5
dotnet "$g" --view "$out/grille.png" --car gt4_daih0015 --look grille=1 --angle 0.62 --elev 0.22 --size 900x540
dotnet "$g" --view "$out/rail.png" --car gt4_daih0015 --look skirts=4,fenders=3 --angle 0.12 --elev 0.22 --size 900x540
dotnet "$g" --attachments
dotnet "$g" --wheel-audit
```
