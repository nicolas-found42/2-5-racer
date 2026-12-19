# Rear bumper cosmetics — real-world references (research agent `rear-real`)

Access date: **2026-12-19**. Research only; no game code, meshes or fit data were modified.
Scope: rear valances, diffusers (strakes/fins, ramp angle), rear lips/spats, truck bumper bars, exhaust surrounds, vented covers; add-on parts attached to **existing** rear bumpers across tuner/hatch, coupe/muscle, exotic and pickup/off-road body types.

Corpus: `research/cosmetics-v2/images/rear-real/` — **66 validated images** (41 real-world, 25 game/3D), manifest at `manifest.json`, contact sheets `rear-real-sheet-1.png` … `rear-real-sheet-6.png` (all six viewed with the read tool).

---

## 1. Scout diagnosis — what the current generator gets wrong

All line references are to `csharp/src/Racer.Game/Render/CarKit.cs` (`Rear`, lines 204–220), `tools/car_fit.py` and `csharp/src/Racer.Core/Parts.cs`.

| # | Defect | Evidence in code / baseline sheets | Why it reads wrong |
|---|---|---|---|
| D1 | **Full-width slab that protrudes 5 voxels** | `b.Ramp(x0 - 5, x0 + 3, c - w, c + w, zb, zb + 1.5, zb + 5.5)` (`CarKit.cs:213`), solid from `zb` to `zb+5.5` across the whole tail width, 90° vertical ends. In `scout/scout-slot2.png` the four columns (stock / valance / diffuser / bar) are almost indistinguishable from the standard front-left 3/4 camera; where visible (rows 2 and 7, cols 2–4) the part is a tab poking past the tail tip. | 5 voxels ≈ 0.032·L, roughly **3×** the ~50 mm (~0.011·L, 2 voxels) real diffusers extend past the bumper (HP Academy; `revozport_diffuser_guide.jpg`). The 5.5-voxel height (≈0.12·H) is a thick painted bumper block, not a thin add-on. |
| D2 | **One scalar anchor height for every car and every y** | `zb = Math.Max(0, f.TailZ)`, `w = Math.Min(f.TailHalf + 1, f.Hw)` (`CarKit.cs:206`). `TailZ` = lowest cell in `x0..x0+3` and `TailHalf` = widest cell below 0.5·H in the same 4 columns (`car_fit.py:138–147`). Fit stats (1,249 cars): `tz` median 10, range 1–43; `tz/H` median 0.20 (p10 0.13, p90 0.30); `tw/hw` median 0.71 (sport) … 0.86 (muscle), p10 0.59–0.68. | A real bumper lower edge rises over the corners and dips/notches at exhausts and plates; a single `zb` plus a straight bar at `w` either floats away from a rounded lower corner or cuts through it. On a truck (`f150`: `tz=18`, `H=69`) the "valance" floats at z 18–23.5; on a low exotic (`tz` 4–8) it nearly touches the ground. |
| D3 | **Whole part painted body colour by default** | `Builder.Rgb` colours every face including the base ramp (`CarKit.cs:136–148, 213`); only Style 2's fins call `b.Dark(...)` (`CarKit.cs:214–219`, `Dark = 0x1c1d22` at line 15). `Parts.Colors` (`Parts.cs:59`) is `Body, Carbon 0x262830, White 0xecedf0, Red 0xd62a2a`. | In the corpus, rear add-ons are almost universally **matte/gloss black PP, satin black or carbon** against body paint (`gr86_*`, `camry_spat_*`, `civic_*`, `mustang_rear_valance_spat.jpg`, `sketchfab_car_rear_diffuser.jpg`, `ram_*`). Painted body-colour means the default "Valance" disappears against the stock bumper. |
| D4 | **"Valance" and "Diffuser" are the same mesh; fins are upright boxes** | Style 1 and Style 2 both execute the identical ramp at `CarKit.cs:213`; Style 2 only adds `foreach k in {.28,.62}` → `b.Pair(c, w*k, w*k+1.5, Box(x0-6, x0+3, ..., zb+1, zb + h*.2 + 2))` — 4 constant-height, 1.5-wide, 9-long rectangles, 2 each side, straight vertical, no rake, no taper, extending 1 voxel further than the ramp (`CarKit.cs:215–219`). | Real strakes are **raked to the diffuser ramp** (7–12°), taper in plan (flare outward toward the exit), are anchored under a tray and hang to a common exit line, and flank the exhaust/plate corridor (`revozport_diffuser_guide.jpg`, `porsche_gt3rs_apollo.jpg`, `hypercar aero.py`). Boxes read as crates at 36 voxels/m and are <1 px wide in the 33-px world car. |
| D5 | **"Bar bumper" is a floating fence, identical on exotics and pickups** | Style 3: `Box(x0-4, x0+2, c-w-1.5, c+w+1.5, zb+3, zb+8)` plus two end posts `Pair(c, w-1, w+1.5, Box(x0-4, x0+2, ..., zb, zb+10))` (`CarKit.cs:207–212`). | Truck bars in the corpus are a **plate-steel beam with corner pods wrapping forward along the bed sides**, D-ring tabs, a centre step pad and a gap for the receiver/exhaust (`ram_offroad_bumper_12.jpg`, `ram_bumper_bxg802_2.jpg`, `toyota_pickup_marlin_bumper.jpg`). On a hatch or exotic the same code renders a pointless full-width box hanging off the tail lights line. |
| D6 | **No knowledge of exhaust, plate, lamp line or wheel edge** | `car_fit.py` stores only `x0/x1/yc/hw/h/hz/dz/tz/tw/r/wr/wf/sz/sw`; no tail surface, no keep-outs. `CarKit.Compose` only de-duplicates shadow cells (`CarKit.cs:79–96`) — geometry can interpenetrate the body silently. | The full-width ramp crosses the whole exhaust/plate corridor and covers tips sitting in the lower 5 voxels. A deeper diffuser (needed for Style C below) must stop before the rear tyre: fit stats give a tail-to-tyre clearance `wr - r - x0` of **median 22.8 voxels (0.141·L)**, p10 12.5 (0.089·L), p90 28.8. A 0.10·L ramp fits, but nothing checks it. |
| D7 | **Review blind spot** | `CarPreview.cs` renders from whatever `ang` is passed; the existing `scout-slot2.png` sheet is front-left 3/4 only. `CarKit.Rear` has no silhouette/clearance assertions. | Rear defects were never visible in the baseline contact sheet. A rear-3/4 and straight-rear sheet per style/body class is mandatory before tuning recipes. |

**Summary of the toy look:** oversized painted wedge sticking straight out (D1, D3), wrong/naive anchor (D2), fins that are boxes not strakes (D4), one style reused across radically different body types (D5), and no keep-outs/validation (D6–D7).

---

## 2. Evidence table (best references; all files in `images/rear-real/`)

| File (local) | Kind | Source page | What it shows | Geometry lesson |
|---|---|---|---|---|
| `gr86_fins_closeup.png`, `gr86_angled_rear.png`, `gr86_low_angle.png`, `gr86_fitment_lines.png` | real | [superautousa GR86 V-Style diffuser](https://superautousa.com/products/2022-2026-gr86-brz-v-style-rear-bumper-shark-fin-diffuser-kit) | Gloss-black "shark fin" add-on for GR86/BRZ: two clusters of 3–4 blade fins at the lower outer corners with a thin horizontal connector blade, center gap left open around exhaust/plate; clips onto stock bumper. | Add-on fins need not be a full ramp: **two corner clusters + a 1-voxel blade** read strongly; fins are raked outward in plan and stagger in height outboard; nothing in the plate corridor. |
| `gr86_exhaust_fitment.png` | real | same page | Exhaust tip exits visibly through the gap between fin cluster and center. | Keep a clear exhaust channel; fin inner edge ≥2 voxels from tip shell. |
| `mustang_rear_valance_spat.jpg` | real | [Amazon Mustang rear valance side spat](https://www.amazon.com/2015-2019-Mustang-Ecoboost-Valance-Splitter/dp/B07JGSTCLK) | Matte-black two-piece corner "valance spats" flanking the rear valance of a grey S550 Mustang; angular wedge with a raised outer lip. | Corner-only pieces (≈0.10–0.25 of tail width each, 4–6 voxels tall) change the silhouette without touching the center. Matte black PP finish. |
| `camry_spat_apron.jpg`, `camry_spat_jv4.jpg`, `camry_spat_v3_a.jpg`, `camry_spat_v3_b.jpg` | real | [eBay Camry V3 corner spat](https://www.ebay.com/itm/203216299387), [eBay apron](https://www.ebay.com/itm/165770288882), [eBay 184575271952](https://www.ebay.com/itm/184575271952) | Gloss-black layered corner spats on white/red Camry: two stacked blades that wrap the lower bumper corner and follow its curve down to the ground line. | Corner wrap follows the bumper corner in **plan** (forward along the side by ~0.05–0.08·L); two-tier stacking (lower blade + upper fin) catches light at voxel resolution. |
| `supra_mk5_corner_spats.jpg` | real | [eBay GR Supra corner spats](https://www.ebay.com/itm/187128142077) | Carbon rear corner spats/winglets on yellow Supra (GR CF edition): two-level blade attached at the lower rear corner in front of/behind the rear wheel. | Carbon material read = dark body + slightly lighter bevel; spats sit **ahead of the wheel opening**, never over the tyre. |
| `civic_ek_hatch_rear_diffuser_ebay.jpg`, `civic_tr_rear_lip_ikon.jpg`, `civic_typer_rearlip.jpg` | real | [eBay EK hatch lip](https://www.ebay.com/itm/115437911540), [IKON TR kit](https://ikonmotorsports.com/products/fits-96-98-honda-civic-tr-front-rear-bumper-lip-sun-window-visor), [eBay Type-R lip](https://www.ebay.com/itm/147151014231) | One-piece matte-black rear lip following the curved hatch bumper bottom, wrapping both corners, with an exhaust notch on one side. Product shots show the curved plan form. | Hatch lip is a **thin curved strip along the bottom edge** (2–3 voxels tall, 1–2 thick), not a tall block; follows `bottom(y)` contour; ends taper into the rear arch. |
| `civic_96_98_addon_lip_ebay.jpg`, `civic_mugen_spats_ikon.jpg` | real | [eBay add-on lip](https://www.ebay.com/itm/261304037415), [IKON Mugen spats](https://ikonmotorsports.com/products/fits-96-98-civic-3d-mugen-front-bumper-lip-2pc-rear-bumper-lip-spats) | Long curved lip with rolled ends; 2-piece curved corner spats. | Two complementary shapes: center/whole lip vs corner spats; both hug plan curvature. |
| `speedfactory_eg_ek_diffuser.jpg`, `speedfactory_two_piece_diffuser.jpg` | real | [SpeedFactory diffuser](https://www.speedfactoryracing.net/products/speedfactory-one-piece-rear-bumper-diffuser) | Racing EG/EK hatch and red Civic hatch: black lower diffuser element integrated in the bumper, twin rectangular outlets/apertures. | Even a "diffuser" is a dark lower insert occupying only the bottom 0.15–0.2·H of the bumper, with the upper bumper left stock. |
| `porsche_992_gt3_rsc_1.jpg`, `porsche_992_gt3_rsc_2.jpg`, `porsche_992_gt3_adro.jpg`, `porsche_992_gt3_dmc_2.jpg` | real | [RSC 992 GT3 diffuser](https://www.racingsportconcepts.com/products/porsche-992-gt3-rear-diffuser-carbon-fiber), [IND ADRO](https://ind-distribution.com/products/adro-911-gt3-992-1-carbon-rear-diffuser), [DMC](https://dmc.ag/product/porsche-992-rear-bumper-and-carbon-fiber-diffuser-fits-the-oem-992-gt3-copy/) | 992 GT3 carbon diffuser: full-width lower fascia with 4 outer fins, centre plate, twin centre exhausts in dark bezels, big swan-neck wing optional. | GT3 diffuser occupies the **full lower tail width**, ~0.10–0.14·H tall at the exit, with the outer fins taller and curling up into the bumper corner; plate/exhaust interrupts the centre. |
| `porsche_gt3rs_rsi_fins.jpg` | real | [RSI C6 GT3 RS fins](https://www.rsic6.com/products/porsche-911-gt3-rs-992-rear-lower-diffuser-with-fins-in-carbon-fiber) | Yellow GT3 RS straight-rear close-up: carbon diffuser with vertical strakes flanking twin centre tips; plate sits above. | Fins are **short vertical blades** (≈3–5 voxels) hanging from the diffuser ledge, read as dark vertical bars against carbon. |
| `porsche_gt3rs_apollo.jpg` | real | [Apollo Aero 992 GT3 RS diffuser](https://flat6motorsports.com/products/apollo-aero-carbon-fiber-rear-diffuser-992-gt3-rs) | Standalone carbon diffuser product: 5 strakes + 2 full-height curved outer fences, trapezoidal plan flaring outboard, ramp surface visible. | Best single shape reference: **tray + N interior strakes + 2 side fences**, plan flares rearward, exit wider than throat; strakes taper/chamfer; outer fences taller than strakes. |
| `porsche_992_gt3_dmc_bumper.jpg` | real | [DMC 992 bumper](https://dmc.ag/product/porsche-992-rear-bumper-and-carbon-fiber-diffuser-fits-the-oem-992-gt3-copy/) | Whole replacement bumper with attached diffuser: diffuser shoulders tuck into the bumper's lower edge; trapezoid exit. | Diffuser's top edge must meet the fascia's lower cutline — in our additive world, project the tray shoulders onto the tail surface so no gap shows. |
| `porsche_992_gt3_manthey.jpg` | real | [Champion Porsche Manthey kit](https://www.champion-porsche.com/blog/porsche-911-gt3-992-2-manthey-kit/) | 992 GT3 rear corner close-up: twin centre exhausts in carbon bezels, side fin blade curving up along the bumper. | Exhaust "finishers" (bezels) matter: 1-voxel dark ring around each tip separates part from body paint. |
| `revozport_diffuser_guide.jpg` | real | [Revozport guide](https://revozport.com/blogs/main/what-does-a-rear-diffuser-do) | Light-blue street car rear annotated: "angle is within 7°–12°", "the fins (strakes)", "reasonable clearance"; 4 short fins + dual exhaust. | Consumer-facing target: **7–12° ramp**, 4 short fins, exhaust clearance; fins are 2–4 voxels tall on a street car. |
| `exhaust_closeup_dreamstime.jpg`, `exhaust_sports_diffuser_alamy.jpg`, `camry_yofeer_quad_exhaust.jpg` | real | [Dreamstime](https://www.dreamstime.com/photos-images/rear-diffuser.html), [Alamy](https://www.alamy.com/stock-photo/rear-diffuser.html), [HIREV sports Camry](https://hirevsports.com/products/2025-26-toyota-camry-yofer-quad-exhaust-system) | Exhaust tips recessed in black diffuser apertures; Camry with black lower diffuser outline + quad tips. | Contrast is **dark tray + bright tip**; the diffuser aperture is notched around the tips (tip bezel ~4–5 voxels wide/tall). |
| `bmw_5_g60_diffuser.png` | real | [Forza Performance G60 diffuser](https://forzaaa.com/products/rear-diffuser-for-bmw-5-series-g60-g68-2023) | Modern sedan full-width gloss carbon valance with integrated trapezoid exhaust finishers, 2 vertical fins per corner, centre plate notch. | Sedan variant: **low height (4–5 voxels), wide, plate notch centre, fins only at corners**; exhaust finishers are trapezoid frames. |
| `charger_sixpack_diffuser.jpg` | real | [Forza Performance Charger Sixpack diffuser](https://forzaaa.com/products/rear-diffuser-for-dodge-charger-sixpack-2025) | Flat black panel, rounded-rectangle plate cutout, 4 fins, outboard end plates rising at the corners. | Product-view plan form + flame/split layout; ends rise to wrap the quarter-panel corner. |
| `unit17_diffuser_install.jpg` | real | [Unit 17 blog](https://unit17autostyling.com/blog/what-does-a-rear-diffuser-do/) | Installed carbon diffuser from low angle: 2 visible strakes, plate, dual tips. | Shows how little protrusion is needed (~2 voxels) when the tray is conformed to the bumper face. |
| `ram_offroad_bumper_12.jpg`, `ram_offroad_bumper_4.jpg`, `ram_rear_step_bumper.jpg`, `ram_bumper_b6025s_3.jpg`, `ram_bumper_bxg802_2.jpg`, `ram_raid_bumper_lifestyle.jpg`, `ram_bumper_amazon.jpg` | real | [HookeRoad b6034](https://www.hookeroad.com/products/ram-offroad-aftermarket-rear-bumper-b6034), [b6033](https://www.hookeroad.com/products/ram-offroad-aftermarket-rear-bumper-b6033), [b6025s](https://www.hookeroad.com/products/offroad-aftermarket-rear-bumper-dodge-ram-b6025s), [bxg802](https://www.hookeroad.com/products/rear-bumper-for-dodge-ram-1500-bxg802), [Raid kit](https://ironrigs4x4.com/raid-rear-bumper-kit-suited-for-2019-ram-1500/) | Heavy black plate-steel rear bumpers on Ram 1500: straight beam with **corner pods wrapping forward** around bed corners, D-ring mounts, raised step pad, 2–4 light cutouts, receiver/exhaust gaps below, mounted on frame brackets. | Truck bar = angular plate beam (5–8 voxels tall, 2–3 thick) + 6–10-voxel forward corner pods + step pad + D-ring tabs; satin/powder-coat black; sits under tailgate with visible gap to hitch. |
| `toyota_pickup_marlin_bumper.jpg` | real | [Marlin Crawler bumper](https://www.marlincrawler.com/product/1989-95-shortbed-and-xtracab-rear-bumper/) | Older pickup: black steel plate/tube bumper with angled ends wrapping the bed corners, receiver below. | Confirms the corner-wrap + step + hitch-gap recipe on classic pickups too. |
| `sketchfab_car_rear_diffuser.jpg` | game/3D | [Sketchfab car rear diffuser](https://sketchfab.com/3d-models/car-rear-diffuser-35901c6d3f10486d855a6f785c6abd12) | Simple white 3D model: curved plate + 4–5 tapered fins, no textures. | Flat-shaded silhouette read: plate + fins alone parse as "diffuser" without any material detail. |
| `cults3d_bmw_f34_diffuser.png` | game/3D | [Cults3D F34 GT diffuser](https://cults3d.com/en/3d-model/various/bmw-f34-gt-rear-diffuser-3d-printable-stl) | Grey 3D render of a sedan bumper with a green diffuser insert covering the lower fascia, dual round exhaust cutouts, fins below. | Coverage shape: insert spans bumper bottom between corners and is cut out around exhausts. |
| `cults3d_rc_drift_diffuser.jpg`, `cults3d_speedshells_diffuser.jpg`, `cgtrader_rear_bumper_diffuser.jpg` | game/3D | [Cults3D RC drift diffuser](https://cults3d.com/en/3d-model/game/mmc-designs-rc-drift-diffuser), [Speedshells](https://cults3d.com/en/3d-model/game/rear-diffuser-speedshells), [CGTrader](https://www.cgtrader.com/free-3d-models/car/racing-car/rear-bumper-diffuser) | Low-poly/3D-print diffuser parts: flat plate with blocky strakes and upturned corner panels; very low-poly bar with oval cutouts. | Shows how coarse geometry (single-voxel stakes, flat trays, end plates) still reads at miniature scale — validates our voxel budget. |
| `nfsu1_rear_bumper_skyline.jpg` | game | [NFS Underground rear bumper catalogue](https://nfs.fandom.com/wiki/Need_for_Speed:_Underground/Customisation/Visual/Body/Rear_Bumper) | NFSU garage Skyline R34 with full lower rear bumper kit: side vent cutouts, black diffuser bottom, wrap corners. | Game-style aero bumper = complete lower fascia overlay with vents and black lower lip; clean silhouette over texture. |
| `forza_rocketbunny_350z_rear.jpg` | game | [r/ForzaHorizon](https://www.reddit.com/r/ForzaHorizon/comments/yqfevw/wheres_the_diffuser_for_rocketbunny_350z/) | FH5 vs FH4 350Z rear: FH5 has a plain smooth bumper bottom (annotated "WHERE'S DIFFUSER?"), FH4 shows a diffuser strip. | What "missing rear detail" looks like to players: smooth bumper bottom reads unfinished; even a 2-voxel dark strip fixes it. |
| `gta_buffalo_stx.jpg`, `gta_chavos_v6.jpg`, `gta_veleno_diffuser.jpg`, `gta_huracan_sterrato.png` | game | [GTA Online Buffalo](https://www.reddit.com/r/gtaonline/comments/1gwxzml/whats_your_thoughts_on_the_buffalo_stx/), [Veleno GT](https://www.reddit.com/r/gtaonline/comments/1vo9g7v/the_veleno_gt_default_rear_diffuser_is/), [GTA5-Mods Sterrato](https://www.gta5-mods.com/vehicles/lamborghini-huracan-sterrato-2023-add-on-replace-tuning-fivem-lods-template) | GTA Online sedans/muscle: restrained dark lower valances with exhaust cutouts; the Huracan Sterrato mod shows tall black corner fins + dark lower cladding. | Real-world restraint: most cars only need a **dark lower band + two corner fins**; only off-road/exotic variants get tall fins. |
| `nfs_unbound_bumper_delete.jpg`, `nfs_unbound_cutaway.jpg`, `nfs_huracan_rear_delete.jpg`, `nfs_countach_bumper_delete.png`, `nfs_unbound_skyline_rear_delete.jpg`, `nfs_unbound_cayman_exhaust.jpg`, `nfs_regera_custom.jpg` | game | [NFS Unbound bumper delete](https://www.reddit.com/r/needforspeed/comments/1djiuuu/back_bumper_delete_dirty/), [YouTube Skyline](https://www.youtube.com/watch?v=OWy0YCjMzxU), [YouTube Huracan](https://www.youtube.com/watch?v=Cz8fgI3h1wA) | NFS Heat/Unbound rear customization: bumper delete mods expose rear structure; Regera has a huge dark diffuser dominating the tail; Cayman GT4 shows exhaust focus. | Confirms rear customization is expected to change the **lower third** silhouette; exposed/oversized diffusers are the exotic idiom. |
| `forza_maxton_diffuser_1.jpg` | game | [Maxton Design × Forza Horizon 5](https://www.maxtondesign.co.uk/blog/whats-new/oct-24-maxton-design-andamp-forza-horizon-5) | Forza i30N with Maxton rear parts: hatch rear with roof spoiler and dark lower bumper corners. | Licensed real aftermarket parts in Forza are subtle, matte-black add-ons on the lower corners — matches our additive approach. |
| `beamng_covet_unpainted_bumper.png`, `beamng_scintilla_rear_bumpers.png` | game | [BeamNG Covet mod](https://www.beamng.com/threads/covet-unpainted-bumpers.15457/), [BeamNG Scintilla bumpers](https://www.beamng.com/resources/scintilla-alternate-cut-rear-bumpers.23322/) | BeamNG customization screenshots: alternate rear bumper variants shown in a tuning menu. | Game side: parts are selectable alternates per body; color/material variant (unpainted black) is a first-class choice. |

---

## 3. Corpus summary

- Folder: `research/cosmetics-v2/images/rear-real/` (66 images + `manifest.json` + 6 contact sheets).
- Counts: **real 41**, **game/3D 25**, other 0; every image ≥ 460 px on its long side (min 460, max 3840), validated with PIL, SHA-256 deduplicated. All 66 downloaded on the first pass (0 failures).
- Contact sheets (4 cols × 3 rows, 320 px tiles, all viewed):
  - `rear-real-sheet-1.png`, `rear-real-sheet-2.png`, `rear-real-sheet-3.png` — real-world product/install/close-up photos.
  - `rear-real-sheet-4.png` — late real photos + first 3D/BeamNG images.
  - `rear-real-sheet-5.png`, `rear-real-sheet-6.png` — game screenshots and 3D/STL models.
- Manifest fields: `filename, original_image_url, source_page_url, title, kind, query, width, height, format, sha256`.
- Body-type coverage in corpus: hatchbacks (Civic EK/EG, i30N, GR86/BRZ liftback), sedans (Camry, BMW G60, Charger), coupes/muscle (Mustang S550, Supra, 350Z, R34, 992 GT3/GT3 RS), exotics (992, Regera, Huracan, Countach, Veleno), pickups (Ram 1500 ×6, Toyota pickup), plus RC/STL/decorative parts.
- **Limitations (honest):**
  - Several product images are seller collages with watermarks (eBay, Amazon, Alamy, Dreamstime, Forza Performance) and include product-only halves; close-up crops are low-res, useful for shape not fine measurement.
  - Forza Maxton images 2–4 are front views (only #1 is rear 3/4); BeamNG images are menus/mods, not OEM options.
  - NFS "bumper delete" and "cutaway" images show removed bumpers, not add-on parts; used only as negative/contrast references.
  - No wind-tunnel or CFD data collected; angles come from practitioner guides. Exact corner-wrap radii and real material thickness were estimated visually and cross-checked against the 9CS parametric defaults (`9clubsport.com/shaper/rear_diffuser`).

---

## 4. What real/game rear-bumper parts actually look like (synthesis)

### 4.1 Size and conversion scale
For the median car in `fit.json` (1,249 non-bikes): **L = 160, W = 68, H = 47, wheel r = 11.5, rear overhang (x_axle − x0) = 34 voxels, tail half-width `tw` = 25, tail bottom `tz` = 10, rear deck `dz` = 38, tail-to-tyre clearance = 22.8 voxels (0.141·L)**; H/L = 0.295, W/L = 0.424. A 4.5 m car at L≈160 gives **≈1 voxel per 27 mm (≈1.06 in)** — use that to translate the corpus:

| Real dimension | As fraction of car | In our voxels (median car) |
|---|---|---|
| Rear diffuser protrusion past bumper (HP Academy: ~50 mm) | 0.011·L | **2 voxels** (current generator: 5) |
| Ramp angle 7–12° (Lang 7–10°; HP Academy 10–12°; Revozport 7°–12°; 9CS 10–12°) | — | rise 1 voxel per 5–7 voxels length (8.1–11.3°) |
| Diffuser plate length (9CS 600 mm; GT3 ~520 mm) | 0.07–0.13·L | **11–21 voxels** (cap at tail-to-tyre clearance − 2) |
| Trailing-edge height / fin height (9CS 80–90 mm; GT3 RS ~100–150 mm) | 0.07–0.12·H | **3–6 voxels** (fences 6–7) |
| Channel width / strake pitch (9CS 240 mm) | 0.20–0.25·W | **9–14 voxels** full-size; **4–6 voxels** after clamping strake count to 2–4 |
| Strake thickness (12 mm plate + carbon) | ~0.007·W | **1 voxel** (min; 2 at root if two-tone) |
| Corner spat (Civic/Mustang/Camry/Supra) | 0.05–0.09·L long × 0.09–0.14·H tall | **8–13 × 4–7 voxels**, 1 thick |
| Lip / valance strip (Type-R, EK) | 0.03–0.05·H tall | **2–3 voxels** tall, 1–2 deep |
| Exhaust finisher bezel | 0.09–0.13·W wide | **5–7 × 4–5 voxels** frame |
| Truck steel bar beam (HookeRoad/Raid) | 0.10–0.15·H tall | **6–8 voxels** tall, 2–3 deep; corner pods 6–10 voxels forward |

### 4.2 Shapes and section profiles
- **Rear lip / valance strip:** a thin horizontal band hugging the bumper's bottom edge, curved in plan to follow the bumper corners; ends taper upward into the rear wheel arch. Cross-section: 2–3 voxels tall, 1–2 deep, with a chamfered/stepped lower edge when seen from low behind.
- **Corner spats / winglets:** small wedge blades at the lower rear corners, stacked in two tiers, extending 1 voxel outboard and sweeping forward along the quarter panel. They leave the center untouched. On muscle cars the "spat" widens into a satin-black full-width valance with a plate notch.
- **Diffuser (street / GT3 / Time Attack):** a trapezoidal tray that starts under the floor/bumper (throat, narrower, higher) and ramps up 7–12° toward the tail, flaring outward in plan (e.g. 9CS default 900→1200 mm = +33%; hypercar `DF_OUT` 734→792 mm) with a 1–3° rear kick. Vertical strakes hang from the ceiling and get deeper toward the exit (9CS: 40 mm front → 90 mm rear; hypercar: 5 strakes + 2 fences, strake lower edge lifted inboard so the exit reads as a shallow arch; F1 floor code: strakes yawed with the flare, cambered, thickness tapering 0.058→0.042, with a small 15 mm gurney lip at the trailing edge).
- **Shark-fin add-on (GR86 V-style):** 3–4 short blades per side under the bumper corners connected by a thin horizontal blade; gloss black; sits below the bumper skin with tips peeking past the tail by 1–2 voxels.
- **Vented surround / exhaust valance:** dark insert panel covering the lower bumper band, with louvred slats or mesh blocks flanking the plate recess and trapezoid/octagon bezels around exhaust tips.
- **Truck bar:** angular steel beam lofted along the plan contour, with corner pods turned forward, stepped top, raised rubber step pad, D-ring tabs, round/square light pockets, and open centre for the hitch/exhaust; matte powder-coat black.

### 4.3 Mount points and gaps
- Mounted on the **stock bumper skin** along its lower band (z from tail bottom to ≈ tail bottom + 0.14·H, i.e. 4–7 voxels), below the tail lamps (deck − tz median 28 voxels gives ample room: lamp line can be approximated at `tz + 0.30·H` or `dz − 0.20·H`).
- Real add-ons sit **proud by 1–3 voxels**, never 5. They wrap around the corner in plan rather than ending in a vertical cut plane.
- Exhaust tips and plates are kept visible: either a center gap (spats, twin-cluster fins), a plate notch (BMW/Charger), or bezels (GT3/Camry). Diffuser trays never hang below **2 voxels above ground** (≈5 cm; Revozport "reasonable clearance").
- Truck bars clear the rear tyre (bar plane behind `x0`, corner pods stop at or ahead of the bed corner line, outside the tyre arc) and leave a 1–2 voxel gap to the hitch receiver.

### 4.4 Materials, finishes, colour blocking
- **Matte/satin black PP (≈0x1c1d22)** for lips, spats, valances, vented inserts and steel bars (powder coat ≈0x22252a with a slightly lighter top bevel).
- **Gloss black / carbon (≈0x262830)** for shark fins, GT diffusers and exotic/GT3 parts; carbon reads via alternating light/dark bevel faces since we have no textures.
- **Near-black vents (≈0x0f1013)** behind louvres/mesh to sell openings; **chrome/silver accent (≈0x9aa0a8)** for exhaust finishers and D-rings.
- **Body colour** survives only on the upper 10–25% of the part (e.g. the lip top edge, muscle valance top brow) — the rear add-on is a dark two-tone bottom, not a repaint of the bumper.
- Dominant read at 33-px world length: a **dark band along the tail bottom** + **1–3 chunky vertical or angled ticks** + optionally **bright exhaust ticks**. Any feature smaller than 1 voxel or lower contrast than Dark-vs-body vanishes.

### 4.5 Body-type adaptation observed
- **Hatchback (Civic EK, i30N):** short wrap lip, small 2-piece spats, short shark fins, compact diffuser with 2 strakes; exhaust usually single side → notch on that side.
- **Sedan / coupe (Camry, BMW G60, Mustang, Charger, Supra):** corner spats + full-width low valance with plate notch and exhaust bezels; 2 corner fins + 4 small strakes; muscle uses wider satin valance (tw/hw ≈ 0.86) and flat tray.
- **Exotic (992, Huracan):** deepest tray and tallest fins/fences, twin centre exhaust channel between strake pairs, plate centered above, carbon palette, plate sits between the tips.
- **Pickup / off-road (Ram 1500, Toyota pickup):** heavy steel bar with forward corner pods, step pad, D-rings, light pockets, hitch gap; "diffuser" reduced to a skid/step plate or dropped; high tail bottom (`tz` 14–18) needs the bar anchored higher, not at ground-hugging height.
- **Games:** NFSU full lower bumper overlays; Forza/Maxton matte add-ons; GTA restrained dark lower bands; NFS bumper deletes show exposed structure. The consistent player expectation: **each style must visibly change the rear silhouette from a rear 3/4 view**, and subtle stock-style trim is acceptable only as the lowest tier.

### 4.6 Common cheap/ricey mistakes to avoid
- Painted body-colour full-width slab with no exhaust/plate relief (current generator).
- Uniform comb of identical full-height fins or upright boxes; >5 strakes; fins floating above/below the tray.
- Huge rear protrusion (5+ voxels) or fins wider than the bumper corner that "hover" off the tapered tail.
- Dark "diffuser" that is actually a solid block up to bumper-top height, hiding exhaust tips and lights.
- Square vertical end posts / fence bars on cars that are not trucks.
- Unreadable features: 1-voxel fins, sub-voxel lips, 1-colour parts, or chrome overload (accent only on finishers/D-rings).
- Applying truck steel geometry unchanged to low exotics/hatches; applying low diffusers to high-clearance trucks without adapting height.

---

## 5. Awesome lists + GitHub repositories traversed

### 5.1 Awesome lists (4 traversed)
| List | URL | What I read | Licence (if checked) | Reusable idea extracted |
|---|---|---|---|---|
| Marcin214/awesome-automotive | https://github.com/Marcin214/awesome-automotive | README sections (438 lines): OS/RTOS, AUTOSAR, ASPICE, diagnostics, security, etc. | No LICENSE file at `master/LICENSE` (checked, 404); badge only | **Not useful for geometry** — it is automotive software/embedded engineering. Useful only as a caution: "automotive" lists often exclude styling/body kits. |
| agmmnn/awesome-blender | https://github.com/agmmnn/awesome-blender | README (1,160 lines): hard-surface add-ons (ND, HardOps/Boxcutter, Bool Tool), auto-mirror, Rigacar, geometry-node packs, free car models link (Wire Wheels Club). | No LICENSE file at `main/LICENSE` (404); individual repos carry their own licences | Hard-surface workflow patterns we should mirror in code: **mirror-symmetric construction (`Pair`), non-destructive boolean/bevel stacks, parametric modifiers recalled by parameter** (ND), and the existence of a "Rigacar" car-specific Blender tool. |
| justimyhxu/awesome-3D-generation | https://github.com/justimyhxu/awesome-3D-generation | README (298 lines): 3D diffusion/generation papers (Point-E/DreamFusion-era shape generation). | No LICENSE file at `main/LICENSE` (404) | Confirms generative 3D research is avatar/object-scale and not a drop-in for parametric car parts; our deterministic profile-loft approach is the right level. |
| cadquery/awesome-cadquery | https://github.com/cadquery/awesome-cadquery | README (81 lines): CAD libraries, viewers, Build123d/CadQuery/OCP tooling, BlendQuery, ocp-action CI rendering. | **CC0 1.0** (`master/LICENSE` read) | Confirms the "part from measured parameters" CAD pattern (build123d/CadQuery), CI render-and-inspect (`ocp-action`) — analogous to our contact-sheet plus fit validation pipeline. |

Additional discovery: `MengTo/Skills` (`model-procedural-3d-cars` skill) and `Glavin001/rubble` PR #104 (`vehicle-gen`) were found via Firecrawl developer search and read (see table).

### 5.2 Repositories inspected (7)
| Repo | How found | What I read | Licence (checked) | Concrete geometry / parameter / pipeline ideas |
|---|---|---|---|---|
| **earthtojake/text-to-cad** (29k★) | Firecrawl `categories:["developer"]` search | `models/f1/src/lib/floor.py` (887 lines, full diffuser/strake/gurney code), `models/hypercar/src/lib/aero.py` (605 lines, `_diffuser`, strakes, tray), `models/f1/src/diffuser.py`; repo tree | **MIT** (GitHub API `license.spdx_id`) | **Gold mine.** Hypercar diffuser: ramp ceiling rises **200 → 406 mm over 520 mm** (~21° ceiling, exit tray at 176–204 mm), plan flares **734 → 792 mm** half-width (+8%), shoulders tuck in above fence line so the exit is a **trapezoid**, 7 fins = **5 strakes + 2 side fences**, strake half-thickness 12 mm, fins at y = 0, ±238, ±478 mm with inboard lower edges lifted (+24, +13, 0, 0 mm) so the exit is a shallow arch; strakes rake up 84 mm toward the throat. F1 floor: 3 strakes per side at tunnel fractions **0.10/0.40/0.72**, yawed with the flare (`yaw*(1+0.18d)`), tilt raked to the ramp, chord tapered to 0.74 at exit, thickness 0.058→0.042, camber 0.028–0.044, and a **13 mm gurney lip** across the trailing edge. Lesson: parameterize strakes by **fractional span positions + exit heights**, project to plan flare, and tuck shoulders to avoid a box. |
| **fpagerie/cargen** | Previous cosmetics research + related GitHub | README (master), `CarGen/car_generation.py`, `LICENSE`; tarball inspected (`CarGen/cars_dimensions.py`, `gui.py`) | **GPL-3.0** (LICENSE read) | Parametric car mesh from ~14 dimensions (L/W/H, wheelbase, front overhang, wheel radius/width, grille height, hood/windshield/roof/trunk angles) plus **one-axis curve functions (-1..+1 normalised)** applied per zone (grille, hood, roof, trunk, **rear**, side, underbody). Directly supports our "add rear curve to a boxy base" idea for tail plan/height contours and shows predicates for presets (C6, Mustang 69, F430). |
| **digicreatures/rigacar** | agmmnn/awesome-blender (:267) | README (master) | **GPL-3.0** (LICENSE read; list tag `gpl`) | Car-specific auto-rig generator from standard car meshes: builds bone chains per wheel/axle from mesh geometry; idea for us is the **landmark-based auto-fit** pattern (detect axles/body landmarks from the mesh, then generate). Not geometry for bumpers. |
| **hugemenace/nd** | agmmnn/awesome-blender (:161) | README (main) | Custom **GPL-style** licence header (LICENSE read; list tag `gpl`) | Non-destructive modelling toolkit: interactive modifier stacks (boolean, bevel, extrusion, replicate) with recallable parameters. Our equivalent: every part = parameters (ramp angle, flare, height, inset) so garage/style tuning and tests stay deterministic. |
| **Sectah/3D-Procedural-Car-Mesh-Generation** | Firecrawl developer search | README (master) | No LICENSE file found at `master/LICENSE` (404) | Procedural variation across **3 base car models** driven by user range inputs + **seed system**; separate meshes for body, wheels, windows. Supports "few base templates × body-type seed" over per-car modelling; also confirms body/wheel separation for clean collision checks. |
| **MengTo/Skills** — `model-procedural-3d-cars` | Firecrawl developer search | `agent-skills/game-development/model-procedural-3d-cars/SKILL.md` | **MIT** (LICENSE read) | Hard-point-driven car modelling: per-body rows of **normalised longitudinal station, actual half-width, centre deck height, shoulder height, lower edge**; wheel arches cut from the uncut side stamping; adjacent panels share a surface definition split on real closures; rear read must separate lit element, lens border, hatch gap and bumper in geometry. This is exactly the station/half-width data structure we should add for the tail (`plan(x)`, `bottom(y)`, `tail_x(y,z)`). |
| **Glavin001/rubble PR #104** (`vehicle-gen`) | Firecrawl developer search | PR body (title/description) | No LICENSE file at `main/LICENSE` (404) | Part-based Blender vehicle generator: design variants via `derive()` overriding only differences (sedan → wagon/4x4/police), named panels/parts, photo-matching validation (side-by-side + outline overlay from solved camera). Supports **variant-override** design for body-type adaptation and visual overlay QA. |

Also seen but not deeply read: `cadquery/awesome-cadquery` entries (BlendQuery, ocp-action CI), `wirewheelsclub.com` free car models (linked from awesome-blender), `9clubsport.com/shaper/rear_diffuser` (parametric diffuser builder, web tool, not GitHub).

---

## 6. Five concrete style recipes for 2-5 Racer

Design rules common to all five:
- **Additive overlays only**, constructed as flat-shaded quad/ramp/wedge triangles in the existing `Builder` vertex layout (13 floats/vertex, one RGB per face) and registered in `Boxes` for shadow cells; target **≤ 120 boxes/triangles-pairs per rear style** so 1,249-car composition stays cheap.
- **Conform to measured tail surface**: every vertex at the back of a part is placed at `x = Xtail(y,z) − offset` where `Xtail(y,z)` is the rear-most body x at that (y,z) (new fit field; see §7), with `offset` 1–2 voxels outward, plus 1-voxel embed on the inboard rim so no gap shows. Vertical placement anchors to `bottom(y)` (per-lateral bottom edge), not scalar `tz`.
- **Global clamps** (medians for orientation; computed from fit): keep `x ≥ x0 − 3` (≤0.02·L, never more than pad 10), `z ≥ 1` for street / `≥ 2` for diffusers and lips, `z ≤ min(dz − 2, tz + 0.32·H)` unless style says otherwise so tail lamps are never covered, `|y − yc| ≤ tw + 2 ≤ hw + 2`. Rear tyre keep-out: every point at `y` inside the tyre width must satisfy `x ≤ wr − r − 2`.
- **Palette tokens:** `BODY` = car paint; `DARK` = 0x1c1d22 (existing `CarKit.Dark`); `CARBON` = 0x262830; `STEEL` = 0x2a2d32; `VENT` = 0x0f1013; `ACCENT` = 0x9aa0a8 (chrome/silver). Selected colours map: Body → BODY skin only (structural trim stays DARK/CARBON); Carbon → CARBON skin; White/Red → accent/brow strips only, never the whole undertray. 70–100% of every rear style's visible area is DARK/CARBON.
- **Voxel minimums:** any silhouette feature ≥ 2 voxels in at least two axes; fins 1 voxel thick minimum (2 if style permits); bevels/chamfers are 1-voxel steps; no sub-voxel geometry.

### Style 1 — **Spat Lip** (matte-black rear lip + stacked corner spats / muscle valance)
- **Exemplars:** `civic_ek_hatch_rear_diffuser_ebay.jpg`, `civic_typer_rearlip.jpg`, `camry_spat_v3_a.jpg`, `camry_spat_jv4.jpg`, `mustang_rear_valance_spat.jpg`, `supra_mk5_corner_spats.jpg`, `forza_rocketbunny_350z_rear.jpg` (negative), `nfsu1_rear_bumper_skyline.jpg` (game).
- **Construction:**
  1. Sample `bottom(y)` at 9 stations across `y ∈ yc ± 0.80·tw`. Lip = swept quad strip along those stations, top `z_top(y) = bottom(y) + 2` (max 3), bottom `z_bot(y) = max(1, bottom(y) − 1)`, depth 1 voxel at `Xtail(y, z_mid) − 1`, top face chamfered inward 1 voxel (a second quad strip) so the highlight line reads. Skip any station whose `bottom` lies inside an exhaust/plate keep-out; open a **notch of at least 0.30·W** centred on the keep-out when present (two side pieces).
  2. Corner spats (pair, mirrored via `Pair`): footprint statically projected onto the plan contour `plan(x)` from `x = x0 + 0.02·L` forward to `x = x0 + 0.085·L` (8–13 voxels), lateral `y = ±(0.84·tw … tw + 1)`. Build as two stacked blades: lower blade `z = z_bot … z_bot + 2` flush to plan contour, upper blade `z = z_bot + 3 … z_bot + 5` offset 1 voxel further outboard at the rear and tapering forward (both outer edge and height shrink by 1 voxel over the last third) so it ends in a wedge, not a box. Each blade 1 voxel thick with a 45° top bevel removed strip.
  3. Exhaust finisher (optional, only if an exhaust tip box is detected): 1-voxel-deep `ACCENT`/`DARK` rectangular ring around the tip footprint (`tip ± 1 voxel`).
- **Proportions:** lip height `0.045–0.065·H` (2–3 voxels); lip depth 1–2; spat length `0.05–0.085·L` (8–13), height `0.09–0.13·H` (4–6), outboard offset 1; notch width ≥ 0.30·W; total protrusion beyond `x0` ≤ 2 voxels.
- **Palette:** lip/spats `DARK` 100%; `CARBON` when colour = Carbon; `ACCENT` ring only. Muscle variant: top lip band 1 voxel `BODY`/chrome-free.
- **Body-type variants:**
  - *Hatch:* standard lip + compact 2-voxel-tall upper blade, full wrap (longer forward taper 0.10·L on side).
  - *Sedan / coupe:* lip + 4-voxel upper blade, 2-voxel height step at corners.
  - *Muscle:* replace center lip with a **satin-black full-width valance** band 3–4 voxels tall spanning `±0.88·tw`, with a 1-voxel `BODY` brow along the top and a rectangular plate notch (`0.30·W × 3` voxels); corner spats become 5-voxel-tall wedge fins. (Current `Parts.StyleNames` has 3 aftermarket slots; new five-style list should carry this as style 1.)
  - *Exotic:* lip only (skip upper spat blade); `CARBON`; height 2 voxels; add small vertical corner tick 3 voxels tall at ±0.86·tw.
  - *Truck:* no lip; instead a 1-voxel-thick `STEEL` bumper-lip strip along `bottom(y)` between corner pods; skip if `bottom` variance > 4 voxels.

### Style 2 — **Shark-Fin Diffuser** (corner fin clusters + connector blade; GR86/Supra street tuner)
- **Exemplars:** `gr86_fins_closeup.png`, `gr86_angled_rear.png`, `gr86_low_angle.png`, `gr86_exhaust_fitment.png`, `supra_mk5_corner_spats.jpg`, `cults3d_speedshells_diffuser.jpg` (blocky construction), `gta_buffalo_stx.jpg` (restraint).
- **Construction:**
  1. **Two fin clusters** mirrored about `yc`: cluster center `y_c = 0.52·tw`; for `i = 0..2` fins at `y_i = ±(0.34 + 0.16·i)·tw` (3 per side; pitch ≈ 4–5 voxels for median `tw=25`). Each fin is a planar wedge of 1-voxel thickness: plan yaw 12–18° outward (trailing edge further outboard), length `x` from `x0 − 2` (exit) back to `x0 + 4 + i` (leading edge), bottom edge descending from `z = z_b + 2` at the inboard/short fin to `z_b` at the outboard fin (stagger heights 3, 4, 5 voxels), top edge anchored to `z_b + 0.10·H` and merged into the bumper face; the leading edge is clipped into the body so there is no floating rear corner. Build each fin as one sheared quad prism (6 faces, flat normals).
  2. **Connector blade:** 1-voxel-thick horizontal strip at `z = z_b … z_b + 1` running from `|y − yc| = 0.26·tw` to `0.82·tw`, projected onto `Xtail(y, z_b)` with 2-voxel rearward offset (≤2 voxels past `x0`), with a 1-voxel top chamfer. It ties fins together and gives the "black band" read at 33 px.
  3. `z_b = max(2, bottom(y_c) − 2)`; if a keep-out (exhaust) intersects a fin's plan span, shift the cluster outward by one pitch or drop the fin; never place a fin within 2 voxels of a tip box.
- **Proportions:** fin height at exit `0.085–0.13·H` (4–6 voxels); fin length `0.04–0.06·L` (6–9 voxels); fin pitch 0.13–0.17·tw (≥4 voxels); blade height 2–3 voxels; cluster span `0.30–0.78·tw`; centre gap ≥ 0.25·W; protrusion past `x0`: 2 voxels.
- **Palette:** fins + blade `DARK` gloss-black PP or `CARBON`; optional `BODY` on club/street variant for blade top face (1 voxel strip) so the part ties to paint; `ACCENT` only if exhaust bezel present.
- **Body-type variants:**
  - *Hatch:* 2 fins per side (pitch 5 voxels), length 6, blade 2 tall; compact.
  - *Sedan/coupe:* 3 fins/side as above.
  - *Muscle:* 4 fins/side slightly wider cluster (`0.30–0.84·tw`), blade 3 tall, plus 1-voxel `BODY` pinstripe on blade top.
  - *Exotic:* 2 fins/side **taller** (6–7 voxels) at the outer corners only (`0.56`, `0.76·tw`), blade `CARBON`, no body strip.
  - *Truck:* clusters mounted under bumper ends at `±0.72·tw` (2 fins/side, 4–5 voxels), blade shortened to outer thirds, `STEEL`/`DARK`; no centre blade.

### Style 3 — **GT3 Ramp Diffuser** (lofted tray + raked strakes + outer fences / Time Attack)
- **Exemplars:** `porsche_gt3rs_apollo.jpg` (5 strakes + 2 fences), `porsche_gt3rs_rsi_fins.jpg`, `porsche_992_gt3_dmc_bumper.jpg`, `porsche_992_gt3_rsc_1.jpg`, `porsche_992_gt3_adro.jpg`, `cults3d_bmw_f34_diffuser.png`, `unit17_diffuser_install.jpg`, `revozport_diffuser_guide.jpg` (7–12°), `sketchfab_car_rear_diffuser.jpg`, `nfs_regera_custom.jpg` (game scale).
- **Construction (per-y lofts, all flat quads):**
  1. **Tray envelope:** choose throat `x_t = min(x0 + 0.10·L, wr − r − 2)` (must be `≥ x0 + 6`; else shorten), exit `x_e = x0 − 2`; length `ℓ = x_t − x_e` (typically 10–16 voxels median). Ramp rise `Δz = max(2, round(tan(9°)·ℓ))` (≈1 voxel per 6.3); tray ceiling from `z_ceiling(x_t) = z_t = max(3, bottom(yc) − 2)` at throat to `z_t + Δz + 1` at exit; tray surface 1 voxel thick (top + bottom skins, so it has visible thickness from below). Plan half-width at throat `0.74·tw_t` flaring linearly to `0.94·tw` at exit (0.78→0.94 for wide cars), with shoulders (outer 15% of half-width) **tucked down 1 voxel** above the fence line to form a trapezoid exit (hypercar trick). Exit corners chamfered 1 voxel in plan.
  2. **Strakes:** interior count `n = 2` if `tw < 22` or L<140, `3` if `tw 22–28`, `4` if `tw > 28` (max 5 with fences only for W>72), placed by **fractional channel positions** across the tray width (`(k+0.5)/(n+1)` of tray width, k=0..n−1) then snapped to avoid keep-outs (plate corridor |y−yc| < 0.22·W is always a channel, i.e. strakes never in plate zone; shift the adjacent strake 2 voxels outward). Each strake: 1-voxel-thick vertical shear prism, trailing edge at `x = x_e`, leading edge at `x = x_t + (1+i%2)` (stagger by 1 voxel), plan yaw = tray flare angle (±5–10°), top edge on tray underside, bottom edge on a common lower line that rises with the ramp but **less** than the ceiling: strake depth grows from 2 voxels at throat to **4–6 voxels at exit** (`0.09–0.13·H`), lower edge lifted +1 voxel on inboard strakes so the exit reads as an arch (hypercar STRAKE_Y lift). Root 2 voxels wide for 2 voxels ahead then 1.
  3. **Outer fences (2):** at tray outer edges, 1-voxel thick, top edge extending **1–2 voxels above the tray** to wrap into the bumper corner, depth `strake exit + 1` (6–7 voxels), trailing edge chamfered 1 voxel at the bottom corner (45° kick).
  4. **Gurney / trailing lip:** 1-voxel-tall × 1-voxel-thick lip (15 mm real → 1 voxel) along the exit edge between fences, `VENT`/`DARK`, except across the exhaust channel.
  5. **Exhaust finishers:** for centre exhausts, two adjacent 5×4-voxel `ACCENT`/`DARK` trapezoid frames around tip footprints on the tray exit face; for side exhausts, notch the tray edge 2 voxels deep around the tip.
- **Proportions:** ramp angle 8–10° (Δz/ℓ = 0.14–0.18, quantised so Δz ≥ 1 and ≤ 3); length `0.06–0.10·L` (8–16 voxels, always ≤ tail-to-tyre clearance − 2); exit width `0.88–1.0×` tail width; strake exit depth `0.09–0.13·H` (4–6); fin thickness 1; pitch 4–7 voxels; fences +1–2 taller; protrusion 2 voxels; lowest point `z ≥ 2`.
- **Palette:** tray `DARK` 0x1c1d22 (or `CARBON` 0x262830 when colour = Carbon / exotic); strake sides `DARK`, strake top edge faces `CARBON`/slightly lighter for carbon read; fences `DARK`; gurney `VENT`; finishers `ACCENT`. Never body colour on the tray unless style colour is explicitly Body (then only the shoulder/top skin, strakes stay dark).
- **Body-type variants:**
  - *Hatch:* `ℓ ≈ 0.06·L` (9 voxels), 2 strakes, fences 4 tall, exit arch low (3).
  - *Sedan/coupe:* `ℓ ≈ 0.08·L` (12–13), 3 strakes, fences 5–6.
  - *Muscle:* wider flat tray 0.10·L, 4 strakes split 2+2 around dual exhaust/plate, minimal rise (6–7°) because of high `tz`, `DARK` satin.
  - *Exotic:* deepest: `ℓ = min(0.10·L, clearance−2)`, 4 strakes + 2 fences, centre channel between the two innermost strakes for twin tips, tray shoulder tuck 1 voxel, `CARBON`.
  - *Truck:* **skid-plate variant**: no low tray; angled plate between `x0−2` and `x0+6` with 25–30° rise toward the tail, 2 outer fins 5 voxels deep, `DARK`/`STEEL`, mounted at `bottom(yc)+1…+6`, never below `z=4`.

### Style 4 — **Vented Exhaust Surround** (slatted/mesh insert panel + finishers)
- **Exemplars:** `bmw_5_g60_diffuser.png` (finisher frames), `camry_yofeer_quad_exhaust.jpg`, `charge_sixpack_diffuser.jpg` (plate notch), `exhaust_closeup_dreamstime.jpg`, `exhaust_sports_diffuser_alamy.jpg`, `gta_chavos_v6.jpg` (restraint), `speedfactory_two_piece_diffuser.jpg` (twin rectangular apertures).
- **Construction:**
  1. **Panels:** two mirrored flank panels from `|y − yc| = 0.20·W` to `0.86·tw` (leave a centre plate zone `0.40·W` wide open), vertically from `z_lo = max(2, bottom(y) − 1)` to `z_hi = z_lo + 5` (4–6 voxels; clamp to `tz + 0.30·H`). Each panel is a 1-voxel-thick skin projected onto `Xtail(y,z) − 1` at 4–5 y stations and 2–3 z rows, so it curves around the tail in plan and follows the bumper face; at the outer end it wraps forward along the side contour by `0.04–0.06·L` (6–10 voxels), tapering from 5 tall to 2 tall.
  2. **Vents:** within each panel, alternate 1-voxel `VENT` recessed strips (offset 0 inward, 1 voxel behind the panel face) and 1-voxel `DARK` slats horizontally (2–3 rows), or for a mesh look a 2-voxel checker pattern (`DARK`/`VENT`) in a 4×4 block per flank. Because everything is flat-shaded quads, the contrast `DARK` vs `VENT` does the "hole" work.
  3. **Exhaust finishers:** around each detected exhaust tip (or default side-exhaust positions at `±0.56·tw`, z = `bottom + 0.08·H` if none detected): a 1-voxel-thick frame 7–8 voxels wide × 5 tall around a `VENT`-dark interior; outer chamfer 1 voxel on the top corners (octagon/trapezoid). On centre-exhaust variants, one wide 12-voxel frame with a centre divider (twin tips).
  4. **Upper brow:** a 1-voxel `BODY` (or `CARBON`) strip along the panel top edge, stepping up 1 voxel at the corners to follow the bumper crease.
- **Proportions:** panel height 0.10–0.14·H (4–6 voxels); flank width each side 0.32–0.36·W; plate zone ≥ 0.36·W; panel thickness 1 v, recess 1 v; finisher interior ≥ 5×3 voxels; protrusion 1–2 voxels; wrap forward 0.04–0.06·L.
- **Palette:** panel `DARK` (satin black) or `CARBON` on exotic; vents `VENT`; slats `STEEL`/`DARK`; finishers `ACCENT` (chrome) or `CARBON`; brow `BODY`/`CARBON` (only colour variant that tints with paint).
- **Body-type variants:**
  - *Tuner hatch/sedan:* large mesh flanks + two round finishers; accent finishers chrome.
  - *Coupe / sport:* slat pattern (2 rows), finisher frames `DARK` on dark, subtle `BODY` brow.
  - *Muscle:* full-width satin valance panel with plate notch + twin rectangular cutouts, 2 vertical `ACCENT`/`DARK` fins per side (no mesh).
  - *Exotic:* `CARBON` panel, hex-like 2-voxel checker vents, one wide centre twin-tip frame with divider, no body brow.
  - *Truck:* replace flank vents with twin tow-hook/step bezel panels flanking the centre step recess (4 voxels tall, `STEEL` body, `VENT` recess, `ACCENT` D-ring or reflector squares).

### Style 5 — **Rear Bar / Bumper Guard** (truck steel bar; street guard variant)
- **Exemplars:** `ram_offroad_bumper_12.jpg`, `ram_offroad_bumper_4.jpg`, `ram_rear_step_bumper.jpg`, `ram_bumper_bxg802_2.jpg`, `ram_bumper_b6025s_3.jpg`, `ram_raid_bumper_lifestyle.jpg`, `ram_bumper_amazon.jpg`, `toyota_pickup_marlin_bumper.jpg` (real); `nfs_unbound_skyline_rear_delete.jpg` (negative: bare structure); `beamng_scintilla_rear_bumpers.png` (game alternates).
- **Construction (truck / pickup variant — primary):**
  1. **Beam:** loft a closed 4-sided section along 5–7 plan stations following `plan(x)` + `Xtail(y,z)`: centre at `(yc, x0 − 2)`, outboard stations at `±0.50·tw`, `±0.82·tw`, ends at `±(tw + 1)` wrapping forward to `x = x0 + 0.055·L` (6–10 voxels on trucks) with the outer 2 stations pulled inboard 1 voxel (corner pod). Section: 3 voxels deep (x) × 6 tall (z), from `z_lo = bottom(y) + 1` (trucks: ≈15–19) to `z_hi = z_lo + 6`; chamfer bottom-inner and top-outer edges by removing a 1-voxel strip → octagonal-ish read. For `tw` very small (< 22), collapse to 2 deep.
  2. **Corner pods:** at the two ends the section grows to 4 deep × 7 tall for 4 voxels, then steps down to 2×4 for the remaining forward wrap; a 1-voxel-wide recess line (VENT) separates pod from beam.
  3. **Details (all `ACCENT` or `STEEL`/`VENT`):** two D-ring tabs (`ACCENT`, 2 wide × 1 thick × 2 tall standing on top face at `±0.44·tw`); one step pad (`STEEL`/rubber `DARK`, 1 voxel raised, `0.26·W × 3` voxels) centred on the top face; two light pockets (`VENT` 2×2 with `ACCENT` 1-voxel frame) near `±0.62·tw` when `H ≥ 54`; centre bottom notch 4 voxels wide × 2 tall for hitch/exhaust keep-out (skip if no keep-out, but always leave `z ≥ bottom + 1` gap under bar); two mounting tabs rising 2–3 voxels into the body at `±0.35·tw` (embedded, hidden by the beam).
- **Construction (street guard variant — hatch/sedan/coupe/muscle/exotic):**
  - Two vertical risers (1 voxel thick in x, 2 wide in y, height 4–5 voxels) at `y = ±0.36·tw`, anchored into the bumper face at `Xtail(y,z) + 1` and projecting to `Xtail − 1`; a horizontal bar section 2 deep × 2 tall spanning `±0.72·tw`, chamfered 1 voxel at its ends and bottom corners, centred at `z = bottom(y) + 2…+4`; optional 2 short vertical cornerettes (1×1×3) at ±0.66·tw rising above the bar. `DARK` (or `CARBON` for exotic/muscle). Never spans the exhaust keep-out zone without a notch (notch width = exhaust box width + 2 voxels).
- **Proportions:** beam 0.09–0.13·H tall (5–7 voxels), 2–3 deep, width `tw+1..tw+2`; pods forward `0.04–0.06·L`; step pad 0.24–0.28·W; D-ring tabs 1–2 voxels; protrusion 2–3 voxels past `x0`; ground clearance ≥ 4 voxels for trucks, ≥ 2 street.
- **Palette:** `DARK` powder-coat beam (lighter `STEEL` top bevel face), `STEEL` step pad, `ACCENT` D-rings/light frames, `VENT` pockets; street variant `DARK` or `CARBON`; selected Body colour only on optional 1-voxel top-edge strip (not advised).
- **Body-type variants:** *pickup/off-road (truck)* as primary above; *muscle* street variant becomes a slim satin-black "drag bar" (2 risers + 2-tall bar, 0.78·tw span); *hatch/sedan* compact guard bar (risers 4 tall, bar 2 tall, ends at ±0.68·tw); *exotic* `CARBON` single-blade track bar 1 voxel thinner with angled risers swept back 15°; *truck with high `tz`* keep `z_lo = bottom(y)+1`.

---

## 7. Fitting algorithm requirements (`fit.json` / `car_fit.py` / C#)

### 7.1 New per-car measurements (all measured from `data/cars/*.bin` CAR3 cells / vertices; keep JSON compact)
Current `car_fit.py` derives everything from a single tail band `x0..x0+3` (`car_fit.py:138–147`). Needed additions (illustrative compact keys):

| Key | Definition | Size / budget | Used by |
|---|---|---|---|
| `tailx` (string of nibbles or base64) | Rear-most solid cell x per cell of a grid over the lower tail: 9 lateral bins across `yc ± hw` × 6 z bins from `max(0,tz−3)` to `tz+0.36·H`, quantised in voxels. Gives `Xtail(y,z)` for projection. | 54 values (~54–108 B) → ~135 KB for 1,249 cars | All styles (surface conforming) |
| `bottom` | 9 values: lowest body z in each lateral bin across `yc ± (tw+2)` (over last `0.04·L`); captures corner rise and exhaust/valance notches. | 9 B | Lip/spats, diffuser floor, anchors |
| `plan` | 6 stations over `x0 .. x0 + 0.14·L`: body half-width at bumper band (`z ∈ [tz, tz+0.25·H]`) and at low band (`z < tz+0.10·H`). Gives `<x = f(|y-yc|)` and flare/corner-wrap curve. | 12 half-values | Corner spats, truck pods, diffuser flare |
| `keep` | Up to 3–4 boxes `(x0,y0,y1,z0,z1)` for keep-outs: (a) exhaust tips = connected components of cells protruding rearward ≥2 voxels of neighbours in the lower band, plus their bbox grown 1–2 voxels; (b) plate zone = fixed central rule (|y-yc| < 0.20·W, z ∈ [tz, tz+0.16·H]) unless a dent/recess is found (tailx centre < neighbours by ≥1 voxel); (c) lamp line `lampz` = lowest z of upper tail cluster or `dz − 0.18·H` clamp. | ~4×5 values | All styles (channel/notch/bezels) |
| `body` | Enum `hatch / sedan / coupe / muscle / exotic / pickup / suv`. Derive from category + measured cues: `dx−x0` (deck length / L), top profile (`top(x)`): hatch has roof/glass running onto tail (short deck `< 0.20·L`), pickup/suv has `top` drop to bed floor and separate bed walls (roof ends `< 0.55·L` then low plateau ending at x0), muscle = category muscle & `tw/hw > 0.82`, exotic = category exotic & `H/L < 0.30`, else sedan/coupe by deck length. | 1 byte | Body-type style variants |
| `tyre_gap` | `wr − r − 2` (already computable) — max x for tray throat; publish in fit for clarity. | 1 value | Diffuser ramp clipping |

Total extra ≈ 90–120 bytes/car → ~140 KB; current `fit.json` is ~351 KB for 1,262 cars with a 2 MB budget (`car_fit.py:24, 187`) → fits comfortably. `CarFit` in `csharp/src/Racer.Core/Parts.cs` gains matching properties (arrays/records) and helper methods `BottomAt(y)`, `XtailAt(y, z)`, `BodyClass`.

### 7.2 Surface-conforming helper (C#)
Implement one shared projection routine in `CarKit`: given a generated vertex `(x, y, z)`, snap `x = XtailAt(y, z) + offset` for rear-facing vertices; for side-wrapping vertices use `plan` to get the side half-width at that `x`. Embed 1 voxel into the body (`offset = +1`) for rims/leading edges and expose 1–2 voxels (`−1..−2`) at trailing edges. Because CAR3 cells are integer grid samples, a bilinear lookup on the 9×6 `tailx` grid is enough; no mesh raycast needed.

### 7.3 Validation rules for all 1,249 cars (bake-time + tests)
1. **Bounds:** every vertex within `[x0 − 4, x1]`, `|y − yc| ≤ min(hw + 2, tw + 3)`, `0 ≤ z ≤ dz`; after `Pad=10`, shadow coordinates stay in `[0,255]` (`CarKit.cs:93–95`).
2. **No floating:** every style has at least 2 voxels of embedding (`x ≥ Xtail(y,z) + 1`) along its leading edge or mounting tabs; max gap between part back face and `Xtail` ≤ 0 voxels (no air gap visible from rear 3/4).
3. **No illegal intrusion:** for every part vertex, it must not land inside solid body cells in the bumper face beyond the allowed 1-voxel embed; in particular no box covers a tail-lamp zone (`z > lampz − 1`) or the rear glass/deck.
4. **Wheel/tyre clearance:** no voxel with `x ≥ wr − r − 2` within the rear-tyre y-band; diffuser throat `x_t ≤ wr − r − 2`; rear arch edge clearance ≥ 1 voxel for spats.
5. **Ground clearance:** street parts `min z ≥ 1` (recommended ≥ 2); diffuser/lip `min z ≥ 2`; truck bar ≥ bottom+1; no part hangs below `tz − 3` unless explicitly style 1 (lip max 1 voxel below).
6. **Exhaust/plate respect:** zero part voxels inside `keep` boxes except finisher ring voxels (which must surround, not cover, the interior); plate zone clear in styles 2–4 (style 1 may notch below it); exhaust tip silhouette visible in straight-rear render.
7. **Protrusion budget:** max `x0 − min_x` ≤ 3 voxels (≤0.02·L) for styles 1–4, ≤ 4 for truck bar; **never** the current 5–6.
8. **Feature readability:** each style produces ≥1 connected dark component ≥ 2 voxels tall × ≥ 8 voxels wide (or ≥ 2 corner clusters ≥ 3×3) in the lower tail band; fin pitch ≥ 4 voxels; strake count in [2,5]; ramp rise/ℓ within 0.12–0.20.
9. **Style distinctness:** pairwise symmetric-difference of occupied shadow cells between any two of the 5 styles ≥ 15% of the smaller style's cells; and each style differs from stock: ≥ 60% of its cells lie outside the stock body's shadow cells.
10. **Determinism/caching:** `Build(fit, styles, color)` returns identical boxes for the same inputs; `Boxes.Count ≤ 150` per car; no NaN/degenerate quads (reuse `len < 1e-9` skip); composition time budget per car < 1 ms (all 5 slots built once, cached `Keep=4`).
11. **Visual gate:** generate per-style contact sheets from **rear 3/4 (120–140° from nose), straight rear, and low rear** angles across ≥ 12 representative cars (2–3 per body class incl. pickup, hatch, exotic, muscle, sedan) and inspect before shipping; include world-size 33-px thumbnail strip.
12. **Per-body-type smoke tests:** assert each of the 5 styles is non-empty and passes rules 1–9 on every non-bike car (1,249) plus on the 35 trucks specifically; bikes remain empty.

---

## 8. Prioritized top 10 fixes and do-not-do list

### Top 10 fixes (ordered)
1. **Add tail surface measurements to `car_fit.py`/`CarFit`** (`tailx`, `bottom`, `plan`, `keep`, `lampz`, `body`) and a shared projection helper in `CarKit`; replace `zb = TailZ`, `w = TailHalf + 1` (`CarKit.cs:206`) with `bottom(y)` / `Xtail(y,z)` lookups.
2. **Make rear styles dark-trim-first.** Rework palette roles so DARK/CARBON are fixed for undertrays/lips/spats/fins and user colour (including default `Body`) only tints a skin/brow/finisher; `CarKit.cs:213` must no longer paint the whole ramp body colour.
3. **Cut protrusion to ≤ 2 voxels (3 for truck pods) and anchor low.** Replace the `x0−5..x0+3, zb..zb+5.5` slab with projected thin lofts; clamp `z ≥ 2`; never exceed `x0−3`.
4. **Rebuild Style 1 as "Spat Lip"** (bottom-edge lip + stacked corner spats, muscle valance variant) with no full-width ramp and proper exhaust/plate notches.
5. **Rebuild Style 2 as "Shark-Fin Diffuser"** (2×3 fin clusters + 1-voxel connector blade + bezels) and introduce the **GT3 Ramp Diffuser** as a new fourth style (lofted tray 8–10°, 2–4 raked strakes + 2 fences, trapezoid exit). Replaces the boxy `Box(..., zb+1, zb + h*.2+2)` fins (`CarKit.cs:215–219`).
6. **Rebuild "Bar bumper" into body-aware Style 5 bar:** truck/pickup gets corner-wrapping steel beam + pods + step pad + D-rings + hitch gap; street cars get a slim 2-riser guard bar; no full-width fence box (`CarKit.cs:207–212`).
7. **Add Vented Exhaust Surround style** (two flank vent panels projected on `Xtail`, plate corridor, 1-voxel fins/bezels) to fulfil the brief's five distinct aftermarket rear styles and cover modern coupe/sedan styling.
8. **Implement keep-outs & validation rules** (§7.3) at bake time in `car_fit.py --check` and C# tests, especially exhaust/plate/lamp/tyre checks; fail loudly on any of the 1,249 cars.
9. **Add rear-view contact sheets** (rear 3/4, straight rear, low rear; per style and body class) to the scout tooling; current `scout-slot2.png` front view cannot catch any rear defect.
10. **Quantise to the voxel grid for readability:** all silhouettes ≥ 2 voxels, fin pitch ≥ 4, strake counts 2–4, coarse checker/slat vents, 2–3 tone blocking (`DARK` body + `CARBON`/`ACCENT` accents); cap boxes ≤ 150/style and inspect at 33-px world thumbnail.

### Do not do
- Do **not** paint full valances/diffusers in body colour by default.
- Do **not** use straight full-width slabs, vertical end posts, or upright rectangular "fins" that are not raked/tapered.
- Do **not** protrude more than 2 voxels past `x0` for add-ons (never the current 5–6).
- Do **not** put strakes/fins in the plate corridor or over exhaust tips; do not hide tips or tail lamps.
- Do **not** run a diffuser tray forward under the rear tyre; do not drop below `z = 1`; keep ≥ 2 voxels ground clearance.
- Do **not** apply the truck steel bar geometry unchanged to exotics/hatches; do not use car diffuser geometry on pickups without raising it.
- Do **not** use textures, decals, normal maps, or sub-voxel features; do not hand-model per car.
- Do **not** add a sixth style or rename/break the `PartSlot` enum / `StyleNames` contract without updating `Parts.cs`, prices and save bitmasks.
- Do not leave style 1/2 sharing identical base geometry or accept a style that differs from stock by < 15% silhouette.

---

## 9. Sources, tools used, and unverified items

**Access date:** 2026-12-19.

**Search capabilities used (all exercised):**
- **Firecrawl:** `firecrawl_search` `sources:["images"]` with 20+ queries (rear diffuser fins, hatch lip, GT3 diffuser, truck bumper, corner spats, exhaust surround, Forza/NFS/GTA/BeamNG game refs, Sketchfab/Cults3D/CGTrader 3D models) → 66 downloaded images; `firecrawl_search categories:["developer"]` for procedural car generators and CAD/diffuser code (found `earthtojake/text-to-cad` diffuser/floor code, `Sectah/3D-Procedural-Car-Mesh-Generation`, `MengTo/Skills`, `Glavin001/rubble` PR #104).
- **Keenable:** `search_web_pages` (rear diffuser design guides, strake spacing/ramp angle) and `fetch_page_content` on `9clubsport.com/shaper/rear_diffuser` and `hpacademy.com/.../rear-deffuser` (extracted ramp 10–12°, strakes at ~quarter width, 50 mm overhang, 600 mm plate, 900→1200 mm width flare, 40→90 mm strakes, 240 mm channels, 15 mm lip).
- **TinyFish:** `search` and `fetch_content` on `9clubsport.com/shaper/rear_diffuser` (full parameter table: leading/trailing width, length, leading/trailing height, channel width, strake front/rear height, side walls, trailing-edge lip).
- **Built-in websearch + webfetch:** websearch for diffuser strake/ramp guides; webfetch of `langracing.com/bmw-race-car-aerodynamics-part-3-diffusers-rear-wings-venturi-tunnels-underbodies` (7–10° diffuser angle, strake count, adjustable angle).
- **GitHub (`gh api` + raw.githubusercontent/codeload):** awesome lists `Marcin214/awesome-automotive`, `agmmnn/awesome-blender`, `justimyhxu/awesome-3D-generation`, `cadquery/awesome-cadquery`; repos `earthtojake/text-to-cad` (`models/f1/src/lib/floor.py`, `models/hypercar/src/lib/aero.py`, `models/f1/src/diffuser.py`, MIT), `fpagerie/cargen` (README + source + GPL-3.0), `digicreatures/rigacar` (README, GPL-3.0), `hugemenace/nd` (README, custom GPL-style), `Sectah/3D-Procedural-Car-Mesh-Generation` (README, no licence file found), `MengTo/Skills` (`model-procedural-3d-cars`, MIT), `Glavin001/rubble` PR #104 (no licence file at main).

**Fit statistics computed locally** from `csharp/src/Racer.Core/Assets/fit.json` + `catalog.json` (read-only Python; no files modified): 1,249 non-bike entries; medians/percentiles quoted in §1 and §4.1; 1,238 have `skirts` (so 11 lack skirts but all 1,249 have rear).

**Unverified / estimates:**
- Real-world mm→voxel conversion (`≈27 mm/voxel`) assumes an average 4.5 m car mapped to median L≈160 voxels; cars vary (L 75–232, W 27–96, H 30–80, r 7.2–53.6).
- Visual proportions (spat dimensions, truck bar height, fin depths) are estimated from product/install photos and cross-checked against 9CS defaults and practitioner guides; they were not measured with photogrammetry.
- Aerodynamic claims (downforce/drag of 7–12° etc.) are quoted from guides, not independently tested; our goal is visual, not simulated aero.
- Game references are screenshots/mods (Forza Maxton rear #1 only; BeamNG images are menus; NFS delete/cutaway images show removed bumpers rather than add-ons).
- Licences of awesome lists without a LICENSE file (`Marcin214/awesome-automotive`, `agmmnn/awesome-blender`, `justimyhxu/awesome-3D-generation`), `Sectah/3D-Procedural-Car-Mesh-Generation` and `Glavin001/rubble` were not found/verified; no code was copied from any repo — only design ideas were extracted.
- The 5 style recipes were designed on paper from profiles; fit/visual behaviour across all 1,249 cars must be validated after implementation (§7.3).
