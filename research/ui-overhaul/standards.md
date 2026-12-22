# Standards: first-party UI/HUD rules, measured type and the "machine-generated" tells

Slice: `standards` · Research date 2026-12-21 · Canvas normalisation: **1280x720 points** unless stated.
All claims are tagged **VERIFIED** (I read the source bytes / computed it / opened the image) or **INFERRED**.
Current-build screenshots referenced here are 1440x900 pt @2x; values quoted from screenshots were converted to 1280x720 by ×0.889 where noted.

Images: [sheet-current-screens.jpg](images/standards/sheet-current-screens.jpg) (3-column contact sheet, 640 px tiles, 15 current-build screens) and [manifest.json](../images/standards/manifest.json). No third-party images were downloaded; all tiles are the current build, shown as defect evidence, not as models.

---

## 1. First-party platform and accessibility standards (the floors)

### 1.1 Xbox Accessibility Guidelines (Microsoft, XAG v3.2 / current docs)

| Rule | Requirement | 720p equivalent | Status |
|---|---|---|---|
| XAG 101 Text display — console minimum | Text body height ≥ **26 px at 1080p**; ≥ 52 px at 4K | **17.3 px** body height at 1280x720 (26 × 720/1080) | VERIFIED ([XAG 101](https://docs.xbox.com/build/game-principles/accessibility/xag-deep-dives/xag-101-text-display)) |
| XAG 101 — PC/VR minimum | ≥ **18 px at 1080p** | **12.0 px** at 720p | VERIFIED (same) |
| XAG 101 — text scaling | Players can resize to **200 %** of minimum (26 → 52 px at 1080p); no two-axis scrolling; one-direction scrolling allowed | body must work at 2× default | VERIFIED (same) |
| XAG 101 — body height definition | "body height — the pixel distance from the lowest descender to the highest ascender" (not cap height) | — | VERIFIED (same) |
| XAG 101 — spacing (long blocks, >2 lines) | line spacing ≥ **1.5×**, paragraph spacing ≥ **2×** line spacing, letter spacing ≥ **0.12×** font size, word spacing ≥ **0.16×**, line ≤ 80 characters | — | VERIFIED (same) |
| XAG 101 — case | Provide ability to show sentence case rather than ALL CAPS or all lowercase (one- or two-word labels exempt) | — | VERIFIED (same) |
| XAG 101 — alignment | Left/right aligned by language preference, **not centred or justified** (or adjustable) | — | VERIFIED (same) |
| XAG 101 — icons/glyphs | Text inside icon glyphs meets the same minimum size; icons scale with text up to 200 % | — | VERIFIED (same) |
| XAG 102 Contrast — standard text | ≥ **4.5:1**; large-scale text ≥ **3:1** (PC/VR: 36 px at 1080p = **24 px at 720p**; console: 52 px at 1080p = 34.7 px at 720p) | — | VERIFIED ([XAG 102](https://docs.xbox.com/build/game-principles/accessibility/xag-deep-dives/xag-102-contrast)) |
| XAG 102 — inactive/disabled text | ≥ **3:1** | — | VERIFIED (same) |
| XAG 102 — placeholder/input text | ≥ **4.5:1** (3:1 large) | — | VERIFIED (same) |
| XAG 102 — high-contrast mode | ≥ **7:1** for all UI elements | — | VERIFIED (same) |
| XAG 102 — non-solid backgrounds | Measure against the **lowest-contrast** region of the background, worst case | — | VERIFIED (same) |
| XAG 102 — no colour-only meaning | "Don't rely on color alone"; pair with shape/text (XAG 103) | — | VERIFIED (same page) |

Version note: the 4:1-on-Xbox exception for standard text was removed in XAG 3.2 (Jun 8 2023); 4.5:1 applies to all standard text ([XAG version history](https://learn.microsoft.com/en-us/xbox/accessibility/xag-version-history)) — VERIFIED via search snippet.

### 1.2 WCAG 2.2 (W3C Recommendation, 12 Dec 2024)

| SC | Level | Requirement | Relevance | Status |
|---|---|---|---|---|
| 1.4.3 Contrast (Minimum) | AA | text ≥ **4.5:1**; large text (≥ 24 px, or ≥ 18.66 px bold; 18 pt/14 pt) ≥ **3:1** | all labels, descriptions, HUD text | VERIFIED ([WCAG 2.2](https://www.w3.org/TR/WCAG22/)) |
| 1.4.11 Non-text Contrast | AA | UI component boundaries, states and meaningful graphics ≥ **3:1** against adjacent colours | button borders, control outlines, minimap markers, focus ring | VERIFIED (same) |
| 1.4.1 Use of Color | A | colour not the only visual means of conveying information | minimap dots, owned/fitted state, swatches | VERIFIED (same page's SC list; see also [WAI Use of Color](https://www.w3.org/WAI/WCAG22/Understanding/use-of-color)) |
| 1.4.4 Resize Text | AA | text resizable to **200 %** without loss | settings text scale | VERIFIED (same) |
| 2.4.7 Focus Visible | AA | keyboard focus indicator visible on every operable component | menu focus | VERIFIED (same) |
| 2.4.11 Focus Not Obscured (Minimum) | AA (new 2.2) | focused component not entirely hidden by author-created content | dialogs over gameplay, scrolled lists | VERIFIED (same) |
| 2.4.13 Focus Appearance | AAA | indicator area ≥ **2 CSS px thick perimeter** of the unfocused component and **3:1** contrast between focused/unfocused states | `Pane.FocusRing` is 3 px at 3.5 px offset — meets area and contrast | VERIFIED (same) |
| 2.5.5 Target Size (Enhanced) | AAA | **44 × 44 px** | touch/thumb targets | VERIFIED (same) |
| 2.5.8 Target Size (Minimum) | AA (new 2.2) | **24 × 24 px** or 24 px spacing circles do not intersect | settings segments, swatches, map rows | VERIFIED (same) |

### 1.3 Apple Human Interface Guidelines (games)

| Platform | Default text | Minimum text | Default button | Minimum button |
|---|---|---|---|---|
| iOS/iPadOS | 17 pt | **11 pt** | 44×44 pt | 28×28 pt |
| macOS | 13 pt | **10 pt** | 28×28 pt | 20×20 pt |
| tvOS | 29 pt | **23 pt** | 66×66 pt | 56×56 pt |
| visionOS | 17 pt | 12 pt | 60×60 pt | 28×28 pt |

Also: buttons on iOS/iPadOS must be **at least 44×44 pt**; in-game menus must adapt to 16:10, 19.5:9 and 4:3 aspect ratios and remain legible without fixed layouts — all VERIFIED ([Apple HIG — Designing for games](https://developer.apple.com/design/human-interface-guidelines/designing-for-games)). "Avoid relying solely on color to convey an important detail" — VERIFIED (same). Apple's scaling: iOS body 17 pt, no smaller than 11 pt for non-essential info (WWDC24 [Design advanced games for Apple platforms](https://developer.apple.com/videos/play/wwdc2024/10085)) — VERIFIED via search snippet.

720p reading: 2-5 Racer is a macOS desktop game (a 1280x720 window on a Mac is 720 pt tall = 960 CSS px on a 1.33× Retina logical scale, but the UI is drawn in **points**, so the point values above apply directly: minimum 10 pt hard floor for non-essential, 13 pt default body, 17 pt for primary control text on iOS-class touch targets if Deck-like touch is supported, 44×44 pt thumb targets).

### 1.4 Game Accessibility Guidelines (collaborative industry guidelines)

Basic-tier items that bind on this project — all VERIFIED ([Full list](https://gameaccessibilityguidelines.com/full-list/)):
- "Provide high contrast between text/UI and background" (Basic, Vision)
- "Use an easily readable default font size" (Basic, Vision)
- "Use simple clear text formatting" (Basic, Vision)
- "Ensure no essential information is conveyed by a fixed colour alone" (Basic, Vision)
- "Ensure interactive elements / virtual controls are large and well spaced" (Basic, Motor)
- "Ensure that all areas of the user interface can be accessed using the same input method as the gameplay" (Basic, Motor)

Intermediate-tier items:
- "Provide a choice of text colour, low/high contrast choice as a minimum"
- "Allow interfaces to be resized"
- "Indicate / allow reminder of current objectives during gameplay"
- "Give a clear indication that interactive elements are interactive"

### 1.5 Steam Deck compatibility review (Valve, Steamworks)

- **Text legibility (review criterion):** "Interface text must be easily readable at a distance of 12 inches/30 cm from the screen. In other words, the smallest on-screen font character should never fall below **9 pixels in height at 1280x800**." Valve "recommend aiming for **12 px** whenever possible" and recommend configurable text size and, when possible, contrast. — VERIFIED via [Steamworks compatibility docs](https://partner.steamgames.com/doc/steamhardware/compat?language=english) search snippet; corroborated by [Kouch's summary](https://docs.kouch.dev/docs/deck_ui_plan) and [Envy's checklist](https://envyui.com/blog/steam-deck-ui-checklist).
- 9 px "character height" is the drawn glyph height, i.e. **cap height**, not font size. At 0.70 cap/em, the 9 px floor means **font size ≥ 12.9 px**, and Valve's 12 px recommendation means **font size ≥ 17.1 px** for Barlow/Silkscreen/Saira (cap 0.688–0.700 em; see §5). This matches Kouch's independent reading (12.4 px floor / 16.5 px target for Inter cap 0.727) — VERIFIED (quote) / INFERRED (the conversion for bundled faces is my arithmetic).
- At 1280x800 the Deck is 16:10; the game's 1280x720 16:9 canvas gets pillarboxed or cropped, so HUD anchors must be edge-relative, not fixed to x = 1280.

---

## 2. Signage, broadcast and in-vehicle legibility (measurable craft rules)

### 2.1 Road-sign systems

- **UK Transport (Kinneir & Calvert) / Traffic Signs Manual:** "The unit of measurement when designing a sign is the **stroke width (sw)** which is **one quarter of the x-height**"; tiles are dimensioned in sw. For Transport Medium capital letter height **560 mm = equivalent x-height 400 mm**, i.e. **x-height / cap = 400/560 = 0.714**. — VERIFIED ([TSM Ch. 7 design rules](https://en.wikisource.org/wiki/Page:UK_Traffic_Signs_Manual_-_Chapter_7_-_The_Design_of_Traffic_Signs_2013.pdf/9); [TSM Ch. 5 example](https://www.cumbria.gov.uk/elibrary/Content/Internet/544/17312/18058/18061/44218141933.pdf?timestamp=44292132823); [TSM Ch. 1](https://assets.publishing.service.gov.uk/media/5c419a1240f0b61704aec4d7/traffic-signs-manual-chapter-1.pdf)).
  - Apply: Transport's 0.714 x-height/cap is almost exactly the bundled Barlow Semi Condensed (0.723–0.734) and Saira Extra Condensed (0.741). Both are in the right lineage. Conversely, a stroke thickness of ¼ x-height at cap 12 px means **stroke ≈ 2.1 px** at the smallest legible labels — hairline 1 px borders and thin weights break the rule. (INFERRED arithmetic)
- **US MUTCD / FHWA:** lettering sized on a legibility index of **1 inch of capital letter height per 30 feet** of legibility distance (MUTCD 11th Ed. Part 2: "A minimum specific ratio of 1 inch of letter height per 30 feet of legibility distance should be used"; 20/40 vision basis) — VERIFIED ([MUTCD Part 2 PDF](https://mutcd.fhwa.dot.gov/pdfs/11th_Editionr1/part2r1.pdf) via search snippet; [FHWA report](https://fhwa.dot.gov/publications/research/safety/03082/508text.cfm); [Iowa State MRRSW](https://intrans.iastate.edu/wp-content/uploads/sites/10/2018/07/MRRSW_Part2A-Signs.pdf)). Older manuals used 50 ft/in, hence "40 ft/in" folklore; 30 ft/in is the current design figure.
  - Math for a 55" 1080p TV at 3 m: 1 physical px = 1.30 arc-min (see §2.3), so 30 ft/in translates to viewing 1 inch of cap height from 30 ft; the UI equivalent is in §2.3. (INFERRED)
- **Clearview / Highway Gothic debate:** FHWA tested Clearview at up to 40 % greater legibility distance than Series E(M) in some studies, and later revoked the interim approval; do not chase a magic face — the measured variables are x-height, stroke and contrast. — VERIFIED ([Clearview anatomy](https://clearviewhwy.com/home/anatomy); [FHWA Report to Congress](https://mutcd.fhwa.dot.gov/resources/interim_approval/ia5rptcongress/ch3.htm)).

### 2.2 Broadcast motorsport graphics (F1)

Primary broadcast type: Formula 1 uses a **proprietary "Formula1" family** (Regular, Bold, Wide, Black) plus bespoke logo; it is not licensable. — VERIFIED ([Formula 1 font explainer](https://madegooddesigns.com/formula-1-font); [Formula 1 brand guidelines](https://madegooddesigns.com/formula-1-brand-guidelines)).

Measured reference (Vizney's F1 style tokens, explicitly reconstructed from formula1.com and public broadcast touchpoints, dated 2026-11-11) — VERIFIED values from [tokens.json](https://styles.vizney.com/f1/tokens.json):
- Surfaces: page `#000000`, every panel `#15151e` (8 px corners, no border, no shadow), raised `#1c1c25`, sunk/onboard `#0d0d14`, row rules `#303037`, header rules `#47464c`.
- Text: ink `#ffffff`; body `#d9d9df` (12.9:1 on card); muted `#aaaaaa` (7.8:1 on card); table heads 14 px/600 uppercase `#aaaaaa` with 16/24/16/4 px padding, 58 px rows, 1 px `#303037` bottom rule; cells 16 px/600.
- Type roles: sans **Barlow 400/500/600** for titles/body; display **Barlow Condensed 500/600/700** for labels/tabs and **every timing numeral** — "lap times, gaps, positions, car codes and the onboard display's digits stay Barlow Condensed … with **tabular figures**"; labels 13.5 px/600 condensed caps, letter-spacing **.08em**; timing tower rows 17 px/500 (subject row 600); body 15 px/400; note 12.5 px/400; onboard gear 98 px/700; dial 31 px/700 in a 240° arc with a 9 px stroke; readout 30 px/700, unit at 56 % size.
- Status semantics never colour-only: fastest lap chip is purple `#8c51d9` (white text 4.9:1), good green `#04a97a` (text `#15151e`, 6.0:1), yellow `#b88c19` (text `#15151e`, 5.9:1); "Status always carries a word and ▲/▼ as well"; "every tyre mark carries its letter S, M or H".
- Focus ring white 2 px + 2 px offset.

What to take: panel surfaces with **one** raised tone and hairline rules instead of borders+shadows on every card; tabular numerals for every changing value; a label style of 12–14 px condensed caps with modest tracking (.06–.08 em) and a 4.5:1 muted tone; status paired with text/arrow. What NOT to copy: F1's liveries, logo, proprietary face, and the very large 98 px gear display (not readable as a label; it works because it is one numeral).

### 2.3 In-vehicle display ergonomics (ISO 15008, NHTSA)

- **ISO 15008** character-height guidance: **≥ 20 arc-min** recommended, **≥ 16 arc-min** acceptable, **≥ 12 arc-min** minimum (effective character size) — VERIFIED ([Reimer et al. 2014, PMC4267594](https://pmc.ncbi.nlm.nih.gov/articles/PMC4267594/)); NHTSA's L2/L3 guidance quotes ISO 15008's "at least 20 arcminutes of visual angle, but 16 arcminutes is …" acceptable — VERIFIED ([NHTSA 812555](https://www.nhtsa.gov/sites/nhtsa.gov/files/documents/13494_812555_l2l3automationhfguidance.pdf)).
- **NHTSA Driver Distraction Guidelines (visual-manual):** a single glance off the road should not exceed **2.0 s**, and a task should be completable with glances totalling **≤ 12 s** (the "2-second rule" / "12-second rule") — VERIFIED ([Federal Register 2013-09883](https://www.federalregister.gov/documents/2013/04/26/2013-09883/visual-manual-nhtsa-driver-distraction-guidelines-for-in-vehicle-electronic-devices); [Ars Technica summary](https://arstechnica.com/cars/2026/12/caution-that-typeface-could-be-hazardous-to-your-driving)). This is the in-vehicle-display analogue of a race HUD: anything the driver must read mid-manoeuvre must be legible in a ≤ 2 s glimpse.
- Arc-minute arithmetic for a 1280x720 canvas (computed with `geom.py`, archive path below):

| Viewing setup | arc-min per canvas px | cap px for 16′ | cap px for 20′ | Barlow font px for 20′ (cap .70 em) |
|---|---|---|---|---|
| Steam Deck 7" 1280x800 @ 30 cm | 1.35 | 11.9 | 14.8 | **21.2 px** |
| 27" 1080p @ 60 cm (720p canvas upscaled 1.5×) | 2.68 | 6.0 | 7.5 | 10.7 px |
| 24" 1080p @ 50 cm | 2.85 | 5.6 | 7.0 | 10.0 px |
| 55" 1080p TV @ 3 m | 1.09 | 14.7 | 18.3 | **26.2 px** |

Reading: a **18 px** body (cap 12.6 px) is 17′ on a Deck at 30 cm (between ISO "acceptable" 16′ and "recommended" 20′) and 19.9′ on a TV at 3 m; **21 px** reaches 20′ on the Deck. That lines up with XAG's 17.3 px console minimum at 720p and Steam Deck's 12 px character target (12 px cap = 17.1 px font). So **18 px is the smallest defensible body size at 720p; 21–22 px hits the ISO recommended size for handheld/TV** (INFERRED from the cited numbers).

---

## 3. Racing-game UI art direction: what published practitioners actually do

- **Horizon Chase (Aquiris), UI artist Leandro Verassani, interviewed on Game Developer** — VERIFIED ([article](https://www.gamedeveloper.com/production/user-interface-design-in-horizon-chase-a-natural-evolution-)):
  - "we had to go for a minimalist design in our interface, where less is more. The information should be minimized in favour of the clarity of what is shown."
  - The UI uses "sharp vertices and secondary and complementary colors" derived from the environments — one system, not two.
  - Minimap: "We didn't want to put too many informations in the map… showing the player's car position, your rivals and the first place"; an earlier version showed the player's car on the map and it was **removed** because "you aren't in any specific place".
  - HUD: moved the circuit map out of upper-centre because it "was covering the landscape"; grouped race position/time on the left and car status on the right.
  - A yellow-token HUD colour had to be **changed after playtests** because yellow sidewalk arrows made it unreadable — in-world colours collide with HUD accents unless the HUD owns a reserved accent.
  - Non-transparent buttons: "we discovered that the button couldn't be transparent, the players didn't see it at all."
- **The Wingless (John Burnett), UI Art Director, "7 Obvious Beginner Mistakes in your Video Game's HUD"** — VERIFIED ([article](https://thewingless.com/index.php/2021/05/12/7-obvious-beginner-mistakes-in-your-video-games-hud-from-a-ui-ux-art-director/)):
  - #1 Too much on screen: rank HUD items by importance; keep removing low-priority items until gameplay measurably changes.
  - #3 Typography: "Pick **two fonts: a title font and a body font**"; title font for headings/titles, body font legible at small sizes.
  - #4 Colour: "Try to only have **one 'Hot-Action' color**", used consistently for highlights and primary actions.
  - #6 Grouping: equal-importance items clump together; don't scatter the eye around the screen; balance left/right.
  - #7 Medium: test button prompts and typography at **console distance (up to 10 ft)**; "Playstation buttons can turn illegible at a distance"; test HUD mockups on the real screen/device, not on black Photoshop.
- **Need for Speed Unbound** — UI look developed by Territory Studio (EA/Criterion): bespoke UI/UX and HUD systems, icon shape and colour language on the map — VERIFIED ([Territory Studio NFS](https://territorystudio.com/project/need-for-speed/); [artist project page](https://adetheterrible.artstation.com/projects/Eax1vq) via search results). The lesson is *commissioned art direction with a named icon/colour language*, the opposite of stock gradients. (Details of the style itself: INFERRED from public summaries; I did not view the game.)
- **Gran Turismo 7 / Forza Horizon / art of rally:** I did not find a first-party GDC talk or art-director write-up with measurable values within the time box; I am not going to invent numbers for them. The verifiable, numbers-bearing racing-UI style reference I did read is the F1 token set in §2.2. (Marked INFERRED/UNVERIFIED gap.)

---

## 4. What makes an interface look machine-generated — and which tells are in 2-5 Racer

### 4.1 Published critique catalogues

**StrictThemes, "AI slop in UI: the tells, and how to check for them"** (checked 10 Dec 2026) — VERIFIED, [article](https://strictthemes.com/guides/ai-slop-ui-tells). Ten tells; nine can be machine-checked against a token spec:
1. Purple-to-pink gradient (indigo/violet/pink on heading/buttons/hero)
2. Emoji as icons
3. Cards inside cards (bordered box inside shadowed box; a "card" = ≥160×80 px with border/shadow + rounded corners)
4. Glowing coloured shadows (shadow colour with chroma > 0.04)
5. Everything fully round (pill buttons/badges; radius ≥ half the shorter side)
6. A new grey per element (captions, borders, body each their own grey)
7. Text sizes that nearly match (13, 14, 15, 16, 17 px on one screen)
8. Centered everything
9. Off-scale spacing (14, 18, 22 px ad hoc)
10. Low-contrast grey text

StrictThemes' recommended fix: constrain the agent with a short allowed list — "strict" theme reference uses **5 text sizes (12, 16, 24, 36, 56 px), 5 spacing steps (4, 8, 16, 32, 64 px), corners 0/2/4 px**, one grey for quiet text; the "after" page uses flat panels, line icons, left-aligned text, one accent. Their own caveat: the checker cannot judge centring or copy; "one tell alone proves nothing… The look comes from several at once, and from the sameness under them."

**zstvns/design-skills "AI Slop — The Generated-Design Tells"** — VERIFIED, [raw file](https://raw.githubusercontent.com/zstvns/design-skills/main/skills/design-principles/references/ai-slop.md). Adds: accent rail/left-border bar on every card ("the single most common generated-UI tell"); same medium `rounded-lg` on every card/button/input; identical centered single-column stacks; dot-before-the-eyebrow; three-up card grids for everything; purple-to-blue gradient; single acid accent on near-black; oversaturated purple palette; ten tints/shades per colour; "the costume face" (the face that literally is the category); mismatched mono bolted on for "technical" flavour; generic icon-pack glyphs; every-information-heavy text in ALL CAPS.

**Aggregator consensus (search snippets, secondary quality — labelled INFERRED):** tryemergelabs, codexdesign and StrictThemes all name purple gradients, three equal rounded cards, centred headlines, emoji in place of icons, and low-contrast grey captions as the recognisable cluster ([tryemergelabs](https://tryemergelabs.com/blog/reviewing-ai-generated-ui-for-slop), [codexdesign](https://codexdesign.io/guides/ai-ui-design-tells)).

### 4.2 Which tells appear in 2-5 Racer — with file:line evidence

I opened `title, help, settings, hud, countdown, pause, map, garage, dealer, customize, custom-flames, results, workbench` screenshots (listed in the manifest) and read every file in `csharp/src/Racer.Game/Ui/` plus `Render/NavDraw.cs`. Findings:

| # | Tell (catalogue) | Present? | Evidence |
|---|---|---|---|
| 1 | Purple/pink/sunset gradient | **YES — whole showroom sub-app** | `GameUi.Workshop.cs:57` five-stop gradient `Tar → rgb(56,39,97) → rgb(149,63,142) → rgb(246,99,113) → rgb(255,185,87)`; orange glow `:59`; 8-stripe synthwave sun `:64`; purple glow railings `:131-139`. Seen in garage/dealer/customize/workbench screenshots. |
| 1b | Two unrelated palettes (visual-language split) | **YES** | Menu/HUD tokens `Pane.cs:7-10` (Ink `#11131a`, Paper `#f3f0e6`, Hot `#ff5a1f`, Sun `#ffd23f`, Mute `#9ba1ae`); showroom tokens `Workshop.cs:9-11` + `Custom.cs:14-15` (Fuel `#ffc927`, Flare `#ff4c34`, Pit `#241d3b`, Violet `#a68ce7`, Tar `#110d21`, Ice `#69e6ff`, Alloy `#ccc6e2`, Glass). Two button widgets too: `Pane.Button` (radius 4, border 2, `Pane.cs:122-146`) vs `PitButton`/`Slab` (radius 8–19, left flare bar, `Workshop.cs:220-231`, `Workshop.cs:177`). |
| 2 | Emoji as icons | **NO emoji found** — the equivalent is mixed symbol-font glyphs | Non-ASCII glyphs in UI source are arrows and punctuation (`↑↓←→ · … ‹ › ● ✓`), no emoji (grep of `Ui/*.cs`). But arrows in keycaps render via OS font fallback because Silkscreen lacks them (`Text.cs:47-54`; `Screens.cs:234`), visible in `current-help.png` keycap "WASD / ↑↓←→". A fourth face, Menlo Bold, is hard-wired for world/map labels (`NavDraw.cs:10, 43, 67, 109`). |
| 3 | Nested cards / card for every group | **YES** | Every settings row is a `Panel` (radius 4, translucent fill, 1 px border) with 2 px gaps: `GameUi.Settings.cs:29-30, 36`; dialog panel `Screens.cs:79`; header bar + footer bar + floating plates on top of each other in showroom (`Workshop.cs:203-213`, `Showroom.cs:60-61`). Stats chip inside menu (`Screens.cs:215`). |
| 4 | Glowing coloured shadows | **PARTIAL** | Drop shadow under hero car `Screens.cs:170` (dark, bluish `#10121d` @ 0xb3, not chromatic glow — okay); orange glow around sunset in bay `Workshop.cs:59, 132`. No glowing buttons found (unlike web slop) — mark PARTIAL. |
| 5 | Everything rounded / pills | **YES** | Radii 4 (panels/buttons), 7–8 (badges, swatches, sliders, search, tabs), 18–19 (header "2/5" slab, money slab, category rail items clamped to 19) — `Pane.cs:79, 87, 92, 130`; `Workshop.cs:205, 212`; `Custom.cs:112, 131`; `Showroom.cs:41, 49, 86`; circular icon badges `Workshop.cs:233-279`; circular slider knob `Pane.cs:212`; pill toggles `Pane.cs:149-169`. |
| 6 | Many greys / tints per role | **YES** | At least 22 distinct hard-coded colours across `Pane.cs`, `Workshop.cs`, `Custom.cs`, `Settings.cs`, `Screens.cs:170,185,204,215`, `Settings.cs:77,145`, `Custom.cs:15,131` (Fuel, Flare, Pit, Violet, Tar, Paper, Ice, Alloy, Glass, Mute, Ink/Ink2/Ink3, Line, Good, Bad, info `#c6ccd8`, unit `#d5dae4`, slider track `#4b4f5a`, erase ink `#2a0606`…). Three near-identical off-whites: `#f3f0e6` (menu), `#fff6de` (showroom), `#ffffff` (map/arrow). |
| 7 | Text sizes that nearly match | **YES — 28 distinct size/face combos** | Measured in `Ui/*.cs` (fixed sizes): Body400 14/16; Body500 13/16; Body600 13/15/16/17/20; Body700 14/15/16/17/18.72/19/21; Disp800 17/20/24/31/34; Disp900 20/24/30/46; Pix 12/13/14 (plus variable-size helpers). Examples: 13 vs 14 vs 15 px body copy in one settings screen (`Settings.cs:24,34,43,145`), 16/17/18.72/19/21 in map/confirm (`Settings.cs:117-145`, `Custom.cs:177-182`). |
| 8 | Centered everything | **YES (dialogs + buttons + rail)** | Centred dialog panels `Screens.cs:74-80`; all buttons centre their label `Pane.cs:135, 139-140`; pause menu is a single centred button column `Screens.cs:261-276`; results centred `Screens.cs:286-297`; title menu stacked full-width but bottom-left; showroom "No cars found" centred `Showroom.cs:28-30`; custom confirm centred `Custom.cs:173-184`; shop-bar caption centred at `w/2+43` `Workshop.cs:210`. |
| 9 | Off-scale spacing | **YES** | No spacing tokens at all; ad hoc values: `Gl/Gr=16` (`Screens.cs:10`) vs panel padding 19 (`Screens.cs:76`) vs 15 (`Settings.cs:32,35`) vs 10/12/16/14 (`Pane.cs:151-152`, `Hud.cs:30,38`); 6/10/12 gaps in help (`Screens.cs:242`); settings rows 2 px apart (`Settings.cs:36`); title `bottomY = H-22` (`Screens.cs:212`). |
| 10 | Low-contrast grey text | **PARTIAL** | Body `Mute` is actually 6.4:1 on Ink2 (passes); but borders `Line = white@36/255` are **1.50:1** on Ink and **1.55:1** on Ink2 (fail WCAG 1.4.11 3:1 for component boundaries), and the disabled/alloy washes sit near thresholds (`Alloy.A(.62)` on Tar = 5.03:1, passes). The low-contrast failure is on **borders/state**, not body copy. See §7. |
| 11 | Accent rail / left-border bar on every item | **YES** | `Showroom.cs:41` fixed Flare slab behind the eyebrow of every car; `Custom.cs:112` Flare slab behind every breadcrumb; `Workshop.cs:227` 17 px Flare strip on every primary button; `Bench.cs:211` Flare left bar on selected row; `Custom.cs:143` Flare/Ice "owned" tick; `Workshop.cs:197` three-stripe livery decal repeated in every bar. |
| 12 | Dot-before-the-eyebrow / redundant micro-labels | **YES** | `Hud.cs:27,33` "FREE ROAM · 0/3 WINS" eyebrow above "$0"; `Custom.cs:110-115` "DEPARTMENT" eyebrow above "BODY SHOP"; `Custom.cs:154` "01 / 05" page label; `Showroom.cs:43` "01 / 1262  SHOWROOM" above car name; `Screens.cs:267` "FREE ROAM" above "PAUSED"; `Screens.cs:289` "HARBOR RUN · 1:23.40" above "1ST PLACE"; `Showroom.cs:81` "PAINT / FACTORY"; `Bench.cs:230-246` breadcrumb `" / "` and `" • "` strings, plus `"Ready / 0 kg / 0s labour"`. |
| 13 | Faux italic / skewed type | **YES, double-skewed on the logo** | Logo: matrix skew −9° (`Screens.cs:183`) plus glyph `SkewX = -0.25` passed as `skew` (`Screens.cs:185-186`; `Text.cs:41, 97`) plus offset "shadow" copy lowered 4 px; second −9° skew for the STREET plate (`Screens.cs:192`); every showroom title additionally skewed −0.17 rad (`Workshop.cs:190`) over a black offset copy (`Showroom.cs:45-46`, `Custom.cs:114-115`). Saira Extra Condensed Regular is not an italic; this is fake oblique. |
| 14 | Mismatched mono bolted on | **YES** | Silkscreen 12–14 px with 0.4–0.84 em tracking is the "technical" costume: `Hud.cs:29,33,39,44-47,67`; `Screens.cs:97,249`; `Showroom.cs:43,81`; `Custom.cs:154`; `Workshop.cs:210,217,228`; plus Menlo Bold in world (`NavDraw.cs:10,67`). Four families in one shipped game (Saira EC, Barlow SC, Silkscreen, Menlo) when the catalogue's remedy is "pick two fonts" (Wingless #3). |
| 15 | ALL-CAPS everything | **YES** | 25+ `ToUpperInvariant()` calls; help table descriptions are sentence case (`Screens.cs:250`) but every button, title, label, breadcrumb, status, unit is forced upper (`Pane.cs:134`, `Workshop.cs:191, 210, 228`, `Showroom.cs:39,47,67`, `Custom.cs:106,118,147`, `Hud.cs:27,33,37,46,93`). |
| 16 | Repeating 3-up grids / three-up icon rows | **PARTIAL** | Five-up category rail (`Custom.cs:122-151`) and five-tab bench bar (`Bench.cs:190`) are content-driven, not a slop 3-up; fine. |
| 17 | Single acid accent on near-black | **YES, doubled** | Orange `#ff5a1f` + yellow `#ffd23f` in menus (`Pane.cs:8,116-117`); yellow `#ffc927` + orange-red `#ff4c34` + cyan `#69e6ff` + violet in showroom (`Workshop.cs:9-11`, `Custom.cs:14`). No single reserved "hot-action" colour (Wingless #4). |

**Also measured (visual, from screenshots):**
- Title logo `2·5 RACER` renders the hyphen as a heavy middot-like mark between 2 and 5 and reads as a fraction/page count "2/5" at a glance; compounded by the shop-bar slab literally printing **"2/5"** as the app mark in every garage/dealer/customize/workbench header (`Workshop.cs:205-207`; visible in `current-garage.png`, `current-dealer.png`, `current-customize.png`, `current-workbench.png`). That makes the misreading explicit for the player. VERIFIED (code + images).
- Free-roam HUD (`current-hud.png`): speed "0 KM/H" and gear "1" sit in a 140×~64 px plate top-right at ~31 pt Disp800 (≈27.6 px at 720p); level/unit in 12/14 px Silkscreen. Board: HUD clock readout ~31 pt (27.6 px @720p) — above the 24 px WCAG large-text threshold; micro-labels at 12 pt (10.7 px @720p) are below both XAG PC minimum (12 px) and Steam Deck's 9 px glyph height once normalized? At 1440x900, 12 pt Silkscreen cap = 8.3 px; scaled to 720p = 7.4 px cap — **fails Steam Deck 9 px floor**. VERIFIED arithmetic from `Text.cs:27` cap data + `Hud.cs:33,39,46-47` + screenshot.
- Minimap in HUD is `ms = clamp(W*.14, 92, 162)` pt (`Hud.cs:57`) = **179–?** Wait at W=1440: 0.14×1440 = 201.6 clamped to 162 → 162 pt square (≈144 px at 1280x720) plus 8 padding; at W=1280: 0.14×1280 = 179 → clamp 162 still 162 pt. Inside it all places, rivals and target are plain filled circles distinguished only by colour (`NavDraw.cs:103-106, 119-124`: rivals `#ff6349`, places `p.Color`, target colored ring/dot); no shape or legend in the small map (`NavDraw.cs:82` `atlas: false`), violating colour-alone. VERIFIED.
- World markers and storefront signs use Menlo 11/14 pt (`NavDraw.cs:43,67`) and coloured rectangles (`:73-76`) — another type size below floors (11 pt Menlo cap ≈ 8 px < 9 px). VERIFIED.
- Category filter tabs and search field are 39 pt tall (`Showroom.cs:105,116`), under the 44 pt thumb-target figure; settings segments and buttons are 44–48 pt (`Pane.cs:151`, `Screens.cs:87`), pause HUD button 46×46 (`Hud.cs:50`), so targets are mixed rather than systematically sized. VERIFIED.
- Focus ring (`Pane.cs:107-112`): 3 px stroke, offset 3.5 px from control, `Sun` on panel = 11.6:1 — passes 2.4.13 and 1.4.11. VERIFIED (contrast computed).
- One more small-type floor check: settings descriptions are Body500 **13 pt** (`Settings.cs:24,34`) = cap 9.1 px; at 720p-normalised (if the window is 1280x720 the point sizes stay 13, so cap 9.1 px — just over the Deck 9 px floor, but only 2 lines below the XAG console-equivalent 17.3 px body). VERIFIED.

---

## 5. Font audit (fontTools 4.69.1 over the bundled TTFs)

Files in `csharp/src/Racer.Game/Assets/fonts/`; each family ships an OFL text file (`barlowsemicondensed_OFL.txt`, `sairaextracondensed_OFL.txt`, `silkscreen_OFL.txt`). All three are **SIL Open Font License 1.1** (embedding and commercial use permitted; Saira carries Reserved Font Name "Saira", Barlow "The Barlow Project Authors", Silkscreen "The Silkscreen Project Authors" — modification + redistribution requires renaming if you change the font itself) — VERIFIED from the bundled licence files and the `name` table (nameID 13/14 identical on all TTFs). Licences: Barlow — https://github.com/jpt/barlow ; Saira — https://github.com/Omnibus-Type/Saira ; Silkscreen — https://github.com/googlefonts/silkscreen (VERIFIED from copyright strings nameID 0).

| File | Family / style | Weight | UPM | Cap (em) | x-height (em) | x/cap | Digits 0–9 advances (units/1000 em) | Tabular by default? | `tnum` feature | `lnum/pnum/onum` | Missing probe glyphs |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `sairaextracondensed_SairaExtraCondensed-SemiBold.ttf` | Saira ExtraCondensed SemiBold | 600 | 1000 | 0.688 | 0.510 | 0.741 | 400, 255, 372, 356, 391, 372, 392, 345, 403, 392 | **No** (1 is 0.255 em vs 0 0.400 em) | **No** | none (no pnum/onum/tnum; has `zero`, `salt`, `case`, `sups`, `ordn`, `titl`) | has →←↑↓↔, ·•×−…–—’“°±‰‹›; lacks ✓ ● and box/triangle symbols ▸◂▶◀▲▼ ○■□◆△◢ ⌘⇧⌥⏎↵⌫ |
| `…-ExtraBold.ttf` | Saira ExtraCondensed ExtraBold | 800 | 1000 | 0.688 | 0.510 | 0.741 | 398, 277, 383, 367, 393, 383, 391, 358, 404, 391 | **No** (spread 0.127 em) | **No** | none | same as SemiBold |
| `…-Black.ttf` | Saira ExtraCondensed Black | 900 | 1000 | 0.688 | 0.510 | 0.741 | 396, 287, 386, 370, 393, 386, 389, 362, 402, 389 | **No** (spread 0.115 em) | **No** | none | same as SemiBold |
| `barlowsemicondensed_BarlowSemiCondensed-Regular.ttf` | Barlow Semi Condensed Regular | 400 | 1000 | 0.700 | 0.506 | 0.723 | 504, 303, 469, 462, 483, 461, 462, 419, 472, 461 | **No** | **Yes** | `pnum` (shapes) | lacks → ← ↑ ↓ ↔ ✓ ▸ ◂ ▶ ◀ ▲ ▼ ⏎ ⌘ ⇧ ⌥ ★ ● ○ ■ □ ◆ № △ ◢ ↵ ⌫ (all 4 cuts; has · • × − £ € … – — ’ “ ° ± ‰ ‹ ›) |
| `…-Medium.ttf` | Barlow Semi Condensed Medium | 500 | 1000 | 0.700 | 0.509 | 0.727 | 507, 309, 480, 471, 505, 471, 472, 431, 478, 463 | **No** | **Yes** | `pnum` | same |
| `…-SemiBold.ttf` | Barlow Semi Condensed SemiBold | 600 | 1000 | 0.700 | 0.511 | 0.730 | 509, 313, 488, 478, 522, 478, 479, 440, 484, 480 | **No** | **Yes** | `pnum` | same |
| `…-Bold.ttf` | Barlow Semi Condensed Bold | 700 | 1000 | 0.700 | 0.514 | 0.734 | 511, 319, 499, 487, 544, 488, 488, 451, 490, 482 | **No** (spread 0.225 em, "1" 37.6 % narrower than "4") | **Yes** | `pnum` | same |
| `silkscreen_Silkscreen-Regular.ttf` | Silkscreen Regular | 400 | 1000 | 0.700 | 0.500 | 0.714 | 750, 625, 750, 750, 750, 750, 750, 750, 750, 750 | Almost (only "1" is 0.625 em) | **No** | none | → ← ↑ ↓ ↔ − ✓ ▸ ◂ ▶ ◀ ▲ ▼ ⏎ ⌘ ⇧ ⌥ ★ ● ○ ■ □ ◆ № △ ◢ ↵ ⌫ |

Extra measurements:
- **Glyph coverage for in-game UI characters** (`usedchars.py` over `Ui/*.cs` + `NavDraw.cs`): characters actually used are `° · × • … ‹ › ← ↑ → ↓ ● ✓`. Among those, **Barlow lacks ← ↑ → ↓ ● ✓**; **Saira lacks ● ✓ only** (has all arrows and ‹ ›); **Silkscreen lacks ← ↑ → ↓, −, ● ✓**. (Full probe sets are in the table above; neither Saira nor Barlow has ✓/▶/●/○/■ etc., so icon-like symbols should be vector paths, not glyphs.) When any face misses a non-ASCII glyph, `Text.cs:47-54` calls `SKFontManager.Default.MatchCharacter` and draws that run with a **system font** at the same size (`RunFont`, `Text.cs:73-74`), so arrows in Silkscreen keycaps and in Barlow text render in an OS face with different weight, width and baseline — and `Text.Measure` measures the mixed runs, so widths are system-dependent. VERIFIED (code + `current-help.png` shows arrows that don't match the pixel letterforms).
- **Line heights (hhea):** Saira ExtraCondensed `(1135+439)/1000 = 1.574 em` (at 44 px → 69 px line box; this drives the "giant empty bars" feeling in title/pause/results headings via `Text.LineHeight`, `Text.cs:109-113`); Barlow Semi Condensed `1.200 em`; Silkscreen `1.280 em`. VERIFIED.
- **SkiaSharp capability check:** project references SkiaSharp **4.159.0** (`Racer.Game.csproj:18`). In that package `SKFont` exposes no OpenType feature setter (properties are BaselineSnap, Edging, EmbeddedBitmaps, Embolden, ForceAutoHinting, Hinting, LinearMetrics, Metrics, ScaleX, Size, SkewX, Spacing, Subpixel, Typeface; `SKTypeface` adds `GetTableData` and variation axes only). So Barlow's `tnum` **cannot be switched on through SKFont** as things stand; the practical route to steady digits is a fixed-cell numeral draw (see §6.3). VERIFIED against `~/.nuget/packages/skiasharp/4.159.0/lib/*/SkiaSharp.xml`.
- **Jitter quantified** (digit advance spread × size): Saira EC ExtraBold at 31 px (current HUD timer/speed face) has digit widths 8.6 px ("1") to 12.5 px ("8") — a **3.94 px spread**; at 44 px the spread is **5.59 px**. Barlow Bold at 31 px: 9.9–16.9 px, **6.98 px spread**; at 44 px **9.90 px**. Any left-aligned or self-sizing numeral changes width when a digit changes (e.g. `Hud.cs:29-30` sizes the top-left plate from `Text.Measure(time)` so the plate itself changes width as the clock ticks; `Hud.cs:38` pins plate width from the string, so "9"→"10" changes width). VERIFIED (computed from hmtx).
- **Size-vs-glyph-height at 1280x720** (cap = font px × cap/em, cap 0.688 for Saira, 0.700 for Barlow/Silkscreen):
  - Font 12 px → cap **8.3 px** (Saira) / **8.4 px** (Barlow, Silkscreen) — **below Steam Deck's 9 px floor**.
  - Font 13 px → cap 8.9 / 9.1 px — right at the Deck floor.
  - Font 18 px → cap 12.4 / 12.6 px, x-height 9.1–9.2 px — matches Deck's 12 px recommended *character* height and XAG console minimum body height (17.3 px at 720p, since ascender+descender body height for Barlow is 1.2 em × 18 = 21.6 px and for Saira 1.574 × 18 = 28.3 px).
  - Font 21.2 px Barlow → cap 14.8 px = 20 arc-min on a Deck at 30 cm (ISO 15008 recommended). VERIFIED arithmetic (`geom.py`).

---

## 6. Type pairing and scale recommendation for 1280x720

### 6.1 Verdict on the bundled fonts

The two condensed families already bundled are **good enough and in the right visual lineage** — Saira Extra Condensed for race-poster display and Barlow Semi Condensed for UI/body (same pairing the F1 style reference lands on with Barlow/Barlow Condensed, and matching Transport's x/cap ≈ 0.71–0.74). No new OFL family is required. The defects are usage, not the faces: three+ families, Silkscreen and Menlo as decorative clutter, faux skew, ALL CAPS everywhere, tracked-out 12 px micro-labels, proportional digits in live readouts. **Drop Silkscreen from the UI** (keep the file only if a non-text logo uses it; if used as text it must be ≥ 13 px and never for numbers or sentences) and **remove Menlo from `NavDraw.cs`** in favour of Barlow Semi Condensed 600 (world labels need a dark plate + 1 px outline; see Decisions).

If a replacement for display numerics is ever wanted, the only defensible addition later would be a family with **default tabular lining figures and a `tnum` set** in a similar condensed grotesque register (Barlow Condensed is the obvious sibling candidate and is OFL at https://github.com/jpt/barlow, same licence file as bundled Barlow) — but I did not run the same measurements on it, so I am **not** recommending adding it now. The bundled pair + fixed-cell numerals covers every need.

### 6.2 Two-family pairing (exact weights)

| Role | Family | Weights to use | Weights to delete/stop using | Why |
|---|---|---|---|---|
| Display (wordmark, screen titles, entity names, HUD numerals) | **Saira Extra Condensed** | **800 ExtraBold** (default display) and **900 Black** (wordmark/countdown only); 600 SemiBold only for dial/caption numerals | none needed to delete but stop using 3 faces at once for one title | Condensed, full arrow coverage, cap 0.688 em, x/cap 0.741 |
| UI/body (buttons, list rows, descriptions, settings, tags, world labels) | **Barlow Semi Condensed** | **400 Regular** (long paragraphs/notes), **500 Medium** (secondary text, input), **600 SemiBold** (list names, tabs, buttons, labels), **700 Bold** (emphasis/status/button-in-primary) | — | cap 0.700 em, x/cap 0.723–0.734, full punctuation, `tnum` present, clean true italics available if ever needed |
| Retired | Silkscreen, Menlo | — | **Remove from all UI/HUD/world text** | Missing arrows, no tnum, 4th face, 12 px cap 8.4 px below Deck floor |

### 6.3 Numerals rule (replaces `tnum` feature)

Because SkiaSharp 4.159 cannot enable OpenType features, add a `Text.Num` helper in `Text.cs`: for a digit string, compute `cell = max(Measure(d) for d in "0123456789")` at the face/size, draw each glyph centred (or right-aligned) in its cell, and measure the string as `cell × n` (punctuation such as `:` and `.` gets its natural advance). At Saira EC 800 32 px: cell = 0.404 × 32 = **12.93 px** per digit; the HUD timer `0:00.00` then has a constant width, the plate never changes width, and digits never jitter as the clock ticks. Use the same helper for every table of cash/times/positions and right-align columns.

### 6.4 Type scale at 1280x720 (18 px body → 1.25-ish steps; 8 sizes total)

| Token | Face / weight | Size px | Line-height px | Tracking | Case | Contrast | Use |
|---|---|---|---|---|---|---|---|
| `display-xl` | Saira EC 900 | 96 | 96 | −0.01 em | caps (wordmark only) | 16.3:1 (text) | `2-5 RACER` logo only, upright (no skew, no offset black copy — a single 2 px dark stroke if needed over art) |
| `display-l` | Saira EC 800 | 44 | 46 | 0.01 em | caps | ≥ 4.5:1 | Screen titles (GARAGE, DEALER, SETTINGS), race result "1ST PLACE" |
| `display-m` | Saira EC 800 | 30 | 32 | 0.02 em | caps | ≥ 4.5:1 | Entity/car names, dialog titles, HUD next-turn cue |
| `display-s` | Saira EC 800 | 22 | 24 | 0.02 em | caps | ≥ 4.5:1 | Card titles, section headers, menu button labels (22 px) |
| `readout-xl` | Saira EC 800, fixed cells | 48 | 46 | 0 | digits | ≥ 4.5:1 | HUD speed (cap 33 px), countdown uses 180 px variant, gear 24 px |
| `readout-m` | Saira EC 800, fixed cells | 32 | 32 | 0 | digits | ≥ 4.5:1 | Race timer, best time, position/place, gate n/N |
| `body` | Barlow SC 500 | 18 | 26 | 0 | sentence case | `text` 16.3:1 / `text2` 10.2:1 on bg | Descriptions, settings explanations, help table text, row names at 600 |
| `label` | Barlow SC 600 | 15 | 20 | 0.02 em | sentence case; caps only for 1–2 word field labels | ≥ 4.5:1 | Secondary rows, units, tags, breadcrumbs |
| `micro` (floor) | Barlow SC 700 | 13 | 16 | 0.06 em | caps allowed only for 1-word field labels (e.g. KM/H, SPEED) | ≥ 4.5:1, never muted grey below 4.5:1 | Smallest text anywhere in the product; not for sentences, not for numbers that change (use 15 px fixed cells) |

Rationale for these precise sizes: body 18 px gives cap 12.6 px (Deck recommended 12 px character height, XAG console-equivalent body 21.6 px at 720p, ISO 15008 17′ at 30 cm); `label` 15 px gives cap 10.5 px (above Deck floor, reads as secondary); `micro` 13 px is the hard floor (cap 9.1 px = Valve 9 px minimum, nothing below). Everything sentence-case by default via Barlow 500/600; caps reserved for titles and 1–2 word labels, satisfying XAG 101's case/one-two-word exemption and fixing the 25+ `ToUpperInvariant()` calls. Max 3 treatments of one thing: a row is `body/600 name` + `label/500 meta` + one trailing value — no eyebrow + title + subtitle + slash meta stack.

---

## 7. Contrast audit (computed with `contrast.py`, WCAG 2.x relative luminance)

### 7.1 Current palette — menu/system tokens (`Pane.cs:7-10`) and HUD plates (`GameUi.Hud.cs:11`)

| Pair | Ratio | Verdict |
|---|---|---|
| Paper `#f3f0e6` on Ink `#11131a` | **16.27:1** | PASS 4.5 |
| Paper on Ink2 `#1b1e28` | 14.58:1 | PASS |
| Paper on PanelFill `rgba(27,30,40,.90)` over Ink | 14.75:1 | PASS |
| Paper on BtnFill `rgba(27,30,40,.86)` over Ink / over bright road (190 grey) | 14.88 / **10.90:1** | PASS (worst-case scene) |
| Mute `#9ba1ae` on Ink / Ink2 / Panel over Ink / Panel over bright 190 | 7.16 / 6.42 / 6.49 / **5.23:1** | PASS |
| Body400 info `#c6ccd8` on Ink2 (`Settings.cs:145`) | 10.32:1 | PASS |
| Sun `#ffd23f` on Ink / Panel over Ink | 12.85 / 11.64:1 | PASS |
| Hot `#ff5a1f` on Ink | 5.95:1 | PASS |
| GoInk `#16110c` on Hot (FREE ROAM/primary, `Pane.cs:116`) | **6.01:1** | PASS |
| SunnyInk `#141724` on Sun (E-ENTER / primary, `Pane.cs:117`) | 12.35:1 | PASS |
| Paper on Hot | **2.73:1** | FAIL for text (do not put Paper text on orange) |
| Good `#46d98a` on Ink / Bad `#ff5a5a` on Ink / Bad on Ink2 | 10.21 / 6.06 / 5.43:1 | PASS |
| Focus ring Sun on PanelFill/Ink | 11.64:1 | PASS (≥ 3:1 non-text) |
| **`Col.Line = white@36/255` border on Ink / Ink2** | **1.50:1 / 1.55:1** | **FAIL WCAG 1.4.11 (needs 3:1 for control boundaries)** — every button/panel outline is effectively invisible to low-vision users (seen on title/pause/help screenshots: borders barely read) |
| **Slider track `#4b4f5a` on Ink (`Pane.cs:210`)** | **2.27:1** | **FAIL 1.4.11** — unfilled track is not visibly distinguishable |
| Mute on Paper | 2.27:1 | FAIL (don't pair) |
| Dark on Paper (toast/chip-on) | 15.73:1 | PASS |
| Paper on HudBg `rgba(13,15,21,.72)` over bright roof 200 / asphalt `#4a4d66` / cream wall 235 | 8.69 / 14.19 / **7.86:1** | PASS worst case |
| Paper on HudCard `rgba(16,22,34,.93)` over cream 235 | 13.64:1 | PASS |
| HUD unit `#d5dae4` on HudBg over roof 200 | 7.07:1 | PASS |
| Sun on HudBg over cream 235 | 6.21:1 | PASS |

### 7.2 Current palette — showroom/customize tokens (`Workshop.cs:9-11`, `Custom.cs:14-15`)

| Pair | Ratio | Verdict |
|---|---|---|
| Showroom Paper `#fff6de` on Tar `#110d21` | 17.66:1 | PASS |
| Violet `#a68ce7` on Pit `#241d3b` / Tar / Ink2 | 5.73 / 6.82 / 5.96:1 | PASS |
| Paper on Pit | 14.83:1 | PASS |
| Tar on Fuel `#ffc927` (selected tab/rail) | 12.36:1 | PASS |
| Fuel on Tar | 12.36:1 | PASS |
| Tar on Flare `#ff4c34` | 5.74:1 | PASS |
| **Paper on Flare** (eyebrow slabs `Showroom.cs:41`, `Custom.cs:112`, `Workshop.cs:197`) | **3.08:1** | FAIL for normal text (passes only 3:1 large) — and it is used at 13–16 px |
| Alloy `#ccc6e2` on Tar | 11.55:1 | PASS |
| Alloy @62 % on Tar (disabled slab labels `Workshop.cs:229`) | 5.03:1 | PASS 4.5 / 3 |
| Ice `#69e6ff` on Tar | 13.02:1 | PASS |
| **Ice on Fuel** (status text colour when fitted, `Custom.cs:118` + `Hud.cs` uses no ice) | **1.05:1** | **FAIL — invisible**; `Custom.cs:118` chooses `Ice` for fitted status and `Fuel` for price on a Tar slab, so Ice sits on Tar (pass); but if that token ever lands on a Fuel slab it is 1.05:1. Keep Ice off Fuel. |
| **Violet on Fuel** | **1.81:1** | FAIL — don't place Violet text on selected Fuel rail |
| **Violet @50 % rail line on Tar** (`Workshop.cs:204`, `Custom.cs:121`, `Showroom.cs:61`) | **2.56:1** | FAIL 1.4.11 for a 2 px divider/state line |
| Paper on Ink (cross-language jump) | 17.22:1 | PASS |

### 7.3 One proposed unified palette (if the rewrite consolidates the two languages)

Keep the menu palette's identity (warm paper on near-black, one orange Hot, one gold Sun) and fold the showroom in; replace translucent borders with a visible line and drop the second accent set (Violet/Ice/Fuel/Flare). Computed values:

| Token | Hex | Role |
|---|---|---|
| `bg` | `#101218` | app/scene veil base |
| `panel` | `#191c25` | solid card/bar surface (no alpha needed, or alpha .96 min) |
| `line` | `#2d3240` | 1 px hairline dividers only (decorative, 1.33:1); **control borders need `#60677a` (3.01:1 on panel) or lighter** |
| `text` | `#f2efe6` | primary |
| `text2` | `#b9bfcc` | secondary / meta / units |
| `accent` | `#ff5a1f` | ONE hot-action colour; only for primary action fill and tiny state marks |
| `gold` | `#ffd23f` | achievement/best/win emphasis (Sun) |
| `good` / `bad` | `#46d98a` / `#ff6b5e` | success / destructive |

| Pair | Ratio | Verdict |
|---|---|---|
| `text` on `bg` / on `panel` | **16.28 / 14.80:1** | PASS |
| `text2` on `bg` / on `panel` | **10.15 / 9.23:1** | PASS (secondary text no longer near threshold) |
| `gold` on `bg` / on `panel` | 12.96 / 11.78:1 | PASS |
| `accent` on `bg` | 6.00:1 | PASS |
| `bg` on `accent` (primary button label) | 6.00:1 | PASS |
| `bg` on `gold` (E-ENTER pill, READY state) | 12.96:1 | PASS |
| `bg` on `good` | 10.30:1 | PASS |
| `good` on `panel` / `bad` on `panel` | 9.36 / 6.09:1 | PASS |
| `text2` on `accent` | 1.69:1 | FAIL — never put secondary text on accent; primary button carries only `bg` label |
| `line` `#2d3240` on `panel` | 1.33:1 | Decorative divider only. For an interactive control boundary (button outline) use **`#60677a` on `#191c25` = 3.01:1** (`#5a6072` = 2.72:1 fails); a flat button fill `#2a2f3d` on panel is **1.27:1** — not enough to identify the control, so pair fill with a ≥3:1 boundary or a much lighter fill. `#6b7182` on panel = 3.49:1 (works as disabled label ≥3:1 and as slider track); `#6b7182` on `bg #101218` = 3.84:1. |

Pragmatic variant if the team keeps `Col.Hot/Sun/Paper/Ink`: raise `Col.Line` from white@36 (1.50:1 on Ink / 1.55:1 on Ink2) to **white@100/255 = 3.66:1 on Ink2** (white@110 = 4.15:1) for interactive borders, raise the slider track `#4b4f5a` (2.27:1) to **`#6b7182` = 3.49:1 on panel**, and keep Paper text off Hot/Flare (use `#16110c` on Hot = 6.01:1, already `Pane.Go`). These replacement ratios were computed with `contrast.py` (§7.3 run; raw numbers in scratch `contrast-out.txt` "Replacement candidates").

---

## 8. Images delivered

- `research/ui-overhaul/images/standards/current-*.png` — 16 copies of the current-build screenshots (source `…/scratchpad/before/*.png`, 2880×1800 px, validated with PIL, ≥ 640 px wide).
- `sheet-current-screens.jpg` — 3 columns × 640 px tiles, labelled, 15 screens (3 cols × 5 rows, 1960×2230 px).
- `manifest.json` — file, source URL, page URL, game, screen type per image.

---

## Decisions for 2-5 Racer (all numbers at 1280x720 points)

1. **Kill the second visual language and the synthwave bay.** Delete `Workshop.cs:57-146` gradient/sun/skyline/rail-light palette and the `Workshop/Pit/Violet/Ice/Alloy/Fuel/Flare` token set; every screen draws on the menu shell (`Ink #11131a` / `Panel #191c25` over the dimmed city, one accent `#ff5a1f` for the single primary action, `#ffd23f` for win/best/gold cues, paper `#f2efe6` text). Evidence: Wingless #4 (one hot-action colour), StrictThemes tells 1/6/17, Horizon Chase's single environment-derived system. Keep the 3/4-view car render, drop the sunset.
2. **Two families only, exact weights.** Saira Extra Condensed **800** (and **900** for wordmark/countdown) for display + HUD numerals; Barlow Semi Condensed **500/600/700** (400 for paragraphs) for all UI/body/world labels. Retire Silkscreen and Menlo from every UI/HUD/world string (`NavDraw.cs:10` → Barlow 600). Evidence: Wingless #3 ("pick two fonts"), F1 measured pair Barlow/Barlow Condensed, missing-arrow audit §5.
3. **Type scale exactly these sizes at 720p:** 13 (floor labels, 1–2 words only), 15 (meta/units), 18 (body/rows/buttons), 22 (section/button-large), 30 (dialog/entity title), 32 (readout-m), 44 (screen title), 46–48 (readout-xl, wordmark 96). Nothing below 13 px; no 12/14/16/17/19/21 mixes. Body 18 px = cap 12.6 px (Steam Deck recommended 12 px glyph height; XAG console-equivalent 21.6 px body height). Evidence: §1.1, §1.5, §2.3, §5.
4. **Make every changing number tabular in code.** Add `Text.Num` fixed-cell digit drawing (cell = max advance of 0–9: **12.93 px** at Saira 800 32 px; **19.39 px** at 48 px); use it for HUD speed/timer/position/gate, results, cash, dealer prices. Remove self-sizing numeric plates (`Hud.cs:29-30, 38`). Evidence: digit spread 3.94 px at 31 px (Saira) and 6.98 px (Barlow 700), SkiaSharp 4.159 has no `tnum` switch (§5), F1 tokens "tabular figures".
5. **HUD hierarchy: one dominant speed + one dominant race line, top corners edge-anchored with 16 px margin, plates solid.** Speed at **48 px Saira 800** (cap 33 px) top-right with 15 px `KM/H` unit under/right; race timer **32 px fixed-cell** top-left with 15 px context line (event name + position `P2/3`); next-gate cue as a single centred 30 px line `3/7 · RIGHT · 102 m` at y = 16–56 with a 48 px arrow glyph before the distance. Delete the `FREE ROAM · 0/3 WINS` eyebrow (redundant with the stat rows). Evidence: ISO 15008/HUD glance ≤ 2 s, Horizon Chase left/right grouping, current speed 27.6 px @720p too small.
6. **Minimap: 180 × 180 px fixed** (not `clamp(W*.14)` at `Hud.cs:57`), 3 px dark frame, player as white **triangle/arrow** (shape), rivals as **squares**, target/gate as a **ring with a dot**, races as numbered badges; no reliance on colour alone (`NavDraw.cs:103-124`). Show the GPS route as a 5 px line and the next gate numbered. Evidence: WCAG 1.4.1 / XAG 102 "don't rely on color alone", GAG Basic.
7. **Minimap and world markers use shape + one glyph, not 3rd/4th fonts.** World storefront signs: Barlow 600 15 px caps in a solid `#101622` plate with 2 px coloured underline (not 11 px Menlo, `NavDraw.cs:67`); direction arrows ≤ 12 px on labels from Saira's own arrow set (it has ← ↑ → ↓; Barlow does not — or draw 2 px vector arrows).
8. **All contrast gates enforced on the unified palette:** text ≥ **4.5:1** on solid or alpha ≥ 0.96 plates (measured worst case), UI control borders/state fills ≥ **3:1** (fix `Col.Line` 1.50:1 → e.g. `#60677a` = 3.01:1 on panel, or white@100/255 on Ink2 = 3.66:1; fix slider track 2.27:1 → `#6b7182` = 3.49:1), disabled text ≥ 3:1. Never Paper on Hot/Flare (2.73/3.08:1) and never Ice/Violet on Fuel (1.05/1.81:1). Evidence: XAG 102, WCAG 1.4.3/1.4.11, §7 computations.
9. **Spacing scale 4 / 8 / 16 / 32 / 64 px only** (StrictThemes remedy): 16 px screen margin (`Gl=Gr=16` already), 8 px between rows in a group, 24–32 px between groups, 16 px panel padding, panel radius **4 px** max (buttons 4, swatches 4, rails 8 at most; no 18–19 px slabs, no pill shapes, no circular badges for lettered categories). Evidence: StrictThemes tell #9 + short-scale tokens, zstvns "rounded-lg everywhere", §4.2 tell 5/9.
10. **One button component, one look per intent.** Primary = flat `#ff5a1f` fill, 4 px radius, dark `#16110c` label (6.01:1), height 48 px; secondary = transparent fill with 1.5–2 px border ≥ 3:1 contrast, paper label; destructive = text/border `#ff6b5e` (6.1:1). Delete the `Slab`/`PitButton` system, the left Flare strip on every button (`Workshop.cs:227`), and the 3-colour stripes decal repeated in every bar (`Workshop.cs:197`). Evidence: Wingless #4, zstvns accent-rail tell, §4.2 tells 11/5.
11. **Remove every faux italic and offset black duplicate.** No `SKMatrix.CreateSkew(-9°)` on the logo (`Screens.cs:183,192`), no glyph `SkewX=-0.25`, no `SpeedText` `Skew(-.17f)` (`Workshop.cs:190`), no 4 px offset shadow copy (`Screens.cs:185`, `Showroom.cs:45-46`, `Custom.cs:114-115`). Render the wordmark once in Saira 900, upright, with a hyphen that reads as a hyphen (not a centred dot / "2/5"), and never print "2/5" as the app mark (`Workshop.cs:206`). Evidence: brief defect list + screenshots; the fake oblique is visible on every showroom screenshot.
12. **Copy discipline: no slash/dot breadcrumb stacks, max 2 text tiers per row.** Replace `01 / 1262  SHOWROOM`, `PAINT / FACTORY`, `01 / 05`, `Left door / 2 attached`, `Ready / 0 kg / 0s labour`, `Header / Sub` (25+ slash strings in `Showroom.cs:43,47,81`, `Custom.cs:91,100,154`, `Bench.cs:230-246`, `Screens.cs:222,289,292`, `Hud.cs:79,81,92`) with one label + one value separated by space, or a real table column. Sentence case for all sentences (XAG 101 case rule); ALL CAPS only for the ≤ 2-word labels/titles. Evidence: §4.2 tells 12/15, F1 measured label scale.
13. **Dialogs left-aligned, max width 420–480 px, content top-aligned, one primary action at the bottom.** Stop centring body text and every button (`Screens.cs:74-80, 261-276, 286-297`); a dialog is: 30 px title, one 18 px/500 explanation, optional 15 px meta, primary button full width, secondary text button beneath. Evidence: XAG 101 alignment rule, StrictThemes tell #8, Wingless grouping.
14. **Sizing floors for controls and text:** minimum hit target 44 × 44 px for any thumb/touch-relevant control (fix 39 px filter tabs and search field, `Showroom.cs:105,116`), 48 px default button height, 24 px minimum for keyboard-only small controls (WCAG 2.5.8); focus ring keep 3 px at 3.5 px offset (`Pane.cs:107-112`, 11.6:1 passes 2.4.13); body text floor 18 px, absolute text floor 13 px; add a **Text size** setting (100 / 125 / 150 %) that grows type only, and a **High contrast** toggle (text ≥ 7:1 per XAG 102). Evidence: XAG 101/102, WCAG 2.5.5/2.5.8, Steam Deck "recommend configurable text size", Apple HIG 44 pt.
15. **What NOT to copy:** the F1/Formula1 proprietary typeface, logos, liveries and 98 px gear numeral; NFS Unbound's sticker-bomb/graffiti maximalism (no named talk or measurements, and it fights a 3-car top-down readability problem); synthwave sunset/sun/grid (the thing being removed); 44–64 px pill/radius fashion; three-font "title + body + mono" costume; translucent 1 px bordered glass cards everywhere. Use the *measured* craft from these sources — restraint, tabular digits, one accent, state = colour + word/shape — not their surface decorations. (INFERRED judgement, grounded in the cited critiques.)

---

### Reproducibility (scratch, not deliverables)

Scripts and raw outputs live in `scratch/standards/`: `fonts.py` → `fonts-out.txt`, `usedchars.py`, `geom.py`, `contrast.py` → `contrast-out.txt`, `images.py`. Python venv `.venv` there holds fontTools 4.69.1 + Pillow 13.0.0.

## Corrections after review

The parent task recomputed the font metrics (cap height, x-height, digit spread, `tnum`, arrows) and the main contrast
failures on 2026-12-21, and read XAG 101, XAG 102 and the Steam Deck review page at their sources. Those figures
match. Points to read differently:

- "Ice on Fuel, 1.05:1, FAIL" (section 7.2 and decision 8) is not a defect in the current build. `GameUi.Custom.cs:118`
  draws either colour on a dark slab, never one on the other.
- Decision 1 keeps two accents (orange and yellow). That is a design proposal, not a finding, and it conflicts with
  the report's own "one hot-action colour" evidence.
- Decision 5 puts speed top-right; `repos.md` found bottom-right more common. The screenshot survey should settle it.
