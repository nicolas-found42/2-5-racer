# 2-5 Racer · Street

Drive a VW Golf GTI out into San Diego at dusk and midnight, race two rivals through street checkpoints with Forza Motorsport 4 360 Hz handling and a low 3D perspective chase camera, test any stock car in Free Roam, and spend your winnings on cars.

## Mac app

2-5 Racer runs on Apple Silicon Macs (macOS 14 or later for the Godot build). Download `2-5-Racer-<version>-macos-arm64.zip` from the [latest release](https://github.com/nicolas-found42/2-5-racer/releases/latest), unzip it and move **2-5 Racer** to Applications.

The app is signed ad hoc and not notarised, so macOS blocks the first launch. Open it once, then go to **System Settings, Privacy & Security** and choose **Open Anyway**. Or run `xattr -dr com.apple.quarantine "/Applications/2-5 Racer.app"` once. Check the download with `shasum -a 256 -c 2-5-Racer-<version>-macos-arm64.zip.sha256`.

Play with a keyboard or standard gamepad. The vibration setting controls gamepad rumble. Press **F11** for fullscreen. Progress is saved to `~/Library/Application Support/2-5 Racer/street.v1.json`.

To build from source, install the .NET 10 SDK and run `tools/run.sh`. This downloads the pinned Godot 4.8 .NET editor on first use. To move roads or buildings, open the [city editor](csharp/README.md#edit-the-city) with `tools/run.sh --edit-city`. The [development guide](csharp/README.md) covers testing, packaging, and the game data.

## Try development mode

From the project folder run `tools/run.sh --dev` for [Drive Lab](csharp/README.md#drive-lab). You can switch cars, jump into a race, fly the camera and inspect the physics with a temporary save. Press **F3** to hide the tools. Start the game normally to use your real career.

## Your first drive

Choose **Start**. The first time, a short screen shows the controls. Then you are on the street with the garage beside you and the first race marked. Follow the yellow arrow into its circle and press **E**. Driving past keeps you in free roam. The small map turns with the camera, and the city map keeps north at the top.

Cross the golden checkpoint columns in order. Your position is at the top left, the next gate at the top center with the turn to take after it, and your time against your best at the top right. The bars above the speed show engine revs and nitrous reserve. Rivals are red dots on the map. Brake before the corner, tap handbrake to kick the tail out, and hit nitrous on the straights.

| Race | Gates | First | Second | Third |
| --- | ---: | ---: | ---: | ---: |
| Gaslamp & Harbor Run | 8 | $3,200 | $1,920 | $1,120 |
| San Diego Bay Circuit | 8 | $5,200 | $3,120 | $1,820 |
| Ocean's Eleven Sprint | 8 | $8,400 | $5,040 | $2,940 |

Win to open the next race. Every finish pays, including replays. The city map keeps your best place and fastest time for each event. Win all three to become city champion. Rivals follow their own lanes and slow down for bends. Cars can pass through one another. Buildings and street furniture have collisions.

## Buying and keeping cars

Press **M** in free roam to open the map and set a destination. The dealer and garage are two blocks apart on the same street. Drive into the marked bay and press **E**.

- **Dealer** has 1,262 models including the starter. Search by name, filter by type or sort by price, speed or name. The bars mark where your current car stands. Purchases go to the garage, and **Route to garage** guides you back in your current car.
- **Garage** shows only cars you own. Choose the factory paint and **Drive this car**. Paint changes save immediately. A sale pays 60% of the dealer price. Selling the active car selects another owned car. You always keep at least one.
- **Customize** opens the body shop with bodywork, wheels and stance, paint and livery, lighting and accessories. Moving through a list previews each option on the car. Choose one to buy and fit it. Options you own can be refitted free.
- **Workbench** is available from Customize on cars with measured axles.

Every screen lists its keys along the bottom, and shows controller buttons instead when you use a controller. The race pauses if that controller disconnects. The arrow keys move the highlight, **Enter** chooses, **Esc** goes back and **Q** and **E** switch pages. Anything that costs money or removes a part asks first and shows the price and the cash you will have left.

### In the workbench

**Parts** lists what is fitted. Removing a door moves its attached glass, mirror and paint to storage. Storage is shared between your cars. To move the door to another car, open that car's workbench, remove its own door, then fit the first one from **Storage**. Selling a car returns 60% of the value of the car, its purchased cosmetic options and fitted workbench parts. Parts in storage stay yours.

**Shop** sells parts to fit now or to keep in storage. The part you replace goes to storage and anything attached to it stays on the car. **Next that fits** skips to the next part that suits the car. Rim diameter, width, offset, brake clearance and tire size all have to match. A car without wheels, tires, brakes, a driver seat, steering or the main engine parts cannot be driven, and the workbench names the first one missing.

**Storage** fits or sells loose parts. **Only what fits** hides the rest.

**Tuning** compares a new setup with the current one. Adjust the springs, rebound, ride height, final drive, boost and tire pressure. The graph shows simulated power against road speed. Nothing changes until you apply it.

**Decals** paints shapes on the bodywork. Click the car to place one, or pick a panel and set the position, shape, color, size, rotation and mirroring. A sheet of five decals costs $20. Each panel holds up to 64 marks. The cabin uses a top-down diagram and the exterior uses regions measured on each imported body. Panel boundaries can differ from the model's decorative seams.

## Controls

| Action | Keyboard | Standard gamepad |
| --- | --- | --- |
| Steer | A / D or ← / → | Left stick or D-pad |
| Accelerate | W or ↑ | RT or A |
| Brake, hold to reverse | S or ↓ | LT or X |
| Handbrake | Space | B |
| Nitrous | Shift or N | RB |
| Start a race, enter a shop | E or Enter | LB |
| City map in free roam | M | Back / View |
| Menu | Esc or P | Start |
| Put the car back on the road | R | Y |
| Camera | C | Settings |

Putting the car back on the road returns you to the garage street in free roam. During a race it places you at the last gate facing the next one and adds a second. Settings include three camera modes, auto acceleration, speed units, sound, vibration, shadows and full screen.

## Saves

**Erase progress** in Settings resets your cars, cash and results and retains your settings.
