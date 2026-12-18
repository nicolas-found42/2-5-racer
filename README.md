# 2-5-racer

A 2.5D rally game that runs entirely in the browser from static files: `index.html`, `css/` and `js/`. There is no build step, no dependency and no install.

Drive 21 procedurally laid-out stages across seven rallies. Earn [medals and credits](#medals-credits-and-the-championship), buy and paint [cars](#cars-and-the-garage), and climb the championship table. Rendering, physics, audio, co-driver voice, art and saves live in the source files under `js/`.

## Quick start

### Play

**End result:** a stage running in the browser, with the timer started and the car under your control. **Assumes:** no prior reading.

1. Open the game. Online, open https://nicolas-found42.github.io/2-5-racer/. Locally, run `node dev-server.mjs` in this folder and open `http://127.0.0.1:8000` (see [Live preview while editing](#live-preview-while-editing)), or open `index.html` directly in a browser.
2. Choose **Start rally**. The first visit shows the **How to drive** card; choose **Go**. The game loads SS1 Koivula, the first stage in [Rallies](#rallies).
3. Drive with the [controls](#controls). Keyboard, touch and gamepad all work.

The stage loads. The countdown runs, then the timer starts. Crossing the finish line opens the results screen with the time, medal and prize money (see [Medals, credits and the championship](#medals-credits-and-the-championship)). [Driving a stage](#driving-a-stage) teaches the rules; [Stages, rallies and surfaces](#stages-rallies-and-surfaces) explains where you are.

### Live preview while editing

**End result:** the game open in a browser that reloads the page when you save a source file. **Assumes:** Node 20 or newer, no install.

1. Run `node dev-server.mjs` in this folder.
2. Open the address it prints, `http://127.0.0.1:8000` by default. Pass `--port 8001` or set `PORT` to use another port.
3. Save a change to any `.html`, `.css`, `.js` or `.mjs` file and the open page reloads.

The server serves only files inside this folder, rejects paths outside it, injects the reload client into HTML responses, reports a busy port clearly, and stops cleanly on Ctrl+C. Run `node tests/dev-server-check.mjs` and `node tests/ui-check.mjs` for the regression checks.

### Open the art gallery

**End result:** one canvas that lays out every car paint and scenery model at two angles, without booting the game. **Assumes:** no prior reading.

1. Add [`#gallery`](#gallery) to the page address, for example `index.html#gallery` or `https://nicolas-found42.github.io/2-5-racer/#gallery`.
2. For a filtered view, add a colon and a prefix list, for example [`#gallery:car`](#gallery) for every car and paint, or [`#gallery:pine,night`](#gallery) for scenery at night. The [`#gallery`](#gallery) entry covers the filter and the `night` keyword.

The gallery replaces the game view and sets [`window.__ready`](#window__ready) when the canvas is complete. Remove the fragment to play. [The world and the renderer](#the-world-and-the-renderer) explains what the models are.

## Learn

<a name="features"></a>

A rally game needs an engine, a build pipeline and a folder of assets. 2-5-racer is a folder of plain HTML, CSS and JavaScript you can read end to end: renderer, physics, audio, art, voice and saves each live in their own file under `js/`. The sections below teach the ideas you need in the order they build on each other. Each section starts with the problem, then the concept, then where it shows up in the game. Exact values live in [Reference](#reference).

### Driving a stage

You choose a stage and the car sits still on the line. You need to make it go, stop, turn, and get back on the road after a mistake.

The [controls](#controls) are the whole interface. The same actions exist on a keyboard, on touch pads and on a gamepad. A countdown starts the timer, and crossing the finish line ends the run. The HUD shows time, speed, gear, the split bar, the mini map and the [pace-note cards](#pace-notes-and-the-co-driver). A **Wrong way** warning appears after the car faces against the road for more than a second. The [Camera](#camera) setting picks one of three views: Fixed, Steady or Tight.

The run has rules of its own. A full steering input is softened at high speed, so a tap is a small correction. Leaving the road onto [Off road](#surfaces) costs grip and speed. The reset control puts the car back on the road at its last position and counts as a reset. When the car sinks in deep water it is recovered with a three-second penalty; far off the road it is recovered without one. Pausing freezes the run. The game pauses itself when the tab is hidden.

The [Play](#play) quick start ends with a stage running by these rules. [Stages, rallies and surfaces](#stages-rallies-and-surfaces) explains what lies under the car; [How the car handles](#how-the-car-handles) explains why the same input gives different results on each surface.

### Stages, rallies and surfaces

A stage is not one kind of road. Gravel, tarmac, mud, sand and ice each ask for a different line. Light and weather change how far ahead you can see.

A rally is a country with three stages and one home surface. The game has seven rallies and 21 stages. Some stages change surface partway: cobbles through a village, bridges, a frozen lake, tarmac, mud or sand sections. Some add river fords. Each stage also sets its time of day (day, sunset, dusk or night) and its weather (clear, rain, fog, snowfall or sandstorm). [Rallies](#rallies) lists every rally and stage with both. [Surfaces](#surfaces) lists the eleven surfaces and their grip values.

A stage begins as a short script of straights, corners, jumps, bridges, fords, villages and surface changes. `buildTrack` in `20_tracks.js` turns the script into the centre line, widens it, records splits and landmarks, and decodes the corners into [pace notes](#pace-notes-and-the-co-driver). Each stage has a par time from a reference bot in `23_pars.js`. [Medals, credits and the championship](#medals-credits-and-the-championship) turns par into medal targets. The script format is in the aside below; the scripts themselves live in `21_scripts.js` (see [Technical notes](#technical-notes)).

<details>
<summary>Stage script commands</summary>

| Token | Meaning |
| --- | --- |
| `s<len>` | Straight of the given length |
| `l<deg>,<radius>` / `r<deg>,<radius>` | Left or right bend with angle and radius |
| `w<width>` | Road width |
| `t<surface>` | Change surface (`tarmac`, `gravel`, `dirt`, `sand`, `snow`, `ice`, `mud`, `cobble`, `wood`, `rough`, `water`) |
| `j` | Crest or jump |
| `c` | Split |
| `b` / `g` | Bridge / bridge over a ravine |
| `f` | Ford |
| `v<len>` / `x<len>` | Village / crowd zone |
| `m<model>,<side>,<offset>` | Landmark |

</details>

A stage feeds [How the car handles](#how-the-car-handles) through its surface and weather, and feeds [Medals, credits and the championship](#medals-credits-and-the-championship) through its par time.

### How the car handles

The same steering and throttle give different results on gravel and on ice. The car model has to make grip something you plan for.

Every surface applies multipliers to lateral grip, traction, drag and bumpiness; the [Surfaces](#surfaces) table lists them. On top of those values:

- Tyres lose grip at speed, so a fast corner runs wide. Once a slide starts, the tyres stay loose until the car slows or straightens.
- Rain makes tarmac and cobbles more slippery.
- Loose ground scales the car's loose-ground stat. Power with the wheel turned pushes the car wide on loose ground, and rear-drive cars lose rear grip under throttle.
- The handbrake cuts lateral grip to 30% and adds yaw, for hairpins. Braking while turning unloads the tail and rotates the car.
- A crest crossed fast enough launches the car; the buggy flies farther. Landing squashes the body and shakes the camera.
- Contact with scenery costs speed and counts as a hit. Light objects such as snow poles and snowmen are knocked away.

The starter car is front-wheel drive. The [Cars](#cars) table lists every car's drivetrain, price and character; [Cars and the garage](#cars-and-the-garage) explains buying and paint. Your stage times feed [Medals, credits and the championship](#medals-credits-and-the-championship).

<details>
<summary>Simulation details</summary>

- The physics runs at a fixed 120 Hz. The picture blends the last two physics steps so motion stays smooth at any screen rate.
- A robot driver (`botDrive`) sets the par times used for medals and drives the attract-mode race behind the title screen.
- The attract race uses the Kestrel RS on the next unlocked stage.
- Resetting the car moves it a short way back along the road from its current track position.

</details>

### Pace notes and the co-driver

You cannot see the next corner over a crest, through fog or in the dark. You need to know what comes next before it is visible.

Every corner in a stage script becomes a pace note. The number is the corner's severity: 1 is tightest and 6 is nearly flat. A note can also be long, a hairpin (HP) or a square corner (SQ). Crests, bridges, fords and the finish get their own notes, and a turn that follows another closely is marked "into". The cards at the top of the HUD show the current note, its arrow and the next note. The [Pace notes](#pace-notes) setting switches the cards off.

The co-driver reads the notes that can catch you out: 1s, 2s, hairpins, square corners, crests, water, bridges and the finish. Ordinary corners stay on the cards only. The voice clips are recorded with the Kokoro speech model and embedded in `61_voice.js` as one MP3 with a cue table. When the file cannot play, the game falls back to the device's speech synthesis voice. The co-driver also speaks the wrong-way warning and the result of a run. The [Co-driver voice](#co-driver-voice) setting turns the voice off.

The [Driving a stage](#driving-a-stage) inputs put you on the road; pace notes tell you how to place the car for [How the car handles](#how-the-car-handles). [Stages, rallies and surfaces](#stages-rallies-and-surfaces) explains where the notes come from.

### Medals, credits and the championship

A finish time is only a number on a screen. You need to know what it earns, what it opens and how you compare with the other drivers.

Every stage keeps your best time and splits. Medal targets come from the stage's par time: Bronze at 1.4× par or better, Silver at 1.2× or better and Gold at 1.07× or better. The results screen shows the time, medal, gap to your best, position among eight drivers, the prize-money lines and the next medal target.

Prize money has four sources. Every finished stage pays 150 credits. A clean run pays 100 more when the run has no hits and no resets. Medal upgrades pay the difference between tiers; medal money totals 300 for Bronze, 700 for Silver and 1,200 for Gold. A completed rally pays 3,000 / 2,200 / 1,600 / 1,100 / 800 / 400 / 200 / 100 credits for P1–P8, and an improved classification pays the difference.

Each rally is classified on the sum of your best three stage times against seven rivals. The [Rallies](#rallies) table lists every rally and its three stages. Completing a rally in the top five opens the next country. A completed rally also scores championship points: 25, 18, 15, 12, 10, 8, 6, 4 for P1–P8. After all seven rallies, first place in the standings is the season champion. Rivals use fixed pace against par, a small stage wobble and a home-rally advantage.

The results screen shows the effect of a run as soon as it ends. Credits go to [Cars and the garage](#cars-and-the-garage); best times go to [Ghosts](#ghosts) and [Saving progress](#saving-progress).

### Cars and the garage

The starter car is free and slow, and the credits from stages need somewhere to go.

There are seventy-seven cars. Each has a price, a drivetrain (FWD, RWD or AWD), stats shown as bars in the Garage (power, top speed, grip, steering, loose ground) and a set of paint schemes. The [Cars](#cars) table lists every car with its drivetrain, price and character. Each car scales the [handling model](#how-the-car-handles) through its stats.

The Garage browses the car list, previews a repaint live, buys a car with credits and selects the car to drive. Paint is remembered per car, and the starter Pikku 1300 is owned from the start. For example, with enough credits for the [Volpe GT](#cars), open the Garage, select it, pick a swatch and choose **Buy**.

Credits come from [Medals, credits and the championship](#medals-credits-and-the-championship); paint and ownership are kept by [Saving progress](#saving-progress).

### Ghosts

Your best time is only a number. You want to see where it went.

When you set a new best time, the run is recorded as the stage's ghost with the car and paint you used. On a later run the ghost replays the same line as a translucent car. It is drawn at 42% opacity and never collides with you. The [Ghost car](#ghost-car) setting toggles it. A newer best replaces the ghost; a slower run leaves it alone.

The recording stores position and heading ten times a second. It is written as [`2-5-racer.ghost.<stageId>`](#2-5-racerghoststageid). Best times live in [Saving progress](#saving-progress).

### Saving progress

A refresh or a closed tab would otherwise throw away times, credits, cars and settings.

Progress lives in browser storage under [`2-5-racer.save.v1`](#2-5-racersavev1), written after every finished stage and every settings change. It holds credits, owned cars, the selected car, paints, best times and splits, medals and payouts already paid, the first-run help flag, stats and settings. Each stage ghost lives under its own key; see [Ghosts](#ghosts).

When the page runs in a host that provides a Claude account database and user API, the save also mirrors to that player's account document, with the newer timestamp winning. The [save key entry](#2-5-racersavev1) gives the names. [**Erase progress**](#erase-progress) in [Settings](#settings) clears the save and every ghost but keeps the settings. If the browser blocks storage, the title screen shows "This browser is blocking saves" and the game stays playable without persistence.

The saved best times feed [Ghosts](#ghosts); saved credits and cars feed [Cars and the garage](#cars-and-the-garage).

### The world and the renderer

Each stage needs ground, roads, water, villages, forests, weather and light, without any external image files.

A stage script defines the centre line and its markers; `buildWorld` adds terrain, water and scenery around it. The country's theme sets colours and palettes for ground, roads, water and vegetation, plus the kinds of forest, open land, roadside props and village buildings. Placement is seeded from the stage id, so a stage looks the same on every visit. The world is generated in 128-unit chunks as the car approaches, and ground detail such as road edges, kerbs, ruts and snow is painted into cached chunk canvases.

Every model is built from voxels and drawn as a sprite stack: a 3D grid of voxels is cut into flat horizontal slices, and the slices are stacked with a tilt to show height. Scenery is baked once per view angle into an atlas; cars are stacked live every frame so they can roll, pitch, squash and jump. The renderer adds outlines, shadows, skid marks, dust, spray, debris, headlights, glow lights and time-of-day tinting. Weather adds rain, snow, fog or sandstorm. The Swedish night stage adds an aurora. The [Shadows](#shadows) setting toggles the shadow pass, and a slow frame rate drops it automatically.

[Open the art gallery](#open-the-art-gallery) shows the models directly through [`#gallery`](#gallery). [`#cover`](#cover) shows the share-card key art. The road geometry comes from [Stages, rallies and surfaces](#stages-rallies-and-surfaces); the models and colours serve [How the car handles](#how-the-car-handles) and the rest of the game.

<details>
<summary>How a voxel becomes a sprite stack</summary>

- `Vox` in `10_vox.js` stores one colour and one flag per cell in a grid. `toModel()` cuts the grid into one flat slice per height level, shades the visible faces, and lays the slices side by side in one strip canvas (ground level on the left, top on the right).
- `bakeModel()` draws the slices of a scenery model at `Nang` angles into an atlas up to 1024 pixels wide. Cars use `drawStackLive()` into a 96×96 sprite instead, so their slices can move independently.
- Shadows are the same slices pushed sideways as they rise. Outlines are stamped around the finished stack.
- A voxel flag can mark a cell emissive (unshaded glow) or flat (no side shading).

</details>

### Sound

The game ships no audio files, yet the engine, tyres, surfaces, weather and menus all need sound.

Everything except the co-driver's recorded voice is synthesised with the Web Audio API in `60_audio.js`. The engine mixes three oscillators through a low-pass filter. Tyre slip is band-passed noise, surface roll is low-passed noise, weather ambience is high-passed noise, and the crowd is band-passed noise with a slow modulation. A step sequencer plays the menu music loop. A compressor sits on the master output, and [Volume](#volume) and [Menu music](#menu-music) control the mix.

The co-driver voice in `61_voice.js` is one embedded MP3 cut by a cue table, recorded with the Kokoro speech model; see [Pace notes and the co-driver](#pace-notes-and-the-co-driver). Audio starts on the first click, key press or touch because browsers block autoplay. The game suspends audio when the tab is hidden.

## Reference

Each entry describes one item in the interface and links to the concept in [Learn](#learn) behind it.

### Rallies

Seven rallies, three stages each. Each rally has one home surface; a stage can change surface mid-run through the script. The values in parentheses are the stage's time of day and weather. Unlock rules are in [Medals, credits and the championship](#medals-credits-and-the-championship). Sources: `22_countries.js` for rallies and stages, `21_scripts.js` for stage scripts, `23_pars.js` for par times.

| Country | Rally | Surface | Stages |
| --- | --- | --- | --- |
| Finland | Lakeland Rally | Gravel | Koivula (day, clear) · Mustalampi (sunset, clear) · Hirvikangas (day, fog) |
| Italy | Rally dei Colli | Tarmac | Vigna Alta (day, clear) · Borgo San Lupo (day, clear) · Passo del Falco (sunset, clear) |
| Kenya | Savanna Rally | Red dirt | Acacia Plains (day, clear) · Mto Mwekundu (day, clear) · Kopje Run (sunset, clear) |
| Sweden | Rally Vinterland | Snow | Frostviken (day, clear) · Isfjärden (day, snowfall) · Norrsken (night, snowfall) |
| Wales | Rali Cymru | Mud | Coed Mawr (day, rain) · Bwlch y Defaid (day, fog) · Castell Du (dusk, rain) |
| Morocco | Rallye des Dunes | Sand | Erg Sahra (day, clear) · Oued Kasbah (day, clear) · Bab el Atlas (sunset, sandstorm) |
| Japan | Touge Rally | Tarmac | Sakura Ridge (day, clear) · Kawa Valley (dusk, rain) · Midnight Touge (night, clear) |

### Cars

Prices are in credits. Every car has five paint schemes and the same five stats (power, top speed, grip, steering, loose ground). See [Cars and the garage](#cars-and-the-garage). Source: `11_cars.js`.

The game includes 6 original cars and 71 imported cars from the [carmodels](../carmodels) repository (Ford Racing 2, Gran Turismo, Gran Turismo 4, and Midnight Club 3). Open the [art gallery](#open-the-art-gallery) with `#gallery:car` to browse all cars and paints.

| Car | Drive | Price | Character |
| --- | --- | --- | --- |
| Pikku 1300 | FWD | 0 (starter) | Front-drive hatch. Light, honest, hard to upset. |
| Volpe GT | RWD | 3,500 | Rear-drive coupe. Loves to go sideways. |
| Tundra 4x4 | AWD | 8,000 | Tall, heavy, unstoppable on loose ground. |
| Dune Hopper | RWD | 12,000 | Long-travel buggy. Floats over sand and bumps. |
| Kestrel RS | AWD | 15,000 | All-wheel-drive rally weapon. Grip everywhere. |
| Sabre S4 | AWD | 26,000 | Mid-engined monster. Enormous power, tiny margin. |

**Imported cars by source:**

| Source Game | Count | Examples |
| --- | ---: | --- |
| Ford Racing 2 | 33 | Ford GT, Mustang, F-150, Taurus, Thunderbird, Explorer |
| Gran Turismo | 15 | RX-7, Demio, Eunos Roadster, Cosmo |
| Gran Turismo 4 | 15 | Acura NSX, Alfa Romeo, Audi, BMW, Mercedes |
| Midnight Club 3 | 8 | Nissan 350Z, Bel Air, Corvette, Charger |

### Surfaces

Values are multipliers on the car's base model. The Dust column marks surfaces that raise dust particles. Water depth from fords and lakes applies on top of the surface under the car. See [How the car handles](#how-the-car-handles). Source: `20_tracks.js` (`SURFS`).

| Surface | Lateral grip | Traction | Drag | Bumpiness | Dust |
| --- | ---: | ---: | ---: | ---: | ---: |
| Tarmac | 1.0 | 1.0 | 0.02 | 0 | 0 |
| Gravel | 0.55 | 0.86 | 0.07 | 0.25 | 1 |
| Red dirt | 0.53 | 0.84 | 0.08 | 0.3 | 1 |
| Sand | 0.5 | 0.74 | 0.16 | 0.2 | 1 |
| Snow | 0.4 | 0.66 | 0.1 | 0.1 | 1 |
| Ice | 0.21 | 0.42 | 0.02 | 0 | 0 |
| Mud | 0.47 | 0.68 | 0.2 | 0.3 | 1 |
| Cobbles | 0.84 | 0.92 | 0.05 | 0.5 | 0 |
| Bridge | 0.86 | 0.95 | 0.04 | 0.4 | 0 |
| Off road | 0.5 | 0.6 | 0.75 | 1 | 1 |
| Water | 0.5 | 0.6 | 1.4 | 0.3 | 0 |

### Controls

Keyboard and standard-mapping gamepad bindings and the on-screen touch controls. See [Driving a stage](#driving-a-stage). Source: `70_ui.js`.

| Action | Keyboard | Touch | Gamepad |
| --- | --- | --- | --- |
| Steer | ← / → or A / D | Left and right steering pads; slide one thumb between them | Left stick or D-pad |
| Throttle | ↑ or W | Gas pad | RT or A |
| Brake / reverse | ↓ or S | Brake pad; hold at rest to reverse | LT or X |
| Handbrake | Space or Shift | Handbrake pad | B or RB |
| Reset car | R | Reset button | Y |
| Cycle camera | C | — (use [Camera](#camera)) | — |
| Pause | P or Esc | Pause button | Start |

Touch mode turns on at the first touch event or when the pointer is coarse. The HUD **Reset** button appears only in touch mode; the **Pause** button is always present. On a touch device [Auto accelerate](#auto-accelerate) defaults to On and hides the Gas pad. A gamepad also confirms menus with A.

### Settings

Settings live in the `set` object of [`2-5-racer.save.v1`](#2-5-racersavev1). Open the Settings screen from the title screen or from pause. Defaults come from `defaultSave()` in `65_career.js`.

#### Volume

A slider from 0 to 1 in steps of 0.05. Default 0.8. Sets the master gain for the engine, tyres, ambience, music, effects and co-driver voice. See [Sound](#sound).

#### Menu music

On or Off. Default On. Turns the synthesised music loop on or off. The loop plays on the title screen, menus and results; starting a stage stops it. See [Sound](#sound).

#### Co-driver voice

On or Off. Default On. Reads the pace notes that can catch you out, plus the wrong-way warning and the result of a run. Turning it on plays a short test call. Uses the recorded voice pack, falling back to the device speech voice. See [Pace notes and the co-driver](#pace-notes-and-the-co-driver).

#### Pace notes

On or Off. Default On. Shows the pace-note cards and arrows at the top of the HUD during a stage. See [Pace notes and the co-driver](#pace-notes-and-the-co-driver).

#### Camera

Fixed, Steady or Tight. Default Fixed. Fixed keeps north up and leans a little into turns. Steady follows the road. Tight stays locked behind the car. The C key cycles the three during a race. See [Driving a stage](#driving-a-stage).

#### Auto accelerate

On or Off. Default On for touch devices and Off otherwise; the save stores `null` until changed. When On, the car accelerates by itself and the player steers and brakes. The Gas pad is hidden on touch. See [Driving a stage](#driving-a-stage).

#### Ghost car

On or Off. Default On. Replays the stage's best-run ghost alongside the current run. See [Ghosts](#ghosts).

#### Speed in

km/h or mph. Default km/h. Changes the HUD speed readout only. See [Driving a stage](#driving-a-stage).

#### Vibration

On or Off. Default On. Vibrates on landings and crashes in touch mode where the browser supports `navigator.vibrate`. See [Driving a stage](#driving-a-stage).

#### Shadows

On or Off. Default On. Toggles the shadow pass. The game also drops shadows automatically when the rolling frame rate stays below 38 for four seconds. See [The world and the renderer](#the-world-and-the-renderer).

#### Full screen

A Toggle button. Requests full screen on the stage element, or exits it when active, and shows a toast if the browser refuses. Nothing is saved. See [Driving a stage](#driving-a-stage).

#### Erase progress

A button with **Keep** and **Erase** confirmation. Clears the save and every ghost, keeping the settings. Resets times, medals, credits, owned cars and the first-run help card. See [Saving progress](#saving-progress).

### URL fragments

The hash selects a view of the single page. Both fragments work on the local file and on the published URL.

#### `#gallery`

Opens the model gallery instead of the game. The canvas lays out every car paint scheme and every scenery model at two angles, and sets [`window.__ready`](#window__ready) when drawing is complete. An optional filter after `:` is a comma-separated list of name prefixes: `#gallery:car` includes every car and paint, `#gallery:pine` keeps models whose names start with `pine`, and adding `night` renders models with night lighting (for example `#gallery:pine,night`). See [Open the art gallery](#open-the-art-gallery) and [The world and the renderer](#the-world-and-the-renderer). Source: `99_gallery.js`.

#### `#cover`

Shows the share-card key art full screen over the page until the first pointer, key, touch or wheel event. Headless browsers on a public host see it automatically unless the hash contains `test`; `#cover` forces it for checking. See [The world and the renderer](#the-world-and-the-renderer). Source: `95_cover.js`.

### Storage keys

Progress is saved in `localStorage` under two key shapes. See [Saving progress](#saving-progress).

#### `2-5-racer.save.v1`

The JSON save for the whole game. Fields: `v` (save version, 1), `credits`, `owned` (car id to 1), `car` (selected car id), `paint` (car id to paint index), `best` (stage id to `{t, splits, medal, car}`), `paidMedal` (stage id to the highest paid medal), `paidRally` (country id to the best paid position), `seen` (first-run help flag), `scoreV` (handling version of the times), `open`, `set` (settings), `stats` (`runs`, `dist`, `air`, `hits`, `time`) and `stamp` (write time in milliseconds).

The game writes this key after every finished stage and every settings change. Loading merges the saved object over defaults. A save with `scoreV` below 3 keeps open countries, cars and credits but clears best times and ghosts. When the host provides `window.claude.use('db')` and `window.claude.use('user')`, the save also syncs to `data/users/<id>/save`; a remote save with a newer `stamp` wins on load, and local changes push after a short delay. **Erase progress** resets this key and all ghosts but keeps `set`. See [Saving progress](#saving-progress).

#### `2-5-racer.ghost.<stageId>`

The ghost for one stage. `<stageId>` is the stage id from the [Rallies](#rallies) table (`fi1` through `jp3`). The value is JSON `{data, car, paint, t}`: `data` is the packed recording of position and heading at ten samples per second, `car` and `paint` are the car driven, and `t` is the best time. Written when a new best time is set, read when [Ghost car](#ghost-car) is on, and removed by **Erase progress** and by the `scoreV` migration. See [Ghosts](#ghosts).

### Window hooks

The page sets two globals for automation and tests.

#### `window.__dbg`

Test hooks exposed when the game boots (not in the gallery). Members: `G` (game state), `tick(dt)`, `load(stageId, carId, paint, opts)`, `sim(seconds, bot)`, `digital(stageId, carId, skill, lag)`, `botTime`, `botDrive`, `stepRun`, `STAGES`, `CARS`, `cam`, `V` and `prof` (`render`, `step`, `hud`). Source: `90_main.js`. See [The world and the renderer](#the-world-and-the-renderer).

#### `window.__ready`

Set to `true` by the gallery once its canvas is drawn. Undefined in the game view. See [Open the art gallery](#open-the-art-gallery) and [The world and the renderer](#the-world-and-the-renderer).

### Technical notes

`index.html` holds the page markup and loads `css/base.css`, `css/style.css` and one script file per labelled section under `js/`. Voice and cover assets are embedded base64 data in those scripts. There is no build step, no dependency and no install. `dev-server.mjs` is an optional zero-dependency Node static server with live reload for local editing; `tests/` holds its Node regression checks. The only external network requests are the Google Fonts stylesheet and the font files it loads; offline, the page uses its system font fallbacks. The page uses no `fetch` or XHR, and loads no third-party scripts; the dev server adds only a local `EventSource` connection for reloads. Progress needs `localStorage`; the title screen warns when the browser blocks it.

The whole script is organised into labelled sections, one file each under `js/`:

| Section | What it does |
| --- | --- |
| `00_util.js` | maths, seeded RNG and noise, colour helpers |
| `10_vox.js` | voxel volumes that become sprite stacks |
| `cars_imported.js` | imported car voxel data (generated by `tools/import_cars.py`) |
| `11_cars.js` | car specs, paint schemes and car model builder |
| `12_stack.js` | sprite stacking, baked atlases, shadows |
| `13_models.js` | scenery, prop and animal model definitions |
| `20_tracks.js` | surfaces, stage script to centre line, pace-note decoding |
| `21_scripts.js` | stage scripts, generated by `tools/gen.js` and then frozen |
| `22_countries.js` | rallies, themes, stages, rivals, championship points |
| `23_pars.js` | par times, from `tools/pars.js` |
| `30_world.js` | world generation, ground textures, water, scenery placement |
| `40_sim.js` | car physics, stage rules, robot driver |
| `50_render.js` | frame renderer, camera, light, weather, particles |
| `60_audio.js` | synthesised audio, menu music, device-voice fallback |
| `61_voice.js` | recorded co-driver voice pack |
| `65_career.js` | saves, medals, payouts, championship rules |
| `70_ui.js` | screens, HUD, input, touch and gamepad |
| `90_main.js` | game loop, stage loading, boot, `window.__dbg` hooks |
| `95_cover.js` | share-picture cover art overlay |
| `99_gallery.js` | `#gallery` model viewer |

The script sections serve the concepts taught in [Learn](#learn): [Driving a stage](#driving-a-stage), [Stages, rallies and surfaces](#stages-rallies-and-surfaces), [How the car handles](#how-the-car-handles), [Pace notes and the co-driver](#pace-notes-and-the-co-driver), [Medals, credits and the championship](#medals-credits-and-the-championship), [Cars and the garage](#cars-and-the-garage), [Ghosts](#ghosts), [Saving progress](#saving-progress), [The world and the renderer](#the-world-and-the-renderer) and [Sound](#sound). Comments in the files name four generator tools that are not in this repository: `tools/gen.js` (stage scripts), `tools/pars.js` (par times), `tools/voice` (co-driver clips) and `tools/thumb` (cover art). The generated output is committed in the source files.
