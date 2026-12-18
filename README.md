# 2-5 Racer · Street

Drive a VW Golf GTI out into Port Sol, race two rivals through city checkpoints and spend your winnings on cars. The city, car meshes and sound run in the browser with no build step, and the same game is also available as a native macOS app for Apple Silicon.

[Play on GitHub Pages](https://nicolas-found42.github.io/2-5-racer/), [download the Mac app](#mac-app) or run `node dev-server.mjs` locally with Node 20 or newer. Open the address it prints, normally `http://127.0.0.1:8000`. The server reloads the page when you edit the game. A static host needs `index.html`, `css/`, `js/` and `data/cars/`.

## Mac app

A native C# port runs on Apple Silicon Macs (macOS 13 or later). Download `2-5-Racer-<version>-macos-arm64.zip` from the [latest release](https://github.com/nicolas-found42/2-5-racer/releases/latest), unzip it and move **2-5 Racer** to Applications.

The app is signed ad hoc and not notarised, so macOS blocks the first launch. Open it once, then go to **System Settings, Privacy & Security** and choose **Open Anyway**. Or run `xattr -dr com.apple.quarantine "/Applications/2-5 Racer.app"` once. Check the download with `shasum -a 256 -c 2-5-Racer-<version>-macos-arm64.zip.sha256`.

It plays like the web version with keyboard or a standard gamepad, which also rumbles for the vibration setting. There is no touch pad. Press **F11** for fullscreen. Progress is saved to `~/Library/Application Support/2-5 Racer/street.v1.json`, separate from the browser save.

To build it yourself you need the .NET 10 SDK. Run `dotnet run --project csharp/src/Racer.Game -c Release`, test with `dotnet test csharp/Racer.sln` and package with `tools/package_macos.sh`. [csharp/README.md](csharp/README.md) covers the layout, options, parity checks and the differences from the browser version. [C# port research](research/csharp-port.md) records why SDL3 and SkiaSharp were chosen.

## Your first drive

Choose **Free roam**, then **Drive**. The garage is on your left. Go straight to the gold circle and press **E** or tap the race name. Driving past keeps you in free roam. The map stays north-up and the arrow in front of the car points along the route.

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
- Performance upgrades and additional cosmetic parts are future work.

## Controls

| Action | Keyboard | Touch | Standard gamepad |
| --- | --- | --- | --- |
| Steer | A / D or ← / → | Left and right arrows | Left stick or D-pad |
| Accelerate | W or ↑ | Gas | RT or A |
| Brake, hold to reverse | S or ↓ | Brake | LT or X |
| Handbrake | Space or Shift | Handbrake | B or RB |
| Enter or race nearby | E or Enter | Action prompt | LB |
| Map in free roam | M | Map | View |
| Pause | Esc or P | Pause | Start |
| Recover | R | Reset | Y |
| Camera | C | Settings | Settings |

Recover returns you to the garage street in free roam. During a race it places you at the last gate facing the next one and adds a second. Settings include three camera modes, auto acceleration, speed units, sound, vibration and shadows.

## Saves and development

Street progress uses `2-5-racer.street.v1` in local storage. The optional account integration uses a separate street document. Old rally saves stay untouched. Erase progress in Settings resets the street career and retains settings.

- `js/street.js` defines the locations, rival paths, gates and transactions. `js/career.js` persists progress.
- `js/sim.js` runs steering, tires and scenery collisions at 120 fixed steps per second.
- `js/world.js` lays out the blocks. `js/navigation.js` draws routes, signs and maps. Add `#gallery:car` or `#gallery:block` to the URL to inspect the art.
- [Street racing research](research/street-racing.md) records the references and tuning questions.

Run `dotnet test csharp/Racer.sln` for the C# port. Run `node tests/street-check.mjs`, `node tests/verify-cars.mjs`, `node tests/dev-server-check.mjs` and `node tests/line-limit-check.mjs`, which keeps every tracked text file at or under 1,000 lines. With Node 22+ and Chrome installed, run `node tests/ui-check.mjs` for the isolated browser playthrough and responsive checks. The optional `node tests/race-performance.cjs 4 1 1200` benchmark also needs playwright-core and Chrome. It holds both rivals on screen to stress the renderer.
