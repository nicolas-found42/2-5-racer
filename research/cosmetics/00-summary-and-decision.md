# Cosmetic car parts: summary and decision

Date: 2026-12-18. Written by the parent session after reading the five reports in this folder and checking them against the repo data. The reports are research input; this file records what was built and where the reports were wrong or unverified.

## What was built

Generated, not modelled. Every car gets five slots (front bumper, side skirts, rear bumper, hood, spoiler) with three or four styles each, from one small fit record per car:

1. `tools/car_fit.py` reads the solid voxel cells in each `data/cars/*.bin` and writes `csharp/src/Racer.Core/Assets/fit.json` (351 KB for 1262 cars, about 2 s, NumPy only). It measures the nose and tail, the hood and rear-deck height, the wheel zones, the sill height and the body width at the sill.
2. `csharp/src/Racer.Game/Render/CarKit.cs` builds each part from those numbers (boxes and ramps sized in the car's own proportions), appends it to a copy of the mesh with its shadow voxels, and the existing projector draws it unchanged. Composites are cached per base mesh, loadout and paint.
3. Save, prices, garage UI and the player's car in play use the loadout. Rivals stay stock.

This follows report 05 (runtime generation from a small fit sidecar) with report 01's measurements and report 02's advice to probe the surface and never process the raw soup. Reports 03 (no usable paper fits parts to arbitrary meshes) and 04 (trimesh/manifold3d, Blender) were considered and not needed: boolean and deformation tools need watertight meshes, and these meshes are not.

## Where the reports were wrong or did not hold

- **Nose direction.** Report 01 says about 6% of cars disagree with nose = +x and that the F-150 reads as nose = -x. Report 05 says the F-150 agrees with +x. The game drives every car along +x, so a car facing the other way would visibly reverse in play; the baked frame is therefore +x for all cars. A render of the F-150 and 10 other cars with parts at the nose end confirmed it. Report 01's roof-peak heuristic fails on cab-forward and pickup shapes, which explains its 6%.
- **Bake time versus load time.** Report 01 recommends bake-time parts in `car_surface.py` because wheel and lamp tags are lost in CAR3. The fit does not need them: wheel zones come from where the outer band of cells reaches the ground (1240 of 1262 cars, the other 22 use proportional fallbacks). Bake-time parts would also need a full re-bake from sibling checkouts and about +30-40 MB (report 05's estimate, not measured).
- **Wheel clusters.** Report 01 measured 92% of cars with two clean clusters using vertices; the cell-based fit found two or more ground-contact zones on 98.3% of cars (1240/1262).
- **Sill width.** The first fit measured the body at 45% of its height and put the skirts outside the sill; it now measures at the sill itself.
- **Performance and size numbers** in report 05 are estimates; none were measured. Measured since: fit data 351 KB (report estimated 150-300 KB), no change to `data/cars`.
- **Unverified in the reports and still unverified:** Blender at `/opt/homebrew/bin/blender`, licences marked unknown, the 2026 papers in report 03 (abstract-only reads), and the Forza, NFS and Midnight Club details (fan wikis and press).

## Verification

- 76 C# tests and 9 Python tests pass, including a check over all 1262 cars that no generated part leaves the padded bounds and that the byte-sized shadow cells stay under 256.
- Contact sheets of 11 cars across tuner, exotic, sport, muscle and truck, plus a bike, at two camera angles, and screenshots of the real garage trying on, buying and recolouring parts.
- Not verified: per-frame cost with parts on the largest meshes (no benchmark), parts on rivals (not built), visibility of 4-10 voxel parts at the in-game zoom beyond the garage view.
