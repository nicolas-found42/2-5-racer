# C# native port: stack and packaging research

18 December 2026

**Status: final.** Marks: **[V]** means I read it in the cited source this session. **[I]** means inferred or not checked. Nothing was built, run or installed when this note was written; the **Corrections and verification** section at the end records what the implementation then confirmed or contradicted. Several [V] version facts came through a page-reading tool that summarises pages, so each was read once and not cross-checked against a second source.

## Recommendation

**Build on SDL3 + SkiaSharp, and draw the UI yourself.** Use `ppy.SDL3-CS` for the window, input, gamepad and audio. Use SkiaSharp's CPU raster surface for every `Canvas2D` call. The `.app` is hand-assembled by a small script.

- The game is already a CPU-composited, low-resolution canvas. SkiaSharp's `SKCanvas` maps almost call for call onto the Canvas2D calls the game uses.
- SDL3 supplies the two things the pure-drawing stacks lack: a streaming audio callback and a standard-mapping gamepad. It has a single native layer.
- `projectMesh` in `js/car_mesh.js` is already a CPU software rasterizer for the car sprites, and `drawStackLive` falls back to it when the WebGL path returns null. The port can reuse it and skip the GPU path.
- Runner-up: **Avalonia 12 + SkiaSharp, with SDL3 only for audio and gamepad.** It is better if you want the HTML/CSS overlay menus rebuilt as retained XAML. It brings two native layers, plus an untested coexistence of SDL gamepad polling with Avalonia's NSApplication loop.
- Not recommended: Silk.NET (2.x is in maintenance, 3.0 is not out), Godot C# (it replaces the whole architecture) and MonoGame (no Canvas2D layer, and its audio API has an open late-buffer bug).

The reason for choosing the lower-ceiling UI path is risk, not capability. The 1:1 pixel path (sprites, projection, integer scaling) is the part the user will compare. Keeping it in one deterministic CPU raster lets it be tested headlessly.

## Comparison table

| | Version (NuGet, as of 18 Dec 2026) | macOS arm64 | Canvas2D-like API | Pixel-exact integer scaling | Audio (procedural PCM) | Gamepad | UI widgets | Licence |
|---|---|---|---|---|---|---|---|---|
| (a) Avalonia 12 + Skia | Avalonia 12.2.2, published 15 Dec 2026 [V](https://www.nuget.org/packages/Avalonia) | Tier 1 on macOS 26 (ARM64 and x64), Tier 2 on 15 and 14 [V](https://docs.avaloniaui.net/docs/supported-platforms). macOS 27 not listed [I] | `ICustomDrawOperation` gives a SkiaSharp canvas [V](https://docs.avaloniaui.net/docs/graphics-animation/custom-rendering) | Draw a low-res `SKBitmap` or `SKSurface` scaled with nearest sampling [I] | None built in found [I]. Add SDL3 | None built in found [I]. Add SDL3 | Yes, XAML controls | MIT [V](https://github.com/AvaloniaUI/Avalonia/blob/main/licence.md) |
| (b) MonoGame DesktopGL | 3.8.6.1, 4 Nov 2026, MS-PL, macOS 13 and up [V](https://www.nuget.org/packages/MonoGame.Framework.DesktopGL) | `DesktopGL` targeting `osx-arm64` runs natively without Rosetta [V](https://docs.monogame.net/articles/whats_new.html). 3.8.5 ships ARM dev and runtime packages [V](https://monogame.net/blog/2026-07-15-3.8.5-release-2026) | `SpriteBatch` plus render targets. Not Canvas2D | `SamplerState.PointClamp` onto a low-res `RenderTarget2D` [I] | `DynamicSoundEffectInstance.SubmitBuffer` [V](https://docs.monogame.net/api/Microsoft.Xna.Framework.Audio.DynamicSoundEffectInstance.html), with an open bug about late `BufferNeeded` [V](https://github.com/MonoGame/MonoGame/issues/7565) | `GamePad` class [I] | None | MS-PL [V] |
| (c) Silk.NET | 2.23.0, 23 Jan 2026, MIT [V](https://www.nuget.org/packages/Silk.NET.Windowing) | Works on any .NET Standard 2.0 platform [V]. The page says nothing specific on arm64 or osx [V] | None, it is raw OpenGL/OpenAL/SDL bindings | You write it | OpenAL (`Silk.NET.OpenAL` 2.23.0) [V](https://www.nuget.org/packages/Silk.NET.OpenAL) | Input via SDL/GLFW bindings [I] | None | MIT [V] |
| (d) SkiaSharp + SDL3 | SkiaSharp 4.159.0, 2 Dec 2026, MIT, includes `SkiaSharp.NativeAssets.macOS` [V](https://www.nuget.org/packages/SkiaSharp). `ppy.SDL3-CS` 2026.1217.0, 17 Dec 2026, platforms include osx-arm64 [V](https://www.nuget.org/packages/ppy.SDL3-CS) | Yes for both [V] | `SKCanvas` (rects, images, alpha, blend modes) [I] | `SDL_SetTextureScaleMode` exists since SDL 3.2.0, default linear [V](https://wiki.libsdl.org/SDL3/SDL_SetTextureScaleMode). The nearest mode name was not shown on that page [I]. Or a manual blit | SDL3 audio stream with a callback [V](https://wiki.libsdl.org/SDL3/SDL_OpenAudioDeviceStream) | SDL3 gamepad API with standard locations [V](https://wiki.libsdl.org/SDL3/CategoryGamepad) | None. Draw it | Skia MIT [V], `ppy.SDL3-CS` MIT [V](https://github.com/ppy/SDL3-CS), flibitijibibo/SDL3-CS is zlib [V](https://github.com/flibitijibibo/SDL3-CS) |
| (e) Raylib-cs | 8.1.0, 5 Sep 2026, zlib/libpng, osx-arm64 listed [V](https://www.nuget.org/packages/Raylib-cs) | Yes [V] | Immediate mode shapes and textures, no compositing modes [I] | `RenderTexture2D` with point filtering [I] | `LoadAudioStream` and `UpdateAudioStream` or a callback [V](https://github.com/raysan5/raylib/blob/39c4dcfed46b2602dad71368ad734409d7f2cd96/examples/audio/audio_raw_stream.c) | `IsGamepadAvailable`, `GetGamepadAxisMovement` [V](https://raylib.com/cheatsheet/raylib_cheatsheet_v6.0.pdf) | `raygui` only [I] | zlib/libpng [V](https://github.com/raysan5/raylib/blob/master/LICENSE) |
| (f) Godot C# | 4.8-stable is the latest listed release [V](https://github.com/godotengine/godot/releases). Requires .NET 10 or later [V](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_basics.html) | Desktop export supported, Universal 2 `.app` [V](https://docs.godotengine.org/en/stable/tutorials/export/exporting_for_macos.html). A 4.8 beta 3 .NET macOS export crash was reported, 4.7 and earlier fine [V](https://github.com/godotengine/godot/issues/125585) | Control nodes and `CanvasItem`, not Canvas2D | Project stretch settings [I] | `AudioStreamGenerator` [I] | Built in [I] | Full UI nodes | MIT [V](https://github.com/godotengine/godot/blob/master/LICENSE.txt) |

## Findings per question

### 1. Which stack

[V] = verified; [I] = inferred.

- **Why not the engines.** MonoGame and Godot bring their own scene, content pipeline and text stacks. The game has one canvas draw function with direct pixel access and a DOM overlay. Neither maps to that without a rewrite of the structure.
- **Silk.NET** is [V] in maintenance mode: "Silk.NET 2.X investment is currently limited by the Silk.NET team, who consist entirely of volunteers" and 3.0 is in progress ([repo](https://github.com/dotnet/Silk.NET)). The last 2.x NuGet publish I saw is January 2026 [V].
- **Raylib-cs** works on osx-arm64 [V], but has no compositing modes. The game's outline pass uses `copy` and `source-in` composite modes (`js/stack.js`, `drawStackLive`). Skia has equivalent blend modes: `SKBlendMode.Src` ("only the source will be present") and `SrcIn` ("the source that overlaps the destination, replaces the destination") [V](https://learn.microsoft.com/en-us/dotnet/api/skiasharp.skblendmode?view=skiasharp).
- **MonoGame arm64.** The 3.8.6 post adds a native OpenGL backend `DesktopGL4`, and 3.8.5 added `DesktopVK`, a Vulkan target meant to replace DesktopGL eventually [V](https://monogame.net/blog/2026-10-26-3.8.6-release-2026). Platform churn is a further reason to avoid it for a port that needs a stable base.
- **Canvas2D mapping to SkiaSharp.** `fillRect` becomes `DrawRect`. `drawImage` becomes `DrawBitmap` or `DrawImage` with a nearest or linear sampling option. `globalAlpha` becomes paint alpha. `createImageData` and `putImageData` become `SKBitmap` pixel access. All [I]; exact method names should be confirmed during a spike.
- **Nearest-neighbour integer scale.** `resizeView` in `js/render.js` picks an integer factor `k` and draws the logical canvas at `k` times its size with smoothing off. In SDL3 this is a streaming texture plus `SDL_SetTextureScaleMode` [I], or a Skia `DrawImage` with nearest sampling [I].
- **Fonts.** The CSS names three Google Fonts: Saira Extra Condensed, Barlow Semi Condensed and Silkscreen (`index.html`, `css/style.css`). A native app must bundle the font files. Licence of each [I].

### 2. Car sprite rasterization

- **The CPU path already exists** [V, local source]. `projectMesh` in `js/car_mesh.js` rasterizes triangles with a depth buffer, supersampling (`SS`) and a resolve filter, then `putImageData`. `drawStackLive` in `js/stack.js` uses it when the WebGL path is unavailable.
- **The GPU path is a bounded replacement.** `js/car_gpu.js` renders a 128×128 offscreen WebGL2 canvas with `antialias: true`, and `drawStackLive` draws it at 64×64 with smoothing on. That is a 2× downscale.
- **Recommendation: port `projectMesh` as the single sprite path.** It needs no GL context, runs headless in tests, and is deterministic. Port the shader maths of `car_gpu.js` into it only if the `road` look differs from `projectMesh`.
- **Exact equality is not achievable for the GPU path** [I]. Browser MSAA is implementation-defined, so compare a few reference frames with a pixel tolerance instead.
- **Data format.** A car file is gzip with a `CAR3` header, e.g. `cobra.bin` is 133,410 bytes gzipped and 1,525,660 bytes inflated [V, local run]. Per-mesh vertex stride is 13 floats [V, `car_mesh.js`].

### 3. Audio

- **SDL3** [V]: `SDL_OpenAudioDeviceStream` takes an optional callback. The callback receives `additional_amount` and the app calls `SDL_PutAudioStreamData` ([wiki](https://wiki.libsdl.org/SDL3/SDL_OpenAudioDeviceStream), [migration notes](https://wiki.libsdl.org/SDL3/README-migration)). This is a pull model suited to synthesis.
- **Porting the synth.** `js/audio.js` is a WebAudio node graph: oscillators, biquad filters, gain envelopes, a compressor and a looped noise buffer. A port must write these as a per-sample DSP loop. Filter coefficients must be re-derived from the biquad formulas [I]. Output will not be sample-identical to a browser's WebAudio [I].
- **Latency and arm64 caveats**: not measured. `ppy.SDL3-CS` lists osx-arm64 [V]; the latency of the CoreAudio backend is [I].
- **MonoGame** [V]: `DynamicSoundEffectInstance` queues 16-bit PCM buffers. Issue 7565 reports `PendingBufferCount` never above 1 against a target of 3, causing choppy audio (reported on Windows with 3.8).
- **Raylib** [V]: `LoadAudioStream`, `UpdateAudioStream`, `SetAudioStreamCallback`.
- **Random numbers in audio.** `js/audio.js` fills the noise buffer with `Math.random()`. A port should use a seeded generator; the noise need not match the JS.

### 4. Gamepad

- **SDL3** [V]: `SDL_GetGamepads()` lists devices ([migration notes](https://wiki.libsdl.org/SDL3/README-migration)). The standard layout (A/B/X/Y, sticks, triggers, D-pad) is what the game uses (README controls table) [I for the exact mapping on macOS].
- **macOS hot-plug** [V]: "On other platforms, like macOS and Windows when using Windows.Gaming.Input, controllers may not be available at startup and will come in at some point after you've started processing events" ([SDL gamepad category](https://wiki.libsdl.org/SDL3/CategoryGamepad)). The port must handle gamepads appearing after the first frame.
- **Event pump caveat** [I]: SDL gamepad state needs `SDL_PumpEvents` or the event loop. With Avalonia, that coexistence is untested and is the first spike item.
- **Vibration** [V]: the README lists a vibration setting. SDL3 has `SDL_RumbleGamepad` and `SDL_RumbleGamepadTriggers` ([same page](https://wiki.libsdl.org/SDL3/CategoryGamepad)).
- **Current SDL** [V]: release 3.4.22, dated 1 Dec 2026 on its [release page](https://github.com/libsdl-org/SDL/releases). Which SDL version `ppy.SDL3-CS` bundles was not checked [I].

### 5. Packaging

- **Publish.** `dotnet publish -r osx-arm64 -c Release --self-contained` produces the folder to place in `Contents/MacOS/` [V](https://docs.avaloniaui.net/docs/deployment/macOS), [V](https://learn.microsoft.com/en-us/dotnet/core/deploying/macos).
- **Bundle layout** [V]: `MyApp.app/Contents/Info.plist`, `Contents/MacOS/<executable>`, `Contents/Resources/<icon>.icns`. The executable name must match `CFBundleExecutable`. `chmod +x` is needed if built off macOS.
- **Tools.** `Dotnet.Bundle` is an MSBuild task (`dotnet msbuild -t:BundleApp -p:RuntimeIdentifier=...`) [V](https://github.com/egramtel/dotnet-bundle). `MacBundle` by Tyrrrz is newer [V](https://github.com/Tyrrrz/MacBundle). `MacOsPublish` builds, signs and optionally notarizes `.app`, `.pkg` and `.dmg` [V](https://nuget.org/packages/MacOsPublish/1.5.1). `MonoPack` covers MonoGame [V]. I did not run any of them. A hand-rolled shell script is simplest for one app.
- **Signing.** Microsoft states the apphost "must be signed and, if your app uses special capabilities, it must be assigned the appropriate entitlements". Without signing the app might crash on a restricted operation [V](https://learn.microsoft.com/en-us/dotnet/core/deploying/macos). For apps not published as Native AOT, `com.apple.security.cs.allow-jit` is required [V].
- **Ad-hoc signing.** The command is `codesign --force --deep --sign - MyApp.app`, then check with `codesign --verify --deep --strict --verbose=4 MyApp.app` [V, secondary: project issues and a repo guide, not Apple docs](https://github.com/happier-dev/happier/issues/230). On Apple Silicon, all executable code needs some signature, even ad-hoc [V, secondary](https://github.com/fengyueran/macos-gatekeeper-guide). A binary with only the linker's minimal signature can be killed at launch [V, secondary](https://github.com/RightNow-AI/openfang/issues/109). Another third-party project reports that a full ad-hoc seal gives the "unidentified developer" prompt with an Open Anyway button, while a missing or broken seal gives "app is damaged" with no button [V, secondary](https://github.com/debpalash/VoiceStudio/blob/v0.5.3/docs/macos-signing-verification.md). Sign after assembling the whole bundle, and sign again if any file inside changes [I].
- **Gatekeeper without a Developer ID** [V]. On macOS 15, 26 and 27, Control-click then Open no longer bypasses the warning. Users must try to open once, then use **System Settings, Privacy & Security, Open Anyway**, available for about an hour ([Apple](https://support.apple.com/en-us/102445), [Apple developer news via Ars](https://arstechnica.com/gadgets/2024/08/macos-15-sequoia-makes-you-jump-through-more-hoops-to-disable-gatekeeper-app-checks)). `xattr -dr com.apple.quarantine <app>` removes the quarantine flag [V, secondary].
- **Notarization** needs a Developer ID certificate and Apple Developer Program membership, $99 per year [V, secondary](https://silicondevkit.com/blog/sign-and-notarize-your-app). Without it, ship ad-hoc signed and document the Open Anyway step in the release notes.
- **NativeAOT.** Supported for macOS x64 and Arm64, but without dynamic loading or runtime code generation, and it requires trimming [V](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/). Skia, SDL and Avalonia are native libs loaded dynamically. Fit with NativeAOT is [I]; not recommended for a first release.
- **Zip, dmg, release.** A zip of the `.app` is simplest (`ditto -c -k --keepParent` preserves permissions and symlinks) [I]. `gh release create vX.Y.Z ./MyApp.zip --title ... --notes ...` is the documented form [V](https://cli.github.com/manual/gh_release_create).
- **Release limits** [V](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases): up to 1000 assets per release, each under 2 GiB, no limit on total size or bandwidth.

### 6. Data

- **Read gzip** with `System.IO.Compression.GZipStream(Stream, CompressionMode.Decompress)` [V](https://learn.microsoft.com/en-us/dotnet/api/system.io.compression.gzipstream?view=net-10.0). The files are gzip with a four-byte `CAR3` header after inflate [V, local run].
- **Size.** `data/cars` is 204 MB across 1,262 files [V, local run].
- **GitHub limits.** Git blocks files larger than 100 MiB [V](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github). Individual car files are far below that. A release asset must be under 2 GiB [V]. A 204 MB zip fits.
- **Recommendation.** Ship the cars inside `Contents/Resources/data/cars` for a first release. Pre-compressing a zip of the `.app` on top of the gzip files yields little [I]. A downloader is more code and a runtime failure mode. Revisit if the download size becomes a problem.

### 7. Testing and CI

- **Determinism.** The JS uses `Math.random()` in `js/main.js` (debris, particles), `js/render.js` (camera shake, particles, skid) and `js/audio.js`. Only the gameplay-affecting ones matter for parity. `js/sim.js` itself has no random calls [V, grep]. A parity test should drive `stepCar` with a scripted input and compare state against numbers dumped from the JS. The fixed step is `DT = 1/120` [V, `js/sim.js`].
- **xUnit.** `xunit.v3` 4.0.4, 4 Dec 2026, Apache 2 [V](https://www.nuget.org/packages/xunit.v3). A sim project with no graphics dependency runs headless with `dotnet test`.
- **JS float behaviour.** JS numbers are doubles. C# `double` gives the same IEEE results for `+ - * /` and `Math.Sqrt`. `Math.Sin`, `Math.Cos`, `Math.Atan2`, `Math.Pow` may differ in the last bit [I]. Use tolerances.
- **CI runners.** GitHub-hosted arm64 macOS labels: `macos-latest`, `macos-15`, `macos-26`, `xcode-27`. Intel labels are `macos-15-intel` and `macos-26-intel`. Arm64 ones are free for public repos [V](https://docs.github.com/en/actions/reference/runners/github-hosted-runners).

## Risks

- **UI fidelity.** Rebuilding the dealer, garage, map and settings screens without HTML/CSS is the largest cost. `css/style.css` uses `radial-gradient`, `linear-gradient`, `text-shadow` and `grid-template`. The UI has an `<input type="search">` and `<input type="range">` [V, grep].
- **Audio parity.** WebAudio biquads and envelopes will not match sample for sample.
- **Gamepad on macOS.** Event pumping with the chosen window layer is unverified.
- **Unsigned distribution.** Ad-hoc signed apps show a warning; there is no one-click bypass on macOS 15 and later [V].
- **GPU sprite path** has no bit-exact equivalent. Use CPU `projectMesh`.
- **Version facts via a summarising reader.** NuGet publish dates should be re-checked at the start of implementation.

## Open questions

- Should the first release require a $99 Developer ID so users do not see Gatekeeper warnings?
- Is rebuilding the overlay UI in immediate mode acceptable, or should it be retained XAML?
- Does SDL gamepad polling work alongside Avalonia's run loop on macOS 27?
- Which gameplay-affecting `Math.random` calls in `js/main.js` need a seeded replacement for parity tests?
- Are the Saira, Barlow and Silkscreen font licences compatible with bundling? [I] Check each font's licence file before shipping.
- Which exact method sets (`SKSamplingOptions` nearest, `SDL_SCALEMODE_NEAREST` in the C# binding) are exposed by the current `SkiaSharp` and `ppy.SDL3-CS` packages? Confirm in the spike.
- Does `dotnet publish -r osx-arm64` with ReadyToRun or trimming keep the app starting and signed? Not tested; the default is untrimmed self-contained.
- Is a size-limited first release (cars downloaded on demand) preferred?

## Corrections and verification

Added after the port was built and run (headless and muted, Apple Silicon, 18 December 2026). The sections above are left as the research child wrote them except where this section overrides them.

### Claims confirmed by the build

| Earlier claim | Outcome |
|---|---|
| SDL3-CS binding names (`SDL_SCALEMODE_NEAREST`, gamepad, audio-stream calls) were [I] | Confirmed by reflection over `ppy.SDL3-CS` 2026.1217.0, then by compiling and running against them. The audio format enum is `SDL_AUDIO_F32LE`; there is no `SDL_AUDIO_F32`. |
| `SKSamplingOptions` nearest and the Canvas2D to Skia mapping were [I] | Confirmed. `setTransform(a,b,c,d,e,f)` maps to `new SKMatrix(a,c,e,b,d,f,0,0,1)`; `lighter` maps to `SKBlendMode.Plus`. |
| Ad-hoc `codesign --force --deep --sign -` then `codesign --verify --deep --strict` works | Confirmed by `tools/package_macos.sh`; `codesign -dv` reports `Signature=adhoc`. |
| `ppy.SDL3-CS` bundles an osx-arm64 native library | Confirmed. `libSDL3.dylib` in the bundle is a thin arm64 Mach-O. `libSkiaSharp.dylib` is universal (x86_64 and arm64). |
| Font licences were [I] (open question) | Resolved. All three fonts are SIL OFL 1.1 (Barlow, Saira, Silkscreen); the OFL text files are bundled next to the fonts in `csharp/src/Racer.Game/Assets/fonts/`. |
| Gameplay-affecting `Math.random` in `js/main.js` needs a seeded replacement (open question) | Not needed. Every `Math.random` call in `js/main.js`, `js/render.js` and `js/audio.js` drives debris, particles, camera shake or audio noise. `js/sim.js`, `js/street.js` and `js/world.js` contain none. The simulation and world layout are deterministic. |
| Gamepad polling alongside Avalonia's run loop was unresolved | Moot. The port uses SDL3 alone and the SDL event loop drives the gamepad. |

### Claims corrected

1. **`com.apple.security.cs.allow-jit` is required** (Packaging section). That is Microsoft's rule for hardened-runtime signing. The port signs ad-hoc **without** the hardened runtime, adds no entitlements, and launches and runs on Apple Silicon. No entitlements file is shipped. Anyone who later adds `--options runtime` for notarisation will need the entitlement.
2. **xUnit**: the note suggested `xunit.v3`. The projects use xunit 2.9.3 with `Microsoft.NET.Test.Sdk`, which was already in the local package cache and is enough for these tests.
3. **Gatekeeper "Open Anyway" behaviour** stays secondary-sourced. It was not exercised, because the build is never opened in a window during development. It is documented as expected behaviour, not a tested one.
4. **Fit of the first release**: the note left size open. Measured: the `.app` is 311 MB and the zip is 240 MB (1,262 car files, about 204 MB, plus the self-contained runtime). That is under GitHub's 2 GiB release-asset limit. The app is untrimmed and not ReadyToRun; trimming and ReadyToRun were not tried.
5. **Parity claims**: the note said exact equality "is not achievable for the GPU path" and recommended tolerances for maths. The port uses the CPU projection path, so there is no GPU path to match. Simulation and world placement are checked against golden JSON exported from the JS code (`tools/export_csharp_data.mjs`) with a 1e-6 tolerance for the simulation and exact equality for the 1,402 placed objects. The seeded random generator and hash functions are checked value for value against Node output.
6. **Window layer**: the recommendation text says the UI is "drawn by hand in Skia". That is what was built. The HUD and menus render into a transparent native-resolution bitmap and the darkening veil is a 1x256 gradient strip stretched by SDL, not a Skia full-screen gradient. This was needed to keep menus off the CPU.

### Still unverified

- Real on-screen and Retina frame rate. Development was headless, so only software timings exist (about 9 to 10 ms per world frame at 1280x800 at density 1). The port drops the world to density 1 automatically if frames run slow.
- Gatekeeper prompts on a clean machine, and audio latency on the CoreAudio backend.
- NativeAOT, trimming and ReadyToRun.
