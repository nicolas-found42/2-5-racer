# Source code of open-source racing games and racing HUD projects (slug: repos)

Research date: 2026-12-21. Read-only source study for the 2-5 Racer UI/HUD overhaul.
Method: read/grepped local checkouts only; nothing built, run, edited or downloaded. Line citations are
`path:line` relative to the roots in the table below. All findings marked **VERIFIED** (bytes read) unless tagged
**INFERRED** (normalisation arithmetic or a rule deduced from code, not observed on screen).
No images were added for this slice (it is a source-code slice); `oversteer-ui-benchmark-20261104` captures were
only listed, not viewed pixel-by-pixel.

## Roots read

| Short name | Local root | Revision | Licence / kind |
|---|---|---|---|
| topdown-racer | `../topdown-racer` | `53e660b2` (2026-12-05) | local sibling, ARM64 assembly, top-down fixed-camera circuit racer |
| tokyo-drift | `../tokyo-drift` | no git metadata | local sibling, C++17 / Raylib, 3D chase drift |
| rx7-drift | `../rx7-drift` | `9b995c39` (2026-12-05) | local sibling, TypeScript / Three.js, 3D chase drift |
| rust-racer | `../rust-racer` | `b9ff5327` (2026-10-26) | local sibling, Rust / Bevy UI |
| cpp-drift | `../cpp-drift` | `1f148f01` (2026-12-07) | local sibling, C++ drift game, pixel-font HUD |
| frankenrace | `../frankenrace` | `9a3901ae` (2026-12-07..14) | local sibling, Rust + Vello HUD |
| vdrift | `../vdrift` | `f835edae` (2026-04-07) | https://github.com/vdrift/vdrift (source only; HUD XML skins live in the separate vdrift-data repo — not present) |
| SuperTuxKart (`stk-code`) | `research/customization-v3/repos/stk-code` | `d9801c67` (2026-12-11) | https://github.com/supertuxkart/stk-code (GPL-3.0-or-later); sparse: `src/config`, `src/guiengine`, `src/karts`, `src/states_screens`, `data/gui/dialogs` |
| Speed Dreams (`speed-dreams`) | `.../customization-v3/repos/speed-dreams` | `e98535c5` (2018-05-24) | https://github.com/argos-research/speed-dreams; sparse: `src/modules/userinterface/legacymenu/racescreens`, `data/data/menu` |
| OpenUG2 | `.../customization-v3/repos/OpenUG2` | `a66dc198` (2026-11-07) | https://github.com/whoismept/OpenUG2 (clean-room NFSU2-style HUD; docs + `src/hud*.c`) |
| nfsu2-web | `.../customization-v3/repos/nfsu2-web` | `9e023021` (2026-11-09) | https://github.com/th0mk/nfsu2-web (clean-room NFSU2 reimpl. runtime) |
| SLRR_rev | `.../customization-v3/repos/SLRR_rev` | `cb3820b6` (2026-11-29) | https://github.com/nedobylskiy/SLRR_rev (Street Legal Redline web reimpl.) |
| nfsmw-2005-re | `.../customization-v3/repos/nfsmw-2005-re` | `0b0701ad` (2026-12-13) | https://github.com/s-b-repo/nfsmw-2005-re (RE notes, no source code) |
| 2-5 Racer baseline | `csharp/src/Racer.Game/Ui/GameUi.Hud.cs` | working tree | current HUD, for "what changes" comparison only |

Not available in the sparse checkouts: SuperTuxKart countdown durations (`src/race`, `src/world` absent), Speed Dreams
in-race HUD (`src/modules/graphic/ssggraph/grboard.*` absent), VDrift HUD page XML (separate data repo). Those gaps are
stated where relevant and not guessed.

---

## 1. What each project does (file + line evidence)

### 1.1 topdown-racer — the closest structural match (top-down, whole circuit on screen)

The whole world is fitted once and never scrolls or rotates (`src/render.S:293-327`, **VERIFIED**):

- World **1200 × 720** units (`Lworld_width`/`Lworld_height`, `src/render.S:745-746`) scaled uniformly by
  `min((W-48)/1200, (H-112)/720)` and centred in a play rectangle whose left/right padding is **48 pt**
  (`Lpadding`, `:748`), top band **112 pt** (`Lbands`, `:749`), bottom footer **40 pt** (`Lfooter`, `:747`);
  clip to the 1200×720 rect (`:317-321`).
- Header text lives in the top band: font **22 pt** (`src/render.S:608-613`), baseline **44 pt** from the top
  (`Ltitle_baseline`, `:750`); circuit label at **x = 24** (`:402-405`); race values
  `"POSITION  %u / 4     LAP  %u / 3"` at **x = 260** (`Lheader_x`, `Lheader_format` `:757`, drawn `:408-423`);
  elapsed time right-aligned at **x = W − 180** (`Ltime_right`, `:752`, `:424-430`).
- Footer: `"BEST LAP   %s       BEST RACE   %s"` at **x = 24, y = 14, font 14** (`:432-447`); status/error text
  right-aligned at **x = W − 225, font 14** (`Lstatus_right` `:753`, `:451-462`).
- Overlay panel (Ready / Paused / Countdown / Results): centred rectangle **580 × 300 pt**
  (`Loverlay_half_width/height` 290/150, `:755-756`), fill `(0.082,0.118,0.165, 0.96)` = **#151e2a @ 96 %**
  (`Loverlay` `:737`), text colour `(0.949,0.933,0.894)` = **#f2eee4** (`Ltext_color` `:735`).
  Title **22 pt** at centre + **30 pt** (`:530-535`); legend **16 pt** at centre y (`:536-540`); controls line
  **16 pt** at centre − 30 pt (`:541-546`). Countdown title is the literal `"STARTING IN %u"` with legend
  `"Get ready · movement begins at green"` (`:772-775`, `:780`), i.e. no big centred digit.
- Results: title at centre + **108 pt** (`Lresults_title_y` `:729`, `:527-532`), rows **16 pt** every **28 pt**
  starting at centre + **60 pt** (`Lresults_row_y` `:730`, `:559-589`) formatted
  `"%u.   %s       %s"` (position, car label byte `'P','1','2','3'` `:788`, time `m:ss.mmm` or `Unfinished`,
  `:756-760`, `:556-572`); legend at centre − **80 pt**; controls at centre + **114 pt** (`:731-732`, `:546-556`).
- Palette (`src/render.S:727-744`): grass **#273d36**, asphalt **#454f5b**, panel **#151e2a**, curbs/text-red
  **#ef8070** (8 pt stroke, 20/20 dash), cars **#5ed2c8, #ef8070, #eac46a, #ba9bef**. Finish line: 10 tiles of
  **12 pt** alternating text colour/panel (`Ltile_size` `:754`, `:333-357`).
- No speedometer, no minimap, no next-turn arrow exist in this renderer. Pause/quit uses native macOS alert menus
  (`src/app.S:1293-1296`, `1706-1714`), not an in-canvas menu; the only menu focus model is "Enter = start,
  Escape = pause/resume, R = restart, M = mute" inside the alert/overlay.
- **Why it matters:** this is what a fixed top-down camera layout looks like when it respects the chassis:
  screen bands (112 top / 40 bottom) are reserved so the circuit never sits under text; the HUD is two strips +
  one centred modal, not floating corner cards.

### 1.2 SuperTuxKart (`stk-code`) — 480-relative HUD scaling

- Minimap scaling is tied to the 480 px minimum height: `scaling = min(frameW, frameH) / 480`
  (`src/states_screens/race_gui.cpp:196-197`); default size `m_minimap_size = 180.0` (i.e. 180 px at 480, doc string
  "480 = full screen height", `src/config/user_config.hpp:1284-1286`), AI icon **16**, player icon **20**
  (`:1288-1292`). Minimap is square `map_size*scaling` (`race_gui.cpp:236-237`). Default anchor bottom-left
  **10·scaling** from both edges (`:249-253`); option 1 = mid-right `W − mapW − 10s`, bottom `3H/4 − mapH`
  (`:239-247`); option 3 = centre-bottom (`:244-249`); hidden = option 2 (`:176`, `:566-567`).
- Minimap icons are drawn at `mapPoint2MiniMap(kart)` with half-size `player_size>>1` / `ai_size>>1`
  (`race_gui.cpp:694-715`) — a fixed world-to-map projection (`track->drawMiniMap(dest)`), i.e. **north-up,
  non-rotating**, icons move (`:590`, `:700`).
- Speedometer: square **128 · min(scaling.X, scaling.Y)** (`SPEEDWIDTH = 128`, `race_gui.cpp:794-796`), anchored
  at bottom-right with right margin **24·scaling.X** and bottom margin **10·scaling.Y** (`:807-811`). View scaling is
  `camera scaling × sqrt(w/800) × sqrt(h/450)` (`race_gui.cpp:369-373`) → at 1280×720 the factor is **1.6**
  before camera scalar (**INFERRED**: assume camera scalar 1 → meter ≈ 205 px, margins 38/16 px).
  Speed bar saturates at **40 m/s** (`speed/40.0f`, `:839-841`) and is a 12-vertex polygon with 9 thresholds at
  1/8 steps (`:844-876`), i.e. a 225°-style arc fill, not a needle.
- Rank digit (`drawRank`): sits inside the speedometer at relative position `(offset.X + 0.64·meterW,
  offset.Y − 0.49·meterH)` (lower-right anchor, `race_gui.cpp:978-981`); font scaled to
  `meter_height / font_height × 0.4` (`:972`), ≈ **82 px digit at 720p**. On rank change it shrinks from 1.0 to
  0.3 over **0.4 s**, then grows 0.3 → 1.0 over another **0.4 s** (`DURATION = 0.4f`, `MIN_SHRINK = 0.3f`,
  `:939-969`). Digit colour is supplied per-frame by the game mode (`:915-920`), white elsewhere.
- Ready/Set/Go: title font, white `SColor(255,255,255,255)`, centred at **x = W/2, y = 0.4·H**
  (`race_gui_base.cpp:739-744`), text switches per world phase (`:756-779`). Timings are in `src/race` which is
  not in this sparse checkout (**gap**).
- Player list icons on the left: `x_base = 10`, `y_base = 25`, icon row height
  `y_space / num_karts − 2`, icon width `ICON_PLAYER_WIDTH * 5 / 6` (`race_gui_base.cpp:793-835`).
- Global music/notification banner uses `fheight`, y = `H − fheight*5/2`, max width `2/3 W`
  (`race_gui_base.cpp:661-674`). Powerup icon scale `UserConfigParams::m_powerup_size * scale`
  (`:403-405`).

### 1.3 VDrift — HUD logic, text formats and countdown (no layout here)

`Game::UpdateHUD` (`src/game.cpp:1448-1597`):

- Position string `place << " / " << total` — **"1 / 4"** with spaces (**VERIFIED**, `:1492-1494`).
- Lap string `cur_lap << " / " << race_laps`, and literal **"0 / 0"** when `race_laps <= 0` (`:1496-1501`).
- Countdown: `pretime = (num_laps > 0) ? 3.0f : 0.0f` (**3.0 s** staging, `:1639`); `Timer::Tick` decrements
  `pretime` (`src/timer.cpp:72-74`). Message rules (`:1510-1522`): while `stagingtimeleft > 0.5` print
  `(int)t + 1` (so **3, 2, 1**, one per second with the "1" only lasting 0.5 s); `0 < t ≤ 0.5` print **"Ready"**;
  `−1 < t < 0` print **"GO"**; after the race print **"You won!"** or **"You lost"**.
- Speed digits are always 3-wide zero-padded: `setfill('0') << setw(3) << int(speed)` (`:1548-1550`) → "042".
  Unit conversion 3.6 (km/h) or 2.237 (mph) (`:1533-1534`). Dial maximum auto-rounds the car's top speed up to the
  next 40 and clamps 120…320 (`:1536-1538`); the HUD receives both `SPEEDO` (dial max) and `SPEEDN`
  (speed/max ratio, `:1547`, `:1575-1579`).
- Tach maximum auto-rounds RPM limit up to next 2000 and clamps 8000…20000; `RPMN` = rpm/max, `RPMR` = redline/max,
  `SHIFT` = 1 when `rpm ≥ redline` (`:1540-1544`, `:1551-1558`, `:1582-1586`).
- Gear tokens **"R"**, **"N"**, or forward number (`:1526-1531`). Time strings `TIME0/1/2` = current/last/best lap
  (`:1590-1592`). ABS/TCS/fuel/NOS flags are **1.0 when active/available, 0.3 when not** (`:1560-1566`).
- HUD visual layout is a GUI-page widget tree (`settings.GetHUD()` default `"Hud"`, `src/settings.cpp:61`,
  `src/game.cpp:1708`); the page XML/PNG skins live in vdrift-data, separate from this checkout (**gap**).

### 1.4 OpenUG2 — 640×480 logical HUD, 235° tach, 500-unit map window

- Logical viewport is **640×480** centred on (0,0), y down; uniform scale `s = min(W/640, H/480)`
  (`docs/cleanroom-hud/SPEC.md:22` section "Composition, fitment", and `docs/HUD_WIDESCREEN.md` option table).
  At 1280×720: `s = 1.5`, a **960×720** 4:3 picture area with 160 px side gutters (**INFERRED** arithmetic).
- Widescreen policy (`docs/HUD_WIDESCREEN.md`): groups whose logical centre `cx < −640/6` move left by
  `D = (W/s − 640)/2` logical units, `cx > 640/6` move right; centred items never move. At 1920×1080
  `s = 2.25`, `D = 106.667` (document's own worked example). `hud_baseline_place_fit` resolves engine-drawn items
  in the 4:3 frame then applies the same classification (`HUD_WIDESCREEN.md`, "Design decisions").
- Tachometer (`SPEC.md`, "Speed, units, gear and RPM"; `docs/HUD_TACHOMETER.md`): needle sweep
  `235° × indicated_rpm / scale_rpm`, zero at straight down, clockwise in y-down space; four scale families
  **7500 / 8500 / 9500 / 10500 RPM**, chosen as smallest ≥ max RPM else 10500; redline arc untrimmed span
  **135°…235.6°**, radius **≈58–61 logical units** (87–91.5 px at 720p); printed top thousand sits at **≈225.6°**
  so the linear 235° rule differs from art by up to **≈6°** (7500 face) / **≈3°** (9500 face)
  (`SPEC.md` capture C1-4). Needle art is a **16×128** paletted sprite whose root is the texture centre
  (`docs/HUD_SPRITES.md` "Geometry and fallback"). RPM updates are stateless per sample (no smoothing,
  `HUD_TACHOMETER.md`).
- Speed readout: integer truncation toward zero of m/s × 3.6 or × 2.237, magnitude only (reverse not negative),
  `KM/H` / `MPH` unit label (`docs/HUD_SPEED_READOUT.md`). Gear text **`R` / `N` / digit** (`SPEC.md`).
  Observed gear digit colour in forward gears was **rgb(255,128,64)** orange against authored grey; skin index
  0–10 selects scale/needle/fill art (`SPEC.md` C1-3, "Skins").
- Minimap: city map texture is a **256×256** DXT3 circular mask (`SPEC.md` "Required standard HUD texture
  sources", mask `Minimap_Mask.tga`); map **rotates by −heading** around the authored centre so player forward is
  up, player glyph stays fixed at centre, north marker **orbits the centre at radius ≈71 logical units**
  (106.5 px at 720p) (`SPEC.md` "Minimap metadata", C1-10). Provisional world window: **500 world units** across
  the authored map width, UV window `500/E`, clamped at edges (exact retail zoom unknown, `SPEC.md`
  "Provisional world/map contract"). No GPS path or POI drawing in the bounded standard path.

### 1.5 nfsu2-web — 640×480 HUD space and metric/imperial distance formatting

- HUD space is **640×480** shown centred in the middle of the screen; wider screens get "extra units on each
  side" and optional edge anchoring of race HUD (`runtime/widescreen.c:4-6, 150-153, 155-211`). Screen in HUD
  units is 640/ui_x wide (`:150-153`).
- GPS distance label (straight-line to destination, shown under the GPS arrow): cloned from the HUD package's own
  `GPS_DISTANCE` label, centred justification bit 5, colour set to **(255,255,255)**, local position
  **(0, −55, 0.5)** and scale **0.7** (`runtime/gpsdistance.c:76-91`). At 720p (s=1.5) that is a **≈58 px
  offset** below the arrow and ≈0.7 HUD-unit label scale (**INFERRED** conversion).
- Distance format (`runtime/gpsdistance_format.h:8-15`, **VERIFIED**): metric — integer `m` below **999.5 m**,
  else **one decimal `km`** (`m/1000`); imperial — integer `ft` below **5279.5 ft**, else **one decimal `mi`**
  (thresholds 1000 / 5280 with a 0.5 guard to avoid showing "1000 m"/"5280 ft").
- HUD auto-hide timers implemented on the host (`runtime/hudbank.c:61-67`): Bank card re-shows after balance
  change for **20 s**, after free-roam start **10 s**, after returning from a menu **8 s**; the top-left message
  box shows **20 s** after a new message, **2 s** while at a marker/door/tuner, **10 s** after start, **8 s**
  after a menu. These are the reimplementation's timers (**VERIFIED** code), not proven retail values.

### 1.6 SLRR_rev — Java gauge atlas, selectable minimap orientation and clamped markers

- Java gauge cluster: an atlas image fills the gauge stage (`src/style.css:257`); needle pin is
  `width:5.49%; height:24.1%; transform-origin:50% 94%` of the gauge stage (`:258`). Readout typography uses
  viewport clamps (`:259-263`): speed `clamp(11px, 1.8vw, 32px)` → **23.0 px** at 1280 wide; gear
  `clamp(10px, 1.4vw, 25px)` → **17.9 px**; mileage `clamp(9px, 1.2vw, 21px)` → **15.4 px**; ink `#10251b`.
- Minimap orientation has three modes: `java` (default, original Java navigator), `north` (north-up),
  `heading` (follow heading) (`src/main.ts:74, 546, 1008-1009`). Zoom default **×2**, persisted in
  localStorage, allowed **0.25–12** (`src/main.ts:75-76, 1010-1014`). Minimap renders at **10 Hz**
  (`now - this.last < 100`, `src/render/navigator-view.ts:52-54`).
- Off-screen/minimap marker clamp is directional in NDC: `scale = min(1, 0.9/|x|, 0.85/|y|)`
  (`navigator-view.ts:12`) so side markers sit at 90 %, top/bottom at 85 % of the minimap viewport.
- Route drawing: if a style exists it builds a world-width ribbon mesh (`navigatorRouteRibbon`, `:17-21`) with the
  style colour/opacity/depth-test off; otherwise a `Line` with colour **#ff4a31** (`:76-80`). Minimap is a
  perspective 3D camera (`fov`, `height`, `yaw`) whose `up` vector is rotated by yaw (`:70-72`), picking
  round-trips through a 5 px click tolerance (`:57-58`).
- A plain driving HUD box also exists: `.drive-hud` fixed top 18 px / left 18 px, padding 12×18, background
  `#0b1014dd`, border `1px #46515a`, radius 6 px, font 20 px bold (`src/style.css:521`).

### 1.7 frankenrace — Vello HUD with explicit pixel geometry

- Unified cluster **308×134 px** (compact 286×124 when viewport < 760 px), anchored **right 16 px**, bottom
  **49 px** in Race mode / **14 px** in Lab mode (`crates/frankenrace-render/src/hud.rs:1319-1332`). Internal split
  at x = 190; chamfer radius 11; RPM strip is **24 stripes** of width 9 px pitch 7 px from x=13, tops from y=16,
  redline stripes are indices ≥ 21 (last 3), lit stripes use lime, unlit red range dark `rgb(134,41,67)`
  (`:1352-1381`). Gear tile x 11–66, y 37–92 with 39 px glyph, colour flips lime/red at ≥ 88 % of redline
  (`:1383-1420`). Steering pod **88×134** docked 6 px left of the cluster (`:1334-1343`).
- Track map: **184×145 px** at **x = 20**, bottom margin **42 px** (Lab: 14) (`:756-764`).
  Route is stroked three times: backing **13 px** at 38 % alpha, casing **8 px**, core **3.8 px** white
  (`:780-788`); sector ticks 1.2 px every ~n/6 samples (`:790-812`); start/finish tick 2.5 px (`:814-833`).
  Player blip is a triangle half-size **10.5 px** on a filled 12 px circle with 1.6 px lime ring; rivals half-size
  **5.5 px**, 1.0 px casing (`:886-900`); all blips clamped to the map rect inset 6 px and separated by at least
  **13 px** (`:845-880`).
- Start lights: chamfered plate **232×50** centred, top at **y = 23** (y = 123 when viewport < 820 px); five
  lamps at x = cx + 32 + i·42, centre y = cy + 25, housing radius **13.5**, lit radius **10** (`:624-688`).
  Countdown **3.25 s** (`crates/frankenrace-sim/src/types.rs:12`, `COUNTDOWN_SECONDS`); lamps fill
  `ceil(5 × fraction)`; "GO!" text **40 px** below the plate (y = cy + ch + 38) fading with the **0.65 s**
  `go_banner_timer` (`hud.rs:692-710`, `weekend.rs:998`).
- Race alerts: lap banner **32 px** at y = 149 with sub-line 13.5 px at y = 172 (`:1853-1872`); wrong-way plate
  **208×38** at y = 184 with pulsing alpha `0.65 + 0.35·sin(15t)` (`:1873-1895`).
- Garage mode hides every race HUD element except the keycap legend (`:1812-1816`) — one explicit
  "different screen, different chrome" rule.

### 1.8 rust-racer (Bevy UI, 1280×720-native pixel values)

- Palette: panel background `rgba(0.03,0.04,0.06, 0.72)`, solid `0.94`, border `rgba(0.85,0.65,0.35, 0.34)`,
  accent `(0.85,0.65,0.35)`, orange `(1.0,0.55,0.16)`, red `(0.95,0.24,0.18)`, text `(0.94,0.95,0.96)`,
  dim `(0.60,0.64,0.68)`; panel radius 2 px, border 1 px (`src/ui.rs:32-55`, `:1188-1193`).
- Speed cluster bottom-centre: container bottom **18 px**, padding 18×10, gap 16, border 1 px; speed numeral
  **48 px** bold with a 12 px `KM/H` suffix; divider 1×46 px; gear label 10 px, gear value **24 px** accent; RPM
  bar **220×5 px** with 10/9 px labels (`src/ui.rs:1169-1286`).
- Drift panel bottom-right: **252 px** wide, right **16**, bottom **18**, padding 10, row gap 6, 1 px border;
  drift angle **20 px** orange, central-zero **6 px** bar filling from 50 %, PENDING/COMBO/BANKED values 15/15/13 px
  (`:1289-1371`).
- Minimap: top-left **(16,16)**, **190×190 px** (`MINIMAP_PX: f32 = 190.0`, `:51`, `:1432-1447`), solid panel bg,
  1 px border, radius 2. Map is a **256×256** baked texture (`src/score_game.rs:35-118`) in fixed world
  orientation (north-up, **no rotation**); the player is an **8×8 px** orange dot pinned to the panel centre
  (`MINIMAP_PX*0.5 − 4`, `ui.rs:1458-1470`) that rotates by car heading while the map image is shifted under it
  (`update_hud`, `:1515-1645`). Roads are 3 px radius circles (road grey `150,150,148`), circuit orange
  `200,130,40` radius 2, coast teal, zones cyan; land `26,30,27` (`score_game.rs:78-115`).
- Timed-run timer top-centre: top **12 px**, padding 16×7, `TIME` 10 px + value 22 px + `BANKED` 10 px/16 px
  divider 1×24; "NEW BEST" 20 px orange; timer turns red and blinks at **4 Hz** when < 10 s remain
  (`ui.rs:1374-1428`, `:1543-1564`). Contextual controls line bottom-left (16,16) 11 px dim (`:1474-1488`).
- Pause menu: keyboard-driven rows (`pause_keyboard`, `:2134-2284`) with volume rows above actions; results screen
  spawned by `spawn_results` (`:2915-3048`).

### 1.9 tokyo-drift (C++/Raylib, 1280×760 reference)

- Scale `s = clamp(min(w/1280, h/760), 0.78, 1.5)` (`src/hud.cpp:19`); HUD persistent panels are rounded rects
  radius 0.09 of short side with 1 px outline `rgba(124,173,180,50)` over ink `rgba(8,17,24,222)`
  (`:10-15`).
- Layout (`layout()`, `:43-59`): margin `24s`; identity top-left at `(24s, 21s)` 315×58; four buttons
  112×34s top-right; score card at `(24s, 108s)` 200×63; **map** bottom-left `(24s, H − 48s − 174s)` size
  **174s × 174s**; **speed panel** bottom-right `(W − 24s − 262s, H − 48s − 154s)` size **262s × 154s**;
  drift panel transient centred at `((W − 290s)/2, H − 48s − 106s)`, hidden below 560 px height (`:63-66`).
  At 1280×720: `s = 0.947` → map **165×165** at x 22.7 bottom 45.5; speed panel **248×146**; speed numeral
  `min(64s, 0.30·w)` = **60.6 px** (`:117`), placed at panel + (17s, 43s); gear **44s = 41.7 px** mint at panel
  right − 45s (`:120-122`); 24 RPM bars, 7s tall, gap 2s, colours mint < 17, amber ≥ 17, red ≥ 21 (`:123-129`).
- Top-centre position readout `"P3"` **23s = 21.8 px** mint, subtitle 9s (`:82-85`, drawn only when w > 1080).
- Map drawing (`:95-107`): inner content 24s smaller each side, uniform fit of the rectangular world
  (`2*halfWidth × 2*halfLength`), 1.2s outline, obstacles 3s squares, player triangle ~6s long with 7s halo circle
  and 2s white dot; no rotation, no route, no compass.
- Countdown/help/pause: pause overlay dims whole screen with `rgba(2,9,14,195)`, panel min(W−32, 610) ×
  min(H−28, 520) with title 27 px at +20 and a single full-width Resume button (`:177-210`). Colour accents:
  mint `(109,236,206)`, amber `(255,194,91)`, red `(244,105,90)`, ink `(8,17,24)` (`:10-11`).

### 1.10 rx7-drift (TypeScript / CSS, 1280×720 CSS px)

- Top bar `.hud-top` inset `max(28px, safe-area-top) 32px auto` (`src/game.css:82-86`); logo tile **39×39**
  skewed −9° (`:105-115`); tool buttons icon 24 viewBox, label 11 px.
- Map box `#mapBox`: left **32**, bottom **78**, **154×184 px**, bg `#10191df5`, border `1px #ffffff1f`, radius 4,
  padding 11; canvas `#map` **130×133** (`src/game.css:281-304`). Map projection: centre (130,133), scale
  **(−2.6, −2.6)** world→px (world +Z up), fixed **north-up**; boundary 0.9 px `#a3b3b1a6`; track dashed
  `[1.8,2.3]` 1 px `#bac7b988`; obstacles `#91a4a546`; player arrow colour **#ff694e** with 5 px glow, rotated
  `−heading` around its own position (`src/game.ts:969-1033`). Practice mode overlays entry/exit/slide zones
  (amber `#ffe1a4`, lime dashed `#d7f796`).
- Dash bottom-right: **184 px** wide, right **32**, bottom **23**, padding 10/12/9, radius 6, 1 px border
  `#ffffff28` (`game.css:355-368`); speed numeral **54 px** (`line-height 0.9`), unit 11 px, gear **27 px** lime
  with a left divider, tach track **6 px** with lime fill to 87 % shift mark then red (`:451-500`).
- Chain counter centred: value **38 px**, label 11 px letter-spacing 4 px, bar 136×2 px (`:510-548`).
- CSS palette: `--white #eeeae1`, `--muted #a8b2b7`, `--red #ff533e`, `--lime #d7f796`, `--hud-backing #10191df5`,
  `--hud-ink #e3eae9` (`:9-18`). Focus ring `2px solid var(--lime)` offset 3 px (`:48-52`). Welcome panel top 24 %
  centred, width min(480px, 100%−36), title 34 px, copy 13 px/1.75, `#0c1216` gradient, 12 px backdrop blur
  (`:576-620`).

### 1.11 cpp-drift (C++, 5×7 pixel font HUD, pure function `hud_layout`)

- Integer scale `u = clamp(min(h/300, w/330), 1, 10)` (`game/hud.cpp:88-92`); at 1280×720 `u = 2`, base margin
  `m = 6u = 12 px`; a text line is `7u + max(1, floor(u/2))` = **15 px** tall at u=2 (`:122`).
- Left column: score panel `(m−2u, m−2u)` width `min(W−2m, 92u)` height `52u` → at 720p **8, 8, 184×104**;
  2×2 buttons below, each `(pw−2u)/2` wide, `11u` tall, gap `2u` (`:208-218`); optional telemetry panel
  `min(W−2m,100u) × 76u` (`:219-223`). Right column: status lines right-aligned from `W−m` (`:214-231`,
  drawn `:422-430`). Tachometer panel: `R = 40u`, `tach_h = R + 62u` (= **204 px** at u=2), panel
  `x = W − m − 2R − 8u` (= **1092**), `y = H − m − tach_h` (= **504**), width `2R + 8u` = **176 px**
  (`:227-230`). Chassis/load panel `46u` above it when space allows (`:236-241`).
- Tach arc: centre `tach.x + R + 4u`, `tach.y + 4u + R`; **45 segments**, sweep from `0.65π` (lower-left) to
  `−0.15π` (lower-right) = **216°**, inner radius `0.80R`, outer `R` with every 5th segment longer; red from
  redline, amber last 1500 RPM below it; unlit segments dimmed to 25 %; limiter blinks at **8 Hz**
  (`:483-506`). Gear drawn at 4u scale (**56 px glyph height** at u=2) inside the arc (`:508-511`), RPM text below,
  speed at 2u (**28 px glyph**) + `KM/H` at u, mode line, boost bar `2R−4u` wide × 3u (`:512-525`).
- Centre banner at **0.22·H** (= 158 px at 720), largest scale `3u` that clears panels (`:308-320`); pause panel
  **150u × 56u** centred (300×112 at 720p) over 35 % black dim; pause title 4u, resume line u amber (`:322-326`,
  `:548-563`). Colours: white `(242,242,235)`, amber `(255,178,31)`, red `(255,46,31)`, cyan `(89,217,255)`,
  dim `(140,145,153)`, panel black 45 % alpha (`:9-18`).

### 1.12 Speed Dreams — results table and menu geometry (640×480 XML base)

- `data/data/menu/raceresultsmenu.xml` (max XML x = 608, y = 450 → base **640×480**, **INFERRED** from extents):
  `nMaxResultLines = 15`, `yTopLine = 320`, `yLineShift = 16` (`:29-34`). Column x/width (all `small_t` font,
  white): Rank 0/20 right; Advance 25/25 right; DriverName 60/135 left; DriverType 200/55 left; CarModel 260/95
  left; TotalTime 370/70 right; BestLapTime 430/70 right; Laps 500/30 right; TopSpeed 530/30 right; Damages
  570/35 right; Pits 605/20 right (`:48-139`). Title label at `(280, 414)` font `medium` (`:153-154`).
  Next/Previous page arrows **24×24** at x = 600, y = 28 / 56 (`:164-179`). Continue button 120 wide at x 460,
  y 44; Replay 150 wide at x 160 (`:192-216`).
- Header labels at y = 346 in opaque yellow `0xFFCC00` (`:286-377`); place gain/loss colours default
  **0xFFFFFF00** yellow and **0xFFAAAAAA** grey, overridable from the XML (`raceresultsmenus.cpp:291-297`).
- Practice results (lap-by-lap): columns LapNumber x80 w40, LapTime x130 w70, BestTime x210 w70, TopSpeed x290 w70,
  MinSpeed x370 w70, Damages x460 w70 all right-aligned `small_t`; Title at (280,414), SubTitle at (282,394)
  (`data/data/menu/practiceresultsmenu.xml`, same key block).
- Navigation model: pure key bindings per screen — `PAGEUP`/`PAGEDOWN` switch results page,
  `ESC`/`RETURN` continue, `F12` screenshot, `F1` help (`raceresultsmenus.cpp:219-250`, `:387-419`); no focus
  cursor on the results screen. In-race HUD source (`grboard.*`) is not in this sparse checkout (**gap**).

### 1.13 nfsmw-2005-re — HUD widget architecture (no pixel values)

- The retail HUD is a `CHudWidgetArray` singleton with **24 widget slots** at object offsets `+0x2c0..+0x32c`
  (`docs/HUD_COMPLETE.md` §2, §4). Two update paths: an 11-slot per-frame walker `CHudWidgetArray_Tick` at
  `0x58ca30` (slots `+0x2dc, 2e0, 2e8, 2ec, 2f0, 310, 314, 318, 31c, 328, 32c`), where each widget ticks iff
  `(widget[8] & widget[6]) || (widget[9] & widget[7])` — two pairs of mode bitmasks gating visibility; `+0x314` is
  the only slot ticked unconditionally (`docs/wave13_hud_walker.md`). Discrete-state widgets (Speedometer,
  HeatMeter, PursuitBoard, etc.) update through a UI event bus instead (`HUD_COMPLETE.md` §1).
- Race-mode gating at construction: mode 1 full HUD, mode 2/5/6 drag subset, mode 3 split-screen co-op, mode 4/6
  drag split; widgets carry per-mode tick filters rather than being rebuilt (`HUD_COMPLETE.md` §2.1, §3).
- **Takeaway:** shipped arcade racers model HUD parts with explicit per-mode visibility masks and separate
  event-driven vs per-frame widgets; there are no layout coordinates in this repo (gap; docs contain RE notes only).

### 1.14 2-5 Racer current HUD (baseline to move away from)

`GameUi.Hud.cs`: top-left pill with event name + `· P{pos}/3` in 12 px pixel font and time in 31 px display
(`GameUi.Hud.cs:27-34`); top-right speed/gear/unit card **31 px** speed, 14 px gear, 12 px unit (`:37-47`); map
card `ms = clamp(W*.14, 92, 162)` px square at top-right starting y = 128, caption `MAP · M` (`:57-69`);
top-centre pill `"gate/N · Right · 123 m"` in 16 px with 16 px padding (`:72-86`); join prompt at
`H − 0.1·H − 44` (`:95-96`); countdown digit `clamp(W*.4, 120, 240)` px at y = 0.26·H (`:100-107`); 5 px gate
progress bar across the very top (`:20-24`). At 1440×900 that is a **162 px** map and **31 px** speed numeral.

---

## 2. Comparison table normalised to 1280×720

All values px unless noted, top-left origin. **VER** = value stated at this size in code/docs or direct arithmetic
with no assumption; **INF** = converted/normalised by me; "—" = not defined in source.

| Project (base) | Speed readout | Gear | Tach / RPM | Position / lap / gate format | Minimap: box, anchor, zoom/rotation | Next-turn / route cue | Countdown | Results / menu layout | Key colours |
|---|---|---|---|---|---|---|---|---|---|
| topdown-racer (pt = px) | — | — | — | `POSITION  n / 4     LAP  n / 3` 22 px at x=260, baseline 44 pt from top (VER, flipped NSView) | none (whole 1200×720 circuit fitted in 48/112/48/40 bands) (VER) | none | `"STARTING IN n"` 22 px in 580×300 centre panel; legend 16 px (VER) | 580×300 overlay; title 22 at +108, 4 rows 16 px every 28 from +60; legend −80; controls +114 (VER) | text #f2eee4, panel #151e2a 96 %, grass #273d36, asphalt #454f5b, accent red #ef8070 (VER) |
| SuperTuxKart (min(W,H)/480 → 1.5) | meter **205** sq bottom-right, margins 38 / 16; saturates 40 m/s (INF) | — | arc polygon fill, 1/8 thresholds (VER) | rank digit **≈82** inside meter at (0.64w, 0.49h), 0.4 s shrink 0.4 s grow (INF) | **270** sq (180·1.5), bottom-left margins **15**; icons 30 player / 24 AI; north-up fixed, icons move (INF) | — | READY/SET/GO 22 pt? title font at (W/2, 288) (position VER; timing n/a) | — | white 255,255,255; translucent icons (VER) |
| VDrift (logic only) | 3-digit zero-padded `"042"`; dial max = ceil40(max speed) clamped 120–320 (VER) | `R` / `N` / digit | RPM max ceil2000 clamped 8k–20k; `SHIFT` flag at redline (VER) | `"1 / 4"`; lap `"1 / 3"` or `"0 / 0"` (VER) | — | — | **3.0 s**; `3`→`2`→`1` (last 0.5 s) → `Ready` 0.5 s → `GO` 1 s (VER) | — | HUD skin XML external |
| OpenUG2 (640×480, s=1.5) | authored numeral; truncation; unit label; 960×720 4:3 area centred (VER+INF) | authored `R/N/digit`; orange rgb(255,128,64) on forward gears (VER) | arc **235°** sweep, needles 16×128; scales 7500/8500/9500/10500; redline arc r **87–91.5** span 135–235.6° (VER+INF) | career bank label `Bank:` right-justified on backing panel; timer group hidden (VER) | authored map in 4:3 package; **500-world-unit** window; rotates −heading, player centred; north ring r **106.5** (VER+INF) | world-space arrow only (out of HUD package) (VER) | — | — | authored tints; gear orange (255,128,64) |
| nfsu2-web (640×480, s=1.5) | Speedometer Units shared with GPS (m/ft) (VER) | — | — | GPS label under arrow at **−58** offset, scale 0.7, centred, white (INF) | 640×480 centred; edge-anchored groups in wide mode (VER) | distance text only: `<999.5 m` → `"123 m"`, else `"1.2 km"`; imperial ft/mi (VER) | — | — | HUD label white (255,255,255) (VER) |
| SLRR_rev (CSS px) | **23** (1.8vw cap 32); ink #10251b on Java atlas (VER) | **17.9** (1.4vw cap 25) | needle pin 5.49 % × 24.1 %, origin 50 % 94 % (VER) | — | Java navigator modes `java`/`north`/`heading`; zoom default ×2 (0.25–12); 10 Hz; markers clamp 90 % x / 85 % y of map (VER) | route ribbon width from style or #ff4a31 1-px line (VER) | — | — | #10251b readouts; #ff4a31 route; hud box #0b1014dd border #46515a (VER) |
| frankenrace (native px) | in 308×134 cluster (right 16, bottom 49); gear tile 39 px (VER) | inside cluster | 24 stripes, 9 px wide pitch 7, red at ≥21 (VER) | cluster + 308×134; banner 32 px y=149 / 172 (VER) | **184×145** at (20, 533) [bottom 42]; fixed track, no rotation; player at real position clamped ≤6 px inside (VER) | route 13 px halo / 8 casing / 3.8 core; tick 2.5; blips 10.5 + 12 ring, rivals 5.5, sep ≥13 (VER) | 232×50 plate at y=23; 5 lamps r=13.5/10 pitch 42; **3.25 s**; GO! 40 px, **0.65 s** fade (VER) | race banner; garage hides race HUD; wrong-way 208×38 at y=184, 15 rad/s pulse (VER) | lime accent, redline red, plate ~rgba(14,16,20,240) (VER) |
| rust-racer (Bevy px) | **48** bold + 12 unit, bottom-centre 18 (VER) | label 10 / value **24** accent (VER) | **220×5** bar, red at ≥0.92, amber 0.78–0.92 (VER) | timer 22 px top 12; red + 4 Hz blink <10 s (VER) | **190×190** at (16,16); 256 texture; north-up, arrow at centre 8×8 rotating (VER) | — | — | pause rows keyboard/volume; results screen in `spawn_results` (VER) | panel rgba(.03,.04,.06,.72) border rgba(.85,.65,.35,.34), accent .85/.65/.35, orange 1/.55/.16, red .95/.24/.18, text .94/.95/.96 (VER) |
| tokyo-drift (s=0.947) | **60.6** bold, in **248×146** card at (1009, 529) (INF) | **41.7** mint, right side of card (INF) | 24 bars 6.6 px tall, red ≥21, amber 17–20 (INF) | `P3` **21.8** top-centre, 8.5 subtitle (INF) | **165×165** at (22.7, 510); fixed world box, no rotation; obstacles 2.8 (INF) | — | pause overlay panel min(W−32,610)×min(H−28,520) title 25.6 (INF) | 4 buttons 106×32 top-right; drift panel 275×72 centred bottom (INF) | ink (8,17,24), mint 109/236/206, amber 255/194/91, red 244/105/90 (VER) |
| rx7-drift (CSS px) | **54** bold at right 32 bottom 23 in **184**-wide dash (VER) | **27** lime with divider | **6** px bar, shift mark 87 % (VER) | chain 38 px centred; brand top-left (VER) | **154×184** box at left 32, bottom 78; canvas 130×133; fixed north-up, world scale 2.6 px/unit; arrow #ff694e (VER) | — | — | welcome panel top 24 %, max 480 wide, title 34 (VER) | #eeeae1, #ff533e, #d7f796, backing #10191df5 (VER) |
| cpp-drift (u=2) | **28** glyph (2u) in tach card at (1092, 504), **176×204** (INF) | **56** glyph (4u) (INF) | 216° arc, **45** segments, 80–100 % R, 8 Hz limiter blink (INF) | status lines top-right, 15 px line (INF) | none | — | — | pause panel **300×112** centre over 35 % dim; banner at y=158 scale 3u (INF) | white 242/242/235, amber 255/178/31, red 255/46/31, cyan 89/217/255, panel black 45 % (VER) |
| Speed Dreams (640×480 base ×1.5) | — | — | — | results header y=346→**519**; rows from y=320→**480**, step 16→**24**, max 15 lines (INF) | — | — | — | columns (x·1.5 + 160 in 960-wide 4:3 region): Rank 160 w30, Advance 198 w38, Name 250 w203, Type 460 w83, Car 550 w143, Total 715 w105, Best 805 w105, Laps 910 w45, Top 955 w45, Dmg 1015 w53, Pits 1068 w30; title (580, 621) (INF) | header yellow #FFCC00; gained #FFFF00, lost #AAAAAA (VER) |
| nfsmw-2005-re | — | — | — | 24 widget slots, 11-slot per-frame walker, per-mode masks (VER architecture) | — | — | walker-ticked countdown bubbles (VER architecture) | — | — |
| **2-5 Racer now** (1440×900) | **31** in top-right pill (VER) | 14 | — | `EVENT · P1/3` 12 px; top bar 5 px gate progress (VER) | **162×162** card at top-right y=128 + caption (VER; `ms = clamp(W*.14,92,162)`) | `gate/N · Right · 123 m` 16 px pill top-centre (VER) | digit `clamp(W*.4,120,240)` = 240 px at y=0.26H (VER) | — | navy cards rgba(0,16,,) / hot orange (see `GameUi.Hud.cs:11`) |

---

## 3. Findings that matter for a top-down 2.5D game

1. **Reserve screen bands, don't float cards over the world.** topdown-racer puts all persistent readouts in a
   112 pt top band and a 40 pt footer with 48 pt side padding, and fits the 1200×720 world strictly inside the
   remaining rectangle (`src/render.S:293-327`). 2-5 Racer's city view is the same problem (car mid-screen,
   buildings fill corners): STK/VDrift-style floating corner cards eat the corners that matter most.
   The evidence across all projects is a **minimap ≤ 190 px** at 720p (rust 190, frankenrace 184×145, rx7 154×184,
   tokyo 165) except STK's 270 px. 2-5's 162 px card is not tiny by area; the problem in the code is that it is a
   separate floating card with a caption and its own frame, plus every other pill is also a rounded card with
   different radius/padding.
2. **Speed numeral size.** Games put the speed numeral at 48–64 px at 720p (rust 48, rx7 54, tokyo 60.6 scaled,
   cpp-drift 56 gear glyph) or inside a ~128-unit gauge (STK 205 px dial, OpenUG2 authored dial). Only 2-5 Racer
   uses a 31 px numeral in a header pill (`GameUi.Hud.cs:38-44`). A bottom-right cluster (speed + gear + RPM)
   of roughly **248–308 × 134–204 px** is the modal answer (tokyo 248×146, frankenrace 308×134, rust 252 drift
   panel, cpp 176×204, rx7 184 wide).
3. **Map rotation policy is a real fork.** Three shipped-source patterns: fixed north-up map with moving/rotating
   player arrow (STK, rust-racer, rx7-drift, topdown-racer full view) or heading-up map with the player pinned
   at the centre and a north marker orbiting at ~71 logical units (OpenUG2, NFSU2), with SLRR exposing both and
   defaulting to the original Java behaviour. 2-5 Racer currently draws a static 240×240 city texture with no
   rotation and a full-city scale (`GameUi.Hud.cs:57-64`); for a point-to-point gate race across a city this is
   the "can't see the next block" failure mode. No project's map draws the GPS route as a series of gates; SLRR
   and frankenrace show the route as a width-carrying ribbon/stroke (3 layers, 3.8 px core) and OpenUG2 rotates
   everything together with one transform so picking and drawing stay in sync.
4. **Route/cue treatment.** The next-gate pill in 2-5 Racer (`16 px`, text-only, top-centre) is thinner than any
   race alert in the corpus: frankenrace uses 32 px title + 13.5 px subline and a 208×38 wrong-way plate with a
   15 rad/s pulse; topdown-racer consumes a whole 22 px title line; VDrift encodes position and lap as
   `"n / total"` and reserves distinct signals for countdown/GO. Distance strings have a proven format: integer
   metres below 1000, one decimal km above, imperial switch at 5280 ft (`gpsdistance_format.h`).
5. **Countdown timing: two projects agree on about 3 s.** 3.0 s (VDrift `pretime = 3.0f`) to 3.25 s (frankenrace `COUNTDOWN_SECONDS =
   3.25`), with a final GO hold of 0.65 s (frankenrace `go_banner_timer`), lamp rows of five at 42 px pitch
   (`hud.rs:668-688`), or plain text (`STARTING IN n`). 2-5 Racer currently draws a giant 120–240 px digit at
   0.26 H with no lamps and no GO hold.
6. **Scaling law.** Three projects tie HUD scale to a reference frame and clamp it: tokyo-drift
   `clamp(min(w/1280, h/760), 0.78, 1.5)`; STK `min(w,h)/480` for the map and `sqrt(w/800)·sqrt(h/450)` for
   gauges; OpenUG2/nfsu2-web `min(W/640, H/480)` uniform fit with a separate wide-edge policy; cpp-drift integer
   `clamp(min(h/300, w/330), 1, 10)`. 2-5 Racer currently mixes `W*.14` clamps, `W*.4` countdown, `W*.1` prompt
   offsets and fixed px paddings — four different scaling rules in one HUD.
7. **Menu windows and focus.** Only sparse evidence was reachable in this slice: Speed Dreams results is a pure
   key-binding screen (PAGEUP/PAGEDOWN/ESC/RETURN/F1/F12), topdown-racer delegates pause/quit to native OS alerts,
   rust-racer implements explicit keyboard row navigation for pause with volume rows before actions
   (`ui.rs:2134-2284`), and 2-5's own prior repo study (`research/customization-v3/repos-ui.md`, ImGui/egui/Gum/
   STK) already covers focus scoring, wrap, repeat (0.275/0.050 s defaults) and scroll-into-view. That earlier
   report is the reference for the focus model; this slice adds no contradicting evidence.
8. **Palette restraint.** The strongest-looking source palettes are single-hue families on near-black ink:
   tokyo-drift ink `#081118` with mint/amber/red accents and 1 px cool outline; rust-racer near-black
   `rgba(8,10,15)` panels with one warm amber accent and 1 px warm border; rx7-drift `#10191d` backing with one
   lime accent and one red; topdown-racer literally two panel colours plus one text colour and four car colours.
   None mixes two display families, faux italic and drop shadows.

## What NOT to copy

- **Don't** copy the CSS skew/hard 39 px tile/9° rotation of rx7-drift or the chamfered machined plates and skewed
  −8° display type of frankenrace — those are other games' signatures and the brief already flags skew + shadows.
- **Don't** copy STK's 270 px minimap or its `0.4 s` rank digit shrink/grow animation (2-5 Racer does rank the
  field, through `Street.Position`; it is the animation that is not worth copying).
- **Don't** copy cpp-drift's 5×7 pixel font (2-5 Racer's pixel font is already called out as a defect) or its
  telemetry/G-ball panels (not relevant).
- **Don't** copy OpenUG2's 10 skin pack / authored 640×480 quad soup — it exists only because it reproduces retail
  NFSU2 assets; the transferable parts are the fitment formula, the 235° sweep rule and the world-window map idea.
- **Don't** copy VDrift's zero-padded `"042"` speed (looks dated) or nfsmw's reverse-engineered mask machinery.
- **Don't** copy topdown-racer's tiny 22 pt header text (`POSITION … LAP …` is 22 px over a 720 world; too small
  for a 1440×900 mac window if left un-scaled) or its native NSAlert pause.

## Decisions for 2-5 Racer

Numbers are for a **1280×720** reference canvas (multiply by `s = clamp(min(W/1280, H/720), 0.80, 1.5)`; at
1440×900 `s = 1.125`). Evidence keys refer to sections above.

1. **One scaling law for the whole HUD.** `s = clamp(min(W/1280, H/720), 0.80, 1.5)`; no other `W*0.xx` formula.
   Evidence: tokyo-drift `hud.cpp:19`; cpp-drift `hud.cpp:88-92`; OpenUG2 `SPEC.md` uniform fit. Replaces the four
   mixed rules in `GameUi.Hud.cs:38,57,95,103`. (INFERRED transfer)
2. **Reserve layout zones at 1280×720 rather than floating cards in corners.** Persistent: a top strip (y 0–56)
   holding event name, `P n/3` and lap/gate counter; a bottom-left map slot **(16, 506, 190×190)**; a bottom-right
   instrument cluster **(x 956–1264, y 537–671)**; everything else (toast, prompt, countdown) is transient and
   centred. Evidence: topdown-racer bands `render.S:293-297`; frankenrace map `hud.rs:758-761` and cluster
   `hud.rs:1326-1332`; rust-racer sides `ui.rs:1432-1447`. (INFERRED synthesis)
3. **Instrument cluster: 308×134 px** (or 286×124 below 760 px window width), right margin 16, bottom margin 49;
   speed numeral **48–60 px** bold with a 12 px unit suffix; gear numeral **24–44 px** accent; RPM as either a
   **220×5 px** bar (rust-racer `ui.rs:1240-1284`) or a **235° arc** (OpenUG2) — choose the bar plus 24 segment
   stripes for legibility. Evidence: frankenrace `hud.rs:1319-1332`; rust-racer `ui.rs:1169-1286`; tokyo-drift
   speed font `hud.cpp:117`. (VER components)
4. **RPM strip: 24 upright bars with a 2 px gap** (tokyo-drift `hud.cpp:123-129`; frankenrace's 9 px
   stripes on a 7 px pitch are slanted by 3.8 px, a skew this brief rules out), redline = last 3 stripes (indices ≥ 21),
   amber 17–20, lime below; limiter state replaces lime with red and blinks at **8 Hz** (`fmod(t*8,1) < 0.5`).
   Evidence: frankenrace `hud.rs:1352-1359`; tokyo-drift `hud.cpp:123-129`; cpp-drift `hud.cpp:491-506`.
   (VER rule, adapted)
5. **Minimap: 184–190 px square at 1280×720, anchored bottom-left (16 px from left/bottom), 1 px border on a
   solid near-black plate, radius 2–4 px, no caption text inside.** Roads drawn as three strokes: **13 px at 38 %
   alpha halo, 8 px casing, 3.8 px white core** (scaled by `s`); start/finish tick **2.5 px**; sectors as 1.2 px
   ticks. Evidence: frankenrace `hud.rs:756-833`; rust-racer `ui.rs:51,1432-1447`. This removes the 162 px card +
   `MAP · M` caption design at `GameUi.Hud.cs:57-69`. (INFERRED transfer)
6. **Map orientation: heading-up during races (player glyph pinned at the map centre, map rotates by −heading,
   north dot orbits on the border ring at 0.375 × box size ≈ 71 px at 190 px box); free roam uses fixed north-up
   with rotating player arrow.** Zoom window during races: **to be tuned here** (OpenUG2's 500 units is
   marked provisional by its authors, and is only 1.3 of our 384-unit blocks; clamped to
   world bounds); free roam shows the whole city. Evidence: OpenUG2 `SPEC.md` "Provisional world/map contract" +
   C1-10 orbit radius; rx7-drift static map + rotated arrow `game.ts:1020-1032`; SLRR `main.ts:1008-1009`
   mode options. (INFERRED transfer of rules)
7. **Player blip 10.5 px triangle inside a 12 px accent ring; rivals 5.5 px triangles; clamp every blip 6 px
   inside the map edge and keep ≥ 13 px separation; next gate is a distinct ring marker on the map with the
   route drawn as a width-carrying ribbon** (styled colour, depth-test off, redraw only when route/style key
   changes). Evidence: frankenrace `hud.rs:845-900`; SLRR `navigator-view.ts:17-21, 76-80`. (VER components)
8. **Route ribbon colours**: halo 38 % alpha, casing near-black, core white; next-gate marker in hot accent;
   on the HUD show **one** centre pill at top-centre (y 64–108, height 44, corner radius 4) reading
   `GATE 3 / 7  ·  RIGHT  ·  120 m` with the turn word in accent colour. Evidence: topdown-racer overlay
   `render.S:755-756`; VDrift `"cur / total"` `game.cpp:1492-1501`; nfsu2 distance thresholds
   `gpsdistance_format.h:8-15`. (INFERRED synthesis)
9. **Distance text format**: below 1000 m show integer metres (`"120 m"`), at/above show one decimal km
   (`"1.2 km"`); imperial below 5280 ft integer ft, else one decimal mi. Evidence: nfsu2-web
   `gpsdistance_format.h:8-15` (exact 999.5 / 5279.5 guards). (VER source rule)
10. **Position/lap strings**: always `"P2 / 3"` and `"GATE 3 / 7"` (races here have gates, no laps) with spaces around the slash and total on the
    right; never a bare `"2/5"`-style token near the logo. Font 22 px for the pair, 12 px capsule label above.
    Evidence: topdown-racer `render.S:757`, VDrift `game.cpp:1492-1501`, vs the brief's "2/5 logo" defect. (VER)
11. **Countdown: 3.0 s total; five lamps (housing r 13.5 px, lit r 10 px, pitch 42 px) in a 232×50 px plate at
    y = 23; one more lamp per second; at zero switch all lamps to green and show "GO!" 40 px below the plate
    holding for 0.65 s**, then fade. No giant 120–240 px digit at 0.26 H. Evidence: frankenrace `hud.rs:624-710`,
    `types.rs:12`, `weekend.rs:998`; VDrift `game.cpp:1639` (3.0 s). (VER source, chosen 3.0 + 0.65)
12. **Results screen**: one centred panel, 580×300 px at 720p, title 22 px at +108 from centre top area,
    four rows 16 px every 28 px starting +60, legend 16 px at −80, controls 16 px at +114; row format
    `"1.   YOU      1:23.456"` (position, name, time or `Unfinished`); winner row tinted accent, others text
    colour. Evidence: topdown-racer `render.S:729-732, 556-589, 756-760`; Speed Dreams
    `raceresultsmenu.xml:29-154` (fixed table rows, right-aligned time column, separate best-lap column). (VER)
13. **Palette (one family on near-black ink)**: ink/panel `#081118` at 92 % alpha, 1 px outline
    `rgba(124,173,180,0.20)`; text `#eef2ec`; dim `#8ca0a9`; accent mint `#6decce`; warning amber `#ffc25b`;
    danger red `#f4695a`. Use tinted car colours only for gate markers. Evidence: tokyo-drift `hud.cpp:10-15`
    (ink 8,17,24; mint 109,236,206; amber 255,194,91; red 244,105,90), rust-racer `ui.rs:32-45`. (VER values)
14. **Motion budget**: only (a) countdown lamp fill + 0.65 s GO fade, (b) limiter blink 8 Hz, (c) timer red +
    4 Hz blink below 10 s remaining, (d) wrong-way plate alpha pulse 0.65–1.0 at ~15 rad/s, (e) focus ring
    2 px accent offset 3 px. Nothing else animates. Evidence: frankenrace `hud.rs:670-695, 1884-1889`;
    rust-racer `ui.rs:1543-1564`; rx7-drift `game.css:48-52`. (VER rules)
15. **Menu focus model (carry from prior research, not this slice)**: single focused control, directional moves
    within a column/row, wrap opt-in per axis, confirm on Enter/A, back on Escape/B, repeat delay 0.275 s /
    rate 0.05 s (nav move ×0.72/×0.80), scroll-into-view keeps the focused item fully visible; results and pause
    screens are keyboard-first rows as in Speed Dreams (`raceresultsmenus.cpp:219-250`) and rust-racer pause
    (`ui.rs:2134-2284`). Evidence: `research/customization-v3/repos-ui.md` §1 (ImGui `imgui.cpp:1796-1797,
    9889-9893`; egui `memory/mod.rs:729-804`). (VER in prior report)

## Gaps / unverified

- No pixels were inspected for this slice; all visual numbers come from code/XML/docs. STK countdown durations,
  Speed Dreams in-race HUD geometry and VDrift HUD skin XML were outside the sparse checkouts / separate data
  repo and are not claimed.
- Normalised 1280×720 numbers flagged INF assume uniform scaling with no OS display scaling (macOS @2x points
  handled as points).
- `oversteer-ui-benchmark-20261104` contains 1920×1080 screenshots of commercial racers (GT6/GT7, FM4, NFS,
  ProStreet, etc.) and a 92-page review deck; they were listed/read at directory level only (see its `REVIEW.md`
  and `deck/` for that evidence) and are not used for numeric claims here.

## Corrections after review

The parent task checked the main citations against the source files on 2026-12-21. The lamp sizes, map strokes, blip
sizes, 24-bar strip, 3.0 s and 3.25 s countdowns, 0.65 s GO hold and distance rule match the code. These claims
were wrong or too strong and are corrected above, except the last two, which are corrected here:

- 2-5 Racer does have race positions (`Street.Position`), and its races have gates rather than laps.
- The frankenrace RPM stripes are slanted, so they do not fit the no-skew rule.
- The 500-unit map window is a provisional value chosen by OpenUG2's authors, not a measured retail value.
- Two projects do not settle countdown timing.
- Finding 3 calls the current minimap a "static texture". It is redrawn every frame; only its whole-city framing is
  fixed (`Render/NavDraw.cs:82`).
- The `MAP · M` caption appears in free roam only, not in races (`GameUi.Hud.cs`, "map").
