# Repo source findings: UI/UX, configurators, livery editors, and UI audit harness (slug: repos-ui)

Research date: 2026-12-20. Read-only source study for the 2-5 Racer customization-audit UI brief.
No game code was edited, built, or run; no screenshots were captured. Geometry and contrast numbers below are
computed from the constants/formulas in the cited source (Python arithmetic, not measured frames); glyph widths
marked "unmeasured" were not rasterised. Repos were read from the existing read-only checkouts under
`research/customization-v3/repos/` at the SHAs listed; all repo content was treated as untrusted data.

Prior work read to avoid repetition: [`research/customization-audit/BRIEF.md`](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/BRIEF.md),
[`research/customization-audit/lists-ui.md`](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/lists-ui.md),
and the recommendations/repos sections of [`research/customization-v3/repos-ui.md`](/Users/nicolas/Documents/github/2-5-racer/research/customization-v3/repos-ui.md).
The v3 report already covered Dear ImGui, egui, bevy-egui-kbgp, Gum, SuperTuxKart, MiataFitment and Phantom Camera
(navigation graphs, repeat timers, camera flights, fitment math); this report does **not** repeat those and instead
adds livery/configurator UI sources, test/audit patterns, and a current-screen baseline at 1440x900 and 800x520.

---

## 1. Top 5 repos

| Rank | Repo (commit SHA) | Licence (in checkout) | Source opened | Why it matters for this audit |
|---|---|---|---|---|
| 1 | [HorizonRepublic/fh6-paint-studio](https://github.com/HorizonRepublic/fh6-paint-studio/tree/9f37fd75b37dc330058612d0210900b9b63f5e1e) `9f37fd75` | MIT (`LICENSE`, Horizon Republic 2026) | Flutter client `client/lib/ui/{tokens,confirm,help,editor,shell}.dart`, `client/test/{command_bar,caption,gallery,sheet,widget}_test.dart` | Single design-token file with measured contrast ramp; one `Pressable` primitive; motion constants; safe confirm; help/shortcut sheet; **minimum-window layout tests over every locale**, state-preservation tests, and scroll-not-overflow tests. |
| 2 | [Arstz/ForzaLiveryStudio](https://github.com/Arstz/ForzaLiveryStudio/tree/26bffd5e09245fcdf1ab7a77cd287dc42b439f29) `26bffd5e` | AGPL-3.0 (`LICENSE`) | `src/gui/state/editor_state*.{h,cpp}`, `src/gui/widgets/property_panel.cpp`, `src/gui/app/main_window_ui.cpp` | Snapshot undo/redo that restores selection and refresh scope; multi-selection mixed property state (`PartiallyChecked`); edits rejected with named reasons (locked/non-finite/no applicable layers); user-rebindable shortcuts persisted in settings. |
| 3 | [mishan/liverykit](https://github.com/mishan/liverykit/tree/75564d2c348160820379c2bcfafde845ca2d85fa) `75564d2c` | MIT (`LICENSE`, Misha Nasledov 2026) | `src/ui/{app.js,index.html,style.css,fields.js,uses.js,ops.js}`, `test/{ui,browser}.test.mjs` | Fitting editor with labelled undo stack, hover-to-locate without selecting, sectioned/filterable lists, dangling-reference counts, no-silent-failure reporting, visible disabled state, and a real-browser hit-testing suite. |
| 4 | [BadCodesGG/interactive-f1](https://github.com/BadCodesGG/interactive-f1/tree/ba785c6db393d5e3d0545f722a4fc24180453ea6) `ba785c6d` | MIT (`LICENSE`, BadCodes 2026) | `src/app/{livery-picker.tsx,dock.ts,dock.test.ts,accent.test.ts,fonts.test.ts}`, `src/components/ui/button.tsx`, `src/models/f1/{livery-meta,livery-store}.ts` | Native radio-group livery picker with colour chip + name and 44 px tiles; dock reserves stage height; reduced-motion and key-repeat/chord guards; **contrast unit tests across every livery and theme**; font-synthesis guard. |
| 5 | [aowshad/bike-configurator-3d](https://github.com/aowshad/bike-configurator-3d/tree/27991e2c0ca9c44cd82ce82aa502f9f459a67f5f) `27991e2c` | **No LICENSE file in checkout** — reference only, do not copy code | `src/main.js`, `src/styles.css`, `index.html` | Product configurator: responsive two-column -> stacked layout with sticky stage; roving-tabindex radio groups and keyboard menus; hover **and** focus highlights the matching 3D part; undo toast for presets; focus-visible/reduced-motion handling. |

Bonus context repo: [s-b-repo/nfsmw-2005-re](https://github.com/s-b-repo/nfsmw-2005-re/tree/0b0701adaa1467e660fe517accc692ad055f8dd1) `0b0701ad`, BSD-3-Clause, `notes/project_customization_system.md:8-27` — NFSMW has separate front-end FNG screens `Showcase.fng` (paint/vinyl) and `CustomizePerformance.fng`, per-category part-name hash lookup `CUSTOMIZATION_%s_%d`, and a per-car `PREVINYL.BIN` vs `VINYLS.BIN` flag for vinyl-design preview vs final. Useful only as corroboration that showcase and performance/workshop flows are separate screens with explicit preview-vs-final assets.

---

## 2. Current 2-5 Racer UI baseline (computed from source)

Source files read in full: [GameUi.Custom.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs),
[GameUi.Workshop.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs),
[GameUi.Bench.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs),
[GameUi.BenchPreview.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.BenchPreview.cs),
[GameUi.Turntable.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Turntable.cs),
[GameUi.PartIcons.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.PartIcons.cs),
[Pane.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Pane.cs),
[Text.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Text.cs),
[GameUi.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.cs),
[GameUi.Input.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Input.cs),
[GameUi.Screens.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Screens.cs),
plus [Shots.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/Shots.cs),
[Program.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Program.cs),
[RenderTests.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/RenderTests.cs),
[MenuFlowTests.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/MenuFlowTests.cs),
[WorkbenchTests.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/WorkbenchTests.cs),
[Workshop.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Workshop.cs),
[Mods.Catalog.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Mods.Catalog.cs),
[Mods.Wheels.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Mods.Wheels.cs),
[Mods.Details.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Mods.Details.cs),
[Window.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/Window.cs).

### 2.1 Geometry at the two audit sizes

Customize formulas from [GameUi.Custom.cs:101-158](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:101):
`foot = H - clamp(.099H, 58, 85)`, `rail = foot - clamp(.146H, 76, 128)`, `size = clamp(.081H, 36, 72)`,
car rect `y = 99+size .. rail`, `lane = (W-108)/5`, `rh = foot-rail-17`, footer `by = foot+7`, `bh = H-foot-14`.

| Metric | 800x520 (minimum) | 1440x900 (requested large) |
|---|---|---|
| `foot` / `rail` | 462 / 386 | 815 / 687 |
| Title size (before fit-shrink) | 42.1 px | 72 px |
| Car viewport `y` / height / share | 141.1..386 / **244.9 px = 47.1%** | 171..687 / **516 px = 57.3%** |
| Top stack before car | ShopBar 0..58, crumb 71..97, title 98..140 | 0..58, 71..97, 98..170 |
| Rail card lane / hit width | 138.4 / 134.4 | 266.4 / 262.4 |
| Rail caption max width / font | 108.4 px / **14 px** (`w < 960`) | 236.4 px / 17 px |
| Selected / inactive card hit height | 69 / 59 | 121 / 111 |
| Footer `y` / height | 469 / 44 | 822 / 71 |
| Footer hits: Workbench, Back, View, primary | 12..165.6, 288..416, 420..568, 572..786 | 12..288.5, 518.4..748.8, 756..1022.4, 1029.6..1426 |
| Gaps Back->View / View->primary | **4 px / 4 px** | **7.2 px / 7.2 px** |
| Status pill max width | `w*.35 = 280` (24 px `Disp900`, `Text.Fit`) | 504 |
| Title max width | `w*.6 = 480` (shrunk to fit) | 864 |

Workbench formulas from [GameUi.Bench.cs:160-278](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:160):
`left = clamp(.32W, 262, 416)`, `rowH = clamp((H-218)/8, 32, 47)`, `rows = floor((H-218)/rowH)`,
row rect height `rowH-3`, preview `area = (left+8, 150, W-8, H-146)`.

| Metric | 800x520 | 1440x900 |
|---|---|---|
| Left column / row hit width | 262 / 244 | 416 / 398 |
| Row height / hit height / visible rows | 37.75 / **34.75** / 8 | 47 / 44 / 14 |
| Row name column / detail column | 136.2 px @16 / 98.5 px @15 | 216.3 / 169.4 |
| Tab width / gap | 151 / 5 px | 279 / 5 px |
| Preview area | 270..792 x 150..374 (**224 px tall**) | 424..1432 x 150..754 (604 px tall) |
| Status box / adjust row / bottom bar | 374..458 / 412..450 / 458..520 | 754..838 / 792..830 / 838..900 |
| Footer hits Back, Next, F, V, Enter | 10..138, 144..272, 278..438, 448..608, 612..790 | 10..240.4, 246.4..476.8, 482.8..770.8, 793.6..1081.6, 1092..1430 |
| Footer gaps (Back->Next, Next->F, F->V, V->Enter) | 6, 6, 10, **4 px** | 6, 22.8, 22.8, 10.4 px |

Customize confirm modal at 800x520: width `min(478, 752)=478`, `x=161`, `y=(520-242)/2=139`, height 242; buttons
46 px tall, Cancel 175.2 wide ending x+195.2, Buy 256.8 wide starting x+201.2 (**6 px gap**)
([GameUi.Custom.cs:168-182](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:168)).
Bench quote modal: `cw=min(440, W-28)=440`, `y=H/2-105`; buttons 44 px tall with 14 px gap
([GameUi.Bench.cs:266-278](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:266)).

### 2.2 Contrast matrix computed from the current palette

Palette constants: [GameUi.Workshop.cs:9-11](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:9),
`Ice/Alloy/Glass` [GameUi.Custom.cs:14-15](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:14),
`Sun` [Pane.cs:8](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Pane.cs:8).

| Pair / use | Ratio | Verdict (WCAG borrowed thresholds: 4.5 text, 3.0 non-text/focus) |
|---|---|---|
| Paper on Tar (most text) | 17.66 | pass |
| Paper on Pit (rail labels, buttons) | 14.83 | pass |
| Tar on Fuel (selected rail label, primary button) | 12.36 | pass |
| Paper on Hover `(73,54,105)` | 9.67 | pass |
| Violet on Pit (number badge) | 5.73 | pass |
| Ice on Pit / Flare on Pit (inactive markers) | 10.93 / 4.82 | pass |
| **Paper on Flare (breadcrumb, 16 px Body700)** | **3.08** | **fail 4.5**; Tar on Flare = 5.74 would pass |
| **Paper on Fuel (PartIcon spoiler edge lines / ShopBadge ring inner)** | **1.43** | **fail 3.0**; rim icons draw a Tar disc behind, spoiler edge lines sit directly on the Fuel card |
| **Ice on Fuel (ShopBadge selected ring, outer edge against the selected Fuel tile)** | **1.05** | **fail 3.0** (ring vs Glass inner = 12.6) |
| **Flare on Fuel (owned pip on selected numbered card)** | **2.15** | **fail 3.0** |
| **Pit vs Tar (inactive card boundary)** | **1.19** | **fail 3.0**; label carries it, boundary does not |
| **Sun on Fuel (FocusRing if drawn on selected card)** | **1.07** | **fail 3.0**; draw ring outside/offset or use Tar/Violet |
| Sun on Tar / Sun on Pit (FocusRing) | 13.18 / 11.07 | pass |
| **Fuel -> Paper focus fill swap (PitButton primary)** | **1.43** | **fail 3.0 state-change contrast** |
| **Disabled PitButton fill vs Tar bottom bar** | **1.00** | **fail 3.0 boundary**; label `Alloy.A(.62)` over Tar is still 5.03:1 |

---

## 3. Deep findings (numbered, with sources)

### 3.1 Tokens and contrast should be one source, enforced by tests

1. **fh6-paint-studio keeps every colour, hover/press tint, disabled opacity and motion duration in one token file,
   and records the measured contrast reason in the file itself.** The ramp comment says the old hint `#6E747C`
   measured 3.87:1 against the panel and was raised to clear 4.5:1; `faint` is now literally an alias of `hint` so a
   phantom step cannot exist ([tokens.dart:1-7, 35-48](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/tokens.dart#L1-L48)).
   One `disabledOpacity = 0.4` replaces per-widget values, with a comment explaining that controls previously
   looked clickable during a run ([tokens.dart:90-94](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/tokens.dart#L90-L94)).
   Motion is four named durations — fast 90 ms (pointer feedback), base 150 ms (popovers/panels), slow 220 ms
   (whole-surface change), exit 110 ms (leaving quicker than arriving), all `easeOutCubic`/`easeInCubic`
   ([tokens.dart:97-123](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/tokens.dart#L97-L123)).
   `PopIn` travels only 6 px so an opening says where it came from ([tokens.dart:267-300](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/tokens.dart#L267-L300)).
   `Glass` documents why static panels pass `live:false` (backdrop blur cannot be raster-cached) and that clip and
   shadow must stay separate ([tokens.dart:305-360](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/tokens.dart#L305-L360)).
2. **interactive-f1 turns the contrast rule into a unit test across the whole catalogue of states.** For every one
   of the 8 liveries and both dark/light themes it asserts: accent/hover >= 3:1 against `--bg` and `--surface`
   (filled or text), `--on-accent` >= 4.5:1 on accent and accent-hover, accent text >= 4.5:1 on bg/surface, and
   `--field-border` >= 3:1 against surface and bg; it also checks the button/badge components use `--on-accent`
   rather than `--bg` ([accent.test.ts:36-100](https://github.com/BadCodesGG/interactive-f1/blob/ba785c6db393d5e3d0545f722a4fc24180453ea6/src/app/accent.test.ts#L36-L100)).
   A separate test forbids bold classes on a single-weight display face and asserts `font-synthesis-weight: none`
   so the browser never fakes weight ([fonts.test.ts:8-24](https://github.com/BadCodesGG/interactive-f1/blob/ba785c6db393d5e3d0545f722a4fc24180453ea6/src/app/fonts.test.ts#L8-L24)).
3. **2-5 Racer currently has no such test and has 7 failing pairs** (§2.2). The breadcrumb Paper-on-Flare
   ([GameUi.Custom.cs:112-113](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:112)),
   selected-card marker/ring contrasts ([GameUi.Custom.cs:136-144](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:136),
   [GameUi.Workshop.cs:233-245](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:233),
   [GameUi.PartIcons.cs:13-14](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.PartIcons.cs:13)),
   and the primary focus fill swap ([GameUi.Workshop.cs:224-229](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:224))
   would all be caught by a token-driven contrast test.

### 3.2 One interaction primitive; focus, hover and disabled behave the same everywhere

4. **fh6 routes every clickable control through one `Pressable`** so hover/press tint, pointer-up handling, keyboard
   Tab order and Enter/Space activation exist everywhere by construction; keyboard focus deliberately reuses the
   hover visual, disabled controls dim in one place, and glyph-only controls carry a semantic label
   ([tokens.dart:125-252](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/tokens.dart#L125-L252)).
   Its `Btn` brightens a bright primary on hover and darkens on press rather than washing white over it; ghost
   buttons get a border on hover; disabled opacity is applied once, not squared; labels are `Flexible` with
   ellipsis because wider locales otherwise paint over neighbours ([tokens.dart:598-700](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/tokens.dart#L598-L700)).
5. **2-5 Racer has two button families with different focus behaviour.** The shared `Pane.Button` draws
   `FocusRing` and borders ([Pane.cs:107-146](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Pane.cs:107)),
   but the Customize/Workbench `PitButton` marks focus only by swapping the fill to `Paper`
   ([GameUi.Workshop.cs:220-230](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:220)),
   and the rail cards never draw a focus ring at all
   ([GameUi.Custom.cs:120-148](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:120)).
   On a focused primary button the fill goes Fuel -> Paper (1.43:1 state change, 1.07:1 against Sun ring if naively
   drawn on Fuel), so it fails the 3:1 focus-change threshold even though the text remains legible. Use
   `Pane.FocusRing` on every `PitButton` and offset/contrast it for the selected rail card (e.g. ring drawn outside
   the rect, or a Tar/Violet bracket).
6. **Disabled primary buttons lose their boundary, not their label.** `PitButton` fills disabled controls
   `Tar.A(.74)` over a `Tar` footer (1.00:1 boundary) with `Alloy.A(.62)` label (5.03:1) and adds no hit
   ([GameUi.Workshop.cs:226-230](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:226),
   [GameUi.Custom.cs:120](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:120)).
   liverykit keeps disabled controls in place with `opacity:.4` and a comment that they must read as unavailable,
   not missing ([style.css:226-229](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/style.css#L226-L229));
   fh6 uses one 0.4 opacity. Add a visible outline (e.g. Violet at 6.82:1 on Tar) and keep the reason in the pill.

### 3.3 Confirmation dialogs: safe default, visual identity, no accidental Enter

7. **fh6's confirm dialog treats the scrim as the safe answer and fades it with the card** instead of snapping
   two-thirds of the window to black in one frame; it shows a 54x54 thumbnail of the thing being deleted ("naming a
   run is not enough to recognise it"), puts Cancel before the action, and styles destructive actions with the
   danger kind ([confirm.dart:55-70, 79-138](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/confirm.dart#L55-L138)).
8. **Current Customize confirm defaults Enter/Space to Buy.** `CustomCommit` sets `_confirmPart = true` without
   setting `FocusKey`; `CustomKey` maps Enter/Space to `cyes` unless `FocusKey == "cno|"`, and `Tab`/arrows only then
   move focus to `cno|` ([GameUi.Custom.cs:185-199, 254-264](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:185)).
   So the Enter that opened the modal (or the next one) purchases; no ring is drawn on either button. Fix: on
   opening set `FocusVisible=true; FocusKey="cno|"`, trap Tab between `cno`/`cyes`, restore `cbuy` on close, and
   draw `FocusRing` on both.
9. **The Customize confirm copy is contradictory.** The dialog can only open when `!owned` and affordable
   ([GameUi.Custom.cs:190-192](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:190)),
   yet line 178 always says `"Owned for this car. Refit free."`
   ([GameUi.Custom.cs:177-181](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:177)).
   Replace with a purchase statement (e.g. "Fitted to this car after purchase. Refit free.") or only show the
   owned line when owned; keep item name, price, and balance-after (already present).
10. **The Workbench quote modal also defaults Enter to Confirm and runs an 8-second countdown.** `Quote` sets
    `Until = now + 8` ([Workshop.cs:232](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Workshop.cs:232)),
    `UpdateCustom` cancels the quote with a toast once `_clock > _quote.Until`
    ([GameUi.Custom.cs:70](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:70)),
    and while open `BenchKey` maps Enter/Space -> `bgo` -> `Confirm` (Esc cancels)
    ([GameUi.Bench.cs:62-99, 266-278](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:62)).
    The modal shows `N s left` and balance; add a safe default (Cancel focused, Confirm requires deliberate move),
    a ring, and either pause the countdown while the modal is open or lengthen it substantially. Existing tests
    rely on `Click("bgo"); Click("bgo")` ([WorkbenchTests.cs:21-32](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/WorkbenchTests.cs:21)),
    so keep click-on-Confirm working while changing keyboard default.
11. **Modal exclusivity itself is implemented correctly**: both modals clear `p.Hits` before drawing
    ([GameUi.Custom.cs:160-165](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:160),
    [GameUi.Bench.cs:266-268](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:266)),
    so no underlying control is clickable. Audit this invariant; consider also a scrim hit that cancels (safe answer)
    or explicit click-outside policy.

### 3.4 Undo/redo, compare and reset: labelled history and selection restore

12. **liverykit's undo stack stores labelled snapshots taken before the action, covers the whole editable state
    (fit, working design, pairing sets, selection), coalesces a drag to one snapshot on pointerdown, abandons the
    redo branch on a new action, caps history, and disables Undo/Redo with a title naming the step.**
    The status line reports "undid move number-left", not just "undid"
    ([app.js:546-660](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/app.js#L546-L660)).
    While an agent proposal is pending, every edit is refused and a banner says only Accept/Discard can change
    anything ([app.js:551-560, 596-611](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/app.js#L551-L611),
    [index.html:34-39](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/index.html#L34-L39)).
    Ctrl/Cmd+Z is ignored while typing in inputs ([app.js:234-241](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/app.js#L234-L241)).
13. **ForzaLiveryStudio's edit command carries before/after snapshots, undo/redo selection, and a refresh scope**;
    applying history restores the selection captured for that direction
    ([editor_state.h:18-51](https://github.com/Arstz/ForzaLiveryStudio/blob/26bffd5e09245fcdf1ab7a77cd287dc42b439f29/src/gui/state/editor_state.h#L18-L51),
    [editor_state_snapshot.cpp:185-203, 373-399](https://github.com/Arstz/ForzaLiveryStudio/blob/26bffd5e09245fcdf1ab7a77cd287dc42b439f29/src/gui/state/editor_state_snapshot.cpp#L185-L203)).
    Multi-selection properties compute a tristate `PartiallyChecked` and controls are enabled only for the
    applicable selection kind ([editor_state_commands.cpp:60-119](https://github.com/Arstz/ForzaLiveryStudio/blob/26bffd5e09245fcdf1ab7a77cd287dc42b439f29/src/gui/state/editor_state_commands.cpp#L60-L119),
    [property_panel.cpp:270-290, 921-1006](https://github.com/Arstz/ForzaLiveryStudio/blob/26bffd5e09245fcdf1ab7a77cd287dc42b439f29/src/gui/widgets/property_panel.cpp#L270-L290)).
    Edits reject locked/non-finite/inapplicable values with explicit reasons
    ([editor_state_commands.cpp:124-145](https://github.com/Arstz/ForzaLiveryStudio/blob/26bffd5e09245fcdf1ab7a77cd287dc42b439f29/src/gui/state/editor_state_commands.cpp#L124-L145)).
14. **fh6 coalesces gestures and key bursts into one undo step** — a drag marks once at pointerdown, not per frame
    ([editor.dart:640-641](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/editor.dart#L640-L641)),
    a burst of arrow-key nudges is one step ([editor.dart:349-361](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/editor.dart#L349-L361)),
    and the colour picker's drag is one step ([editor.dart:2582-2602](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/editor.dart#L2582-L2602)).
    Undo/redo buttons disable themselves and show the shortcut in the tooltip
    ([editor.dart:1794-1804](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/editor.dart#L1794-L1804)).
15. **Current gaps:** Customize has no hold-to-compare-stock and no reset-to-stock; selecting option 0 is the only
    revert and is undiscoverable. Workbench Tune has `V Reset` and Studio has `V Undo` (one mark)
    ([GameUi.Bench.cs:125-137](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:125)),
    but there is no redo, no history labels, and no reset for Catalogue/Bin. Minimal additions: (a) hold a key/button
    to show `CarLook.Stock` in Customize and Workbench preview; (b) a small labelled undo stack for Studio/Tune
    marks and dial drafts (coalesce a held arrow/step burst into one entry); (c) reset-to-stock action in Customize.

### 3.5 Layout, minimum-size tests and overflow

16. **fh6 tests the whole shell at its minimum window size for every language, treating any layout overflow as a
    test exception.** The command-bar test pumps the shell at 1100x680 for all 12 languages because labels differ
    by hundreds of pixels, and separately asserts the action cluster hugs the right edge at 1600x1000
    ([command_bar_test.dart:50-77](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/test/command_bar_test.dart#L50-L77)).
    The caption test uses the deliberately wide Ahem test font so a cluster that fits in test fits at runtime,
    checks every locale and width, checks the settings sheet lays out in every language, and verifies the
    drag-band width report retries until the runner answers
    ([caption_test.dart:29-79, 91-130, 131-175](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/test/caption_test.dart#L29-L175)).
    The command-bar source explains the real bug: a `Spacer` plus a `Flexible` split free space and on a narrow
    window with a wide locale pushed Stop outside its own box where a tap could not reach it; the fix uses one flex
    child with right alignment ([shell.dart:1296-1307](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/shell.dart#L1296-L1307)).
17. **fh6 preserves underlying screen state while a dialog is open and makes tall sheets scroll rather than
    overflow.** The gallery test keys overlays and asserts the same `State` object survives a dialog, so filter and
    search are not reset ([gallery_test.dart:28-95](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/test/gallery_test.dart#L28-L95));
    the advanced-sheet test drags it at 1280x800, expects no exception, and checks a reset-all clears overrides
    ([sheet_test.dart:1-53](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/test/sheet_test.dart#L1-L53)).
18. **interactive-f1 publishes the dock height as a CSS variable so the 3D stage ends exactly where the dock
    begins**, uses `ResizeObserver` to keep it current, and scrolls the stage into view respecting reduced motion
    ([dock.ts:4-38](https://github.com/BadCodesGG/interactive-f1/blob/ba785c6db393d5e3d0545f722a4fc24180453ea6/src/app/dock.ts#L4-L38)).
    bike-configurator-3d switches from a two-column grid with a 420 px panel to one column below 900 px, makes the
    stage sticky at 56 dvh, hides labels progressively at 1240/1040 px, and hides the hint below 640 px
    ([styles.css:37-44, 80-81](https://github.com/aowshad/bike-configurator-3d/blob/27991e2c0ca9c44cd82ce82aa502f9f459a67f5f/src/styles.css#L37-L81)).
19. **Current 800x520 issues from the computed baseline (§2.1):**
    - Car viewport is **47.1%** of height (244.9 px), below the 55% target; 1440x900 is 57.3%. Reclaim header
      height at `h < 600` (e.g. move breadcrumb into the ShopBar caption or shrink the 58 px bar + 71..97 crumb +
      title band) so the car gets >= 55% without changing the layout language.
    - Footer gaps are **4 px** at 800x520 and **7.2 px** at 1440x900 (Back->View, View->Buy; Bench V->Enter 4 px,
      tabs 5 px). Target >= 8 px between adjacent hit rects at all sizes.
    - Rail captions are **14 px** with **108.4 px** max width at 800x520. Stress names in the catalogue include
      "Quick-release latches" (21 chars), "Carbon wing mirrors", "Body-colour frame", "Chrome bar grille",
      "Honeycomb grille", "Cross-drilled" ([Mods.Details.cs:8-80](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Mods.Details.cs:8),
      [Mods.Wheels.cs:42-47](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Mods.Wheels.cs:42));
      at 14 px uppercase these will ellipsize (unmeasured) and are small for primary browsing text. Allow a 2-line
      caption or widen the selected card / add a selected-name strip, and raise the compact font toward 16 px.
    - Status pill max 280 px at 800x520 with 24 px `Disp900` `Text.Fit`: the longest prerequisite strings
      ("Fit aftermarket rims first", "Fit a body part first", "Fit a vinyl first",
      [GameUi.Custom.cs:32-45](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:32))
      need a fit assertion; shorten to "Requires aftermarket rims" or allow two lines / full-width help line.
    - **Wheel-focus clip overlaps the header/title.** For `focus == Wheel`, `DrawShopCar` clips from y=58 instead of
      the title top ([GameUi.Turntable.cs:63-65](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Turntable.cs:63)),
      while breadcrumb 71..97, title 98..140/170, and status 76..116 are drawn over the car
      ([GameUi.Custom.cs:108-118](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:108)).
      The wheel close-up can run under those slabs; clip from `99+size` like other poses or reserve the band.
    - Workbench rows are 34.75 px tall at 800x520 (8 rows), detail column 98.5 px at 15 px: ellipsis likely for
      part names; hover does not highlight the part on the car (row hover only changes fill,
      [GameUi.Bench.cs:210-217](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:210)).
20. **Text fitting is a single helper, so it is testable.** `Text.Fit` truncates with `…`
    ([Text.cs:129-135](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Text.cs:129)) and
    `Text.Measure` uses real font metrics including fallbacks
    ([Text.cs:76-87](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Text.cs:76)). A test can
    enumerate every category/option/car name and assert `Text.Fit` does not change essential strings at both sizes.
    `RenderTests.EveryScreenDrawsAtSmallAndRetinaSizes` currently exercises title/help/settings/hud/pause/map/garage/
    dealer but **not `custom` or the Workbench** ([RenderTests.cs:27-45](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/RenderTests.cs:27)).

### 3.6 Progressive disclosure, help, shortcuts, and linked hover/focus

21. **fh6 puts help and the shortcut list behind an always-available button rather than a first-run tour, with
    numbered steps, literal key names, and an amber warning for the one non-obvious constraint**
    ([help.dart:17-105](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/help.dart#L17-L105)).
    Its shell registers the shortcuts a desktop user tries unprompted (Ctrl+Enter, F1, Esc, Ctrl+O) and lets Escape
    answer an open question first ([shell.dart:306-328](https://github.com/HorizonRepublic/fh6-paint-studio/blob/9f37fd75b37dc330058612d0210900b9b63f5e1e/client/lib/ui/shell.dart#L306-L328)).
22. **liverykit keeps one-line hints visible and the long explanation behind `<details class="hint">`** ("one line
    of hint, and the rest on request"), uses `role="status"` for live status, tabs with `role=tablist/tab/tabpanel`,
    and `aria-label` on the 3D canvas naming its arrow/+/- keys
    ([index.html:30, 95-97, 109-180](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/index.html#L30-L180),
    [style.css:66-72](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/style.css#L66-L72)).
    Hovering a panel row shows where it is on the sheet and on the car **without selecting or touching the fit**,
    and only clears when the pointer leaves the list (to avoid flicker between neighbours)
    ([app.js:207-225](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/app.js#L207-L225)).
    bike-configurator-3d does the same for focus as well as hover: hover or `:focus-visible` on a section row
    highlights its parts on the bike and clears on blur when not hovered
    ([main.js:1021-1072](https://github.com/aowshad/bike-configurator-3d/blob/27991e2c0ca9c44cd82ce82aa502f9f459a67f5f/src/main.js#L1021-L1072)).
23. **ForzaLiveryStudio makes shortcuts discoverable and user-rebindable, persisted in settings with defaults
    restored by removing the override** ([main_window_ui.cpp:914-960](https://github.com/Arstz/ForzaLiveryStudio/blob/26bffd5e09245fcdf1ab7a77cd287dc42b439f29/src/gui/app/main_window_ui.cpp#L914-L960)).
    bike-configurator-3d implements roving arrow-key navigation among `role="radio"` controls and a menu with
    `role=menuitemradio`, focus on open, arrow cycling, and Escape returning focus to the trigger
    ([main.js:1247-1280](https://github.com/aowshad/bike-configurator-3d/blob/27991e2c0ca9c44cd82ce82aa502f9f459a67f5f/src/main.js#L1247-L1280)),
    plus an undo action inside the toast for preset changes ([main.js:1184-1188](https://github.com/aowshad/bike-configurator-3d/blob/27991e2c0ca9c44cd82ce82aa502f9f459a67f5f/src/main.js#L1184-L1188)).
24. **Current 2-5 Racer has no help/legend for Customize or Workbench keys.** `KeyB` opens Workbench, `V` toggles
    view/orbit (Customize) or Reset/Undo (Bench), `F` is Fit-only/Next fit/Sheet, `Q/E` orbit or switch page,
    `Tab` switches page, `X`/pad 3 toggles view; only the footer labels and a few buttons show keys
    ([GameUi.Custom.cs:150-159, 249-279](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:150),
    [GameUi.Bench.cs:62-75, 259-265](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:62),
    [GameUi.Input.cs:229-260](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Input.cs:229)).
    Add a compact help overlay (e.g. F1) listing Customize and Workbench keys, plus a one-line description for the
    highlighted option/dial (units, range, effect — e.g. Tune dials in
    [Workshop.cs:57-62](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Workshop.cs:57) have units
    only for some dials, and fitment values like offset/camber/width/ride height are otherwise invisible).

### 3.7 Selection, state markers, and non-colour cues

25. **liverykit marks selection with an inset accent bar, not only a background**, dims dropped regions, and
    distinguishes "selected region lives on this panel" (dashed accent), "hovered panel" (amber 3 px), and
    "clickable ghost" with different strokes ([style.css:110-129, 210](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/style.css#L110-L129)).
    interactive-f1's livery picker pairs every colour chip with its **text name**, uses native radios in a
    `role=radiogroup` fieldset, a 44 px minimum tile height, checked border, and a 2 px focus-visible ring offset
    against the page ([livery-picker.tsx:12-44](https://github.com/BadCodesGG/interactive-f1/blob/ba785c6db393d5e3d0545f722a4fc24180453ea6/src/app/livery-picker.tsx#L12-L44)).
26. **Current rail markers are inconsistent and colour-only on some branches.** The owned pip is drawn only in the
    numbered-text fallback branch; `ShopBadge` (paint/colour/category) and `PartIcon` (rims/rear rims/spoiler)
    tiles never show it ([GameUi.Custom.cs:136-144](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:136)).
    Selected vs installed vs owned is fill colour + vertical offset only; there is no underline/bracket/check.
    Selected-badge ring Ice-on-Fuel = 1.05:1, selected pip Flare-on-Fuel = 2.15:1, PartIcon edge Paper-on-Fuel =
    1.43:1 (§2.2). Make a single tile-badge helper used by all three branches: owned (dot/folder), installed
    (check/ring + "INSTALLED" text), locked (lock glyph + short reason), plus a selected underline/bracket drawn in
    a contrasting colour (Tar on Fuel or an outer offset bracket).
27. **Status pill precedence is already good** (`need` -> Installed/Fit free/price -> level status) and uses text
    plus colour ([GameUi.Custom.cs:95-100, 116-118](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:95)).
    Keep it. Improve: `Low cash` is a state, not a verb — keep button label `Buy` disabled and show
    "Need $X more" in the pill/status; disabled button keeps a visible outline (§3.2).
28. **liverykit's "no silent failure" reporting is the right model for Workbench fit faults.** Its portability
    report names each failing region and why, distinguishes absolute/optional/absent/unbound, and avoids reassuring
    silence; it converts every failure mode (404 JSON, malformed response, network) to one `fatal` message in one
    place ([app.js:273-330](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/app.js#L273-L330)).
    It also counts dangling palette/token references on the tab and per row before a rename, and rewrites uses on
    rename ([app.js:898-1000](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/app.js#L898-L1000),
    [uses.js:1-30](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/uses.js#L1-L30)).
    Current Workbench status already prints fault strings vs "Ready"/"Missing <slot>" vs measurement
    ([GameUi.Bench.cs:236-248](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:236));
    make sure every fault names the offending part/constraint and the next action, and prefix status with an explicit
    `OK` / `Fault:` word so it is not colour-dependent.
29. **List density tools worth copying:** liverykit groups 66 panel names into foldable sections, filters by name
    and tags, folds slivers ("show N small panels"), and shows "no panel matches"/"no region matches" in place
    ([app.js:800-885](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/app.js#L800-L885));
    tests cover folding, filtering, dangling counts ([ui.test.mjs:335-379](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/test/ui.test.mjs#L335-L379)).
    In the 2-5 Racer Workbench the 44-socket Mounted/Catalog lists are linear; at 800x520 only 8 rows are visible
    with no page indicator beyond `n / N` and no section headers (engine vs cabin vs exterior). Grouping the
    socket rows by parent/group or adding a sticky section label is a low-risk readability improvement.

### 3.8 Workbench-specific findings

30. **Page/tab state and header:** the five tabs (`Mounted / Catalog / Bin / Tune / Studio`) are `PitButton`s with
    active tab using `primary:true` (Fuel fill); focus/hover swaps to Paper (1.43:1 state change) and there is no
    ring ([GameUi.Bench.cs:183-190](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:183)).
    The selected row gets Fuel fill + Flare left bar; hover row gets Pit ([GameUi.Bench.cs:210-213](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:210)) —
    good, add a focus ring/bar for keyboard focus and ensure the Flare-on-Fuel left bar is visible (Flare/Fuel =
    2.15:1, below 3:1; use Tar or Paper left bar).
31. **Empty states have no next action:** `"Bin is empty"` / `"No open mounts match"` are plain labels
    ([GameUi.Bench.cs:219](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:219));
    when `_fitOnly` is on, add "Press F to show all" or a clickable Fit-only chip. When Customize has no groups,
    `DrawCustom` silently returns to garage ([GameUi.Custom.cs:81](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:81));
    show a one-line toast/empty card.
32. **Tune/Studio feedback:** Tune shows one dial value at a time in the adjust strip (`{_draft[i]/1000:0.##} {unit}`)
    with no min/max, stock marker or explanation, and `V Reset` resets all dials without confirmation/undo
    ([GameUi.Bench.cs:198-201, 249-257](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:198),
    [Workshop.cs:57-62](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Workshop.cs:57)).
    Studio shows a click hint and decals left in the title, and the 3D preview switches to a straight side/top view
    with a pick buffer (`_pick`) for panel selection ([GameUi.Bench.cs:230-235](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:230),
    [GameUi.BenchPreview.cs:43-81](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.BenchPreview.cs:43)).
    Add a small swatch/brush preview and "click a panel" cursor/hover highlight (currently `_pick` resolves only on
    click via `PickPaint`, [GameUi.Bench.cs:145-155](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:145)).
33. **Cabin cutaway is a strong existing feature** for imported cars with opaque windows; it draws seats/dash/
    steering/pendant/bays from installed parts ([GameUi.BenchPreview.cs:83-153](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.BenchPreview.cs:83)).
    Keep it and include it in UI screenshots at both sizes (the existing Shots script captures `workbench-cabin`
    at line 64 of [Shots.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/Shots.cs:64)).

### 3.9 Existing audit harness and what is missing

34. **There is already a headless screenshot runner and scripted test harness.** `racer --shots <dir> --size WxH
    --dpr N` runs the real screens without a window ([Program.cs:4-22](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Program.cs:4),
    [Shots.cs:12-91](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/Shots.cs:12)); `Scripted`
    steps frames and presses menus through `ClickAction` ([Scripted.cs:8-44](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/Scripted.cs:8)).
    `ClickAction` resolves the current hit list by action/value and synthesises pointer move/down/up
    ([GameUi.Input.cs:214-222](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Input.cs:214)).
    Gaps for this audit: (a) `RenderTests` omits `custom` and Workbench from the two-size draw test
    ([RenderTests.cs:27-45](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/RenderTests.cs:27));
    (b) no exposure of `Pane.Active` hits/focus for assertions; (c) no screenshot cases for locked/low-cash/owned/
    installed states, empty Bin/fit-only, confirm/quote modals, keyboard focus, or dark/light paint; (d) no
    contrast/label-fit/geometry assertions; (e) Shots script uses `Click("bgo"); Click("bgo")` for quote confirm
    and `Click("cbuy"); Shot("custom-confirm"); Click("cyes")` ([Shots.cs:68-80](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/Shots.cs:68)).
35. **liverykit's browser suite is the model for pointer-truth tests:** it computes element centres from
    `getBoundingClientRect`, clicks the point, asks which element is topmost at that point, and fails if anything
    covers the region list ([browser.test.mjs:591-643](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/test/browser.test.mjs#L591-L643)).
    Its UI unit tests also assert that the page and script agree about every id/selector and that a `[hidden]` rule
    outranks display rules — catching a canvas that was invisible but still swallowing clicks
    ([ui.test.mjs:558-619](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/test/ui.test.mjs#L558-L619),
    [style.css:12-22](https://github.com/mishan/liverykit/blob/75564d2c348160820379c2bcfafde845ca2d85fa/src/ui/style.css#L12-L22)).
    The analogous 2-5 Racer tests are: every drawn button/rail tile calls `AddHit` with the expected key; every
    modal frame has only modal hits; `HitAt(centre)` returns the topmost intended hit; no hit rect falls outside
    the viewport or under another hit.
36. **interactive-f1's `shortcut()` ignores auto-repeat and modifier chords** so a held key cannot repeat an action
    ([dock.ts:43-62](https://github.com/BadCodesGG/interactive-f1/blob/ba785c6db393d5e3d0545f722a4fc24180453ea6/src/app/dock.ts#L43-L62),
    [dock.test.ts:16-44](https://github.com/BadCodesGG/interactive-f1/blob/ba785c6db393d5e3d0545f722a4fc24180453ea6/src/app/dock.test.ts#L16-L44)).
    2-5 Racer's `KeyDown` ignores repeat for Enter/Escape/keys but deliberately allows arrow/Tab repeat in menus
    ([GameUi.Input.cs:57](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Input.cs:57));
    test that holding Enter on a confirm/quote cannot buy twice, and that holding an arrow in Customize advances
    at a controlled repeat pace.

---

## 4. Reproducible UI audit criteria (Customize + Workbench, 1440x900 and 800x520)

These are intended as a new `UiAuditTests.cs` plus extra `Shots` scenarios; every check is deterministic and uses
the existing headless `Scripted` host. Run each at **800x520 dpr 1 and 2** and **1440x900 dpr 1 and 2** (also keep
1280x800 default and 1600x520 short-wide as regression).

### 4.1 Sampling matrix

- Screens/states:
  - Customize: Department, Category, Option for each department; body slot (front bumper/side skirts/rear bumper/
    hood/spoiler), rims (wheel focus), paint (colour/finish); states stock, selected, owned (including free), installed,
    prerequisite-locked (e.g. kit finish without body part; rim finish without rims; underglow mode without underglow;
    vinyl colour without vinyl), low cash (price > credits), confirm open, inspect on, auto-orbit angle.
  - Workbench: Mounted, Catalog, Bin (normal, empty, fit-only empty, fit-only match), Tune, Studio (panel/colour/
    brush/undo/sheet), cabin slot (seat/dash/steering), quote modal (Buy/Fit/Remove/Paint/Sheet/Sell), save-failure
    toast.
- Cars: at least one per body type present in the catalogue plus starter car and a bike (bike should redirect to
  garage with explanation) and a car with no parts for the Customize empty state.
- Paints: Jet black, Arctic white, Chrome, Candy/Colour shift, plus one saturated colour, to test silhouette contrast
  over the dusk bay.
- Capture names: `<size>_<screen>_<level>_<state>_<car>_<option>.png`, with a JSON sidecar listing size/dpr/car/
  category/option/state/focusKey/active hit rects (same idea as `Shots` + a manifest).

### 4.2 Automated assertions (pass/fail)

| # | Check | Concrete rule / computation | Current status (from source) |
|---|---|---|---|
| G1 | Viewport containment | Every `Hit.R` in `Pane.Active` lies inside `[0,W]x[0,H]`; no zero/negative size. | Pass for current rects by construction; assert after adding compact layout. |
| G2 | Target size | Every interactive hit >= 24x24 pt; primary/footer actions >= 44 pt tall; bench rows ideally >= 36 pt. | Footer 44/71 pass; rail arrows 48x59 pass; bench rows 34.75 at 800 (below 44 recommendation, above 24). |
| G3 | Hit spacing | Adjacent hits in the same footer/tab row separated by >= 8 pt at both sizes; no overlapping hit rects. | **Fail**: Customize Back/View and View/Buy 4 px at 800, 7.2 px at 1440; Bench V/Enter 4 px at 800; tabs 5 px; confirm modal buttons 6 px at 800. |
| G4 | Focus visibility | Every focusable control draws a ring/outline with >= 3:1 contrast against its unfocused fill and adjacent background; focused state not only a fill swap. | **Fail**: `PitButton` and rail cards lack `FocusRing`; primary focus fill swap 1.43:1; Sun on Fuel 1.07:1 if ring drawn on card. |
| G5 | Text contrast | All text >= 4.5:1 (or 3:1 for >= 24 px / >= 18.66 px bold); control boundaries/state cues >= 3:1. | **Fail**: breadcrumb 3.08; selected ring 1.05; selected pip 2.15; selected PartIcon edge 1.43; disabled boundary 1.00; inactive card boundary 1.19. |
| G6 | Essential text fit | For every car/category/option/prerequisite/status string, `Text.Fit` must not add `…` to: selected title (shrink allowed), breadcrumb, status pill, footer buttons, confirm item/price/balance, bench title/status/adjust. Rail captions: 0 ellipsized at 1440x900; at 800x520 either 0 via 2-line/wider selected card or every truncated name shown in full in selected strip. | **At risk**: 14 px / 108.4 px captions at 800x520 for names like "Quick-release latches"; status pill 280 px for "Fit aftermarket rims first" (unmeasured). |
| G7 | Car viewport share | `rail - (99+size) >= .55*H` at 800x520 and 1440x900. | **Fail at 800x520** (47.1%); pass at 1440x900 (57.3%). |
| G8 | UI/car occlusion | Title/breadcrumb/status rects must not intersect the car clip rect; for Wheel focus, clip must not start above `99+size`; selected part zone (e.g. wheel, spoiler, exhaust, canards) must be inside the visible car rect with >= 24 px margin at both sizes. | **Fail for Wheel focus** (clip starts at 58; crumb/title/status overlap 71..116). Other poses clip at `99+size` (pass, 1 px gap). |
| G9 | Stable framing | Sweep all options in a category at a fixed angle; the projected car bounding box (sprite rect or pixel bbox) must be identical across options (stock silhouette zoom, `GameUi.Turntable.cs:30-53`). | Implemented in `DrawShopCar` (stock vertices); assert in screenshot test. |
| G10 | State markers | Every rail tile branch (ShopBadge, PartIcon, numbered) shows owned/installed/locked markers; selected tile has a non-colour cue (underline/bracket/check); marker contrast >= 3:1 on selected and unselected fills. | **Fail**: pip only in numbered branch; no selected bracket; low-contrast selected markers. |
| G11 | Modal safety | On modal open: only modal hits active; default focus on Cancel; Enter/Space on opening frame and before moving focus does NOT confirm; Tab/arrows cycle within modal; Esc/Back cancels; focus returns to invoker; quote timer paused or >= 20 s. | **Fail**: Customize Enter = Buy; Bench Enter = Confirm; quote 8 s; no focus ring. |
| G12 | State preservation | Open/close confirm and quote, switch Workbench tabs, filter fit-only, and return: selection/row/scroll/draft/paint panel unchanged (except intended reset). | Current vars persist in immediate-mode state; assert explicitly (fh6 gallery-test pattern). |
| G13 | Feedback & persistence | Buy/fit success produces visible confirmation (pill flash/toast "Bought & fitted"); failure/save failure toasts; low cash shows shortfall; locked shows reason; empty states include next action. | **Partial**: only failure toasts; no shortfall; Bin/fit-only empty lacks "Press F". |
| G14 | Motion & input parity | Auto-orbit can be stopped/reduced-motion respected while browsing; camera settle < 300 ms; rail kick < 150 ms; all actions reachable by keyboard + pad and shown in help/legend; no drag-only action; repeat guards on confirm. | Auto-orbit 0.24 rad/s always for unfocused categories; no reduced-motion setting found in the UI files read; camera 95% at 300 ms; help absent. |
| G15 | Part readability | Selected option visible on the car in the focus pose; small parts (exhaust, canards, underglow, tint, vinyl detail) occupy enough pixels or have a zoom/inset; dark and white paints stay distinguishable from the bay backdrop. | FocusAngle poses exist; only Wheel zooms; no inset/zoom for small parts; dark/white silhouette unverified visually. |

### 4.3 Jev-friendly UI rubric rows (0-2 each, with evidence)

1. **Hierarchy & navigation** — department -> category -> option visible, breadcrumb full path, `n / N`, Back
   steps one level, no dead end (keep current 3-level model).
2. **Selection clarity** — selected tile distinguishable without colour; full selected name readable; 5-slot rail
   wrapping works for n=1..N.
3. **State visibility** — owned/installed/locked/price/low-cash visible on tiles and pill, with icon/text/colour;
   marker consistent across all tile types.
4. **Locked explanation** — reason readable at 800x520 and names how to unlock; disabled control still bounded.
5. **Confirmation safety** — modal names item + price + balance after; default Cancel; focus trapped/restored;
   action label is a verb; no contradictory copy.
6. **Focus & contrast** — focus ring visible on every control; text >= 4.5:1; controls/state >= 3:1; breadcrumb
   fixed.
7. **Layout at minimum size** — no overlap/clipping; >= 8 px gaps; car >= 55% height; no essential ellipsis.
8. **Preview framing** — stable silhouette across options; category pose eases < 300 ms; UI never covers the part
   being edited; small parts legible.
9. **Live preview & compare** — option highlights preview live without commit; compare-stock/reset available;
   purchase success visible.
10. **Workbench clarity** — 5 tabs readable/active distinct; rows show name+value with grouping; status says
    OK/Fault with specific reason; empty/fit-only states guide next action; quote timer safe.
11. **Help & input parity** — shortcut/help overlay exists; key hints match bindings; keyboard+pad reach all
    actions; no drag-only control; held keys cannot double-confirm.
12. **Car/part readability** — dark/white paint legible over bay; swatches named; part focus/magnifier for small
    parts; no UI overlap of active zone.

---

## 5. Actionable for 2-5 Racer audit (no redesign from scratch)

Keep: the 3-level Department -> Category -> Option hierarchy, 5-slot rail with live `ShownLook` preview, stock
silhouette framing, status pill precedence, 5-tab Workbench, Cabin cutaway, dyno, Studio pick buffer, and existing
headless `Shots`/`Scripted` harness. Make these targeted changes, each paired with a test above:

**P0 — correctness/accessibility (small local edits):**
1. **Safe confirm default + ring + focus restore**: in `CustomCommit` opening `_confirmPart`, set
   `_p.FocusVisible = true; _p.FocusKey = "cno|"`; trap Tab between `cno`/`cyes`; restore `cbuy` on close; make
   Enter/Space cancel until focus moves; apply the same Cancel-first default to the Workbench quote modal
   (`GameUi.Custom.cs:185-199, 254-264`; `GameUi.Bench.cs:90-99, 266-278`). Keep `Click("cyes")`/`Click("bgo")`
   working for existing tests.
2. **Fix contradictory confirm copy** ("Owned for this car. Refit free." shown only on purchase) at
   `GameUi.Custom.cs:177-181`.
3. **Draw `FocusRing` on every `PitButton` and rail card** (offset/contrast for Fuel-filled selected card; e.g.
   `Tar`/`Violet` bracket) — `GameUi.Workshop.cs:220-230`, `GameUi.Custom.cs:120-148`; ring contrast >= 3:1.
4. **Fix contrast**: breadcrumb text `Tar` on `Flare` (5.74:1) or darken slab (`GameUi.Custom.cs:112-113`);
   selected badge ring/pip/edge use `Tar` on `Fuel` (12.36:1) or outer shape (`GameUi.Custom.cs:136-144`,
   `GameUi.Workshop.cs:233-245`, `GameUi.PartIcons.cs:13-14`); disabled primary gets a visible outline
   (`GameUi.Workshop.cs:226-230`).
5. **Consistent state badges on all rail branches**: owned dot/tag, installed check/ring + text, locked glyph; add
   selected underline/bracket so selection is not fill-colour-only (`GameUi.Custom.cs:136-148`).
6. **Fix 800x520 footer spacing** (>= 8 px gaps for Back/View/Buy and Bench tabs/footer; currently 4-6 px) and
   clip Wheel focus from `99+size` so header/title/status never overlap the zoomed wheel
   (`GameUi.Custom.cs:150-159`; `GameUi.Turntable.cs:63-65`).
7. **Pause/extend the 8 s quote timer** while the quote modal is open, or lengthen it (e.g. 30 s) and show
   countdown only if needed (`Workshop.cs:232`; `GameUi.Custom.cs:70`; `GameUi.Bench.cs:266-278`).

**P1 — polish/readability:**
8. **Reclaim car viewport at 800x520 to >= 55%** by compacting the top stack (ShopBar 58 + crumb 71..97 + title
   band; e.g. at `h < 600` put path in ShopBar caption and reduce title top) while keeping 1440x900 framing
   (`GameUi.Custom.cs:101-115`).
9. **Readable rail captions**: raise compact font from 14 to 16 px or allow two lines / add selected-name+description
   strip; test all option names through `Text.Fit`; shorten prerequisite strings so the 280 px status pill never
   ellipsizes at 800x520 (`GameUi.Custom.cs:116-118, 145-147`; `GameUi.Custom.cs:32-45`).
10. **State feedback**: success toast/pill flash on buy/fit; `Need $X more` shortfall; keep verb on button; add
    "Press F to show all" in fit-only empty Bin; explicit `OK`/`Fault:` prefix in Bench status; Flare left bar on
    selected row is only 2.15:1 on Fuel — switch to Tar/Paper (`GameUi.Custom.cs:155-159, 194-198`;
    `GameUi.Bench.cs:210-219, 245-248`).
11. **Compare & undo**: add hold-to-compare-stock and reset-to-stock in Customize; add labelled undo/redo for
    Studio marks and Tune drafts (coalesce held steps into one undo entry, restore row/selection, disable with
    reason/tooltip); keep Bench `V Reset/Undo` visible (`GameUi.Bench.cs:125-138`; patterns from liverykit
    `app.js:546-660`, Forza `editor_state_snapshot.cpp:373-399`, fh6 `editor.dart:640-641`).
12. **Help/legend + contextual line**: add F1 help sheet listing Customize and Workbench keys and pad prompts; show
    one-line description/unit/range for the highlighted option and Tune dial (especially invisible fitment values:
    offset, camber, width, ride height) — patterns from fh6 `help.dart:17-105`, liverykit `index.html:123-180`,
    bike `main.js:1247-1280`.
13. **Hover/focus linking in Workbench**: hovering or focusing a socket/part row highlights the part on the car
    preview without selecting; in Studio hover-pick highlights the panel under the cursor before click (liverykit
    `app.js:207-225`; bike `main.js:1021-1072`; current `GameUi.BenchPreview.cs:43-81` has `_pick` infrastructure
    already).
14. **Section grouping/filtering for long Workbench lists** (44 sockets): group rows by parent/group or sticky
    headers, keep `n / N`; pattern from liverykit `app.js:800-885`.

**P2 — audit harness (enables Jev scoring and regressions):**
15. **Add `UiAuditTests` at 800x520 and 1440x900** (dpr 1/2) implementing G1-G15 above, using `Scripted` and a new
    read-only `GameUi` debug surface (`ActiveHits`, `FocusKey`, `FocusVisible`, car preview rect) — plus contrast
    tests in the style of `accent.test.ts` and all-string fit tests in the style of `command_bar_test.dart`.
16. **Extend `Shots.Run`** (or add `--ui-audit <dir>`) to capture the §4.1 matrix at both sizes: Customize states
    (locked/low-cash/owned/installed/confirm/inspect/dark+white paint), Workbench pages (Mounted/Catalog/Bin
    empty+fit-only/Tune/Studio/cabin), quote modal, focus states, with a JSON manifest of car/category/option/state.
    Add `custom` and Workbench to `RenderTests.EveryScreenDrawsAtSmallAndRetinaSizes`.
17. **Add pointer-truth + repeat-guard tests** (liverykit `browser.test.mjs:591-643`, interactive-f1 `dock.test.ts:16-44`
    patterns): `HitAt(hit centre)` returns that hit for every active hit; holding Enter/Space cannot confirm a
    modal twice; no underlying hit is clickable while a modal is open; state survives open/close (fh6 gallery test).

---

## 6. Gaps / unverified

- No build, run, screenshot or pixel inspection was performed; all 2-5 Racer numbers are derived from source
  constants and arithmetic. Ellipsis counts for long option/prerequisite strings are unmeasured glyph widths.
- bike-configurator-3d has no licence file in the checkout; treat as pattern reference only, do not copy code.
- ForzaLiveryStudio is AGPL-3.0; liverykit/fh6-paint-studio/interactive-f1 are MIT; nfsmw-2005-re BSD-3.
  Only behavioural ideas/patterns are reported; no code was copied.
- Did not read ForzaLiveryStudio's full canvas/tool code or fh6's full editor/shell implementations; findings are
  limited to the files/lines cited.
- lists-ui.md's full 16-row rubric is not repeated here; this report adds repo-sourced patterns and the
  two-size geometry/contrast baseline. Prior v3 repos-ui.md findings (ImGui/egui/kbgp/Gum/STK/MiataFitment/Phantom)
  remain valid and complementary.
