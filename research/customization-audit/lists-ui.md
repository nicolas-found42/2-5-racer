# Awesome-list scout — UI/UX, game UI, car configurators, accessibility, design systems (slug: `lists-ui`)

Research date: 2026-12-20. Sub-agent: `lists-ui` (research only; no code/build/test/git changes).

Scope: scout awesome lists for UI/UX design, game UI, automotive/configurator UX, accessibility and visual design
systems (11 lists opened); pull concrete presentation/interaction patterns for a Midnight-Club-3-style customization
screen (option rails, category hierarchy, preview framing, owned/installed/locked feedback, confirmation,
responsive layout at 800x520 and larger, car/part readability); rank the lists with URL, licence, source paths
actually opened, and polish criteria to borrow. Every claim below cites a URL or a repo path + line that I opened in
this session. Items I could not verify are marked **[unverified]**.

Prior work read to avoid repetition: `research/customization-v3/lists-ui.md` (lines 1-80 only — it covered
awesome-dear-imgui, design-systems/vehicle-data lists and MC3/NFS/Juiced/Forza screen captures), and
`research/customization-v3/ref-mc3.md` (§3.1–3.5, §5.1–5.5, §7). This report adds presentation/interaction criteria
from game-UI, UX, accessibility and design-system lists and maps them to the **current** implementation.

How sources were opened: raw READMEs fetched with `curl` from `raw.githubusercontent.com` into
`/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-lists-ui/`; stars/licence/branch via the
unauthenticated GitHub REST API on 2026-12-20; primary docs via raw HTML or raw `.mdx` from GitHub. The repo UI files
were read directly from `/Users/nicolas/Documents/github/2-5-racer/`. No app was built or run and no screenshot was
inspected this session, so all layout/contrast notes below are static checks of the code.

---

## 1. Lists scouted and ranked

Ranked by direct usefulness to this customization-screen polish pass (not by stars). "Opened" lists the parts of the
README/source I actually read.

| Rank | List | URL | Stars / last push | Licence (API) | Opened / key entries | Polish criteria to borrow |
|---|---|---|---|---|---|---|
| 1 | Roobyx/awesome-game-design | https://github.com/Roobyx/awesome-game-design | 741 / 2026-12-04 | CC-BY-4.0 | README `master`; **Player Psychology and UX** (README L135–139): Celia Hodent / The Gamer's Brain, Quantic Foundry Gamer Motivation Model, Game UI Database; **Accessibility** (L145–149): Game Accessibility Guidelines, Can I Play That?, AbleGamers | Mid-critique: game-specific legibility, player cognitive load, accessibility checklist; points straight to the GAG full list I mined in §2 |
| 2 | dawdle-deer/awesome-learn-gamedev | https://github.com/dawdle-deer/awesome-learn-gamedev | 3,658 / 2026-12-19 | CC0-1.0 | README `main`; **UI/UX** (L683–700): WE CAN FIX IT IN UI, Game UI Database, Laws of UX, Daily UI; **Reference** (L701–728): Destiny UX/UI documentation, Game Docs, Hit the Road GDD | Dense-inventory patterns from a shipped AAA UI (Destiny): unique item icons, cursor navigation, contextual detail area, sofa-legible HUD |
| 3 | FronkonGames/Awesome-Gamedev | https://github.com/FronkonGames/Awesome-Gamedev | 717 / 2026-06-18 | MIT | README `main`; grep hits in the Art/Design link tables (L28–L113): game-UI essays ("6 examples of UI design…" L46, "Game UX style guide" L60, Gutenberg diagram L44, optical effects in UIs L50, "Game UI: how to develop a visual style" L75, typography in games L63, "Game UI design" L104) | Reading list for visual hierarchy/optical alignment; **linked articles not opened** in this session |
| 4 | alexpate/awesome-design-systems | https://github.com/alexpate/awesome-design-systems | 26,593 / 2026-11-13 | Unlicense | README `master`: `### Tags` legend (`Components / Voice & Tone / Designers Kit / Source code`); system table incl. **Porsche Design System**, IBM Carbon, Shopify Polaris, GOV.UK, GitHub Primer rows; `### Notes` licence caveat | State/feedback components (status indicators, disabled/prerequisite states, dialogs, notifications, empty states) and a real automotive-flavoured system (Porsche) |
| 5 | thirstyeeggplant/awesome-ui | https://github.com/thirstyeeggplant/awesome-ui | 276 / 2026-11-26 | MIT | README `master`: Layout/Principles & Responsive (L452–485), Components & Design Systems (L486–531), Usability (L536–544), Accessibility (L545–557: WCAG 2.2 Quick Ref, A11Y Project, Inclusive Components), Checklist (L796–845) | Checklist-style audit steps (hierarchy/font/colour, feedback, completed actions, micro-interactions); links to design systems |
| 6 | brunopulis/awesome-a11y | https://github.com/brunopulis/awesome-a11y | 2,022 / 2026-12-09 | CC0-1.0 | README `main`: W3C Specification (L54–63: WCAG 2.2, WAI-ARIA), Guides (L74–104), **Colors and contrast** (L633–645: Who Can use, Color Oracle, contrast checkers), Validators (L646–658) | Concrete accessibility thresholds/checklists; **do not rely on colour alone**, contrast/focus/target-size checks |
| 7 | goabstract/Awesome-Design-Tools | https://github.com/goabstract/Awesome-Design-Tools | 42,276 / 2024-07-28 | MIT | README `master`: **Accessibility Tools** (L94–130: Colorable, Contrast Checker, Color Oracle/Sim Daltonism colour-blindness simulators, Leonardo), Design Inspiration (L347–393), Design System Tools (L394) | Tooling for audit artefacts: contrast matrix, colour-blindness simulation, palette builder (stale since 2024) |
| 8 | bradtraversy/design-resources-for-developers | https://github.com/bradtraversy/design-resources-for-developers | 67,625 / 2026-11-26 | MIT | README `master`: section headings only (UI Graphics L60, Colors L176, UI Components & Kits L850, Design Systems & Style Guides L1155, Design Inspiration L1354); entries **not** individually mined | Broad resource index; low unique signal for this task |
| 9 | brandonhimpfen/awesome-ux | https://github.com/brandonhimpfen/awesome-ux | 11 / 2026-12-07 | none detected | README `main` (full, small): Foundations (Laws of UX, NN/g 10 heuristics), Design Systems (Apple HIG, Material, Polaris), Resources (UI Patterns, UX Archive, Mobbin) | Good pointer list (UI Patterns, NN/g heuristics); tiny and unlicensed |
| 10 | uxreview/awesome-ux | https://github.com/uxreview/awesome-ux | 30 / 2024-07-04 | none detected | README `master` (full, small): Basics, Tools, Research/Patterns (Pageflows, UX Archive, pttrns) | Stale and unlicensed; pointer-only |
| 11 | Nathan-Bernardo/awesome-autonomous-cars | https://github.com/Nathan-Bernardo/awesome-autonomous-cars | 1 / 2021-09-22 | none detected | README `main`: **UX/UI Design** section (L53–58): NN/g Tesla touchscreen case study, NHTSA *Human Factors Design Guidance for Driver-Vehicle Interfaces* | Weak/outdated list; only a pointer to automotive HMI guidance (**neither linked doc opened** — [unverified]) |

Search for a canonical `awesome-game-ui` repo returned no dedicated list; the game-UI material sits inside the game-design
and gamedev-learning lists above.

Primary sources opened *through* these lists (details in §2):

- **Game Accessibility Guidelines — Full list**: https://gameaccessibilityguidelines.com/full-list/ (linked from
  the Accessibility section of awesome-game-design and other lists). Comprehensive Basic/Intermediate/Advanced
  checklist by impairment.
- **Laws of UX**: https://lawsofux.com/ and the **Hick's Law** article https://lawsofux.com/hicks-law/ (linked from
  awesome-learn-gamedev, awesome-ui, awesome-ux). Detailed content read for Hick; index one-line definitions read for
  Fitts, Von Restorff, Serial Position, Choice Overload, Doherty Threshold, Law of Common Region/Proximity/Similarity,
  Miller ([fitts-law URL 404'd, so only the index definition is cited](https://lawsofux.com/)).
- **W3C WCAG 2.2 Understanding docs** (WCAG 2.2 is linked in awesome-a11y's W3C Specification section; the
  Understanding pages were reached directly from w3.org): Target Size (Minimum) 2.5.8
  https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html; Contrast (Minimum) 1.4.3
  https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html; Use of Color 1.4.1
  https://www.w3.org/WAI/WCAG22/Understanding/use-of-color.html; Non-text Contrast 1.4.11
  https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html; Reflow 1.4.10
  https://www.w3.org/WAI/WCAG22/Understanding/reflow.html; Focus Appearance 2.4.13
  https://www.w3.org/WAI/WCAG22/Understanding/focus-appearance.html; Pointer Cancellation 2.5.2
  https://www.w3.org/WAI/WCAG22/Understanding/pointer-cancellation.html; Dragging Movements 2.5.7
  https://www.w3.org/WAI/WCAG22/Understanding/dragging-movements.html.
  Note: these are web success criteria; treat them as borrowed, measurable thresholds for a canvas game UI, not as a
  compliance claim.
- **IBM Carbon Design System pattern source** (listed in the awesome-design-systems table; raw `.mdx` from
  `carbon-design-system/carbon-website@main/src/pages/patterns/…`): `status-indicator-pattern/index.mdx`,
  `disabled-states/index.mdx`, `dialog-pattern/index.mdx`, `notification-pattern/index.mdx`,
  `empty-states-pattern/index.mdx`. Page URLs follow `https://carbondesignsystem.com/patterns/...` (current live
  slug is `status-indicator-pattern`; several old `*-pattern/` URLs 404'd, hence raw source citations).
- **Porsche Design System** (listed in awesome-design-systems): https://designsystem.porsche.com/v4/ — landing page only
  ("WCAG compliant components", "fully responsive and adaptable", components/tokens/patterns/templates). No deeper
  pattern page opened; automotive relevance is brand positioning, not a specific widget **[limited verification]**.
- **Destiny UX/UI documentation** by David Candland: https://www.cand.land/destiny (linked from awesome-learn-gamedev).
  Read "Extensive player inventory, with unique icons for most items, created through automation"; thumbstick cursor
  for dense inventories; contextual details displayed without a dedicated area; HUD "legible from a sofa, while keeping
  the view open".
- Search-surfaced (supplementary, **not from the awesome lists**, used only where they agree with primary sources):
  Smashing Magazine, "Designing A Perfect Responsive Configurator" (Vitaly Friedman, 2018-02-19)
  https://www.smashingmagazine.com/2018/02/designing-a-perfect-responsive-configurator/; Paxl blog, "Configurator UX"
  (2026-11-27) https://paxl.co/blog/product-configurator-ux — commercial blog, **low authority**, patterns marked
  as corroboration only.

Repo files examined for grounding (all under `/Users/nicolas/Documents/github/2-5-racer/`):

- [GameUi.Custom.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs) — full file (L1–280)
- [GameUi.Workshop.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs) — L1–120, L175–281
- [GameUi.Turntable.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Turntable.cs) — L1–84
- [GameUi.Bench.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs) — L1–280
- [Pane.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Pane.cs) — L1–120
- [Text.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Text.cs) — `Fit` L130–135, `Wrap` L138–148
- [Window.cs](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/Window.cs) — L38–40 (default 1280x800, minimum 800x520)
- Prior research: `research/customization-v3/ref-mc3.md` (§3.1–3.5, §5.1–5.5, §7), `research/customization-v3/iso-mc3-ui.md` (L1–50 only).

---

## 2. Concrete presentation and interaction patterns

### 2.1 Category hierarchy, breadcrumb, and position counter

1. **MC3 uses a 3-level hierarchy with an accumulating breadcrumb and a centred banner showing the sub-category
   name plus an `n OF N` counter whenever the list has more than one item** (ref-mc3 §3.1 wireframe, §5.1–5.2;
   e.g. `BODY SHOP \ BODY UPGRADES \ SPOILERS`, `9 OF 20`). The current screen already matches the hierarchy:
   `ShopLevel { Department, Category, Option }` ([GameUi.Custom.cs:9](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:9)),
   `path` = `dept / cat.Name` ([GameUi.Custom.cs:91](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:91)),
   breadcrumb slab at L110–113, position label `nn / nn` at L154.
2. **Breadcrumb use of colour is below the contrast threshold it borrows.** The breadcrumb text is `Paper` on `Flare`
   (slab fill `Flare`, label colour `Paper`, [GameUi.Custom.cs:112–113](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:112)),
   with palette values `Paper = (255,246,222)`, `Flare = (255,76,52)`
   ([GameUi.Workshop.cs:9–10](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:9)).
   Computed WCAG contrast: **Paper on Flare = 3.08:1**, below 4.5:1 for text under 24 px (breadcrumb is 16 px
   `Body700`); WCAG 1.4.3 requires 4.5:1 normal / 3:1 large (≥24 px or ≥18.66 px bold) — *Contrast Minimum* page
   opened. `Tar` on `Flare` = 5.74:1 and would pass. Other checked pairs pass: Paper/Tar 17.66, Tar/Fuel 12.36,
   Paper/Pit 14.83, Ice/Tar 13.02, Fuel/Tar 12.36, Alloy/Tar 11.55, Violet/Pit 5.73.
3. **Hick's Law and Choice Overload** (Laws of UX: Hick's page: "The time it takes to make a decision increases with
   the number and complexity of choices"; takeaways: minimise choices when response time matters, break complex tasks
   into smaller steps, highlight recommended options, don't over-abstract). The existing 3-level
   department→category→option split + one 5-slot rail per level is the right shape; keep it. Do not flatten categories
   onto one screen.
4. **Laws of UX index (opened):** *Law of Common Region* (shared boundary groups elements), *Law of Proximity*, *Law
   of Similarity*, *Miller's Law* (~7±2 items), *Serial Position Effect* (first/last items best remembered), *Von
   Restorff / Isolation Effect* (distinct item is remembered), *Doherty Threshold* (<400 ms interaction pace). The
   5-slot rail is a good practical ceiling; use isolation (selected card clearly distinct) and keep the rail +
   status pill as the single common region for the current selection.
5. **Current category list silently hides categories that do not fit the car** — `CategoriesFor` filters by
   `Mods.Fits` and `CustomGroups` drops empty departments ([GameUi.Custom.cs:17–21](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:17)),
   so department status reads `N categories` (L100) but there is no empty-state explanation of *what was filtered
   out*. Carbon **Empty states** ("empty states … keep a user informed … communicate what the user would see … and
   constructive guidance about next steps") and **Disabled states** ("temporarily disabled … should never fully
   disappear from the user's view"; show inline warning describing how to re-enable) argue for showing an
   unavailable/locked hint where a category is omitted, or an explicit "No parts for this car" state. Current
   `CanCustomize` falls back to the garage screen ([GameUi.Custom.cs:81](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:81))
   with no explanation — add a one-line toast/empty card.

### 2.2 Option rails and scannability

6. **MC3 item carousel**: 5 visible slots, centre selected and emphasised (larger/brighter/underlined), neighbours dim
   and shrink, ease-out slide, counter + price pill update, logos/wordmarks as item identities (ref-mc3 §3.1, §5.2
   step 2; borrow list §7 item 3). Current rail: 5 lanes, `lane = (w - 108) / 5`, neighbour cards offset down 10 px,
   selected `Fuel` fill vs `Pit` inactive/hover
   ([GameUi.Custom.cs:120–131](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:120)),
   slide kick `_railKick` decay `Exp(-dt*22)` (L69, L126), wrap-around arrows at L150–151. This is well aligned;
   keep the 5-slot cap under choice overload.
7. **State marker is omitted on the icon and colour branches of the rail.** The per-tile "owned" pip (a small
   13×5 slab at top-right of the card) is drawn only in the `else` branch, i.e. only for numbered text options
   ([GameUi.Custom.cs:137–144](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:137)).
   Options rendered by `ShopBadge` (coloured options like paint/neon, and all department/category rows, L136) or by
   `PartIcon` (`rims`, `rearrims`, `spoiler`, L137–138) never show the owned pip. This is a concrete inconsistency
   for 16 rim families and paint swatches: ownership is invisible until the status pill changes. Carbon **Status
   indicators** (`status-indicator-pattern/index.mdx`) requires indicators to be composed of **text label + icon
   (shape, color, symbol)**, distinguishing *icon indicators* (status/feedback, maximum attention) from *shape
   indicators* (small spaces, scanning, lifecycle like activated/deactivated) and badge dots for unread/updated.
   Apply one consistent non-colour-only tile badge set across *all* branches: owned (dot/folder pip), installed
   (check/ring + selected label), locked (lock glyph), and show it on `ShopBadge`/`PartIcon` tiles too.
8. **Selected vs installed vs owned currently relies on fill colour + position only within the rail.** Selected =
   `Fuel` fill + `Tar` text (contrast fine 12.36:1), owned = pip, hover = lighter `Pit`, inactive = `Pit`
   ([GameUi.Custom.cs:126–147](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:126)).
   WCAG **Use of Color 1.4.1**: "Color is not used as the only visual means of conveying information"; **Non-text
   Contrast 1.4.11**: state indication such as selected/focused needs ≥3:1 against adjacent colours. Add a shape/text
   cue (e.g. an INSTALLED ribbon/check, a brackets/underline like MC3's selected underline, and an "OWNED" text or dot
   also on the active tile). Note `Pit` (36,29,59) vs `Tar` (17,13,33) = **1.19:1**, so inactive cards are not
   distinguishable by their boundary alone on dark backgrounds; their labels carry them, but in a 5-card row with
   highlighted neighbours the hit-area boundaries could use a ≥3:1 outline (e.g. `Violet` at 6.82:1 on `Tar`).
9. **Numbered fallback tiles hurt scanning.** Most options without colour/part icons render `01`, `02`, … as the
   badge ([GameUi.Custom.cs:139–143](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:139)),
   forcing users to read the 14 px caption. Candland's Destiny notes use **unique icons for most items**; MC3 uses
   wordmarks/logos for every item (ref-mc3 §3.4). For the five body slots and common parts, generate simple original
   silhouette glyphs (bumper front/side/rear, hood, spoiler, exhaust, canard, fender, roof, tint, vinyl) instead of
   `01..05`; this also aids car/part readability. Avoid copying MC3/real-brand logos (ref-mc3 §7 "Must stay original").
10. **Selected title auto-shrinks; neighbour labels truncate with an ellipsis.** `Text.Fit` truncates to `…`
    ([Text.cs:130–135](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Text.cs:130)); selected
    title is shrunk down to 60% width (fit calculation L107); rail captions use `Text.Fit(Name(i), …, hit.Width-26)`
    at `w < 960 ? 14 : 17` px (L146–147). At the 800×520 minimum (window minimum set in
    [Window.cs:40](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/Window.cs:40)), lane width
    `(800-108)/5 = 138.4` px, caption width `≈108` px; long names (e.g. "Pearlescent", multi-word finishes) will
    ellipsize and 14 px uppercase is small for the primary browsing text. Game Accessibility Guidelines (Basic,
    Cognitive/Vision): "Use simple clear text formatting", "Use an easily readable default font size"; "Ensure
    interactive elements … are large and well spaced". Keep 14 px only as a last resort: allow a 2-line caption or
    use the free area above the rail for a full-width selected-name + short description, or widen the selected card
    (MC3 gives the centre slot ~2× emphasis, ref-mc3 §3.2 "21% W for selected slot, visible row ~75% W").

### 2.3 Preview framing, camera, and live preview

11. **Per-category camera focus + live preview while browsing is the right MC3 pattern.** MC3 cuts/frames to a
    saved pose per sub-category and updates the car live as the carousel/swatch moves before purchase (ref-mc3 §5.2
    steps 1–3). Current `FocusAngle` maps Front/Rear/Side/Top/Wheel to fixed yaw angles
    ([GameUi.Custom.cs:57–65](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:57)),
    `UpdateCustom` eases angle with `diff * min(1, dt*10)` and snaps below 0.005 rad, else slow auto-orbit
    `dt * .24` (L72–75); `ShownLook` previews the highlighted option without committing
    ([GameUi.Custom.cs:24–30](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:24)).
    The Smashing configurator article likewise recommends two-level navigation and an instant, live preview; its
    layout guidance: give the product visual maximum space — 65–75% of vertical space on narrow screens, 45–50% of
    horizontal space on large screens (opened extraction; 2018).
12. **Stable framing is explicitly handled and should be preserved.** `DrawShopCar` computes the sprite zoom/offset
    from the **stock** silhouette (`source.Vertices`, `_shopMin/_shopMax`) so adding parts never shrinks the car while
    comparing options ([GameUi.Turntable.cs:30–46](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Turntable.cs:30),
    zoom/centre L52–53). Keep this as an audit invariant (see rubric §3). Wheel focus zooms to the wheel radius and
    clips from y=58 ([GameUi.Turntable.cs:55–64](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Turntable.cs:55)).
13. **Viewport share at 800×520 is tight.** From code: footer `foot = 520 - clamp(51.5,58,85) = 462`, rail top
    `462 - clamp(75.9,76,128) = 386`, so the car viewport is roughly y = `99 + 42 = 141` to `386` (≈245 px, 47% of
    height) while the top ~141 px is title/crumbs/status and the rail+footer take 134 px
    ([GameUi.Custom.cs:101–108](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:101)).
    This is close to Smashing's 45–50% floor, not a comfortable margin for reading parts at the minimum window.
    Reclaim header space at `h < 600`/`w < 960` (combine the strip and title; smaller top margin) so the car gets
    ≥55% of height at 800×520.
14. **Inspect/orbit mode is a nice extra, but the default auto-orbit can be distracting.** `V` toggles `_inspect`,
    `Q/E` orbit while inspect is on ([GameUi.Custom.cs:157](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:157),
    L221, L273); when a category has no focus angle, the camera rotates continuously `_ang += dt*.24` (L73).
    Game Accessibility Guidelines list "Provide an option to turn off / hide background movement" and "Avoid
    flickering images and repetitive patterns" (Vision/Cognitive). Add a motion toggle and stop/limit auto-orbit
    while browsing options (idle rotation only in showroom), or reduce speed under a "reduced motion" setting.
15. **No stock-compare or reset shortcut in Customize.** Smashing configurator article recommends dedicated
    **undo and reset** buttons to reverse actions or restore initial state (and a clear summary). The Bench already
    has reset/undo for Tune and Studio via `V` alt (`"Reset"` / `"Undo"` in [GameUi.Bench.cs:113–128](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:113),
    `Job.Undo` and `Draft` reset at L122), but Customize only previews the current option and has no hold-to-compare-
    with-stock or "revert to stock" affordance. Add `Hold X / compare stock` (temporarily show `CarLook.Stock`) and a
    `Reset part to stock` action (selecting option 0 is not discoverable).
16. **Configurator rules: explain blocked combinations rather than silently blocking.** Paxl blog (low-authority
    corroboration) lists four rule-handling patterns: hide, disable with reason, auto-adjust with notice, ask via
    prompt — "Never silently change something the buyer chose". Current UI does this fairly well with
    `Prerequisite` reason strings ("Fit a body part first", "Fit underglow first", "Fit a vinyl first", hardware
    conflicts) shown in the status pill in `Paper` and by `Locked` action label
    ([GameUi.Custom.cs:32–46](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:32),
    L95–100, L118, L155–159). Keep this; also surface the unlock prerequisite *on the tile* or as a short tooltip in
    bench Catalogue rows so a user browsing options sees why before pressing Enter.

### 2.4 Owned / installed / locked / price feedback

17. **Current status model is clear and explicit — protect it.** Status pill precedence: prerequisite → (options)
    `Installed` / `Fit free` / price → (level rows) `N categories` / `Installed / <name>`
    ([GameUi.Custom.cs:95–100](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:95));
    colour encoding: prerequisite `Paper`, fitted `Ice`, price `Fuel` (L118). `Install` vs `Buy` split, ownership per
    car, and persistence via `_app.Save.Store()` are handled in `CustomCommit` (L185–199). MC3's pill states
    `$price` / `INSTALLED` / `LOCKED` / `STOCK` (ref-mc3 §3.1, §5.2 step 4) map almost 1:1 — good.
18. **Status pill colour is redundant with text (good), but hover/focus/selected state on rail tiles is colour-only.**
    WCAG 1.4.1 (opened): "Color is not used as the only visual means of conveying information, indicating an action,
    prompting a response, or distinguishing a visual element." The selected tile is `Fuel` fill with `Tar` text and
    raised 10 px; neighbours are `Pit`/hover `Hover` with `Paper` text
    ([GameUi.Custom.cs:126–147](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:126)).
    The vertical offset + fill help; still add the selected underline/bracket used by MC3 (ref-mc3 §3.1 "selected item
    sits on a white underline/bracket") so selection reads in greyscale and for colour-blind users.
19. **Owned pip contrast is below 3:1 on the selected tile:** the pip is drawn `Flare` on `Fuel` when selected and
    `Ice` on `Pit` when inactive ([GameUi.Custom.cs:143](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:143)).
    Computed: **Flare on Fuel = 2.15:1** and **Ice on Fuel = 1.05:1** (both below the 3:1 non-text contrast
    threshold, WCAG 1.4.11), while Ice on Pit = 10.93:1 and Flare on Tar = 5.74:1 pass. Replace the selected-state
    pip with a shape/text tag using `Tar` on `Fuel` (12.36:1) or a high-contrast check/dot icon (Carbon shape
    indicator).
20. **Disabled primary action hides its label contrast.** Disabled `PitButton` fills `Tar.A(.74)` and labels
    `Alloy.A(.62)` ([GameUi.Workshop.cs:226–229](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:226));
    on the dark `Tar` bottom bar the disabled button basically disappears ([GameUi.Custom.cs:158–159](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:158)).
    WCAG non-text contrast exempts inactive controls, and Carbon default disabled uses 50% opacity — but for
    gamepad/keyboard UI the user still needs to see that the action exists and why it is locked (`Enter Locked`).
    Keep the disabled button visibly bounded (≥3:1 outline) and let the status pill carry the reason.
21. **`Low cash` is a state, not an action.** Action label is `Enter Buy / Fit / Installed / Low cash / Locked`
    (L155); when `price > D.Credits` the button disables (L159) and status shows price in `Fuel` without saying the
    shortfall. Add the difference ("Need $X more") in `Fuel` or the status, and keep action label as `Buy` disabled
    / or `Low cash` as a chip, not the button verb. MC3 keeps the price pill visible and blocks purchase in the
    confirm flow (ref-mc3 §5.2 step 4).
22. **Bench page state is readable and rich (input hint, status line, quote countdown).** Bench draws a 5-tab page
    strip (`Mounted / Catalog / Bin / Tune / Studio`), rows, `status` line with fault/success colour, and confirm
    panel with `Balance … / Ns left` ([GameUi.Bench.cs:160–280](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:160));
    quote expiry fires a toast ([GameUi.Custom.cs:70](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:70)).
    Two audit notes: (a) the quote confirm panel and bench status use colour alone to signal Good vs Sun (L245–248)
    — add an explicit `OK`/`Missing`/`Fault` word or icon (the string already says "Missing"/"Ready" so mostly OK;
    keep the label explicit); (b) the expiry countdown is time pressure — the Game Accessibility Guidelines
    "Do not make precise timing essential to gameplay – offer alternatives…" (Advanced, Motor) suggests making the
    timer lenient or pausing it while the confirm panel is open.

### 2.5 Confirmation, focus, and safe defaults

23. **The purchase confirmation modal's default keyboard action is Buy, not Cancel.** While `_confirmPart` is true,
    `Enter/NumpadEnter/Space` executes `cyes` unless `_p.FocusKey == "cno|"`, and `Tab` only reaches `cno|` after
    the modal opens ([GameUi.Custom.cs:254–264](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:254)).
    `_confirmPart` is set in `CustomCommit` without setting focus (L192), and `_p.FocusKey` was cleared in
    `CustomAction` (L213). So the next Enter/Space after opening the modal confirms a spend; there is no move/delay
    guard on the newly opened modal. MC3's confirm dialog defaults
    to **NO** with a cursor on YES/NO (ref-mc3 §5.2 step 4, §3.3C). Carbon **Dialogs**
    (`dialog-pattern/index.mdx`, "Accessibility"): shift focus into the dialog when triggered, initial focus on the
    first focusable element, trap focus inside, return focus to the invoker on close. Carbon also says dialogs should
    be user-initiated, used sparingly, and destructive/irreversible flows use a transactional danger modal with
    descriptive action labels (not vague OK/Done). Concrete fix: on opening `_confirmPart` set
    `_p.FocusVisible = true; _p.FocusKey = "cno|"` (or require a minimum frame/250 ms before accepting), trap Tab
    between `cno`/`cyes`, restore focus to the `cbuy` action on close; make the default confirm Enter = Cancel until
    the player explicitly moves to Buy with Arrow/Tab. Keep the existing copy "Owned for this car. Refit free."
    and "Balance after purchase" ([GameUi.Custom.cs:177–181](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:177)) —
    it satisfies Smashing's "detailed summary view listing all adjustments and corresponding prices" requirement for
    purchases.
24. **Focus ring is not drawn on variant PitButtons.** `PitButton` marks focus only by changing the fill to `Paper`
    (`lit = enabled && (HoverKey == key || FocusVisible && FocusKey == key)`, fill `Paper`,
    [GameUi.Workshop.cs:220–229](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:220)).
    On the primary button, focus changes fill from `Fuel` to `Paper`, whose contrast is **1.43:1**; on secondary
    `Pit`→`Paper` is 14.83:1. WCAG **Focus Appearance 2.4.13** (opened) requires a focus indicator area at least as
    large as a 2 px-thick perimeter, with contrast ≥3:1 between focused/unfocused states (and the indicator vs
    adjacent background). `Pane.FocusRing` already implements a 3 px `Sun` outline expanded 3.5 px
    ([Pane.cs:107–112](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Pane.cs:107)); `Sun` on
    `Tar` = 13.18:1 and on `Pit` = 11.07:1. Draw `FocusRing` for focused `PitButton`s and for the focused rail card
    (Sun vs Fuel is only 1.07:1, so offset the ring outside the fill or use `Tar`/`Violet` contrast against `Fuel`).
25. **Pointer cancellation / no drag requirement** (WCAG 2.5.2 opened: execute on up-event, not down-event, or
    provide undo; 2.5.7 opened: dragging needs a single-pointer alternative). The rail, arrows, and pills are click
    targets (`p.AddHit`) and are also arrow-key reachable ([GameUi.Custom.cs:266–275](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:266)),
    and bench adjust has ←/→ buttons alongside keys ([GameUi.Bench.cs:256–257](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:256)).
    Continue to avoid drag-only controls for sliders/cameras; provide on-screen/button alternatives for any drag
    (e.g. Studio brush picker already uses row/left-right).
26. **Hover/selection feedback timing is within the Doherty threshold.** The rail kick decays to <10% in ~105 ms
    (`Exp(-dt*22)`, L69) and camera easing reaches ~63% in 100 ms (`dt*10`, L75); Doherty Threshold on Laws of UX
    index: interaction pace < 400 ms. MC3's level transitions take ~0.3–0.5 s (ref-mc3 §5.3). Keep preview updates
    instant and keep transitions on entered categories under ~0.3 s; avoid a stutter from rebuilding the car mesh.

### 2.6 Responsive layout at 800×520 and larger

27. **Hard evidence for current geometry (800×520, from code):** `foot = 462`, `rail = 386`, car viewport
    y≈141–386, rail height 76, lane width 138.4, card width 134.4, arrow buttons 48×76 at x=4 and x=748, bottom bar
    `by = 469`, `bh = 44`; bottom button widths: Workbench 153.6, Back 128, View 148, primary 214
    ([GameUi.Custom.cs:101–159](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:101)).
    All interactive targets exceed WCAG 2.5.8's 24×24 CSS px minimum (opened *Target Size (Minimum)*: "The size of the
    target for pointer inputs is at least 24 by 24 CSS pixels" unless spacing-equivalent); the smallest are the
    44–46 px-high buttons and 48 px arrows — good. Game Accessibility Guidelines Basic/Motor asks for controls
    "large and well spaced"; current compact footer gaps are ~8–16 px (e.g. Back ends at 416, View starts at 420 —
    4 px gap between hit rects; L156–157), so **increase horizontal spacing between Back and View at compact width**
    or merge/reflow the bar.
28. **800×520 is a compact breakpoint already partially recognised.** Card caption font switches at `w < 960`
    ([GameUi.Custom.cs:146](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:146)) and
    bench button size switches at `w < 960` ([GameUi.Bench.cs:185](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:185)).
    Add a second breakpoint for very wide (`w > 1600`) so the selected title/status aren't stranded far apart, and
    handle `h < 600` (short landscape windows) since height drives all vertical formulas (header 71, foot/rail
    clamps 58–85 and 76–128 at L102). The window default is 1280×800 and minimum 800×520
    ([Window.cs:38–40](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/Window.cs:38)) — test at
    800×520, 1280×800, 1920×1080 and 800×900/1600×520 extremes. WCAG Reflow 1.4.10 (opened) frames the principle as
    no loss of information/function without two-dimensional scrolling at the equivalent of 320 CSS px width; for a
    canvas game the analogous rule is: no clipped/ellipsized essential text or inaccessible control at the minimum
    window size.
29. **Title fit is the only text that scales down; everything else ellipsizes at fixed size.** Selected name uses
    `Text.Measure` to shrink to 60% width (L107); breadcrumb/status/counter/button labels only `Text.Fit`
    ([Text.cs:130–135](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Text.cs:130)). At 800×520 the
    status pill is capped at `w * .35 = 280` px with 24 px `Disp900` label (`Text.Fit(..., sw - 24)`, L116–118), so
    a long prerequisite string ("Fit aftermarket rims first") has only ~256 px and can ellipsize (exact glyph
    metrics not measured here). Allow the status pill to use
    two lines or shorten the prerequisite strings ("Requires aftermarket rims") and verify with the 72-char
    long-name stress case; show full text in the confirm/tooltip.
30. **Bottom bar safe spacing and key prompts.** Current buttons encode key glyphs in labels ("Esc Back",
    "V View", "B Workbench", "Enter Buy", L153–158) — good for discoverability; Game Accessibility Guidelines
    advise "Support more than one input device" and "Give a clear indication that interactive elements are
    interactive". Add a visible gamepad prompt mapping if gamepad is supported (Pane hits are pointer + keys; no
    gamepad code seen in these files — **[unverified]**).

### 2.7 Motion, feedback, persistence, empty states

31. **Transitions should animate changes without hiding the comparison.** Smashing configurator article: "If the
    camera needs to move… animate it smoothly and let the buyer take control again straight away"; spend-revealing
    feedback should be instant; loading should not block. Current camera easing and `_railKick` satisfy the
    "smooth" part; after a purchase `CustomCommit` calls `_app.Audio.Buy()` and shows a `Toast` only on failure
    ([GameUi.Custom.cs:194–198](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:194)) —
    there is no success confirmation beyond the status pill changing to `Installed` and rail marker. Add a short,
    non-blocking confirmation (pill flash + cash tick animation + toast "Bought & fitted") so the outcome is
    announced and visible; Carbon **Notifications** (`notification-pattern/index.mdx`) principles: relevant, timely,
    informative (context + next steps).
32. **Empty states need a next action.** Bench Bin shows "Bin is empty" / "No open mounts match"
    ([GameUi.Bench.cs:219](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:219));
    with `_fitOnly` on there is no hint to press `F` to clear the filter. Carbon Empty states pattern: give
    "constructive guidance about next steps" and a basic empty state with a primary action button. Add
    "Press F to show all" or a Fit-only chip/button beside the label; for Customize with no parts for the car show an
    empty card explaining why.
33. **Persistence and sandbox states are explicit and should stay.** Save failures surface via `Toast("Saving
    unavailable")` ([GameUi.Custom.cs:198](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:198));
    bench confirm shows "Save failed" vs "Work complete" (L98); bench quote shows balance and countdown
    ([GameUi.Bench.cs:275](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:275)).
    Game Accessibility Guidelines General/Basic: "Ensure that all settings are saved/remembered"; keep this visible.
34. **Add contextual help.** Game Accessibility Guidelines Basic/Cognitive: "Include contextual in-game help /
    guidance / tips", "Indicate / allow reminder of controls during gameplay", "Avoid repeated inputs". Current
    Customize shows no help for what a part option changes (especially invisible upgrade values like rim offset,
    camber, width, ride height); Bench catalogue rows show only option count. Short one-line description under the
    title for the highlighted option (e.g. what "deep dish" or "offset +20" does) would help; for the bench tune
    dials, show unit/range and effect.

### 2.8 Car and part readability

35. **Car renders over a saturated sunset backdrop; dark paints risk low silhouette contrast.** `PaintBay` paints a
    multi-stop gradient ending in warm orange/yellow near the horizon (`Gradient(0, ground, Tar, …, (246,99,113),
    (255,185,87))`, [GameUi.Workshop.cs:57](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:57),
    plus sun glow and lit windows L58–94), while the car is drawn full-width with a plinth and blur shadow
    ([GameUi.Turntable.cs:66–78](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Turntable.cs:66)).
    In Customize the car is drawn from `99+size` to `rail` (L108, y≈141–386) — right over the bright horizon region
    in the middle of the screen. Suggest a subtle dark scrim/vignette behind the car or brighten rim/key contrast for
    dark paint options during Customize, or shift the horizon below the car line; verify with dark/black and white
    paint samples (image test, not done here — **[unverified visual**]).
36. **Preview label hierarchy: the car should be the hero, UI secondary.** MC3 keeps a persistent garage bay and one
    fixed frame, with the car large and uncluttered, breadcrumb/banner/price overlaid (ref-mc3 §3.1, §3.5, §7.1–7.5).
    Current top stack (ShopBar 0–58, breadcrumb 71–97, title up to ~141, status slab 76–116) overlaps the car's
    top-left region because `DrawShopCar` starts at `99 + size` but is clipped only from `focus == Wheel ? 58 : top`
    ([GameUi.Turntable.cs:64](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Turntable.cs:64));
    the title is drawn **after** the car (L108 then L114–115) so it sits over the car top-left. At small widths
    this can obscure the roof/spoiler — the exact part being edited. Either reserve a clear band for title/crumbs
    above the car (clip car below title) or anchor the car slightly right/down at compact sizes.
37. **Part readability needs a spotlight/callout when the part is small.** MC3 uses tight part framings: wheel
    close-up for rims, low dead-centre rear for exhaust, hood high 3/4, front/rear straight-on for bumpers, and draws
    up/down arrows for dimensions (ref-mc3 §5.2 steps 1 & 5). Current `FocusAngle` gives Front/Rear/Side/Top/Wheel
    poses (good) but the car stays full-car zoom except for `Wheel` ([GameUi.Turntable.cs:55–58](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Turntable.cs:55));
    small parts (exhaust, canards, underglow, tint, vinyl detail) may be a few pixels at 800×520. Add optional
    part-zoom framing or an inset magnifier (or deliberate tighter zoom for `Side/Top` parts at compact sizes) and
    highlight the active zone; keep the whole-car view toggle. This is also the key material for the part-attachment
    audit: the screen should make floating/misaligned parts obvious.
38. **Preview palette/legibility should be accessible.** Game Accessibility Guidelines Basic/Vision: "Provide high
    contrast between text/UI and background", "Ensure no essential information is conveyed by a fixed colour alone",
    "Provide a choice of text colour, low/high contrast choice as a minimum"; Intermediate: "Ensure manual /
    website are provided in a screen reader friendly format", "Provide an option to adjust contrast". On-screen
    audit: all overlay text sits on opaque dark slabs (`Tar.A(.93)` status, `Tar` top/rail) except the breadcrumb on
    `Flare` (see claim 2); make sure no car pixel shows through under status text, and avoid colour-only palette
    swatches — every colour option must also show its text name in the rail/status (MC3 names its paint jobs, and
    Smashing says "Complement color swatches with visible text labels").

---

## 3. Polish audit rubric derived from sources (use for the next pass)

Score each screen/state 0–2 per row; 2 = source-aligned; 1 = partial; 0 = absent. Screens: Customize levels
(Department / Category / Option), confirm modal, inspect mode, Workbench pages (Mounted / Catalog / Bin / Tune /
Studio), quote modal; sizes: 800×520, 1280×800, 1920×1080, 1600×520; states: stock, owned, installed, unaffordable,
prerequisite-locked, save-failing.

| # | Criterion | Pass condition | Source |
|---|---|---|---|
| 1 | Hierarchy | Department → Category → Option always visible; breadcrumb shows full path; position `n / N`; Back steps one level; no dead end | ref-mc3 §3.1/§5.1; Hick's Law; Smashing (2-level nav) |
| 2 | Option rail | 5 slots max; selected isolated by >1 channel (fill + bracket/underline + size); wrap works for n=1,2,3,4,5 and large n; full selected name readable | ref-mc3 §3.1/§5.2; Laws of UX Von Restorff/Serial Position; WCAG 1.4.1 |
| 3 | State feedback | Owned, Installed, Locked/prerequisite, Price, Low cash all visible on tiles (not only status pill), with icon + text + colour; owned marker present on `ShopBadge`/`PartIcon` tiles | Carbon status-indicator & disabled-states patterns; WCAG 1.4.1 |
| 4 | Locked explanation | Reason string never truncated at 800×520; tells player how to unlock; locked button still visibly bounded | GameUi.Custom L32–46; Carbon disabled-states |
| 5 | Confirmation | Modal shows item, price, balance after; default focus/Enter is Cancel/No; focus trapped; focus returns to invoker; action label is a verb (`Buy $X`), not `OK` | ref-mc3 §5.2(4)/§3.3C; Carbon dialog-pattern; WCAG 2.5.2 |
| 6 | Focus visibility | Focus indicator present on rail, all `PitButton`s, confirm buttons, rows; ≥3:1 contrast vs unfocused state & adjacent background; not colour-fill-only | WCAG 2.4.13; Pane.FocusRing |
| 7 | Contrast | All text ≥4.5:1 (or 3:1 if ≥24 px / ≥18.66 px bold); controls/boundaries/state cues ≥3:1; breadcrumb Paper-on-Flare fixed (currently 3.08:1) | WCAG 1.4.3 / 1.4.11; computed palette |
| 8 | Type at minimum size | Card captions ≥16 px or 2-line; status prerequisite not ellipsized; no essential clipped text; long-name stress test passes | GAG Basic (readable default font); Text.Fit |
| 9 | Target size & spacing | Every interactive hit ≥24×24 CSS px; ≥44 px recommended for primary; ≥8 px gaps between adjacent footer hits at 800×520 | WCAG 2.5.8; GAG Basic/Motor |
| 10 | Preview framing | Car viewport ≥55% height at 800×520; car silhouette stable across options; category focus pose eased <300 ms; car not overlapped by title/status; small parts legible | ref-mc3 §5.2; Smashing (65–75% narrow / 45–50% wide); GameUi.Turntable stock silhouette |
| 11 | Live preview & compare | Highlighted option previews live without committing; hold-to-compare stock and reset-to-stock exist; no camera jump while stepping options | ref-mc3 §5.2(3); ShownLook; Smashing undo/reset |
| 12 | Motion | Auto-orbit stops or respects reduced-motion while browsing; transitions smooth, no flicker; interaction feedback <400 ms | GAG Vision/Cognitive; Doherty Threshold; ref-mc3 §5.3 |
| 13 | Feedback/persistence | Purchase/fit success shows visible confirmation; toast/notice for save failure; quote timer lenient/pausable; price delta shown | Carbon notifications; GAG General "settings saved/remembered"; Smashing summary |
| 14 | Empty states | Bin empty / fit-only empty / car with no parts each explain why and give the next action (e.g. `F Show all`) | Carbon empty-states; GameUi.Bench L219 |
| 15 | Input parity | All actions reachable by keyboard (and gamepad if supported); prompts shown on-screen; no drag-only action; keyboard hints match actual bindings | GAG Motor "multiple input devices"; WCAG 2.5.7 |
| 16 | Car/part readability | Dark & light paints remain legible over backdrop; swatch tiles have text names; non-icon options use part silhouette icons where possible; active part area obvious (zoom/callout) | GAG Vision (contrast); Candland Destiny (unique icons); ref-mc3 §5.2(1) |

Suggested sampling protocol for UI audit: for each Customize car class and all 5 body slots + rims + paint, capture
screens at 800×520 and 1280×800 in each state (selected, owned, installed, locked, low cash), confirm modal open
with default focus, bench Bin empty/fit-only, bench quote modal. Automated checks can compute palette contrast from
the token constants, assert hit-rect minimum size/separation from `p.Hits`, assert no `Text.Fit` adds an ellipsis to
essential strings at 800×520, and verify the car sprite bounding box doesn't change across option sweeps.

---

## 4. Gaps / unverified

- No app build, runtime capture, screenshot or rendered pixel was inspected this session; geometry numbers in §2.6
  and overlap notes in §2.8 are derived from constants/formulas in the code, not measured frames. The backdrop-vs-car
  contrast concern (claim 35) is untested visually **[unverified]**.
- Linked downstream articles in FronkonGames/Awesome-Gamedev (game-UI essays, Gutenberg diagram, optical effects)
  were seen only as list entries; not opened.
- Porsche Design System landing page gives claims only; no component/pattern/accessibility detail page opened.
- NN/g Tesla article and NHTSA driver-vehicle HMI PDF (linked from awesome-autonomous-cars) were not opened
  **[unverified]**; list itself is unlicensed, 1-star and stale (2021).
- Some awesome lists have no detected licence (brandonhimpfen, uxreview, awesome-autonomous-cars) — treat their text
  as reference only. awesome-design-tools' own note: "Projects marked as open source may not always be open to use.
  Always check the license of these projects before using them".
- Paxl blog is a commercial content-marketing post (2026) and Smashing article is from 2018; their claims are used
  only as corroboration, with primary sources cited for every threshold.
- Did not verify gamepad support in the UI code beyond keyboard/pointer hit handling in the files read.

---

## Actionable for 2-5 Racer

**P0 — correctness/accessibility fixes in the customization UI (small, local edits):**

1. **Safe confirm default**: in `CustomCommit` when opening `_confirmPart`, set `_p.FocusVisible = true` and
   `_p.FocusKey = "cno|"` (Cancel); make Enter/Space on an unset focus cancel, not buy; trap Tab between `cno`/`cyes`;
   restore `FocusKey` to the invoking `cbuy` on close. One new modal must not accept a purchase on the Enter that
   opened it. ([GameUi.Custom.cs:185–199](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:185), L254–264.)
2. **Fix breadcrumb contrast**: switch breadcrumb text to `Tar` on `Flare` (5.74:1) or darken the slab; it is
   currently 3.08:1 at 16 px. ([GameUi.Custom.cs:112–113](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:112).)
3. **Consistent owned/installed/locked markers on every rail tile**: move the owned pip out of the `else` branch so it
   renders with `ShopBadge` (paint/colours, categories) and `PartIcon` (rims/spoiler) too; add a bracket/underline
   for the selected tile (MC3-style, not the artwork) so selection is not fill-colour-only; add an installed check.
   ([GameUi.Custom.cs:136–144](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:136).)
4. **Focus ring on all `PitButton`s**: call `p.FocusRing(r)` when `p.FocusVisible && p.FocusKey == key`; `Sun` outline
   reads on dark fills (13.18:1 on Tar) and fixes the 1.43:1 `Fuel`→`Paper` focus swap on primary buttons. Add ring for
   focused rail cards using an offset/contrasting colour (Sun vs Fuel is 1.07:1 so draw outside the shape).
   ([GameUi.Workshop.cs:220–229](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:220), [Pane.cs:107–112](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/Pane.cs:107).)
5. **Fix compact footer spacing and disabled button visibility**: keep ≥8 px between Back (ends 416) and View
   (starts 420) at 800×520; give disabled primary buttons a visible outline instead of `Tar.A(.74)` on `Tar`; show
   "Need $X more" instead of only `Low cash`, and keep the action label a verb. ([GameUi.Custom.cs:155–159](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:155), [GameUi.Workshop.cs:226–230](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:226).)

**P1 — presentation/polish for the MC3-style screen:**

6. **Reclaim car viewport at 800×520**: compact the top stack (currently car y≈141–386, ~47% of height) so the car
   gets ≥55% height; clip the car below the title band so title/status never overlap the roof/spoiler; keep the
   stable stock-silhouette zoom. ([GameUi.Custom.cs:101–115](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:101), [GameUi.Turntable.cs:30–64](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Turntable.cs:30).)
7. **Readable rail captions**: raise captions from 14 px at compact widths or allow two lines; consider widening the
   selected card (MC3 centre slot ~21% W vs 5 equal lanes) or adding a full-width selected-name/description strip
   under the title; shorten prerequisite strings so the status pill (`w*.35`, 24 px `Text.Fit`) never ellipsizes
   "Fit aftermarket rims first". ([GameUi.Custom.cs:116–118, 146–147](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:116).)
8. **State & confirmation feedback**: add a brief success toast/pill flash on buy/fit (today only failures toast);
   show owned/installed counts per category in the category row status (currently only `Installed / <name>`); add
   explicit `OK`/`Missing` word+icon in Bench status beside colour; add "Press F to show all" to the fit-only empty
   state. ([GameUi.Custom.cs:194–198](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:194), [GameUi.Bench.cs:219, 245–248](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:219).)
9. **Compare & reset**: add hold-to-compare-stock and reset-to-stock in Customize (Smashing configurator advice);
   Bench already has reset/undo for Tune/Studio.
10. **Part icons & part callouts**: replace `01..05` number badges with simple original part silhouette glyphs for
    bumper/hood/skirts/spoiler/exhaust/canard/fender/roof/tint/vinyl options; add a part-focus magnifier or tighter
    pose for small parts so floating/gapped parts are obvious during the quality audit (ref-mc3 §5.2 poses).
11. **Motion & timing**: stop auto-orbit while browsing options (or add reduced-motion toggle); keep category camera
    transitions ≤0.3 s; make the bench quote timer lenient/pausable while the confirm panel is open; document gamepad
    prompts if supported. ([GameUi.Custom.cs:72–75](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Custom.cs:72), [GameUi.Bench.cs:275](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Bench.cs:275).)
12. **Car/backdrop contrast**: test dark and white paints at 800×520; add a subtle dark scrim/vignette or rim-light
    behind the car in Customize if silhouette contrast over the sunset bay is low ([GameUi.Workshop.cs:57](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Workshop.cs:57), [GameUi.Turntable.cs:66–78](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Ui/GameUi.Turntable.cs:66)).
13. **Accessibility polish**: add a contrast/high-contrast or reduced-motion setting (GAG), ensure every swatch/colour
    option carries a text name, and provide contextual one-line descriptions for the highlighted option (especially
    invisible fitment values: offset, camber, width, ride height).

**Follow-up list reading (not needed for this pass):** FronkonGames/Awesome-Gamedev game-UI essays (Gutenberg
diagram, optical effects, typography), NN/g Tesla case study and NHTSA driver-vehicle HMI guidance from the stale
autonomous-cars list, and Carbon's `dialog-pattern` / `notification-pattern` / `empty-states-pattern` full text.
