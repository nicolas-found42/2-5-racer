# Third-Party Attributions (`storytold` / ArtCraft)

2-5 Racer incorporates open-source assets and C# adaptations from the [storytold (ArtCraft)](https://github.com/storytold) ecosystem alongside standard signal-processing and colorimetry implementations:

## Upstream Assets & Code Adaptations

| Local File(s) | Upstream Repository & Commit | Verified Upstream Path | License |
| --- | --- | --- | --- |
| `Assets/fonts/LiberationMono-Regular.ttf`, `LiberationMono-Bold.ttf` | [`storytold/craft-fonts`](https://github.com/storytold/craft-fonts) (`0a3de2629c41`) | `fonts/liberation-mono/` | SIL OFL-1.1 (`Assets/fonts/LiberationMono-OFL.txt`) |
| `Assets/textures/bluenoise_256.png` | [`storytold/materialcraft`](https://github.com/storytold/materialcraft) (`0211cb806cdb`) | `assets/sbs/resources/bluenoise_256.png` (Christoph Peters, *Moments in Graphics*) | CC0-1.0 (`Assets/textures/LICENSE_BLUE_NOISE.txt`) |
| `Racer.Core/CraftSearch.cs` (Unicode/width/accent folding) | [`storytold/craft-libs`](https://github.com/storytold/craft-libs) (`a9949872bd91`) | `crates/i18n/src/fold.rs` | MIT OR Apache-2.0 |
| `Racer.Game/Ui/CraftTheme.cs` (theme tokens & WCAG contrast) | [`storytold/craft-libs`](https://github.com/storytold/craft-libs) (`a9949872bd91`) & [`storytold/soundcraft`](https://github.com/storytold/soundcraft) (`8dbe62d25052`) | `crates/ui/src/theme/mod.rs`, `crates/ui-egui/src/theme.rs` | MIT OR Apache-2.0 |
| `Racer.Game/Render/World3D/LightCraftFilm.cs` (display-space film grade & midpoint-preserving logistic tone curve) | [`storytold/lightcraft`](https://github.com/storytold/lightcraft) (`8531fccfa6cc`) | `crates/film/src/{preset.rs,look.rs,tone.rs}` | MIT OR Apache-2.0 |
| `Racer.Game/Render/World3D/MaterialNoise.cs` (PCG3D integer-hash noise & procedural surface grain) | [`storytold/texturecraft`](https://github.com/storytold/texturecraft) (`a05b554834ba`) | `crates/texel/src/noise.rs` | MIT OR Apache-2.0 |
| `Racer.Audio/Dsp/PinkNoise.cs`, `Saturator.cs` (Paul Kellet pink noise & asymmetric tanh harmonic saturator) | [`storytold/soundcraft`](https://github.com/storytold/soundcraft) (`8dbe62d25052`) | `crates/dsp/src/{util.rs,plugins/harmonic.rs}` | MIT OR Apache-2.0 |
| `Racer.Core/CraftId.cs` (typed Crockford Base32 ULIDs) | [`storytold/craft-conventions`](https://github.com/storytold/craft-conventions) (`c10555621391`) | `craft_id.md` (ID format specification) | Public convention |

## Clean-Room Standard Implementations

- `Racer.Core/CraftSpring.cs` — Analytical closed-form damped harmonic oscillator for frame-rate-independent chase camera yaw tracking.
- `Racer.Audio/Dsp/LoudnessMeter.cs` — Standard ITU-R BS.1770-4 / EBU R128 K-weighted gated integrated loudness meter (48 kHz, 400 ms / 75% overlap blocks, -70 LUFS absolute and -10 LU relative gates).
- `Racer.Game.Tests/CraftIntegrationTests.cs` (`DeltaE2000`) — Standard Sharma/Wu/Dalal (2005) CIEDE2000 perceptual color-difference verification inspired by ArtCraft visual-parity testing.

## Upstream MIT License Notices

The C# adaptations from `storytold/craft-libs`, `storytold/soundcraft`, `storytold/lightcraft`, and `storytold/texturecraft` are used under the MIT License option of their dual `MIT OR Apache-2.0` license. Verbatim copyright notices from each pinned upstream `LICENSE-MIT` file:

```text
MIT License

storytold/craft-libs (a9949872bd91):
Copyright (c) 2026 ArtCraft Team and the craft-libs contributors

storytold/soundcraft (8dbe62d25052):
Copyright (c) 2026 ArtCraft Team and the SoundCraft contributors

storytold/lightcraft (8531fccfa6cc):
Copyright (c) 2026 ArtCraft Team and the LightCraft contributors

storytold/texturecraft (a05b554834ba):
Copyright (c) 2026 ArtCraft Team and the TextureCraft contributors
Copyright (c) 2026 ArtCraft Team and the PhotoCraft contributors (adapted Linux pen and display probing code)

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

# The City

## Materials: Poly Haven

The pictures in `data/world/materials` are made by `tools/world_textures.py` from [Poly Haven](https://polyhaven.com) materials, all dedicated to the public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Credit is not required, and gladly given. `data/world/materials/sources.json` records the same list. `water` is generated by the script.

| Material | Source | Authors |
| --- | --- | --- |
| `asphalt` | [asphalt_05](https://polyhaven.com/a/asphalt_05) | Amal Kumar |
| `bark` | [bark_platanus](https://polyhaven.com/a/bark_platanus) | Dimitrios Savva |
| `brick` | [red_brick_03](https://polyhaven.com/a/red_brick_03) | Rob Tuytel |
| `concrete` | [concrete_wall_008](https://polyhaven.com/a/concrete_wall_008) | Dario Barresi, Charlotte Baglioni |
| `corrugated` | [corrugated_iron_02](https://polyhaven.com/a/corrugated_iron_02) | Jenelle van Heerden, Sergej Majboroda |
| `darkbrick` | [worn_brick_wall](https://polyhaven.com/a/worn_brick_wall) | Amal Kumar |
| `grass` | [grass_ground](https://polyhaven.com/a/grass_ground) | Charlotte Baglioni |
| `gravel` | [tarred_gravel](https://polyhaven.com/a/tarred_gravel) | Dimitrios Savva |
| `kerb` | [brushed_concrete](https://polyhaven.com/a/brushed_concrete) | Dario Barresi, Dimitrios Savva |
| `lot` | [worn_asphalt](https://polyhaven.com/a/worn_asphalt) | Amal Kumar |
| `metal` | [blue_metal_plate](https://polyhaven.com/a/blue_metal_plate) | Rob Tuytel |
| `palmbark` | [palm_bark](https://polyhaven.com/a/palm_bark) | Charlotte Baglioni |
| `plaster` | [rough_plaster_03](https://polyhaven.com/a/rough_plaster_03) | Rob Tuytel |
| `sidewalk` | [concrete_floor_worn_001](https://polyhaven.com/a/concrete_floor_worn_001) | Dimitrios Savva, Rico Cilliers |
| `stone` | [white_sandstone_blocks_02](https://polyhaven.com/a/white_sandstone_blocks_02) | Rob Tuytel |
| `stucco` | [white_stucco](https://polyhaven.com/a/white_stucco) | Amal Kumar |
| `tile` | [rectangular_facade_tiles](https://polyhaven.com/a/rectangular_facade_tiles) | Charlotte Baglioni |

## Code

| Local file(s) | Source | License |
| --- | --- | --- |
| `Racer.Core/CityPlan.cs`, `Racer.Game/Render/Gpu/CityMesh.cs` use the Clipper2 2.0.0 package | [`AngusJohnson/Clipper2`](https://github.com/AngusJohnson/Clipper2) | BSL-1.0 |
| `Racer.Game/Shaders/finish.frag` (AgX view transform by Troy Sobotka, in Benjamin Wrensch's fitted form) | [Minimal AgX implementation](https://iolite-engine.com/blog_posts/minimal_agx_implementation) | MIT |
| `Racer.Game/Shaders/common.glsl` (`hash12`, `hash22`, `hash32`) | [Hash without Sine](https://www.shadertoy.com/view/4djSRW) | MIT |

Clipper2:

```text
Copyright © 2010-2025 Angus Johnson

Boost Software License - Version 1.0 - August 17th, 2003

Permission is hereby granted, free of charge, to any person or organization
obtaining a copy of the software and accompanying documentation covered by
this license (the "Software") to use, reproduce, display, distribute,
execute, and transmit the Software, and to prepare derivative works of the
Software, and to permit third-parties to whom the Software is furnished to
do so, all subject to the following:

The copyright notices in the Software and this entire statement, including
the above license grant, this restriction and the following disclaimer,
must be included in all copies of the Software, in whole or in part, and
all derivative works of the Software, unless such copies or derivative
works are solely in the form of machine-executable object code generated by
a source language processor.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE, TITLE AND NON-INFRINGEMENT. IN NO EVENT
SHALL THE COPYRIGHT HOLDERS OR ANYONE DISTRIBUTING THE SOFTWARE BE LIABLE
FOR ANY DAMAGES OR OTHER LIABILITY, WHETHER IN CONTRACT, TORT OR OTHERWISE,
ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
DEALINGS IN THE SOFTWARE.
```

AgX and the hash functions:

```text
MIT License

Minimal AgX implementation:
Copyright (c) 2024 Missing Deadlines (Benjamin Wrensch)

Hash without Sine:
Copyright (c)2014 David Hoskins.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Godot Engine 4.8

[Source and third-party notices](https://github.com/godotengine/godot/blob/4.8-stable/COPYRIGHT.txt)

Copyright (c) 2014-present Godot Engine contributors (see AUTHORS.md).
Copyright (c) 2007-2014 Juan Linietsky, Ariel Manzur.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
