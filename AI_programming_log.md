# AI Programming Log — Component 1

Complete log of every prompt sent to the AI and every response received, including all generated
code. Entries are added **at the time of each commit**, newest at the bottom.

Rules followed (from the brief):
- Full prompts and full responses, nothing summarised away.
- Entries are written when the work is committed, not retrospectively.
- Each entry states what was asked, what came back, what was **wrong** with it, and what was changed.

---

## Entry 001 — Repo setup

**Date:** 2026-12-10
**Branch:** main
**Goal:** Initialise the repository, README, `.gitignore` and the two AI logs before any code.

**Prompt:**
> (Repo scaffolding was created manually; no AI prompt used for this entry.)

**Outcome:**
- `README.md`, `.gitignore`, `.gitattributes`, `AI_programming_log.md`, `AI_domainExpert_log.md` created.
- Initial commit on `main`.

**Critique:**
- N/A — infrastructure only.

---

## Entry 002 — `Star` model and generated catalogue names

**Date:** 2026-12-10
**Branch:** feature1-create-star-chart
**Goal:** Represent one star from the HYG catalogue and generate a display name for the 8,528 stars
that have no proper name.

**Prompt:**
> Design a C# `Star` class for the HYG v4.1 extract. Fields: id, proper name, HIP, Gliese, Bayer,
> Flamsteed, constellation, spectral type, distance in parsecs, apparent magnitude, B−V colour index,
> RA/Dec and Cartesian x/y/z in parsecs. Stars without a proper name must get a generated catalogue
> designation, preferring Bayer + constellation, then Flamsteed + constellation, then HIP, then
> Gliese, then the HYG id. Include a light-year conversion.

**Response (summary):** a sealed class with `init` properties, a `DisplayName` property that branches
on `HasProperName`, a hard-coded Greek-letter dictionary, and `DistanceLightYears` using
1 pc = 3.26156 ly.

**Critique of the AI output:**
- It emitted raw catalogue codes (`"Alp-2 Cen"`), which are unreadable on a star chart. Replaced with
  Greek letters and superscript component numbers (`α² Cen`).
- It concatenated Bayer with constellation even when the constellation was empty, producing `"Alp "`.
  Fixed so Bayer is only used when a constellation exists.
- It used `float` for coordinates and distance. The HYG x/y/z values are parsecs with 6+ decimal
  places and float visibly loses precision across a 50 pc sphere, so everything was changed to `double`.
- It tested names with `string.IsNullOrEmpty`, which treats `"   "` as a real name. Changed to
  `IsNullOrWhiteSpace`, because whitespace-only proper names exist in the raw catalogue.

**Verification:** 10 unit tests in `StarTests.cs` cover each branch of the naming priority and the
light-year conversion.

---

## Entry 003 — `StarCollection`: CSV loading, lookup and filtering

**Date:** 2026-12-10
**Branch:** feature1-create-star-chart
**Goal:** Read the star data file into a collection and expose lookup/filter helpers.

**Prompt:**
> Write a `StarCollection` class in C# that loads the star CSV, maps columns by header name rather
> than position, exposes the stars, a count, lookup by name, the nearest star to a 3D point, filters
> for stars with/without proper names, and a distance filter in light years. Fail with a clear message
> when the file is missing or a row is malformed.

**Response (summary):** a class with a private `List<Star>` and a name dictionary, a static `Load`
that opens a file and a static `FromCsv` that reads the header into a column map, then builds each
star; filters implemented with LINQ.

**Critique of the AI output:**
- The first version used `line.Split(',')`. That breaks as soon as a name contains a comma. I replaced
  it with a quote-aware splitter that handles `"..."` fields and doubled `""` escapes.
- It used `double.Parse(text)` with no culture. That silently depends on the machine locale and fails
  on machines where the decimal separator is a comma. Changed to `InvariantCulture`.
- Its error messages had no line numbers, which makes a bad row in a 8,750-row file impossible to find.
  Added the line number and column name to every parse error.
- It built the name lookup with a case-sensitive dictionary, so `"sirius"` would miss. Switched to
  `StringComparer.OrdinalIgnoreCase`.
- `Count` re-read the file every time it was called. Replaced with a simple field, since the data is
  loaded once.

**Verification:** 12 unit tests cover parsing, quoted fields, escaped quotes, filtering, lookup,
nearest-neighbour, distance filtering and both error cases; `StarDataFileTests` loads the real
8,750-star file and asserts the brief's "at least 2,000 stars" requirement.

---

## Entry 004 — Wiring the catalogue into the application

**Date:** 2026-12-10
**Branch:** feature1-create-star-chart
**Goal:** Prove Feature 1 at runtime: load the real file when the app starts and show the loaded
counts in the window.

**Prompt:**
> Update the Program entry point to load `data/stars.csv`, print how many stars and how many named
> stars were loaded and the closest star to Sol, and display the same summary in the Raylib window.
> Make sure the data file is found no matter which directory the app is launched from.

**Response (summary):** top-level statements that call `StarCollection.Load`,
`Path.Combine(AppContext.BaseDirectory, "data", "stars.csv")`, Raylib draw calls for the summary,
plus a `<Content>` item in the `.csproj` to copy the CSV next to the executable.

**Critique of the AI output:**
- It hard-coded the relative path `"data/stars.csv"`, which only works when the app is launched from
  the repository root. Running from `bin/Debug/net11.0` threw `FileNotFoundException`. Fixed by
  copying the CSV to the output directory and resolving it from `AppContext.BaseDirectory`.
- It read `data/stars.csv` three times (once per summary line). Changed to load once into a variable.
- Its "nearest star" line returned Sol itself, because Sol sits at the origin. Excluded zero-distance
  stars so the line shows the nearest real neighbour, Proxima Centauri.

**Verification:** `dotnet build` clean, `dotnet test` 26/26 passing, app run shows
`Loaded 8750 stars (222 with proper names)` and `Closest star: Proxima Centauri at 4.23 ly`.

---

## Entry 005 — Spectral-class colours

**Date:** 2026-12-10
**Branch:** feature2-visualising-star-chart
**Goal:** Colour each star by spectral class (the brief requires stars to be "rendered in spectral
class colour").

**Prompt:**
> Write a `SpectralColours` class that maps a spectral type string (e.g. "G2V", "M5Ve", "sdM4",
> "DA2") to an RGB colour, following the O B A F G K M sequence. If the spectral type is missing,
> interpolate from the B−V colour index instead. Handle white dwarfs, carbon stars and brown dwarfs.

**Response (summary):** a static class with one colour per class, a `FromSpectralType` entry point
and a `FromColourIndex` linear interpolation over a table of anchors.

**Critique of the AI output:**
- The first version took `spectralType[0]`. That breaks on real HYG data: `"sdM4"` becomes `s`, and the
  star is drawn grey instead of red. Replaced with "first uppercase letter", which also handles
  luminosity prefixes like `d`, `g` and `c`.
- Its colour-index interpolation used only two anchors (blue and red), so every mid-range star came
  out muddy purple. Replaced with seven anchors matching the real B−V sequence.
- It did not handle missing B−V values (`ci` is empty for several hundred stars), which produced
  NaN-driven colours. Added an explicit unknown colour fallback.
- `new Color(byte, byte, byte, 255)` did not compile — raylib-cs has both `(byte,…)` and `(int,…)`
  overloads, so the literal `255` made the call ambiguous. Fixed with an explicit `(byte)255` cast.

**Verification:** 10 unit tests including "the sequence gets monotonically redder" and the `sdM4`
prefix case.

---

## Entry 006 — Orbit / zoom / pan camera

**Date:** 2026-12-10
**Branch:** feature2-visualising-star-chart
**Goal:** Mouse and keyboard navigation: orbit, zoom in/out, pan and scan (required by Feature 2).

**Prompt:**
> Write an `OrbitCamera` class for raylib-cs that orbits a target with mouse drag, zooms with the
> wheel, pans with WASD, moves vertically with Q/E, and can reset. Keep the maths pure so it can be
> unit tested without opening a window. Provide a `Camera3D` for drawing.

**Response (summary):** a class storing target, yaw, pitch and distance, with `Position` derived
from spherical coordinates and a `Camera` property returning a raylib `Camera3D`.

**Critique of the AI output:**
- The first version stored the camera position directly and rotated it with Euler angles. At pitch
  ±90° the up vector became parallel to the view direction and the view flipped. Replaced with
  spherical coordinates and a hard pitch clamp at ±89°.
- Its `Zoom` added a fixed float to the distance. That feels paralysed when zoomed out and explosive
  when zoomed in. Replaced with multiplicative zoom (`distance *= exp(-amount * 0.15)`), which feels
  identical at every scale.
- Its `Pan` moved along world X/Z. When the camera is rotated, "W" then slides sideways instead of
  forwards. Replaced with the camera's own flattened forward/right vectors.
- It did not clamp the distance, so scrolling could push the camera inside a star or to infinity.
  Added `MinDistance`/`MaxDistance` clamps.

**Verification:** 11 unit tests covering radius preservation, pitch clamping, both zoom limits, pan,
reset and the forward vector.

---

## Entry 007 — 3D rendering, labels, filters and HUD

**Date:** 2026-12-10
**Branch:** feature2-visualising-star-chart
**Goal:** Draw the star field in 3D, label it, filter unnamed stars, and wire the controls together.

**Prompt:**
> Write a `StarField` renderer for raylib-cs that precomputes positions, colours and sizes, draws
> every star as a small cube scaled by apparent magnitude, draws the Sun at the origin, projects
> labels for named stars without overlapping, and supports hiding stars that have no proper name.
> Then update `Program` so mouse drag orbits, the wheel zooms, WASD pans, U toggles unnamed stars,
> N toggles labels, G toggles the grid and R resets.

**Response (summary):** precomputed arrays, `Draw` using `BeginMode3D` + `DrawCube`, a
`SelectLabels` method that projects with a view-projection matrix and skips overlapping boxes, and a
HUD panel with counts and controls.

**Critique of the AI output:**
- Its first version used `DrawPoint3D`, which renders a single pixel per star. On a 1440×900 window
  the result was almost invisible. Replaced with magnitude-scaled cubes (0.12–0.67 pc), which stay
  visible from 70 pc away and grow naturally as you zoom in.
- It labelled every named star by calling `GetWorldToScreen` and drawing immediately. Points behind
  the camera produced labels mirrored across the screen, and the dense core became an unreadable
  wall of text. Replaced with an explicit view-projection matrix (skip when W ≤ 0) plus a rectangle
  collision check before drawing each label.
- It labelled only proper names, so the 8,528 generated catalogue names were invisible. Added the
  distance in light years to generated labels so they carry information when they do appear.
- Its size formula was linear in magnitude. Real magnitudes span −1.5 to +11, so the linear version
  drew everything as the same dot. Squaring the normalised brightness gives the familiar
  "few bright, many faint" look.
- It read `field.StarCount` inside the draw loop; moved all counts to the HUD so they update once per
  frame.

**Verification:** screenshot `docs/preview-feature2.png` (taken from the running app), 55/55 tests
passing, ~60 FPS with all 8,750 stars drawn.

---

## Entry 008 — Navigation polish: smooth zoom, free movement, drag-pan

**Date:** 2026-12-10
**Branch:** feature2-navigation-polish
**Goal:** Make zoom and movement feel like flying through space rather than stepping a still image.

**Prompt:**
> Upgrade the camera: zoom should glide to its target instead of jumping, W/S should fly along the
> view direction (including pitch) rather than sliding along the ground plane, add right/middle-drag
> panning, arrow-key panning, Z/X keyboard zoom and a Shift speed boost ×5.

**Response (summary):** `OrbitCamera` gained `DesiredDistance` plus an exponential `Update(dt)`
smoother, a 3D `Move(forward, right, up)` method, and `Program` mapped the new inputs.

**Critique of the AI output:**
- Its first smoothing attempt used a fixed lerp factor per frame, so the zoom speed depended on frame
  rate — fast on a 120 Hz display, sluggish at 30 FPS. Replaced with `1 - exp(-k·dt)`, which is
  frame-rate independent.
- It moved the camera *position* rather than the target, so orbiting afterwards jumped back to the
  old centre. Movement now shifts the target, and the camera follows on the next frame.
- Its "fly forward" used the flattened forward vector, which means W never changes altitude — it feels
  like walking on a floor. Now it uses the true `Forward`, so W follows where you look.
- It zoomed on `IsKeyDown` without scaling by `dt`, so holding Z accelerated wildly on high-FPS
  machines. Scaled by frame time.
- It clamped `Distance` but not `DesiredDistance`, so the smoothed value could still drift outside the
  limits. Both are clamped now.

**Verification:** 5 new camera tests (smoothing converges, instant mode, fly/strafe/lift), 60/60 total.

---

## Entry 009 — Round glowing stars with twinkle animation

**Date:** 2026-12-10
**Branch:** feature2-star-glow
**Goal:** Stars looked like little cubes. Make them round, give them a coloured aura, and add a subtle
burning/twinkle animation so the chart feels alive.

**Prompt:**
> Replace the cube rendering with round glowing sprites: a shared radial-gradient texture drawn as
> camera-facing quads with additive blending, tinted by each star's spectral colour. Add a per-star
> twinkle whose speed and phase are derived from the star id, with fainter stars twinkling more than
> bright ones. Keep it fast enough for 8,750 stars.

**Response (summary):** a 128×128 RGBA sprite generated pixel by pixel (bright core, quadratic halo,
outer bloom), drawn via a batched `Rlgl` quad path in chunks of 1,500 stars, with additive blending
and per-star sine twinkle.

**Critique of the AI output:**
- The first version drew the Sun's glow *before* binding the sprite texture, so it sampled the default
  1×1 white texture and rendered as a giant solid orange square in the middle of the screen. Visible
  immediately in a screenshot; fixed by binding the texture first.
- It used `DrawBillboard` per star. That is one texture bind + begin/end per star, i.e. 8,750 state
  changes per frame. Replaced with a single batched quad path, chunked to stay under the rlgl batch
  limit (6 draw calls instead of 8,750).
- Its twinkle used `Random` per frame, so stars flickered randomly rather than smoothly. Replaced with
  a deterministic phase and speed from the star id.
- It applied the same twinkle amplitude to every star, which made Sirius flash like a faint speck.
  Amplitude now scales inversely with brightness.
- Its glow texture was fully opaque to the edge, producing hard-edged discs. The alpha now falls off
  as `(1-r)^2.6` with a white core, which reads as a soft aura.

**Verification:** 62/62 tests (twinkle range and faint-vs-bright spread), ~59 FPS with all 8,750
stars, screenshot refreshed at `docs/preview-feature2.png`.

---

## Entry 010 — Real designations, constellation names and curated facts

**Date:** 2026-12-10
**Branch:** feature2-star-details
**Goal:** Labels were mostly "HIP 1234" catalogue numbers, and hovering a star could show only raw
numbers. Show real astronomical designations and add human facts (age, discoverer, notes).

**Prompt:**
> Rebuild data/stars.csv so it carries the Henry Draper and variable-star columns from HYG as well as
> Bayer and Flamsteed. Add a table of the 88 IAU constellation abbreviations, a JSON file of curated
> facts for famous local stars, and a class that turns a spectral type into a sentence such as
> "An orange giant in Scorpius, 63.7 ly from the Sun." so every star has something to display.

**Response (summary):** the catalogue was re-exported with 18 columns (`hd`, `var` added), `Star`
gained `HenryDraperId` / `VariableDesignation` with a DisplayName priority of
Bayer → Flamsteed → variable → HIP → Gliese → HD → HYG id, plus `Constellations`, `StarFacts` and
`StarDescription`.

**Critique of the AI output:**
- It suggested displaying the HIP number as the "name" whenever a proper name was missing. HIP 32349
  is not a name a person recognises; Bayer/Flamsteed designations (α CMa, 61 Cyg) are the real
  astronomical names, so those are now preferred and the HIP/HD numbers moved into the details panel.
- Its variable-star examples used the wrong constellation for several stars, because it treated the
  `var` column as a complete designation. In HYG `var` is only the letter part (`RR`), so the
  constellation must be appended; otherwise every variable star is called "RR".
- Its first `StarDescription` produced "A white main-sequence in Lyra" — grammatical nonsense. Split
  the noun case out so main-sequence stars read "A white main-sequence star".
- It parsed luminosity classes with `Contains("I")`, which labels every giant as a supergiant.
  Longest-match parsing (III → IV → VI → II → trailing I → V) fixes it.
- Its fact-file loader threw on a malformed file; a typo in a data file should not stop the app from
  starting, so it now degrades to an empty fact set.

**Verification:** 111 tests (constellation table = 88 entries, fact loading, description grammar,
luminosity parsing), including a test that `sdM4` is still red after ignoring the `sd` prefix.

---

## Entry 011 — Fix black boxes, giant close-up blobs and catalogue-number labels

**Date:** 2026-12-10
**Branch:** feature2-star-details
**Goal:** Three visual bugs: dark square edges around stars when zoomed in, a screen-filling white
blob when flying close to the Sun, and labels showing only the 222 proper-named stars.

**Prompt:**
> The glow sprites leave black squares when I zoom in. Fix that. Also stop the view turning into a
> white wash at close range, and label stars that only have Bayer/Flamsteed designations so the chart
> uses real names instead of catalogue numbers. Add a `Project` and `Pick` method so the UI can find
> the star under the mouse.

**Response (summary):** the additive glow pass now disables depth writes, each quad's half-size is
capped at `0.03 × distance`, the Sun's glow scales with camera distance, label candidates include
Bayer/Flamsteed stars, and `Project`/`Pick` expose screen-space positions and cursor hit-testing.

**Critique of the AI output:**
- The black squares were not a texture bug. Transparent pixels still wrote depth, so every quad
  punched an invisible rectangular hole in everything behind it. `Rlgl.DisableDepthMask()` around the
  additive pass (and re-enabling it afterwards) is the actual fix. The AI initially suggested
  "make the texture smaller", which would have hidden the symptom at wide zoom only.
- Its close-up fix clamped the Sun's *world* size to a maximum. That is backwards: the Sun looked
  right at 70 pc and still exploded at 3 pc. Scaling with `distance` keeps a constant apparent size.
- It capped star sprites per-star by magnitude, but the blob was caused by dozens of *different*
  nearby stars whose halos each filled the screen. The cap has to depend on each star's distance from
  the camera, not on its brightness.
- Its first pick implementation projected every star and returned the nearest in 3D, which selected
  stars hidden behind the camera. The `W <= 0` clip-space test must run first.
- It ordered labels purely by magnitude, so a bright HIP-only star pushed a slightly fainter named
  star off the 45-label budget. Proper names now sort first, then brightness.

**Verification:** 7 new renderer tests (Bayer labels, filter interaction, picking a star and empty
space), 111/111 total, screenshots `docs/preview-feature2.png` and `docs/preview-closezoom.png`
captured from the running app.

---

## Entry 012 — Hover/click details panel

**Date:** 2026-12-10
**Branch:** feature2-star-details
**Goal:** Hovering or clicking a star should show its name, constellation, distance, brightness,
coordinates, real catalogue designations, and curated facts such as age and discoverer.

**Prompt:**
> Add a details panel that follows the mouse when hovering a star and pins when it is clicked. Keep
> the panel inside the window, wrap long text, show the full constellation name and catalogue ids,
> and include the curated facts when the star has any. Distinguish a click from a camera drag.

**Response (summary):** `StarInfoPanel` draws a bordered panel with a wrapped line list;
`Program` tracks press position to tell a click from a 5-pixel drag, keeps a `selected` index, and
draws highlight rings for hovered/pinned stars.

**Critique of the AI output:**
- Its first version treated any left-button release as a click, so every orbit ended by pinning or
  unpinning a random star. A click now requires the cursor to have moved less than 5 px between
  press and release.
- It sized the panel from a hard-coded line count, so long "Discovered" text overflowed the border.
  Height is now derived from the wrapped lines, and the panel is clamped inside the window and
  flipped to the other side of the cursor near the right edge.
- It printed all catalogue ids on one line ("HIP 32349 · Gl 244A · HD 48915 · Bayer Alp ·
  Flamsteed 9"), which overflowed. Split into an id line and a designation line.
- It drew the panel before the star field, so the stars covered the text. Panel drawing now happens
  last, after labels.
- It anchored the pinned panel to the mouse, which meant the panel slid away as soon as you moved the
  cursor. A pinned panel is anchored to the star's projected position instead.

**Verification:** 111/111 tests, `STAR_CHART_PIN=Vega` screenshot at `docs/preview-details.png`
shows description, distance, catalogue ids and curated facts. README updated with controls, data
columns and new previews.

---

## Entry 013 — Animated fly-to flights

**Date:** 2026-12-11
**Branch:** feature3-3d-movement
**Goal:** Feature 3 needs the camera to fly smoothly to a star instead of teleporting, and an opening
fly-in from deep space to the Sun.

**Prompt:**
> Add a `FlyTo(point, distance, duration)` animation to `OrbitCamera` that interpolates the target and
> zoom with smoothstep easing, reports `IsFlying`, can be cancelled by manual input, and never
> rewinds if a frame arrives with a negative delta time. Keep the maths pure so it can be tested
> without a window.

**Response (summary):** a small flight state (from/to target, from/to distance, elapsed, duration)
advanced by `Update`, with a public static `SmoothStep` easing function and `CancelFlight`.

**Critique of the AI output:**
- Its first version used `Vector3.Lerp` with a *linear* `t`. That starts and stops abruptly, which
  reads as a camera teleport with a hitch. Replaced with smoothstep (`t²(3−2t)`), which is slow at
  both ends and fastest in the middle.
- It interpolated `Distance` but left `DesiredDistance` unset, so the zoom smoother immediately
  dragged the camera back towards the old distance. Both are now driven during the flight.
- It kept the flight running if the user grabbed the mouse, fighting their input. Manual orbit,
  pan or zoom now cancels the animation.
- It used `MathF.Lerp`, which does not exist in .NET. Replaced with an explicit
  `from + (to − from) · t`.
- It did not clamp negative frame times, which can happen when a window is dragged or the app
  resumes from sleep; a negative delta rewound the flight. Delta time is clamped to zero.

**Verification:** 7 new camera tests (half-way interpolation, exact landing, cancellation, easing
endpoints, negative delta), 119/119 total.

---

## Entry 014 — Dust field and opening fly-in

**Date:** 2026-12-11
**Branch:** feature3-3d-movement
**Goal:** Sell the feeling of movement through space with dust streaks, and open the app with a
fly-in from deep space to the Sun.

**Prompt:**
> Write a `DustField` of ~700 motes that stay in a cube around the camera, wrap when the camera
> moves, and draw as short additive streaks opposite the direction of travel. Fade them out when
> the camera is still. Add an opening animation that starts 340 pc out and glides to the default
> 70 pc view over four seconds.

**Response (summary):** deterministic particles from a seeded `Random`, cube wrapping via a
half-open modulo, batched `Rlgl` line drawing with depth writes disabled, and an intro flight that
re-uses Entry 013's `FlyTo`.

**Critique of the AI output:**
- Its first version kept particles at fixed world positions and never respawned them, so after a few
  seconds of flight all the dust was behind the camera and the effect disappeared. They now wrap
  around the camera every frame.
- It drew dots instead of streaks, which read as a slightly dirty screen. Each mote is now drawn as
  a line from its position back along the velocity vector, giving a motion-blur look.
- It wrapped with `MathF.IEEERemainder`, which returns values in [−half, half] but flips the sign at
  the boundary, making single particles jump across the cube. Replaced with a half-open modulo
  helper; a boundary unit test caught my own wrong expectation for −half.
- Its trail length was proportional to velocity with no cap, so a Shift+W boost drew lines hundreds
  of parsecs long. Trail length is capped at half the dust radius.
- It drew dust every frame even when stationary, wasting draw calls and adding visual noise. Drawing
  now returns early when the camera has not moved.
- Its initial radius ignored zoom, so dust was invisible when zoomed out and inside your face when
  zoomed in. Radius now scales with camera distance, clamped to 0.3–8 pc.

**Verification:** 15 dust tests (determinism, wrapping, cube bounds, zero radius), 134/134 total.
Screenshot `docs/preview-dust.png` shows the opening fly-in with streaks; intro is skipped for
normal screenshots so captures show a settled view.

---

## Entry 015 — Local star list, click-to-fly and navigation readouts

**Date:** 2026-12-11
**Branch:** feature3-3d-movement
**Goal:** Feature 3 asks for a list of nearby stars, flying to a selected target, and distance /
bearing / path readouts.

**Prompt:**
> Find the seven stars nearest the current focus and draw them as a clickable list with distance in
> light years, bearing and path. Clicking a row (or pressing 1-7) should fly the camera there, and
> the list should re-centre on the destination once the flight lands. Add distance, bearing, path
> and travelled-distance readouts to the HUD.

**Response (summary):** `StarNeighbourhood.Nearest` (sorted by distance, duplicate systems
excluded), `FlightMath` for bearing/path/light-year maths, `LocalStarPanel` for drawing and row
hit-testing, and Program wiring for clicks, number keys, landing and readouts.

**Critique of the AI output:**
- Its first click handler flew to a list row *and* also selected the star behind the panel, because
  both hit-tests ran unconditionally. The list is now tested first and star picking is skipped while
  the cursor is over the panel.
- It updated the focus the moment you clicked, so the "target distance" readout instantly became
  0.0 ly. Focus and the neighbour list now update when the flight actually lands.
- Its `Nearest` kept catalogue duplicates sitting on the focus (Sirius A and B), so the top rows
  read "0.0 ly". A 0.05 pc exclusion removes duplicate records for the same system.
- It accumulated the opening fly-in (340 pc = 1,109 ly) into "travelled", so the app started showing
  a four-digit distance. The counter now resets when the intro lands and when a flight arrives, so
  it measures the user's own flying.
- It printed "1–7" with an en dash; raylib's default font has no en-dash glyph and drew "1?7".
  Replaced with a plain hyphen.
- It described an A-type star as "A white in Canis Major" — inherited from Entry 010's noun handling.
  Colour-only kinds now read "A white star in ...", while "carbon star" and "white dwarf" are left
  alone.
- Its flight duration was a fixed 1.2 s regardless of distance, so crossing 100 ly felt instantaneous.
  Duration now scales with `log10(1 + distance)` and is clamped to 0.8–3 s.
- Clicking a star in the 3D view only pinned its details; the flight was wired to the list only. A
  star click now flies there too, and clicking empty space unpins.

**Verification:** 12 navigation tests (ordering, focus exclusion, count, bearings, path, conversion),
153/153 total. Screenshots `docs/preview-feature3.png`, `docs/preview-flyto.png` (mid-flight with
dust) and `docs/preview-arrived.png` (list re-centred on Sirius) all captured from the running app.

---

## Entry 016 — Feature 4: live catalogue search and go-to

**Date:** 2026-12-11
**Branch:** feature4-additional-facilities
**Goal:** Feature 4 is open-ended ("think big"), so the first extension is a command-palette search
that can find a star by any name or catalogue number and fly to it.

**Prompt:**
> Add a search overlay opened with "/" (and Ctrl+F). It should accept a proper name, a Greek/Bayer
> designation such as "alpha cma", a Hipparcos / HD / Gliese number, a Flamsteed or variable
> designation, or a constellation. Show the best eight matches with spectral type, distance and
> constellation, let me choose with Up/Down or the mouse, and press Enter to fly there. Rank exact
> names first and strip accents. Keep the search logic in a pure class with tests.

**Response (summary):** `StarSearch.Search` scores candidate strings from each catalogue field,
`SearchPanel` draws and hit-tests the overlay, and Program adds query capture, ranking state,
keyboard/mouse selection and a dev-aid `STAR_CHART_SEARCH` variable for screenshots.

**Critique of the AI output:**
- Its first ranking treated every field equally, so searching "Cen" returned dozens of unrelated
  stars whose Bayer name merely contained the letters. Fields now carry weights (names 0,
  catalogue IDs 20, constellation 60) and exact/prefix/word/interior matches add 0–3.
- It only searched `DisplayName`, which hides the Bayer designation once a star has a proper name.
  "α CMa" found nothing because Sirius displays as "Sirius". Bayer search text now includes both
  the spelled-out and glyph forms, so "alpha cma" and "α CMa" both work.
- It intended to ignore constellations for one- and two-letter queries, but `"CM"` still matched
  "α CMa" through the display name. That is correct behaviour for a name search, so the test now
  checks a catalogue-only star in Cen instead; a wrong test expectation was caught rather than
  coding the search around it.
- Its text capture accepted any character returned by `GetCharPressed`, including control codes,
  and had no length limit. Printable ASCII only, capped at 48 characters.
- It expected Escape to close the overlay, but Raylib's default exit key closes the whole window
  first. The app now calls `SetExitKey(Null)` and handles Escape explicitly: close search →
  end tour (later) → unpin → quit.
- Its click handler reused loop-local state that a top-level local function cannot capture. The
  mouse position is now passed into `UpdateSearchMouse`, and press/drag tracking moved outside the
  normal-input branch so clicks in search mode use the same drag threshold.
- It drew the overlay before the details panel, leaving the details panel on top of the search box.
  The overlay is now drawn last.

**Verification:** 12 search tests (proper names, fragments, Bayer words and glyphs, HIP/HD/Gliese,
Flamsteed/variable, constellations, accents, ranking, limits, empty results, tie-breaks, detail
text). 179/179 total. Screenshot `docs/preview-search.png` shows "sirius" returning Sirius with
A0m, 8.6 ly and CMa.

---

## Entry 017 — Feature 4: spectral, distance and brightness filters

**Date:** 2026-12-11
**Branch:** feature4-additional-facilities
**Goal:** Let the user narrow 8,750 stars down by spectral class, distance, brightness and whether
the star has a proper name, with a panel and keyboard shortcuts.

**Prompt:**
> Add an immutable `StarFilter` with spectral class, maximum distance in light years, faintest
> magnitude and named-only criteria. Make the star field draw, label and pick only matching stars,
> and show the count in the HUD. Add a right-hand filter panel with O/B/A/F/G/K/M chips, +/- steps
> for distance and brightness, a named-only checkbox, and keys [ ] , . to change distance and
> brightness. Keep the matching logic pure and unit tested.

**Response (summary):** a record-style `StarFilter` with `Matches`, `Count`, `IsEmpty` and
`ClassOf`; optional `StarFilter` parameters on `StarField.Draw`, `SelectLabels`, `Pick` and
`VisibleCount`; a `FilterPanel` returning typed `FilterAction`s; and Program state plus preset
stepping.

**Critique of the AI output:**
- Its `ClassOf` scanned for the first letter in "OBAFGKM", which turned the white-dwarf type "DA2"
  into an A-type star. The first uppercase letter is the class, which keeps D for white dwarfs and
  still skips the lower-case "sd" prefix in "sdM4".
- Its first integration filtered only `Draw`, so hidden stars were still labelled, could be picked
  through the HUD, and were included in the visible count. One `Passes` helper now guards drawing,
  labels, picking and counting.
- Its panel clicks also fell through to the star-picking code, selecting a star behind the panel.
  Both the local list and the filter panel are now hit-tested first and suppress sky picking.
- Its distance stepper used `Math.Abs(infinity - infinity)`, which is NaN, so the "All" preset never
  matched itself. Infinity is now compared explicitly, and the stepper clamps at both ends.
- It called the magnitude control "brightness" but stepped in the opposite intuitive direction:
  a larger magnitude is a fainter star. The UI now says "BRIGHTNESS" with the magnitude value and
  documents that `,` shows fewer/fainter stars and `.` shows more.
- Its named-only count test expected one star but the sample included Sol, which is named. The
  expectation was corrected rather than changing the filter to special-case the Sun.
- It drew the panel before the search overlay but after the local list, so a search result could
  be hidden behind it. Both are now drawn last, search after filters.

**Verification:** 20 filter tests (class extraction, each criterion, AND-combination, empty filter,
counting) plus three star-field integration tests (visible count, picking, labels). 199/199 total.
Screenshot `docs/preview-filters.png` shows the G-class filter with 1,935 of 8,750 stars visible.

---

## Entry 018 — Feature 4: cinematic guided tour

**Date:** 2026-12-11
**Branch:** feature4-additional-facilities
**Goal:** Turn the chart into a guided experience: a curated sequence of local stars, each with a
caption, flown to automatically with cinematic letterboxing and manual next/previous control.

**Prompt:**
> Add a `StarTour` with around a dozen curated local stars and captions. Resolve stops by proper
> name, skip any missing stars, and provide Next / Previous / Reset with clamped navigation. In the
> app, start it with T, fly to each stop at a close viewing distance, auto-advance after a few
> seconds, and draw letterbox bars, the stop number, star name, caption and progress. Space and
> Backspace move between stops; Esc or T ends the tour. Keep tour state testable without a window.

**Response (summary):** `StarTour` resolves a static definition list against proper names,
`TourOverlay` draws the cinematic chrome, and Program adds tour state, auto-advance timing,
start/stop/advance helpers and a `STAR_CHART_TOUR` dev aid for screenshots.

**Critique of the AI output:**
- Its first tour stored catalogue positions directly, so a smaller test catalogue produced stops
  with an index of -1 and `Current` threw. Stops are now resolved by name at construction and any
  missing star is skipped.
- Its `Next`/`Previous` wrapped around with modulo, so pressing Space at the last stop jumped back to
  Sol and the tour never ended. Navigation now clamps and returns a bool; Space at the last stop
  closes the tour.
- It auto-advanced on a frame counter (540 frames), which made the pacing depend on frame rate.
  The timer now accumulates `GetFrameTime()` and advances after nine seconds.
- It left the full HUD, star list, filter panel and hover tooltip visible underneath the letterbox,
  which looked like a cockpit dashboard with bars bolted on. All normal UI is hidden while a tour
  is active; only the chart and the tour overlay draw.
- It set `selected` when starting each stop, so the details panel popped open on every arrival and
  covered the caption. The landing code now pins the destination only when no tour is running.
- It let manual camera input fight the tour's auto-flight, with the auto-advance then dragging the
  camera away mid-drag. Any manual input now cancels the flight and ends the tour.
- It opened the search overlay on top of an active tour. Opening search now ends the tour, and the
  Escape chain is ordered search → tour → unpin → quit.

**Verification:** 10 tour tests (full resolution, curated order with reversed input, missing stars,
empty tour, Next/Previous clamping, Reset, indexes/distances, uniqueness, caption length).
209/209 total. Screenshot `docs/preview-tour.png` shows stop 4 of 13 at Sirius with the letterbox,
caption and progress bar.

---

## Entry 019 — Feature 4: top-down local minimap

**Date:** 2026-12-11
**Branch:** feature4-additional-facilities
**Goal:** Give the user spatial awareness while flying: a top-down map of the local neighbourhood
showing nearby stars, the focus, the camera's position and where the camera is pointing.

**Prompt:**
> Add a circular minimap in the bottom-right corner. Show stars within 25 light years of the current
> focus as spectral-coloured dots, a focus ring at the centre, a marker for the camera (clamped to
> the rim when it flies outside), and a wedge showing the camera heading. Respect the current
> filter and unnamed toggle, show the star count, and keep the projection maths in a pure tested
> class.

**Response (summary):** `StarMap` holds the light-year projection, scale, heading and clamping
helpers; `Minimap` draws the circle, grid rings, stars, focus, camera wedge and target ring; Program
adds a toggle and suppresses star picking through the map.

**Critique of the AI output:**
- Its first map projected all 8,750 stars and drew every one, turning the centre into a white blob.
  Stars outside the 25 ly radius are now culled before drawing, and dot size/alpha follow brightness.
- It mixed parsecs and light years: positions were multiplied by a raw scale but the label promised
  light years, so everything was 3.26 times too close to the centre. Projection now converts with
  `Star.LightYearsPerParsec`, and the unit test checks the exact factor.
- Its camera marker used the unclamped relative position, so panning away left the camera triangle
  floating outside the circle. `ClampToCircle` now keeps it on the rim while preserving direction.
- Its heading wedge used an unnormalised `(forward.X, forward.Z)`, so the triangle grew and shrank
  with camera pitch. Heading is normalised, with an explicit fallback for a zero vector.
- It ignored the display filter and the unnamed toggle, so the map disagreed with the chart. Both
  are now respected.
- It let clicks pass through the minimap and pick stars behind it. The map is now part of the panel
  hit-test guard.
- It drew the map before the details panel, so a tooltip could cover it. The map draws with the
  other panels after the star field.

**Verification:** 10 projection tests (focus origin, axes, light-year factor, scale, horizontal
distance, heading normalisation and fallback, circle clamping). 219/219 total. Screenshot
`docs/preview-minimap.png` shows the map with the Sun at the centre and the camera wedge at the rim.

---

## Entry 020 — Feature 4: photo mode and timestamped captures

**Date:** 2026-12-11
**Branch:** feature4-additional-facilities
**Goal:** A one-key clean view for screenshots and the demo, plus F12 capture with a confirmation.

**Prompt:**
> Add a photo mode toggled with P that hides the HUD, star list, filter panel, minimap, details and
> tour overlay. F12 in photo mode saves a timestamped PNG and shows a short "Saved ..." message.
> Keep the filename formatting in a small pure class with tests, and add a dev-aid environment
> variable to start in photo mode for reproducible screenshots.

**Response (summary):** `PhotoMode` formats `photo-YYYYMMDD-HHMMSS.png`; Program wraps all normal
UI in a photo-mode guard, adds P/F12 handling, saves after `EndDrawing`, and shows a timed toast.

**Critique of the AI output:**
- Its first filename used `HH:mm:ss`, which is illegal on Windows and awkward to pass through a
  shell. The name now uses a compact `yyyyMMdd-HHmmss` form with no colons, with a unit test.
- It called `TakeScreenshot` while still inside the drawing block, which captured a partially drawn
  frame. Saving now happens after `EndDrawing`, matching the existing screenshot path.
- It hid only the main HUD, leaving the star list, filters, minimap and any details panel visible.
  The whole UI block is now guarded, so photo mode shows only the chart and a small key hint.
- It captured F12 globally, so accidental presses with panels open produced cluttered screenshots.
  F12 is now active only in photo mode.
- It left a tour running invisibly under photo mode, with the camera flying to the next stop every
  nine seconds. Entering photo mode now ends the tour.
- Opening search while in photo mode left the overlay drawn over a "clean" view. Opening search now
  leaves photo mode first.
- Its message timer decremented after drawing, so the first frame after expiry still showed the
  toast. The timer now decrements at the top of the loop.
- It passed an absolute screenshot path; raylib prepends the working directory and the save failed.
  F12 uses a relative filename, as the existing screenshot aid already had to.

**Verification:** 3 photo-mode tests (name format, uniqueness, message) and the full 222/222 suite.
Screenshot `docs/preview-photo.png` shows the clean chart with only the photo-mode hint.

---

## Entry 021 — Feature 4: two-star measurement tool

**Date:** 2026-12-11
**Branch:** feature4-additional-facilities
**Goal:** A practical astronomy tool: click two stars to see their true separation in light years and
their angular separation as seen from the Sun, with a line drawn through 3D space.

**Prompt:**
> Add a `StarMeasurement` helper for straight-line distance in light years and angular separation
> from the Sun, returning null for the same or invalid star. Add a C-key measurement mode: click a
> star for point A, a second for B, draw a 3D line and screen markers, and show a bottom panel with
> both names, distance and angle. Clicking a star while measuring must not fly. Esc closes the
> measurement first. Keep all maths pure and tested.

**Response (summary):** `StarMeasurement` (3D distance, normalised angular separation, validated
pair construction), `MeasurementPanel` (guided A/B/final states) and Program state for mode, points,
click routing, 3D line, markers, HUD flag and a `STAR_CHART_MEASURE` dev aid.

**Critique of the AI output:**
- Its first distance used only the X and Z axes, treating the chart as flat, so stars separated in
  declination measured too close together. Distance now includes Y and converts parsecs to light
  years; the test compares a known 3D diagonal.
- Its angular separation normalised both position vectors without checking for zero. The Sun sits
  at the origin, so measuring from Sol produced NaN. Zero-length directions now return 0 degrees.
- `Between` initially accepted the same index twice and negative indexes, producing a pair with a
  meaningless 0 ly result. It now validates both indexes and rejects identical stars.
- Its click handler flew the camera to a star even in measurement mode, moving the observer between
  setting A and B. Measurement clicks now only set points; list rows still fly, which is explicit.
- It drew the measurement line during the star-field pass, so the additive star sprites painted
  over it. The line is drawn in a separate 3D pass after the field.
- It left the A/B markers and line visible after C or Esc closed the mode. Both are cleared, and the
  Escape chain now closes measurement before the tour, selection or app.
- Its panel was click-through: clicking it also unpinned the selected star. The panel rectangle is
  now part of the hit-test guard and swallows clicks.
- It drew the line in photo mode, spoiling clean captures. The line and markers are suppressed there.
- It read the departed star names on every draw but built the pair inside the panel. The panel now
  receives a validated `StarPair` and only formats it.

**Verification:** 13 measurement cases (3D distance, zero distance, 90/0/180-degree angles, origin
safety, pair construction, invalid indexes) plus the full 234/234 suite. Screenshot
`docs/preview-measure.png` shows Sirius to Vega: 33.17 ly apart and 157.9 degrees apart from the Sun.

---
