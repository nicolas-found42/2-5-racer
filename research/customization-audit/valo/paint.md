# Valo City paint, decals and panel surfaces — scout report

Status: FINAL (2026-12-20). Scope: read-only read of `/Users/nicolas/Documents/github/games/valo-city`
at `836b1b9da572` (active Remastered), plus grounding reads of the 2-5 Racer sources named below. Paths in
Claims 1–10 are relative to the Valo City root unless prefixed with `2-5-racer/`. No Valo code was edited, built
or run.

## Claims

1. **A paintable surface is a per-part snapshot, not a per-face or per-material declaration.**
   `CarRuntimeInstance` holds `textureId`, `defaultTextureId`, `paintSurface`, `paintLayer` (`weak_ptr`) and
   `paintOwner` ([engine/car_runtime.hpp:266-270](/Users/nicolas/Documents/github/games/valo-city/engine/car_runtime.hpp#L266-L270)). During drawing, `drawCarPart`
   only fills `paintSurface` when the draw is **not** a wheel and **not** a lamp, has a `defaultTextureId`, and the
   part material contains a texture slot equal to that id; the snapshot stores `{model, carM*viewProj, viewport,
   slot}` ([engine/scene_raster3d.cpp:2201-2218](/Users/nicolas/Documents/github/games/valo-city/engine/scene_raster3d.cpp#L2201-L2218)). `defaultTextureId`/
   `textureId` are populated only from resources whose directive is `texture`
   ([engine/game_creation.cpp:850-857](/Users/nicolas/Documents/github/games/valo-city/engine/game_creation.cpp#L850-L857)), and rendering reads `inst.textureId`
   unless a live preview exists ([engine/scene_raster3d.cpp:2219-2222](/Users/nicolas/Documents/github/games/valo-city/engine/scene_raster3d.cpp#L2219-L2222)).
   There is no explicit "paintable face" flag: any triangle in a material whose map uses the surface slot and channel
   ≤ 2 is eligible ([engine/paint_surface.hpp:36-50](/Users/nicolas/Documents/github/games/valo-city/engine/paint_surface.hpp#L36-L50)).

2. **Surface selection at click time is physics-pick ownership -> part ancestor -> last drawn snapshot.**
   The cursor pick walks active viewports/cameras, collects type-2 physics resources in tree order (boxes,
   `cursorPickingBody`, or dynamic bodies) and stores the picked body in `cursor.hoveredBox`
   ([engine/natives/game_type.cpp:5633-5643](/Users/nicolas/Documents/github/games/valo-city/engine/natives/game_type.cpp#L5633-L5643),
   [5683-5749](/Users/nicolas/Documents/github/games/valo-city/engine/natives/game_type.cpp#L5683-L5749), [5828-5842](/Users/nicolas/Documents/github/games/valo-city/engine/natives/game_type.cpp#L5828-L5842)).
   `editPanel` climbs `world.parentOwner` until a node has `carInstance`, then silently returns if there is no
   `defaultTextureId` ([engine/natives/car_part.cpp:353-360](/Users/nicolas/Documents/github/games/valo-city/engine/natives/car_part.cpp#L353-L360)). If the owning
   part was not drawn in the last main viewport (no `paintSurface`), a stamp logs `paint: no surface` and is a no-op
   ([engine/natives/car_part.cpp:372-382](/Users/nicolas/Documents/github/games/valo-city/engine/natives/car_part.cpp#L372-L382)). Surface slots use the first map
   whose `textureIndex == slot`; UV channel comes from that map (`uv1`/`uv2`/`uv3`)
   ([engine/paint_surface.hpp:40-50](/Users/nicolas/Documents/github/games/valo-city/engine/paint_surface.hpp#L40-L50)).

3. **Projection is analytic software ray-tested against the part's triangles, with perspective-correct UV and
   nearest depth only inside that part.** `paint::locate` transforms mesh positions by `0.1f * transform` (note the
   0.1 vertex scale, [engine/paint_surface.hpp:61-65](/Users/nicolas/Documents/github/games/valo-city/engine/paint_surface.hpp#L61-L65)), divides by `w`, computes
   barycentrics, applies a less-or-equal depth test `z <= closest` in NDC 0..1, perspective-corrects UV with
   `u/a[3] + v/b[3] + w/c[3]`, then applies per-map `scaleU/offsetU/scaleV/offsetV`
   ([engine/paint_surface.hpp:88-104](/Users/nicolas/Documents/github/games/valo-city/engine/paint_surface.hpp#L88-L104)). It does **not** test occlusion by other
   parts, test the brush mask/alpha, or clip against the clicked pixel's coverage; it just picks the nearest
   matching triangle of the stored model ([engine/paint_surface.hpp:34-113](/Users/nicolas/Documents/github/games/valo-city/engine/paint_surface.hpp#L34-L113)).
   Projected UV wraps at texture seams via `axis -= floor(axis)`
   ([engine/paint_surface.hpp:105-108](/Users/nicolas/Documents/github/games/valo-city/engine/paint_surface.hpp#L105-L108)).

4. **Brush/decal and fill blending is RGB-only premultiplied-style integer alpha, nearest-neighbor brush sampling,
   square UV crop, preserving panel destination alpha.** `paint::apply` takes script ARGB color, optional brush
   texture, rotation, size, flip. Brush coordinates map `(x,y)` into `[0,1)` inside a square of extent
   `max(panel.width, panel.height) * size`, rotate by angle (flip negates U), reject outside-unit-square samples,
   and nearest-neighbor sample the brush at `uint32(u*width)`/`uint32(v*height)`
   ([engine/paint_surface.hpp:133-150](/Users/nicolas/Documents/github/games/valo-city/engine/paint_surface.hpp#L133-L150)). Effective alpha is
   `(colorAlpha * brushAlpha)/255`; RGB blends `(tint*brushRGB*alpha + dstRGB*(255-alpha))/255` into the
   destination base texture and never writes pixel alpha ([engine/paint_surface.hpp:151-163](/Users/nicolas/Documents/github/games/valo-city/engine/paint_surface.hpp#L151-L163)).
   There is no bilinear filtering, smooth brush falloff, alpha test against panel coverage, or mip-aware blend; a
   touched panel clears `mipLevels` and sets `authoredMipChain=false` so mips are regenerated
   ([engine/paint_surface.hpp:122-134,165-168](/Users/nicolas/Documents/github/games/valo-city/engine/paint_surface.hpp#L122-L134)). The native contract is
   summarized in [documentation/decisions.md:13-17](/Users/nicolas/Documents/github/games/valo-city/documentation/decisions.md#L13-L17) (longer dimension scales
   brush size, edges clip at texture boundary, Windows falloff/seams/skinned geometry unverified).

5. **Tool modes live in the stock Painter scripts (legacy source), not the native host.** Legacy `Painter.java`
   declares natives `doPaint`/`paintPart`/`xPaint` ([original-files/slrr-2-2-1-mwm-sources/sl/Scripts/game/src/Painter.java:454-456](/Users/nicolas/Documents/github/games/valo-city/original-files/slrr-2-2-1-mwm-sources/sl/Scripts/game/src/Painter.java#L454-L456);
   actual path is `original-files/slrr-2-2-1-mwm-sources/sl/Scripts/game/src/Painter.java`). In `MODE_PAINTPART`
   a left click calls `paintPart(cursor, paintColor|0xFF000000)` for part/vehicle category; in `MODE_PAINTDECAL` a
   click calls `doPaint(..., brushColor, paintBrush.id(), 0, rotation, size, flip)` and decrements stickies,
   removing the decal from the player inventory at zero ([Painter.java:552-588](/Users/nicolas/Documents/github/games/valo-city/original-files/slrr-2-2-1-mwm-sources/sl/Scripts/game/src/Painter.java#L552-L588)).
   Hover enters `MODE_PAINTDECAL` painting when over a `Part`, and leaving calls `xPaint`
   ([Painter.java:663-703](/Users/nicolas/Documents/github/games/valo-city/original-files/slrr-2-2-1-mwm-sources/sl/Scripts/game/src/Painter.java#L663-L703)).
   Held color spray repeatedly calls `doPaint` with a 0x66 alpha color (`paintColor|0x66000000`) using the brush id
   ([Painter.java:731-745](/Users/nicolas/Documents/github/games/valo-city/original-files/slrr-2-2-1-mwm-sources/sl/Scripts/game/src/Painter.java#L731-L745)) — so
   "spray" is just a semi-transparent brush stroke, not a separate gradient/airbrush implementation. Rotation steps
   ±0.025 rad, size steps ±0.025 in [0.05,4.2], flip toggles
   ([Painter.java:872-897](/Users/nicolas/Documents/github/games/valo-city/original-files/slrr-2-2-1-mwm-sources/sl/Scripts/game/src/Painter.java#L872-L897)).
   Copy-paint duplicates the source part's texture resource and assigns it to the target only if the target already
   has a texture id (paintable check) ([Painter.java:591-632](/Users/nicolas/Documents/github/games/valo-city/original-files/slrr-2-2-1-mwm-sources/sl/Scripts/game/src/Painter.java#L591-L632)).

6. **Per-part paint ownership is a private dynamic texture cloned under the panel node.** On first edit,
   `editPanel` loads the current panel pixels (`inst.textureId ?: inst.defaultTextureId`), applies `paint::apply`,
   builds a raster, creates an owned scene texture parented to the panel node, records it in `inst.paintOwner` and
   `inst.paintLayer`, and on commit sets `layer->painted` and `inst.textureId = inst.paintOwner.cachedValue`
   ([engine/natives/car_part.cpp:361-427](/Users/nicolas/Documents/github/games/valo-city/engine/natives/car_part.cpp#L361-L427)). Preview edits build the same
   layer shell but keep `layer->preview` live and restore the base while `layer->pixels`/committed texture are
   unchanged; `clearPaintPreview` clears only the preview
   ([engine/natives/car_part.cpp:313-318,395-423](/Users/nicolas/Documents/github/games/valo-city/engine/natives/car_part.cpp#L313-L318)). `xPaint` only clears
   preview (no pixel flush in native host) ([engine/natives/car_part.cpp:442-449](/Users/nicolas/Documents/github/games/valo-city/engine/natives/car_part.cpp#L442-L449)).
   Logging records panel instance, texture id, color, brush id, preview bit and UV for audit
   ([engine/natives/car_part.cpp:424-427](/Users/nicolas/Documents/github/games/valo-city/engine/natives/car_part.cpp#L424-L427)).

7. **`Part.setTexture`/persistence keeps paint tied to the part, and corrupt fallback loses the pre-paint colour.**
   `Part.setTexture` with the same id retains the layer; switching away detaches preview, retires the clone and
   clears owner/layer ([engine/natives/car_part.cpp:870-898](/Users/nicolas/Documents/github/games/valo-city/engine/natives/car_part.cpp#L870-L898)). Null id keeps
   an unpainted part's stock texture, while a painted part returns to `defaultTextureId`
   ([engine/natives/car_part.cpp:860-869](/Users/nicolas/Documents/github/games/valo-city/engine/natives/car_part.cpp#L860-L869)). Legacy `Part.save` writes
   `getTexture()` and `load` calls `setTexture(readResID())`
   ([original-files/slrr-2-2-1-mwm-sources/parts/scripts/src/Part.java:126-129,154-163](/Users/nicolas/Documents/github/games/valo-city/original-files/slrr-2-2-1-mwm-sources/parts/scripts/src/Part.java#L126-L129)).
   Native image persistence uses a VCP1 header `{0xffff0007, "VCP1", w, h, byteCount, CRC32}` plus RGBA8, max edge
   2048 ([engine/natives/file.cpp:295-318](/Users/nicolas/Documents/github/games/valo-city/engine/natives/file.cpp#L295-L318)). Reader rejects malformed records
   with diagnostics, consumes readable payload to preserve stream alignment, returns 0, and marks restored textures
   `restoredTexture=true` for ownership transfer
   ([engine/natives/file.cpp:321-399](/Users/nicolas/Documents/github/games/valo-city/engine/natives/file.cpp#L321-L399)). Rejected panel falls back to neutral
   default texture, not body colour, because pre-paint id is not serialized
   ([documentation/verification/issue-56.md:42](/Users/nicolas/Documents/github/games/valo-city/documentation/verification/issue-56.md#L42),
   [documentation/verification/issue-56.md:75](/Users/nicolas/Documents/github/games/valo-city/documentation/verification/issue-56.md#L75)).

8. **Rims, brakes and tyres are not panel-paint targets through this path.** `drawCarPart` suppresses surface
   capture and texture bindings for `wheel || lamp` draws and draws stock wheel visuals on the chassis as
   `car-wheel` ([engine/scene_raster3d.cpp:2201-2202,2229,2269-2276](/Users/nicolas/Documents/github/games/valo-city/engine/scene_raster3d.cpp#L2201-L2202));
   Remastered wheel render records are moved into `inst.wheelVisuals` and skipped as normal body render types
   ([engine/game_creation.cpp:872-881](/Users/nicolas/Documents/github/games/valo-city/engine/game_creation.cpp#L872-L881)). Painted parts are traversed only via
   attached part links as `car-part` ([engine/scene_raster3d.cpp:2294-2314](/Users/nicolas/Documents/github/games/valo-city/engine/scene_raster3d.cpp#L2294-L2314)),
   so a mounted wheel node is paint-eligible only if it carries a cfg `texture` directive, and stock rims/tyres
   have their own catalog colors/finishes rather than panel paint. No fresh scan of every rim/brake cfg was run in
   this scout; the wheel-draw code path is confirmed, rim-specific click replay remains unverified (also noted as
   unverified in [documentation/known-issues.md:11](/Users/nicolas/Documents/github/games/valo-city/documentation/known-issues.md#L11) for broader paint gaps).

9. **Painted panel texture stays under the game's material lighting model rather than being baked lighting.**
   Remastered shader classifies vehicle paint with metallic/clearcoat specular (`surfaceClass 1`), chrome (2),
   glass (3), asphalt (4), vegetation (5) and modulates the sampled texture/diffuse with sky/key light, Fresnel and
   shadow ([engine/shaders/valo_shaders.metal:279-315](/Users/nicolas/Documents/github/games/valo-city/engine/shaders/valo_shaders.metal#L279-L315)). Texture
   updates reuse the same `Raster3DTexture` update path for committed pixels and separate preview raster for
   preview ([engine/natives/car_part.cpp:391-421](/Users/nicolas/Documents/github/games/valo-city/engine/natives/car_part.cpp#L391-L421)); rendering picks preview
   over committed only when both preview raster and owner exist
   ([engine/scene_raster3d.cpp:2219-2222](/Users/nicolas/Documents/github/games/valo-city/engine/scene_raster3d.cpp#L2219-L2222)). Multi-texture blending supports
   MixTA/MixVCA flags in the fixed pipeline ([engine/shaders/valo_shaders.metal:461-464](/Users/nicolas/Documents/github/games/valo-city/engine/shaders/valo_shaders.metal#L461-L464)),
   so paint layers remain compatible with existing base/layer materials.

10. **Visual/QA checks are fail-closed, crop-based, persistence-aware and multi-step.** `tools/verification/paint_audit.py`
    drives real stock Painter scripts in a fresh isolated Career at 800×600 (22 steps named in
    [tools/verification/paint_audit.py:508-524](/Users/nicolas/Documents/github/games/valo-city/tools/verification/paint_audit.py#L508-L524)) and fails a step on
    nonzero exit, timeout, focus not `no_owned_activation_observed`, missing private audio or missing log
    ([tools/verification/paint_audit.py:431-462](/Users/nicolas/Documents/github/games/valo-city/tools/verification/paint_audit.py#L431-L462)). Pixel diffs crop
    fixed rectangles (`VEHICLE_CROP`, `DOOR_CROP`, `ADJACENT_CROP`), count changed pixels as max channel diff > 20,
    and report mean absolute channel diff, max diff and changed bbox
    ([tools/verification/paint_audit.py:43-49,311-351](/Users/nicolas/Documents/github/games/valo-city/tools/verification/paint_audit.py#L43-L49)). Controls:
    preview must change door crop; cancel must restore exact zero mean diff; committed decal must change door and
    change **zero** adjacent-panel pixels; floor click must change no pixels and no committed paint event; empty tray
    fourth stamp must change nothing ([tools/verification/paint_audit.py:565-590,681-733](/Users/nicolas/Documents/github/games/valo-city/tools/verification/paint_audit.py#L565-L590)).
    Transform checks require flip/rotate/small previews to differ from each other
    ([tools/verification/paint_audit.py:634-678](/Users/nicolas/Documents/github/games/valo-city/tools/verification/paint_audit.py#L634-L678)). Panel-edge test
    requires landing near texture boundary (`u≥.75` or `v≥.75`) with adjacent crop zero
    ([tools/verification/paint_audit.py:734-777](/Users/nicolas/Documents/github/games/valo-city/tools/verification/paint_audit.py#L734-L777)). Fill vs brush events
    must differ by whether a non-zero brush id is logged; each must change door and not adjacent
    ([tools/verification/paint_audit.py:780-811](/Users/nicolas/Documents/github/games/valo-city/tools/verification/paint_audit.py#L780-L811)). Persistence checks
    compare saved/restored texture dimensions+CRC, mount counts, bin fit/remove, cash/ledger, and byte hashes of
    `PlayerCar0` across two fresh-process reloads with bound mean diff ≤ 12.0 (reload-vs-reload mean ≤ 0.001)
    ([tools/verification/paint_audit.py:592-632,813-900](/Users/nicolas/Documents/github/games/valo-city/tools/verification/paint_audit.py#L592-L632)). Day/night
    frames must differ while restoring the same panel CRC; corrupt checksum and oversized-header copies must log
    exact reasons, drop the corrupt panel on repaired save, and reload cleanly
    ([tools/verification/paint_audit.py:1000-1066](/Users/nicolas/Documents/github/games/valo-city/tools/verification/paint_audit.py#L1000-L1066)). Focused unit
    tests assert preview cancellation, committed pixel change while stock texture bytes stay untouched, same-id
    retention, switch detach, and null-id fallback ([tests/game_type_native_test.cpp:663-755](/Users/nicolas/Documents/github/games/valo-city/tests/game_type_native_test.cpp#L663-L755));
    file tests enumerate truncated header/payload, invalid version/diameter/byte-count, bad checksum, stream
    alignment and no leaked texture node ([tests/native_file_test.cpp:238-291](/Users/nicolas/Documents/github/games/valo-city/tests/native_file_test.cpp#L238-L291)).
    UI audit has a separate Paint Studio pass covering swatch preview, back-without-apply, invalid floor click,
    fill, decal tray hover/preview/cancel/apply and reload supply readback
    ([tools/verification/tune_paint_ui_audit.py:527-605](/Users/nicolas/Documents/github/games/valo-city/tools/verification/tune_paint_ui_audit.py#L527-L605)).
    Retained evidence in [documentation/verification/issue-56.md:17-34](/Users/nicolas/Documents/github/games/valo-city/documentation/verification/issue-56.md#L17-L34)
    logs door CRC `54eaf64c`, sheet `b8e7cf05`, preview 7,240 changed pixels, adjacent 0, cancel exact, out of 22
    checks; Windows stock comparisons remain blocked/unverified.

11. **2-5 Racer grounding (for contrast, not a Valo claim).** 2-5 Racer is a SkiaSharp software-rasterizer that
    appends procedural parts to a mesh and shades per pixel in `CarProjector.Project`: paint/livery/tints are applied
    after rasterization via `CarShade.Pixel`, and `Pick` returns a `PanelPoint` per sampled body pixel
    ([2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:92-149](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs#L92-L149)).
    Paintable body detection is heuristic: flagged faces ≥128 or secondary chromatic match to `m.Tint`/factory
    colour ([CarProjector.cs:125-141](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs#L125-L141)). Livery
    layers are procedural in car-space position/normal (no UVs), with hood/roof/trunk masks and side-only decals,
    each alpha-blended by `MixRgb` ([2-5-racer/csharp/src/Racer.Game/Render/CarShade.Livery.cs:5-10,109-141](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.Livery.cs#L109-L141)).
    `Locate` maps a click to named panel UVs `hood/roof/trunk/left/right` with simple geometric predicates
    ([2-5-racer/csharp/src/Racer.Game/Render/CarShade.Workbench.cs:5-24](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.Workbench.cs#L5-L24)),
    and `WorkshopRgb` paints a panel color or flat marks (circle/ring/chevron/diamond/checker) in that UV space
    ([CarShade.Workbench.cs:26-50](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.Workbench.cs#L26-L50)). Procedural
    kit parts are built by `CarKit.Builder` with fixed `Rgb`/`Gloss`/`Flags` materials
    ([2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs:22-31](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs#L22-L31)),
    and wheels have their own rim/tyre/lip/caps/rotors/caliper options
    ([2-5-racer/csharp/src/Racer.Game/Render/CarKit.Wheels.cs:78-97](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Wheels.cs#L78-L97)).

## Actionable for 2-5 Racer audit

1. **Add a paint-ownership audit item for aftermarket parts.** Valo's key invariant is that paint belongs to a
   specific part instance and only that part's material texture changes (Claims 1, 6, 7). In 2-5 Racer, paint and
   livery are applied by the projector to body pixels on the composite mesh (Claim 11), and kit parts carry fixed
   `Rgb`/`Flags`/`Skin` values. On random cars, check whether part surfaces that claim "body colour"/"kit colour"
   actually follow paint/livery/finish, whether painted body masks leak onto parts/lights/glass/trim, and whether
   two identically-colored adjacent panels or parts are over-painted. Test the heuristic body mask on random factory
   paints (close-tint colours, grey/white cars, two-tone cars) and record false positives as a failure class.
2. **Treat per-part paint boundaries explicitly if panel painting or part-specific finishes are added.** Valo
   isolates adjacent panels by separate textures and tests adjacent-crop zero-change (Claim 10). For 2-5 Racer's
   `Locate` panels (`hood/roof/trunk/left/right`) and flat `WorkshopRgb` marks, add checks that marks stay inside
   the selected panel and do not bleed across panel seams or onto glass/lamps/wheels; currently `Locate` is a
   geometric box predicate with no per-mesh visibility or occlusion test (Claim 11) whereas Valo depth-tests
   triangles and still wraps UV at texture seams (Claims 3, 4). Prefer clamping UVs and soft
   bilinear/analytic brush falloff instead of Valo's hard square nearest-neighbor brush crop, and keep the separate
   preview buffer + exact cancel invariant.
3. **Keep rims/brakes judged by their own options, not body paint.** Valo explicitly excludes wheel/lamp draws from
   paint surfaces and gives rims/tyres separate materials (Claim 8). In 2-5 Racer the wheel builder already has
   `rims`, `tyres`, `rear rims/size`, `rimsize`, `rimcolor`, `rimlip`, `caps`, `rotors`, `calipers`, `spinners`
   (Claim 11); audit these for coverage, consistency across spokes/barrel/lip, brake/caliper visibility, and no
   livery/side decal spill onto wheels. Do not expect body paint to color aftermarket rims unless intended.
4. **Copy Valo's fail-closed visual QA protocol into the 2-5 Racer part audit.** Use fixed per-car/per-panel crops,
   pixel changed threshold, mean-abs and bbox metrics, exact-zero cancel and adjacent-panel controls, negative
   inputs (click outside car, empty part slot, fourth depletion), preview/commit separation, and hash+CRC persistence
   checks across fresh reloads. Add a day/night frame-difference check and a "part present but unchanged" check
   (Valo's invalid target/empty tray checks) so silent no-ops cannot pass. Run on a random sample and keep a report
   with the crop images and metrics; fail closed on tool/exit/log errors.
5. **Preserve finish/metallic/pearl response under decals and livery.** Valo applies paint into the base texture and
   lets the material shader add paint/chrome/glass lighting and clearcoat, and regenerates mips after edits
   (Claims 4, 9). In 2-5 Racer `CarShade.Finished` applies finish after `LiveryRgb`, which is good; add audit
   checks that every finish (`metallic`, `pearl`, `matte`, `satin`, `chrome`, `candy`, `colour shift`) renders
   livery/decal layers without washing out or overpowering them, and that decal edges do not alias when the
   projector resolution/samples change.

## Questions for peers

### Q → sockets scout
How does the cursor's clicked/hovered `hoveredBox.owner` resolve through `parentOwner` to a node with
`carInstance` for **nested mounted parts** (e.g., a door handle/mirror/wheel child or a part whose `paintSurface` was
last drawn on the chassis rather than the part node), and what guarantees that the panel node carrying
`paintSurface`/`defaultTextureId` is the same node whose texture is rendered and saved when a part is removed/refitted
or previewed in the tray? Cite the exact ownership links and any stale-`paintSurface` edge cases you find in
[engine/natives/game_type.cpp](/Users/nicolas/Documents/github/games/valo-city/engine/natives/game_type.cpp) and
[engine/scene_raster3d.cpp](/Users/nicolas/Documents/github/games/valo-city/engine/scene_raster3d.cpp).

### Q → inventory scout
When a painted part is swapped, removed to the bin, refitted, sold or repurchased, where is the per-part paint
texture stored and validated (`CarRuntimeInstance::paintOwner`/`paintLayer`/`textureId` vs inventory item's saved
VCP1 record), and can the tray/inventory UI or a replaced part display or discard that paint? Specifically check
whether a part swapped onto another car, or a painted stock panel replaced by an aftermarket one, can inherit or
orphan a painted texture — and what retained evidence exists for rims/tyres/brakes (which Valo excludes from paint
surfaces). Relevant files are
[engine/natives/car_part.cpp](/Users/nicolas/Documents/github/games/valo-city/engine/natives/car_part.cpp) and
[engine/natives/file.cpp](/Users/nicolas/Documents/github/games/valo-city/engine/natives/file.cpp).

## Answers to peer questions

Full cited answers are in [qa.md](qa.md) ([[qa]]).

- **Questions this scout asked:** [Q-P1 (→ sockets: nested-part hover resolution, paintSurface/texture ownership and stale edges)](qa.md#q-p1); [Q-P2 (→ inventory: per-part paint storage/validation across swap, bin, sale, repurchase and rims/brakes)](qa.md#q-p2).
- **Questions this scout answered:** [Q-D1 (from dimensions: wheel/brake colour-material continuity and saved paint state)](qa.md#q-d1); [Q-R2 (from persistence: parametric fallback contract and QA verdict on load)](qa.md#q-r2).
