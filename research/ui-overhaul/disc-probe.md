# My own disc probe

Checked 2026-12-21, reading the images directly and looking at the result. Nothing from the discs is in the repo or the game; this file holds measurements only. It overrides the delegate reports where they disagree.

## Gran Turismo 4 (PS2)

The menus are plain text. `projects/gtmode/gtmode.mproject` (396 KB) lists 35 windows on a 640x480 canvas with positions, colours, fonts and image paths. I composited nine of them from that file and the matching texture packs. Report `disc-forza-gt.md` said this was undecodable bytecode; that is wrong.

| Screen | What it does |
|---|---|
| GarageRoot | One table, ten rows. Column headers sort. Filters (nation, maker, drivetrain) sit above. Car count and page at the foot. |
| BuyCarRoot | The car fills the screen. Price top left, one buy button, car strip across the bottom. |
| BuyCarDialog | An itemised two-column quote, a total on a dark band, then cancel / buy. |
| EventInfoDialog | Title, regulations, a prize for each finishing place, cancel / ok. |
| StatusRoot | Small label above, larger right-aligned value below, on a 52 px pitch. |
| TuningRoot | 3x3 grid, 61 px icon tiles, 24 px labels beneath. |
| SettingPopup | Slider with its value above the handle and words at both ends. |

The race display is a thin dark translucent panel with grey ticks, white fuel arc and a segmented rev bar turning red at the right.

## Midnight Club 3 (PS2)

- Minimap is a round plate with a thin ring.
- Highways are drawn thick and bright, streets thin and dim. For a race the whole city dims and only the route is a crisp line.
- Icons are one-colour glyphs with a dark outline.

## Forza Motorsport 4 (Xbox 360)

Wireframed from the decoded coordinates (1280x720).

- Place is 76 px at top left, total 50 px beside it. Timing rows sit top right on a 21 px pitch.
- The minimap group is bottom left, centred at (169, 591). Gauges are bottom right.
- Pause is a left list, 250 px wide on a 40 px pitch, with standings to its right on a 34 px pitch.
- Car browser has the car in the middle, stats as label, value and bar on a 48 px pitch at the right, and a thumbnail strip along the bottom.

## Midnight Club: Los Angeles (Xbox 360)

Spot checks of the delegate's report. All six string offsets I tried in `hud.xsf` match, and so do CONTINUE, RESTART RACE, NEXT RACE, GO TO GARAGE and the quit placeholder. RETURN TO CRUISE for `pause_return_cruise` is at 0x68d07, not 0x51d23. I did not re-check the rest.
