# Coding Standards (Review Reference)

Consult during code review. Mechanical rules (whitespace formatting, 1,000-line file limit, warnings-as-errors, `InvariantGlobalization=true`, UI hotkey scancode coverage, and full-catalog wheel/part invariants) are enforced deterministically by `tools/check.sh`.

## Cross-Surface Single Source of Truth
- **Physics ↔ UI specs:** Showroom bars, Dealer sort keys, Dyno graphs, and on-road telemetry must read the same effective physics/handling quantities from `ForzaPhysics` / `Sim` (never mix legacy `CarSpec` ratings with simulated values on the same surface).
- **Geometry ↔ Animation:** `CarKit` wheel construction, stock rim culling, and `CarRaster3D.WheelRig` animation must share one concentric center (`CarKit.WheelCenter`) and stay coaxial under camber.
- **Road height:** On-road player cars, AI rivals, contact shadows, and `Overlay3D` exhaust effects must sample the height their road is drawn at: `CityPlan.RoadZ` on the graphics card, `SanDiegoMap.RoadSurfaceZ` in the software renderer, which has elevated hubs.

## Mode & Save Isolation
- **Free Roam purity:** Free Roam must remain strictly stock (`PaintIndex = 0`, `PlayerLook = _ => null`, `Dynamics.Standard`, nitrous disabled) and must never write or rotate the career save file (`StoreIfCareer()`).
- **Zero taillight trails/glows:** Do not add taillight trails or taillight glow orbs to the 3D road renderer.

## Hot-Path Discipline & Attribution
- **Zero per-frame allocations:** Keep `Sim.StepCar`, `Raster3D`, `CarRaster3D`, `LightCraftFilm`, `GpuView`, and `EngineBed` audio callbacks allocation-free.
- **Third-party notices:** Keep verbatim upstream copyright lines and license text in `ATTRIBUTION.md`, and bundle license files in `tools/package_macos.sh`.
