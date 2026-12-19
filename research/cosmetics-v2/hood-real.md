# Hood cosmetics — real-world reference research (cosmetics v2)

Agent: `hood-real` · Access date: **2026-12-19** · Scope: hood category only, 5 aftermarket styles for **all 1,249 non-bike cars** (13 bikes remain unslotted; `catalog.json` has 1,262 entries total).

Corpus: `research/cosmetics-v2/images/hood-real/` — **60 validated images** (35 real-world, 25 game/3D: 12 game screenshots, 13 3D-asset renders), 5 viewed contact sheets, `manifest.json`.

---

## 1. Scout diagnosis — what is wrong with the current hoods

Current code: `CarFit` only exposes `HoodX` (`hx`) and `HoodZ` (`hz`) (`csharp/src/Racer.Core/Parts.cs:17-18`); `car_fit.py:95-103` computes them from a centreline median, and `CarKit.Hood` builds every hood style from two axis-aligned primitives (`csharp/src/Racer.Game/Render/CarKit.cs:222-242`).

| # | Defect (evidence) | Why it reads wrong on screen |
|---|---|---|
| 1 | **Style 1 “Scoop” is a solid wedge, not a scoop.** `CarKit.cs:227-229`: one `Ramp` from `hx+.22*len` to `hx+.55*len`, width `±.38*w` with `w=.55*Hw`, floor `hz-3`, top `hz+1.5 → hz+7.5`, body colour. | No mouth, no cavity, no side walls, no taper. It is a 7.5-voxel-tall bodymatched wedge/plate. Real forward scoops show a dark opening framed by a lower roof and a raked mouth. In `scout-slot3.png` col. 2 it reads as a small rectangular block on every body, including the pickup and wedge exotic. It is roughly **2-3× too tall** relative to a real 2.5-3.25 in scoop. |
| 2 | **Style 2 “Twin vents” is a 3×2 field of black dots.** `CarKit.cs:230-236`: `for k in 0..2`, `Pair` with `y = w*.28..w*.62`, boxes at `hx+len*(.30 + k*.13) .. +.08`, z `hz-3..hz+2.5`, dark. | Real vents are either one wide twin-slot insert or two symmetric slatted panels, not six isolated round-ish pills. Each dot is ~4×4 vox with 2-3-vox gaps, so the eye sees dice/pips, not airflow hardware. `scout-slot3.png` col. 3 shows identical six-dot clusters on all seven body types regardless of hood width, slope, centre crease, or glass distance. |
| 3 | **Style 3 “Carbon panel” is a thick full-hood slab, not a vent or carbon hood.** `CarKit.cs:237-240`: full box from `hx+.06*len` to `x1-.04*len`, width `±.8*w` = **88% of half-width** (= 44% of car width), floor `hz-6`, top `hz+1.5`, plus a body-coloured `±.25*w` strip to `hz+3.5`. No `Dark()` call, so default color is body paint. | It extends almost the whole hood, sinks 6 voxels into/below the median hood height, and is not a lofted carbon skin. Default body-colour use makes it a barely-visible rectangular patch (`scout-slot3.png` col. 4); if colored carbon it is a flat thick tile with no vents, edge taper, or shut-line margins. It would cover the glass/cowl or poke through on curved hoods. |
| 4 | **Single median height, no lateral or longitudinal surface sampling.** `car_fit.py:73-83,96-103` stores one `hz`; `CarKit.Hood` uses the same `hz` across the entire footprint. | Every part is flat-bottomed and horizontal at one height. On crowned hoods the centre is higher than the edges, so a wide part floats at its corners or buries its edges; on sloped hoods the front and rear of a long part cannot both touch the hood. On a real probe-car scan the outer skin had **8.8° front downslope and ~5 mm sag at the corners of a 244×181 mm flange** (`probe-gt-hood-scoop-design/docs/DESIGN.md:10`), enough to require a curved underside. |
| 5 | **No body-type or landmark adaptation.** `fit.json` has no hood front shut line, hood width, cowl/wiper boundary, crown/crease or body class. | The same centre scoop/dots/slab are placed by the same fractions on a 10-vox-long Smart hood (`mc3_vp_d_duc_smart_05`, `x1-hx=13`), a 69-vox-long classic muscle hood, a low mid-engine exotic (`hz/h` down to 0.41) and a high pickup. Real hood language differs strongly by body type (§4.5), and the world view (~33 px car, 0.208 world px/voxel before 3× supersampling) makes wrong silhouette and wrong color blocking obvious. |
| 6 | **Palette/color logic is all-or-nothing.** `CarKit.Build` passes one `Rgb`; `Parts.Colors` (`Parts.cs:59`) is Body/Carbon/White/Red; only `Builder.Dark()` can override (`CarKit.cs:164`). | A complete hood cannot be “body paint shell + carbon insert + dark mouth + light bevel”. Either the whole part is body-coloured (style 1/3 default, mouth disappears) or the whole part is carbon (no body-colour shell). Real parts have 2-4 distinct material regions. |
| 7 | **Only 3 aftermarket hood styles exist today.** `Parts.StyleNames[3]` has `["Stock","Scoop","Twin vents","Carbon panel"]` (`Parts.cs:50-57`), and `StyleTier` has 5 entries (`Parts.cs:61`). | The brief requires **5 aftermarket** styles per category, so `StyleNames[3]` and `StyleTier` (and any UI/test assumptions) must grow to indices 0..5 before implementing the recipes below. Spoiler already uses index 4. |

Fit reality check (own computation from `fit.json` + `catalog.json`): non-bike medians are **L=160, W=69, H=47, nose-to-cowl span S=x1−hx=50, wheel radius R=11.2 voxels** (1 voxel = 27.8 mm at 36 vox/m = 1.09 in). S ranges **13..78 vox**; 3 cars have S<20 and 9 have S<25; non-bike minimum hood span is the Smart at 13 vox. All 1,249 non-bike cars have a `hood` slot. Any recipe must therefore have a working scaled fallback, not just a typical-car path.

---

## 2. Evidence table (best references)

Images are in `research/cosmetics-v2/images/hood-real/`; each filename links to the local file, “source” links to the product/article page. Every image listed here was viewed on the contact sheets (and the starred ones also at full resolution).

| # | Reference (local / source) | Type | What it shows | Geometry lesson |
|---|---|---|---|---|
| 1 | [04_sti_kakumei_tall_scoop.jpg](images/hood-real/04_sti_kakumei_tall_scoop.jpg) · [source](https://www.ebay.com/itm/142839520255) | Real | 4-in-tall carbon scoop on black 2006-07 WRX/STI, front 3/4 road shot | Scoop is wide, low, centred near the front third; body-colour or carbon shell reads as part of hood, not a tall box. |
| 2 | [06_cobra_r_cervini_product.jpg](images/hood-real/06_cobra_r_cervini_product.jpg) · [source](https://www.cervinis.com/99-04mustang-type2-cobra-r-hood.html) | Real | Red 1999-2004 Mustang with 2000 Cobra R style hood, studio 3/4 | Long raised centre power dome teases into hood at both ends; forward scoop opening is cut into the dome, not placed on a flat slab. |
| 3 | [07_cobra_r_cervini_installed.jpg](images/hood-real/07_cobra_r_cervini_installed.jpg) · [source](https://www.cervinis.com/99-04mustang-type2-cobra-r-hood.html) | Real | Same hood installed on silver New Edge Mustang at gas station | Center bulge has soft, body-colour flanks; mouth shadow is narrow and low. Aftermarket hood still uses factory shut lines. |
| 4 | [10_gt350_verus_installed.webp](images/hood-real/10_gt350_verus_installed.webp) ★ · [source](https://www.verus-engineering.com/shop/a0282a-hood-louver-kit-ford-mustang-shelby-gt350-s550-3709) | Real | Verus carbon louver on blue GT350 hood, close-high 3/4 | **Single wide low louver** follows the crown; rounded trapezoid carbon frame; 5-6 curved transverse slats with dark gaps; outer rim flush, only a slight lip. |
| 5 | [11_gt350_verus_front34.webp](images/hood-real/11_gt350_verus_front34.webp) · [source](https://www.verus-engineering.com/shop/a0282a-hood-louver-kit-ford-mustang-shelby-gt350-s550-3709) | Real | Full front 3/4 of blue GT350 with louver | At car scale the vent is a low dark shape, not a raised tower; it sits mid-hood, behind the leading edge and ahead of the cowl. |
| 6 | [12_mustang_darkhorse_vent.jpg](images/hood-real/12_mustang_darkhorse_vent.jpg) ★ · [source](https://ffperformance.co/product/ffp-2024-ford-mustang-gt-dark-horse-carbon-fiber-hood-vent/) | Real | 2024+ Mustang Dark Horse carbon hood vent, extreme close-up | Carbon surround with rounded corners; **two long banks** (not 3×2 dots), each holding raised carbon ribs over mesh; outer frame sits just above surface, no deep box. |
| 7 | [14_challenger_shaker_mopar.webp](images/hood-real/14_challenger_shaker_mopar.webp) · [source](https://www.life.dodge.com/dodge/mopar-shaker-hood-scoop-induction-kit-5-7l-challenger.html) | Real | Open engine bay, green Challenger, Mopar Shaker kit | True Shaker scoop bolts to the engine and protrudes through a hood opening (air cleaner visible). In game approximate as a through-hood-looking overlay; do not model a sealed box. |
| 8 | [16_challenger_shaker_hood.webp](images/hood-real/16_challenger_shaker_hood.webp) ★ · [source](https://www.americanmuscle.com/challenger-shaker-style-hood-unpainted-vz102467.html) | Real | Orange/black Challenger with Shaker hood, front 3/4 studio | Scoop body is compact rounded-rectangle with **two dark rectangular slots** in a low front face, sitting in a raised oval/rounded base on a matte-black centre panel. Roof only slightly above hood. |
| 9 | [17_charger_srt8_scoop.jpg](images/hood-real/17_charger_srt8_scoop.jpg) · [source](https://www.ebay.com/itm/171421171806) | Real | White 2005-10 Charger with add-on SRT8-style scoop and mesh | Example of a scoop that looks **perched on** the hood: flat wide base, abrupt sides, no blended flanks. Useful negative reference for why lofted base and taper matter. |
| 10 | [18_charger_shaker_kit.jpg](images/hood-real/18_charger_shaker_kit.jpg) · [source](https://www.cervinis.com/dodge-charger-06-10-charger-hoods-shaker.html) | Real | Blue 2006-10 Charger nose with Shaker hood and twin black stripes | Integrated version: body-colour raised centre dome, scoop opening dark, stripes flow under the base; silhouette is a low hump, not a crate. |
| 11 | [20_viper_acr_apr_vents.jpg](images/hood-real/20_viper_acr_apr_vents.jpg) ★ · [source](https://bulletproofautomotive.com/product/apr-performance-carbon-front-fiber-fender-vents-vx-i-dodge-viper-acr-extreme-2/) | Real | Orange Viper ACR fender/hood valley with APR carbon vent | Rounded trapezoid carbon panel with **5 curved transverse slats** seated in a sculpted body recess; carbon frame is flush, gaps are deep black. |
| 12 | [21_gto_ramair_hood.jpg](images/hood-real/21_gto_ramair_hood.jpg) · [source](https://www.opgi.com/sheet-metal-body-panels/hoods/hood-steel-1968-70-gto-scoop-style-with-ram-air-G200008.html) | Real | 1968-70 GTO steel Ram Air hood product | Twin small forward scoops sit near the **front edge** on a broad low bulge; total intake width is modest relative to hood width. |
| 13 | [22_gto_ramair_installed.jpg](images/hood-real/22_gto_ramair_installed.jpg) · [source](https://www.hagerty.com/media/maintenance-and-tech/sorting-pontiac-ram-air-engines/) | Real | 1970 GTO Ram Air IV hood on dark-blue car, low angle | Twin nostril openings close to leading edge; low humps almost disappear in side profile. Great model for low/exotic twin-nostril variants. |
| 14 | [24_chevelle_cowl_harwood6.jpg](images/hood-real/24_chevelle_cowl_harwood6.jpg) · [source](https://www.eharwood.com/catalog/product/hoods/1970-1972-chevellemalibuel-camino-6-cowl-windshield-length-scoop-lift-off-22206/) | Real | Black 1970-72 Chevelle with Harwood 6-in cowl hood | Raised centre plateau spans hood from cowl to near the front; at 6 in (≈5.5 voxels) it is an extreme race look. Top is broad and flat-ish, not a narrow scoop. |
| 15 | [25_chevelle_cowl_harwood4.jpg](images/hood-real/25_chevelle_cowl_harwood4.jpg) · [source](https://www.eharwood.com/catalog/product/hoods/1970-1972-chevellemalibuel-camino-4-cowl-fiberglass-hood-bolt-on-b-22204/) | Real | Red Chevelle with 4-in cowl fiberglass hood, 3/4 | Better street proportion: body-colour plateau ~3.7 voxels tall, soft flank transition, tapers into front; **rear-facing** opening at cowl. |
| 16 | [28_gt3rs_naca_carbon.jpg](images/hood-real/28_gt3rs_naca_carbon.jpg) ★ · [source](https://us.sforza.tech/product/porsche-911-991-gt2-rs-carbon-front-hood/) | Real | 991 GT2/GT3 RS carbon hood with NACA duct, macro | Rounded-rectangle carbon bezel, single deep NACA-style trough with raised splitter lip and dark throat; carbon weave visible only because close-up. |
| 17 | [30_gt4rs_cayman_carbon_hood.jpg](images/hood-real/30_gt4rs_cayman_carbon_hood.jpg) · [source](https://us.sforza.tech/product/porsche-981-718-cayman-gt4-rs-carbon-front-bonnet/) | Real | Silver Cayman with hood open, carbon GT4 RS bonnet | Shows real carbon hood as a full replacement skin with underside structure and cut NACA openings; vents sit forward on the trunk lid. |
| 18 | [31_gt4rs_1016_installed.webp](images/hood-real/31_gt4rs_1016_installed.webp) ★ · [source](https://bulletproofautomotive.com/product/1016-industries-718-gt4-rs-hood-vents/) | Real | White 718 GT4 RS studio 3/4 with carbon centre band and twin vents | **Carbon centre band leaves body-colour shoulders**; two large dark trapezoid vents flank a centre spine near the front. Blueprint for Style 5. |
| 19 | [37_amg_gt_blackseries_hood.jpg](images/hood-real/37_amg_gt_blackseries_hood.jpg) · [source](https://www.e6carbon.com/product/amg-gt-black-series-hood/) | Real | Grey AMG GT with Black Series-style carbon hood, front 3/4 | Twin large extractor carbon vents dominate centre-front; hood shoulders stay body colour; vents are large dark shapes with visible vanes, not louver dots. |
| 20 | [39_ferrari_pista_hood.jpg](images/hood-real/39_ferrari_pista_hood.jpg) · [source](https://dmc.ag/product/ferrari-pista-forged-carbon-fiber-front-hood-bonnet-fits-the-oem-body-coupe-spider-488-gtb-as-a-facelift-conversion-kit/) | Real | Grey 488 with Pista-style forged carbon hood | Deep front-centre carbon channel/pair with a body-colour front panel around it; very low hood requires shallow, wide features. |
| 21 | [42_raptor_ford_vent.jpg](images/hood-real/42_raptor_ford_vent.jpg) ★ · [source](https://www.ford.com/product/f150-raptor-carbon-fiber-hood-vent-trim-gloss-p2764976152) | Real | Blue F-150 Raptor, carbon hood vent close-up | Large rounded-trapezoid carbon panel with **6-7 vertical raised gills** fanning across it; sits flat on a big square hood, wide and not tall. Truck gill reference. |
| 22 | [46_tacoma_scoop_installed.jpg](images/hood-real/46_tacoma_scoop_installed.jpg) · [source](https://offroadarmor.com/product/hood-scoop-toyota-tacoma-2wd-4wd-2024/) | Real | Red 2024+ Tacoma with low black hood scoop/vents installed | Pickup hoods accept low, wide dark add-ons; scale must be restrained or they look stuck on. |
| 23 | [47_gladiator_mojave_hood.jpg](images/hood-real/47_gladiator_mojave_hood.jpg) · [source](https://www.moparonlineparts.com/sku/mojavehoodkit.html) | Real | Grey Gladiator Mojave hood | Long flat truck hood with central raised bulge and two small dark vents near front corners; body-type cue for broad, low features. |
| 24 | [50_civic_fl5_spoon_vent.jpg](images/hood-real/50_civic_fl5_spoon_vent.jpg) ★ · [source](https://www.evasivemotorsports.com/store/product/spoon-sports-dry-carbon-hood-vent-honda-civic-type-r-fl5-2023/) | Real | Close-up white FL5 Civic hood with Spoon carbon vent | Long narrow tapered trapezoid insert with two internal slat openings; front edge wider, rear tapers; reads as a single carbon “blade” near the leading edge. |
| 25 | [52_focusrs_verus_installed_red.jpg](images/hood-real/52_focusrs_verus_installed_red.jpg) ★ · [source](https://www.verus-engineering.com/shop/hood-louver-kit-ford-mk3-focus-rs-st-340) | Real | Red Focus ST/RS with twin Verus louver panels, front 3/4 | Two symmetric black/carbon trapezoid panels on front-mid hood; each has 4-5 transverse slats; sit either side of hood centre; low profile. |
| 26 | [53_focusrs_verus_top.jpg](images/hood-real/53_focusrs_verus_top.jpg) ★ · [source](https://www.verus-engineering.com/shop/hood-louver-kit-ford-mk3-focus-rs-st-340) | Real | Close-up blue Focus RS single louver | 7-8 thin transverse slats inside a black frame with rounded corners; clear dark spacing; panel conforms to curved hood. |
| 27 | [54_focus_racelouvers.webp](images/hood-real/54_focus_racelouvers.webp) · [source](https://racelouvers.com/ford-focus-12-18-center-hood-louver-rs-street-trim/) | Real | Blue Focus with single Race Louvers center vent | Taller gill-like slats, more motorsport/aggressive than Verus; still one cohesive panel, not scattered blocks. |
| 28 | [57_fake_universal_scoop.jpg](images/hood-real/57_fake_universal_scoop.jpg) · [source](https://www.ebay.com/itm/314058816293) | Real | Pink car with universal white/mesh stick-on scoop + product inset | Explicitly cheap/fake look: no blended base, mesh inserts glued on, abrupt vertical rim, universal proportions ignore hood lines. |
| 29 | [58_nfsu2_hoods_wiki.webp](images/hood-real/58_nfsu2_hoods_wiki.webp) · [source](https://nfs.fandom.com/wiki/Need_for_Speed:_Underground_2/Body_Shop/Hoods) | Game | NFSU2 body-shop hood screen (pink car, large central scoop) | Arcade exaggeration works when the part has one clear exaggerated silhouette (wide base, one big mouth), unlike current 6-dot clusters. |
| 30 | [63_beamng_s550.png](images/hood-real/63_beamng_s550.png) · [source](https://www.beamng.com/threads/2015-17-ford-mustang-customizable-engine-updated.55034/) | Game | BeamNG 2015-17 Mustang on grid | At gameplay distance only silhouette changes and broad dark/body blocks survive; slats and mesh are sub-pixel. |
| 31 | [70_cgtrader_carbon_scoop_1.webp](images/hood-real/70_cgtrader_carbon_scoop_1.webp) · [source](https://www.cgtrader.com/3d-print-models/hobby-diy/automotive/carbon-fiber-hood-scoop) | 3D asset | Carbon hood scoop render, 3/4 top | Twin-channel scoop with thick soft rim; clean negative-space reading from above. Useful shape but too bulky/heavy for WRX-class. |
| 32 | [73_printables_hood_vent_cover.png](images/hood-real/73_printables_hood_vent_cover.png) · [source](https://www.printables.com/model/328218-car-hood-vent) | 3D asset | Two separate 3-slat vent panels, top and underside | Simple modular pair: rounded chamfered frame, 3 dark slots each; an easy low-poly starting topology for Style 2. |
| 33 | [75_cults_porsche_style_vent.jpg](images/hood-real/75_cults_porsche_style_vent.jpg) · [source](https://cults3d.com/en/3d-model/game/porsche-style-hood-vent) | 3D asset | Grey hood mesh model with single NACA-like recess | NACA shape can be represented as a tapered 5-sided recess in the hood; needs only a handful of flat-shaded faces. |
| 34 | [77_cults_oldschool_scoop.jpg](images/hood-real/77_cults_oldschool_scoop.jpg) · [source](https://cults3d.com/en/3d-model/various/old-school-hood-scoop-coolhand_models) | 3D asset | Red classic Mustang model with black boxy center scoop | Boxy, oversized old-school scoop looks toy-like on a road car; avoid on sedans/exotics. |
| 35 | [80_sketchfab_wrx_s209.jpg](images/hood-real/80_sketchfab_wrx_s209.jpg) · [source](https://sketchfab.com/models/8cc3a7b0ecd44109926da4b30bfe8736/embed) | 3D asset | Blue 2019 WRX STI S209 3D model | Rally scoop blends into hood crown and sits well behind the front edge; body-colour shell with dark front slot is clearly readable at model-viewer distance. |
| 36 | [82_pngtree_carbon_scoop_render.webp](images/hood-real/82_pngtree_carbon_scoop_render.webp) · [source](https://pngtree.com/freepng/glossy-lightweight-carbon-fiber-car-hood-scoop-3d-render-for-custom-automotive-tuning-catalog_24202501.html) | 3D asset | Glossy carbon twin-slot scoop render | Shows how two stacked/parallel dark openings give a scoop depth even without a real through-hole; rim highlight sells the edge. |

Full corpus (all 60) is listed in `images/hood-real/manifest.json`; contact sheets `contact-01.jpg` … `contact-05.jpg`.

---

## 3. Corpus summary

- **Total downloaded & PIL-validated:** 60 distinct files in `research/cosmetics-v2/images/hood-real/`; all long sides ≥ 400 px; SHA-256 de-duplicated; every image recorded in `manifest.json` with original `image_url`, `source_page_url`, subject/title, type, query, width, height.
- **Types:** 35 real-world photos (product, installed, motorsport close-ups), 25 game/3D references = 12 game screenshots + 13 3D-asset/printable renders. 60 of 82 candidates succeeded; 22 rejected (AVIF responses unreadable by the local PIL, HTTP 403/404, one 386 px image).
- **Contact sheets (4 cols × 3 rows, 320 px tiles, filename + label):** `contact-01.jpg` (WRX/Cobra/GT350/Challenger/Charger), `contact-02.jpg` (Viper/GTO/Chevelle/Porsche/AMG/Ferrari), `contact-03.jpg` (Ferrari/Raptor/Tacoma/Gladiator/Civic/Focus/rice/NFSU2), `contact-04.jpg` (game refs + CGTrader), `contact-05.jpg` (3D assets + Sketchfab + PNGTree). All five were opened with the image reader; Sheets 1-3 and key close-ups (10, 12, 16, 20, 28, 31, 42, 50, 52, 53) were also inspected at full resolution.
- **Limitations:** several game screenshots (`66`, `67`, `68`, `69`, plus parts of `61-63`) show stock menus, rear views, or barely visible hoods; they establish scale/era styling only, not geometry. Product listings are marketing photographs/render composites: dimensions are manufacturer-stated, not independently measured. Some 3D assets are printable toys, not automotive-grade references. No real-world physical measurements or CFD were performed by this agent.

---

## 4. What real and game hood parts actually look like

### 4.1 Shape families and section profiles

| Family | Plan view | Longitudinal profile (front → rear) | Cross-section | Real examples in corpus |
|---|---|---|---|---|
| **Forward scoop** (rally / Shaker / Ram Air) | Rounded trapezoid or rectangle, wider at base than top; front edge ~1.2× wider than tail | Raked front mouth (rake 15-25° back), roof peaks near 25-35% of length, then tapers down to skin at rear. Universal GT350-style scoop: front 3.25 in, centre 2.5 in, rear 1.0 in (≈ 100/77/31% of peak) | Flat-ish top, convex crown, side walls slope out 45-60° into a thin base flange (Probe part: 196 mm body on 244 mm base = 1.24×) | WRX/STI 04/80/81, Shaker 14-16, GTO 21/22, Cobra R 06/07 |
| **Cowl induction / power dome** | Wide centre plateau 36-46% of hood width, spanning from near cowl toward front; front feathers into hood | Rear face at cowl with **rear-facing** dark mouth under a short lip; roof rises to plateau and descends gently into front hood over last 20-30% | Low trapezoid/crowned plateau, flanks 40-50°, no separate flange | Chevelle 24-26, Cobra R 06-07, M3-style domes 37/38 |
| **Louver panel / extractor pair** | Two symmetric rounded trapezoids flanking centre (each 19-25% of hood width), or one wide centre louver | Near-flat rim; 4-7 transverse slats stacked front-to-rear, overlapping dark gaps; front edge slightly wider | Thin frame (real sheet 0.063 in / 1.6 mm — far below 1 voxel), curve follows hood crown | Focus RS Verus 52/53, GT4 RS 31, GT3 RS NACA 28, Viper 20, GT350 single 10/11 |
| **NACA duct** | Teardrop/rounded rectangle tapering rearward | Recessed throat with raised inner lip/splitter; opening at leading edge, narrow tail toward rear | Shallow scoop-like recess in skin, usually body/carbon surround | 991 GT3 RS 28, Cayman 30, 75 |
| **Single carbon insert** | One center panel: twin long slots (Dark Horse 12), wide gill panel (Raptor 42), narrow blade (FL5 50) | Frame slightly proud, openings recessed, 2-6 ribs/gills over dark mesh/floor | Thin carbon frame, bevelled rim, gills slope up at rear | 12, 42, 50, 488 40 |
| **GT carbon band / full carbon hood** | Carbon centre band 58-70% hood width leaving body-colour shoulders, or full replacement hood with shut lines; two large front extractor vents | Band sits ~1 voxel proud, bevels into body-colour hood sides; vent openings deep/dark with 1-3 vanes; centre spine often raised 1-2 voxels | Gently crowned sheet with tapered feather edges; not a slab | GT4 RS 31, AMG GT BS 37/38, 488 Pista 39, Viper ACR 20, GT350 GT5 hood 13 (manifest) |

### 4.2 Measured dimensions and voxel conversion

At 36 voxels/m, **1 voxel = 27.8 mm = 1.09 in**; a typical non-bike car is L=160 × W=69 × H=47 vox, R=11.2, hood span S=50 vox, measured hood length `HL ≈ 0.85-0.93 S ≈ 44 vox` on the median car.

- **Universal Shelby GT350-style scoop** ([Speedway 9001350C](https://www.speedwaymotors.com/Shelby-GT350-Mustang-Style-Carbon-Fiber-Hood-Scoop-24-x-16-x-3,557406.html)): overall ~24-26 in long × 16-17 in wide (listing has both 24¼×16 and 26×17 in two spec tables); front height 3¼ in, centre 2½ in, rear 1 in; inside width 13 in front / 11½ in rear. In voxels: **L ≈ 22-24, W ≈ 15-16, Hfront ≈ 3, Hcentre ≈ 2.3, Hrear ≈ 0.9** relative to a 47-vox hood; i.e. ~0.45-0.50 HL long, ~0.28-0.34 hood width wide.
- **Mustang GT350 vent cutouts** (Anderson Composites): GT5 hood vent area **24×26 in**; Type-CR **centre vent 20 in wide × 23 in long, side vents 8 in wide × 16 in long**; 3K 2×2 twill carbon, matte dry carbon or gel-coated gloss, hood pins + heat shield required ([American Muscle](https://www.americanmuscle.com/anderson-composites-mustang-type-cr-hood-carbon-fiber-ac-hd15fdmu350-cr-dry.html), [Beefcake](https://www.beefcakeracing.com/anderson-composites-ac-hd15fdmu350-gt5-ds)). Vent width ≈ 0.30-0.40 of hood width, vent length ≈ 0.40-0.50 HL for a full through-hood race vent.
- **Probe GT 3D-printed scoop** ([repo docs](https://github.com/zredlined/probe-gt-hood-scoop-design)): base flange 244×181×8 mm, cowl body 196×125 mm, roof 76 mm above hood (≈2.7 voxels), mouth 176×57.5 mm (W/H = 0.90 body width / 0.76 roof height), mouth area 101 cm², rake 20°, front brow chamfer 4 mm, tail chamfer 10 mm, corner radius 4 mm, flange conforms to a quadratic skin fit (≈8.8° slope, 5 mm corner sag). It is intentionally smaller than a universal scoop (0.42 m body vs 0.61 m for 24 in).
- **Open-source Blender car generator** (OSDS `authoring/cars/parts.py:150-158`): default scoop length 0.42 m, width 0.50 m, height 0.06 m (≈2.2 voxels at 36/m), pitch 4°, front/rear taper factors 0.92/0.25, mouth 0.86× width and 0.70× height. Reasonable public baseline, but placed on a single centre point — we must add surface conformity.
- **Cowl heights:** Harwood 2/4/6 in = 1.8 / 3.7 / 5.5 voxels. Street sweet spot is 4 in (3-4 vox); 6 in is a race-only extreme. Never exceed ~5 voxels in game or it becomes a slab.
- **Louver sheet thickness:** Verus Focus RS kit uses 0.063 in (1.6 mm) 5052 aluminum, laser cut, black powdercoat/raw, stainless flush clinch studs; GT350 carbon louver uses 3M VHB tape + cut template; Verus markets both as “retains OEM fit/finish” using scan data/CFD ([Focus RS](https://www.verus-engineering.com/shop/hood-louver-kit-ford-mk3-focus-rs-st-340), [GT350](https://www.verus-engineering.com/shop/a0282a-hood-louver-kit-ford-mustang-shelby-gt350-s550-3709)). 1.6 mm is 0.06 voxel, so **real flush louvers vanish at 36 vox/m**; game louvers must be exaggerated to ≥9 vox long × ≥5 wide with a raised frame (~1 voxel) and dark gaps of ≥1.2 voxels.

### 4.3 Placement relative to radiator/engine, cowl and windshield

- **Forward scoops** feed air directly: WRX sits over the top-mount intercooler/engine in the front third; Shaker sits above the engine, offset roughly 1/3 back from the hood front; GT350-style scoop sits centre-front; GTO twin scoops hug the hood leading edge. In u-coordinates (u=0 at cowl, u=1 at hood front shut line): mouth/front edge typically **u = 0.76-0.84**, body extends rearward to **u = 0.40-0.55**.
- **Cowl induction** uses the high-pressure zone at the windshield base: plateau rear sits just ahead of the wiper/glass boundary (stay ≥2 voxels back from actual glass/cowl), mouth faces **rearward**, plateau runs forward to **u = 0.72-0.84** (classic muscle) or is a shorter modern dome at u≈0.54-0.68.
- **Extractor louvers** sit at low-pressure regions: Focus/GT350 pairs sit front-mid hood (u≈0.45-0.72), GT4 RS/AMG vents sit on the front trunk area (u≈0.50-0.78), and should stay ≥2 voxels clear of glass, wipers, front shut line, and hood side drop.
- **Engine/radiator causality is representational, not simulated.** Keep forward scoops over the engine bay / front half; keep cowl mouths at the rear edge; keep extractor vents on the hood over the radiator/engine bay in the front-to-middle third. Do not place a rear-facing cowl mouth on a mid-engine car's front trunk or a forward scoop over the glass.

### 4.4 Materials, finish and colour blocking

- **Body-colour shell + dark mouth** is the dominant rally/Shaker/GTO/Cobra pattern. The dark opening is usually 50-85% of the scoop face and is what makes it read as a scoop at distance. A body-color-only wedge fails.
- **Carbon parts** are satin or gloss charcoal, not pure black: product images of 3K 2×2 twill read `#25272e`–`#34363d` in the sun with darker gaps `#0b0c10`. At flat-shaded 36 vox/m, weave is impossible; read “carbon” through a darker satin top (`0x262830`), slightly lighter flat bevels/highlight strip (`0x383c46`), and very dark gaps (`0x08090c`). Do not alternate noisy single-voxel checker cells; facet shading and a clean bevel do the work.
- **Carbon hoods are full replacement skins**, with factory shut lines, underside skeleton, hood pins and heat shield warnings (Anderson/GT4 RS); a generic “carbon panel” box laid on the centre of every hood is not a carbon hood. In our composited system, approximate with a **body-colour-margined carbon centre band** (Style 5), not full-width coverage to the fender edges.
- **Color blocking at world scale (car ≈33 px):** body paint dominates 60-85% of the part; the dark opening/vent(s) must be one or two contiguous regions at least 3-4 voxels across; bright accent colours should stay ≤1 voxel trim or be omitted. Red/white stripes belong to the car livery; only optional 1-voxel pinstripes on Style 5 should use loadout accent colors.
- **No brand trade dress:** do not reproduce “STI”, “Shelby”, “392”, “BREMBO”, etc. silhouettes/decals in game parts.

### 4.5 Body-type adaptation

| Body type | What fits | Avoid |
|---|---|---|
| Compact hatch/tuner (Focus, Civic, Golf, GR Corolla; many of the 491 tuner cars) | Low centre scoop or twin louver pair flanking centre crease; narrow carbon blade near leading edge (FL5); rally scoop for AWD/winged cars | Tall cowl plateau, full-width muscle hood, 24-in-wide universal scoop on 45-vox hoods |
| Sport coupe/sedan (Mustang, M3, 911, Supra; 221 sport) | Twin louver pair, single NACA/extractor pair, short power dome, low forward scoop, carbon centre band with twin vents | Boxy stick-on scoops, 6-dot clusters, body-colour slabs |
| Classic/muscle (91 muscle: Chevelle, GTO, Challenger, Charger, Mustang) | Wide long forward scoop, Shaker twin-slot scoop, classic cowl plateau (rear-facing mouth), twin-nostril low scoop, carbon band with twin vents | Small import-style narrow slit, giant 6-in cowl on every car, honeycomb rice add-ons |
| Exotic/mid-engine (411 exotic, many low `hz/h` ≈0.41-0.56) | Low wide NACA/louver pair, shallow central twin-slot insert, low twin-nostril (GTO-like), carbon front band with large shallow vents | Tall forward scoops, cowl induction on front trunk, raised boxes that break low wedge silhouette |
| Pickup/SUV/off-road (35 truck + truck-like tuners) | Wide low gill insert (Raptor), wide low forward scoop, broad modern dome with twin slots, carbon band with large vents near front; long flat hoods need length, not height | Small delicate panels lost on a big hood, automotive-style narrow NACA pair, aggressive 6-in cowl |
| Van/box/odd/microcars (e.g. Smart, S=13, HL≈10 vox) | Scale to fit with margins; compact single scoop, minimal 3-slat pair, small dome or twin-slot/two-slot insert; reduce detail count | Fixed voxel sizes, numbers of rows/slats that cannot fit, anything touching glass/cowl/shut lines |

### 4.6 Common cheap / ricey / ugly mistakes to avoid

- **Stick-on scoop perched on top** (17 universal Charger scoop, 57 fake universal): flat base, abrupt sides, no blending, visible gap seam, oversized relative to hood lines.
- **Giant cowl box**: 6-in cowl on a non-race car or incorrectly facing forward; reads as a crate or second roof.
- **Three-row dot vents / vents as jewelry**: six little boxes (current Style 2, visible in `scout-slot3.png`) or shiny chrome multi-hole scoops (72 CGTrader) look toy-like.
- **Too many small openings**: real parts have **one mouth**, **two slots**, or **two panels of 4-7 slats**; three or more isolated boxes per side become noise.
- **Wrong color blocking**: body-color mouth (invisible scoop), carbon shell with body-color floor, red/yellow accents across the whole part, fake chrome mesh.
- **Full-width slab / wrong footprint**: real carbon hoods respect shut lines and fender shoulders; universal overlays stop 2-5 cm inside edges. Never cover the whole hood width.
- **Things that do not belong**: hood pins with no cable (optional subtle 1-voxel metal dots only on Style 5 if at all), hood vents over the cabin/glass, asymmetrical single louvers unless specifically styled (practice: keep pairs symmetric about `Yc`).
- **Unreadable micro-detail**: 1-voxel slats and mesh at 36 vox/m disappear or shimmer in world view; simplify details and favor 2-4 big readable shapes.

---

## 5. Awesome lists and GitHub repositories inspected

### 5.1 Awesome lists traversed

| List | Licence (checked via GitHub API) | What was read | Useful takeaway for this category |
|---|---|---|---|
| [agmmnn/awesome-blender](https://github.com/agmmnn/awesome-blender) | CC0-1.0 | README sections Modeling, CAD, Hard Surface, Rigging, Geometry Nodes, Assets | Best source of linked geometry tooling: Rigacar, Building Tools, CAD Sketcher, ND, Tissue; also pointed to Wire Wheels Club car models and GrabCAD. No direct hood-scoop generator. |
| [stevinz/awesome-game-engine-dev](https://github.com/stevinz/awesome-game-engine-dev) | CC0-1.0 | README sections Geometry, Model Assets, Procedural Generation, Physics | Linked `ilmola/generator` (procedural geometry primitives: shapes → paths → meshes) and Assimp; supports a profile→loft→mesh architecture. |
| [Marcin214/awesome-automotive](https://github.com/Marcin214/awesome-automotive) | CC0-1.0 | README sections Automotive software, OS, AUTOSAR, Security, Autonomous | Automotive engineering/software list, not styling geometry; no reusable hood shape data — useful only to avoid misplaced effort. |
| [ellisonleao/magictools](https://github.com/ellisonleao/magictools) | MIT | README Assets/Placeholders, 3D tools, modeling | Lists asset libraries and engines rather than car-specific geometry; little transferable detail beyond keeping asset pipelines low-poly and palette-driven. |
| [ishaan95/awesome-procedural-generation](https://github.com/ishaan95/awesome-procedural-generation) | MIT | Full README (short; mostly talks/courses) | General PCG techniques only; no vehicle geometry repos. Confirms domain-specific geometry must come from car-generation repos found via developer search. |

### 5.2 GitHub repositories inspected (READMEs + source files)

| Repo | Licence | What was read | Concrete reusable ideas |
|---|---|---|---|
| [zredlined/probe-gt-hood-scoop-design](https://github.com/zredlined/probe-gt-hood-scoop-design) (developer search) | **No licence declared** (no LICENSE file; ideas only) | `docs/DESIGN.md`, `cad/site_fit.py`, `cad/site_fit.json`, `cad/scoop.fs` (key sections), `stl/parameters_used.json`, `validation/validation_report.md` | Surface-fit from scan: fit quadratic `z(x,y)=a+bx+cy+dx²+exy+fy²` to outer hood; loft profile sections sampled across footprint (`opLoft` over skinned curves) then split base; gasket 1.5 mm, base offset; explicit clearance checks (min 10.6 mm to bay), fit-check template and bolt grid; exact ratio data (mouth 176×57.5 vs body 196×125, roof 76 mm, rake 20°). This is the strongest engineering blueprint for our new fitter. |
| [Q3Rally-Team/q3rally](https://github.com/Q3Rally-Team/q3rally) | GPL-2.0 | `tools/carbuild/README.md`, `tools/carbuild/gt500/build_model.py`, `tools/carbuild/cobra/layout.py`, `tools/carbuild/prim.py`, `tools/carbuild/cobra/build_model.py` (hood/weapon anchor), `tools/carbuild/gt500/layout.py` | Low-poly car pipeline practicalities: world-unit scaling (GT500 LENGTH=117 ≈4.8 m), lathe tyre profile (outline → radial segments), shared `Mesh` primitive helpers (box/quad/poly/cyl/ring) with generated normals, planar projection per-face material regions, visible-shell culling/decimation, explicit polygon limits. Supports keeping hood parts compact, material-separated flat meshes. |
| [simcruisegame/osds](https://github.com/simcruisegame/osds) | MIT | `authoring/cars/README.md`, `authoring/cars/parts.py`, `authoring/cars/surface.py` (opening), `features.py` grep | Surface via centripetal Catmull-Rom control net; `Parts.on_skin` snaps a rough point to nearest skin point+normal; `rounded()` bevels boxes (round fraction up to 0.5); `scoop()` uses len 0.42 m / width 0.50 m / height 0.06 m, front taper 0.92/0.25, 4° pitch, dark mouth 0.86×/0.70×. Useful bevel/taper ratios, but their scoop only sits on centre point; our fitter must fix conforming across width. |
| [Sectah/3D-Procedural-Car-Mesh-Generation](https://github.com/Sectah/3D-Procedural-Car-Mesh-Generation) | **No licence declared** | `README.md`, `Assets/CarGenerator/Scripts/CreateCar.cs`, `Basic/CarGenerator2Bonnet.cs`, `Basic/CarGenerator1GrillToBonnet.cs` | Car body split into named panel meshes (Grill, GrillToBonnet, Bonnet, BonnetToWindscreen, Windscreen, Roof…) generated by passing shared boundary vertices from one part to the next; bonnet is a 4-vertex quad with random height/depth from shared `RandomControl`. Confirms panel-boundary landmarks (cowl, front edge) are the natural seam for conforming hood parts; naive 2D quad bonnet is exactly what causes flat-hood assumptions. |
| [MarionLeHerisson/CarsGenerator](https://github.com/MarionLeHerisson/CarsGenerator) | GPL-3.0 | `README.md`, `CarsGeneratorAddOn.py` | Parameter ranges for a crude procedural car: length 1-9 m, width 1-2.5 m, height 1-3 m, chassis height, wheel radius/width; sets proportions via random boxes/cylinders. Shows why category-only generation is too crude; use measured fit grids instead of global box parameters. |
| [digicreatures/rigacar](https://github.com/digicreatures/rigacar) (via awesome-blender) | GPL-3.0 | `README.md`, `__init__.py`, `car_rig.py` (wheel/bounding-box classes) | Derives rig from wheel/hub bounding boxes and body object extents, with side/front naming and automated wheel rotation/steer baking. Reinforces using wheel zones and symmetry landmarks; not a source of hood shape, so use only for landmark terminology. |
| [ilmola/generator](https://github.com/ilmola/generator) (via awesome-game-engine-dev) | LGPL-2.1 | `README.md`, headers `BezierMesh.hpp`, `BezierShape.hpp`, `AnyShape.hpp`, `CappedTubeMesh.hpp`, `LatheMesh.hpp` | Clean profile-to-mesh architecture: 2D `Shape`s (Bezier, Parametric, RoundedRectangle…), 3D `Path`s (BezierPath, ParametricPath…), and meshes (`BezierMesh`, `RoundedBoxMesh`, `CappedTubeMesh`…). Mirrors our recommended split: hood cross-section shape + site path + loft/sweep generator. We implement our own simple C# version. |
| [ranjian0/building_tools](https://github.com/ranjian0/building_tools) (via awesome-blender) | MIT | `README.md` feature summary | Procedural generation of modular facade/window/balcony elements on a building mesh. Only a loose analogy (repeating sub-elements on a host surface, keeping transforms aligned); no car-specific geometry extracted. |
| [JensPars/CrashCar_procedural_generation](https://github.com/JensPars/CrashCar_procedural_generation) | MIT | `README.md`, file tree, `blender_functions.py` headings | Pipeline for CrashCar101 synthetic damaged-car dataset (Blender + HDRIs). Not used for hood geometry; confirms value of planned figure/validation outputs and procedural parameter sweeps, but not applicable to cosmetic scoops. |

No code from these repositories was copied; ideas and ratios only. Repos with no declared licence were read for engineering inspiration and must not be copied verbatim.

---

## 6. Five concrete hood style recipes

### 6.0 Shared implementation contract

Use these definitions everywhere below:

- `u = (x - CowlX) / (HoodFrontX - CowlX)` — **0 at cowl/windshield side**, **1 at front hood shut line**.
- `v = (y - Yc) / HalfHood(x)` — **-1 left edge … +1 right edge** of usable hood top; `Wh(x) = 2·HalfHood(x)`.
- `HL = HoodFrontX - CowlX` (vox); `S = X1 - Hx` existing nose-to-cowl span; `HL ≈ 0.85-0.93 S`. Typical non-bike medians from current fit: **L=160, W=69, H=47, S=50, R=11.2, HL≈44, Wh≈48-54 vox at centre** (Wh is an estimate until measured).
- `top(x,y)` = bilinear decode of the new `hood` height grid (§7). Every part vertex is positioned relative to `top(x,y)`, never to global `Hz`.
- `W`, `H`, `L` below mean full car width/height/length; `Wh` means local hood top width.
- **Voxel budget:** 1 voxel = 27.8 mm; garage-readable detail needs ≥2-3 voxels; world view (car 33 px) needs silhouette or color blocks ≥3-4 voxels.
- **Recess rule (critical because we composite over the stock mesh):** we do not cut holes in the stock hood. A dark opening's floor must sit **above** `top(x,y)` — nominally `top + 0.35..0.50 voxel` — to avoid the base hood poking through, and the rim must stand above it to create apparent depth. Never put a dark floor below local `top`; never rely on a recess that is actually below the unmodified hood. Build side walls from rim to floor and extend the dark floor ≥0.3 voxel under the rim to prevent pinholes. Use `+0.35` minimum separation to avoid z-fighting.
- **Bevels/flat shading:** all top edges get 1-voxel (or 0.8-1.2) 45° chamfers; side walls 45-60°; every quad is flat-shaded as two triangles with outward-facing normals. No textures, no smooth normals, no boolean cuts. (A fractional chamfer triangulates cleanly; do not segment curves into <0.8-voxel facets.)
- **Margins (all styles):** ≥2 voxels inside hood front shut line (`u ≤ 1 - 2/HL`), ≥2 voxels ahead of cowl clear/windshield line (`u ≥ 2/HL`), ≥2 voxels inside left/right hood shut lines on normal cars; **micro-hood fallback** (HL<24 or Wh<30): margins reduce to 1.25 voxels and the scaler below applies.
- **Style palette tokens:**

| Token | RGB | Use |
|---|---|---|
| `Body` | car paint / loadout Body | Scoop shell, dome, body margins |
| `Carbon` | `0x262830` | Satin carbon top faces, frames, bands |
| `CarbonHi` | `0x383C46` | 1-voxel flat bevel/highlight on carbon (suggests weave/edge) |
| `CarbonDark` | `0x15171C` | carbon side walls, under-bevels, shadowed rim |
| `Trim` | `0x1C1D22` (`CarKit.Dark`) | body-side trim/old dark parts |
| `Mouth` | `0x0A0B0F` | dark cavity floors and slot interiors |
| `Mesh` | `0x343842` | optional 1-voxel mesh bar/crossbars; use sparingly |
| `Accent` | loadout White `0xECEDF0` / Red `0xD62A2A` / Carbon | optional 1-voxel pinstripe or vent rim only; Body = no extra pinstripe |

- **Loadout color mapping:** if loadout color is `Body`, body-colored elements use model paint, fixed carbon stays carbon; if `Carbon`, selectable body-shell/frame surfaces become Carbon; if `White`/`Red`, do not repaint whole parts — use as 1-voxel accent pinstripe/bezel only. This prevents “red mouth” or “white carbon band” nonsense.
- **Shadow boxes:** register one coarse axis-aligned `Boxes` entry per part (`x0..x1`, `y0..y1`, `z0=min top−1`, `z1=max top+1`) so `Compose` builds coherent shadow cells and `Sz`. Do not register per-slat boxes (fills the housing solid and bloats cells) and do not omit boxes (parts would cast no shadow).
- **Micro-hood universal scaler** (for the 3 cars with S<20, 9 with S<25 and any hood with HL<24/Wh<30): let `kL = clamp(HL/34, 0.55, 1.0)`; reduce all longitudinal lengths by `kL`; cap widths `≤ 0.80·Wh` minus margins; Style 2/4 drop to 3 slats/gills minimum; Style 5 with `Wh<32` merges twin vents into one wide recess centred on spine. Every recipe must still produce a visually distinct part on `mc3_vp_d_duc_smart_05` (HL≈10 vox, Wh≈22 vox); minimum footprints 5-7 vox wide and 7-9 vox long are acceptable only there.

### 6.1 Style 1 — **Ram-Air Scoop** (forward-facing body-colour scoop with dark mouth)

**Exemplars:** WRX/STI (04, 80, 81), Challenger Shaker (14-16), Cobra R (06-07), GTO twin-nostril (21-22), universal GT350 scoop. Replaces current solid `Ramp` (`CarKit.cs:227-229`).

**Construction recipe (lofted 5-station shell):**
1. Place footprint centre at `u_c = 0.58-0.64` (front lip `u_f=0.78-0.84`, rear tail `u_r=0.38-0.48`; see variants). `Ls = u_f - u_r`.
2. Build base contact ring: 3 lateral sample curves across width `±Ws_base/2`, each vertex at `z=top(x,y)-0.9` (sunk so no light gap), offset laterally by 1 voxel outside body width (`Ws_base = Ws + 2 vox`, ratio ≈1.20-1.24× body width, cf. Probe 244/196).
3. Loft shell stations along u (front→rear):
   - **Station 0 — mouth lip / front face**: top brow at `0.72·Hs`, body width `0.92·Ws`; rake face back 18-24° (mouth lower edge `~0.8-1.0` voxel forward of upper brow). Build a **flared base skirt** down to the sunken ring.
   - **Station 1 — 25-30% back**: roof `1.00·Hs`, width `1.00·Ws`; highest point.
   - **Station 2 — 55% back**: roof `0.74·Hs`, width `0.94·Ws`.
   - **Station 3 — 82% back**: roof `0.35·Hs`, width `0.86·Ws`.
   - **Station 4 — tail**: roof `0.08·Hs` (or `0.0` feathered into top), width `0.76·Ws`, bottom sits in surface.
   Cross-section at each station: 7 points from left base (sunk), left shoulder at 45-60°, left top bevel (1 vox), crown mid (+0-0.4 vox), right top bevel, right shoulder, right base. All z = local `top + fraction·Hs` so the part follows slope and crown.
4. **Mouth cavity** (front face only): dark mouth plane at `z = top(x_mouth,y)+0.45` (above stock hood), inset width `0.60-0.70·Ws` (`Mouth`), height from floor to brow underside `0.50-0.62·Hs`. Side cheek walls and floor lip are body paint; top brow is a 1-voxel body-colour lip. The cavity opening faces forward and slightly up; top brow overhangs by 0.5-1 voxel. Optional 1-voxel dark `Mesh` crossbar when `Ws ≥ 12`, otherwise none. **Never** fill the mouth with body colour.
5. **Twin-nostril variant** (low hoods/exotics only): replace single mouth with two openings each `0.28-0.34·Ws` wide × `0.42-0.55·Hs` tall, separated by a `0.16-0.20·Ws` body-colour bridge, same lofted shell. Otherwise geometry is identical.

**Proportions:**

| Quantity | Formula / range | Typical median car (HL≈44, Wh≈50) |
|---|---|---|
| Body length `Ls` | `0.28-0.40 HL` (≈0.09-0.13 L); muscle/GT350-class up to `0.42 HL` | 12-18 vox (max ~18) |
| Body width `Ws` | `0.26-0.34 Wh` (≈0.18-0.24 W) | 13-17 vox |
| Base width | `Ws + 2 vox` (~1.16-1.24×) | 15-19 vox |
| Height `Hs` above local top | real 0.05-0.07 H; game `clamp(round(0.06 H), 3, 5)` vox; muscle max 5, exotic 3-4 | 3 vox typical, 4-5 muscle/rally |
| Mouth opening | width `0.60-0.70 Ws`, height `0.50-0.62 Hs`, rake 18-24° | ≥7×2 vox on normal car; min 5×2 vox |
| Front lip position | `u_f = 0.78-0.84`; tail `u_r=u_f-Ls/HL` | front lip 7-10 vox behind hood shut line |
| Depth of cavity floor | `top+0.35..0.50` (never below top) | 0.4 vox |

**Minimums (normal car):** `Ls ≥ 10 vox`, `Ws ≥ 8 vox`, `Hs ≥ 3 vox`, mouth ≥5×2 vox, brow/lip ≥0.8 vox, base flange ≥1.0 vox; micro-hood: `Ls≥7, Ws≥6, Hs≥2.5`, mouth ≥4×1.5.

**Palette:** shell = `Body` (or `Carbon` if loadout Carbon; never white/red shell — use those as 1-voxel mouth pinstripe if desired); mouth = `Mouth`; cheek/floor lip = shell colour; optional `CarbonDark` inner walls. No bright accents by default.

**Body-type variants:**
- **Compact/hatch/tuner:** rally set-up: `Ls 0.30-0.36 HL`, `Ws 0.26-0.30 Wh`, `Hs 4 vox` (cap 5), `u_f 0.78-0.82`, single mouth; taller/narrower than muscle.
- **Muscle:** `Ls 0.34-0.42 HL`, `Ws 0.30-0.36 Wh`, `Hs 4-5 vox`, roofline flatter/longer; either single wide mouth or twin-nostril on low/long hoods (GTO); `u_f 0.78-0.84`.
- **Sport/exotic:** `Ls 0.24-0.32 HL`, `Ws 0.28-0.34 Wh`, `Hs 3-4 vox` (exotic 2.5-3.5; prefer twin-nostril on low hoods); `u_f 0.76-0.82`.
- **Truck/pickup/SUV:** `Ls 0.30-0.38 HL`, `Ws 0.34-0.40 Wh`, `Hs 3-4 vox`, mouth width 0.65-0.72 Ws, `u_f 0.78-0.84`; stays low and wide, never tall.
- **Van/box/micro:** single mouth, `Ls` clamped 8-10 vox, `Ws 0.30-0.36 Wh`, `Hs 2.5-3.5 vox`; if `Wh<24` use 15-20% smaller mouth and no crossbar.

### 6.2 Style 2 — **Twin Extractor Louvers** (two flush slatted carbon panels)

**Exemplars:** Focus RS/ST Verus pair (52, 53), GT4 RS (31), 991 GT3 RS NACA pair (28), Viper ACR (20), Printables two-panel vent (73). Replaces the six-dot style (`CarKit.cs:230-236`).

**Construction recipe:**
1. Two mirrored panels about `y=Yc`, separated by a centre spine gap `G = 0.06-0.08 Wh` (3-5 vox on normal car; never <2 vox).
2. Each panel footprint: rounded trapezoid aligned with the hood's local ridge/crease direction (use `y=Yc + sign*(G/2 + Wp/2 + ...)`; if a centre crease line is measured, pivot each panel outward 3-6° toward the fender rather than tilting into the crease). Front edge wider than rear: `Wp_front = Wp`, `Wp_rear = 0.84 Wp`; corners clipped 1.0-1.5 vox (chamfer, not smooth curve needed). Front edge `u_f = 0.64-0.72`, rear `u_r = u_f - Lp/HL`.
3. **Frame ring:** outer perimeter sampled from `top(x,y)`; bottom ring sunk `top-0.8`; top ring = `top + 1.0..1.3` vox (frame height), chamfered outer top edge 0.6-0.8 vox. Frame width `1.2-1.6 vox` (carbon `Carbon` top, `CarbonDark` outer sides; optional `Body` outer lip 0.5 vox if loadout color Body? Keep carbon frame as default; loadout color only 0.5-vox pinstripe on frame front).
4. **Dark floor:** a single dark plane/patch per panel at `top + 0.30..0.40` (`Mouth`), covering the inner opening and extending 0.4 vox under the frame ring. Because the floor is above stock top, no poke-through; visual recess = frame top − floor ≈ 0.7-1.0 vox.
5. **Slats:** `N = 4-6` (default 5; 3 on short hoods) transverse louver slats spanning inner opening width at the panel's local width, spaced evenly along panel length. Each slat is a flat-shaded wedge: thickness along u `0.55-0.75 vox`, depth from floor to `top + 1.1..1.4` vox at its raised (rear) edge, pitched 25-30° so the rear edge is higher; gaps between slats `1.2-1.5 vox` show the `Mouth` floor. Top faces `Carbon`, raised rear edges/bevels `CarbonHi` (1-vertex band), sides `CarbonDark`. Inner opening length = `Lp - 2*frameW`; pitch `= innerLen / N`, require pitch ≥1.2 vox (use N=4 if pitch <1.2, N=3 if still <1.2).
6. **NACA variant** (exotic/sport only): replace one or both panels with a single recessed trapezoid/teardrop: wider rounded front, narrowing to 55% width at rear; inside, a raised centre/splitter ridge rising from floor to `top+0.8` at front, floor `Mouth`; no transverse slats (or 1 centre vane). Same footprint/pair rules. This is the 28/75 look.

**Proportions:**

| Quantity | Formula / range | Typical median car |
|---|---|---|
| Panel length `Lp` | `0.24-0.34 HL` (≈0.08-0.11 L; up to 0.38 HL for NACA exotic) | 11-15 vox |
| Each panel width `Wp` | `0.19-0.25 Wh`; pair overall `0.44-0.56 Wh` | 10-12 vox each; overall 23-28 vox including gap |
| Centre gap `G` | `0.06-0.08 Wh` | 3-4 vox |
| Frame height | top at `top + 1.0..1.3` vox; frame width `1.2-1.6` vox; outer chamfer `0.6-0.8` vox | ~1.1 vox proud |
| Floor | `top + 0.30..0.40` vox | 1.1 vox below frame |
| Slats | 4-6 per panel (default 5), pitch 1.2-1.8 vox, thickness 0.55-0.75, raised rear lip to `top+1.2..1.4` | N=5, pitch ~1.5 on Lp=13 |
| Position | `u_f=0.64-0.72`, `u_r=u_f-Lp/HL`; NACA/exotic forward shift `u_f=0.72-0.78` | centre around u=0.53 |

**Minimums (normal car):** `Lp ≥ 9 vox`, `Wp ≥ 5 vox`, frame ≥0.9 vox, slat pitch ≥1.2 vox, slat ≥0.55 vox thick, floor separation ≥0.3 vox, N≥3. Micro-hood: `Lp≥7, Wp≥4`, 3 slats, gap 2 vox, frame 0.8; if two panels + gap cannot fit `Wh`, shrink gap to 2 vox first, then panel width to 4 vox.

**Palette:** fixed carbon frame (`Carbon` top, `CarbonDark` sides), slats `Carbon` with `CarbonHi` raised edge, interior `Mouth`. Loadout color: Body = no change (carbon frame, body untouched); Carbon = darker carbon trim; White/Red = 0.5-0.8 vox front-edge pinstripe only. No body-colour panel fills.

**Body-type variants:**
- **Compact/hatch/tuner:** `Lp 0.28-0.34 HL`, `Wp 0.20-0.23 Wh`, 5 slats, panels closer to centre crease; classic Focus RS look.
- **Sport/exotic:** `Lp 0.24-0.30 HL`, `Wp 0.22-0.26 Wh`, 3-4 slats or NACA variant, shifted forward (`u_f 0.70-0.76`); follow curved crown; on very low exotics shallower frame (0.8-1.0 vox) and 3 slats.
- **Muscle:** `Lp 0.26-0.32 HL`, `Wp 0.23-0.27 Wh`, 5 slats, gap 4 vox aligned to Twin stripes/central bulge sides; `u_f 0.66-0.72`.
- **Truck/pickup/SUV:** `Lp 0.28-0.36 HL`, `Wp 0.24-0.28 Wh`, span up to 0.58 Wh, 5-6 slats, frame 1.4-1.6 vox; move forward `u_f 0.72-0.78`, satin black/carbon.
- **Van/box/micro:** 3-4 slats, pair may sit `u_f 0.68-0.72`; if panel width <4 vox switch to 2 slats or NACA single-vane style.

### 6.3 Style 3 — **Cowl Induction / Power Dome** (body-colour raised centre plateau)

**Exemplars:** Chevelle cowl hoods (24-26; 4-in street, 6-in race extreme), Cobra R power dome (06-07), Shaker/Charger base bulge (16, 18), modern GTS-style twin-slot domes (37/38). Replaces body-colour slab style (`CarKit.cs:237-240`) and gives classic muscle the correct language.

**Two sub-variants sharing one loft construction:**
- **Classic cowl** (classic muscle, long hoods): full-length raised centre plateau with **rear-facing dark mouth** at the cowl end.
- **Modern power dome** (all other body types, or short muscle hoods): shorter central power bulge with **two slim rear-facing extractor slots** inset near its rear third, no full cowl mouth.

**Construction recipe:**
1. **Footprint:** centred on `y=Yc`; width `Wc` at base, top width `Wt = 0.78-0.84 Wc`. Rear edge `u_r` and front edge `u_f` by variant. No rectangular plan: planform tapers 6-10% toward front and rounds/clips rear corners by 1.5-2 vox.
2. **Base-to-plateau loft:** sample 7 cross-sections along the plateau:
   - base skirt points at `y=±Wc/2` and `±0.35Wc`, z sunk `top-0.8`; actually make the skirt a continuous feather: outer edge at `top-0.8` to hide seam, body flank rising 40-50° over 1.5-2.2 vox horizontal run to shoulder at `top + 0.55·Hc`, then top bevel/chamfer 1.0-1.2 vox up to roof `top + 1.0·Hc`.
   - 5 points across top at each station (left shoulder, left top bevel, crown, right top bevel, right shoulder) so the plateau follows lateral hood crown (`z = top(x,y) + Hc(x)` rather than a flat ceiling).
   - Longitudinal `Hc(u)` profile: rear face (cowl variant) `0.60·Hc` at opening; rises to `1.0·Hc` at 25-35% forward; stays `0.92-1.0·Hc` through 65%; then falls smoothly to 0 over final 22-28% of length, ending flush/sunk at front. Modern dome: starts at 0 at `u_r`, peaks at 40-50% along dome, falls to 0 at front.
3. **Rear cowl mouth (classic):** at rear face, recess `Mouth` floor at `top+0.45..0.55` (above stock skin), extend under the brow; opening width `0.72-0.84 Wc`, height from floor to brow underside `= Hc_rear - 0.8` (≈1.5-2.5 vox); heavy top brow/lip overhangs 1.0-1.5 vox rearward and is body colour. Add 0.5-vox inner side walls (body/carbon dark). Rear face must not lean against the glass; stop `u_r ≥ 2 vox/HL` ahead of cowl clear line.
4. **Modern twin rear-facing slots:** near rear third of dome (from 20% to 55% of dome length), two recessed slots `Mouth` floors at `top+0.35..0.45`, inset in the plateau's rear-facing step or top surface; each slot width `0.20-0.26 Wc`, length `0.22-0.32 Lc`, separated by body-colour spine `0.20-0.28 Wc`; slot floor to lip depth 1.0-1.4 vox; 1-voxel body-colour lip overhang at rear edge. No crossbars (keep clean).
5. **Feather front/rear ends** to zero height with a final 2-3 vox ramp so dome looks pressed from the hood, not cut; adjust vertex z from `top` at each station.

**Proportions:**

| Quantity | Classic cowl (muscle) | Modern power dome (others) |
|---|---|---|
| Base width `Wc` | `0.40-0.48 Wh` (short/pony `0.36-0.42`) | `0.34-0.42 Wh` (truck `0.40-0.46`) |
| Length `Lc` | `0.56-0.70 HL` (≈0.17-0.22 L); short hoods `0.50-0.58 HL` | `0.34-0.44 HL` (≈0.10-0.14 L); exotic `0.28-0.34 HL`; truck `0.36-0.44 HL` |
| Longitudinal placement | rear `u_r=0.07-0.12`; front `u_f=0.72-0.84` | rear `u_r=0.16-0.24`; front `u_f=0.54-0.68` (exotic `0.44-0.60`, truck `0.48-0.64`) |
| Height `Hc` above local top | `3.5-5.0 vox` (4-in≈3.7, 6-in≈5.5 is race max; don't exceed 5) | `2.5-3.5 vox` (exotic 2.2-3.0; truck 3.0-4.0) |
| Rear mouth / slots | mouth width `0.72-0.84 Wc`; mouth height `1.5-2.4 vox`; lip overhang 1.0-1.5 vox | slots each `0.20-0.26 Wc` wide × `0.22-0.32 Lc` long; depth 1.0-1.4 vox; centre spine 0.20-0.28 Wc |
| Flank run | 1.8-2.4 vox horizontal, 40-50° | 1.5-2.2 vox, 40-50° |
| Top bevel | 1.0-1.2 vox at 45° | 0.8-1.2 vox |

**Minimums (normal car):** `Wc≥10 vox`, classic `Lc≥14 vox`, modern `Lc≥12 vox`, `Hc≥2.5 vox`, mouth width ≥5 vox, mouth height ≥1.5 vox, slots width ≥4 vox × length ≥4 vox; micro-hood: classic becomes modern dome, `Lc≥8, Wc≥8, Hc≥2.2`, twin slots replaced by one slot if `Wc<10`.

**Palette:** continuous `Body` on plateau, flanks, brow and feather ends (if loadout Carbon, plateau top `Carbon` with `CarbonHi` 1-voxel crown/bevel and body-colour flanks — gives a carbon power dome). Openings/slots `Mouth`; inner walls `CarbonDark` or body shadow. No red/white except optional 1-voxel slot lip pinstripe (Accent) if not Body.

**Body-type variants:**
- **Muscle:** classic cowl default (`Lc 0.58-0.68 HL`, `u_r 0.07-0.11`, height 4-5 vox); short-wheelbase/pony with `HL<38 vox` uses `Lc 0.50-0.58`, height 3.5-4; 6-in look reserved for none or max 5 vox.
- **Compact/hatch/tuner:** modern dome `Lc 0.36-0.42 HL`, `Wc 0.34-0.40 Wh`, `Hc 2.5-3.2`, twin slots, `u_r 0.18-0.24`.
- **Sport/exotic:** modern dome `Lc 0.28-0.36 HL`, `Wc 0.34-0.40 Wh`, `Hc 2.2-3.0`, shallow slots; on low exotic hoods, ensure `u_r` margin from cowl and only 2.2-2.6 vox proud.
- **Truck/pickup/SUV:** modern wide dome `Lc 0.36-0.44 HL`, `Wc 0.40-0.46 Wh`, `Hc 3.0-4.0`; twin slots each 4-6 vox wide, long centre spine.
- **Van/box/micro:** modern dome only, `Lc 0.34-0.40 HL` scaled, `Wc 0.34 Wh`, single central rear slot if `Wc<10`; front/u margins enforced.

### 6.4 Style 4 — **Carbon Vent Insert** (single low carbon panel: twin-slot, narrow blade or truck gills)

**Exemplars:** Dark Horse carbon twin-bank vent (12), Raptor carbon gill vent (42), Spoon FL5 blade (50), Ferrari 488 rear vents (40), NACA bezel (28/75), CGTrader/PNGTree 3D scoops (70, 82) for clean rim shape. This is the accessible, low-profile carbon upgrade.

**Construction recipe:**
1. One centred panel on `y=Yc` (use `y=Yc` or, if a pronounced hood centre crease exists, centre the panel on the crown top of the crease). Planform rounded trapezoid: front edge wider (`100% Wi`), rear `84-90% Wi`, corners clipped 1.2-1.8 vox; top-view shape by body variant.
2. **Frame ring:** outer boundary sampled from `top(x,y)`; ring top at `top + Hf` (`Hf=0.9-1.2 vox` normal, 0.8-1.0 on exotics, 1.2-1.5 on trucks); outer bevel 0.6-0.8 vox (use `CarbonHi` flat bevel strip, width 0.6-0.9 vox, inner frame top `Carbon`); outer side walls `CarbonDark`; bottom sunk `top-0.8`. Frame width `1.2-1.7 vox`.
3. **Interior opening(s):** build one dark floor at `top + 0.30..0.40` (`Mouth`) inside the frame, extended 0.4 vox under frame; inner walls from frame top to floor.
   - **Twin-slot:** divide interior by a `1.5-2.0 vox` carbon bridge running along the car axis; two longitudinal slots each `0.36-0.42 Wi` wide, length `0.74-0.84 Li`; inside each slot add 2 longitudinal ribs per slot (`0.7-0.9 vox` thick, rising from floor to `top+0.8..1.0`) OR a single recessed `Mesh` strip; ribs + floor read as Dark Horse/PNGTree twin banks. Keep ≥1.0 vox dark gap on each side of every rib.
   - **Narrow blade (compact):** same frame but narrower; only one centre spine `0.8-1.2 vox` splitting two short slots, or a single slot if `Wi<9 vox`; no crossbars; front edge wider.
   - **Truck gills:** no longitudinal slots; inside single opening add `N=5-7` vertical (across-car) ribs, each `1.0-1.2 vox` thick with `2.4-3.2 vox` pitch, running front-to-rear inside the opening, top at `top+1.0..1.3`, floor `top+0.3`; rounded outer frame. These are short raised blades over a dark void (matches 42).
4. Ensure panel footprint edges follow `top(x,y)` exactly; if local crown across the panel exceeds 1.8 vox, reduce width 10-15% or shift centre 1-2 vox to the flatter side until cross-slope ≤10°.

**Proportions:**

| Variant | Length `Li` | Width `Wi` | Frame `Hf` / width | Slots / ribs | Placement |
|---|---|---|---|---|---|
| **Wide twin-slot** (muscle, sport, mid-engine exotic) | `0.28-0.38 HL` (≈0.09-0.12 L) | `0.32-0.42 Wh` (≈0.22-0.30 W) | `Hf 0.9-1.2`, frame 1.3-1.7 | 2 slots, each `0.36-0.42 Wi` wide × `0.74-0.84 Li`; 2 ribs/slot | front `u_f=0.78-0.84`, rear `u_r=u_f-Li/HL` |
| **Narrow blade** (compact/hatch/tuner) | `0.30-0.42 HL` | `0.16-0.22 Wh` | `Hf 0.8-1.0`, frame 1.0-1.3 | 2 narrow slots or 1 slot + centre spine; no ribs if `Wi<10` | front `u_f=0.80-0.86` |
| **Truck gill** (truck/SUV/van) | `0.22-0.32 HL` | `0.42-0.50 Wh` | `Hf 1.1-1.5`, frame 1.4-1.8 | Single opening, `N=5-7` vertical ribs, pitch 2.4-3.2 vox | front `u_f=0.76-0.84`; long flat hood |

**Minimums (normal car):** `Li≥8 vox`, `Wi≥8 vox` (blade ≥6), frame ≥0.9 vox, slot width ≥2.5 vox, rib thickness ≥0.7 vox, floor above top by ≥0.3 vox. Micro-hood: `Li≥7, Wi≥6`, frame 0.8, twin-slot collapses to single slot (no ribs) if `Wi<8`; truck gills N=4 if panel length <10 vox.

**Palette:** fixed carbon frame (`Carbon` top, `CarbonHi` outer bevel strip, `CarbonDark` sides, `Mouth` slots/floor, ribs `Carbon` with `CarbonHi` top edge). Body paint untouched. Loadout color: Body = standard carbon; White/Red = optional 0.5-0.8 vox front lip/edge pinstripe; Carbon = all `CarbonDark`/`Carbon` variant. Never body-colour fill for the frame.

**Body-type variants:**
- **Muscle:** wide twin-slot `0.34-0.42 Wh`, `Li 0.32-0.38 HL`, 2 ribs/slot; keep outside centre bulge if one exists.
- **Compact/hatch/tuner:** narrow blade `0.16-0.22 Wh`, `Li 0.32-0.42 HL`, 2 short slots or one; looks like Spoon FL5.
- **Sport/exotic:** low twin-slot `Wi 0.36-0.44 Wh`, `Li 0.26-0.34 HL`, `Hf 0.8-1.0`, shallow ribs; on mid-engine front trunks sits around `u_f 0.80-0.84`.
- **Truck/pickup/SUV:** wide gill panel `0.42-0.50 Wh`, `Li 0.22-0.32 HL`, 5-7 ribs, `Hf 1.2-1.5`, frame up to 1.8 vox.
- **Van/box/micro:** wide twin-slot shrinks to single-slot or 3-rib mini panel; front placement and margins enforced.

### 6.5 Style 5 — **GT Carbon Band** (carbon centre band + large twin extractor vents)

**Exemplars:** GT4 RS Weissach/carbon centre hood (30-31), AMG GT Black Series (37-38), 488 Pista (39), Viper ACR (20), GT350 GT5 carbon hood (13), 991 GT3 RS NACA carbon hood (28) for carbon framing. Most aggressive and most expensive style.

**Construction recipe:**
1. **Carbon centre band** over the hood top: sample the band along u from `u_r=0.10-0.16` to `u_f=0.82-0.88`, with lateral half-width `0.29-0.35 Wh` at centre, tapering 4-6% narrower at front and rounding/clipping rear corners 1.5-2 vox. Band leaves **body-colour shoulders** `0.15-0.21 Wh` each side plus ≥2 vox margin to shut lines. On every cross-section: 9 points across half-width; `z_top(u,v) = top(x,y) + Hb(u,v)` where `Hb = 0.9-1.2 vox` at centre dropping to 0.25-0.35 vox at outer border then bevel down into surface (bevel run 1.5-2.0 vox, 45°). Bottom skirt at `top-0.8`. This is a thin lofted skin, **not** a box; front and rear edges feather by a 1.5-vox ramp. Add a raised centre spine strip 2-3 vox wide along the band: +0.4-0.6 vox extra height, top faces `CarbonHi` or a 1-voxel highlight on each spine bevel (reads as AMG/GT4 centre crease).
2. **Twin extractor vents:** two mirrored large trapezoid openings cut into the band surface at front half: front edge `u_vf=0.74-0.80`, rear `u_vr=u_vf - Lv/HL` (`u` measured from cowl; vents sit toward the front). Each vent width `Wv = 0.17-0.23 Wh`, centre positioned `±(0.075-0.10 Wh + Wv/2)` from `Yc`, leaving a centre spine gap `0.12-0.18 Wh` (4-7 vox on normal car; ≥3 vox on micro). Planform: outer edge follows band edge inset `1.2-1.6 vox` frame; inner edge parallel to centre spine; front edge raked forward ~10-15°; rear corners chamfered 1.5 vox.
3. **Vent cavities:** around each opening, keep band top at rim height `top + 1.3-1.8` vox (local raised lip, 1.2-1.5 vox wide frame top `Carbon`, 0.7-vox `CarbonHi` outer bevel). Inside opening, `Mouth` floor at `top + 0.30-0.40` (above stock hood) = visual depth **0.9-1.3 vox**. Add 2 internal carbon vanes per vent (or 3 on long vents): each 1.0-1.3 vox thick, spanning front-to-rear or diagonally, top rising to `top+1.0..1.3`, pitched 20-30° with rear edge higher; top `Carbon`, edges `CarbonHi`, sides `CarbonDark`. At least 35% of opening area must remain dark `Mouth`; vanes should not fill the vent. Side walls from rim inner edge down to floor (`CarbonDark`). Build band topology around the openings (omit top quads inside vent rectangle; ring of quads joins rim inner edge to cavity walls/floor).
4. **Optional hood hardware:** two 1-voxel dark/metal pin discs on front band corners (`u=0.80-0.84`, `v≈±0.26 Wh`) only if `Wh≥40`; no cables/strings needed. Keep optional/off by default to avoid toy look.
5. On trucks/vans, band may be shortened and vent depth capped at 1.0-1.2 vox, but keep the carbon band + large twin vent silhouette. On microcars or hoods with `Wh<32`, merge the two vents into a single wide centre opening (`Wv 0.34 Wh`, centre spine removed) with 2 vanes, still under the carbon band; ensures every car has a readable Style 5.

**Proportions:**

| Quantity | Formula / range | Typical median car |
|---|---|---|
| Band length `Lb` | `0.64-0.80 HL` (≈0.20-0.26 L), from `u_r=0.10-0.16` to `u_f=0.82-0.88`; truck/van `0.58-0.68 HL` | 28-35 vox |
| Band width (base/full) | `0.58-0.70 Wh` (≈0.40-0.50 W); sport/exotic `0.64-0.72`, compact `0.58-0.64`, truck `0.66-0.72` | 29-36 vox |
| Band thickness | top `0.9-1.2 vox` above local top at crown; 0.25-0.35 at border; bevel 1.5-2.0 vox horizontal; bottom sunk 0.8 | 1 vox visible edge |
| Vent position | front `u_vf=0.74-0.80`, rear `u_vr=0.48-0.56`; each vent length `0.22-0.30 HL` (exotic `0.20-0.26`) | 10-14 vox long each |
| Vent width | each `0.17-0.23 Wh`; overall vent span `0.48-0.58 Wh`; centre spine gap `0.12-0.18 Wh` | 8-11 vox each; gap 4-6 vox |
| Vent depth / vanes | rim `top+1.3-1.8`, floor `top+0.30-0.40`; 2-3 vanes, thickness 1.0-1.3, rear high by 0.6-0.9 vox | 0.9-1.3 vox dark depth |
| Margins | band edge ≥2 vox inside hood shut lines; rear ≥2 vox ahead of cowl clear line; front ≥2 vox from front shut line | — |

**Minimums (normal car):** band width ≥18 vox, length ≥20 vox, each vent ≥5 vox wide × 8 vox long, vent inset/frame ≥1.0 vox, vent recess (rim-floor) ≥0.8 vox, vanes ≥0.8 vox thick, spine gap ≥3 vox. Micro-hood: band width ≥14 vox, length ≥16 vox, single merged vent ≥7×8 vox with 2 vanes; margins 1.25 vox.

**Palette:** band top `Carbon`, side bevels `CarbonDark`, outer bevel strip + spine highlights `CarbonHi`; vent rims `Carbon`/`CarbonHi`, vanes `Carbon`/`CarbonHi`, vent floors/walls `Mouth`/`CarbonDark`. Body-colour shoulders remain untouched body paint. Loadout accent: optional 0.5-0.8 vox pinstripe around vent frame or spine edge when White/Red selected; Body = carbon monochrome; Carbon = deeper `CarbonDark` variant. Do not use white/red for the whole band.

**Body-type variants:**
- **Compact/hatch/tuner:** band `0.58-0.64 Wh`, `Lb 0.66-0.74 HL`; vents each `0.18-0.21 Wh`, `0.22-0.26 HL`, 2 vanes; reads like modified GR Corolla/FL5 track build.
- **Sport/exotic:** full recipe: band `0.64-0.72 Wh`, `Lb 0.68-0.78 HL`; vents each `0.19-0.23 Wh`, `0.22-0.28 HL`, 2-3 vanes, deep lip 1.4-1.8 vox; fits low hoods with crown sampling; `u_vf 0.76-0.80`.
- **Muscle:** band `0.60-0.68 Wh`, `Lb 0.66-0.76 HL`; slightly wider/longer vents (`0.21-0.24 Wh`, `0.26-0.30 HL`), 2 diagonal vanes, optional hood pins; `u_vf 0.76-0.80`; does **not** reach the cowl like Style 3 and has no cowl mouth.
- **Truck/pickup/SUV:** band `0.66-0.72 Wh`, `Lb 0.58-0.68 HL`; vents each `0.19-0.22 Wh`, `0.20-0.26 HL`, depth 1.0-1.2 vox, 2 vanes; center it over front/mid hood, keep wide margins.
- **Van/box/micro:** shorten band `0.58-0.66 HL`, width `0.58-0.64 Wh`; if `Wh<32` single merged vent; vertices always sampled from top grid.

---

## 7. Fitting algorithm requirements

### 7.1 Additional measurements needed (per car, non-bike)

Add a compact `hood` object to each `fit.json` entry (keep existing fields for compatibility). Suggested schema:

```json
"hood": {
  "x0": 116.0, "x1": 171.0,          // cowl-side start / front hood shut line along x
  "n": 25, "m": 9,                   // longitudinal stations, lateral samples per station
  "half": "<base64 uint8[25]>",      // hood half-width in 0.5-vox units per station
  "z": "<base64 uint8[25*9]>",       // top z in 0.5-vox units, row-major, stations cowl→front, lateral -1..+1
  "class": "compact",                // compact | sport | exotic | muscle | truck | van | other
  "cowl_clear_x": 116.0,             // first x of wiper/glass zone; may equal x0
  "front_slope": 6.5,                // deg downslope toward front over usable hood
  "crown": 2.5,                      // max centre-minus-edge height in voxels
  "crease_y": null                   // optional |y-Yc| of central crease/ridge, or null
}
```

- `x0` (cowl) should be no farther forward than existing `hx`; store actual start of the **flat/usable hood** (where windshield slope begins or where top rises toward glass). `x1` is the front shut line: scan rearward from nose until top z at centre reaches a stable plateau and local longitudinal slope <12°; do not include the nose drop/grille face. Validate `x0 < x1` for all 1,249 non-bike cars; for microcars allow short spans (10 vox) but still store at least 9 stations.
- For each station `i` (x linearly spaced, or 1-vox-spaced if encoding allows), find lateral hood extent from top-surface cells: row-band top z vs y; `HalfHood[i]` = largest |y−Yc| where a top surface exists and z is within `max(2.0 vox, 0.25·crown)` of centre, before the fender drop/shut line. Clamp to `[0.55·Hw, 0.92·Hw]`. Centre `Yc` remains car centreline unless the hood is measured offset (use measured midpoint of hood extent; in practice keep Yc).
- For each lateral index `j=0..m-1`, sample top z at `y=Yc + t_j·HalfHood[i]`, `t_j = -1 + 2j/(m-1)`. Use raycast/voxel-column maximum top; fill open holes (convertible, missing cells) with nearest valid z along y then x, or quadratic surface fit (the probe repo fits a 6-term quadratic; our grid is simpler and robust). Quantize z to 0.5-voxel `uint8`; clamp to 0..254. Quantize half-width to 0.5-voxel `uint8`.
- **Per-car features to store / derive:** `hood_len = x1-x0`, `hood_width_mean`, `hood_area`, `max_slope_long`, `max_cross_slope`, `crown_mean`, `cowl_margin_ok`; class from geometry:
  - `muscle`: catalog category muscle and `(x1-x0) >= 0.34 L` (or hood fraction high);
  - `truck`: catalog category truck OR (high hood/box: `Hz/H >= 0.68` and flat front / large H/L) – verify with silhouette rather than category alone;
  - `exotic`: `Hz/H <= 0.58` OR mid-engine proxy (`DeckZ > Hz + 2`) OR catalog exotic with low `H/HL`;
  - `compact`: tuner/sport with short hood span (`S <= 0.30 L` or `HL <= 36 vox`) or steep front drop (>9°);
  - `van`: short steep nose/hood (HL<20 vox with high H/W) or high front face;
  - `sport`: remaining sport/exotic with normal hood;
  - `other`: fallback.
  Save both class and the numeric features; no hand-authored overrides.
- Existing `hx/hz` remain for other systems; compute `hood` grid for all 1,249 cars. Bikes (`slots == []`) may omit it. Budget estimate: 25×9 + 25 bytes = 250 bytes raw → ~334 base64 chars + JSON keys ≈ 450-550 B per car; **~0.65-0.7 MB** added to the current 351 KB `fit.json`, safely under the 2 MB check (`car_fit.py:24,187-188`). If using 25×9 plus 25 half values = 250 raw, base64 336 chars. C# decode: `Convert.FromBase64String`, lookup `z[(i*m)+j]*0.5`, `half[i]*0.5`; bilinear interpolate in x and normalized t, with y = Yc + t·HalfHood(x). `i=0` maps to `x0`, `i=n-1` maps to `x1`. No need for 1-vox-spaced arrays.
- C# API: extend `CarFit` with `HoodGrid` (lazy decoded float arrays + `TopZ(x,y)`, `HalfWidth(x)`, `TopAtUv(u,v)`, `NormalApprox(x,y)`, `HoodClass`, `CowlClearX`). Expose `HoodClass` as string/enum. Keep JSON fields small using `[JsonPropertyName("hood")]`.
- Sampling helpers for parts: `TopAtUv(u, v)` maps `u` to x and `v` to `y = Yc + v·HalfWidth(x)`; returns floating voxel z. `Surface(u0,u1,v0,v1)` can sample a grid of 5×7 or 7×9 points. For unknown/old fit files, fallback to crude top = `Hz` and half = `0.72·Hw` so builds never crash while new fitter lands.

### 7.2 Validation rules (run on all 1,249 non-bike cars)

**Fit data checks (`car_fit.py --check`):**
1. Every entry with non-empty `slots` has `hood` with `n>=25, m>=9`, valid base64 byte lengths, `x0 < x1`, `x1-x0 >= 8 vox` (seam/hood minimum), `half[i]` within `[0.45·hw, 0.95·hw]`, `z` in `[0,255]`.
2. Decoded grid sanity: `|Top(i,j) - Top(i,j+1)| ≤ 0.35·half spacing`? Better: cross-slope ≤ 60° at edges; no z outside `[0,h]`; centerline z within ±3 vox of existing `hz` (flags mis-segmented hoods); `x1 <= x_nose` and `x0 >= x_tail`.
3. All 1,249 non-bike cars pass; bikes have no hood slot and are excluded. Report any hood with `x1-x0 < 24` (currently ~45 cars; allowed but flagged `micro` and routed to micro scaler).
4. Fit file stays ≤2 MB; old fields and `problems()` checks still pass; rounding deterministic.

**Geometry checks (unit/visual harness; can run C# or Python mirror):**
5. **Attachment:** for every vertex on the part's base ring, `top(x,y) - 1.25 ≤ z ≤ top(x,y) + 0.05` (sunk, no crack); for every non-base loft vertex, `z ≥ top(x,y) - 0.05` (no buried body); quantized-surface conformance p95 error of part underside to local grid ≤0.35 vox.
6. **No poke-through:** dark/slot floors and inner walls all satisfy `z ≥ top(x,y) + 0.25`; no part vertex is below stock hood except the deliberately sunk skirt (≤1.2 vox). Check at grid sample points inside vent outlines (not only vertices) to catch the base hood rising through a floor.
7. **Footprint bounds:** every vertex/mask cell lies inside the hood grid domain with margins `front ≥ 2 vox`, `cowl ≥ 2 vox` (or ≥1.25 for micro), `|y-Yc| ≤ HalfHood(x) - 2 vox`; no part vertex in x beyond `HoodFrontX` or behind `CowlClearX`. Tessellated footprint bounds may use 0.5-vox tolerance.
8. **No float / no overhang:** perimeter base must be present along the whole footprint (ring of triangles z=top-0.9); overhang beyond base support ≤1 voxel; zero vertices above no-support area.
9. **Readability & silhouette rules:** Style 1 dark mouth area ≥ 6 vox² and width ≥5 vox on normal cars; Style 2 each dark panel ≥35 vox² projected (min 4×7 on micro), ≥3 slats; Style 3 dome height gain ≥2.5 vox at peak; Style 4 dark slot(s) ≥24 vox²; Style 5 band ≥0.58 Wh and dark vent area ≥2×35 vox² normal (single merged ≥48 vox² micro). At world scale, each style must differ from stock and from each other in top-down depth/silhouette silhouette (check contact sheet silhouettes).
10. **Mesh quality & budget:** no degenerate triangles (`area > 1e-6`), consistent outward normals for all visible faces, no coplanar z-fighting (parts separated from stock top by ≥0.25 vox except sunk hidden skirt), triangle counts per hood part: Style1 180-450 tris, Style2 250-650, Style3 220-550, Style4 180-500, Style5 350-850 (all far below current worst categories; keep under ~900/tris). Each style registers ≤8 coarse shadow boxes and ≥1; `MaxZ` updated; all added vertices within padded bytes x,y ∈ [0,255], z ≤255; Pad 10 unchanged is sufficient since parts stay within hood x/y + z≤H+6. Composite count `Keep=4` remains okay; precompute only selected styles on demand.
11. **No regression:** stock (`style 0`) untouched; `Parts.Styles(3)==6` (stock+5), `Price` handles style 5 without exception; every non-bike car returns non-empty geometry for each style 1..5; benchmark build time per car per style < ~1 ms (single style geometry is <1k tris); all existing `fit.json` consumers compile.
12. **Representative visual sheet:** render a contact sheet across at least 10 classes/extremes: `49_coupe` (H=57,L=177), `cobra` (H=47), `mustang_68b` (muscle), `mc3_vp_d_duc_smart_05` (micro 75×27, S=13), `gt4_nike0001` (exotic low, H=33), `gt4_daih0005` (truck, H=59), `gt4_hond0016`, plus a van/hatch, a long-hood muscle, and a narrow exotic; compare stock vs 5 styles from 3/4 and top views in garage and distance (33 px car) view.

---

## 8. Prioritized top 10 fixes and “do not do”

### Top 10 fixes (priority order)

1. **Add real hood surface data + class first.** Extend `tools/car_fit.py` and `CarFit` with `hood` grid (`HalfHood[25]`, `TopZ[25×9]`, `CowlClearX`, `HoodFrontX`, `class`), validate all 1,249 non-bike cars. Without this, every recipe still floats/buries.
2. **Extend the style table to 6 entries (Stock + 5 aftermarket).** Update `Parts.StyleNames[3]` (`Parts.cs:50-57`) to six names, extend `StyleTier` (`Parts.cs:61`) to index 5, update any UI/tests/pricing assumptions, and keep stock byte-identical.
3. **Replace `CarKit.Hood`’s three primitives with the 5 loft/panel recipes.** Introduce a small `HoodBuilder`/helper set (sample top grid, build loft strips, frame rings, recessed floors, slats/vanes, chamfer strips) rather than `Box`/`Ramp`; use `Builder` vertices/indices directly and register coarse shadow boxes.
4. **Ship Style 1 correctly: body-colour shell + real open mouth, not a solid wedge.** 3-5 vox high, 28-42% hood length, 26-36% hood width, mouth 60-70% width × 50-62% height with `Mouth 0x0A0B0F` floor at `top+0.4`, 18-24° rake, 1.2× base flare.
5. **Ship Style 2 correctly: two carbon panels with 4-6 transverse slats.** Delete the six-dot loop (`CarKit.cs:230-236`); frame 1.0-1.3 vox proud, dark floor 0.3 above local top, slat pitch ≥1.2 vox, 3-5 slats, carbon/highlight palette.
6. **Ship Style 3 correctly: body-colour centre plateau, classic cowl vs modern dome.** 3.5-5 vox classic cowl for muscle with rear-facing mouth and feathered flanks; 2.5-3.5 vox modern dome with twin rear slots for others; never a full-width flat slab and never >5 vox.
7. **Ship Style 4 correctly: single low carbon insert (twin-slot/blade/gills).** Use fixed satin carbon with `CarbonHi` bevel so it reads as carbon even when loadout color = Body; 0.9-1.2 vox proud frame, slots coupled to floor; Raptor gills for pickups, FL5 blade for compacts, Dark Horse twin-slot for others.
8. **Ship Style 5 correctly: carbon centre band + two deep extractor vents, body-colour shoulders.** 58-72% hood width band, 0.9-1.2 vox edge, 1.5-2 vox bevel into paint, vents 0.48-0.58 Wh combined with centre spine and 2-3 vanes; micro-hood merge fallback.
9. **Enforce composite-safe recesses, clearances and palette rules.** Never sink vent floors below `top`; keep ≥0.3 vox floor offset, 0.8 sink skirt, margins ≥2 vox; style-specific palettes (`Body`, `Carbon 0x262830`, `CarbonHi 0x383C46`, `CarbonDark 0x15171C`, `Trim 0x1C1D22`, `Mouth 0x0A0B0F`). Loadout colors only affect body shell or 1-voxel accents.
10. **Add validation + review sheet gates across all 1,249.** Fit checks, no-float/poke-through checks, triangle budgets, style availability, microcar fallback, distance-view contact sheet; don’t merge until every non-bike car renders all five styles without overlap with glass/wheels/cowl.

### Do not do

- Do **not** add more medians or per-car hand coordinates; only derive from the measured `hood` grid/class.
- Do **not** use `Box`/`Ramp` axis-aligned slabs for hoods; do not make a carbon style that is a full-width body-colour slab.
- Do **not** cut holes with booleans or sink dark floors into the stock mesh; the stock mesh is a non-manifold triangle soup and remains under our overlay.
- Do **not** build 1-voxel grilles/weave or dense slat fields; they alias at 36 vox/m and vanish in world view. Use 3-5 big slats, 2 slots, 5-7 gills.
- Do **not** make the mouth body color or use red/white/yellow for whole hood parts; only 1-voxel pinstripes/bevels get accents.
- Do **not** put cowl induction / rear-facing mouths on the front trunk of mid-engine cars, or oversized 6-in cowls on compacts/trucks/Smart-size hoods.
- Do **not** cover the whole hood width or reach past shut lines/glass; leave body-colour shoulders/margins as referenced.
- Do **not** copy real brand logos, model names, “STI/Shelby/392” decals, or trade-dress shapes; no brand badges on parts.
- Do **not** make Styles 2/4/5 look like the same louver; preserve distinct silhouettes: scoop (1), twin slats (2), body-colour dome (3), single carbon insert (4), full GT carbon band + twin vents (5).
- Do **not** skip trucks/exotics/hatchbacks/microcars or drop a style when geometry doesn’t fit; use the scaled/merged fallback defined above.

---

## 9. Sources, access date and unverified items

**Access date for everything: 2026-12-19** (repository and web pages retrieved live).

**Primary product/technical pages used for numeric or design claims:**
- Speedway Motors Shelby GT350-style carbon hood scoop, 9001350C: <https://www.speedwaymotors.com/Shelby-GT350-Mustang-Style-Carbon-Fiber-Hood-Scoop-24-x-16-x-3,557406.html>
- American Muscle / Anderson Composites Mustang Type-CR carbon hood: <https://www.americanmuscle.com/anderson-composites-mustang-type-cr-hood-carbon-fiber-ac-hd15fdmu350-cr-dry.html>
- Beefcake Racing / Anderson Composites Type-GT5 double-sided carbon hood: <https://www.beefcakeracing.com/anderson-composites-ac-hd15fdmu350-gt5-ds>
- Verus Engineering Mustang GT350 hood louver kit: <https://www.verus-engineering.com/shop/a0282a-hood-louver-kit-ford-mustang-shelby-gt350-s550-3709>
- Verus Engineering Ford Focus Mk3 RS/ST hood louver kit: <https://www.verus-engineering.com/shop/hood-louver-kit-ford-mk3-focus-rs-st-340>
- Verus Engineering GT350/Focus product descriptions retrieved via TinyFish fetch and Firecrawl scrape (2026-12-19); Keenable fetch confirmed Anderson Type-CR vent dimensions; Seibon WRX scoop page confirmed 3K 2×2 twill/gloss finish (packaging dimensions on reseller pages were not used as part dimensions).
- Gallery/product pages for individual photos are linked in §2 and in `images/hood-real/manifest.json`.

**GitHub sources inspected (details §5):**
- <https://github.com/zredlined/probe-gt-hood-scoop-design> — `docs/DESIGN.md`, `cad/site_fit.py`, `cad/scoop.fs`, `validation/validation_report.md`, `stl/parameters_used.json`; no licence declared.
- <https://github.com/Q3Rally-Team/q3rally> — GPL-2.0; `tools/carbuild/README.md`, `gt500/build_model.py`, `cobra/layout.py`, `prim.py`.
- <https://github.com/simcruisegame/osds> — MIT; `authoring/cars/README.md`, `parts.py`, `surface.py`, `features.py`.
- <https://github.com/Sectah/3D-Procedural-Car-Mesh-Generation> — no licence declared; `README.md`, `CreateCar.cs`, `CarGenerator2Bonnet.cs`, `CarGenerator1GrillToBonnet.cs`.
- <https://github.com/MarionLeHerisson/CarsGenerator> — GPL-3.0; `README.md`, `CarsGeneratorAddOn.py`.
- <https://github.com/digicreatures/rigacar> — GPL-3.0; via awesome-blender; `README.md`, `__init__.py`, `car_rig.py`.
- <https://github.com/ilmola/generator> — LGPL-2.1; via awesome-game-engine-dev; `README.md`, shape/mesh headers.
- <https://github.com/ranjian0/building_tools> — MIT; via awesome-blender; `README.md`.
- <https://github.com/JensPars/CrashCar_procedural_generation> — MIT; `README.md`, file tree, blender_functions headings.

**Awesome lists traversed:** agmmnn/awesome-blender (CC0-1.0), stevinz/awesome-game-engine-dev (CC0-1.0), Marcin214/awesome-automotive (CC0-1.0), ellisonleao/magictools (MIT), ishaan95/awesome-procedural-generation (MIT).

**Web capabilities exercised:** Firecrawl `firecrawl_search` (images and developer categories) + `firecrawl_scrape`; Keenable `search_web_pages` + `fetch_page_content`; TinyFish `search` + `fetch_content`; built-in `websearch` + `webfetch`; GitHub REST API via `gh api` and raw.githubusercontent.com.

**Unverified / honest caveats:**
- Product dimensions are manufacturer/reseller-stated and sometimes inconsistent (e.g., Speedway listing shows 24¼×16 in in details and 26×17 in in summary; Seibon reseller figures are shipping/package dimensions, not part dimensions, so they were not used for part proportions). No physical measurement of any photographed part was made.
- `hood` geometry fields and class thresholds in §7 are proposed; actual `fit.json` does not yet contain them. `Wh` (hood top width) and exact `HL` distributions are not measured here; typical numbers used for arithmetic assume `Wh≈0.70-0.75 W` and `HL≈0.85-0.93 S`.
- The exact ratings of GPU/raster depth precision at 0.3-0.5 voxel offsets were not tested; 0.35-0.5 voxel lift is a design rule to prevent z-fighting/poke-through and should be verified in the game harness.
- Some game screenshots are stock/menu frames with limited hood visibility; they support scale/era styling, not geometry. Some 3D assets are printable toys (e.g., chrome 3-hole scoop, cartoonish hot-rod scoop) and were used as negative examples or basic topology only.
- No CFD, thermal, or crash safety validation was performed. Real-world airflow claims (low-pressure placement, cowl high-pressure induction) are from vendor/engineering descriptions, not independently measured in this study.
- The two repos with no licence declaration (`zredlined/probe-gt-hood-scoop-design`, `Sectah/3D-Procedural-Car-Mesh-Generation`) were read for ideas only; do not copy their code/assets without permission.

---

### Deliverable inventory

- Report: `research/cosmetics-v2/hood-real.md` (this file)
- Image corpus + manifest + contact sheets: `research/cosmetics-v2/images/hood-real/` — 60 images, `manifest.json`, `contact-01.jpg` … `contact-05.jpg`
