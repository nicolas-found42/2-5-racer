# Jev customization audit results

Audit protocol: `tools/judge_customization.py` grades 3 rendered sheets per car (700 px tiles, 19 binary checks at the calibrated 0.5 boundary). The target gate is 5 consecutive fresh 20-car sets averaging >= 95% (first sets >= 90%).

| Run | Cars | Score | Notes |
| --- | --- | --- | --- |
| Baseline seed 1 | 20 | 35.79% | Initial audit, before the main fixes. |
| `set1-v2` | 20 | 41.32% | After window/livery protection, paint-mask and wheel-arch work. |
| 4-car probe series | 4 | 60.5 -> 80.26% peak | Representative probe cars `gt4_lnca0003, gt4_suzk0010, gt4_mits0020, f150`; used to iterate on changes. |
| `set1-v3` | 20 | **58.42%** (222/380) | Final full-set run after this pass. Gate not met. |

## What moved the needle in this pass

- Stance: wheel-arch lips no longer get pushed or tilted with the wheel (removed body "horns"); drop is capped at 2.4 voxels and arch-zone vertices stay wrapped around the tyre.
- Wheel generator: fixed the spoke-width bug (`Spoke` multiplied angular width by the start radius), rebuilt all 16 families around a dark bowl, brighter spokes and thin lip so rims read as wheels instead of flat grey discs or bright holes; toned down the brake rotor backdrop.
- Generated-part flags: vent interiors/recesses no longer use the projector's glass flag 127 (they were rendering as pale blue-grey slabs and picking up window tint); darkened interior colours/gloss.
- Paint/shading: underglow now washes the lower body and only hints at the ground; tyre smoke removed from the static turntable; exhaust flames made visible again (early return when neon was off) and extended behind the tail; lamp blackout softened.
- Body kit: new low wide roof scoop, flatter carbon hood + darker vents, cleaner power dome, shorter pickup tailgate cap, compact hugging side skirts, slimmer fender arches/flares with subtle bolts, roof-edge lip for hatch active spoiler, tighter side-exit pipes, cleaner mirrors, plates with dark carrier + solid proud + block glyphs, compact tow hook, dark grilles, decal size clamped so liveries stay on the panel.
- Plates now cover the factory plate (dark carrier behind) and sit above bumper bars; front/rear extras views all render cleanly in the audit sheets.

## Remaining gaps

`body_blends`, `overall_coherent`, `side_kit_clean`, `front_extras_blends` and `rear_extras_blends` are still below the 0.5 boundary on many cars. Jev's compound checks require every fitted part on a full kit to read cleanly at 700 px; the weakest individual parts in the diagnostics were arch trims, mirrors, spoilers, hood/roof blends and plate/tail-cover detail. The 5 x 95% gate remains unmet.

Artifacts (summary JSON/markdown and sheets) were generated under the temporary audit directory; they are reproducible with:

```
dotnet csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll --audit <dir> --cars <list> --cell 700
/bin/zsh -c 'export OPENROUTER_API_KEY; python3 tools/judge_customization.py --dir <dir> --set <label>'
```
