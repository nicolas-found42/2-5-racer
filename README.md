# 2-5-racer

A 2.5D rally game that runs entirely in the browser from a single self-contained `index.html` — no build step, no dependencies, no install.

Drive 21 procedurally laid-out stages across seven rallies, earn medals for credits, buy and paint new cars, and climb the championship table. Everything — rendering, physics, audio, co-driver voice, art, and saves — lives in one file.

## Play

- **Locally:** open `index.html` in any modern browser, or serve the folder:
  ```sh
  python3 -m http.server 8000
  # then open http://localhost:8000
  ```
- **Online:** https://nicolas-found42.github.io/2-5-racer/

Tip: append `#gallery` to the URL to see every car, paint and sprite model laid out on one page (an art-checking view).

## Controls

| Action | Keyboard | Touch |
| --- | --- | --- |
| Steer | `←` / `→` or `A` / `D` | on-screen steering pads |
| Throttle | `↑` or `W` | throttle pad |
| Brake / reverse | `↓` or `S` | brake pad |
| Handbrake | `Space` or `Shift` | handbrake pad |
| Reset car (when stuck) | `R` | — |
| Cycle camera (chase / tight / fixed) | `C` | — |
| Pause | `P` or `Esc` | pause button |

## Rallies

Seven countries, three stages each. Every stage has its own time of day, weather and road surface.

| Country | Rally | Surface | Stages |
| --- | --- | --- | --- |
| Finland | Lakeland Rally | Gravel | Koivula · Mustalampi · Hirvikangas |
| Italy | Rally dei Colli | Tarmac | Vigna Alta · Borgo San Lupo · Passo del Falco |
| Kenya | Savanna Rally | Red dirt | Acacia Plains · Mto Mwekundu · Kopje Run |
| Sweden | Rally Vinterland | Snow & ice | Frostviken · Isfjärden · Norrsken |
| Wales | Rali Cymru | Mud | Coed Mawr · Bwlch y Defaid · Castell Du |
| Morocco | Rallye des Dunes | Sand | Erg Sahra · Oued Kasbah · Bab el Atlas |
| Japan | Touge Rally | Tarmac | Sakura Ridge · Kawa Valley · Midnight Touge |

Finish a rally in the top five and the next country opens. Medals (Bronze / Silver / Gold) pay credits; every completed rally also pays a championship payout.

## Cars

| Car | Drive | Price | Character |
| --- | --- | --- | --- |
| Pikku 1300 | FWD | 0 (starter) | Light, honest hatch. Hard to upset. |
| Volpe GT | RWD | 3,500 | Coupe that loves to go sideways. |
| Tundra 4x4 | AWD | 8,000 | Tall and heavy; unstoppable on loose ground. |
| Dune Hopper | RWD | 12,000 | Long-travel buggy that floats over sand and bumps. |
| Kestrel RS | AWD | 15,000 | Rally weapon. Grip everywhere. |
| Sabre S4 | AWD | 26,000 | Mid-engined monster. Enormous power, tiny margin. |

Each car comes with several factory paint schemes, selectable in the Garage.

## Features

- **Driving model** — arcade-sim physics with per-surface lateral grip, traction, drag and bumpiness (tarmac, gravel, red dirt, sand, snow, ice, mud, cobbles, wooden bridges, rough).
- **Career mode** — medal targets per stage, credit payouts, championship standings against a field of seven AI drivers, rally classifications, and country unlocking.
- **Ghosts** — your best run is saved and replayed as a translucent ghost car.
- **Co-driver** — voice pacenotes (recorded with the Kokoro TTS model and embedded as audio clips) call the corners, crests, jumps and distances ahead.
- **Synthesised audio** — engine, tyres, surface roll, ambience and a procedural music loop, all generated with the Web Audio API (no audio files for the game itself).
- **Procedural world** — stages are built from compact scripts, rendered with a pixel-art voxel/sprite stack; time of day, weather (rain, fog, snow, sandstorm), aurora, headlights and dust are all part of the renderer.
- **Onboarding & settings** — volume, music, co-driver, pacenotes, camera mode, auto-throttle, assist levels, screenshot-share cover art, touch or keyboard.
- **Saves** — progress is stored in `localStorage` under `2-5-racer.save.v1`, with ghosts under `2-5-racer.ghost.<stageId>`.

## Technical notes

The whole game is inline in `index.html`: styles, the game script (organised into labelled sections `00_util.js` … `99_gallery.js`), and base64 audio/cover assets. Nothing is fetched at runtime except the Google Fonts stylesheet (the game falls back to system fonts offline).

Rough source map:

| Section | What it does |
| --- | --- |
| `00_util.js` | math, seeded RNG/noise, colour helpers |
| `10_vox.js` – `13_models.js` | voxel/sprite model builders, cars, baked models |
| `20_tracks.js` – `23_pars.js` | stage scripts, pacenote decoding, par times |
| `30_world.js` – `40_sim.js` | world generation, car simulation |
| `50_render.js` | frame renderer, camera, particles, weather |
| `60_audio.js` – `61_voice.js` | synthesised audio, co-driver voice pack |
| `65_career.js` | saves, medals, championship rules |
| `70_ui.js` – `90_main.js` | screens, controls, input, main loop |
| `95_cover.js` / `99_gallery.js` | share cover art, `#gallery` model viewer |
