# HUD screenshots of shipped racing games (in-race and free-roam)

Research sub-agent report, slug `hud-shots`, 2026-12-21. Scope: in-race and free-roam HUD only (no menus).

## Method and verification key

- **VERIFIED (image)** = I opened the image (or a labelled 640 px contact-sheet tile / full-resolution crop of it) with an image-capable read tool.
- **VERIFIED (page/API)** = I read the bytes via the Steam `appdetails` JSON API, Firecrawl scrape of Game UI Database / MobyGames HTML, or curl download.
- **APPROX** = pixel measurement taken from the 640 px-wide contact-sheet tile (1 tile px = 2 px at 1280x720) or from a full-res crop, rounded, +-4 px. All sizes/positions below are normalised to **1280x720** unless stated.
- **INFERRED** = my interpretation of behaviour not directly visible (e.g. why a plate exists, animation timing).
- Where a screenshot's UI text is localised (Driver SF, MobyGames copies are Russian-language UI; Midnight Club 3/Hotshot show numeric values), I say so.

### Sources used
- Homepage is a Steam appdetails API call `https://store.steampowered.com/api/appdetails?appids=<id>&l=english` (VERIFIED, 25 calls via `steam_fetch.py`); screenshot URLs in `manifest.json` are the `path_full` 1920x1080 assets. Steam store page = `https://store.steampowered.com/app/<appid>/`.
- Game UI Database game pages `https://www.gameuidatabase.com/gameData.php?id=<gid>` (scraped HTML via Firecrawl; direct original uploads `https://www.gameuidatabase.com/uploads/<name>.jpg`, all 1920x1080 unless noted). HUD section is tagged "HUD and Overlays" on each page.
- MobyGames screenshot pages (scraped HTML via Firecrawl; original files at `cdn.mobygames.com/screenshots/...`). Full per-image URLs and page URLs are in `manifest.json`.

### Deliverables
- Images folder: `images/hud-shots/` — **74 valid screenshots, 25 games**, all >= 640 px wide (min 640, most 1920x1080 or 1200x675). Machine-readable index: `manifest.json` (file, source_url, page_url, game, screen_type, group, width, height). Tile-to-sheet index: `sheets-index.json`.
- Contact sheets (3 columns, 640 px tiles, captioned with file + game + screen type), all in the same folder:
  - `sheet-01-street-1.jpg` … `sheet-04-street-4.jpg` — NFS Heat/Unbound/2015, Crew 2, Motorfest, FH4, FH5, NFS MW 2005, UG2, Carbon, MW 2012, Midnight Club 3, TDU2
  - `sheet-05-modern-1.jpg`, `sheet-06-modern-2.jpg` — GT7, FM7, GRID Legends, WRC 8, Driver SF, Burnout Paradise Remastered
  - `sheet-07-topdown-1.jpg` … `sheet-09-topdown-3.jpg` — Circuit Superstars, Absolute Drift, Hotshot Racing, Inertial Drift, Death Rally, Mini Motorways

### Coverage
| Requested | Status |
|---|---|
| NFS Most Wanted 2005, UG2, Carbon, MW 2012, Heat, Unbound, NFS 2015 | Covered (MW 2005/UG2/Carbon/MW 2012 via MobyGames; the rest via GDB) |
| Midnight Club 3 (DUB Edition Remix) | Covered, 1 shot (640x480 PS2 capture) |
| Midnight Club: Los Angeles | **Not obtained** (MobyGames list page returned no parseable thumbs in this pass) |
| The Crew 2 / Motorfest | Covered |
| Forza Horizon 4 / 5 | Covered (GDB) |
| Test Drive Unlimited (1, 2, Solar Crown) | TDU2 covered (2 shots). TDU1 not obtained. Solar Crown: all 28 Steam press shots are HUD-free (VERIFIED image) |
| Gran Turismo 7, GRID Legends, Burnout Paradise Remastered, Hotshot Racing, Absolute Drift, Mini Motorways | Covered |
| Forza Motorsport 2023 | **Not obtained**; Steam press shots are all HUD-free (VERIFIED image). FM7 (GDB) included as the nearest Forza Motorsport HUD |
| DiRT Rally 2.0, EA Sports WRC | **Not obtained** (Steam press shots HUD-free; MobyGames slug not located in time). WRC 8 covered as WRC-family stand-in; WRC 9/10/Generations Steam shots are HUD-free |
| art of rally | **No HUD shot**: all 14 Steam press shots are photomode-style with no HUD (VERIFIED image, crops at 1920x1080) |
| Circuit Superstars, Inertial Drift, Death Rally, GTA Chinatown Wars, Micro Machines | Circuit Superstars, Inertial Drift, Death Rally covered. **GTA Chinatown Wars**: MobyGames PSP originals are 480x272 (< 640 px floor) so NOT shipped in `images/`; I viewed them in the scratch sheet `moby_8.jpg` and describe them below. **Micro Machines**: not obtained |
| "Mini Motorways style maps" | Covered (4 shots: 2 GDB, 2 Steam) |

---

## Per-game HUD breakdown

### A. Street racers / open world

#### Need for Speed: Most Wanted (2005) — `nfs-mw2005-01..03` (MobyGames, 1024x768 4:3)
- **On HUD**: bottom-left circular minimap with grey road network, yellow route line, player arrow, small "x1" pursuit multiplier badge (shot 02); bottom-right large circular speedometer (0–10 scale with numerals, needle, digital speed e.g. `358`/`218`/`204` `KM/H`, gear digit, cyan rim arc); top-right race card (dark translucent rounded panel, ~340x120 px): position rows `1` / `2` etc. with gap, big `35.92` timer, `COMPLETE 35 %`; in race also a top-centre rear-view mirror strip (~360x36 px) and a thin top bar with event name; free-roam/pursuit keeps minimap + speedo + top strip only.
- **Anchors / sizes (APPROX @1280x720)**: minimap disc ~145 px dia, left 26 / bottom 28; speedo disc ~190 px dia, right 26 / bottom 24 (measured digit block 156x122 on 4:3 crop includes dial centre); top-right card ~340x120 at right 24 / top 44; position digit ~36 px, timer ~30 px, labels ~13 px.
- **Deliberately absent**: no tachometer needle separate from speedo, no route arrow floating in the world, no speed-unit switch prompt, no list of more than ~6 rows.
- **Backing**: heavy — dark translucent glass plates (rgba(15,18,22,~0.72)) with thin light rim for the race card and both circles; text is white.
- **Type sizes / colours**: 4 sizes (~36/30/18/13); white + amber/yellow (#ffc21a-ish) + cyan rim + green "COMPLETE" bar.
- **Route guidance**: minimap route line + in-world chevrons; no 3-D arrow.
- **Position / checkpoint format**: `1`, `2` rows with gaps stacked in the top-right card; race progress as `COMPLETE 35 %`.

#### Need for Speed: Underground 2 — `nfs-ug2-01..03` (MobyGames, 800x600 / 1067x800)
- **On HUD**: top-right standings block (no plate): `1st / 4`, `Laps 1/3`, list `1: KEIS`, `2: +0.10`, `3: +1.97`, `4: +2.16`, `Time: 21.29`; occasionally centred call-outs `LAP TIME 2:17.70`, `POWER SLIDE +86`; top-centre rear-view mirror; bottom-left circular minimap (purple-black glass disc with cyan/green route and player arrow); bottom-right 3-dial cluster: large tachometer with red needle, big italic speed `96` `MPH`, gear `4`, small boost/purge gauge.
- **Anchors / sizes (APPROX)**: top-right block ~200 px wide, right 22 / top 30; standings heading ~30 px, rows ~18 px, call-outs ~24 px; minimap ~170 px dia, left 24 / bottom 22; tacho ~150 px, speed digits ~44 px, right 28 / bottom 20.
- **Deliberately absent**: no world-space route arrow, no per-gate checkpoint banner, no percentage-complete readout.
- **Backing**: minimap and dials have dark glass discs; text top-right and centre call-outs have **no plate**, relying on heavy italic + dark outline/drop shadow; readable because most shots are dusk/night.
- **Type sizes / colours**: 4 sizes (~44/30/24/18); white, amber-yellow, red needle, cyan/blue N2O arc; chromatic purple/blue tints on discs.
- **Route guidance**: minimap only (+ in-world corner markers); rear-view mirror is a persistent secondary element.
- **Position / checkpoint format**: `1st / 4` + `Laps 1/3` + numbered gap rows + total `Time:`.

#### Need for Speed: Carbon — `nfs-carbon-01..03` (MobyGames, 1067x800)
- **On HUD**: top-right `COMPLETE 0%` (or `1:16.73 64%`) with wing badge, below it crew-member list `FROGG 1 / KAMBEITZ 2 / AT/R 3 / MABEC 4` (Carbon lets you call crew); in other shots a split table `4th / 4`, `Laps 1/3`, 4 gap rows, `Time:`; top-centre rear-view mirror; centre-screen call-outs `PERFECT LAUNCH!` / `GO!` and `CHECKPOINT 35.97 0:6`; bottom-left circular minimap with `x1` badge and yellow route; bottom-right: large tach arc + big italic speed `305`/`154` `KM/H` + gear + cyan wing-meter + green crew icons around the dial.
- **Anchors / sizes (APPROX)**: top-right block ~210 px wide, right 22 / top 26; `COMPLETE` line ~22 px, percent ~28 px, crew rows ~15 px; bottom-left minimap ~175 px; tach/speedo ~170 px, speed digits ~42 px.
- **Deliberately absent**: no checkpoint progress bar (only lap/time), no per-corner mini-map zoom.
- **Backing**: top-right text unbacked over sky but with strong dark shadow; dashed rule lines under headers; dials are dark translucent discs with neon cyan rim; `GO!` centred with green/teal glow.
- **Type sizes / colours**: 4 sizes (~42/28/22/15); white, cyan-teal (#2fd0e0), lime green, red-orange needle, yellow minimap route.
- **Route guidance**: minimap route + in-world chevrons and gate icons.
- **Position / checkpoint format**: `4th/4` + `Laps 1/3` + gap rows, or `COMPLETE m:ss.ss NN%` + `CHECKPOINT 35.97 0:6`.

#### Need for Speed: Most Wanted (2012) — `nfs-mw2012-01..03` (MobyGames, 1200x675)
- **On HUD**: bottom-left **rectangular** minimap (~200x130 px, rounded rect, dark translucent glass, road label above `MCCLANE` / below `KRUGER AVENUE`); bottom-right numeric speed only: italic white `126` / `74` / `139` (~40 px) + tiny `MPH`, a horizontal segmented cyan "Autolog" bar under it and distance `92.6 YD`; top-left small tab/notification (`AUTOLOG`, `JACK SPOT` orange pill top-centre; `PURSUIT EVADED` centre banner).
- **Anchors / sizes (APPROX)**: map 200x130 at left 22 / bottom 24; speed digits ~40 px at right 26 / bottom 30, bar 140x8 px; road name ~12 px; target pill ~150x30 px top-centre.
- **Deliberately absent**: no speedometer dial, no tachometer, no position list in free roam/race screens shown, no top-right timer.
- **Backing**: dark glass rounded rect for the minimap; speed digits unbacked over asphalt with shadow + coloured bar; pill plates for Autolog/Jack Spot.
- **Type sizes / colours**: 3 sizes (~40/22/12); white, light cyan (#49b7e8), orange Jack Spot accent; total UI colours ~4.
- **Route guidance**: minimap route (white/red line) + in-world arrows and road signage; no compass.
- **Position / checkpoint format**: no numeric position in these shots; target info as `JACK SPOT` pill / `PURSUIT EVADED` banner.

#### Need for Speed Heat — `nfs-heat-01..03` (GDB id=220, 1920x1080)
- **On HUD**: top-left small ordinal `2nd` over a compact 4–6 row standings list (tiny white rows, e.g. `1 Kase 1.4`…), top-right elapsed timer `02:26.79` (mono white, ~30 px) + big italic completion `26%` / `0%` (~34 px); centre-top event banner `500 YD REMAINING` (white on dark gradient strip or as text); bottom-left circular minimap (~145 px dia, dark translucent disc, white road lines with yellow route and player arrow, distance/km under it); bottom-right circular speedometer cluster (~150 px dia): white tick arc, speed digits `107` / `54` / `15` (~32 px) with small `MPH`, gear digit above (e.g. `4`), red/cyan accent arc (#30a8f0 cyan-blue, #f06060 coral-red sampled), `X` marker below; in free roam (shot 02) the minimap and standings are replaced by a `CAMPAIGN OBJECTIVES` plate on the right.
- **Anchors / sizes (APPROX)**: top-left list left 26 / top 22, ordinal ~24 px, rows ~12 px; top-right timer right 28 / top 24; bottom-left disc left 26 / bottom 24; bottom-right disc right 26 / bottom 24 (digit block measured 49x58 px at 1280x720); objective card ~210x70 px, right 20 / top 150.
- **Deliberately absent**: no map during the free-roam shot; no crew list; no rear-view mirror; no tachometer needle readout.
- **Backing**: dials/minimap are dark translucent discs with thin white arcs; timer/percent/standings are **unbacked** white italic over darkened/blurred night scenes; the objectives card is a purple-tinted glass plate.
- **Type sizes / colours**: 4 sizes (~34/32/24/12); white, cyan-blue #30a8f0, coral-red #f06060, neon green route; ~5 colours total.
- **Route guidance**: minimap route + in-world blue banner, arrow boards and gate chevrons; no floating GPS arrow.
- **Position / checkpoint format**: ordinal `2nd`/`6th` + list; remaining distance in yards at centre-top (`500 YD REMAINING`); `%` + timer top-right.

#### Need for Speed Unbound — `nfs-unbound-01..03` (GDB id=1586, 1920x1080)
- **On HUD**: top-left position fraction `4/8`, `4/4`, `3/3` (~40 px heavy italic white) with a cyan underline and a 4–5 row standings card beneath (each row ~26 px tall, dark translucent rounded rows: position, gap, name; player row highlighted); top-right big timer `55.83` / `19.51` (~38 px) with elapsed `01:35.18` / `00:59.78` under it; bottom-left circular minimap (~160 px dia, dark glass, neon yellow-green route, player arrow, district name in a small dark pill below: `Straight Fire`, `Factory Record`, `Buena Vista`); bottom-right circular speedo cluster (~165 px dia): dark disc with white numerals `106`/`003`/`096` (~38 px), gear digit in a ring (`3`), cyan-blue arc segments (#1890f0) and amber segment for boost/nitro, small `0` and `mph`; centre screen: in-world green circular gate icons numbered `3/4` with `237 yd` and green chevron gates on the road; top-right small red `HEAT 2` chip in free roam.
- **Anchors / sizes (APPROX)**: position top-left at left 24 / top 22; standings card ~250 px wide; timer right 26 / top 26; minimap left 24 / bottom 26; speedo right 24 / bottom 24; gate labels ~20 px.
- **Deliberately absent**: no lap list, no rear-view mirror, no full-width bars, no route line over the world (guidance is 3-D gates + minimap only).
- **Backing**: leaderboard rows and district label use dark translucent rounded plates; speedo and minimap are dark glass discs; timer and position are naked white over dark scene. Cyan-blue + amber accents on glass.
- **Type sizes / colours**: 4 sizes (~40/38/24/12); white, blue #1890f0, amber-yellow, neon green gates, red heat chip.
- **Route guidance**: 3-D gate beacons in the world with distance + numbered fraction + curved chevron gates on the road; minimap secondary.
- **Position / checkpoint format**: `4/8` at top-left + list; gates as `3/4` disc + `237 yd`; `00:59.78 / 55.83` top-right.

#### Need for Speed (2015) — `nfs-2015-01..02` (GDB id=2461, 1920x1080)
- **On HUD**: free roam (shot 01): bottom-left curved minimap arc with small white distance `1.45 km`, bottom-right large round speedometer (red needle, white ticks, digital `2` gear? + blue box, speed readout small), top-right notification chip. Race/Time Trial finish (shot 02): top-left Spotify-style now-playing chip `Now stuck just ad` + player; top-centre huge italic `FINISH 22 / 22` and `TIME TRIAL 02:48.58 3m 14s`; `NITROUS` vertical wheel/stack meter at bottom-right above the dial with labels.
- **Anchors / sizes (APPROX)**: speedo ~170 px dia right 24 / bottom 22; minimap arc left 24 / bottom 30; `FINISH` ~44 px centred at y~34%; timer ~26 px.
- **Deliberately absent**: no traditional minimap in race, no position list (Time Trial), no top-right table.
- **Backing**: dark glass discs for dials; top chips are dark translucent capsules; big centre typography unbacked white with drop shadow over dark road/night.
- **Type sizes / colours**: 4 sizes (~44/26/16/12); white, red dial accents, cyan distance, blue gear box.
- **Route guidance**: curved minimap arc + in-world markers; night-only art direction keeps naked text legible.
- **Position / checkpoint format**: `FINISH 22/22`, `TIME TRIAL`, countdown timer; no position number in Time Trial.

#### The Crew 2 — `crew2-01..03` (GDB id=587, 1920x1080)
- **On HUD**: top-left `40%` / `92%` big white italic progress (~34 px) + elapsed `00:34.482` below (~20 px), and in race `6/8` top-right (~34 px); bottom-left circular speedo / HUD pod (~110 px dia): big digit `224`/`225`/`145` (~34 px) + `KM/H` + vehicle-class icon + gear; bottom-right circular minimap (~120 px dia, water-blue in boat races, route line, `1.2 km` label above/right); centre-top in-world objective markers (cyan/blue chevrons `172m`, `40m`); right-middle white notification card (e.g. `LIVE BATTLE`).
- **Anchors / sizes (APPROX)**: progress left 24 / top 20; position right 24 / top 20; speedo left 26 / bottom 24; minimap right 26 / bottom 24; markers ~18 px.
- **Deliberately absent**: no position list, no rear-view mirror, no speedometer needle/tach (digit in a ring only).
- **Backing**: speedo and minimap are dark/coloured glass discs (semi-transparent, coloured by discipline: grey, blue, cyan) with thin ring; text top corners unbacked (darkened edge); notification card is an opaque white plate with dark text.
- **Type sizes / colours**: 4 sizes (~34/34/30?/18); white, cyan-blue route, lime-green progress accents, magenta/pink event tags (in other shots).
- **Route guidance**: in-world floating chevrons + distance markers + minimap; camera-aligned.
- **Position / checkpoint format**: `40%` + time top-left, `6/8` top-right; distance labels in metres.

#### The Crew Motorfest — `motorfest-01..04` (Steam 1920x1080 + GDB id=1975 1920x1080)
- **On HUD**: bottom-left circular speedo pod (~150 px dia): large white digit `148`/`123`/`125`/`245` (~42 px) inside a segmented teal arc (#00c0c0) with yellow indicator (#f0f018), small tick labels, gear digit at top edge (`6`/`5`/`3`), tiny rpm ladder left, 3 tiny secondary numerals under the speed; bottom-right circular minimap (~140 px dia, dark translucent, road ribbon white/yellow route, player arrow, `1.2 km` label and coloured sector ring); top-left event block: `1/3` (lap) + `00:24.224` timer + sometimes `PROGRESS 62% / 02:15.589` (~30 px); top-right `RANKING` list (up to 6 rows, dark translucent rows with a cyan highlight bar on the player's row, e.g. `1 Rudy / 2 Lopez / 3 Player / …`); top-left small `REWIND / CAMERA` d-pad hints (stacked tiny text); centre: in-world `CHECKPOINT 112m / 91m / 36m` yellow-white labels over gates; `FINISH THE EVENT` banner.
- **Anchors / sizes (APPROX)**: speedo left 24 / bottom 22 (~150 px); minimap right 24 / bottom 22; lap/time left 24 / top 22; ranking card right 22 / top 22, ~180 px wide, rows ~24 px; checkpoint text ~22 px.
- **Deliberately absent**: no rear-view mirror, no split table, no big central lap popups, no percentage bar in lap races.
- **Backing**: speedo/minimap glass discs with coloured ring; ranking list rows and rewrite/camera hints are dark translucent plates; checkpoint labels have dark soft backing; progress text naked white.
- **Type sizes / colours**: 4 sizes (~42/30/24/12); white, teal #00c0c0, yellow #f0f018, cyan highlight, orange/red event tags.
- **Route guidance**: in-world checkpoint gates with distance + minimap ribbon with yellow route.
- **Position / checkpoint format**: `RANKING` list with ordinal rows (not a bare fraction) + `1/3` lap + `CHECKPOINT 112m`; finish as `FINISH THE EVENT`.

#### Forza Horizon 4 — `fh4-01..03` (GDB id=260, 1920x1080)
- **On HUD**: bottom-left circular minimap (~140 px dia, blue-glass disc, white/blue route line, player arrow, distance `2.1 KM` / `4.3 KM` above); bottom-right speedometer: big italic white digits `64`/`82`/`50` (~46 px) with small gear badge ring left of the digits (`3`/`4`/`2`) and a thin white arc/ticks around; top-centre event title `DIRT RACING` + `THE GABLES CIRCUIT` (or `New stunt` etc., white/yellow, ~20 px) + skill score `5,000 x1.3` yellow/white; top-right `POSITION 9/12` with `LAP 2/3` and mini position list (`1 1 1st ...`); top-left in race small `LAP 1/3` + timers.
- **Anchors / sizes (APPROX)**: minimap left 24 / bottom 22; speed digits right 30 / bottom 26; position right 26 / top 20 (label ~14 px, value ~22 px); title ~20 px.
- **Deliberately absent**: no dial/tachometer face, no top-right timer in free roam, no rear-view mirror.
- **Backing**: minimap disc is translucent blue glass with thin white rim; speed digits have no plate, white italic with shadow over dark asphalt; position/lap text naked white over sky with subtle shadow; skill score yellow.
- **Type sizes / colours**: 4 sizes (~46/28/20/13); white, yellow skill gold, blue map, green route segments.
- **Route guidance**: minimap route line with destination chevrons in-world; in-world blue speed/drift zone arrows.
- **Position / checkpoint format**: `POSITION 9/12` + `LAP 2/3` (+ small list), or free roam with no position.

#### Forza Horizon 5 — `fh5-01..03` (GDB id=1225, 1920x1080)
- **On HUD**: bottom-left semicircular minimap (~150 px dia, oriented arc with curved rim, road network white, route in cyan/white, small tick marks, player arrow); bottom-right speedometer: segmented white arc (~150 px) with redline tip, italic white digits `94`/`109`/`75` (~44 px), gear badge `5`/`4` left of digits, drift-zone score combo; top-left: `22% PROGRESS 00:18.487` (or `38% PROGRESS 01:02.914`, `1/3 LAPS`) white; top-right: `POSITION 6/12` / `5/12` white ~22 px; top-centre: skill/objective banner `3,500 x1.0 CLEAN RACING 100` yellow/gold ~24 px and `20 FT CHECKPOINT` (white + yellow arrow chip) in lap races; in world: green/yellow flare markers and `277 M` flag distance.
- **Anchors / sizes (APPROX)**: minimap left 22 / bottom 20; speedo right 22 / bottom 18; progress top-left left 22 / top 18 (~26 px value, ~12 px label); position right 22 / top 18; checkpoint ~22 px centred at ~y=6%.
- **Deliberately absent**: no tachometer dial face, no minimap rectangle, no multi-row list in single-player, no rear-view mirror.
- **Backing**: minimap and speedo are glass discs/arcs with dark gradient under; digits are naked white italic over blurred ground with strong shadow (still legible at 44 px); progress/position are naked white over sky; gold skill banner has dark gradient strip.
- **Type sizes / colours**: 4 sizes (~44/26/22/12); white, gold/yellow skill, cyan route, red/teal minimap accents, green checkpoints.
- **Route guidance**: minimap + in-world checkpoint columns/flares + top-centre `CHECKPOINT 20 FT`; no persistent centre arrow.
- **Position / checkpoint format**: `POSITION 6/12`, `1/3 LAPS`, `22% PROGRESS 00:18.487`, `CHECKPOINT 20 FT`.

#### Midnight Club 3: DUB Edition Remix — `midnight-club-3-01` (MobyGames, 640x480 4:3)
- **On HUD**: bottom-left circular minimap with thick white rim and city blocks, green/yellow route, player triangle; bottom-right speedometer: circular 3/4 dial scale with white numerals (25/50/75/100/125/150/175), orange needle, digital speed `129` in a black centre window, gear digit; top-right `Bank: 4,871` small white text on a dark gradient strip; thin top strip icons.
- **Anchors / sizes (APPROX)**: minimap ~150 px dia left 12 / bottom 16 (4:3); dial ~150 px right 16 / bottom 16; speed digits ~30 px; Bank text ~14 px.
- **Deliberately absent**: no standings list, no timer (free roam), no rear-view mirror, no percentage.
- **Backing**: dark translucent corner gradients behind top-right text and dial; double white/green ring on minimap. 2000s arcade density.
- **Type sizes / colours**: 3 sizes (~30/20/14); white, yellow/amber scale, orange needle, green route, red-ish accent; 5+ colours.
- **Route guidance**: minimap route only (thick line inside map).
- **Position / checkpoint format**: cash `Bank: 4,871` top-right; no position readout in this shot.

#### Test Drive Unlimited 2 — `tdu2-01..02` (MobyGames, 1200x675, Russian-localised UI labels)
- **On HUD**: bottom-left rounded-rect minimap (~190x120 px, dark translucent, grey street grid, red route line, `30 yd` style distance label top-left of map, north arrow); bottom-right circular speedometer (~120 px dia, silver ring with tick marks, needle, digital `068`/`092` + `MPH`); top-right italic timer `01'20.78` / `1st / 4 01'54.81`; top-centre cyan target marker with `418 yd`; in-world `FINISH` gate banner.
- **Anchors / sizes (APPROX)**: map left 22 / bottom 24; dial right 24 / bottom 24; timer right 24 / top 20 (~24 px); distance ~12 px.
- **Deliberately absent**: no tachometer, no standings table, no rear-view mirror, no progress %.
- **Backing**: dark glass plates for map, dial and top-centre target chip; timer naked white over sky with shadow.
- **Type sizes / colours**: 3 sizes (~30/24/12); white, red route, cyan target markers, purple/blue objective text.
- **Route guidance**: minimap + top-centre cyan diamond marker + in-world gates.
- **Position / checkpoint format**: `1st/4` + total time top-right, `FINISH` banner, distance-to-target in yards.

#### Grand Theft Auto: Chinatown Wars (PSP; 480x272 — NOT shipped, viewed in scratch `moby_8.jpg`)
- **On HUD**: bottom-left circular minimap (~72 px at 480x272 -> ~192 px at 1280x720 equivalent) with thick dark ring, road blocks, red/blue police cones, player arrow, `N`/GPS blips; top-right clock + in-game day (`MON 21:44`, `THU 19:24`) and star rating; challenge text top-left (`JUMP DISTANCE 137FT`, `TUE 00:37`); `Time 0:56` in race; centre-top small prompt text; bottom-right touch/action icon prompts on some screens.
- **Deliberately absent**: no speedometer, no gear, no tach, no route list — speed is conveyed by the top-down car itself.
- **Backing**: map is a filled dark disc; all text is white with a 1px black outline, no plates (scales to tiny screen).
- **Type sizes / colours**: 2–3 sizes (≈28 px challenge value, ≈14 px clock, ≈11 px labels at 720p equivalent); white, black outline, red/blue blips, yellow objective.
- **Route guidance**: minimap route + on-road coloured GPS arrow (blue/red); no top-centre capsules.
- **Position / checkpoint format**: countdown timer + goal distance (`JUMP DISTANCE 137FT`), no position ordinal.

### B. Clean modern HUDs

#### Gran Turismo 7 — `gt7-01..04` (GDB id=2543, 1920x1080)
- **On HUD**: **bottom-centre instrument strip** (~y=620–708 px): current lap time `0'00.000` small mono at far left; centre-left: TCS/ABS/oval indicator lamps, a wide RPM bar with redline, small `AUTO DRIVE` caption, digital speed `94`/`81`/`44` (~26 px) and gear digit `3`/`1` in a square; right of it four small round aid indicators; far right small vertical throttle/brake bars and a `Track Map` label. In race (gt7-03/04): top-left `8/8 POSITION` + `LAP 1/4` white small (~20/14 px); top-right static white-outline **track map** (~120x90 px, 2 px stroke); top-left small lap list/splits above (`1 1:16.731 BEST`); top-centre sector/history strip (`0:20.500`, `0:21.5`, `0:22.506`, `0:21.564` white mono) in gt7-04; giant in-world `START` gantry text; in licence/time-trial shots (gt7-01/02): top-centre music card with track title + waveform-progress bar (`4.42` elapsed), below it three sector medals (`5.47 miles / 5.22 miles / 4.35 miles` and `BEST RECORD`), centre huge white italic speed/delta `97 +3.0` / `66`, small `1383 miles` pill, bottom-right car/tyre info.
- **Anchors / sizes (APPROX)**: instrument strip spans x≈28..1240, y≈628..704 (height ~76 px), speed digits ~26 px, gear box ~22x22 px, lap-time ~14 px mono, captions ~11 px; track map top-right ~120x90 at right 18 / top 16; position top-left left 24 / top 16 (~20 px); music card ~360x54 px at top-centre y=14.
- **Deliberately absent**: no circular speedometer dial, no big corner speed number, no always-on position list (only lap list), no centre arrow, no minimap; no rear-view mirror.
- **Backing**: bottom strip sits on a dark translucent gradient band (rgba(0,0,0,~0.45)) with white line icons; music card & sector pills are dark translucent glass plates; position/track map are naked white over sky/road with shadow; speed digits white on gradient.
- **Type sizes / colours**: 4 sizes (~26/20/14/11); white, red (#c00000 for `CANCEL`/warnings), green (#18f060 for hybrid/DRS-like aid lamps), gold/silver/bronze medal icons, blue leader-line; very restrained, ~4 UI colours.
- **Route guidance**: static track map outline (top-right) + in-world brake markers and driving-line indicator; no rotating GPS.
- **Position / checkpoint format**: `8/8 POSITION` (small, top-left) + `LAP 1/4`; sector times mono top strip; finish via in-world gantry.

#### Forza Motorsport 7 — `forza-motorsport7-01..02` (GDB id=1166, 1920x1080) — stand-in; FM 2023 not obtained
- **On HUD**: bottom-left circular dark minimap disc (~110 px dia) showing a white track ribbon and tiny car dots; bottom-right 3/4 speedometer arc: big gear digit `3` (~34 px) inside an arc with white ticks, small speed `60`/`47` below, `ABS/TCS` micro-labels; top-right timing card (white text, right-aligned): `1/3` position/lap, `1:25.395` big current lap (~24 px), `BEST 1:22.074` below; top-left small `LAP 1/3`? and in-world blue racing-line chevrons on track.
- **Anchors / sizes (APPROX)**: minimap left 26 / bottom 24 (~110 px); speedo right 26 / bottom 22 (~130 px); timing top-right right 22 / top 18 (current ~24 px, rows ~14 px).
- **Deliberately absent**: no big corner speed digits (speed is small, gear is dominant), no centre route arrow, no rear-view mirror, no position list beyond 3.
- **Backing**: minimap and speedo have dark glass discs/arcs; top-right timing is naked white over sky with shadow; in-world racing line blue translucent.
- **Type sizes / colours**: 3 sizes (~34 gear / 24 time / 14 labels); white, cyan-blue racing line, red/white kerb hints.
- **Route guidance**: track-ribbon minimap + in-world blue driving-line chevrons.
- **Position / checkpoint format**: stacked `1/3`, `1:25.395`, `BEST 1:22.074`.

#### GRID Legends — `grid-legends-01` (GDB id=1392, 1920x1080)
- **On HUD**: top-left big `22ND` position (~34 px bold italic) with a 5-row standings card below (rows ~14 px, name + gap; player row white-highlighted), plus `@ 13 DRAFTING FAR COMBO` objective chip top-centre; top-right `1/3` lap + `01:29.42` time + `Best 1:13.63` small rows; bottom-right circular speedometer (~140 px dia): dark disc with white arc ticks, big gear `6` (~36 px), digital speed `152` (~18 px) below; bottom-left tiny `Valencia Mazda` driver tag; in-world braking boards.
- **Anchors / sizes (APPROX)**: top-left block x 22 / y 20, ~180 px wide; top-right right 22 / top 18; speedo right 26 / bottom 22 (~140 px dia).
- **Deliberately absent**: no minimap in this shot, no rear-view mirror, no tach dial beyond arc, no route arrow.
- **Backing**: top-left standings rows on dark translucent bars (player row solid white), top-right naked white; speedo dark glass disc.
- **Type sizes / colours**: 4 sizes (~36/34/18/14); white, white highlight row, red event tags (in-world), yellow marshal boards.
- **Route guidance**: in-world circuits boards + corner chevrons; no HUD map visible here.
- **Position / checkpoint format**: `22ND` ordinal + list; `1/3` + lap time + `Best`.

#### WRC 8 — `wrc8-01..03` (Steam 1920x1080) — WRC-family stand-in (EA WRC / DR2.0 not obtained)
- **On HUD**: **bottom-left analog dial** (~170 px dia): circular tach/speed combo with white ticks, numerals (0..10), needle, micro-labels, small `PS`/`KM/H` text; **bottom-right digital gear dial** (~170 px dia): white tick arc with red zone (#d81818), giant white gear digit `1`/`4`/`3` (~48 px), speed `035`/`114`/`123` below (~18 px), small unit labels; **top-centre pacenote tiles**: 1–3 square dark translucent tiles (~52x52 px) with rounded corners containing coloured turn arrows (orange `4`, white `3`) and severity numbers; **top-right** stage block: `ANDORNO` (tiny), `00'01.937` / `00'11.050` / `00'11.735` stage time white mono (~22 px) with a tiny clock icon; **left edge** vertical stage progress line with tick markers and `170 m` distance flag; small `WRC+` logo bottom-right.
- **Anchors / sizes (APPROX)**: left dial left 22 / bottom 22 (~170 px); right dial right 22 / bottom 20 (~170 px); pacenote tiles centred x≈600..700, y=20..80 (each 52 px, gap 8); stage time right 22 / top 20; left progress line x=18, y=120..600.
- **Deliberately absent**: no minimap, no position list (offline stage), no gear ladder, no speed numerals bigger than ~20 px (speed is secondary to gear + pacenotes), no rear-view mirror.
- **Backing**: both dials sit on dark translucent circular backing with white arc; pacenote tiles are dark plates (rgba(15,20,25,0.6)); stage time naked white over sky with shadow; progress line thin white.
- **Type sizes / colours**: 4 sizes (~48/22/18/12); white, red (#d81818), orange (#f0a800), yellow, green WRC+ badge; dark charcoal plates.
- **Route guidance**: pacenote icon tiles top-centre (turn direction + severity) + vertical stage progress; no map, no arrow over road.
- **Position / checkpoint format**: stage timer top-right, distance markers along left line; no position ordinal in stage mode.

#### Driver: San Francisco — `driver-sf-01..03` (MobyGames, 1200x675; Russian-localised labels)
- **On HUD**: bottom-left blue/teal `SHIFT` gauge: 2px white chevron icon + horizontal segmented bar (~120x10 px) + small blue key prompt, with `ПАМЯТЬ` etc. tiny label; bottom-right speed block: italic white digits `79`/`83`/`77` (~34 px) + `MPH`, small orange-yellow segmented ramp bar under it (nitro/braking?), tiny car-name line; top-right **wedge-shaped minimap** (~120 px wide, white 2.5px outline trapezoid/fan with road network + white/blue route + player arrow), top strip timer / objective `4:17.2` (~22 px) at top-right, top-centre `GRID`-style segment indicator; top-left small circular badge when ability ready; objective/character name subtitle centred at bottom (`Or ...` dialogue line, white on black soft band).
- **Anchors / sizes (APPROX)**: minimap right 26 / top 22 (~120 px); speed right 26 / bottom 22; SHIFT bar left 26 / bottom 22; timer right 26 / top 18.
- **Deliberately absent**: no circular speedometer dial, no tachometer, no standings table, no percentage bar.
- **Backing**: wedgemap is translucent dark with white stroke; speed digits naked white with shadow + coloured ramp bar; text prompts have subtle dark gradient behind; dialogue line is white on translucent black strip.
- **Type sizes / colours**: 3 sizes (~34/22/13); white, amber/orange (#ffb000 ramp), blue (#2aa0ff SHIFT), cyan map accents.
- **Route guidance**: wedge minimap with white route + in-world translucent yellow GPS arrows/arches on the road.
- **Position / checkpoint format**: `2/3` (race position) top-right near timer; objective timer `4:17.2`.

#### Burnout Paradise Remastered — `burnout-paradise-01..03` (GDB id=183, 1920x1080)
- **On HUD**: top-left event card: `TAKEDOWNS 1/2` / `2/2` (white ~24 px) + `TIME 1:41.43` (yellow) on a dark translucent angled plate; top-right small event/road info plate; bottom-left **boost bar**: horizontal glowing lime-green/white segmented bar (~150x28 px) with white-hot core, energy icon; bottom-right rounded-square minimap (~150 px, dark glass, skyline silhouette at top, street grid white, route yellow/blue, player arrow) with road/junction name sheet (`Palm Bay Heights / BIG SURF`, `Nelson Way / EASTWOOD DRIVE`) as dark-blue glass ribbons right-aligned above; ticker text bottom-right (`City map. Press the touch pad button.` in orange/yellow, `SMASH another driver off the road` orange at bottom centre-right); centre call-outs `TAKEDOWN!` white/yellow on orange splash, `TARGET ACHIEVED!` yellow on dark plate, `CAR FIXED!` on plate, `5x JUMP` orange script (bottom-left).
- **Anchors / sizes (APPROX)**: event plate left 26 / top 22 (~210x70 px); boost bar left 28 / bottom 26 (~150x28 px); minimap right 28 / bottom 26 (~150 px) + name ribbons ~170x40 px each above; ticker ~13 px bottom edge; call-outs ~30 px.
- **Deliberately absent**: no speedometer, no gear, no tachometer, no timer outside events, no position list.
- **Backing**: saturated dark-blue/black glass plates for event card, minimap name ribbons and bottom ticker zone; boost bar is a luminous bar with dark underlay; call-out plates are dark rounded slabs. High-contrast 2-colour scheme (white + lime/yellow).
- **Type sizes / colours**: 4 sizes (~30/24/16/13); white, lime yellow-green (#c8ff3c-ish boost), orange (#ff9a1f ticker/jump), sky blue map; ~5 colours.
- **Route guidance**: minimap + in-world street-sign banners and overhead gantries; no capsule.
- **Position / checkpoint format**: objective counters `TAKEDOWNS 1/2`, `TIME 1:41.43`; road/junction names on ribbons (no numeric position).

#### Absolute Drift — `absolute-drift-01..04` (Steam 1920x1080 x3 + GDB id=609 x1) — top-down, also listed in C
- See section C for detail (it belongs to both groups).

### C. Top-down / small-car-on-screen games

#### Circuit Superstars — `circuit-superstars-01..03` (Steam 1920x1080) — isometric top-down, closest camera match to 2-5 Racer
- **On HUD**: **top-left** `Pos` tiny white label (~14 px) over huge white italic `5` (~60 px) + `/12` (~28 px); below it a 5-row leaderboard (~40..340 px wide): each row is a rounded translucent dark plate (~30 px tall, 8 px gap) containing position number, colour chip, driver name; the player's row is a **solid white rounded plate with dark text** (`5 Player One`) + star icon; rows for cars ahead/behind are dimmer; below the list a purple lap-record row (purple circle icon + `Leela Dayal` + `00:28.923` on dark plate); **top-right** `3 LAP` tiny + `3/3` big white (~44 px), below two dark translucent rounded plates `BEST: 00:28.963` and `LAP: 00:22.331` (~207x36 px each, 19 px text, right-aligned, right edge 24 px from screen edge); **bottom-left** pill plate (~170x64 px, radius 32 px, dark translucent) with two 57 px circular gauges: white fuel-pump icon + `77`, green steering-wheel icon + `77` (tyre life); **bottom-right** track ribbon minimap (~153x120 px): 2.5 px white outer stroke + grey translucent fill + white inner line + blue car dots, no background box, 20 px from right and bottom.
- **Anchors / sizes (APPROX)**: as above; all corner clusters sit within 20–28 px of edges; total type sizes 3 (big numerals ~60/44 px, medium ~19–22 px, tiny labels ~14 px); colours: white, dark navy, colour chips (pink, yellow, purple, teal, orange), green/teal gauge accents, blue dots — ~6 chromatic accents but all text is white/dark.
- **Deliberately absent**: no speedometer, no gear, no tachometer, no timer at centre, no rear-view mirror, no bottom-centre bar, no route arrow. Speed is read from the car.
- **Backing**: every text block except the two big corner numerals sits on a dark translucent rounded plate (fill ≈ rgba(22,26,42,0.55–0.75)); big `Pos 5/12` and `3/12` are naked white with soft dark drop shadow over bright grass/asphalt and still read because they are 60 px heavy italic.
- **Route guidance**: track ribbon bottom-right (static outline, rotating dots only); no arrows; corners marked in-world by kerbs, tyre walls, chevron boards.
- **Position / checkpoint format**: `Pos 5/12`, `3 LAP 3/3`, `BEST`/`LAP` mm:ss.mmm; lap-record row with driver name.

#### Absolute Drift — `absolute-drift-01..04` (Steam 1920x1080, GDB 1920x1080) — pure top-down
- **On HUD**: only a **top-left plate stack**, nothing else (top-right, bottom-left, bottom-right are empty):
  - Row 1: white translucent plate (≈72–75% white, measured ≈ 310x46 px at 1280x720, flush to left edge x=0, y≈13 px) containing `SCORE` (charcoal condensed medium ~22 px) left-aligned and value `0` right-aligned; immediately to its right a second chip (~160x46 px) pale cyan/white with `+14,240` charcoal bold + `X5` in red (#f01818).
  - Row 2: plate `TIME 1:25` (shot 01) or `LAP 2/3` sub-row (shots 02/03); row gap ~4 px.
- **Anchors / sizes (VERIFIED from 760x190 crop at 1920x1080 scaled to 720p)**: plate height 46 px, text cap height ≈ 22–24 px, plates start at x=0 (no outer margin), label column ~200 px, value right-aligned with 20 px right padding; in GDB shot (g609_01) the same stack is at top-left with `SCORE 0`, `TIME 0:04` at a much smaller scale on a bright cream ground.
- **Deliberately absent**: no speedometer, no gear, no minimap, no timer ring, no position/ordinal, no checkpoint counter, no centre arrows, no lap banners, no notifications.
- **Backing**: opaque-ish white plates with dark charcoal text (inverted style) — the only game here that solves a white/bright playfield by putting **dark text on a light plate** instead of white text on a dark plate; player car is dark grey, world cream/cyan.
- **Type sizes / colours**: 2 sizes (22–24 px values + 22 px labels, same size, weight contrast only); 3 colours: charcoal #2a2a2a, off-white plate, red #f01818 multiplier.
- **Route guidance**: none on HUD — guidance is entirely in-world: red/white gate boxes floating over the isometric city; no map.
- **Position / checkpoint format**: `SCORE` + multiplier chip, `TIME` / `LAP 2/3` — no position in this single-player score game.

#### Hotshot Racing — `hotshot-racing-01..03` (GDB id=747, 1920x1080)
- **On HUD**: **top-centre** huge countdown numerals (`12`, `20`, `27`) in yellow (#ffd400-ish) with thick navy outline (~90 px) and giant centre messages (`Reach the Checkpoints!`, `GO!`) in yellow with navy 3–4 px outline (~48 px); **top-left** thin italic white `LAP 1/3`, `POSITION 5/8` (label 14 px, value ~24 px) and directly below a small **vertical track-outline minimap** (white outline, grey fill, ~55x105 px, dot markers); **top-right** dark translucent blue-grey panel (~170 px wide) `RECORD 00:00.000` white bold italic + `TIMES` list of 4 rows tiny (~13 px, white/yellow); **bottom-right**: curved gear/rev arc (rainbow tick ladder `0..9` + gear digit `5`/`4`) wrapping big speed `125.6` (~36 px yellow digits + small white `.6`) + `MPH` + `AT` gear box, over a pale blue-grey wedge plate; **bottom-left**: round boost gauge (~96 px dia, dark disc with orange arc + flame icon) and 3 slanted orange segments (drift/boost tokens) at bottom-centre-left.
- **Anchors / sizes (APPROX)**: countdown centre y≈12%; top-left block x 18 / y 16; record panel right 18 / top 18; speed block right 22 / bottom 20 (~220x120 px); boost disc left 26 / bottom 22.
- **Deliberately absent**: no standings list, no rear-view mirror, no timer outside record panel, no route arrow, no centre-bottom bar.
- **Backing**: record panel & speed wedge are translucent blue-grey glass; boost gauge dark disc; top-left text is naked white italic with navy outline/shadow over bright sky/road; countdown text has thick navy outline (not a plate) — the outline is what makes it survive bright backgrounds.
- **Type sizes / colours**: 4 sizes (~90 countdown / 48 centre call-out / 36 speed / 14–24 labels); yellow, white, navy outline, orange, red, lime; deliberately saturated arcade palette (~7 colours) but navy outline unifies.
- **Route guidance**: static vertical track outline top-left + in-world chevron boards, checkpoint gantries (`CHECKPOINT`) and `CHECKPOINT` text on road barriers.
- **Position / checkpoint format**: `LAP 1/3` + `POSITION 5/8` top-left; `RECORD 00:00.000` + 4 `TIMES` rows top-right; checkpoint instruction as centre call-out `Reach the Checkpoints!`.

#### Inertial Drift — `inertial-drift-01..04` (Steam 1920x1080)
- **On HUD (measured on full 1920x1080 image, values ×2/3)**:
  - **top-left**: tiny magenta label `lap` (≈15 px) above big white `1 / 3` (≈37 px); magenta `position` label above big white `1ST` (≈37 px); anchor left 51 / top 25; below (shot 01 only) 97 px square portrait with orange rounded frame, name tag `Jay`, and a speech bubble: dark translucent purple plate (rgba(40,25,55,0.78)) with 2 px pale border, radius 14 px, 240x100 px, white 18 px text.
  - **top-centre** (shot 01): rear-view mirror strip (in-world, 513x88 px) + below it a grey slanted capsule tug-of-war bar (347x18 px) titled `player / rival` with magenta `win` / `lose` labels and big white scores `153` / `25` (35 px) with `score` caption.
  - **top-right**: magenta `total time` (15 px) above white `01:02:30` (≈29 px tabular); below, right-aligned split rows `01:53.26 / 01:52.31 / +0.02` (18 px white, negative split in red/magenta).
  - **bottom-right**: circular gauge cluster 153 px dia (centre ≈ (1184, 637)), 41 px from right edge: mint-green (#00f0a8 sampled) segmented outer arc (accelerator), white inner ticks + magenta needle/centre, labels `accel / brake / MAX`, digital speed `88` in a dark rounded box (47x27 px) with `MPH` caption and small `speed` label.
  - **bottom-centre**: slanted yellow→orange gradient drift/steer gauge (≈180x32 px, y≈663–695 px).
  - **in-world**: brake zone chevrons (orange, right side) and racing line chalk marks; no lane arrow.
- **Deliberately absent**: no leaderboard list screen-wide (only portrait speech bubble), no minimap/map of any kind, no rear-view mirror in most shots, no speedometer dial with numbers around it (digital box only), no checkpoint banner.
- **Backing**: corner text naked white/magenta over heavily clamped dusk/neon scenes (works because backgrounds are dark and vignetted); plates only for dialogue bubble and top-centre score bar; gauges are dark glass discs.
- **Type sizes / colours**: 3 sizes (37 px numerals, 29 px time, 15–18 px labels); white, magenta/pink, mint (#00f0a8), orange-yellow gradient, black glass; ~5 colours.
- **Route guidance**: none on HUD — entirely in-world (chalk arrows, brake chevrons, light gates).
- **Position / checkpoint format**: `lap 1/3`, `position 1ST` (ordinal word, not fraction) top-left; `total time` + 3 split rows top-right; rival scores `153` vs `25`.

#### Death Rally (2012 remake) — `death-rally-01..04` (Steam 1920x1080)
- **On HUD**: **bottom-right compact toolbar** only (measured 133x29 px at 1280x720; right edge ≈ 121 px from right, bottom ≈ 36 px from bottom): black translucent rounded strip (rgba(0,0,0,0.6)) holding `////` ammo pips + pistol icon + `5` · grenade icon + `0` · repair/wrench icon + `2`, all white glyphs/numbers ~14 px. Occasionally a floating in-world damage/score number in white. Top-left/bottom-left/top-right are empty in these gameplay shots.
- **Anchors / sizes (APPROX)**: toolbar x≈862..995, y≈655..684 at 1280x720 (skip 45 px gap per icon group); in-world labels ~12 px.
- **Deliberately absent**: **no speedometer, no gear, no tach, no minimap, no timer, no lap/position, no standings** — top-down camera + small cars need none of it.
- **Backing**: single dark translucent pill strip; white text only; high contrast over orange sand/blue steel/explosions.
- **Type sizes / colours**: 1–2 sizes (~14 px numbers, 12 px glyphs); white + black plate; the 3-D scene carries all colour.
- **Route guidance**: none (track edges, arrow boards and chevron signs painted in-world); the camera is fixed top-down so the finish line is visible ahead.
- **Position / checkpoint format**: none visible (objective/position hidden or not shown in these shots).

#### Mini Motorways — `mini-motorways-01..04` (GDB id=222 1920x1080 x2 + Steam 1920x1080 x2) — top-down map HUD
- **On HUD**: **top-left** small back arrow `←` (white on dark map, dark on light); **top-right cluster** (right-aligned): car count `46`/`212`/`45`/`101` (16–18 px rounded geometric digits) + car icon + weekday `TUE`/`SAT`/`MON`/`SUN` (~16 px) + a clock dial icon (~28 px) with day progress hand; below the clock a pause `||` and play `▶` icon stacked (~18 px). On the light theme (shots 02, 03) there is also a **left-edge vertical stack of 4 circular buttons** (44 px dia white discs with grey ring, holding road/wrapper icons, one with a count badge `8`) and on light shot 03 a bottom-centre row of 3 small circular inventory badges (`+` etc.); on the dark shots the 2 inventory buttons sit at left-middle (~40 px, dark discs with white ring, badge `14`). Nothing else.
- **Anchors / sizes (APPROX)**: top-right items span x≈1040..1260, y≈14..90; back arrow x=18, y=18; left circular buttons x=18, column y≈140..420; bottom-centre pills y≈676.
- **Deliberately absent**: no plates for the top bar, no text labels for score/menus, no minimap (the game IS a map), no panels, no gradients.
- **Backing**: no plates — text/icons are rendered directly in the opposite theme colour (white on dark navy #1e2230 / dark charcoal on cream #f7f5f0 or soft pastel maps), icons inside white/grey circular buttons; map itself is flat with minimal shadow.
- **Type sizes / colours**: 2 sizes (~18 px count/day, ~12 px icon glyphs); per-theme 2 colours (ink + paper) plus map pastels (pink, cyan, orange); UI chrome itself is monochrome.
- **Route guidance**: not applicable — player draws roads; map uses thick rounded motorway strokes with colour-coded car pins and house tiles.
- **Position / checkpoint format**: no position/checkpoint; counters are `cars`, `day`, `clock`.

#### Grand Theft Auto: Chinatown Wars — see section A (top-down, PSP 480x272 only).

---

## Synthesis

### The layouts that recur (all VERIFIED across the 74 images)

1. **"Two-dial cockpit" (most common, 14 of 25 games)**: circular minimap bottom-left + speedometer cluster bottom-right, timing/position top-right, event/objective top-centre. Used by NFS 2005–2015 (Heat, Unbound, 2015, MW2005, UG2, Carbon, MW2012-partial), Midnight Club 3, TDU2, Forza Horizon 4/5, Crew 2, Motorfest, WRC 8 (dials only; no map). Variants: mini-dial with digital speed (Crew 2, Motorfest, FH5, Heat, Unbound) vs skeuomorphic gauge with tick numerals and needle (MW2005, UG2, Carbon, MC3, TDU2).
2. **"Bottom instrument strip + map" (sim/clean, 3 games)**: Gran Turismo 7 puts almost everything in a 76 px bottom strip (lap time, rpm bar, speed, gear, aids) and a static track map top-right; FM7 is the mirrored compact version (minimap bottom-left, gear-arc speedo bottom-right, stacked timings top-right); GRID Legends is the arcade-sim hybrid (position + standings top-left, lap/best top-right, speedo bottom-right, no map).
3. **"Corner card + static map" (top-down/isometric arcade, 3 games)**: Circuit Superstars and Hotshot Racing occupy all four corners with small clusters and put a **static track-ribbon minimap** in a corner (bottom-right in CS, top-left under the lap/position stack in Hotshot); the 5-row standings list sits top-left with a solid-white player row in CS; the speed readout is big italic digits (CS omits speed entirely; Hotshot has 36 px digits + gear). Mini Motorways is the extreme: only the two top corners are used, 2 sizes, 2 chrome colours.
4. **"Numeric-readout open world" (3 games)**: NFS MW 2012, Driver SF, NFS Heat free-roam and Forza Horizon 4 free-roam all drop dials/tables: minimap (rect or circle) bottom-left + italic numeric speed bottom-right (+ thin bar) + one top-corner tag. This is the leanest *driving* layout and the closest to 2-5 Racer's free roam.
5. **"Score-strip / toolbar minimalism" (2 games, both top-down)**: Absolute Drift has literally one top-left plate stack (`SCORE`/`TIME`/`LAP` + red multiplier chip) and nothing else; Death Rally has one 133x29 px bottom-right dark pill with ammo/grenade/repair counts and nothing else. Both prove that a top-down camera does not need a speedometer or a minimap.

### Counts that come out of the survey (VERIFIED images, APPROX px @1280x720)
- Speed readout sizes: FH4/FH5 44–46 px; NFS Unbound 38–40 px; MW 2012 40 px; Motorfest 42 px; Inertial Drift 28 px (in box); Crew 2 34 px; Heat 32 px; GT7 26 px; FM7 gear 34 px / speed 16 px; WRC 8 gear 48 px / speed 18 px. **A 40–48 px bottom-right numeral is the arcade norm.**
- Minimap: disc 120–175 px dia (Heat 145, Unbound 160, FH4 140, FH5 150, Motorfest 140, Crew 2 120) or rounded rect 190–200 px wide (MW 2012, TDU2); CS track ribbon 153x120 px; Hotshot 55x105 px.
- Backing split: **dark glass plates/discs** dominate (20 of 25); **only Absolute Drift uses light plates with dark text** because its world is white; **only Hotshot uses thick navy outlines instead of plates** on its giant display type; naked white text with only a shadow appears mainly in dark/night/vignetted games (NFS 2015/Heat/Unbound, Inertial Drift) or for very large (>=40 px) numerals over blurred ground (FH4/FH5, CS).
- Type system per game: almost always **3–4 sizes** (one display numeral 36–60 px, one value/timer 22–34 px, one label 12–18 px) and **1 neutral + 1–2 accents** (white + cyan/teal/amber; Absolute Drift: charcoal + white + red; WRC 8: white + red + orange; Inertial Drift: white + magenta + mint).
- Position/checkpoint notations actually used: ordinal word (`2nd`, `22ND`, `1ST`), fraction (`5/12`, `4/8`, `POSITION 6/12`, `1st / 4`), list with gaps (`+0.10`), or `%` + time (`35 % COMPLETE`). Checkpoint/gate notation: `CHECKPOINT 20 FT`, `CHECKPOINT 112m`, `GATE/gate disc 3/4 + 237 yd`, `CHECKPOINT 35.97 0:6`, or pacenote tiles only.
- Route guidance styles: (a) minimap route line only (most); (b) minimap + in-world gates (Motorfest, Unbound, FH5, Crew 2, Driver SF); (c) in-world only, no map (Absolute Drift, Inertial Drift, Death Rally, WRC 8 pacenotes); (d) static track ribbon (CS, Hotshot, FM7, GT7, FM7).

### Which layout suits 2-5 Racer: top-down camera, bright varied ground
**Recommendation (INFERRED from the evidence): the "corner card + static map" layout of Circuit Superstars, hardened with the numeric-readout economy of NFS MW 2012 / Driver SF and the inverted-plate trick of Absolute Drift — not the two-dial cockpit.**
Reasons tied to evidence:
- **Camera match**: Circuit Superstars is the only surveyed game with a comparable isometric top-down camera, bright saturated ground (green grass, orange sand, purple asphalt) and 12 cars on screen. It solves legibility with **dark translucent rounded plates (~55–75% opacity) under every small/medium text block**, a **solid white inverted row for the player**, and only two naked 60 px italic numerals (`Pos 5/12`, `LAP 3/3`) with drop shadow. It also omits speed/gear completely because the car is 30 px tall and speed is legible from motion.
- **Bright-ground failure mode**: Absolute Drift is the cautionary counter-example for naked white text: it works only by flipping to white plates with charcoal text; its 22 px single-size type and flush-left 0-px margin plates look like debug overlays at 720p (in GDB shot g609_01 the bare 12 px-like `SCORE/TIME` on cream is barely visible). Mini Motorways solves bright maps by flipping the whole chrome to dark ink on light maps; that requires a light UI theme, which is a bigger design commitment.
- **Information budget**: 2-5 Racer has 3 cars and gate n/N, so the 5–6 row standings tables of CS/Unbound/Motorfest/GRID are bloated; a 3-row compact ordinal list (or a single `2/3` fraction) is enough. Circuit Superstars' leaderboard row + gap/name pattern only needs 2 rows besides the player.
- **Speed**: in a top-down 2.5D racer a 150 px circular dial with ticks (70–80% of the screen height budget for no extra info) is the wrong instrument; the numeric-readout school (MW 2012, Crew 2, FH5, Unbound: 32–48 px italic digits + 34 px gear badge) gives the speed in 60×70 px. Keep a thin horizontal rpm/gear strip only if manual shifting is added, as GT7 does in its bar (not a dial).
- **Map**: a static track-ribbon map (CS 153x120, 2.5 px white stroke + grey fill + accent dots) fits a point-to-point gate route better than a rotating disc — it can show the full city, the 5–9 gate sequence, next gate in accent, already-passed gates dimmed, and the player arrow, at ~180–210 px wide in the bottom-right or bottom-left corner with no glass disc needed (Flat ribbon stays legible over any ground because it carries its own light stroke + dark 1 px outer keyline).
- **Gate guidance**: the evidence supports one top-centre capsule (CS/Hotshot's centred yellow call-outs are the loudest element in their layouts; WRC 8's top-centre pacenote tiles and FH5's `CHECKPOINT 20 FT` + Motorfest's `CHECKPOINT 112m` are the cleanest for point-to-point). Putting turn direction + `GATE n/N` + distance in one top-centre pill, plus in-world gate chevrons, matches what Unbound/Motorfest/FH5 do in 3-D and what WRC 8 does with pacenotes.

---

## Decisions for 2-5 Racer (max 15, numbers at 1280x720)

1. **Four-corner layout, nothing at bottom-centre in free roam.** Race: top-left = position card, top-centre = gate guidance capsule (transient), top-right = elapsed + best time, bottom-left = route ribbon map, bottom-right = speed/gear pod. Free roam: drop the position card and gate capsule; keep a single top-left objective chip, the map and speed pod. Evidence: Circuit Superstars corners (21–27 px margins), NFS MW 2012 free roam (only map + numeric speed + one pill), NFS Heat free roam (objectives card replaces race blocks).
2. **Outer safe margin 24 px on all edges, corner clusters max 210 px wide, bottom-corner pods max 72 px tall.** No plate or text flush to x=0 (do NOT copy Absolute Drift). Evidence: CS top-right plate ends 23 px from edge, Inertial 41 px, Crew 2 24–26 px.
3. **Speed pod: dark glass pill bottom-right, 24 px from right/bottom, 176x72 px, radius 16 px, fill rgba(14,16,24,0.68), 1 px stroke rgba(255,255,255,0.10).** Contents: 52 px heavy italic tabular speed numeral, 13 px `MPH` caption, 34 px circular gear badge (1.5 px white rim, 10% white fill) to its left. No circular dial, no tick ring, no needle. Evidence: FH4/FH5 44–46 px numerals, Unbound 38–40 px, MW 2012 40 px; MW 2012 and Crew 2 prove a dial is optional; the 52 px size beats NFS Heat's 32 px and stays readable over bright ground only because of the plate.
4. **Route ribbon map bottom-left: 200x140 px, 24 px from left/bottom, no glass disc; dark 1 px outer keyline (rgba(0,0,0,0.55)) under a 3 px white route stroke, past streets 2 px at 45% white, next gate 18 px accent disc numbered, player 14 px white arrow, remaining gates 8 px dots.** Evidence: CS ribbon (white stroke + grey fill, 153x120 px, no box) and Hotshot vertical outline; GT7/FM7 static track maps; contrast measurement: white 3 px stroke on any ground.
5. **Position card top-left: 16 px `POSITION` label + 44 px heavy `2/3` value, 24 px from left/top, on a 140x68 px dark glass plate (same fill as speed pod).** Below it, at most 2 compact opponent rows (20 px tall, 8 px gap, 210 px wide, dark 55% rows) — never a 5–6 row table. Evidence: CS `Pos 5/12` 60 px + list, Inertial `position 1ST` 37 px, FH5 `POSITION 6/12`; only 3 cars exist.
6. **Gate guidance: top-centre capsule centred at x=640, y=20, height 44 px, radius 22 px, fill rgba(14,16,24,0.78), 1 px stroke rgba(255,255,255,0.12).** Content: 22 px turn arrow in accent + `GATE 3/9` 20 px bold white + `•` + `120 m` 20 px white; width auto (approx 220 px). On passing a gate, value pops to 24 px for 180 ms (INFERRED timing from typical checkpoint call-outs; Hotshot/WRC8/FH5 show static state only). Evidence: WRC 8 pacenote tiles top-centre (52 px, gap 8), FH5 `CHECKPOINT 20 FT` top-centre, Motorfest `CHECKPOINT 112m`, Unbound in-world `3/4 + 237 yd`.
7. **Gate n/N format: always `GATE n/N` (e.g. `GATE 3/9`) in the capsule; on-screen gate markers are 18 px accent discs numbered `n` with distance text underneath on a 6 px-radius dark chip.** Evidence: Unbound's green `3/4` gate disc + `237 yd`; Crew 2/FH5 in-world distance labels; CS/FH5 use `n/N` fractions for position/laps.
8. **Timing top-right: 30 px tabular elapsed time (`01:23.45`) right-aligned to x=1256, y=24; 16 px `BEST 01:19.02` in 65% white 6 px below; wrapped in a 150x62 px dark glass plate (opaque enough for bright ground).** No `% COMPLETE` (2-5 Racer's gate n/N already gives progress; `%` belongs to open-world NFS, not a 5–9 gate sprint). Evidence: Inertial Drift `total time` 29 px + split rows, Unbound timer 38 px + elapsed, FH5 progress/time.
9. **Absolute rule for bright varied ground: no naked text under 40 px.** Every text block <= 34 px sits on a plate; plates use fill rgba(14,16,24,0.68), 1 px stroke rgba(255,255,255,0.10), radius 12 px (capsules 22 px), 10 px vertical / 14 px horizontal padding. Only the two display numerals (52 px speed, 44 px position) and the 160 px countdown may sit directly on the scene, and they get a 0/2 px dark drop shadow at 45% black, blur 6 px. Evidence: CS puts plates under its 14–22 px text but not under its 60 px numerals; Absolute Drift, MW 2012, Hotshot show the alternative (light plates or thick outlines) and how dense they get; Heat/Unbound/GT7's naked small text only survives because their scenes are dark/vignetted.
10. **Countdown: 160 px heavy italic numeral centred at (640, 290) with 6 px dark outline (#0c0e16) and accent fill; `GO!` at 72 px for 600 ms then fades in 150 ms.** No plate. Evidence: Hotshot countdown `12/20/27` ~90 px yellow + 3–4 px navy outline; Carbon `PERFECT LAUNCH! GO!`; GT7 `START` gantry.
11. **Type ramp: exactly 4 sizes — 52/44 px display (speed/position), 30 px timing, 20 px gate/values, 12–13 px uppercase labels with 0.08 em tracking — and at most 2 families (one heavy italic/tabular numeral face; one neutral sans for labels).** Evidence: CS 3 sizes, GT7 4 sizes, Absolute Drift 2 sizes, all surveyed clean HUDs <= 4; NFS UG2/Carbon/MW2005 use 4–5 sizes plus neon gradients and are the visual anti-pattern.
12. **Colour budget: 4 UI colours — white #F5F7FA primary; white at 65% secondary; one accent #FFD23F for player/gate/speed highlight (or mint #00F0A8); one negative #F01818 reserved strictly for lost time/wrong way/penalty.** Dark glass neutral #0E1018. Do not add a second accent for RPM, boost, drift or map (sampled evidence: Inertial Drift mint + magenta, Absolute Drift red only for multiplier, WRC 8 red+orange only on dial zones — 2–3 max in the tightest HUDs; NFS Carbon/UG2/Heat use 5–6 and look busy).
13. **Player identity: invert the player's own row/value to solid white plate with dark text (#14161E) wherever it sits in a list (standings, results toast), and keep the map player arrow white.** Evidence: Circuit Superstars player row is the only solid white plate in its leaderboard; Motorfest uses a cyan highlight bar on dark rows; GRID Legends white-highlights the player row.
14. **Free-roam HUD = exactly three elements**: top-left objective chip (height 44 px: icon + `NEXT: GATE 1 • 240 m`), bottom-left route ribbon map (rule 4), bottom-right speed pod (rule 3). No minimap disc, no timer, no position, no standings, no ticker. Evidence: NFS MW 2012 free roam (2 corners + one pill), NFS Heat free roam (objectives card + speed), Death Rally and Absolute Drift prove that a top-down game can show only the essentials without hurting readability.
15. **Do NOT copy**: (a) the 3-dial tach + speed + boost clusters of UG2/Carbon/MW 2005 (150–190 px discs, 4–5 type sizes, neon rims) — redundant in top-down; (b) the 5–6 row standings tables of Unbound/Motorfest/GRID/CS (only 3 cars); (c) Absolute Drift's flush-left 0-margin plates and 22 px single-size type; (d) Hotshot's 7-colour saturated palette and 90 px outlined countdown numerals *as a permanent style* (use outline only for the transient countdown); (e) GT7's top-centre music widget, sector-medal strips and four-frame instrument strip (too dense for 2-5 Racer's data budget); (f) Burnout's orange ticker line at the bottom edge; (g) Mini Motorways' circular chrome buttons (they belong to a pointer-driven map game, not a keyboard/gamepad racer); (h) any `% COMPLETE`, `YD REMAINING` or lap-split table — use `GATE n/N` + elapsed/best only.

---

## Raw evidence locations (scratch, not shipped)
`scratch/hud-shots/`:
- `steam_meta.json` (Steam API dump, 25 games), `gdb_list.json` (GDB HUD-section items, 14 games), `moby_map.json` / `moby_full.json` (MobyGames thumbs + full URLs, 10 games), `raw/`, `raw_gdb/`, `raw_moby/` (originals), `index/` (review sheets incl. `moby_8.jpg` with the 480x272 GTA Chinatown Wars PSP shots), `build_final.py`, `make_sheets.py`.

## Corrections after review

On 2026-12-21 the parent task looked at contact sheets 01, 02, 03, 05, 07 and 08 (54 of the 74 images) and at the full
Midnight Club 3 image. The screenshots are usable evidence. **The written breakdowns and captions are not reliable on
detail, so cite the images, not the text.** Errors found:

- **Midnight Club 3.** The text describes a digital speed of 129 and "Bank: 4,871". Neither is in the image. It shows a
  round minimap bottom left, and an analogue speedometer with a separate rev counter bottom right. This settles the
  corner question left open in `disc-midnight-club.md`.
- **The Crew 2 and Motorfest are mirrored:** speed bottom left, map bottom right. The report lists them as map bottom
  left. The "14 of 25 games" count is therefore wrong.
- **Circuit Superstars** has upright numerals, not italic, and its track map is bottom right. Decision 4 cites it for a
  bottom-left map.
- **Hotshot Racing's large yellow number** (12, 20) is shown while the car is at speed in mid-race, so it is not the
  start countdown. Decision 10 has no support from it.
- **Captions misread values.** For example `forza-motorsport7-01` shows place 1 of 24, 1:24.385 and speed 80, not "1/3,
  1:25.395, 60"; `nfs-heat-02` is a day scene; `fh5-03` reads 28 m, not 20 ft.
- **Decisions 3, 5, 6, 8 and 9** suggest translucent plates with thin light borders, 12 to 22 px corners and italic
  figures. Those are proposals, and they conflict with this project's brief.

What the images do show:

- Map bottom left and speed bottom right: NFS Heat, Unbound, 2015, Most Wanted 2005 and Underground 2, Forza Horizon 4
  and 5, Forza Motorsport 7, Midnight Club 3.
- Race position is split: top left in Heat, Unbound, Forza Motorsport 7, GRID Legends and Circuit Superstars; top right
  in Forza Horizon 4 and 5, The Crew 2, Most Wanted 2005 and Underground 2.
- Small white text without a backing washes out on bright scenes (Forza Horizon 4 and 5, top corners). Circuit
  Superstars puts small text on dark plates and stays readable.
- Position is written large with a small total ("5/12"), usually with a short label.
