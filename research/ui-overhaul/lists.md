# Awesome lists slice: game UI, HUD, design tokens, typography, prompts, accessibility, racing overlays (slug: lists)

Research date: 2026-12-21 (UTC), read-only: no code, build, git state or game process touched. Previous notes
`research/customization-v3/lists-ui.md` and `repos-ui.md` were read first; their repos (imgui, egui, Gum,
bevy-egui-kbgp, STK selection, PhantomCamera, MiataFitment) are not re-reported except where this slice reads new STK
files (HUD and menu skinning).

Evidence conventions: **VERIFIED** = bytes read (file at pinned SHA, API metadata, or downloaded asset inspected in the
session); **INFERRED** = interpretation/proposal. Source repos and lists were read at the commit SHAs below (GitHub API
on 2026-12-21). Raw downloads and font files are kept in the git-ignored scratchpad:
`scratch/lists/`
(`srcfiles/`, `web/`, `fonts/`, `xelu/`, `pyfonts/`). No images were opened or produced for this slice, so there is no
`images/lists/` content or manifest; all findings come from source, JSON/XML, font binaries, docs and text pages.

## 1. Lists traversed (13, plus 2 already covered)

READMEs were fetched from `raw.githubusercontent.com` and sections read; stars/licence/commit from `gh api`.

| # | List (commit) | Stars | Licence | Sections read | Best linked items found |
|---|---|---|---|---|---|
| 1 | [Roobyx/awesome-game-design](https://github.com/Roobyx/awesome-game-design/blob/bbb0a4fbff9928f77ce8c921b38c7920db8e936c/README.md) (`bbb0a4f`, 2026-12-04) | 743 | CC-BY-4.0 | Learning Materials → Player Psychology and UX, Game Feel, Accessibility | Game UI Database, Game Accessibility Guidelines, The Gamer's Brain, Game Feel |
| 2 | [Calinou/awesome-gamedev](https://github.com/Calinou/awesome-gamedev/blob/9918eea4f16a122e86df4e1176b1346ea8a22aac/README.md) (`9918eea`, 2026-08-25) | 3,288 | CC-BY-SA-4.0 | Fonts, Graphics → Icons, UI Prompts / Glyphs, Sprites, Programming Frameworks | Kenney Game Icons (CC0), Game-icons.net (CC-BY-3.0), Controller & Keyboard Prompts (CC0), Google Fonts (OFL), IconFontCppHeaders (zlib) |
| 3 | [dawdle-deer/awesome-learn-gamedev](https://github.com/dawdle-deer/awesome-learn-gamedev/blob/ee3a4ff01221e33aaa90c7e08b1a8b40262a7306/README.md) (`ee3a4ff`, 2026-12-19) | 3,659 | CC0-1.0 | Design → UI/UX, Reference | WE CAN FIX IT IN UI, Game UI Database, Laws of UX, Game Accessibility Guidelines |
| 4 | [FronkonGames/Awesome-Gamedev](https://github.com/FronkonGames/Awesome-Gamedev/blob/fc0f586ffe178305f9de183900ea21019e4ad5f8/README.md) (`fc0f586`, 2026-06-18) | 717 | MIT | Design, Art, Code, Tools, Resources | Game UI design article, gameswat.ch, Game UI Database, designing for color-blindness |
| 5 | [Jolg42/awesome-typography](https://github.com/Jolg42/awesome-typography/blob/b2de153422884d32c849ef34a4d6c745a5ffafcc/README.md) (`b2de153`, 2026-12-20) | 1,562 | CC0-1.0 | Specifications, OpenType, Tools with GUI, Fonts, TrueType | Inter, Overpass, Noto, Iosevka, Raleway, width test fonts, awesome-fonts |
| 6 | [thirstyeggplant/awesome-ui](https://github.com/thirstyeggplant/awesome-ui/blob/233bac600c3d2bcda8bbdb6c813adfc275787fe3/README.md) (`233bac6`, 2026-11-26) | 276 | MIT | Style → Colors, Layout; Components → Design Systems, Component Libraries | Material Design 3, Apple HIG, Fluent 2, Carbon, Polaris, Primer, Atlassian, GOV.UK, Radix UI, React Aria |
| 7 | [subinium/awesome-f1](https://github.com/subinium/awesome-f1/blob/0b766a19a54ba77f864ddaa9e8d9e7bcbee73ab3/README.md) (`0b766a1`, 2026-11-07) | 67 | none | Live Timing, Dashboards and Analytics, Sim Racing | f1-dash, TinyPedal, SimHub, RaceLab, pyirsdk, gt7dashboard, f1-race-replay |
| 8 | [LukasLichten/awesome-linux-simracing](https://github.com/LukasLichten/awesome-linux-simracing/blob/9ba4ad17ce2ec3a6c258429cb270ccc64cc38adf/README.md) (`9ba4ad1`, 2026-11-27) | 46 | CC-BY-SA-4.0 | Telemetry, Dashboards, Virtual Engineers, Helper Software, Libraries | acctelemetry, simlcd, DataRace, simapi, RaceEngineer |
| 9 | [lukeslp/awesome-accessibility](https://github.com/lukeslp/awesome-accessibility/blob/ad18c37dc294d63bc985c145cf00b06fdef19400/README.md) (`ad18c37`, 2026-12-08) | 126 | CC0-1.0 | Inclusive design, Color and contrast, Component libraries, Widgets, Motor and alternative input | WCAG tooling, Leonardo (Apache-2.0), focus-trap, Carbon/Apple/Android accessibility references |
| 10 | [atadams/awesome-racing-data-analysis](https://github.com/atadams/awesome-racing-data-analysis/blob/a79b1696f333ada6071bb952f8db7b4c4b3d2c7b/README.md) (`a79b169`, pushed 2019-01-30) | 31 | MIT | Analysis, Acquisition, Real Time Telemetry, Software, Sensors | AiM, MoTeC, RacePak, Track Attack, Cosworth Pi Toolbox, Podium |
| 11 | [VoltAgent/awesome-design-md](https://github.com/VoltAgent/awesome-design-md/blob/990a5dcc995de6690a4af28ad65c2cad0b2eb475/README.md) (`990a5dc`, 2026-12-21) | 143,804 | MIT | Design & Creative Tools, Automotive, What's Inside Each DESIGN.md | BMW, BMW M, Ferrari, Lamborghini, Renault, Tesla `DESIGN.md` |
| 12 | [ellisonleao/magictools](https://github.com/ellisonleao/magictools/blob/9f5f0b4fd6553a2c89d892050b942fb5f65782a0/README.md) (`9f5f0b4`, 2026-12-11) | 18,097 | MIT | Graphics → Assets, UI icons, Tools; Code → Engines | Overlap2D, SnowB bitmap font, ShoeBox |
| 13 | [Kavex/GameDev-Resources](https://github.com/Kavex/GameDev-Resources/blob/f7c89aae1128fe1ab5f5acaec4c1ab76ee87c7c3/README.md) (`f7c89aa`, 2026-04-10) | 7,257 | none detected | 2D Assets, Engines, Modules, Design Tools | Same icon/UI asset pool; no new racing-specific items |
| + | [TimoSalomaki/awesome-dear-imgui](https://github.com/TimoSalomaki/awesome-dear-imgui/blob/6d3ac6d9a5ef7da0183f8267ae391fbd37eb208e/README.md) (`6d3ac6d`, 2025-01-29) | 1,273 | MIT | already in `customization-v3/lists-ui.md` | ImPlot, ImGui-Addons, knob/pie widgets |
| + | [alexpate/awesome-design-systems](https://github.com/alexpate/awesome-design-systems/blob/5f21c294018a460d9d51118ca21c463a37838209/README.md) (`5f21c29`, 2026-11-13) | 26,594 | Unlicense | already in `customization-v3/lists-ui.md` | Material, Carbon, Cloudscape, SAP UI5 |

Coverage gap from the list search: no canonical `awesome-game-ui` repo surfaced; GitHub repository search for
"awesome game ui", "awesome gamepad", "awesome hud", "awesome sim racing", "awesome racing" returned only the lists
above plus `LukasLichten/awesome-linux-simracing` and `subinium/awesome-f1`. Game UI Database remains the main
non-GitHub game-UI archive. GitHub search API rate limit (30/min) was exhausted after the two search batches; later
discovery used the core API (5,000/h) and direct links from the lists.

## 2. Linked repositories/resources opened and read (19, not counting lists)

| Resource | Pinned commit/version | Licence verified | What was read |
|---|---|---|---|
| [Xelu's FREE Controller & Key Prompts](https://thoseawesomeguys.com/prompts/) | `Xelu_Free_Controller&Key_Prompts.zip`, 6,560,174 bytes, 673 files | **CC0** (page + `Readme.txt` inside zip: "All of the assets are in the public domain under Creative Commons 0 (CC0)") | Zip listing, `Readme.txt`, 626 non-blank PNG dimensions via PIL |
| [Kenney Input Prompts](https://kenney.nl/assets/input-prompts) | page v1.5a, updated 2026-07-11 | **CC0 License** (page badge) | Page metadata: 1,500 assets, 64×64, released 2024-01-20 |
| [Kenney Game Icons](https://kenney.nl/assets/game-icons) | page, released 2014-11-03 | **CC0 License** (page badge) | Page metadata: 105 assets |
| [Shinmera/promptfont](https://github.com/Shinmera/promptfont) | `ca3d628fd1824194239f623bd0f6058390a12941` | **OFL-1.1** (`LICENSE.txt`; headers) | `README.md`, `LICENSE.txt`, `glyphs.json` (514 glyphs), `index.css`, tree |
| [rsubtil/controller_icons](https://github.com/rsubtil/controller_icons) | `a7425d6ff823d9be6ecf1c5c50f8d42f7b7de3ec` | **MIT** (`LICENSE`); assets **CC0** (README credits Xelu) | `README.md`, `DOCS.md`, `settings.tres`, `ControllerIcons.gd`, tree |
| [Game Accessibility Guidelines](https://gameaccessibilityguidelines.com/) | live 2026-12-21 | site | landing, `/basic/`, `/intermediate/`, `/full-list/` |
| [Xbox Accessibility Guidelines](https://learn.microsoft.com/en-us/gaming/accessibility/guidelines) (archived index; individual pages fetched) | archive v3.2 (2023-06-08) | Microsoft docs | linked XAG pages 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111, 112, 113, 114, 115, 116, 117 |
| [WCAG 2.2 Understanding docs](https://www.w3.org/WAI/WCAG22/Understanding/) | W3C live 2026-12-21 | W3C | 2.4.7 Focus Visible, 2.4.11 Focus Not Obscured, 2.4.13 Focus Appearance, 2.5.8 Target Size (Minimum), 1.4.3 Contrast (Minimum), 1.4.11 Non-text Contrast |
| [Automotive DESIGN.md collection](https://github.com/VoltAgent/awesome-design-md/tree/990a5dcc995de6690a4af28ad65c2cad0b2eb475/design-md) | same SHA | collection MIT; files are design analyses | `bmw-m`, `bmw`, `ferrari`, `lamborghini`, `renault`, `tesla` `DESIGN.md` |
| [tariknz/irdashies](https://github.com/tariknz/irdashies) | `3161bba41921ca00d7515500cec4aeeb8d5ff3c2` | **MIT** | `src/frontend/theme.css`, `utils/colors.ts`, `Standings/Relative.tsx`, `Standings.tsx`, `DriverInfoRow.tsx`, `DeltaCell.tsx`, `TitleBar.tsx`, `DeltaSpeed/*`, `SectorDelta/*`, `Input/*`, `TachometerComponent.tsx`, `ShiftLightComponent.tsx`, `ThemeManager.tsx` |
| [TinyPedal/TinyPedal](https://github.com/TinyPedal/TinyPedal) | `d62efc847e90553b91135de1f4c74022d4640231` | **GPL-3.0** (`LICENSE.txt`) — reference only, no copying | `setting/default_global.py`, `setting/default_widget.py`, `widget/deltabest.py`, `_base.py`, `gear.py` excerpts, `speedometer.py`, `module_delta.py` names |
| [slowlydev/f1-dash](https://github.com/slowlydev/f1-dash) | `7d566ab79e21a2a40da6f8dcd961a397cffe86a3` | **AGPL-3.0** (`LICENSE`) — reference only, no copying | `dashboard/src/styles/globals.css`, `components/dashboard/LeaderBoard.tsx`, `driver/DriverGap.tsx`, `DriverSpeedometer.tsx`, `DriverMiniSectors.tsx`, `DriverLapTime.tsx`, `complications/SpeedGauge.tsx`, `app/dashboard/layout.tsx`, `standings/page.tsx` |
| [fixfactory/bo2-official-overlays](https://github.com/fixfactory/bo2-official-overlays) | `e614da4dd99270b8a729bda9c74d11c2c7fb2aea` | **GPL-3.0-or-later** (`LICENSE` header; API says NOASSERTION) — reference only | `README.md`, Delta Time / Relative / Inputs / Standings `.djson`, `Delta.js`, `Config.js` |
| [SuperTuxKart/stk-code](https://github.com/SuperTuxKart/stk-code) | `edc2278e2a02d5de7706a350239f95182783fce0` | code **GPL-3.0-or-later** (`COPYING`); bundled skin data CC-BY-SA 3.0+ (`data/skins/classic/stkskin.xml`) | `src/states_screens/race_gui.cpp`, `race_gui_base.cpp`, `src/guiengine/skin.cpp`, `data/skins/classic/stkskin.xml`, `data/gui/dialogs/race_paused_dialog.stkgui`, `data/gui/screens/main_menu.stkgui` |
| Google Fonts binaries | `google/fonts` main `ba5b6e57f9ba58c967fbe54dafb5eaa12fcc77c9` | **OFL-1.1** (`OFL.txt` in each family) | 20 TTF files shaped with `uharfbuzz` 0.57.0 with/without `tnum` |
| [Lovely-Sim-Racing/lovely-dashboard](https://github.com/Lovely-Sim-Racing/lovely-dashboard) | `b28b9d4d2feaf737395e121c1e3c48cc7a414478` | none in repo tree | Tree only: 117 files, no dashboard source in repo (docs/images only) — **not usable**, gap |
| [snipem/gt7dashboard](https://github.com/snipem/gt7dashboard) | `aac5bf362fa6d0680f0c7437ed8eea7ec7d7578a` | `LICENSE` GPL-3.0 (API) | Tree only; no HUD source read — gap |
| [Radix/other design systems](https://github.com/thirstyeggplant/awesome-ui) | list links only | — | Not opened; gap (see §5) |

## 3. Findings with concrete values

### 3.1 UI design-token systems (automotive DESIGN.md files; VERIFIED)

These are brand-structure analyses (not shipped game UI and not official token exports), but they are real YAML+
prose token files with exact values. All custom typefaces named in them (BMWTypeNext, FerrariSans, LamboType,
NouvelR, Universal Sans) are proprietary — take the scales, never the font binaries.

| Token | [BMW M](https://github.com/VoltAgent/awesome-design-md/blob/990a5dcc995de6690a4af28ad65c2cad0b2eb475/design-md/bmw-m/DESIGN.md) | [Ferrari](https://github.com/VoltAgent/awesome-design-md/blob/990a5dcc995de6690a4af28ad65c2cad0b2eb475/design-md/ferrari/DESIGN.md) | [Lamborghini](https://github.com/VoltAgent/awesome-design-md/blob/990a5dcc995de6690a4af28ad65c2cad0b2eb475/design-md/lamborghini/DESIGN.md) | [Renault](https://github.com/VoltAgent/awesome-design-md/blob/990a5dcc995de6690a4af28ad65c2cad0b2eb475/design-md/renault/DESIGN.md) | [Tesla](https://github.com/VoltAgent/awesome-design-md/blob/990a5dcc995de6690a4af28ad65c2cad0b2eb475/design-md/tesla/DESIGN.md) |
|---|---|---|---|---|---|
| Canvas / surfaces | `#000000` canvas, `#0d0d0d`, `#1a1a1a` card, `#262626` elevated, hairline `#3c3c3c` / `#262626` (`:6-29`) | `#181818` canvas, `#303030` elevated/card, hairline `#303030`; light band `#ffffff` (`:7-33`) | `#000000` abyss, `#181818` dark iron, `#202020` charcoal, `#7d7d7d` ash, `#969696` steel, `#1eaedb` teal hover, pure white primary text (`:35-59`) | `#ffffff` canvas, `#f7f7f7` soft, `#000000` dark, `#111111` deep, hairline `#f2f2f2` (`:18-33`) | `#ffffff` canvas, `#f4f4f4` ash, `#171A20` carbon, borders `#EEEEEE` / `#D0D1D2`; **no shadows** (`:31-44`) |
| Accent | white primary + M blue `#1c69d4`, M red `#e22718` (`:6-27`) | Rosso Corsa `#da291c` + yellow accents `#fff200`/`#f6e500` (`:7-35`) | gold `#FFC000` (hover `#917300`), gold text `#FFCE3E`, cyan `#29ABE2`, link blue `#3860BE`, teal `#1EAEDB` (`:25-59`) | yellow `#ffed00` (deep `#e6d200`) (`:12-34`) | single blue `#3E6AE1` (`:21-38`) |
| Type ladder | 80/56/40/32/24/20/18/16/14/12 px; display 80 `lh 1`, title 24 `lh 1.3`, body 16 `lh 1.5` w300, label 14 w700 `tracking 1.5px`, caption 12 `0.5px` (`:30-107`) | 80/56/36/26/18/16/14/13/12/11 px; display 80 w500 `lh 1.05` tracking −1.6px; button 14 w700 uppercase tracking 1.4px; caption-uppercase 11 w600 tracking 1.1px (`:64-138`) | 120/80/54/40/27/24/18/16/14.4/14/13/12/10 px; hero 120 w400 `lh 0.92`; body/UI 16 w400/700 `lh 1.5`; button 14.4 w300/700; caption 14 w600/700 tracking −0.42px; micro 10 w400 `lh 1.0–2.0` tracking 0.225px (`:71-90`) | 56/40/32/24/20/18/19.2/18/16/14 px; display `lh 0.95`; body 16 `lh 1.4`; small 14 `lh 1.57` (`:78-139` in YAML `:44-132`) | 40/22/17/14/16 px; hero 40 w500 `lh 1.2`; body 14 w400 `lh 1.43`; button 14 w500; only weights 400/500; no uppercase (`:64-84`) |
| Spacing ladder | 4/8/12/16/24/40/64/96 px (`:116-125`) | 4/8/16/24/32/48/64/96/128 px (`:126-136`) | base 8px; 2/4/5/8/10/12/15/16/20/24/32/40/48/56 px (`:160-164`) | 4/8/12/16/20/24/32/40/80 px (`:142-152`) | mostly full-viewport sections, whitespace as luxury (`:162-176`) |
| Radii | none 0, xs 2, sm 4, md 6, full 9999 (`:109-115`) | none 0, xs 2, sm 4, md 6, lg 8, xl 12, full 9999 (`:117-125`) | **0px default** for buttons/cards; 1px span; 2px badges; 20px toggle only (`:100-132`, `:183`) | none 0, xs 2, sm 3, md 4, pill 46, full 9999 (`:134-141`) | **4px** buttons; nav 4px; cards 12px (`:86-125`) |
| Primary control geometry | button height 48, padding 16/32, radius 0, label 14 w700 tracking 1.5; nav/header 64px (`:96-165`) | button height 48, padding 14/32, radius 0; top nav height 64 (`:142-165`) | gold button padding 24, 16px text; ghost button border 1px white at 50% opacity, padding 16, focus bg `#1EAEDB` + **2px outline `#000000`**; target ≥48px ≥44×44 (`:103-111,244-245`) | button height 48, padding 14/24, radius 2, label 16 w700 (`:158-188`) | button minHeight 40, padding 4, radius 4, 3px transparent border reserved for focus, 2px inset ring animated in on focus; nav minHeight 32 (`:86-110`) |
| Motion | not stated | not stated | not stated | not stated | **0.33s** `cubic-bezier(0.5, 0, 0, 0.75)` for color/border, 0.25s box-shadow; "keep all transitions at 0.33s" (`:18`, `:91-110`) |
| Focus/a11y notes | phone/tablet touch targets and contrast not specified beyond tokens | explicit 8px ladder; "never bombastic" weights | zero radius, 48px buttons exceed WCAG 44px; no shadows, surface steps `#000→#181818→#202020→#494949→#7D7D7D` (`:210-229`) | square/yellow configurator aesthetic | no shadows/borders on cards; separation by spacing (`:221-225`) |

INFERRED read-across: across five automotive brands, the convergent grammar is **48px-high primary controls,
0–4px corner radii for industrial/technical surfaces, an 8px-derived spacing ladder, one accent colour, and tight
display leading (0.92–1.05)**. The 10–12px micro labels and 120px hero type (Lamborghini) are editorial, not HUD
scale.

### 3.2 Racing HUD / telemetry overlay code (VERIFIED)

#### irdashies (Electron + React iRacing/LMU overlays, MIT)

- **Theme tokens** (`src/frontend/theme.css:35-57`, `:104-107`): settings page `#1b222b`, control `#242c36`, hover
  `#343d49`, boundary `#8794a6`; type scale `--text-xs 10px / sm 12px / md 13px / base 14px / lg 18px` (alt scale
  12/13/14/14/17 at `:234-238`); animations `pulse-border 1s infinite`, `blink 1s infinite`,
  `corner-flash 400ms ease-in-out 3`, `broadcast-enter 400ms ease-out`; settings buttons `min-h-9` (36px),
  `rounded-md` (6px), `border 1px` boundary, `px-3 py-1.5` (12/6px), `text-sm` (14px).
- **Delta speed** (`DeltaSpeedDisplay.tsx:14-28,49-69`; `DeltaSpeedBox.tsx:15-28,77,100-127`):
  defaults `scaleKph=15`, `capKph=30`, `updateThresholdKph=0.3` (mph `10 / 20 / 0.2`); fill colour constants
  `FASTER_RGB = 34 197 94` (`#22c55e`), `SLOWER_RGB = 239 68 68` (`#ef4444`); fill **opacity** =
  `min(|delta|/scale, 1)` (linear, no deadzone), value rendered `text-base` (16px) bold `tabular-nums` white,
  unit `text-xs` (12px) at `white/70`; box `rounded-sm` (2px) `p-2` (8px) at normal density; `transition-colors
  100ms ease-out` on the fill only; number clamped to ±cap, with update-threshold hysteresis. Source comment
  (`:52-60`) explicitly rejects a quantised bar because it "visibly jitters at small deltas".
  Compact padding ladder: normal `px-4 py-2` (16/8px), compact `px-3 py-1` (12/4px), ultra `px-2 py-0` (8/0px).
- **Standings/relative rows** (`Standings/Standings.tsx:291-344`; `DriverInfoRow.tsx:929-948`):
  table text `text-sm` (14px); rows `border-separate` with `border-spacing-y-0.5` (2px) or 0 in compact;
  zebra `odd:bg-slate-800 even:bg-slate-900` at adjustable row opacity; player row `text-amber-300` (optionally
  bg-yellow-500 tint); lapped `text-blue-400`; lapping ahead `text-red-400`; off-track/pit `text-white/60`;
  focus-visible ring only **1px** `ring-sky-400`; delta cell right/center aligned `tabular-nums`, 2 decimals,
  compact padding 0/4/8px (`DeltaCell.tsx:20-46`).
- **Input bars** (`Input/InputBar/InputBar.tsx:5-7,66-90`): three bars aspect ratio `1 / 4`, gap 4px, values 12px
  (`text-xs`, 11px ABS tag), fill `scaleY(value)` with `transition-transform 50ms ease-out`, colours clutch blue /
  brake red / throttle green (ABS switches brake to yellow-500); bar width in bo2 comparison is 20px.
- **Shift light / gear** (`ShiftLightComponent.tsx:152-164`): `text-2xl` (24px) `font-mono` bold `rounded-lg` (8px)
  `px-4`, `transition-colors 200ms`; `InputGear.tsx` uses container-query font sizing (`min(…cqh, …cqw)`), gear
  bold `leading-none`, speed `text-gray-200`, unit `text-gray-400`.
- **Sector progress** (`SectorDelta/components/SectorProgressIndicator.tsx:43-58`): active-card fill
  `rgba(56,189,248,0.4)`, leading edge 2px `sky-400` (`w-0.5`), top/bottom 2px progress rules.
- **Class colours** (`utils/colors.ts:29-64`): yellow `#ffda59`, blue `#33ceff`, red `#ef4444`, cyan `#06b6d4`,
  pink `#ff5888`, purple `#ae6bff`, lime `#84cc16`, amber `#f59e0b`; LMU class hexes include `#ff000a`, `#0690ff`,
  `#763993`, `#6c6c6c`, `#00ff6a`, `#fff600`.

#### f1-dash (Next.js F1 live dashboard, AGPL-3.0)

- **Arc gauges** (`complications/SpeedGauge.tsx:10-58`; `driver/DriverSpeedometer.tsx:15-59`): SVG `viewBox 0 0 size size`,
  stroke arc radius `size/2 − strokeWidth/2`, default angles `-130°…+130°` (260° sweep), round line caps.
  RPM gauge `size=128, strokeWidth=5`; throttle gauge `size=110, strokeWidth=8, angles -130…80`; brake gauge
  `size=110, strokeWidth=8, angles 95…130`. Readouts: vertical speed `text-2xl` (24px) `tabular-nums`, unit
  `text-sm` (14px) `zinc-500`, live speed `text-xl` (20px) `tabular-nums`.
- **Gap readout** (`driver/DriverGap.tsx:28-36`): interval `text-lg` (18px) `font-medium tabular-nums`, turns
  `text-emerald-500` when catching, `zinc-500` when empty; gap-to-leader `text-sm` (14px) `zinc-500`
  `tabular-nums`; empty placeholder `-- ---`.
- **Mini sectors** (`driver/DriverMiniSectors.tsx:50-62`): each segment **10×5px, radius 2px**, flex gap 4px;
  colours amber-400, emerald-500, violet-600, blue-500, zinc-700; sector time 18px medium tabular, best 14px
  zinc-500.
- **Leaderboard grid** (`dashboard/LeaderBoard.tsx:44-59,77-88`): header `text-sm` (14px) medium `zinc-500`,
  `gap-2 p-1 px-2`; column widths `5.5rem 3.5rem 5.5rem 4rem 5rem 5.5rem auto` (88/56/88/64/80/88px + auto;
  optional +168px car-metrics column); rows `p-1.5` (6px) with animated layout (`AnimatePresence`/`LayoutGroup`
  from motion); skeleton bars `h-8` (32px) `rounded-md` pulsing.
- **Tokens/motion** (`styles/globals.css:2-21`): fonts Geist Sans / Geist Mono; popover `rgba(37,37,37,0.9)`,
  pane `oklch(18% 0.005 285.82)`; loading pulse `1.2s cubic-bezier(0.52,0.6,0.25,0.99) infinite`.

#### bo2-official-overlays (SimHub iRacing dashboards, GPL-3.0-or-later, JSON geometry + JS)

All values are in each dashboard's own pixel units; base canvases are in the JSON `BaseWidth/BaseHeight` fields
(VERIFIED from `.djson` fields; files are minified single lines).

- **Delta Time** (`Overlays/benofficial2 - iRacing Delta/Delta Time.djson`): canvas **115×45**, background
  `#FF000000` opacity **80**, corner radius **3**, text `Segoe UI` Bold **40px**, `CharWidth 17`, shadow blur 5
  `#FF000000`, aligned center. Value clamped **±9.99 s**, 2 decimals (`Delta.js` `computeDeltaTime`: `sign + "9.99"`,
  `sec + '.' + ms`). Colour binding is a three-stop gradient: start (delta −1 / faster) `#FF52E052` (green),
  middle (0) `#FFF0F8FF`, end (+1 / slower) `#FFFF6345` (orange-red) (`Delta.js getDeltaTimeColor`: `+`→red,
  `-`→green, 0→white, returned as −1/1/0 to drive the gradient).
- **Relative** (`… iRacing Relative.djson`): canvas **500×266**; header and every row **20px pitch** (`Top`
  103/123/143, repeat offset ±20), row background **444×20**, radius 3, opacity **90**; font `Roboto` Bold
  **14px** with `UseMonospacedText true`, `CharWidth 8` (4px for special chars). Avatar 11×11 at top 4; positions
  computed from dashboardWidth variables (`variable.clockWidth=79`, `trackTempWidth=60`; last-lap offset −67,
  tyre compound −22, iRating −58/−25).
- **Inputs** (`… iRacing Inputs.djson`): canvas **760×128**, background `#FF2D2D3C` radius **3**; pedal columns
  **20px wide** (throttle left 0, brake left 28 → 8px gap), gauge height **84px** starting top 20, bottom/top 1%
  caps **20×4px**; value label height 10px; fonts `Roboto` **11 / 14 / 20px**, gear readout `Sui Generis Free`
  **58px** in a 74×128 column; bar colours `#FF52E052`, `#FFFF6345`, `#FF3B5BC0`, `#FFFFB923`; background
  `#FF2D2D3C`.
- **Standings** (`… iRacing Standings.djson`): canvas **363×530**; header background 363×23 radius 3 opacity 90,
  header text `Roboto` Bold **18px**; row background 363×20 radius 3 opacity **60** (alternate rows alternate via
  expression); player highlight `#FFEBAE00` opacity 50 over row; driver name width **160**, position 25, car
  number 34 (white text on class colour), gap-to-leader 35 right-aligned `UseMonospacedText` `CharWidth 8` (font
  14px), best lap 60 left-aligned, iRating badge 33×16 radius 4 border 1 `#FF006EFF` with 11px text `#FF66A8FF`
  on `#FF032F6F`, tyre compound pill 18×18 radius 8 with 10px background letter / 8px colored letter.
  README: multi-class standings supports up to 4 classes; Relative marks lap-down blue, lap-ahead red, out-lap
  indicator; Delta Bar is Δtime centre + Δspeed right, relative to session best clean lap (all-time best in
  qualifying).

#### TinyPedal (PySide overlay app, GPL-3.0, default settings; reference only)

- **Global defaults** (`setting/default_global.py:42-60`): drag snap **10px**, grid move **8px**, window theme
  `Dark`, combined-overlay opacity **0.9**, global background `#000000`; notification badge text `#FFFFFF` on
  themed colours `#0088CC` (spectate), `#228800` (playback), `#885544` (hotkey), `#334499` (auto-backup).
- **Shared widget defaults** (`setting/default_widget.py:33-42` etc.): font **Consolas** Bold **15px** (DeltaBest
  17px at `:537`), opacity **0.9**, update interval **20 ms** (relative/standings **100 ms**), auto font offset on.
- **Deltabest** (`default_widget.py:531-570`; `widget/deltabest.py:50-87,118-157`): background `#222222`, gain
  `#44FF00`, loss `#FF4400`, text `#000000`; bar height **16px**, bar gap 2, decimals 3, display range
  ±99.999 (widget bar display range default packed in widget? `delta_bar_display_range` referenced; default bar
  length driven by widget config), freeze up to 30 s, bar is full-width with fill left =
  `(1 − clamp(delta/range,−1,1)) × halfWidth` (0 at right edge, centre at zero), `rect_delta` text pill width =
  `font.avgCharWidth × (4 + decimals) + 2·padX`, height = `capHeight + 2·padY`; padding ratios 0.5 horizontal /
  0.4 vertical of font metrics. `swap_style` inverts text/background colours.
- **Relative / Standings colours** (`default_widget.py:1931+`, `2739+`): row base `#222222`; name text
  `#FFFFFF`; player row bg `#CCCCCC` with black text; position `#FFFFFF` on `#333333`, same-position `#AAAAAA`;
  gain text `#66EE00`, loss `#EE6600`; same lap `#FFFFFF`, laps ahead `#FF44CC`, laps behind `#00CCFF`;
  nearest-gap highlight bg `#AA22AA` (thresholds 1 s front / 2 s behind); columns 10 char widths for names,
  20 for brand logo, 4 for time gap; decimals 1; `bar_gap` 1, `split_gap` 5; standings separate player-row
  colours `#DDDDDD`.
- **Radar** (`default_widget.py:1822+`): radius **30**, vehicle width 2.2, outline width 1, outline
  `#88000000`, background `#222222`, circle `#66222222`, fade 0.6–0.98; car colours player `#FF4422`, leader
  `#88FF00`, same lap `#FFFFFF`, laps ahead `#FF44CC`, behind `#00AAFF`, in pit `#888888`, yellow `#FFFF00`.
- **Tyre pressures**: cold `#66CCFF`, hot `#FF6600`, deviation `#AAAAAA`, compound `#666666`, base `#222222`.
- **Gear** (`default_widget.py:1176+`): font 44px bold gear, speed 0.5× (22px), rpm 20px, battery/consumption
  16px; rpm bar 14px, battery/consumption bars 4px; speech-limit colours `#FF2200` / `#00CCFF` / `#FF00FF`.

#### SuperTuxKart HUD and menu skinning (GPL-3.0-or-later code; CC-BY-SA skin data)

- **Speed/energy cluster** (`src/states_screens/race_gui.cpp:1011-1131`): `SPEEDWIDTH = 128` scaled units anchored
  bottom-right with `offset.X = right − meterWidth − 24·scale`, `offset.Y = bottom − 10·scale`; speed bar is
  8 equal threshold steps of **0.125** (cap at `speed/40 × 1`, i.e. 40 units full scale). Nitro/energy gauge
  `GAUGEWIDTH = 94` at `x − gaugeWidth − 9.5·scale`, `y − 11.5·scale`, 0.2 state thresholds.
- **Rank digit inside speedometer** (`race_gui.cpp:914-1001`): `scale = meter_height / font_height × 0.4`,
  anchored at `0.64·meter_width`, `0.49·meter_height` with black border; when digit changes, shrink/bounce
  animation **0.4 s**, minimum shrink scale **0.3**.
- **Lap/position** (`race_gui.cpp:1266-1414`): lap flag icon width = `screen_height / 19`, inset 10px from right;
  `pos` computed from right; timer positions `10 + timer_width` from right; `m_font_height` is the measured height
  of `"99:99.999"`, `m_small_precise_timer_width` of `"99.999"`, `m_big_precise_timer_width` of `"99:99.999"`.
- **Minimap** (`race_gui.cpp:193-264`): original map height 100 at 480 minimum; `top_margin = 3.5 × m_font_height`;
  map size multiplied by `scaling`; margins 10px scaled; minimap player marker radius `m_minimap_player_size/2.5`,
  flags `/1.4`.
- **Messages** (`race_gui_base.cpp:134-138,256-348`): `m_max_font_height = GUIEngine::getFontHeight()+10`,
  small `+5`; messages stack upward from bottom-right `10px` inset; powerup icons start at 5/20 scaled px and
  font scale = `scale / fontHeight("X") × 64` (`:401-453`).
- **Menu icon buttons** (`data/gui/screens/main_menu.stkgui:5-13`, `data/gui/dialogs/race_paused_dialog.stkgui:13-19`):
  main actions are **128×128** icon buttons with separate `focus_icon` textures; bottom row **64×64**; pause
  buttons 128×128, spacers 20/2%/8%/5%.
- **Focus halo** (`src/guiengine/skin.cpp:2005-2060`): focused icon draws its highlight texture and a separate
  halo texture centred on it; halo half-size `(90 + 10·sin(t·3)) × scale`, `scale = min(H/1080, W/1350)`,
  `t` accumulates dt·3 rad/s → about 2.09 s period, ±10 units breathing; button art itself is not scaled.
- **Skin XML** (`data/skins/classic/stkskin.xml:11-93`): 9-slice borders **13px** on glass buttons for both neutral
  and focused states, tab borders 11/11/6/10, progress borders 10 (neutral 31/31/15/15), focus halos 6px; skin is
  CC-BY-SA 3.0+.

#### Contrast measurements (VERIFIED via WCAG relative-luminance calculation on sRGB hex)

| Pair | Ratio | Verdict |
|---|---|---|
| **Current palette** (`Pane.cs:7-12`, read at 23:27 UTC during active concurrent edits): `PanelFill` (27,30,40) @ alpha 230/255 = 0.902 over `Ink #11131a` → effective `#1a1d27` | | |
| Paper `#f3f0e6` on that panel | **14.76:1** | passes AAA |
| Mute `#9ba1ae` on that panel | 6.49:1 | passes AA normal |
| Sun `#ffd23f` on that panel | 11.65:1 | passes |
| Hot `#ff5a1f` on that panel | 5.40:1 | passes normal on dark |
| Good `#46d98a` on that panel | 9.26:1 | passes |
| Bad `#ff5a5a` on that panel | 5.50:1 | passes on dark |
| Dark `#15171c` on Sun `#ffd23f` | 12.42:1 | passes |
| **Same panel over a worst-case white backdrop** (0.902 alpha → `#31343d`) | | |
| Paper on bright-blended panel | 10.88:1 | passes |
| Mute on bright-blended panel | 4.79:1 | passes |
| Sun on bright-blended panel | 8.59:1 | passes |
| Good on bright-blended panel | 6.83:1 | passes |
| Hot `#ff5a1f` on bright-blended panel | **3.98:1** | fails 4.5 normal text |
| Bad `#ff5a5a` on bright-blended panel | **4.06:1** | fails 4.5 normal text |
| At alpha 0.95 over white: Bad / Hot / Mute | 4.73 / 4.64 / 5.58:1 | 0.95 floor makes both signal inks pass |
| **Source palettes** | | |
| TinyPedal gain `#44FF00` on `#222222` | 11.78:1 | passes |
| TinyPedal loss `#FF4400` on `#222222` | 4.61:1 | barely passes normal text |
| bo2 green `#52E052` on `#000000` | 12.14:1 | passes |
| bo2 red `#FF6345` on `#000000` | 7.12:1 | passes |
| bo2 neutral `#F0F8FF` on `#000000` | 19.58:1 | passes |
| irdashies green `#22c55e` on slate-800 `#1e293b` | 6.42:1 | passes |
| irdashies red `#ef4444` on slate-800 `#1e293b` | **3.89:1** | fails 4.5 normal text (works as fill behind white) |
| irdashies white on slate-800 / slate-900 | 14.63 / 17.85:1 | passes |
| TinyPedal player row `#000000` on `#DDDDDD` | 15.46:1 | passes |

(Note: `Theme.cs` with an earlier `Night/Rail/Raised/Plate/Lane/OnLane` palette existed at 23:10 UTC and was replaced
by the `Ink/Ink2/Ink3/Paper/Hot/Sun/Mute/Good/Bad/PanelFill` palette in `Pane.cs` during this session; both have
0.90-alpha HUD plates. Files under `csharp/src/Racer.Game/Ui/` were being edited concurrently, so §3.6 and the
current-palette numbers are a timestamped observation, not a stable API.)

### 3.3 Typography: tabular figures verified by shaping (VERIFIED)

Method: fonts downloaded from `google/fonts@ba5b6e5`; each TTF parsed with fontTools 4.69.1 (unitsPerEm, OS/2 cap/x
height, GSUB feature tags, digit `hmtx` widths) and shaped with uharfbuzz 0.57.0 on `"0123456789"` with `{}` and
`{tnum: True}`. `digit/em` is the digit advance ÷ unitsPerEm (at the file's default variation instance; static
weights noted).

| Font (file, licence all OFL-1.1) | upm | cap / x-height | Default digit advances (1000-em basis) | `tnum` in GSUB | `tnum` result | Verdict for readouts |
|---|---|---|---|---|---|---|
| **Barlow Semi Condensed SemiBold** (currently bundled as `Body600`) | 1000 | 700 / 511 | 9 distinct widths, 0.313–0.522 em | yes | **507/1000 = 0.507 em, equal** | best body + numeric face; tnum must be shaped or cells used |
| Barlow Semi Condensed Medium / Bold | 1000 | 700 / 511 | 9 distinct each | yes | 495 / 521 (equal) | ok |
| **Saira Extra Condensed ExtraBold** (currently bundled as `Disp800`) | 1000 | 688 / 510 | 8 distinct widths, 0.277–0.404 em | **no** | still 8 distinct | display titles only; **not** tabular for changing numbers |
| Saira Extra Condensed SemiBold / Black | 1000 | 688 / 510 | 8 distinct each | no | still 8 distinct | same |
| Inter (variable) | 2048 | 1490 / 1118 | 9 distinct, 0.407–0.646 em | yes | **1328/2048 = 0.648 em, equal** | UI text; supports tnum |
| Barlow Condensed SemiBold | 1000 | 700 / 511 | 0.274–0.459 em | yes | **475/1000 = 0.475 em, equal** | compact numeric display (narrowest working tnum tested) |
| Barlow Medium | 1000 | 700 / 509 | 0.352–0.570 em | yes | 533/1000 = 0.533 em | UI/numeric |
| Archivo (variable) | 1000 | 686 / 526 | 0.575–0.577 em | yes | 579/1000 = 0.579 em | UI/numeric |
| Saira (variable, default Thin) | 1000 | 688 / 510 | 0.365–0.682 em | yes | 620/1000 = 0.620 em | tnum required; weight instance needed |
| Space Grotesk (variable) | 1000 | 700 / 486 | 0.564–0.638 em | yes | 620/1000 = 0.620 em | UI/numeric |
| **Oxanium** (variable; default ExtraLight) | 1000 | 690 / 515 | **1 width: 578/1000** | no | equal by default | naturally tabular; gaming/racing aesthetic |
| **Roboto Condensed** (variable) | 2048 | 1456 / 1082 | **1 width: 1011/2048 = 0.494 em** | yes | 1011 (equal) | naturally tabular, same family bo2 bundles |
| Roboto (variable) | 2048 | 1456 / 1082 | **1 width: 1151/2048 = 0.562 em** | yes | 1151 | naturally tabular |
| Titillium Web Regular | 1000 | 692 / 500 | **1 width: 560/1000** | no | 560 | naturally tabular, motorsport-adjacent |
| IBM Plex Mono Regular | 1000 | 698 / 516 | **600/1000** (all glyphs mono) | no | 600 | monospace 0.60 em |
| JetBrains Mono (variable) | 1000 | 730 / 550 | **600/1000** | no | 600 | monospace 0.60 em |
| Rajdhani Medium / SemiBold | 1000 | 643 / 510 | 8 distinct widths 0.322–0.533 em | **no** | still 8 distinct | **do not use for changing numbers** |
| Chakra Petch Medium / SemiBold | 1000 | 700 / 498 | 10 distinct widths, 0.366–0.644 em | **no** | still 10 distinct | same |
| Orbitron (variable) | 1000 | 720 / 580 | 8 distinct, 0.391–0.834 em | no | still 8 distinct | same |
| Teko (variable, default Light) | 1000 | 622 / 485 | 10 distinct, 0.211–0.361 em | no | still 10 distinct | same |
| Aldrich Regular / Michroma Regular | 2048 | 1434/1065, 1536/1152 | 9 / 3 distinct, up to 0.73 / 0.95 em | no | no change | same |

OFL-1.1 licence text verified (`fonts/OFL_*.txt`, e.g. Inter "Copyright 2020 The Inter Project Authors", Barlow
"Copyright 2017 The Barlow Project Authors", both "SIL Open Font License, Version 1.1"). Note the current app's
`Text.Figures` already works around Saira's non-tabular digits with fixed max-width cells (`Text.cs:107-119`); the
measurement confirms that workaround is necessary for Saira but not for Barlow Semi Condensed if tnum shaping is used.

### 3.4 Input-prompt glyph sets and licence terms (VERIFIED)

- **Xelu / Those Awesome Guys** (linked from Calinou list; CC0): page text says "All the assets are in the public
  domain license under Creative Commons 0 (CC0)... Updated by Paul Paun (2021)". Zip `Readme.txt` repeats CC0 and
  lists 500+ buttons: Steam Deck, Xbox 360/One/Series (+diagrams), PS3/PS4/PS5 (+diagrams), PS Move, PS Vita,
  Stadia, Luna, Vive, Oculus, Wii, Wii U, Switch, Steam Controller, Ouya, keyboard+mouse dark/light with blanks,
  arrows, touch gestures, positional prompts. Zip contents: **673 files**; **626 non-blank PNGs**, **595 at
  100×100** (remaining 31 include diagrams 1452×940/1452×1020 and larger icons up to 216×216); per-file timestamps
  2014–2024.
- **Kenney Input Prompts** (linked from Calinou? not listed directly, supplementary; CC0): page metadata says
  **1,500 assets, 64×64**, released **2024-01-20**, last update **v1.5a 2026-07-11**, CC0; supports Xbox
  360/One/Series, PlayStation 1–5, Steam Deck/Controller/Frame, Valve Index, Switch/2, Wii/Wii U/GameCube,
  Meta Quest 1–3, Playdate, keyboard & mouse, touch gestures, generic controls, flairs. Variants: Input Prompts
  Pixel, Input Prompts Pixel 1-Bit. Kenney Game Icons: **105 assets**, CC0, released 2014-11-03.
- **Promptfont** (Shinmera; OFL-1.1 in `LICENSE.txt`): `glyphs.json` contains **514 glyph entries**
  (`character/code/codepoint/category/name/code-name/tags`), SVG sources in `glyphs/gamepad` (LB, RB, LT, RT, L1,
  L2, L3, Y1/Y2…), `glyphs/mouse`, `glyphs/keyboard`; `index.css` defines `@font-face promptfont` pointing to
  `promptfont.ttf`; `compile.lisp` builds from FontForge `.sfd`. README on GitHub says repo moved to Codeberg in
  August 2025 and receives no further updates.
- **rsubtil/controller_icons** (MIT; asset pack Xelu CC0): auto-detects active input and remaps icons for
  KBM/controller; settings (`addons/controller_icons/settings.tres`): `joypad_fallback = 9`,
  `joypad_deadzone = 0.5`, `allow_mouse_remap = true`, `mouse_min_movement = 200`, default extension `png`;
  `ControllerIcons.gd:30` `_MOUSE_VELOCITY_DELTA := 0.1`; supports Xbox 360/One/Series, PS3/4/5, Switch/Joy-Con,
  Steam Controller/Deck, Luna, Stadia, OUYA (README), adds indicator-sprites and TTS path support (DOCS).
- **Calinou list entries not individually opened**: Game-icons.net (CC-BY-3.0), Material Design Icons
  (Apache-2.0), Font Awesome (CC-BY-4.0), IconFontCppHeaders (zlib), FatCow 16/32px colour icons (CC-BY-3.0) —
  licence values are from the list text, not licence files. Gap.

### 3.5 Accessibility guidance with numbers (VERIFIED)

**XAG (archived v3.2 pages; fetched 2026-12-21):**

- **XAG 101 Text display**: minimum default font size — **Console 26px at 1080p, 52px at 4K; PC/VR 18px at
  1080p, 36px at 4K; mobile 18px at 100 DPI, 36px at 200 DPI, 72px at 400 DPI** (scale linearly with DPI).
  Text must scale up to **200%** of minimum (26→52px console 1080p) without loss of content/function/meaning;
  icons/glyphs also scale up to 200%. Measurement: visible ascender-to-descender pixel height; pixels with
  >2:1 contrast to background count, <2:1 do not.
- **XAG 102 Contrast**: standard text/visual elements **4.5:1**; large-scale text and visuals **3:1**; inactive
  element text **3:1**; placeholder/input text **4.5:1** (3:1 large); high-contrast mode **7:1** for all UI
  elements; on non-solid backgrounds measure against the lowest-contrast area of the background.
- **XAG 104 Subtitles/captions**: must meet XAG 101 minimum sizes by default; scalable to **≥200%** of minimum
  default; background opacity adjustable **0–100%**; mixed case; sans-serif option; avoid important UI being
  obscured at largest scale.
- **XAG 105**: audio events playing **longer than 3 s** must be pausable.
- **XAG 107 Input**: hold durations of **2–3 s or more** are barriers; provide toggles/"auto" holds and
  action-level remapping. Explicit example: accelerating by holding RT throughout a 3-minute race is still a
  barrier after remapping, so a toggle/alternate is expected.
- **XAG 112**: when text scales up, UI must reflow without requiring 2D scrolling; map zoom needs a non-scroll
  alternative (e.g., text list of points of interest).
- **XAG 113 Focus**: all UI must show a highly visible focus indicator when focused; use combination of border,
  increased size or font weight, fill color contrast against the rest of the UI; focus indicator must always be
  on-screen and must not move to invisible/offscreen elements; when a dialog opens, focus moves to the first
  interactive control in the dialog and cannot leave the dialog while open.
- **XAG 116 Time limits**: UI time limits must be adjustable before they occur (up to **≥10×** the default length),
  warn before expiry and give **≥20 seconds** to extend with a simple action, allow extension **≥10 times**, and
  allow turning the limit off; idle warnings of 20 s / 90 s appear in examples. A 3-minute race countdown is core
  gameplay and exempt; on-screen tutorial/notification/chat windows that disappear after a fixed time are covered.

**WCAG 2.2 Understanding docs (fetched 2026-12-21):**

- **2.4.7 Focus Visible (AA)**: any keyboard-operable UI has a mode where the focus indicator is visible.
- **2.4.11 Focus Not Obscured (Minimum) (AA)**: focused component is not entirely hidden by author-created content.
- **2.4.13 Focus Appearance (AAA)**: focus indicator area ≥ a **2 CSS px thick perimeter** of the unfocused
  component and **≥3:1 contrast** between focused and unfocused states of the same pixels.
- **2.5.8 Target Size (Minimum) (AA)**: pointer target ≥ **24×24 CSS px**, unless spacing keeps 24px-diameter
  circles from intersecting, inline, equivalent, UA-controlled or essential exceptions apply.
- **1.4.3 Contrast (Minimum) (AA)**: **4.5:1** for normal text, **3:1** for large text (≥18pt / 14pt bold).
- **1.4.11 Non-text Contrast (AA)**: UI components and meaningful graphical objects **≥3:1** against adjacent colour.

**Game Accessibility Guidelines** (basic/intermediate/full-list pages): basic tier explicitly prioritises
"remapping, text size, colorblindness, and subtitle presentation"; basic items include "Allow controls to be
remapped / reconfigured", "Use an easily readable default font size", "Provide high contrast between text/UI and
background", "Ensure interactive elements / virtual controls are large and well spaced", "Indicate / allow
reminder of controls during gameplay"; intermediate/full list adds avoiding required button holds, avoiding
repeated inputs, text colour/low-high contrast choice, adjustable font size, subtitles/captions on before sound,
and "avoid differences between controller and camera movement" unless disablable. The guidelines do not specify
pixel numbers (unlike XAG/WCAG).

### 3.6 Current 2-5 Racer hooks (for normalisation; VERIFIED at 18:12 local / 23:12 UTC, under active edit)

Files under `csharp/src/Racer.Game/Ui/` changed while this research ran (e.g. `Theme.cs` was replaced by tokens in
`Pane.cs`; `Text.cs` gained `Face.Pix = Silkscreen` and `Body400`). Treat the following as a timestamped snapshot and
re-check against the working tree before implementing:

- **Palette** (`Panel/Pane.cs` current lines 5-12): `Ink #11131a`, `Ink2 #1b1e28`, `Ink3 #272b38`, `Paper #f3f0e6`,
  `Hot #ff5a1f`, `Sun #ffd23f`, `Mute #9ba1ae`, `Line rgba(255,255,255,36)`, `Good #46d98a`, `Bad #ff5a5a`,
  `Dark #15171c`, `PanelFill (27,30,40,230)`, `BtnFill (27,30,40,220)`. `FocusRing` is a 3pt `Sun` outline inflated
  3.5pt with 6pt corner radius (`Pane.cs:107-112`); `FocusVisible` gates it (`Pane.cs:33,104`); `Border` has default
  radius 4 (`Pane.cs:90-98`).
- **Fonts** (`Text.cs:12-25`): Saira Extra Condensed 600/800/900 for display, Barlow Semi Condensed 400/500/600/700
  for body, plus Silkscreen Regular as `Face.Pix`; a pixel font is now in the mix, which conflicts with the single
  technical family direction below. `Text.DrawFigures`/`MeasureFigures` equalise digits to the widest digit width
  (previous `Text.cs:107-119`; the helper remains in the concurrent `Text.cs`).
- **HUD snapshot** (earlier `GameUi.Hud.cs`, may have been superseded): 31px Saira speed readout in top-right plate
  with 14px pixel gear; 46×46 pause button at right; minimap `clamp(W*.14, 92, 162)` under it; next-gate pill 16px
  Barlow at top-centre; countdown `clamp(W*.4, 120, 240)` px. These match the brief's defects (small corner speed
  readout, tiny map) and motivate decisions 4–8.

## 4. Gaps and unverified

- No screenshots were opened; all HUD/dashboard claims come from source and data files. Lovely-Sim-Racing's repo
  has no dashboard source in its tree and gt7dashboard source was not read (only tree + licence) — both are gaps.
- Material Design 3, Apple HIG, Fluent 2, Carbon, Polaris, Primer, Atlassian and GOV.UK appear in the lists but
  were not opened; only the automotive DESIGN.md token files were read. The automotive files are website analyses
  (some prose descriptions may not match the current live brand sites) and are not game HUD specs.
- `rdashies`/`bo2`/`f1-dash`/`TinyPedal`/`STK` source was read but not built or executed; timing values are
  configured constants, not measured frame rates on a 1280×720 screen. Their pixel units are their own overlay
  canvases, not points at 1280×720.
- Kenney's Kenney Input Prompts licence is **CC0** per the asset page badge; its zip was not downloaded to inspect
  an internal licence file (unlike Xelu, whose `Readme.txt` was read).
- Font measurements were made on the default variation instance for variable fonts (Oxanium and Saira default to
  light/extra-light); shaping at other weights will scale advances proportionally but was only spot-checked for the
  static Barlow weights and Barlow Semi Condensed. `tnum` behavior was tested with uharfbuzz, not with SkiaSharp
  (`Text.cs` does no shaping today).
- GitHub search covered 30 queries before the search-API limit; query phrasing could miss lists that use other
  words (e.g., "awesome motorsport UI").

## 5. Decisions for 2-5 Racer (normalised to a 1280×720 canvas)

All coordinates/sizes below are points on a 1280×720 canvas; source pixel values are recast or cited. Each rule
is implementable in the existing immediate-mode `Pane`/`Text` pipeline.

1. **Token set for spacing, radii and surfaces.** Adopt a single 8-based ladder
   `4 / 8 / 12 / 16 / 24 / 32 / 48 / 64` and radii `0 (full-bleed strips, selected rows, primary bars) / 2 (pills,
   chips, thumbnails) / 4 (plates, buttons, inputs) / 8 (modal cards only)`. Keep the current palette family
   (`Pane.cs:5-12` at 23:27 UTC: Ink `#11131a`, Ink2 `#1b1e28`, Ink3 `#272b38`, Paper `#f3f0e6`, Hot `#ff5a1f`,
   Sun `#ffd23f`, Mute `#9ba1ae`, Good `#46d98a`, Bad `#ff5a5a`, Dark `#15171c`) but raise HUD plate alpha from
   `PanelFill` 230/255 (0.902) to **≥0.95** (242/255): on a worst-case white backdrop the 0.902 plate blends to
   `#31343d`, where Hot is **3.98:1** and Bad **4.06:1** (fail normal text); at 0.95 they rise to 4.64 / 4.73:1.
   Modal veil 0.78–0.90 over true `#000000`; no pure-black surface otherwise. Put all values in one token class
   and stop local hex literals. Evidence: 8px ladders + 0–4px radii in BMW M/Ferrari/Lamborghini/Renault/Tesla
   tokens (§3.1); plate alpha 0.9 across bo2/TinyPedal and 80–90% irdashies (§3.2); contrast table §3.2.
2. **Typography ladder and tabular figures.** Keep **Barlow Semi Condensed** as the only reading/UI and numeric
   face; drop Saira Extra Condensed from numerals (it has no `tnum`, 8 digit widths 0.277–0.404 em, §3.3) or render
   only uppercase titles with it; drop the Silkscreen pixel face (`Face.Pix` in the concurrent `Text.cs`) from
   numbers and prompts (brief's defect: pixel font mixed with condensed families). Sizes at 1280×720: screen title
   **32px** (display 900 uppercase, tracking 1.5px), section title **22px**, menu row/body **18px** (meets XAG
   console-equivalent 17.3px at 720), secondary **14px** only for non-essential helper text, micro labels **12px**
   uppercase with **+1.0px tracking** and never the only carrier of information. Figures: either shape Barlow
   Semi Condensed with `tnum` (verified **0.507 em** digit advance SemiBold; 0.495 Medium / 0.521 Bold) or keep the
   fixed-cell renderer with that 0.507 em cell; if a dedicated numeric face is wanted, use **Oxanium** or
   **Roboto Condensed** (naturally tabular 0.578 / 0.494 em) rather than Rajdhani/Chakra Petch/Orbitron/Teko (not
   tabular even with `tnum`). Evidence §3.3.
3. **Reserve numeric widths and format readouts.** Every changing number uses tabular digits; reserve fixed fields:
   speed up to 3 digits right-aligned (integer), gear single char (`R/N/1–6`), time `M:SS.tt` (2 decimals) or
   `MM:SS.t`, delta signed with explicit `+`/`−` and 2 decimals (`+0.56`), gate `GATE n/N`, position `P n/3`,
   to-go metres integer. Never use slash-separated status microtext (`Race · P2/3`); split into separate tokens.
   Evidence: bo2 monospaced `CharWidth` and `Lap 000/~000`, delta clamped ±9.99 with forced sign (`Delta.js`);
   f1-dash `tabular-nums` on every timing readout; irdashies `tabular-nums` on delta cells.
4. **HUD frame and hierarchy.** Outer safe margin **16px** on all edges (matches current Pad 16 and STK 10–24px
   inset). Layout zones: top strip y=16–60; bottom instrument cluster y=596–704; map bottom-left **x=16–236,
   y=468–688** (220×220 render + 8px chrome → 236×220 card); no element larger than 1/3 of either axis except the
   car. Remove the 5px full-width top progress bar as the primary gate indicator; give gate progress its own
   labelled chip (below). Evidence: STK anchors speed/energy bottom-right 24/10px inset, map with 10px margins;
   f1-dash/bo2 12–16px card paddings; brief's defects (small speed corner, tiny minimap).
5. **Speed/gear cluster at bottom-right.** Place a **248×104px** plate at x=1016–1264, y=600–704, radius 4,
   `PanelFill` alpha 0.95. Inside: gear numeral **56px** Barlow Semi Condensed Bold (0.507em cell, `Paper`), centred
   in a 64px column at left; speed **48px** SemiBold tabular right-aligned in `Paper`, unit `KM/H` **14px** tracked
   1px `Mute` under speed; optional thin rpm bar **6px high** across plate bottom, fill `Good` with redline slice
   `Bad`; shift flash changes only the gear cell fill for 100–150ms (irdashies `transition-colors 100ms`, shift
   light 200ms) using `Sun` as the flash colour. Contrast: Paper on the dark plate 14.76:1; Good 9.26:1; Bad on
   the dark plate 5.50:1 but only 4.06:1 over white at 0.902 → the 0.95 floor is mandatory for red text. Evidence:
   STK `SPEEDWIDTH=128`/rank 0.4 scale/0.4s digit animation; irdashies `InputGear` sizes; bo2 gear 58px in a 74px
   column; f1-dash 24px readouts are too small for 720p TV.
6. **Top-left event + top-centre gate chip.** Top-left plate **240×60px** at x=16, y=16, radius 4: event name
   **18px** SemiBold uppercase tracking 0.8px in `Paper`, session/position **14px** `Mute` on line 2, credits
   right-aligned **22px** tabular in `Sun` only when changing; stop using the clock as the sole visual anchor.
   Top-centre gate chip width auto (min **220px**, height **44px**) at y=16, centred x=640: line 1 `GATE 3/7`
   **16px** SemiBold `Sun`; line 2 `NEXT RIGHT · 140 m` **14px** `Paper`/`Mute`; arrow glyph 20px `Paper` at left.
   Evidence: bo2/f1-dash labelled headers (session type 18px, current lap 18px monospaced); brief's data list gate
   n/N, next turn, distance; prior HUD's `.ToUpperInvariant()` slash microtext.
7. **Map and next-turn cue.** Enlarge map from `clamp(W*.14, 92, 162)` (≤162px) to **220×220px** at bottom-left
   (x=16, y=468, plus 8px caption strip → card 236×220), 1px inset border `Line`, route stroke **4px** `Sun`,
   car marker **10px** dot `Paper`, target marker **12px** diamond `Good`; caption `M · MAP` **12px** tracked 1.2px.
   When a race is active, keep the top-centre arrow chip as the primary cue and let the map show one static target
   ring (not a pulsing halo). Evidence: STK minimap margins/top margin 3.5× font height and player marker radius;
   XAG 112 map alternative when zoomed; brief's "tiny grid minimap" defect.
8. **Delta bar component.** One widget, bottom-centre above the cluster: plate **232×36px** at x=524–756,
   y=652–688, radius 3, background `#000000` at 0.80. Numeric delta **20px** SemiBold tabular right-aligned
   (`+0.00`), plus a **160×8px** centre-pivot bar under it (radius 2): fill from centre left for slower in `Bad
   #ff5a5a` (or bo2 `#FF6345`), from centre right for faster in `Good #46d98a` (or `#52E052`), `#F0F8FF` 2px centre
   tick. Scale linear to **±2.0 s** full-scale with numeric cap **±9.99 s**; update threshold **0.05 s**
   (hysteresis as irdashies `applyUpdateThreshold`); fill opacity may fade near zero (irdashies formula
   `min(|delta|/scale,1)`), never hide the number. Do not render the temporal delta as a thin moving bar alone
   (irdashies comment on quantisation jitter). Evidence: bo2 Delta Time 115×45, 40px Segoe UI, ±9.99 clamp, green
   `#52E052`/white `#F0F8FF`/red `#FF6345`; TinyPedal 16px bar and ±range mapping; irdashies delta-speed formula
   and 100ms ease-out; contrast table §3.2.
9. **Menu/list rows and input-prompt chips.** List rows **48px high** (matches 48px automotive primary controls
   and ≥24px WCAG target), 8px vertical gap, 16px horizontal padding; label **18px** `Paper`, secondary **14px**
   `Mute`, right-hand figures `tnum`. Input prompts use one bundled CC0 set (prefer **Xelu** — CC0 verified in zip,
   100×100 source PNGs, 595 icons; or **Kenney Input Prompts** 64×64 CC0) rendered monochrome `Paper` at
   **28×28px**, optional keycap plate **36×36px** radius 4, gap 8px, action label **16px**; prompt footer height
   **44px**, bottom-right; show only contextual actions (max 4). Never use Unicode button symbols as glyphs in the
   HUD (XAG 103: Unicode "font glyphs with desired appearances but different meanings" are a failure/narration
   problem). Evidence §3.4, XAG 103, GAG basic remap/large well-spaced controls.
10. **Focus indicator spec (mouse, keyboard, gamepad share one state).** Replace the 3pt `Sun` outline-only ring
    (`Pane.cs:107-112`) with a composite: **2px solid `Sun #ffd23f` border + 12% `Sun` fill over the control** (for
    the selected row/primary button, fill `Sun` at 100% + `Dark #15171c` text (12.42:1)), label weight steps up one
    weight (Barlow Medium→SemiBold) on focus, and a **1.03× scale** transition **120ms ease-out**. Total change must
    cover ≥2px perimeter at ≥3:1 contrast vs both unfocused state and background (WCAG 2.4.13; Sun on the dark
    panel 11.65:1, on white-blended 0.902 panel 8.59:1). Focus indicator must remain on-screen (WCAG 2.4.11) and
    modal open/close must move focus into/out of the modal (XAG 113). Do not rely on a sinusoidal glow/pulse alone
    (STK halo ±10px at 2.09s period is too weak at TV distance).
11. **Modal/confirm and error text.** Modal cards radius **8px**, width `min(440px, 0.92×W)`, padding **24px**,
    title **22px** SemiBold, body **16px** (line-height 1.4), actions **48px high**, full-width stacked with 12px
    gap, destructive action only one red text/plate; focus default on safe choice. Veil `#000000` **0.82**. No drop
    shadows anywhere (Tesla/Lamborghini token files explicitly reject shadows on dark canvases; brief flags
    shadow-heavy UI). Error text must be explicit plain language and never time out.
12. **Accessibility defaults and contrast floor.** Default UI text at 720 is **≥18px** (console XAG 26px@1080 ×
    720/1080 = 17.3px), secondary non-essential ≥14px, and a settings option scales UI text from **100% to 200%**
    (XAG 101: 26→52px at 1080p = 17.3→34.7px at 720; XAG 104 subtitles likewise 200%; icons scale too) with reflow
    validated at 200% (XAG 112). Contrast: body text **≥4.5:1**, large text (≥24px normal or ≥18.7px bold)
    **≥3:1**, non-text UI/focus/graphical cues **≥3:1**, high-contrast mode **≥7:1** (XAG 102/WCAG 1.4.3/1.4.11).
    At the current palette's 0.902 plate alpha on a white backdrop Hot (3.98:1) and Bad (4.06:1) fail normal-text
    contrast; either raise plate alpha to **≥0.95** (Hot 4.64, Bad 4.73) or use `Paper`/`Sun`/`Good` for text and
    reserve Hot/Bad for fills/marks. Signal colour never alone: pair `Good`/`Bad` with `+`/`−` or word.
13. **Hold actions and device remapping.** No menu action requires a hold ≥2 s (XAG 107); add a **Toggle accelerate**
    (and optional brake toggle/assist) alongside triggers, because XAG 107 names holding RT through a 3-minute race
    as an example of an unresolved barrier. Full control remapping for keyboard, mouse and gamepad, with a reset
    and conflict warning; reclaim/map back on B/Esc or pad B (existing defect). Show the active device's glyphs
    (Xelu/Kenney) and auto-switch on input change using rsubtil thresholds as a model: stick deadzone **0.5**,
    mouse movement **200px**, mouse velocity window **0.1s** (settings.tres/ControllerIcons.gd). Subtitles and
    captions (if added) default on for tutorial speech, 200% scalable, background opacity slider 0–100%, mixed
    case (XAG 104).
14. **Motion timings and state feedback.** Use one timing ladder: press/feedback **50ms ease-out** (irdashies
    input-bar fill), focus/hover/color **100ms ease-out** (irdashies delta fill), value flash/shift **150–200ms**
    (irdashies shift light 200ms), modal/overlay enter **200ms ease-out**, screen/telemetry strip enter
    **400ms ease-out** (irdashies broadcast-enter) and nothing bouncy; do not copy Tesla's 0.33s for gameplay
    feedback (too slow for menu nav) or STK's 2.09s pulsing focus halo. Animate only fill/opacity/transform (no
    layout reflow per frame); all animations must set the dirty flag. Show
    countdown 3-2-1 with numeral **≥120px** at 720 (current clamp 120–240) and no motion-blur/skew.

### What NOT to copy

- **Do not bundle or redraw proprietary automotive typefaces** named in the DESIGN.md files (BMWTypeNext,
  FerrariSans, LamboType, NouvelR, Universal Sans) or copy brand colours/sunset gradients wholesale; only the
  spacing/radius/contrast logic transfers. The DESIGN.md files are analyses, not official brand token exports.
- **Do not copy GPL/AGPL source from bo2-official-overlays (GPL-3.0-or-later), TinyPedal (GPL-3.0) or f1-dash
  (AGPL-3.0)** into the C# game; use them as behavioural/numeric references only. STK is GPL-3.0-or-later code
  and its skin data CC-BY-SA; reference only.
- **Do not copy the sim-overlay dense pixel scales directly** (bo2 14px rows/20px pitch, 8–11px badges; irdashies
  10–14px type; f1-dash 10×5px mini sectors) onto a 1280×720 console/TV HUD; they assume a desktop monitor or
  stream overlay. At 720p, use 18px+ body and 22–56px figures (decision 2, 12).
- **Do not copy non-tabular display faces for changing numbers**: Rajdhani, Chakra Petch, Orbitron, Teko, Aldrich,
  Michroma and Saira Extra Condensed all lack working tabular digits (verified widths §3.3); they jitter speed,
  delta and timer readouts unless every digit is forced into a max-width cell.
- **Do not copy Rajdhani/Chakra Petch/Orbitron/Teko visual styling from generic "racing font" lists** just for
  their look — no `tnum`, and Teko's digit widths range 0.211–0.361 em.
- **Do not copy the bare `#FF4400`/`#EF4444` loss colour as small text on arbitrary backgrounds** (TinyPedal
  4.61:1 only on `#222222`; irdashies red on slate-800 3.89:1 fails normal-text contrast); the current
  `Bad #ff5a5a` is 5.50:1 on the dark panel but only **4.06:1** over a white backdrop at 0.902 plate alpha —
  raise plate alpha to ≥0.95 (4.73:1) or use bo2 `#FF6345` (7.12:1 on `#000000`), always with a sign or label.
- **Do not copy Lamborghini's 120px display / 10px micro type ratio (12:1)** or Lamborghini's zero-everything
  radius with 48px+ padding for dense HUD/game menus; editorial hero spacing wastes HUD space.
- **Do not copy STK's sinusoidal focus halo as the only focus indicator**, the skin's 13px 9-slice glass borders,
  or 128px icon buttons inside dense settings lists; and do not copy irdashies's 1px focus ring (below the 2px
  WCAG 2.4.13 perimeter and 3:1 focused-vs-unfocused floor).
- **Do not copy prompt packs without licence hygiene or mix sets**: Xelu and Kenney are CC0 (no attribution
  required, credit optional); promptfont is OFL-1.1 (keep its licence/copyright with the font, do not sell the font
  by itself) and its GitHub copy is archived since August 2025 — verify the current Codeberg copy before use. Keep
  one prompt set across the whole UI; do not mix Xelu (100×100 source PNGs) with Kenney (64×64 assets) in the same
  prompt row.
- **Do not copy a pure black/gold high-contrast luxury palette onto every surface** (Lamborghini `#000`/`#FFC000`,
  Ferrari `#da291c`): the current palette already gives 14.76:1 `Paper` text contrast on dark panels and 9.26:1 /
  5.50:1 `Good`/`Bad` signal contrast (6.83 / 4.06:1 over white at 0.902 alpha); keep one accent (`Sun`) for
  focus/primary action like the automotive tokens, not multiple competing brand colours.
- **Do not copy the 5px full-width progress bar / 31px corner speed readout / 162px minimap arrangement** from the
  current HUD snapshot or the brief's defect list: STK's 128-unit speedometer and 24px inset, and the 26px-at-1080p
  XAG console floor, argue for the larger bottom-right cluster, 220px map and 18px+ menu text specified above.

## Corrections after review

I re-measured the font widths and contrast ratios and checked four licences; they match. Three limits:

- A delta bar needs ghost or split data the game does not record. Out of scope.
- Full control remapping is out of scope for this change.
- The palette quoted for the game was read while I was editing it. Use the values in the source.
