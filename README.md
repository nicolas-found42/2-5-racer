# 2-5 Racer · Street

Drive a VW Golf GTI out into Port Sol, race two rivals through city checkpoints and spend your winnings on cars.

## Mac app

2-5 Racer runs on Apple Silicon Macs (macOS 13 or later). Download `2-5-Racer-<version>-macos-arm64.zip` from the [latest release](https://github.com/nicolas-found42/2-5-racer/releases/latest), unzip it and move **2-5 Racer** to Applications.

The app is signed ad hoc and not notarised, so macOS blocks the first launch. Open it once, then go to **System Settings, Privacy & Security** and choose **Open Anyway**. Or run `xattr -dr com.apple.quarantine "/Applications/2-5 Racer.app"` once. Check the download with `shasum -a 256 -c 2-5-Racer-<version>-macos-arm64.zip.sha256`.

Play with a keyboard or standard gamepad. The vibration setting controls gamepad rumble. Press **F11** for fullscreen. Progress is saved to `~/Library/Application Support/2-5 Racer/street.v1.json`.

To build from source, install the .NET 10 SDK and run `dotnet run --project csharp/src/Racer.Game -c Release`. The [development guide](csharp/README.md) covers testing, packaging, and the game data.

## Your first drive

Choose **Free roam**, then **Drive**. The garage is on your left. Go straight to the gold circle and press **E** or click the race name. Driving past keeps you in free roam. The map stays north-up and the arrow in front of the car points along the route.

Cross the gold circles in order. The HUD shows your position, the approaching gate, the direction to take there and the distance. Brake before the intersection, turn in and accelerate as you straighten out. A short handbrake tap swings the tail out. Holding it costs speed. At high speeds the same steering input turns the car less.

| Race | Gates | First | Second | Third |
| --- | ---: | ---: | ---: | ---: |
| Harbor Run | 5 | $3,200 | $1,920 | $1,120 |
| Market Mile | 6 | $5,200 | $3,120 | $1,820 |
| Skyline Cup | 9 | $8,400 | $5,040 | $2,940 |

Win to open the next race. Every finish pays, including replays. The city map keeps your best place and fastest time for each event. Win all three to become city champion. Rivals follow their own lanes and slow down for bends. Cars can pass through one another. Buildings and street furniture have collisions.

## Buying and keeping cars

Open **Map** in free roam to set a destination. The dealer and garage are two blocks apart on the same street. Drive into the marked bay or use the entrance prompt from the street.

- **Dealer** has 1,262 models including the starter. Purchases go to the garage. Use **GPS to garage** to head back in your current car.
- **Garage** shows only cars you own. Browse with the arrows, choose one of five paints and select **Switch & drive**. Paint changes save immediately. A confirmed sale pays 60% of the dealer price. Selling the active car selects another owned car. You always keep at least one.
- **Customize** opens a turntable with bodywork, wheels and stance, paint and livery, lighting and accessories. Browse with the arrows and press Enter to preview a category or fit an option. Confirm a purchase to keep it for this car. V switches to inspection mode. Q and E orbit the car. Esc backs out.
- **Workbench** opens with B in Customize on cars with measured axles. Use the tabs or Q and E to switch views. Up and down select a row. Left and right change the selection or orbit. Enter opens an eight-second quote. Confirm with Enter or cancel with Esc. On a controller use Y to open the bench, shoulders for pages, the D-pad to browse, A to confirm, B to cancel and X or Y for the alternate actions.

### In the workshop

**Mounted** lists the assemblies. Removing a door moves its attached glass, mirror and paint to the shared bin. To move it to another car, open that car’s Workbench, remove its original door, then select the first door in **Bin** and fit it. F limits the list to parts with an available compatible mount. V sells a bin item with its children. Selling a car returns 60% of the value of the car, its purchased cosmetic options and fitted workshop parts. Loose parts stay in the bin.

**Catalog** offers a direct swap or a purchase for the bin. A swap transfers the old part to the bin and leaves compatible children in place. F steps to the next fitting option. Check rim diameter, width, offset, brake clearance and tyre size before buying. Missing wheels, tyres, brakes, driver seat, steering or required engine parts prevent driving. The workshop names the first missing part.

**Tune** compares the current setup with a preview. Adjust spring rate, rebound, ride height, final drive, boost and pressure. V previews the defaults. Only a confirmed tune changes the car. The graph shows simulated power against road speed, with speed expressed relative to the stock top speed.

**Studio** previews paint and decals. Click painted bodywork to position a mark or select a panel and adjust the coordinates, tool, colour, size, rotation and flip. V removes the last mark on the panel. Decal sheets cost $20 for five uses. Each panel holds up to 64 marks. The cabin uses a top-down diagram and the exterior uses regions measured on each imported body. Panel boundaries can differ from the model’s decorative seams.

## Controls

| Action | Keyboard | Standard gamepad |
| --- | --- | --- |
| Steer | A / D or ← / → | Left stick or D-pad |
| Accelerate | W or ↑ | RT or A |
| Brake, hold to reverse | S or ↓ | LT or X |
| Handbrake | Space or Shift | B or RB |
| Enter or race nearby | E or Enter | LB |
| Map in free roam | M | View |
| Pause | Esc or P | Start |
| Recover | R | Y |
| Camera | C | Settings |

Recover returns you to the garage street in free roam. During a race it places you at the last gate facing the next one and adds a second. Settings include three camera modes, auto acceleration, speed units, sound, vibration and shadows.

## Saves

**Erase progress** in Settings resets the street career and retains your settings.
