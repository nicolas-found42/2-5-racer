# Iteration 2 cosmetics review — post-iteration review (2026-12-19)

Scope: viewed all 9 iteration-2 sheets in `research/cosmetics-v2/iterations/iter2/` (full rows + 2–3× crops), `shots2/garage*.png`, current `CarKit*.cs`, `Parts.cs`, `fit.json`, `README.md`/`csharp/README.md`. No code edits, no builds/tests run. Iter1 sheet set is superseded by `iter2/`.

**Verified since iter1**
- `fit.json` = 1,262 entries: 21 `body=="bike"` with empty `slots` (13 catalog bikes + 8 novelty/micro cars), 18 `pickup` (Explorer included; all 18 have `tt` and `rz` > 0), 256 `hatch`, 967 `trunk` → 1,241 dressed vehicles. Size 1,412,538 bytes (~1.41 MB, under 2 MB).
- Hatch routing: 251/256 hatches now reach `HatchSpoiler`; 5 still fall through to `TrunkSpoiler` (see Mismatches).
- Palette lift is in `CarKit.Mesh.cs` (`Carbon 0x3a3f4b`, `Dark 0x242832`, `Steel 0x59606c`, `CarbonHi 0x565d6b`) and `Parts.Colors["Carbon"] = 0x4a5160`; parts no longer vanish into the backdrop.
- `CarPreview.Render` frames from the stock model (`CarPreview.cs:16`), `/shots2/garage-try.png` vs `garage-parts.png` shows no rescale.
- `StyleTier = [0,1,1.3,1.6,2.0,1.9]`; style5 now undercuts style4 as intended.

---

## Iteration-3 blockers (max 6, ranked)

### 1. Pickup spoiler styles 1/2 are still ~invisible; style 3 reads as a floating diagonal plank
**File/functions:** `csharp/src/Racer.Game/Render/CarKit.Spoiler.cs` — `PickupSpoiler` cases 1/2 (around lines 159–183), `TruckWing` (lines 307–368).
**Evidence:** `iter2/edge-spoiler.png` row 0 (olive pickup) and `iter2/spoiler.png` row 2 (F-150): s1/s2 look identical to stock — the body-colour `SpanWedge(... baseZ: f.Tt)` (ht 2.4–3.6 / 4.2–6.0) sits flush on the body-colour tailgate top and has no contrasting edge. F-150 s3 (`2026-12-19` crop `sp150_s3`): the wing appears as a single dark strip crossing the bed diagonally with no visible pylons — `TruckWing` has `off = half * 0.36` and `Pylon` spans `TopSurf(f, xFoot, yP)` (bed floor, deep below the bed wall), so from rear 3/4 the pylons are completely occluded and the wing looks unattached.
**Fix:**
- `PickupSpoiler` case 1: `ht = Clamp(0.07*f.H, 4.6, 5.8)`, `chord = Clamp(0.042*f.L, 7.0, 10.0)`; keep `b.Skin` wedge but add a `Carbon` trailing lip strip (or `edgeShift`-like `CarbonHi` rear band 1.0 vox high across `wBed`) so edge defines against painted tailgate.
- Case 2: `ht = Clamp(0.10*f.H, 7.0, 9.2)`, `chord = Clamp(0.06*f.L, 10.0, 13.0)`, and split the top into a body-colour base + `Carbon`/`CarbonHi` swept trailing kick (`xAnchor + chord*0.55 .. xAnchor + chord`, raised +1.4 over ht at rear).
- `TruckWing` non-swan: move feet out to the rails — `half = Math.Min(f.Hw*0.84, Math.Max(f.Tw, f.Hw*0.68))`, `off = half*0.62`, and for each pylon use `zP = Math.Max(TopSurf(f, xFoot, yP), f.Rz)`; set `xFoot = f.X0 + Math.Max(6.0, Math.Min(0.06*f.L, 14.0))` and `xBlade = xFoot - chord*0.10` (blade centered over rails rather than deep in the bed). Keep swan neck (s4) and low active blade (s5) as-is.
**Expected:** s1 and s2 show distinct raised lip/ducktail above the tailgate in the rear 3/4 view; s3 sits level on two visible rail-mounted pylons; F-150/olive pickup rows all read as different parts.

### 2. Front "Corner kit" (style 3): non-utility flicks read as vertical ears; utility lamp pods read as white cubes
**File/functions:** `csharp/src/Racer.Game/Render/CarKit.Front.cs` — `FrontCanards`, lines 155–166 (utility branch) and 170–205 (non-utility branch).
**Evidence:**
- Non-utility (lines 196–203): the `b.Skin` `flick` at `yTip = c ± Min(hw+3.0, |yOut-c|+1.8)` rises `rise + 1.65` (≈3.8–4.6 vox) and sits outboard at the bumper corner. On 49 coupe, Golf, Ford GT, 350Z, Skyline and Alfa it reads as a detached body-colour ear/bracket sticking up at the wheel-arch corner, while the carbon canard slab beneath it merges with the lip.
- Utility (lines 162–165): `Lamp` `FrontPatch` is 2.1 wide × 2.4 tall at `zP-0.75..zP+1.65`, proud 3.2 — on F-150 and Midget it renders as a bright cream-white box on the corner, not a lamp.
**Fix:**
- Non-utility: change `yTip` to `c + s*Math.Min(hw*0.90, Math.Abs(yOut-c) + 0.9)`; flick: replace `rise + 1.65` / `rise + 1.15` with `rise + 0.75` / `rise + 0.35`, pull its outer edge `yTip + s*0.15 → yTip - s*0.15`, and colour it `CarbonHi` with a `b.Skin` 0.5-vox leading edge (or keep `b.Skin` but cap rise at +0.8). Keep the two-tier loop and `zLow = Clamp(f.Nz + 3.0, 3.6, f.Hz - 6.8)` as-is.
- Utility: shrink lamp face to `yP ± 0.62`, `zP-0.45 .. zP+1.15`, `proud 3.0`, and add a `Steel` bezel patch (half 0.78) behind it; keep Carbon guard patch at `±2.0`, `zP-1.5..zP+2.5`.
**Expected:** non-utility style3 shows two stacked carbon dive planes hugging the bumper corners (no outboard ear); utility style3 shows small warm lamp lenses inside dark corner guards.

### 3. Hood power dome still reads as a flat rectangular pad with two black dots
**File/function:** `csharp/src/Racer.Game/Render/CarKit.Hood.cs` — `HoodDome` (lines 169–202) and its call to `HoodMound` (line ~185, `nx=9, ny=7`).
**Evidence:** `iter2/hood.png` / crops on 49 coupe, 350Z, Golf: style 3 is a flat-topped body-colour slab with sharp side walls and two tiny dark slots (`slotHalf = max(1.35, maxHalf*0.16)`, `sy = maxHalf*0.40`, length `len*0.26` around `0.44–0.70`), reading as a bolted plate/sticker rather than a dome.
**Fix:** `ShapeY(s) => Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(s), 2.2)), 0.9)` (remove the flat-top linear falloff); `Relief` peak `0.25 + amp*0.94*ShapeX*ShapeY` → `0.2 + amp*0.80*ShapeX*ShapeY`; `amp = Clamp(muscle ? 0.125*f.H : Utility(f) ? 0.11*f.H : 0.10*f.H, 4.2, 6.0)`; `maxHalf` `.46 → .56` non-muscle (`.48 → .58` muscle, utility `.52`); widen extractor slots `slotHalf = Math.Max(1.6, maxHalf*0.20)`, `sy = Math.Max(slotHalf+0.7, maxHalf*0.36)`, span `sl0 = xr + len*0.30`, `sl1 = xr + len*0.56` with a 0.6-vox body-colour bezel strip around each slot instead of two hard `Deeper` boxes.
**Expected:** rounded high crown blending into hood surface with two longer bezelled extractor vents.

### 4. Hood rally scoop (style 1) still reads as a folded box / open crate on low cars
**File/function:** `csharp/src/Racer.Game/Render/CarKit.Hood.cs` — `HoodScoop` (lines 115–146).
**Evidence:** `iter2/hood.png` rows 0/3 (coupe/350Z): body-colour mound with a sharp tent-like profile and a large `Deeper` mouth box sticking out of the front face (`mouthHalf = sw*0.72`, `mouthH = (topZ-baseZ)*0.58`, box `xf-0.4..xf+0.72`), reading as a wedge/crate; on 350Z it looks like a paper envelope propped on the hood.
**Fix:** lower non-muscle/utility relief: `hs = Clamp(0.085*f.H, 2.8, Muscle(f)||Utility(f) ? 5.4 : 3.6)`; `rearRatio .55 → .42`; widen `sw = Clamp(0.40*hHalf, 5.5, 11.5)`, lengthen `len = Clamp(0.40*hl, 14, 23)`; mouth: `mouthHalf = Math.Max(2.2, sw*0.60)`, `mouthH = Math.Max(1.2, (topZ-baseZ)*0.42)`, move mouth top `mz1 = Math.Min(topZ - 1.3, mz0 + mouthH)`; replace the protruding `Deeper` box (`xf - 0.4`) with `xf - 0.05 .. xf + 0.55` and make the mouth lip a `Carbon` strip spanning `mouthHalf + 0.6`. Keep `Mouth` bar/Steel grille only if `mouthHalf >= 3.4` (already).
**Expected:** lower, wider, blended cowl scoop with a recessed dark intake instead of a boxy wedge.

### 5. Utility GT3 diffuser (rear style 3) is a bright grey plank sticking out behind small trucks (Midget II)
**File/function:** `csharp/src/Racer.Game/Render/CarKit.Rear.cs` — `RearGt3Diffuser` utility branch (lines 137–163).
**Evidence:** `iter2/rear.png` rows 7/2 (Midget/F-150) and `kit-rear.png`: utility style 3 is an all-`Steel` lofted plate `xE = X0 - 2.0 .. xT = X0 + 7.0`, top rising `4.2*t`, with height ~5.5 at exit. On Midget (short L) it reads as a vertical white/grey flap hanging off the tailgate like a step; on F-150 it's a light grey slab against dark bumper.
**Fix:** tuck it under the bumper proportionally: `xE = f.X0 - 1.0`, `xT = Math.Min(f.Wr - f.R - 1.5, f.X0 + Math.Clamp(0.05*f.L, 3.5, 6.0))`; `zLo = Math.Max(4.0, f.Tz + 0.8)`; top rise `4.2*t → Math.Clamp(0.028*f.L, 2.2, 3.6)*t`; bottom `zLo + 1.4*t → zLo + 0.9*t`; paint loft `Carbon` with a single `Steel` skid-plate underside strip (2.0 vox wide strip along centre) and keep the two outer fins `Dark`, height `Math.Min(zCap, zLo + 3.2)` / `zLo + 0.9`.
**Expected:** compact dark diffuser under the tailgate with a steel skid strip; no grey flap protruding on Midget; still visible on F-150.

### 6. Non-utility bull bar (front style 5) still shrinks to a low goalpost/tow-hook on low noses (Ford GT / 49 coupe / Golf)
**File/function:** `csharp/src/Racer.Game/Render/CarKit.Front.cs` — `FrontBullBar` non-utility branch (lines 353–403).
**Evidence:** `iter2/front.png` / crops: on Ford GT only two tiny lamp dots and a 1–2 vox sliver show; on 49 coupe/Golf it reads as a small handle hanging under the bumper, whereas on Skyline/350Z/Alfa the uprights + crossbar read better. `zTop = min(Hz - 3.0, max(zStart + 4.4, Nz + 0.38*(Hz-Nz)))` and `LowNose(f)` clamps `zTop` to `zStart + 3.3`, so low-nose cars get a sub-3.3-vox hoop; lamps/outboard pods may be culled by height checks.
**Fix:** raise the hoop: `zTop = Math.Min(f.Hz - 2.2, Math.Max(zStart + 5.6, f.Nz + 0.48*(f.Hz - f.Nz)))`; `if (LowNose(f)) zTop = Math.Max(zTop, Math.Min(f.Hz - 2.0, zStart + 4.4));`; keep `yHalf = Math.Min(f.W*0.30, f.Hw*0.56)`; change tube radius `1.12 → 1.2`; set lamp threshold `lamps = zTop + 1.6 < f.Hz - 1.2` and move `x2` outboard pod to `z2 = Math.Min(f.Hz - 1.8, midZ + 0.9)`.
**Expected:** every non-utility car shows a full rectangular hoop with crossbar and two lamp pods above the bumper lip (GT/49/Golf gain ~1.5–2.5 vox of visible silhouette).

---

## Now good — do NOT churn
- **Fit/exclusions:** 21 excluded entries all `body=="bike"` with empty slots; 1,241 dressed cars; all 18 pickups have `tt`/`rz`; F-150/Explorer/Midget pickup routing in `Spoiler.Spoiler` lands on tail top. No need to rework `car_fit.py` schema.
- **Palette + carbon colour chip:** `Carbon/Dark/Steel/CarbonHi` vs backdrop `#282c38` read cleanly; `Parts.Colors` Carbon `0x4a5160` stays visibly lighter than fixed Carbon; no colour swap changes needed.
- **CarPreview framing:** stock-body framing works (`CarPreview.cs:16`); garage shots show no car rescale between stock and parts.
- **Skirts:** utility step rails/tread pads (F-150/Midget styles 1–5) now read as rails/pads; non-utility winglets integrated at blade ends (Golf/coupe) with no intermittent strip; keep `SkirtStepped`/`SkirtWinglet`/`SkirtPods` geometry as-is.
- **Front styles 1, 2, 4 and utility style 5:** contour lip, splitter with endplates/rods, vented fascia, and utility bull bar read consistently on all 8 base rows; do not rescale again.
- **Spoiler styles 4 & 5 (non-pickup):** GT swan-neck reads on coupe/Golf/350Z/Ford GT/pickup; Active blade is now a distinct low carbon blade with body-colour endplates and centre pod; s3 sport wing on coupes/hatches reads separately from s5. Hatch roof visors/ducktails read flush on the gold hatch row (`edge-spoiler.png` row 7).
- **Hood styles 2, 4, 5:** twin vents read as bezelled slatted grilles; carbon hood reads as a wide panel with spine; gills read as a slatted panel/chevrons (keep widths/feathering as-is; only style 3 and style 1 need the shape edits above).
- **Rear non-utility + rear bar:** true rear camera works; spat lip, shark fins, vented surround and rear bar read on coupe/F-150/Midget without intersecting lamps/plate; `RearBar` useful as-is.

---

## Label / price / test / doc mismatches
1. **Doc mismatch — "any car except bikes":** `README.md:35` says parts fit "any car except bikes", but `fit.json` excludes 21 `body=="bike"` entries of which 8 are not catalog bikes (`gt4_benz0001`, `gt4_dmlr0001`, `mc3_vp_d_chingon_04`, `mc3_vp_cuevito_99`, `mc3_vp_delegance_03`, `mc3_vp_d_duc_smart_05`, `mc3_vp_kwz_cop_98`, `mc3_vp_d_lux_05`; categories `sport`/`compact`/etc.). Reword README to "any car except bikes and unsupported micro/novelty vehicles" or list them.
2. **Doc mismatch — fit schema:** `csharp/README.md:39` lists body classes `(trunk, hatch, pickup)` — omits `bike` (present in `fit.json` with empty slots) and omits the new pickup tail-top/rail fields `tt`/`rz` (`TailTop`/`RailZ`). Add both.
3. **Residual hatch routing:** `CarKit.Spoiler.cs:21,32` still gates on `f.RoofX > f.X0 + 3.5`; 5 hatch entries fail it and use `TrunkSpoiler`: `gt4_audi0015`, `gt4_ford0013`, `gt4_toyt0046`, `gt4_pgni0002`, `gt4_suzk0005`. Either lower the gate to `RoofX > X0 + 1.5` or clamp inside `HatchSpoiler` so all 256 use roof-edge paths (parent claim "all hatch bodies incl roofX<=.10L" is 251/256).
4. **Label vs geometry:** `Parts.StyleNames[0][3] = "Corner kit"` covers two unrelated builds: non-utility canards + lip vs utility corner guards + lamp pods (after #2 both at least read cleanly, but consider documenting the dual meaning in help/README or renaming to "Corner aero / guards"). `Parts.StyleNames[1][4] = "Winglet circuit"` builds a running-board hoop rail + steel tread pads on utilities (`SkirtWinglet` utility branch) — label mismatch on pickups/trucks; rename utility meaning or document. `front-game.md` still lists old "Dive planes" (research doc, not shipped UI).
5. **Price ordering note:** `StyleTier = [0,1,1.3,1.6,2.0,1.9]` makes style 5 "Active blade" cheaper than style 4 "GT swan-neck" (and only 19% over style 3); price story is intentionally non-monotonic by style index, so verify the UI doesn't imply ascending tiers. `README.md:35` "3–10% of car price" holds (3.5%–9.0% before $150 floor); `garage-try.png` $150 floor on a $4,500 Golf = 3.3%, consistent with `Math.Max(150, …)`.
6. **Tests:** not run here (per brief); parent reports 80 C# + 9 Python passing, including 1,241 × 5 non-empty/distinct/bounded and 7-car pixel-diff. Focused reruns after iter-3 changes should include: pickup spoiler styles 1/2/3 changed-pixel ≥2% from rear 3/4, corner-kit utilities/non-utilities distinct, and hatch count = 256 after gate fix.
