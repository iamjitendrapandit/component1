# AI Programming Log — Component 1

Complete log of every prompt sent to the AI and a record of every response. The code produced is
reproduced in full in Appendix A. Entries are added **at the time of each commit**, newest at the
bottom.

How to read this log (and how it follows the brief):
- Prompts are quoted in full.
- The AI's prose responses are recorded as key points; the raw chat text was long and repetitive.
  The code it produced is reproduced in full in Appendix A, and every change is visible in git.
- Each entry states what was asked, what came back, what was **wrong** with it, and what was changed.
- Entries are written when the work is committed, not retrospectively, and the dates match the
  commit timestamps.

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

## Entry 022 — Final audit against the Component 1 brief

**Date:** 2026-12-11
**Branch:** assessment-readiness
**Goal:** Re-read the Component 1 brief (PDF), check every deliverable, correct the CRN, and prepare
the repository to be made public without leaking personal data.

**Prompt:**
> Read the attached Advanced Software Engineering assignment PDF, but only the Component 1 star
> chart part. Compare every requirement against the repository and list anything missing. Fix what
> can be fixed honestly. Update the CRN to 15783. Prepare the repo for going public by removing
> sensitive information from the commit history, and push everything to GitHub.

**Review findings and response:**
- The code, branches, feature commits, README, both AI logs, tests and previews were present.
- The CRN in the README and demo script was an earlier value; corrected to `15783`.
- The demo script did not show the compulsory **Google Demo Form** submission and email receipt. A
  dedicated segment was added, including the two-part recording note needed because the form asks
  for the YouTube URL.
- The demo script did not explicitly demonstrate fixing an AI coding issue. A segment now opens
  `StarMap.ProjectLightYears`, explains the parsec/light-year bug, and runs the test that guards it.
- The branch `feature3-3d-movement` did not exactly match the brief's `feature3-3d_movement`; an
  alias branch with the exact name was created at the same commit.
- README now adds the repository URL, an explicit "no game engine" statement, the AI tool and model,
  and a submission checklist covering the Google Form, MyBeckett and the final commit.
- The commit author/committer email was the personal Gmail address on every commit. All refs were
  rewritten to the GitHub noreply address `173138908+iamjitendrapandit@users.noreply.github.com`,
  preserving the author name, dates and commit messages. No tokens, passwords, phone numbers or
  local absolute paths were found in the history.
- The four facilities are now integrated through genuine GitHub pull requests to `main` (#2–#5),
  and the audit changes are delivered through pull request #6. The merge commits are titled
  `Feature 1 Star Chart`, `Feature 2 3D Visualisation`, `Feature 3 3D movement` and
  `Feature 4 Additional`, matching the brief.

**Critique of the process:**
- The four facilities had originally been merged into `main` with local `--no-ff` merge commits.
  The brief requires a pull request per facility, so during the audit the integration was replayed:
  `main` was reset to the initial commit, each facility branch was rebased onto the new `main`, and
  each was merged through the GitHub PR interface. The feature commits, their authors and their
  original dates are untouched; only the integration merge commits are new (2026-12-12) and the
  branches were force-pushed. This records the integration honestly rather than fabricating feature
  work. The `feature2-*` sub-facility branches were rebased the same way and merged locally with their
  original merge messages, because the brief asks for a PR per facility, not per sub-facility.
- The first version of the audit checklist treated the 50 pc catalogue cut as 50 light years and
  wrongly marked Aldebaran as absent. The unit conversion was checked against the data and corrected
  in the domain log.
- The first CRN edit touched only the README and left the old value in the demo script. A search
  across the working tree and history found the stale value and fixed both.
- The first plan was to replace the author email in new commits only. That would have left the
  personal address in every earlier object, so the whole history was rewritten instead and the old
  refs force-pushed.
- The demo script was written before the brief was re-read; it covered the features but not the
  compulsory form/receipt or the live bug-fix explanation. Both are now first-class segments rather
  than an afterthought.

**Verification:** full solution still builds and 234/234 tests pass after the documentation and
branch changes. `git log` shows the noreply address on every commit, and the working tree contains
no personal email, token, phone number or absolute home-directory path.

---

# Appendix A — Full source code as committed

The brief asks for the prompts and the code generated. Each entry above records the prompt, the
review and the critique. This appendix reproduces the complete final implementation that those
prompts produced, so the log and the repository can be read together. The code below is the version
that passed the 234 tests.

## Contents

- `StarChart.slnx`
- `src/StarChart/Data/Constellations.cs`
- `src/StarChart/Data/StarFacts.cs`
- `src/StarChart/Models/Star.cs`
- `src/StarChart/Models/StarCollection.cs`
- `src/StarChart/Models/StarDescription.cs`
- `src/StarChart/Navigation/StarFilter.cs`
- `src/StarChart/Navigation/StarMap.cs`
- `src/StarChart/Navigation/StarMeasurement.cs`
- `src/StarChart/Navigation/StarNeighbourhood.cs`
- `src/StarChart/Navigation/StarSearch.cs`
- `src/StarChart/Navigation/StarTour.cs`
- `src/StarChart/Program.cs`
- `src/StarChart/Rendering/DustField.cs`
- `src/StarChart/Rendering/FilterPanel.cs`
- `src/StarChart/Rendering/LocalStarPanel.cs`
- `src/StarChart/Rendering/MeasurementPanel.cs`
- `src/StarChart/Rendering/Minimap.cs`
- `src/StarChart/Rendering/OrbitCamera.cs`
- `src/StarChart/Rendering/PhotoMode.cs`
- `src/StarChart/Rendering/SearchPanel.cs`
- `src/StarChart/Rendering/SpectralColours.cs`
- `src/StarChart/Rendering/StarField.cs`
- `src/StarChart/Rendering/StarInfoPanel.cs`
- `src/StarChart/Rendering/TourOverlay.cs`
- `src/StarChart/StarChart.csproj`
- `tests/StarChart.Tests/ConstellationsTests.cs`
- `tests/StarChart.Tests/DustFieldTests.cs`
- `tests/StarChart.Tests/NavigationTests.cs`
- `tests/StarChart.Tests/OrbitCameraTests.cs`
- `tests/StarChart.Tests/PhotoModeTests.cs`
- `tests/StarChart.Tests/SpectralColoursTests.cs`
- `tests/StarChart.Tests/StarChart.Tests.csproj`
- `tests/StarChart.Tests/StarCollectionTests.cs`
- `tests/StarChart.Tests/StarDataFileTests.cs`
- `tests/StarChart.Tests/StarDescriptionTests.cs`
- `tests/StarChart.Tests/StarFactsTests.cs`
- `tests/StarChart.Tests/StarFieldTests.cs`
- `tests/StarChart.Tests/StarFilterTests.cs`
- `tests/StarChart.Tests/StarMapTests.cs`
- `tests/StarChart.Tests/StarMeasurementTests.cs`
- `tests/StarChart.Tests/StarSearchTests.cs`
- `tests/StarChart.Tests/StarTests.cs`
- `tests/StarChart.Tests/StarTourTests.cs`

### `StarChart.slnx`

```xml
<Solution>
  <Folder Name="/src/">
    <Project Path="src/StarChart/StarChart.csproj" />
  </Folder>
  <Folder Name="/tests/">
    <Project Path="tests/StarChart.Tests/StarChart.Tests.csproj" />
  </Folder>
</Solution>
```

### `src/StarChart/Data/Constellations.cs`

```csharp
namespace StarChart.Data;

/// <summary>
/// Full IAU constellation names for the three-letter abbreviations used in the star catalogue.
/// </summary>
public static class Constellations
{
    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["And"] = "Andromeda",
        ["Ant"] = "Antlia",
        ["Aps"] = "Apus",
        ["Aqr"] = "Aquarius",
        ["Aql"] = "Aquila",
        ["Ara"] = "Ara",
        ["Ari"] = "Aries",
        ["Aur"] = "Auriga",
        ["Boo"] = "Boötes",
        ["Cae"] = "Caelum",
        ["Cam"] = "Camelopardalis",
        ["Cnc"] = "Cancer",
        ["CVn"] = "Canes Venatici",
        ["CMa"] = "Canis Major",
        ["CMi"] = "Canis Minor",
        ["Cap"] = "Capricornus",
        ["Car"] = "Carina",
        ["Cas"] = "Cassiopeia",
        ["Cen"] = "Centaurus",
        ["Cep"] = "Cepheus",
        ["Cet"] = "Cetus",
        ["Cha"] = "Chamaeleon",
        ["Cir"] = "Circinus",
        ["Col"] = "Columba",
        ["Com"] = "Coma Berenices",
        ["CrA"] = "Corona Australis",
        ["CrB"] = "Corona Borealis",
        ["Crv"] = "Corvus",
        ["Crt"] = "Crater",
        ["Cru"] = "Crux",
        ["Cyg"] = "Cygnus",
        ["Del"] = "Delphinus",
        ["Dor"] = "Dorado",
        ["Dra"] = "Draco",
        ["Equ"] = "Equuleus",
        ["Eri"] = "Eridanus",
        ["For"] = "Fornax",
        ["Gem"] = "Gemini",
        ["Gru"] = "Grus",
        ["Her"] = "Hercules",
        ["Hor"] = "Horologium",
        ["Hya"] = "Hydra",
        ["Hyi"] = "Hydrus",
        ["Ind"] = "Indus",
        ["Lac"] = "Lacerta",
        ["Leo"] = "Leo",
        ["LMi"] = "Leo Minor",
        ["Lep"] = "Lepus",
        ["Lib"] = "Libra",
        ["Lup"] = "Lupus",
        ["Lyn"] = "Lynx",
        ["Lyr"] = "Lyra",
        ["Men"] = "Mensa",
        ["Mic"] = "Microscopium",
        ["Mon"] = "Monoceros",
        ["Mus"] = "Musca",
        ["Nor"] = "Norma",
        ["Oct"] = "Octans",
        ["Oph"] = "Ophiuchus",
        ["Ori"] = "Orion",
        ["Pav"] = "Pavo",
        ["Peg"] = "Pegasus",
        ["Per"] = "Perseus",
        ["Phe"] = "Phoenix",
        ["Pic"] = "Pictor",
        ["Psc"] = "Pisces",
        ["PsA"] = "Piscis Austrinus",
        ["Pup"] = "Puppis",
        ["Pyx"] = "Pyxis",
        ["Ret"] = "Reticulum",
        ["Sge"] = "Sagitta",
        ["Sgr"] = "Sagittarius",
        ["Sco"] = "Scorpius",
        ["Scl"] = "Sculptor",
        ["Sct"] = "Scutum",
        ["Ser"] = "Serpens",
        ["Sex"] = "Sextans",
        ["Tau"] = "Taurus",
        ["Tel"] = "Telescopium",
        ["Tri"] = "Triangulum",
        ["TrA"] = "Triangulum Australe",
        ["Tuc"] = "Tucana",
        ["UMa"] = "Ursa Major",
        ["UMi"] = "Ursa Minor",
        ["Vel"] = "Vela",
        ["Vir"] = "Virgo",
        ["Vol"] = "Volans",
        ["Vul"] = "Vulpecula",
    };

    /// <summary>Returns the full constellation name, or <c>null</c> when the abbreviation is unknown.</summary>
    public static string? FullName(string? abbreviation)
    {
        if (string.IsNullOrWhiteSpace(abbreviation))
        {
            return null;
        }

        return Names.TryGetValue(abbreviation.Trim(), out var name) ? name : null;
    }

    /// <summary>Number of constellations in the map.</summary>
    public static int Count => Names.Count;
}
```

### `src/StarChart/Data/StarFacts.cs`

```csharp
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StarChart.Data;

/// <summary>
/// Curated facts (age, discoverer, notes) for well-known stars, loaded from
/// <c>data/star-facts.json</c>.
/// </summary>
public sealed class StarFacts
{
    private static readonly StarFacts EmptyInstance = new(new Dictionary<string, StarFact>(StringComparer.OrdinalIgnoreCase));
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly Dictionary<string, StarFact> _facts;

    private StarFacts(Dictionary<string, StarFact> facts) => _facts = facts;

    /// <summary>An empty fact set, used when no fact file is available.</summary>
    public static StarFacts Empty => EmptyInstance;

    /// <summary>Number of curated stars.</summary>
    public int Count => _facts.Count;

    /// <summary>Loads facts from a JSON file. Returns <see cref="Empty"/> if the file is missing or invalid.</summary>
    public static StarFacts Load(string path)
    {
        if (!File.Exists(path))
        {
            return Empty;
        }

        try
        {
            using var stream = File.OpenRead(path);
            var file = JsonSerializer.Deserialize<FactFile>(stream, Options);
            var facts = new Dictionary<string, StarFact>(StringComparer.OrdinalIgnoreCase);
            foreach (var fact in file?.Stars ?? [])
            {
                if (!string.IsNullOrWhiteSpace(fact.Name))
                {
                    facts[fact.Name.Trim()] = fact;
                }
            }

            return new StarFacts(facts);
        }
        catch (JsonException)
        {
            return Empty;
        }
    }

    /// <summary>Looks up facts for a star by its proper name.</summary>
    public bool TryGet(string? name, out StarFact fact)
    {
        fact = default!;
        return !string.IsNullOrWhiteSpace(name) && _facts.TryGetValue(name.Trim(), out fact!);
    }

    private sealed class FactFile
    {
        [JsonPropertyName("stars")]
        public List<StarFact>? Stars { get; set; }
    }
}

/// <summary>Curated facts about one named star.</summary>
public sealed class StarFact
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("age")]
    public string? Age { get; set; }

    [JsonPropertyName("discovered")]
    public string? Discovered { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }
}
```

### `src/StarChart/Models/Star.cs`

```csharp
namespace StarChart.Models;

/// <summary>
/// A single star loaded from the HYG catalogue.
/// Positions are stored in the equatorial Cartesian frame, in parsecs, with the Sun at the origin.
/// </summary>
public sealed class Star
{
    /// <summary>Number of light years in one parsec.</summary>
    public const double LightYearsPerParsec = 3.26156;

    private static readonly Dictionary<string, string> GreekLetters = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Alp"] = "α", ["Bet"] = "β", ["Gam"] = "γ", ["Del"] = "δ", ["Eps"] = "ε",
        ["Zet"] = "ζ", ["Eta"] = "η", ["The"] = "θ", ["Iot"] = "ι", ["Kap"] = "κ",
        ["Lam"] = "λ", ["Mu"] = "μ", ["Nu"] = "ν", ["Xi"] = "ξ", ["Omi"] = "ο",
        ["Pi"] = "π", ["Rho"] = "ρ", ["Sig"] = "σ", ["Tau"] = "τ", ["Ups"] = "υ",
        ["Phi"] = "φ", ["Chi"] = "χ", ["Psi"] = "ψ", ["Ome"] = "ω",
    };

    private static readonly Dictionary<char, char> SuperscriptDigits = new()
    {
        ['0'] = '⁰', ['1'] = '¹', ['2'] = '²', ['3'] = '³', ['4'] = '⁴',
        ['5'] = '⁵', ['6'] = '⁶', ['7'] = '⁷', ['8'] = '⁸', ['9'] = '⁹',
    };

    /// <summary>HYG catalogue record id.</summary>
    public required int Id { get; init; }

    /// <summary>Proper name in common use (for example "Sirius"), or <c>null</c> if the star has none.</summary>
    public string? ProperName { get; init; }

    /// <summary>Hipparcos catalogue number, or <c>null</c>.</summary>
    public string? HipparcosId { get; init; }

    /// <summary>Gliese catalogue designation such as "Gl 551", or <c>null</c>.</summary>
    public string? GlieseId { get; init; }

    /// <summary>Henry Draper catalogue number, or <c>null</c>.</summary>
    public string? HenryDraperId { get; init; }

    /// <summary>Variable-star designation such as "RR" (combined with the constellation), or <c>null</c>.</summary>
    public string? VariableDesignation { get; init; }

    /// <summary>Bayer designation such as "Alp-2", or <c>null</c>.</summary>
    public string? Bayer { get; init; }

    /// <summary>Flamsteed number such as "52", or <c>null</c>.</summary>
    public string? Flamsteed { get; init; }

    /// <summary>IAU constellation abbreviation such as "Cen", or <c>null</c>.</summary>
    public string? Constellation { get; init; }

    /// <summary>Spectral type such as "G2V". Empty when unknown.</summary>
    public string SpectralType { get; init; } = string.Empty;

    /// <summary>Distance from the Sun in parsecs.</summary>
    public double DistanceParsecs { get; init; }

    /// <summary>Apparent visual magnitude (lower is brighter).</summary>
    public double ApparentMagnitude { get; init; }

    /// <summary>B−V colour index, when known.</summary>
    public double? ColourIndex { get; init; }

    /// <summary>Right ascension in degrees.</summary>
    public double RightAscensionDeg { get; init; }

    /// <summary>Declination in degrees.</summary>
    public double DeclinationDeg { get; init; }

    /// <summary>Cartesian x coordinate in parsecs.</summary>
    public double X { get; init; }

    /// <summary>Cartesian y coordinate in parsecs.</summary>
    public double Y { get; init; }

    /// <summary>Cartesian z coordinate in parsecs.</summary>
    public double Z { get; init; }

    /// <summary>Distance from the Sun in light years.</summary>
    public double DistanceLightYears => DistanceParsecs * LightYearsPerParsec;

    /// <summary>True when the star has a genuine proper name.</summary>
    public bool HasProperName => !string.IsNullOrWhiteSpace(ProperName);

    /// <summary>
    /// The name to display: the proper name if one exists, otherwise a catalogue designation
    /// generated from the Bayer / Flamsteed / Hipparcos / Gliese data, falling back to the HYG id.
    /// </summary>
    public string DisplayName => HasProperName ? ProperName!.Trim() : GenerateCatalogueName();

    /// <summary>
    /// Builds a designation for a star that has no proper name. Catalogue data is preferred so the
    /// generated name stays stable and traceable; the HYG id is used only as a last resort.
    /// </summary>
    private string GenerateCatalogueName()
    {
        if (!string.IsNullOrWhiteSpace(Bayer) && !string.IsNullOrWhiteSpace(Constellation))
        {
            return $"{GreekLetter(Bayer)} {Constellation}";
        }

        if (!string.IsNullOrWhiteSpace(Flamsteed) && !string.IsNullOrWhiteSpace(Constellation))
        {
            return $"{Flamsteed} {Constellation}";
        }

        if (!string.IsNullOrWhiteSpace(VariableDesignation) && !string.IsNullOrWhiteSpace(Constellation))
        {
            return $"{VariableDesignation} {Constellation}";
        }

        if (!string.IsNullOrWhiteSpace(HipparcosId))
        {
            return $"HIP {HipparcosId}";
        }

        if (!string.IsNullOrWhiteSpace(GlieseId))
        {
            return GlieseId!;
        }

        if (!string.IsNullOrWhiteSpace(HenryDraperId))
        {
            return $"HD {HenryDraperId}";
        }

        return $"HYG {Id}";
    }

    private static string GreekLetter(string bayer)
    {
        var parts = bayer.Split('-', StringSplitOptions.RemoveEmptyEntries);
        var letter = GreekLetters.TryGetValue(parts[0], out var greek) ? greek : parts[0];

        if (parts.Length > 1 && int.TryParse(parts[1], out var component) && component > 0)
        {
            var superscript = new string(
                component.ToString().Select(d => SuperscriptDigits.GetValueOrDefault(d, d)).ToArray());
            return letter + superscript;
        }

        return letter;
    }
}
```

### `src/StarChart/Models/StarCollection.cs`

```csharp
using System.Globalization;
using System.Text;

namespace StarChart.Models;

/// <summary>
/// An immutable collection of stars loaded from a catalogue CSV file, with lookup and filtering helpers.
/// </summary>
public sealed class StarCollection
{
    private readonly List<Star> _stars;
    private readonly Dictionary<string, Star> _byName;

    private StarCollection(List<Star> stars)
    {
        _stars = stars;
        _byName = new Dictionary<string, Star>(StringComparer.OrdinalIgnoreCase);
        foreach (var star in stars)
        {
            _byName.TryAdd(star.DisplayName, star);
            if (star.HasProperName)
            {
                _byName.TryAdd(star.ProperName!.Trim(), star);
            }
        }
    }

    /// <summary>All loaded stars.</summary>
    public IReadOnlyList<Star> Stars => _stars;

    /// <summary>Number of stars in the collection.</summary>
    public int Count => _stars.Count;

    /// <summary>Loads a star catalogue from a CSV file on disk.</summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidDataException">The file is not a valid star catalogue.</exception>
    public static StarCollection Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Star catalogue not found: {path}", path);
        }

        using var reader = new StreamReader(path);
        return FromCsv(reader);
    }

    /// <summary>Parses a star catalogue from CSV text.</summary>
    /// <exception cref="InvalidDataException">The header or a row is malformed.</exception>
    public static StarCollection FromCsv(TextReader reader)
    {
        var headerLine = reader.ReadLine();
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            throw new InvalidDataException("Star catalogue is empty — expected a header row.");
        }

        var header = SplitCsvLine(headerLine);
        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < header.Count; i++)
        {
            columns[header[i].Trim()] = i;
        }

        foreach (var required in new[] { "id", "dist_pc", "x_pc", "y_pc", "z_pc" })
        {
            if (!columns.ContainsKey(required))
            {
                throw new InvalidDataException($"Star catalogue header is missing the '{required}' column.");
            }
        }

        var stars = new List<Star>();
        var lineNumber = 1;
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var fields = SplitCsvLine(line);
            stars.Add(ParseStar(fields, columns, lineNumber));
        }

        return new StarCollection(stars);
    }

    /// <summary>Returns stars that have a proper name.</summary>
    public IEnumerable<Star> WithProperName() => _stars.Where(s => s.HasProperName);

    /// <summary>Returns stars that have no proper name (they display a generated catalogue name).</summary>
    public IEnumerable<Star> WithoutProperName() => _stars.Where(s => !s.HasProperName);

    /// <summary>Finds a star by proper name or generated display name. Returns <c>null</c> when absent.</summary>
    public Star? FindByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return _byName.TryGetValue(name.Trim(), out var star) ? star : null;
    }

    /// <summary>Returns the star closest to the given 3D position in parsecs.</summary>
    public Star? NearestTo(double x, double y, double z)
    {
        Star? nearest = null;
        var best = double.MaxValue;

        foreach (var star in _stars)
        {
            var dx = star.X - x;
            var dy = star.Y - y;
            var dz = star.Z - z;
            var distanceSquared = dx * dx + dy * dy + dz * dz;

            if (distanceSquared < best)
            {
                best = distanceSquared;
                nearest = star;
            }
        }

        return nearest;
    }

    /// <summary>Returns stars no further away than the given distance in light years.</summary>
    public IEnumerable<Star> WithinLightYears(double lightYears) =>
        _stars.Where(s => s.DistanceLightYears <= lightYears);

    private static Star ParseStar(IReadOnlyList<string> fields, IReadOnlyDictionary<string, int> columns, int lineNumber)
    {
        return new Star
        {
            Id = (int)ParseDouble(fields, columns, "id", lineNumber),
            ProperName = Optional(fields, columns, "proper"),
            HipparcosId = Optional(fields, columns, "hip"),
            GlieseId = Optional(fields, columns, "gl"),
            HenryDraperId = Optional(fields, columns, "hd"),
            VariableDesignation = Optional(fields, columns, "var"),
            Bayer = Optional(fields, columns, "bayer"),
            Flamsteed = Optional(fields, columns, "flamsteed"),
            Constellation = Optional(fields, columns, "constellation"),
            SpectralType = Optional(fields, columns, "spect") ?? string.Empty,
            DistanceParsecs = ParseDouble(fields, columns, "dist_pc", lineNumber),
            ApparentMagnitude = ParseDouble(fields, columns, "mag", lineNumber, defaultValue: 0),
            ColourIndex = ParseOptionalDouble(fields, columns, "ci", lineNumber),
            RightAscensionDeg = ParseDouble(fields, columns, "ra_deg", lineNumber, defaultValue: 0),
            DeclinationDeg = ParseDouble(fields, columns, "dec_deg", lineNumber, defaultValue: 0),
            X = ParseDouble(fields, columns, "x_pc", lineNumber),
            Y = ParseDouble(fields, columns, "y_pc", lineNumber),
            Z = ParseDouble(fields, columns, "z_pc", lineNumber),
        };
    }

    private static string? Optional(IReadOnlyList<string> fields, IReadOnlyDictionary<string, int> columns, string column)
    {
        if (!columns.TryGetValue(column, out var index) || index >= fields.Count)
        {
            return null;
        }

        var value = fields[index].Trim();
        return value.Length == 0 ? null : value;
    }

    private static double ParseDouble(
        IReadOnlyList<string> fields,
        IReadOnlyDictionary<string, int> columns,
        string column,
        int lineNumber,
        double? defaultValue = null)
    {
        if (!columns.TryGetValue(column, out var index))
        {
            if (defaultValue is not null)
            {
                return defaultValue.Value;
            }

            throw new InvalidDataException($"Missing required column '{column}' on line {lineNumber}.");
        }

        var raw = index < fields.Count ? fields[index].Trim() : string.Empty;
        if (raw.Length == 0)
        {
            if (defaultValue is not null)
            {
                return defaultValue.Value;
            }

            throw new InvalidDataException($"Empty value for '{column}' on line {lineNumber}.");
        }

        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidDataException($"Invalid number '{raw}' for '{column}' on line {lineNumber}.");
        }

        return value;
    }

    private static double? ParseOptionalDouble(
        IReadOnlyList<string> fields,
        IReadOnlyDictionary<string, int> columns,
        string column,
        int lineNumber)
    {
        if (!columns.TryGetValue(column, out var index))
        {
            return null;
        }

        var raw = index < fields.Count ? fields[index].Trim() : string.Empty;
        if (raw.Length == 0)
        {
            return null;
        }

        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidDataException($"Invalid number '{raw}' for '{column}' on line {lineNumber}.");
        }

        return value;
    }

    /// <summary>Splits one CSV line, honouring double-quoted fields and escaped quotes.</summary>
    private static List<string> SplitCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields;
    }
}
```

### `src/StarChart/Models/StarDescription.cs`

```csharp
using StarChart.Data;

namespace StarChart.Models;

/// <summary>
/// Builds a one-sentence description of a star from its spectral type, luminosity class and
/// constellation, so every star in the catalogue has something meaningful to show on hover.
/// </summary>
public static class StarDescription
{
    /// <summary>Describes a star, for example "An orange giant in Scorpius, 63.7 ly from the Sun."</summary>
    public static string Describe(Star star)
    {
        if (star.DistanceParsecs <= 0.0001)
        {
            return "The Sun — our own star, at the origin of the chart.";
        }

        var constellation = Constellations.FullName(star.Constellation) ?? star.Constellation;
        var kind = Kind(star.SpectralType);
        var distance = star.DistanceLightYears.ToString("0.#");
        var place = string.IsNullOrWhiteSpace(constellation) ? "this region of space" : constellation;

        if (kind is null)
        {
            return $"A star in {place}, {distance} ly from the Sun.";
        }

        return $"{Article(kind)} in {place}, {distance} ly from the Sun.";
    }

    /// <summary>
    /// Turns a spectral type such as "K2IIIb" into a phrase like "orange giant", or <c>null</c>
    /// when the type is missing or unrecognised.
    /// </summary>
    public static string? Kind(string? spectralType)
    {
        if (string.IsNullOrWhiteSpace(spectralType))
        {
            return null;
        }

        var colour = Colour(spectralType);
        if (colour is null)
        {
            return null;
        }

        var luminosity = LuminosityClass(spectralType);
        if (luminosity is null)
        {
            // Some colour words are already nouns ("carbon star", "white dwarf").
            return colour.EndsWith("star", StringComparison.Ordinal) || colour.EndsWith("dwarf", StringComparison.Ordinal)
                ? colour
                : $"{colour} star";
        }

        // "main-sequence" is an adjective, so it needs the noun to read naturally.
        return luminosity == "main-sequence"
            ? $"{colour} main-sequence star"
            : $"{colour} {luminosity}";
    }

    /// <summary>Colour word for the first recognised spectral class letter, or <c>null</c>.</summary>
    public static string? Colour(string? spectralType)
    {
        if (string.IsNullOrWhiteSpace(spectralType))
        {
            return null;
        }

        // Ignore luminosity prefixes such as "sd" in "sdM4" or "DA" in white-dwarf types.
        foreach (var c in spectralType.ToUpperInvariant())
        {
            switch (c)
            {
                case 'O':
                case 'B':
                    return "blue";
                case 'A':
                    return "white";
                case 'F':
                    return "yellow-white";
                case 'G':
                    return "yellow";
                case 'K':
                    return "orange";
                case 'M':
                    return "red";
                case 'L':
                case 'T':
                    return "brown dwarf";
                case 'C':
                    return "carbon star";
                case 'S':
                    return "red";
                case 'D':
                    return "white dwarf";
            }
        }

        return null;
    }

    /// <summary>
    /// Parses the luminosity class (I, II, III, IV, V, VI) out of a spectral type. Longer Roman
    /// numerals are checked first so "III" is not mistaken for "II" or "I".
    /// </summary>
    public static string? LuminosityClass(string? spectralType)
    {
        if (string.IsNullOrWhiteSpace(spectralType))
        {
            return null;
        }

        var upper = spectralType.ToUpperInvariant();
        if (upper.Contains("III"))
        {
            return "giant";
        }

        if (upper.Contains("IV"))
        {
            return "subgiant";
        }

        if (upper.Contains("VI"))
        {
            return "subdwarf";
        }

        if (upper.Contains("II"))
        {
            return "bright giant";
        }

        // Supergiants are written Ia, Iab or Ib, so check those before the main sequence.
        if (upper.Contains("IA") || upper.Contains("IB"))
        {
            return "supergiant";
        }

        // A trailing "I" (not part of III/II/IV/VI) marks a supergiant.
        if (upper.EndsWith('I'))
        {
            return "supergiant";
        }

        if (upper.Contains('V'))
        {
            return "main-sequence";
        }

        return null;
    }

    private static string Article(string phrase) =>
        "AEIOU".Contains(char.ToUpperInvariant(phrase[0])) ? $"An {phrase}" : $"A {phrase}";
}
```

### `src/StarChart/Navigation/StarFilter.cs`

```csharp
using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>
/// A display filter over the loaded catalogue: spectral class, maximum distance, faintest
/// magnitude and proper-name-only. The default instance matches every star.
/// </summary>
public sealed record StarFilter
{
    /// <summary>Maximum distance from the Sun in light years. Positive infinity means no limit.</summary>
    public double MaxDistanceLightYears { get; init; } = double.PositiveInfinity;

    /// <summary>Faintest apparent magnitude to show (larger numbers are fainter). 20 means all.</summary>
    public double MaxMagnitude { get; init; } = 20.0;

    /// <summary>Only show stars with a proper name.</summary>
    public bool NamedOnly { get; init; }

    /// <summary>Restrict to one spectral class (O B A F G K M, or D / C / S etc.), or all.</summary>
    public char? SpectralClass { get; init; }

    /// <summary>True when the filter has no effect.</summary>
    public bool IsEmpty =>
        double.IsPositiveInfinity(MaxDistanceLightYears) &&
        MaxMagnitude >= 20.0 &&
        !NamedOnly &&
        SpectralClass is null;

    /// <summary>Returns true when a star passes every active criterion.</summary>
    public bool Matches(Star star)
    {
        if (NamedOnly && !star.HasProperName)
        {
            return false;
        }

        if (star.DistanceLightYears > MaxDistanceLightYears)
        {
            return false;
        }

        if (star.ApparentMagnitude > MaxMagnitude)
        {
            return false;
        }

        if (SpectralClass is char wanted && ClassOf(star.SpectralType) != wanted)
        {
            return false;
        }

        return true;
    }

    /// <summary>Number of stars in the collection that pass this filter.</summary>
    public int Count(StarCollection stars)
    {
        if (IsEmpty)
        {
            return stars.Count;
        }

        var count = 0;
        foreach (var star in stars.Stars)
        {
            if (Matches(star))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// The spectral class letter for a type string. The first uppercase letter is the class, which
    /// skips lower-case prefixes such as "sd" in "sdM4" and still returns D for white dwarfs and C
    /// for carbon stars.
    /// </summary>
    public static char? ClassOf(string? spectralType)
    {
        if (string.IsNullOrWhiteSpace(spectralType))
        {
            return null;
        }

        foreach (var character in spectralType)
        {
            if (char.IsUpper(character))
            {
                return character;
            }
        }

        return null;
    }
}
```

### `src/StarChart/Navigation/StarMap.cs`

```csharp
using System.Numerics;
using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>
/// Pure top-down projection helpers for the minimap. The map looks down the Y axis: +X is right
/// and +Z is down the screen, so the chart's equatorial plane reads as a map.
/// </summary>
public static class StarMap
{
    /// <summary>Projects a world point onto the map in light-year units, relative to the focus.</summary>
    public static Vector2 ProjectLightYears(Vector3 world, Vector3 focus, float scale)
    {
        var x = (world.X - focus.X) * (float)Star.LightYearsPerParsec;
        var z = (world.Z - focus.Z) * (float)Star.LightYearsPerParsec;
        return new Vector2(x * scale, z * scale);
    }

    /// <summary>Pixels per light year for a map of the given radius.</summary>
    public static float ScaleFor(float radiusPixels, float rangeLightYears) =>
        rangeLightYears <= 0f ? 0f : radiusPixels / rangeLightYears;

    /// <summary>Horizontal distance from the focus in light years, ignoring the Y axis.</summary>
    public static double HorizontalDistanceLightYears(Vector3 world, Vector3 focus)
    {
        var dx = (world.X - focus.X) * Star.LightYearsPerParsec;
        var dz = (world.Z - focus.Z) * Star.LightYearsPerParsec;
        return Math.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>
    /// The camera's heading on the map as a unit vector, where +X is right and +Z is down. A
    /// zero-length heading falls back to "north" (up the screen) so the marker never becomes NaN.
    /// </summary>
    public static Vector2 Heading(Vector3 forward)
    {
        var heading = new Vector2(forward.X, forward.Z);
        return heading.LengthSquared() < 1e-8f ? new Vector2(0f, -1f) : Vector2.Normalize(heading);
    }

    /// <summary>Clamps a map point inside the circular map, keeping its direction.</summary>
    public static Vector2 ClampToCircle(Vector2 point, float radius)
    {
        var length = point.Length();
        return length <= radius || length < 1e-6f ? point : point * (radius / length);
    }
}
```

### `src/StarChart/Navigation/StarMeasurement.cs`

```csharp
using System.Numerics;
using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>A measured pair: two stars, their separation and the angle between them from the Sun.</summary>
public readonly record struct StarPair(
    int FirstIndex,
    string FirstName,
    int SecondIndex,
    string SecondName,
    double DistanceLightYears,
    double AngularSeparationDegrees);

/// <summary>Pure distance and angular-separation maths for the measurement tool.</summary>
public static class StarMeasurement
{
    /// <summary>Straight-line separation between two catalogue entries, in light years.</summary>
    public static double DistanceLightYears(Star first, Star second)
    {
        var dx = second.X - first.X;
        var dy = second.Y - first.Y;
        var dz = second.Z - first.Z;
        return Math.Sqrt(dx * dx + dy * dy + dz * dz) * Star.LightYearsPerParsec;
    }

    public static double DistanceLightYears(Vector3 first, Vector3 second) =>
        Vector3.Distance(first, second) * Star.LightYearsPerParsec;

    /// <summary>
    /// Angle between the two stars as seen from the Sun, in degrees. Stars at the origin (such as
    /// the Sun itself) have no direction, so the result is defined as zero instead of NaN.
    /// </summary>
    public static double AngularSeparationDegrees(Star first, Star second)
    {
        var a = new Vector3((float)first.X, (float)first.Y, (float)first.Z);
        var b = new Vector3((float)second.X, (float)second.Y, (float)second.Z);

        if (a.LengthSquared() < 1e-12f || b.LengthSquared() < 1e-12f)
        {
            return 0;
        }

        var cosine = Math.Clamp(Vector3.Dot(Vector3.Normalize(a), Vector3.Normalize(b)), -1f, 1f);
        return Math.Acos(cosine) * (180.0 / Math.PI);
    }

    /// <summary>
    /// Builds a measurement for two valid, distinct catalogue indexes. Returns <c>null</c> for an
    /// invalid pair or when both clicks land on the same star.
    /// </summary>
    public static StarPair? Between(IReadOnlyList<Star> stars, int firstIndex, int secondIndex)
    {
        if (firstIndex < 0 || secondIndex < 0 ||
            firstIndex >= stars.Count || secondIndex >= stars.Count ||
            firstIndex == secondIndex)
        {
            return null;
        }

        var first = stars[firstIndex];
        var second = stars[secondIndex];
        return new StarPair(
            firstIndex,
            first.DisplayName,
            secondIndex,
            second.DisplayName,
            DistanceLightYears(first, second),
            AngularSeparationDegrees(first, second));
    }
}
```

### `src/StarChart/Navigation/StarNeighbourhood.cs`

```csharp
using System.Numerics;
using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>One nearby star, with its distance and chart angles seen from a focus point.</summary>
public sealed record Neighbour(
    int Index,
    string Name,
    double DistanceLightYears,
    double BearingDegrees,
    double PathDegrees);

/// <summary>
/// Finds the stars nearest to a focus point, for the local star list. Distances and angles are
/// computed in the chart's equatorial Cartesian frame (X toward RA 0h, Z toward RA 6h, Y north).
/// </summary>
public static class StarNeighbourhood
{
    /// <summary>
    /// Returns up to <paramref name="count"/> stars nearest to <paramref name="focus"/>, ordered by
    /// distance. Stars at the focus — including duplicate catalogue entries for the same system —
    /// are excluded.
    /// </summary>
    public static IReadOnlyList<Neighbour> Nearest(
        StarCollection stars,
        Vector3 focus,
        int count = 7)
    {
        if (count <= 0 || stars.Count == 0)
        {
            return Array.Empty<Neighbour>();
        }

        var candidates = new List<(int Index, Vector3 Delta, double Distance)>(stars.Count);
        for (var i = 0; i < stars.Count; i++)
        {
            var star = stars.Stars[i];
            var delta = new Vector3((float)star.X, (float)star.Y, (float)star.Z) - focus;
            var distance = delta.Length();
            // HYG contains duplicate records for some systems (for example Sirius A and B),
            // which would otherwise appear as 0 ly neighbours of themselves.
            if (distance < 0.05f)
            {
                continue;
            }

            candidates.Add((i, delta, distance));
        }

        return candidates
            .OrderBy(candidate => candidate.Distance)
            .Take(count)
            .Select(candidate => new Neighbour(
                candidate.Index,
                stars.Stars[candidate.Index].DisplayName,
                candidate.Distance * Star.LightYearsPerParsec,
                FlightMath.BearingDegrees(candidate.Delta),
                FlightMath.PathDegrees(candidate.Delta)))
            .ToArray();
    }
}

/// <summary>Pure helpers for the distance, bearing and path readouts.</summary>
public static class FlightMath
{
    /// <summary>
    /// Horizontal bearing in degrees, measured from the +X axis towards +Z, normalised to 0–360.
    /// </summary>
    public static double BearingDegrees(Vector3 delta)
    {
        var degrees = Math.Atan2(delta.Z, delta.X) * (180.0 / Math.PI);
        return (degrees + 360.0) % 360.0;
    }

    /// <summary>Angle above the X–Z plane in degrees, in the range −90 to +90.</summary>
    public static double PathDegrees(Vector3 delta)
    {
        var length = delta.Length();
        if (length < 1e-9f)
        {
            return 0.0;
        }

        return Math.Asin(Math.Clamp(delta.Y / length, -1f, 1f)) * (180.0 / Math.PI);
    }

    /// <summary>Straight-line distance between two points in parsecs, converted to light years.</summary>
    public static double DistanceLightYears(Vector3 from, Vector3 to) =>
        Vector3.Distance(from, to) * Star.LightYearsPerParsec;
}
```

### `src/StarChart/Navigation/StarSearch.cs`

```csharp
using System.Globalization;
using System.Text;
using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>One search result: the star's index, its display name, and context for the list row.</summary>
public sealed record SearchHit(int Index, string Name, string Detail, int Score, double Magnitude);

/// <summary>
/// Free-text search over the loaded catalogue. Matches proper names, generated designations,
/// Greek-letter Bayer names ("alpha cma"), catalogue numbers (HIP / HD / Gliese), Flamsteed
/// numbers and constellations. Results are ranked by field importance, match type and brightness.
/// </summary>
public static class StarSearch
{
    private const int NameWeight = 0;
    private const int CatalogueWeight = 20;
    private const int ConstellationWeight = 60;

    private static readonly Dictionary<string, string> BayerGlyphMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Alp"] = "α", ["Bet"] = "β", ["Gam"] = "γ", ["Del"] = "δ", ["Eps"] = "ε",
        ["Zet"] = "ζ", ["Eta"] = "η", ["The"] = "θ", ["Iot"] = "ι", ["Kap"] = "κ",
        ["Lam"] = "λ", ["Mu"] = "μ", ["Nu"] = "ν", ["Xi"] = "ξ", ["Omi"] = "ο",
        ["Pi"] = "π", ["Rho"] = "ρ", ["Sig"] = "σ", ["Tau"] = "τ", ["Ups"] = "υ",
        ["Phi"] = "φ", ["Chi"] = "χ", ["Psi"] = "ψ", ["Ome"] = "ω",
    };

    private static readonly Dictionary<string, string> BayerWordMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Alp"] = "alpha", ["Bet"] = "beta", ["Gam"] = "gamma", ["Del"] = "delta",
        ["Eps"] = "epsilon", ["Zet"] = "zeta", ["Eta"] = "eta", ["The"] = "theta",
        ["Iot"] = "iota", ["Kap"] = "kappa", ["Lam"] = "lambda", ["Mu"] = "mu",
        ["Nu"] = "nu", ["Xi"] = "xi", ["Omi"] = "omicron", ["Pi"] = "pi",
        ["Rho"] = "rho", ["Sig"] = "sigma", ["Tau"] = "tau", ["Ups"] = "upsilon",
        ["Phi"] = "phi", ["Chi"] = "chi", ["Psi"] = "psi", ["Ome"] = "omega",
    };

    /// <summary>
    /// Returns up to <paramref name="limit"/> stars matching <paramref name="query"/>, best match
    /// first. An empty or whitespace-only query returns no results.
    /// </summary>
    public static IReadOnlyList<SearchHit> Search(
        IReadOnlyList<Star> stars, string? query, int limit = 8)
    {
        if (limit <= 0 || stars.Count == 0)
        {
            return Array.Empty<SearchHit>();
        }

        var needle = Normalise(query);
        if (needle.Length == 0)
        {
            return Array.Empty<SearchHit>();
        }

        var hits = new List<SearchHit>();
        for (var i = 0; i < stars.Count; i++)
        {
            var star = stars[i];
            var score = Score(star, needle);
            if (score < 0)
            {
                continue;
            }

            hits.Add(new SearchHit(
                i,
                star.DisplayName,
                Detail(star),
                score,
                star.ApparentMagnitude));
        }

        return hits
            .OrderBy(hit => hit.Score)
            .ThenBy(hit => hit.Magnitude)
            .ThenBy(hit => hit.Name, StringComparer.OrdinalIgnoreCase)
            .Take(Math.Min(limit, 20))
            .ToArray();
    }

    private static int Score(Star star, string needle)
    {
        var best = int.MaxValue;

        // Proper names and generated designations. The display name also covers Bayer/Flamsteed
        // forms such as "α CMa", so searching the glyph works too.
        Consider(star.ProperName, needle, NameWeight, ref best);
        Consider(star.DisplayName, needle, NameWeight, ref best);
        Consider(BayerSearchText(star), needle, NameWeight, ref best);

        // Flamsteed + constellation ("52 Ori") and the variable designation ("RR Lyr").
        if (!string.IsNullOrWhiteSpace(star.Flamsteed) && !string.IsNullOrWhiteSpace(star.Constellation))
        {
            Consider($"{star.Flamsteed} {star.Constellation}", needle, CatalogueWeight, ref best);
        }

        if (!string.IsNullOrWhiteSpace(star.VariableDesignation) && !string.IsNullOrWhiteSpace(star.Constellation))
        {
            Consider($"{star.VariableDesignation} {star.Constellation}", needle, CatalogueWeight, ref best);
        }

        // Catalogue identifiers, with and without their prefix, so "32349" and "HIP 32349"
        // both work.
        if (!string.IsNullOrWhiteSpace(star.HipparcosId))
        {
            Consider($"HIP {star.HipparcosId}", needle, CatalogueWeight, ref best);
            Consider(star.HipparcosId, needle, CatalogueWeight + 2, ref best);
        }

        if (!string.IsNullOrWhiteSpace(star.GlieseId))
        {
            Consider(star.GlieseId, needle, CatalogueWeight, ref best);
        }

        if (!string.IsNullOrWhiteSpace(star.HenryDraperId))
        {
            Consider($"HD {star.HenryDraperId}", needle, CatalogueWeight + 3, ref best);
            Consider(star.HenryDraperId, needle, CatalogueWeight + 5, ref best);
        }

        // Constellation-only searches are common ("Orion", "Cen"), but a one- or two-letter query
        // would match almost every star, so require at least three characters.
        if (needle.Length >= 3 && !string.IsNullOrWhiteSpace(star.Constellation))
        {
            Consider(star.Constellation, needle, ConstellationWeight, ref best);
        }

        return best == int.MaxValue ? -1 : best;
    }

    /// <summary>
    /// Scores one candidate string: exact match beats prefix, which beats a word prefix, which
    /// beats an interior match. <paramref name="best"/> keeps the lowest score seen.
    /// </summary>
    private static void Consider(string? text, string needle, int weight, ref int best)
    {
        var candidate = Normalise(text);
        if (candidate.Length == 0)
        {
            return;
        }

        int offset;
        if (candidate == needle)
        {
            offset = 0;
        }
        else if (candidate.StartsWith(needle, StringComparison.Ordinal))
        {
            offset = 1;
        }
        else if (candidate.Contains($" {needle}", StringComparison.Ordinal))
        {
            offset = 2;
        }
        else if (candidate.Contains(needle, StringComparison.Ordinal))
        {
            offset = 3;
        }
        else
        {
            return;
        }

        best = Math.Min(best, weight + offset);
    }

    private static string BayerSearchText(Star star)
    {
        if (string.IsNullOrWhiteSpace(star.Bayer))
        {
            return string.Empty;
        }

        var parts = star.Bayer.Split('-', StringSplitOptions.RemoveEmptyEntries);
        var word = BayerWordMap.TryGetValue(parts[0], out var mappedWord) ? mappedWord : parts[0];
        var glyph = BayerGlyphMap.TryGetValue(parts[0], out var mappedGlyph) ? mappedGlyph : parts[0];
        var component = parts.Length > 1 ? $" {parts[1]}" : string.Empty;
        var constellation = string.IsNullOrWhiteSpace(star.Constellation)
            ? string.Empty
            : $" {star.Constellation}";

        // Support both "alpha cma" and the glyph form "α CMa", because the chart labels unnamed
        // Bayer stars with the glyph.
        return $"{word}{component}{constellation} {glyph}{component}{constellation}";
    }

    private static string Detail(Star star)
    {
        var spectral = string.IsNullOrWhiteSpace(star.SpectralType) ? "unknown type" : star.SpectralType.Trim();
        var constellation = string.IsNullOrWhiteSpace(star.Constellation)
            ? string.Empty
            : $" · {star.Constellation}";
        return $"{spectral} · {star.DistanceLightYears:0.#} ly{constellation}";
    }

    /// <summary>Lower-cases, trims, collapses whitespace and strips accents for comparison.</summary>
    internal static string Normalise(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var decomposed = text.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var lastWasSpace = false;

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lowered = char.ToLowerInvariant(character);
            if (char.IsWhiteSpace(lowered))
            {
                if (builder.Length > 0 && !lastWasSpace)
                {
                    builder.Append(' ');
                }

                lastWasSpace = true;
                continue;
            }

            builder.Append(lowered);
            lastWasSpace = false;
        }

        return builder.ToString().TrimEnd();
    }
}
```

### `src/StarChart/Navigation/StarTour.cs`

```csharp
using StarChart.Models;

namespace StarChart.Navigation;

/// <summary>One stop on the guided tour, already resolved to a catalogue index.</summary>
public sealed record TourStop(int StarIndex, string StarName, string Caption, float ViewDistance);

/// <summary>
/// A curated cinematic tour of well-known local stars. Stops are resolved by proper name at
/// construction, so a smaller catalogue simply produces a shorter tour.
/// </summary>
public sealed class StarTour
{
    private static readonly (string Name, string Caption, float ViewDistance)[] Definitions =
    {
        ("Sol", "Home. Every position, distance and bearing in this chart is measured from the Sun.", 2.2f),
        ("Rigil Kentaurus", "The nearest Sun-like system. Its faint third member, Proxima Centauri, is the closest star of all.", 1.5f),
        ("Barnard's Star", "A red dwarf moving faster across our sky than any other star - over a degree every century.", 1.2f),
        ("Sirius", "The brightest star in the night sky: a hot white star orbited by a dense white-dwarf companion.", 1.4f),
        ("Procyon", "Only 11 light years away, Procyon is a binary whose white dwarf is slowly cooling.", 1.3f),
        ("Altair", "A fast spinner. Altair rotates once every nine hours, flattening it into an oblate spheroid.", 1.3f),
        ("Vega", "A young A-type star and a former pole star. Vega was first photographed in 1850.", 1.4f),
        ("Fomalhaut", "A young star with a striking dusty debris disc and at least one directly imaged planet.", 1.5f),
        ("Arcturus", "An orange giant that has swollen to roughly 25 times the Sun's diameter.", 1.6f),
        ("Capella", "A quadruple system: two yellow giants orbiting each other, plus a pair of red dwarfs.", 1.7f),
        ("Aldebaran", "The fiery eye of Taurus, an orange giant 65 light years from the Sun.", 1.6f),
        ("Regulus", "A blue-white star spinning so fast that it is close to breaking apart.", 1.4f),
        ("Achernar", "A hot B-type star and one of the most oblate stars known - its equator bulges hugely.", 1.5f),
    };

    private readonly TourStop[] _stops;

    public StarTour(IReadOnlyList<Star> stars)
    {
        var byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < stars.Count; index++)
        {
            var star = stars[index];
            if (star.HasProperName)
            {
                byName.TryAdd(star.ProperName!.Trim(), index);
            }
        }

        _stops = Definitions
            .Where(definition => byName.ContainsKey(definition.Name))
            .Select(definition => new TourStop(
                byName[definition.Name],
                stars[byName[definition.Name]].DisplayName,
                definition.Caption,
                definition.ViewDistance))
            .ToArray();

        Index = 0;
    }

    /// <summary>Resolved stops, in tour order.</summary>
    public IReadOnlyList<TourStop> Stops => _stops;

    public int Count => _stops.Length;

    public bool IsEmpty => _stops.Length == 0;

    /// <summary>Zero-based position in the tour.</summary>
    public int Index { get; private set; }

    public TourStop Current => _stops[Index];

    public bool IsFirst => Index == 0;

    public bool IsLast => Index >= _stops.Length - 1;

    /// <summary>Moves forward. Returns false when already at the last stop.</summary>
    public bool Next()
    {
        if (Index >= _stops.Length - 1)
        {
            return false;
        }

        Index++;
        return true;
    }

    /// <summary>Moves back. Returns false when already at the first stop.</summary>
    public bool Previous()
    {
        if (Index <= 0)
        {
            return false;
        }

        Index--;
        return true;
    }

    public void Reset() => Index = 0;
}
```

### `src/StarChart/Program.cs`

```csharp
﻿using System.Numerics;
using Raylib_cs;
using StarChart.Data;
using StarChart.Models;
using StarChart.Navigation;
using StarChart.Rendering;

const int ScreenWidth = 1440;
const int ScreenHeight = 900;

var dataPath = Path.Combine(AppContext.BaseDirectory, "data", "stars.csv");
var stars = StarCollection.Load(dataPath);
var facts = StarFacts.Load(Path.Combine(AppContext.BaseDirectory, "data", "star-facts.json"));
var field = new StarField(stars);
var camera = new OrbitCamera();
var dust = new DustField();

Console.WriteLine($"Loaded {field.StarCount} stars ({field.NamedCount} named) from {dataPath}");
Console.WriteLine($"Curated facts for {facts.Count} stars");

Raylib.InitWindow(ScreenWidth, ScreenHeight, "Star Chart — ASE Component 1");
Raylib.SetTargetFPS(60);

// Take over Escape: it closes the search overlay, ends the tour, unpins a star, or quits — in that
// order. Raylib's default exit key would quit during any of those.
Raylib.SetExitKey(KeyboardKey.Null);
var running = true;

var showUnnamed = true;
var showLabels = true;
var showGrid = false;
int? selected = null;

// Search overlay state.
var searchOpen = false;
var searchQuery = string.Empty;
var searchResults = new List<SearchHit>();
var searchHighlight = 0;

// Display filters. The presets give the +/- buttons and [ ] , . keys sensible steps.
var showFilters = false;
var showMinimap = true;
var filter = new StarFilter();
var distancePresets = new[] { 10.0, 25.0, 50.0, 100.0, 163.0, double.PositiveInfinity };
var magnitudePresets = new[] { 2.0, 4.0, 6.0, 8.0, 10.0, 12.0, 20.0 };

// Guided tour. The tour object tracks the stop; the timer auto-advances after a comfortable read.
StarTour? tour = null;
var tourElapsed = 0f;
const float TourStopSeconds = 9f;

// Photo mode hides every panel for clean captures; F12 saves a timestamped PNG.
var photoMode = false;
var photoRequested = false;
var photoMessage = string.Empty;
var photoMessageTimer = 0f;
var photoHintTimer = 0f;

// Measurement tool: click two stars to get their separation and angular separation from the Sun.
var measureMode = false;
int? measureFirst = null;
int? measureSecond = null;

// Navigation state: which star the local list is centred on, where we are flying to, and how far
// the camera has travelled since the last reset.
var focusIndex = SolIndex(stars);
int? targetIndex = null;
var travelledLightYears = 0.0;
var neighbours = StarNeighbourhood.Nearest(stars, PositionOf(stars, focusIndex), 7).ToList();

// Development aid: STAR_CHART_PIN=<star name> starts with that star's details pinned.
if (Environment.GetEnvironmentVariable("STAR_CHART_PIN") is { Length: > 0 } pinnedName)
{
    selected = Enumerable.Range(0, stars.Count)
        .Cast<int?>()
        .FirstOrDefault(index =>
            string.Equals(stars.Stars[index!.Value].DisplayName, pinnedName, StringComparison.OrdinalIgnoreCase));
}

// Distinguishes a click from a camera drag.
var pressPosition = Vector2.Zero;
var pressMoved = false;

// Development aid: STAR_CHART_ZOOM=<pc> starts at that zoom distance.
if (double.TryParse(Environment.GetEnvironmentVariable("STAR_CHART_ZOOM"), out var startZoom))
{
    camera.SetDistance((float)startZoom);
}

// Development aid: set STAR_CHART_SCREENSHOT=/path/shot.png to capture the rendered frame and exit.
var screenshotPath = Environment.GetEnvironmentVariable("STAR_CHART_SCREENSHOT");
var screenshotFrame = int.TryParse(
    Environment.GetEnvironmentVariable("STAR_CHART_SCREENSHOT_FRAME"), out var requestedFrame)
    ? requestedFrame
    : 45;
var forceIntro = Environment.GetEnvironmentVariable("STAR_CHART_INTRO") == "1";
var frame = 0;

// Opening fly-in: start far outside the local bubble and glide in to the Sun. Skipped for
// screenshots unless STAR_CHART_INTRO=1, so captures show the settled view.
if (forceIntro || string.IsNullOrEmpty(screenshotPath))
{
    camera.SetDistance(camera.MaxDistance - 60f);
    camera.FlyTo(Vector3.Zero, OrbitCamera.DefaultDistance, 4f);
}

var previousCameraPosition = camera.Position;

const int searchPanelX = (ScreenWidth - SearchPanel.Width) / 2;
const int searchPanelY = 118;
var filterX = ScreenWidth - FilterPanel.Width - 12;
const int filterY = 220;
const int mapX = ScreenWidth - Minimap.Size - 12;
const int mapY = ScreenHeight - Minimap.Size - 116;

const int measurePanelX = (ScreenWidth - MeasurementPanel.Width) / 2;
const int measurePanelY = ScreenHeight - 104 - MeasurementPanel.Height - 10;

// Development aid: STAR_CHART_FILTER=G opens the filter panel with that spectral class selected.
if (Environment.GetEnvironmentVariable("STAR_CHART_FILTER") is { Length: > 0 } filterAid)
{
    filter = filter with { SpectralClass = char.ToUpperInvariant(filterAid[0]) };
    showFilters = true;
}

// Development aid: STAR_CHART_SEARCH=<query> opens the search overlay pre-filled.
if (Environment.GetEnvironmentVariable("STAR_CHART_SEARCH") is { Length: > 0 } initialSearch)
{
    searchQuery = initialSearch;
    searchResults = StarSearch.Search(stars.Stars, searchQuery, 8).ToList();
    searchOpen = true;
}

// Development aid: STAR_CHART_FLY=<star name> starts a flight to that star, for demos/screenshots.
if (Environment.GetEnvironmentVariable("STAR_CHART_FLY") is { Length: > 0 } flyName)
{
    for (var i = 0; i < stars.Count; i++)
    {
        if (string.Equals(stars.Stars[i].DisplayName, flyName, StringComparison.OrdinalIgnoreCase))
        {
            FlyToStar(i);
            break;
        }
    }
}

// Development aid: STAR_CHART_TOUR=1 starts the guided tour; STAR_CHART_TOUR_STOP jumps ahead.
if (Environment.GetEnvironmentVariable("STAR_CHART_TOUR") == "1")
{
    tour = new StarTour(stars.Stars);
    if (!tour.IsEmpty)
    {
        tour.Reset();
        var stopAid = int.TryParse(Environment.GetEnvironmentVariable("STAR_CHART_TOUR_STOP"), out var requestedStop)
            ? Math.Clamp(requestedStop, 0, tour.Count - 1)
            : 0;
        for (var i = 0; i < stopAid && tour.Next(); i++)
        {
        }

        StartTourStop();
    }
    else
    {
        tour = null;
    }
}

// Development aid: STAR_CHART_PHOTO=1 launches in photo mode for screenshots.
if (Environment.GetEnvironmentVariable("STAR_CHART_PHOTO") == "1")
{
    photoMode = true;
    photoHintTimer = 4f;
}

// Development aid: STAR_CHART_MEASURE=Sirius,Vega opens a prepared measurement.
if (Environment.GetEnvironmentVariable("STAR_CHART_MEASURE") is { Length: > 0 } measureAid)
{
    var names = measureAid.Split(
        ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    if (names.Length > 0)
    {
        var first = FindStarIndex(names[0]);
        if (first >= 0)
        {
            measureFirst = first;
            measureMode = true;
        }
    }

    if (names.Length > 1)
    {
        var second = FindStarIndex(names[1]);
        if (second >= 0 && second != measureFirst)
        {
            measureSecond = second;
            measureMode = true;
        }
    }
}

while (running && !Raylib.WindowShouldClose())
{
    var dt = Raylib.GetFrameTime();
    var mouse = Raylib.GetMousePosition();
    photoMessageTimer = Math.Max(0f, photoMessageTimer - dt);
    photoHintTimer = Math.Max(0f, photoHintTimer - dt);

    if (Raylib.IsMouseButtonPressed(MouseButton.Left))
    {
        pressPosition = mouse;
        pressMoved = false;
    }

    if (Raylib.IsMouseButtonDown(MouseButton.Left) &&
        Vector2.Distance(mouse, pressPosition) > 5f)
    {
        pressMoved = true;
    }

    var boost = Raylib.IsKeyDown(KeyboardKey.LeftShift) || Raylib.IsKeyDown(KeyboardKey.RightShift)
        ? 5f
        : 1f;
    var moveSpeed = camera.Distance * 0.8f * dt * boost;

    if (searchOpen)
    {
        UpdateSearchKeyboard();
    }
    else
    {
    var manualInput = false;

    // Mouse: left drag orbits, right/middle drag pans the sky.
    if (Raylib.IsMouseButtonDown(MouseButton.Left))
    {
        var delta = Raylib.GetMouseDelta();
        camera.Orbit(-delta.X * 0.005f, delta.Y * 0.005f);
        manualInput = true;
    }

    if (Raylib.IsMouseButtonDown(MouseButton.Right) || Raylib.IsMouseButtonDown(MouseButton.Middle))
    {
        var delta = Raylib.GetMouseDelta();
        var panScale = camera.Distance * 0.0015f;
        camera.Pan(-delta.X * panScale, delta.Y * panScale);
        manualInput = true;
    }

    // Zoom: wheel, or Z / X keys.
    var wheel = Raylib.GetMouseWheelMove();
    if (wheel != 0)
    {
        camera.Zoom(wheel);
        manualInput = true;
    }

    if (Raylib.IsKeyDown(KeyboardKey.Z)) { camera.Zoom(12f * dt); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.X)) { camera.Zoom(-12f * dt); manualInput = true; }

    // Movement: WASD flies along the view, Q/E moves vertically, arrows pan.
    if (Raylib.IsKeyDown(KeyboardKey.W)) { camera.Move(moveSpeed, 0, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.S)) { camera.Move(-moveSpeed, 0, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.A)) { camera.Move(0, -moveSpeed, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.D)) { camera.Move(0, moveSpeed, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.Q)) { camera.Lift(moveSpeed); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.E)) { camera.Lift(-moveSpeed); manualInput = true; }

    if (Raylib.IsKeyDown(KeyboardKey.Up)) { camera.Pan(moveSpeed, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.Down)) { camera.Pan(-moveSpeed, 0); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.Left)) { camera.Pan(0, -moveSpeed); manualInput = true; }
    if (Raylib.IsKeyDown(KeyboardKey.Right)) { camera.Pan(0, moveSpeed); manualInput = true; }

    // Taking manual control interrupts an animated flight and ends the tour.
    if (manualInput)
    {
        camera.CancelFlight();
        tour = null;
    }

    if (Raylib.IsKeyPressed(KeyboardKey.R))
    {
        camera.Reset();
        focusIndex = SolIndex(stars);
        targetIndex = null;
        selected = null;
        travelledLightYears = 0;
        neighbours = StarNeighbourhood.Nearest(stars, PositionOf(stars, focusIndex), 7).ToList();
    }

    if (Raylib.IsKeyPressed(KeyboardKey.U)) showUnnamed = !showUnnamed;
    if (Raylib.IsKeyPressed(KeyboardKey.N)) showLabels = !showLabels;
    if (Raylib.IsKeyPressed(KeyboardKey.G)) showGrid = !showGrid;
    if (Raylib.IsKeyPressed(KeyboardKey.M)) showMinimap = !showMinimap;

    if (Raylib.IsKeyPressed(KeyboardKey.P))
    {
        photoMode = !photoMode;
        if (photoMode)
        {
            tour = null;
            photoHintTimer = 4f;
        }
    }

    if (photoMode && Raylib.IsKeyPressed(KeyboardKey.F12))
    {
        photoRequested = true;
    }

    if (Raylib.IsKeyPressed(KeyboardKey.C))
    {
        measureMode = !measureMode;
        if (!measureMode)
        {
            measureFirst = null;
            measureSecond = null;
        }
    }

    // Open the search palette. "/" is the quick key; Ctrl+F also works. Plain F toggles filters.
    var control = Raylib.IsKeyDown(KeyboardKey.LeftControl) || Raylib.IsKeyDown(KeyboardKey.RightControl);
    if (Raylib.IsKeyPressed(KeyboardKey.Slash) || (control && Raylib.IsKeyPressed(KeyboardKey.F)))
    {
        searchOpen = true;
        searchQuery = string.Empty;
        searchResults.Clear();
        searchHighlight = 0;
        tour = null;
        photoMode = false;
    }
    else if (Raylib.IsKeyPressed(KeyboardKey.F))
    {
        showFilters = !showFilters;
    }

    if (showFilters)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.LeftBracket)) StepDistance(-1);
        if (Raylib.IsKeyPressed(KeyboardKey.RightBracket)) StepDistance(1);
        if (Raylib.IsKeyPressed(KeyboardKey.Comma)) StepMagnitude(-1);
        if (Raylib.IsKeyPressed(KeyboardKey.Period)) StepMagnitude(1);
    }

    if (Raylib.IsKeyPressed(KeyboardKey.T))
    {
        if (tour is null)
        {
            StartTour();
            measureMode = false;
            measureFirst = null;
            measureSecond = null;
        }
        else
        {
            tour = null;
        }
    }

    if (tour is not null)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Space)) AdvanceTour(1);
        if (Raylib.IsKeyPressed(KeyboardKey.Backspace)) AdvanceTour(-1);
    }
    }

    var wasFlying = camera.IsFlying;
    camera.Update(dt);

    // Landing: centre the local list on the star we just flew to. The opening fly-in just resets
    // the travel counter so it measures the user's own flying.
    if (wasFlying && !camera.IsFlying)
    {
        if (targetIndex is int landedIndex)
        {
            focusIndex = landedIndex;
            selected = tour is null ? landedIndex : null;
            travelledLightYears = 0;
            neighbours = StarNeighbourhood.Nearest(stars, PositionOf(stars, focusIndex), 7).ToList();
            targetIndex = null;
        }
        else
        {
            travelledLightYears = 0;
        }
    }

    if (tour is not null)
    {
        tourElapsed += dt;
        if (tourElapsed >= TourStopSeconds)
        {
            if (!tour.Next())
            {
                tour = null;
            }
            else
            {
                StartTourStop();
            }
        }
    }

    var cameraPosition = camera.Position;
    var velocity = cameraPosition - previousCameraPosition;
    previousCameraPosition = cameraPosition;
    travelledLightYears += velocity.Length() * Star.LightYearsPerParsec;
    var dustRadius = Math.Clamp(camera.Distance * 0.09f, 0.3f, 8f);
    dust.Update(cameraPosition, dustRadius);

    int? hovered = null;
    const int listX = 12;
    var listY = 220;
    int? listHover = null;

    if (searchOpen)
    {
        UpdateSearchMouse(mouse);
    }
    else
    {
    // Panels take priority over the sky: stars behind them are not picked, and clicks change
    // filters or fly to a list row.
    var listBounds = LocalStarPanel.Bounds(listX, listY, neighbours.Count);
    var overList = Raylib.CheckCollisionPointRec(mouse, listBounds);
    var overFilters = showFilters && Raylib.CheckCollisionPointRec(mouse, FilterPanel.Bounds(filterX, filterY));
    var overMap = showMinimap && Raylib.CheckCollisionPointRec(mouse, Minimap.Bounds(mapX, mapY));
    var measureVisible = measureMode || (measureFirst is not null && measureSecond is not null);
    var overMeasure = measureVisible && Raylib.CheckCollisionPointRec(mouse, MeasurementPanel.Bounds(measurePanelX, measurePanelY));
    listHover = LocalStarPanel.HitTest(mouse, listX, listY, neighbours.Count);

    hovered = overList || overFilters || overMap || overMeasure || tour is not null
        ? null
        : field.Pick(camera.Camera, mouse, ScreenWidth, ScreenHeight, showUnnamed, filter: filter);

    if (Raylib.IsMouseButtonReleased(MouseButton.Left) && !pressMoved)
    {
        if (overFilters)
        {
            ApplyFilterAction(FilterPanel.HitTest(mouse, filterX, filterY));
        }
        else if (overMeasure)
        {
            // The panel is read-only; clicking it should not change the selection.
        }
        else if (listHover is int row)
        {
            FlyToStar(neighbours[row].Index);
        }
        else if (hovered is int picked)
        {
            if (measureMode)
            {
                UpdateMeasurement(picked);
            }
            else
            {
                FlyToStar(picked);
            }
        }
        else
        {
            selected = null;
        }
    }

    // Number keys 1–7 fly to the matching row without using the mouse.
    for (var i = 0; i < Math.Min(7, neighbours.Count); i++)
    {
        if (Raylib.IsKeyPressed((KeyboardKey)((int)KeyboardKey.One + i)))
        {
            FlyToStar(neighbours[i].Index);
        }
    }

    if (Raylib.IsKeyPressed(KeyboardKey.Escape))
    {
        if (photoMode)
        {
            photoMode = false;
        }
        else if (measureMode || measureFirst is not null || measureSecond is not null)
        {
            measureMode = false;
            measureFirst = null;
            measureSecond = null;
        }
        else if (tour is not null)
        {
            tour = null;
        }
        else if (selected is not null)
        {
            selected = null;
        }
        else
        {
            running = false;
        }
    }
    }

    Raylib.BeginDrawing();
    Raylib.ClearBackground(new Color(2, 3, 8, 255));

    if (showGrid)
    {
        Raylib.BeginMode3D(camera.Camera);
        Raylib.DrawGrid(40, 5);
        Raylib.EndMode3D();
    }

    Raylib.BeginMode3D(camera.Camera);
    dust.Draw(camera.Camera, velocity, (float)Raylib.GetTime());
    Raylib.EndMode3D();

    field.Draw(camera.Camera, showUnnamed, showLabels, (float)Raylib.GetTime(), filter);

    if (!photoMode && measureFirst is int lineFirst && measureSecond is int lineSecond)
    {
        Raylib.BeginMode3D(camera.Camera);
        Raylib.DrawLine3D(
            field.PositionOf(lineFirst),
            field.PositionOf(lineSecond),
            new Color(110, 220, 255, 255));
        Raylib.EndMode3D();
    }

    if (!photoMode)
    {
    if (tour is null)
    {
    // Highlight the star under the cursor, and any pinned star.
    if (hovered is int hoverIndex)
    {
        DrawRing(field.Project(camera.Camera, hoverIndex, ScreenWidth, ScreenHeight), new Color(255, 255, 255, 170));
    }

    if (selected is int selectedIndex)
    {
        DrawRing(field.Project(camera.Camera, selectedIndex, ScreenWidth, ScreenHeight), new Color(120, 200, 255, 255));
    }

    if (measureFirst is int markerFirst)
    {
        DrawMarker(field.Project(camera.Camera, markerFirst, ScreenWidth, ScreenHeight), "A", new Color(120, 220, 255, 255));
    }

    if (measureSecond is int markerSecond)
    {
        DrawMarker(field.Project(camera.Camera, markerSecond, ScreenWidth, ScreenHeight), "B", new Color(255, 190, 120, 255));
    }

    var focusStar = stars.Stars[focusIndex];
    var focusPosition = PositionOf(stars, focusIndex);
    var focusLine = $"Focus: {focusStar.DisplayName}   {FlightMath.DistanceLightYears(Vector3.Zero, focusPosition):0.0} ly from the Sun";
    var navLine =
        $"Bearing {FlightMath.BearingDegrees(focusPosition):0}°   Path {FlightMath.PathDegrees(focusPosition):+0;-0;0}°   Travelled {travelledLightYears:0.0} ly";

    var targetLine = "Click a star or list row to fly there";
    if (targetIndex is int readoutTarget)
    {
        var targetPosition = PositionOf(stars, readoutTarget);
        var delta = targetPosition - focusPosition;
        targetLine =
            $"Target: {stars.Stars[readoutTarget].DisplayName}   " +
            $"{FlightMath.DistanceLightYears(focusPosition, targetPosition):0.0} ly   " +
            $"bearing {FlightMath.BearingDegrees(delta):0}°   path {FlightMath.PathDegrees(delta):+0;-0;0}°";
    }

    DrawHud(camera, field, showUnnamed, showLabels, showGrid, showFilters, showMinimap, measureMode, boost > 1f, selected is not null, filter, focusLine, navLine, targetLine);

    int? activeRow = null;
    if (targetIndex is int activeTarget)
    {
        var row = neighbours.FindIndex(n => n.Index == activeTarget);
        if (row >= 0)
        {
            activeRow = row;
        }
    }

    LocalStarPanel.Draw(neighbours, focusStar.DisplayName, listX, listY, listHover, activeRow);

    if (showFilters)
    {
        FilterPanel.Draw(
            filter,
            field.VisibleCount(showUnnamed, filter),
            field.StarCount,
            filterX,
            filterY,
            mouse);
    }

    if (showMinimap)
    {
        Minimap.Draw(
            stars,
            field,
            camera.Camera,
            focusPosition,
            focusStar.DisplayName,
            mapX,
            mapY,
            showUnnamed,
            filter,
            targetIndex);
    }

    if (measureMode || (measureFirst is not null && measureSecond is not null))
    {
        var first = measureFirst is int firstIndex ? stars.Stars[firstIndex].DisplayName : null;
        var second = measureSecond is int secondIndex ? stars.Stars[secondIndex].DisplayName : null;
        var pair = measureFirst is int pairFirst && measureSecond is int pairSecond
            ? StarMeasurement.Between(stars.Stars, pairFirst, pairSecond)
            : null;

        MeasurementPanel.Draw(measureMode, first, second, pair, measurePanelX, measurePanelY);
    }

    var infoIndex = selected ?? hovered;
    if (infoIndex is int index && index >= 0 && index < field.StarCount)
    {
        var star = stars.Stars[index];
        var hasFacts = facts.TryGet(star.ProperName, out var fact);
        var anchor = hovered == index
            ? mouse
            : field.Project(camera.Camera, index, ScreenWidth, ScreenHeight) ?? mouse;

        StarInfoPanel.Draw(star, hasFacts ? fact : null, anchor, ScreenWidth, ScreenHeight);
    }
    }
    else
    {
        TourOverlay.Draw(tour, camera.IsFlying, tourElapsed);
    }
    }

    if (photoMode)
    {
        DrawPhotoOverlay(photoMessageTimer > 0f ? photoMessage : string.Empty, photoHintTimer > 0f);
    }

    if (searchOpen)
    {
        SearchPanel.Draw(searchQuery, searchResults, searchHighlight, mouse, searchPanelX, searchPanelY);
    }

    Raylib.EndDrawing();

    if (photoRequested)
    {
        var fileName = PhotoMode.FileName(DateTime.Now);
        Raylib.TakeScreenshot(fileName);
        photoMessage = PhotoMode.SavedMessage(fileName);
        photoMessageTimer = 3f;
        photoRequested = false;
    }

    frame++;
    if (!string.IsNullOrEmpty(screenshotPath) && frame == screenshotFrame)
    {
        Raylib.TakeScreenshot(screenshotPath);
        break;
    }
}

field.Dispose();
Raylib.CloseWindow();

static void DrawRing(Vector2? position, Color colour)
{
    if (position is not Vector2 p)
    {
        return;
    }

    Raylib.DrawCircleLines((int)p.X, (int)p.Y, 12f, colour);
    Raylib.DrawCircleLines((int)p.X, (int)p.Y, 13f, colour);
}

static void DrawHud(
    OrbitCamera camera,
    StarField field,
    bool showUnnamed,
    bool showLabels,
    bool showGrid,
    bool showFilters,
    bool showMinimap,
    bool measuring,
    bool boosting,
    bool hasSelection,
    StarFilter filter,
    string focusLine,
    string navLine,
    string targetLine)
{
    var visible = field.VisibleCount(showUnnamed, filter);
    var panel = new Color(0, 0, 0, 175);

    Raylib.DrawRectangle(12, 12, 560, 204, panel);
    Raylib.DrawText("3D Star Chart", 24, 22, 22, Color.RayWhite);
    Raylib.DrawText($"Stars: {visible} / {field.StarCount}   Named: {field.NamedCount}   Labelled: {field.LabelCandidateCount}", 24, 50, 16, Color.LightGray);
    Raylib.DrawText($"Zoom: {camera.Distance:0.0} pc   (target {camera.DesiredDistance:0.0})", 24, 72, 16, Color.LightGray);
    Raylib.DrawText(focusLine, 24, 94, 15, Color.SkyBlue);
    Raylib.DrawText(navLine, 24, 116, 15, Color.SkyBlue);
    Raylib.DrawText(targetLine, 24, 138, 14, new Color(255, 215, 150, 255));
    Raylib.DrawText($"FPS: {Raylib.GetFPS()}{(boosting ? "   BOOST x5" : string.Empty)}", 24, 160, 14, Color.DarkGray);

    var toggles = $"Unnamed {(showUnnamed ? "ON" : "OFF")}  |  Labels {(showLabels ? "ON" : "OFF")}  |  Grid {(showGrid ? "ON" : "OFF")}";
    var modes = $"Filters {(showFilters ? "ON" : "OFF")}  |  Map {(showMinimap ? "ON" : "OFF")}" +
                (measuring ? "  |  MEASURE" : string.Empty) +
                (hasSelection ? "  |  PINNED" : string.Empty);
    Raylib.DrawText(toggles, 24, 181, 13, Color.SkyBlue);
    Raylib.DrawText(modes, 24, 197, 13, Color.SkyBlue);

    Raylib.DrawRectangle(12, ScreenHeight - 104, 940, 92, panel);
    Raylib.DrawText("Click a star or list row to fly there   |   1-7: fly to a local star   |   R: reset", 24, ScreenHeight - 94, 16, Color.SkyBlue);
    Raylib.DrawText("Wheel or Z/X zoom   |   Left drag orbit   |   Right drag pan   |   Shift boost x5   |   Hover = details", 24, ScreenHeight - 70, 16, Color.LightGray);
    Raylib.DrawText("W/S fly   A/D strafe   Q/E up-down   Arrows pan   T tour   P photo   C measure   ESC quit", 24, ScreenHeight - 46, 16, Color.LightGray);
}

static Vector3 PositionOf(StarCollection stars, int index)
{
    var star = stars.Stars[index];
    return new Vector3((float)star.X, (float)star.Y, (float)star.Z);
}

static int SolIndex(StarCollection stars) =>
    Enumerable.Range(0, stars.Count).First(index => stars.Stars[index].DisplayName == "Sol");

int FindStarIndex(string name)
{
    for (var i = 0; i < stars.Count; i++)
    {
        if (string.Equals(stars.Stars[i].DisplayName, name, StringComparison.OrdinalIgnoreCase))
        {
            return i;
        }
    }

    return -1;
}

void UpdateMeasurement(int picked)
{
    if (measureFirst is null || measureSecond is not null)
    {
        measureFirst = picked;
        measureSecond = null;
    }
    else if (picked == measureFirst)
    {
        measureFirst = null;
    }
    else
    {
        measureSecond = picked;
    }
}

static void DrawMarker(Vector2? position, string label, Color colour)
{
    if (position is not Vector2 point)
    {
        return;
    }

    Raylib.DrawCircleLines((int)point.X, (int)point.Y, 10f, colour);
    Raylib.DrawCircleLines((int)point.X, (int)point.Y, 11f, colour);
    Raylib.DrawText(label, (int)point.X + 13, (int)point.Y - 18, 16, colour);
}

void DrawPhotoOverlay(string message, bool showHint)
{
    if (showHint)
    {
        const string hint = "PHOTO MODE   P exit   F12 save";
        var hintWidth = Raylib.MeasureText(hint, 13);
        Raylib.DrawRectangle(ScreenWidth - hintWidth - 36, ScreenHeight - 40, hintWidth + 24, 28, new Color(0, 0, 0, 150));
        Raylib.DrawText(hint, ScreenWidth - hintWidth - 24, ScreenHeight - 33, 13, new Color(175, 195, 218, 255));
    }

    if (string.IsNullOrEmpty(message))
    {
        return;
    }

    var width = Raylib.MeasureText(message, 15);
    Raylib.DrawRectangle(
        (ScreenWidth - width) / 2 - 16,
        ScreenHeight - 86,
        width + 32,
        34,
        new Color(6, 10, 18, 225));
    Raylib.DrawRectangleLines(
        (ScreenWidth - width) / 2 - 16,
        ScreenHeight - 86,
        width + 32,
        34,
        new Color(70, 110, 160, 255));
    Raylib.DrawText(message, (ScreenWidth - width) / 2, ScreenHeight - 76, 15, new Color(200, 225, 255, 255));
}

void StartTour()
{
    tour = new StarTour(stars.Stars);
    if (tour.IsEmpty)
    {
        tour = null;
        return;
    }

    tour.Reset();
    StartTourStop();
}

void StartTourStop()
{
    if (tour is null || tour.IsEmpty)
    {
        tour = null;
        return;
    }

    var stop = tour.Current;
    camera.FlyTo(PositionOf(stars, stop.StarIndex), stop.ViewDistance, 2.4f);
    targetIndex = stop.StarIndex;
    tourElapsed = 0f;
}

void AdvanceTour(int direction)
{
    if (tour is null)
    {
        return;
    }

    if (direction > 0)
    {
        if (!tour.Next())
        {
            tour = null;
            return;
        }
    }
    else if (!tour.Previous())
    {
        return;
    }

    StartTourStop();
}

void StepDistance(int direction)
{
    var index = Array.FindIndex(
        distancePresets,
        preset => (double.IsPositiveInfinity(preset) && double.IsPositiveInfinity(filter.MaxDistanceLightYears)) ||
                  Math.Abs(preset - filter.MaxDistanceLightYears) < 0.01);

    if (index < 0)
    {
        index = Math.Max(0, Array.FindLastIndex(distancePresets, preset => preset <= filter.MaxDistanceLightYears));
    }

    var next = Math.Clamp(index + direction, 0, distancePresets.Length - 1);
    filter = filter with { MaxDistanceLightYears = distancePresets[next] };
}

void StepMagnitude(int direction)
{
    var index = Array.FindIndex(
        magnitudePresets, preset => Math.Abs(preset - filter.MaxMagnitude) < 0.01);

    if (index < 0)
    {
        index = Math.Max(0, Array.FindLastIndex(magnitudePresets, preset => preset <= filter.MaxMagnitude));
    }

    var next = Math.Clamp(index + direction, 0, magnitudePresets.Length - 1);
    filter = filter with { MaxMagnitude = magnitudePresets[next] };
}

void ApplyFilterAction(FilterAction action)
{
    switch (action.Kind)
    {
        case FilterActionKind.Spectral:
            filter = filter with
            {
                SpectralClass = action.SpectralClass == '\0' ? null : action.SpectralClass,
            };
            break;
        case FilterActionKind.NamedOnly:
            filter = filter with { NamedOnly = !filter.NamedOnly };
            break;
        case FilterActionKind.DistanceDown:
            StepDistance(-1);
            break;
        case FilterActionKind.DistanceUp:
            StepDistance(1);
            break;
        case FilterActionKind.MagnitudeDown:
            StepMagnitude(-1);
            break;
        case FilterActionKind.MagnitudeUp:
            StepMagnitude(1);
            break;
    }
}

void RefreshSearch()
{
    searchResults = StarSearch.Search(stars.Stars, searchQuery, 8).ToList();
    searchHighlight = 0;
}

void UpdateSearchKeyboard()
{
    var changed = false;
    int pressed;
    while ((pressed = Raylib.GetCharPressed()) != 0)
    {
        if (pressed >= 32 && pressed <= 126 && searchQuery.Length < 48)
        {
            searchQuery += (char)pressed;
            changed = true;
        }
    }

    if (Raylib.IsKeyPressed(KeyboardKey.Backspace) && searchQuery.Length > 0)
    {
        searchQuery = searchQuery[..^1];
        changed = true;
    }

    if (changed)
    {
        RefreshSearch();
    }

    if (searchResults.Count > 0)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Down))
        {
            searchHighlight = (searchHighlight + 1) % searchResults.Count;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Up))
        {
            searchHighlight = (searchHighlight - 1 + searchResults.Count) % searchResults.Count;
        }
    }

    if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.KpEnter))
    {
        if (searchResults.Count > 0)
        {
            FlyToStar(searchResults[Math.Clamp(searchHighlight, 0, searchResults.Count - 1)].Index);
        }

        searchOpen = false;
    }

    if (Raylib.IsKeyPressed(KeyboardKey.Escape))
    {
        searchOpen = false;
    }
}

void UpdateSearchMouse(Vector2 mouse)
{
    if (!Raylib.IsMouseButtonReleased(MouseButton.Left) || pressMoved)
    {
        return;
    }

    var bounds = SearchPanel.Bounds(searchPanelX, searchPanelY, searchResults.Count);
    if (SearchPanel.HitTest(mouse, searchPanelX, searchPanelY, searchResults.Count) is int row)
    {
        FlyToStar(searchResults[row].Index);
        searchOpen = false;
    }
    else if (!Raylib.CheckCollisionPointRec(mouse, bounds))
    {
        searchOpen = false;
    }
}

void FlyToStar(int index)
{
    var destination = PositionOf(stars, index);
    var distanceLy = FlightMath.DistanceLightYears(camera.Target, destination);
    var duration = Math.Clamp(0.7f + (float)Math.Log10(1 + distanceLy) * 0.9f, 0.8f, 3f);

    camera.FlyTo(destination, 1.2f, duration);
    targetIndex = index;
    selected = index;
}
```

### `src/StarChart/Rendering/DustField.cs`

```csharp
using System.Numerics;
using Raylib_cs;

namespace StarChart.Rendering;

/// <summary>
/// A cloud of dust particles that surrounds the camera. The particles are static in world space;
/// as the camera moves they stream past and wrap around, which gives a sense of speed and scale.
/// The wrapping and layout are pure maths so they can be tested without a window.
/// </summary>
public sealed class DustField
{
    /// <summary>Number of dust motes drawn around the camera.</summary>
    public const int ParticleCount = 700;

    private readonly Vector3[] _positions;
    private readonly float[] _phase;
    private readonly Random _random;
    private float _radius = 4f;

    public DustField(int seed = 20261210)
    {
        _random = new Random(seed);
        _positions = new Vector3[ParticleCount];
        _phase = new float[ParticleCount];

        for (var i = 0; i < ParticleCount; i++)
        {
            _positions[i] = RandomInBox(Vector3.Zero, _radius);
            _phase[i] = (float)_random.NextDouble() * MathF.Tau;
        }
    }

    /// <summary>Number of dust motes.</summary>
    public int Count => _positions.Length;

    /// <summary>Half-size of the cube of dust around the camera, in parsecs.</summary>
    public float Radius => _radius;

    /// <summary>World position of one dust mote, in parsecs.</summary>
    public Vector3 PositionOf(int index) => _positions[index];

    /// <summary>
    /// Re-centres the dust cloud on the camera and wraps any mote that has fallen outside the
    /// cube. Call once per frame with a radius that scales with the current zoom.
    /// </summary>
    public void Update(Vector3 cameraPosition, float radius)
    {
        _radius = MathF.Max(0.05f, radius);

        for (var i = 0; i < _positions.Length; i++)
        {
            var delta = _positions[i] - cameraPosition;
            delta.X = Wrap(delta.X, _radius);
            delta.Y = Wrap(delta.Y, _radius);
            delta.Z = Wrap(delta.Z, _radius);
            _positions[i] = cameraPosition + delta;
        }
    }

    /// <summary>
    /// Draws the motes as short streaks opposite the direction of travel, so they read as motion
    /// rather than dots. Dust fades out when the camera is still.
    /// </summary>
    public void Draw(Camera3D camera, Vector3 velocity, float time)
    {
        if (_positions.Length == 0)
        {
            return;
        }

        var speed = velocity.Length();
        var trail = velocity * 0.09f;
        var maxTrail = _radius * 0.5f;
        if (trail.Length() > maxTrail)
        {
            trail = Vector3.Normalize(trail) * maxTrail;
        }

        var motion = Math.Clamp(speed / MathF.Max(0.001f, _radius * 0.5f), 0f, 1f);
        if (motion <= 0.001f)
        {
            return;
        }

        Rlgl.DisableDepthMask();
        Rlgl.SetTexture(0);
        Rlgl.SetBlendMode(BlendMode.Additive);
        Rlgl.Begin((int)DrawMode.Lines);

        for (var i = 0; i < _positions.Length; i++)
        {
            var start = _positions[i];
            var distance = Vector3.Distance(start, camera.Position);
            if (distance > _radius * 1.75f)
            {
                continue;
            }

            var fade = 1f - distance / (_radius * 1.75f);
            var shimmer = 0.7f + 0.3f * MathF.Sin(time * 1.7f + _phase[i]);
            var alpha = (byte)Math.Clamp(185f * fade * shimmer * motion, 0f, 255f);

            Rlgl.Color4ub(180, 205, 235, alpha);
            Rlgl.Vertex3f(start.X, start.Y, start.Z);
            Rlgl.Vertex3f(start.X - trail.X, start.Y - trail.Y, start.Z - trail.Z);
        }

        Rlgl.End();
        Rlgl.SetBlendMode(BlendMode.Alpha);
        Rlgl.EnableDepthMask();
    }

    private Vector3 RandomInBox(Vector3 centre, float half) => centre + new Vector3(
        ((float)_random.NextDouble() * 2f - 1f) * half,
        ((float)_random.NextDouble() * 2f - 1f) * half,
        ((float)_random.NextDouble() * 2f - 1f) * half);

    /// <summary>Wraps a coordinate into [−half, half], preserving the offset from the camera.</summary>
    public static float Wrap(float value, float half)
    {
        if (half <= 0f)
        {
            return 0f;
        }

        var span = half * 2f;
        var wrapped = (value + half) % span;
        if (wrapped < 0f)
        {
            wrapped += span;
        }

        return wrapped - half;
    }
}
```

### `src/StarChart/Rendering/FilterPanel.cs`

```csharp
using System.Numerics;
using Raylib_cs;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>What a click on the filter panel asked the app to change.</summary>
public enum FilterActionKind
{
    None,
    Spectral,
    NamedOnly,
    DistanceDown,
    DistanceUp,
    MagnitudeDown,
    MagnitudeUp,
}

/// <summary>A filter-panel action and, for <see cref="FilterActionKind.Spectral"/>, its class.</summary>
public readonly record struct FilterAction(FilterActionKind Kind, char SpectralClass = '\0');

/// <summary>Right-hand filter panel: spectral chips, distance, brightness and a named-only toggle.</summary>
public static class FilterPanel
{
    public const int Width = 320;
    public const int Height = 252;
    private const int Padding = 14;
    private const int ChipWidth = 32;
    private const int ChipHeight = 28;
    private const int ChipGap = 4;
    private const int ToggleSize = 18;

    private static readonly char[] Classes = { 'O', 'B', 'A', 'F', 'G', 'K', 'M' };

    private static readonly Color Background = new(8, 11, 19, 226);
    private static readonly Color Border = new(70, 92, 140, 255);
    private static readonly Color TitleColour = new(140, 200, 255, 255);
    private static readonly Color LabelColour = new(180, 194, 215, 255);
    private static readonly Color ValueColour = new(240, 244, 252, 255);
    private static readonly Color HintColour = new(125, 140, 165, 255);
    private static readonly Color ChipFill = new(18, 25, 38, 255);
    private static readonly Color ChipActive = new(42, 82, 135, 255);
    private static readonly Color ButtonFill = new(28, 38, 56, 255);

    public static Rectangle Bounds(int x, int y) => new(x, y, Width, Height);

    public static Rectangle SpectralChipBounds(int x, int y, int index) =>
        new(x + Padding + index * (ChipWidth + ChipGap), y + 76, ChipWidth, ChipHeight);

    private static Rectangle MinusBounds(char row, int x, int y) =>
        new(x + Width - 92, y + (row == 'd' ? 118 : 154), 24, 24);

    private static Rectangle PlusBounds(char row, int x, int y) =>
        new(x + Width - 54, y + (row == 'd' ? 118 : 154), 24, 24);

    public static Rectangle NamedToggleBounds(int x, int y) =>
        new(x + Padding, y + 188, Width - Padding * 2, 26);

    /// <summary>Returns the chip index (0 = All, 1–7 = O…M) under the mouse, or <c>null</c>.</summary>
    public static int? HitSpectralChip(Vector2 mouse, int x, int y)
    {
        for (var index = 0; index < Classes.Length + 1; index++)
        {
            if (Raylib.CheckCollisionPointRec(mouse, SpectralChipBounds(x, y, index)))
            {
                return index;
            }
        }

        return null;
    }

    /// <summary>Maps any click inside the panel to an action. Clicks outside return None.</summary>
    public static FilterAction HitTest(Vector2 mouse, int x, int y)
    {
        if (!Raylib.CheckCollisionPointRec(mouse, Bounds(x, y)))
        {
            return default;
        }

        if (HitSpectralChip(mouse, x, y) is int chip)
        {
            return chip == 0
                ? new FilterAction(FilterActionKind.Spectral, '\0')
                : new FilterAction(FilterActionKind.Spectral, Classes[chip - 1]);
        }

        if (Raylib.CheckCollisionPointRec(mouse, MinusBounds('d', x, y)))
        {
            return new FilterAction(FilterActionKind.DistanceDown);
        }

        if (Raylib.CheckCollisionPointRec(mouse, PlusBounds('d', x, y)))
        {
            return new FilterAction(FilterActionKind.DistanceUp);
        }

        if (Raylib.CheckCollisionPointRec(mouse, MinusBounds('m', x, y)))
        {
            return new FilterAction(FilterActionKind.MagnitudeDown);
        }

        if (Raylib.CheckCollisionPointRec(mouse, PlusBounds('m', x, y)))
        {
            return new FilterAction(FilterActionKind.MagnitudeUp);
        }

        if (Raylib.CheckCollisionPointRec(mouse, NamedToggleBounds(x, y)))
        {
            return new FilterAction(FilterActionKind.NamedOnly);
        }

        return default;
    }

    public static void Draw(
        StarFilter filter,
        int shownCount,
        int totalCount,
        int x,
        int y,
        Vector2 mouse)
    {
        Raylib.DrawRectangleRec(Bounds(x, y), Background);
        Raylib.DrawRectangleLinesEx(Bounds(x, y), 1f, Border);

        Raylib.DrawText("FILTERS", x + Padding, y + 10, 17, TitleColour);
        Raylib.DrawText($"Showing {shownCount:N0} of {totalCount:N0}", x + Padding, y + 33, 13, HintColour);

        Raylib.DrawText("SPECTRAL CLASS", x + Padding, y + 57, 11, LabelColour);
        var activeChip = filter.SpectralClass is char wanted
            ? Array.IndexOf(Classes, wanted) + 1
            : 0;
        var hoverChip = HitSpectralChip(mouse, x, y);

        for (var index = 0; index < Classes.Length + 1; index++)
        {
            var rect = SpectralChipBounds(x, y, index);
            var label = index == 0 ? "All" : Classes[index - 1].ToString();
            var active = index == activeChip;
            Raylib.DrawRectangleRec(rect, active ? ChipActive : index == hoverChip ? ButtonFill : ChipFill);
            Raylib.DrawRectangleLinesEx(rect, 1f, active ? Border : new Color(38, 50, 70, 255));
            var width = Raylib.MeasureText(label, 13);
            Raylib.DrawText(
                label,
                (int)(rect.X + (rect.Width - width) / 2f),
                (int)rect.Y + 7,
                13,
                active ? ValueColour : LabelColour);
        }

        DrawAdjustRow("DISTANCE", DistanceText(filter.MaxDistanceLightYears), 'd', x, y, mouse);
        DrawAdjustRow("BRIGHTNESS", MagnitudeText(filter.MaxMagnitude), 'm', x, y, mouse);

        var toggle = NamedToggleBounds(x, y);
        var toggleActive = filter.NamedOnly;
        var box = new Rectangle(toggle.X, toggle.Y + 4, ToggleSize, ToggleSize);
        Raylib.DrawRectangleRec(box, toggleActive ? ChipActive : ChipFill);
        Raylib.DrawRectangleLinesEx(box, 1f, toggleActive ? Border : new Color(50, 64, 86, 255));
        if (toggleActive)
        {
            Raylib.DrawText("x", (int)box.X + 4, (int)box.Y + 1, 15, ValueColour);
        }

        Raylib.DrawText("Named stars only", (int)toggle.X + ToggleSize + 8, (int)toggle.Y + 5, 14, LabelColour);

        Raylib.DrawText("F close   ·   [ ] distance   ·   , . brightness", x + Padding, y + 226, 11, HintColour);
    }

    private static void DrawAdjustRow(
        string label, string value, char row, int x, int y, Vector2 mouse)
    {
        var rowY = y + (row == 'd' ? 118 : 154);
        Raylib.DrawText(label, x + Padding, rowY + 2, 11, LabelColour);
        Raylib.DrawText(value, x + 116, rowY + 1, 14, ValueColour);

        DrawButton(MinusBounds(row, x, y), "-", mouse);
        DrawButton(PlusBounds(row, x, y), "+", mouse);
    }

    private static void DrawButton(Rectangle rect, string label, Vector2 mouse)
    {
        var hovered = Raylib.CheckCollisionPointRec(mouse, rect);
        Raylib.DrawRectangleRec(rect, hovered ? ChipActive : ButtonFill);
        Raylib.DrawRectangleLinesEx(rect, 1f, new Color(50, 64, 86, 255));
        var width = Raylib.MeasureText(label, 16);
        Raylib.DrawText(label, (int)(rect.X + (rect.Width - width) / 2f), (int)rect.Y + 3, 16, ValueColour);
    }

    private static string DistanceText(double lightYears) =>
        double.IsPositiveInfinity(lightYears) ? "All" : $"{lightYears:0} ly";

    private static string MagnitudeText(double magnitude) =>
        magnitude >= 20 ? "All" : $"mag {magnitude:0.0}";
}
```

### `src/StarChart/Rendering/LocalStarPanel.cs`

```csharp
using System.Numerics;
using Raylib_cs;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>
/// The "local stars" list: the nearest stars to the current focus. Rows are clickable and show the
/// straight-line distance, bearing and path, mirroring the navigation readouts in the HUD.
/// </summary>
public static class LocalStarPanel
{
    public const int Width = 372;
    public const int HeaderHeight = 54;
    public const int RowHeight = 40;
    private const int Padding = 12;

    private static readonly Color Background = new(8, 10, 18, 220);
    private static readonly Color Border = new(70, 92, 140, 255);
    private static readonly Color HeaderColour = new(140, 200, 255, 255);
    private static readonly Color NameColour = new(235, 240, 250, 255);
    private static readonly Color DetailColour = new(150, 165, 190, 255);
    private static readonly Color ActiveFill = new(35, 70, 120, 220);
    private static readonly Color HoverFill = new(25, 40, 65, 200);

    /// <summary>Panel rectangle for a list of the given length.</summary>
    public static Rectangle Bounds(int x, int y, int rows) =>
        new(x, y, Width, HeaderHeight + Math.Max(0, rows) * RowHeight);

    /// <summary>Rectangle of one row, without the panel offset maths leaking into callers.</summary>
    public static Rectangle RowBounds(int x, int y, int row) =>
        new(x, y + HeaderHeight + row * RowHeight, Width, RowHeight);

    /// <summary>Returns the row under the mouse, or <c>null</c> when the cursor is elsewhere.</summary>
    public static int? HitTest(Vector2 mouse, int x, int y, int rowCount)
    {
        for (var row = 0; row < rowCount; row++)
        {
            if (Raylib.CheckCollisionPointRec(mouse, RowBounds(x, y, row)))
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>Draws the panel. The row indices are optional highlights for hover and selection.</summary>
    public static void Draw(
        IReadOnlyList<Neighbour> neighbours,
        string focusName,
        int x,
        int y,
        int? hoveredRow,
        int? activeRow)
    {
        var bounds = Bounds(x, y, neighbours.Count);
        Raylib.DrawRectangleRec(bounds, Background);
        Raylib.DrawRectangleLinesEx(bounds, 1f, Border);

        Raylib.DrawText("LOCAL STARS", x + Padding, y + 12, 16, HeaderColour);
        Raylib.DrawText($"around {focusName}", x + Padding, y + 31, 13, DetailColour);

        for (var row = 0; row < neighbours.Count; row++)
        {
            var rect = RowBounds(x, y, row);
            if (row == activeRow)
            {
                Raylib.DrawRectangleRec(rect, ActiveFill);
            }
            else if (row == hoveredRow)
            {
                Raylib.DrawRectangleRec(rect, HoverFill);
            }

            var neighbour = neighbours[row];
            var rowY = (int)rect.Y;
            Raylib.DrawText($"{row + 1}. {neighbour.Name}", x + Padding, rowY + 5, 16, NameColour);
            Raylib.DrawText(
                $"{neighbour.DistanceLightYears:0.#} ly   bearing {neighbour.BearingDegrees:0}°   path {neighbour.PathDegrees:+0;-0;0}°",
                x + Padding,
                rowY + 23,
                12,
                DetailColour);
        }
    }
}
```

### `src/StarChart/Rendering/MeasurementPanel.cs`

```csharp
using Raylib_cs;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>Bottom-centre panel showing the two measured stars, distance and angular separation.</summary>
public static class MeasurementPanel
{
    public const int Width = 600;
    public const int Height = 94;

    private static readonly Color Background = new(8, 11, 19, 226);
    private static readonly Color Border = new(80, 150, 200, 255);
    private static readonly Color TitleColour = new(120, 220, 255, 255);
    private static readonly Color NameColour = new(240, 246, 252, 255);
    private static readonly Color ValueColour = new(255, 215, 150, 255);
    private static readonly Color HintColour = new(140, 158, 184, 255);

    public static Rectangle Bounds(int x, int y) => new(x, y, Width, Height);

    public static void Draw(
        bool active,
        string? firstName,
        string? secondName,
        StarPair? pair,
        int x,
        int y)
    {
        Raylib.DrawRectangleRec(Bounds(x, y), Background);
        Raylib.DrawRectangleLinesEx(Bounds(x, y), 1f, Border);

        Raylib.DrawText("MEASURE", x + 16, y + 10, 15, TitleColour);
        Raylib.DrawText(active ? "C or Esc to close" : "measurement saved", x + Width - 150, y + 12, 11, HintColour);

        if (pair is StarPair measured)
        {
            Raylib.DrawText($"A  {measured.FirstName}", x + 16, y + 34, 16, NameColour);
            Raylib.DrawText($"B  {measured.SecondName}", x + 300, y + 34, 16, NameColour);
            Raylib.DrawText(
                $"{measured.DistanceLightYears:0.00} ly apart   ·   {measured.AngularSeparationDegrees:0.0}° apart as seen from the Sun",
                x + 16,
                y + 62,
                15,
                ValueColour);
            return;
        }

        if (firstName is not null)
        {
            Raylib.DrawText($"A  {firstName}", x + 16, y + 34, 16, NameColour);
            Raylib.DrawText("Now click a second star.", x + 16, y + 62, 15, HintColour);
            return;
        }

        Raylib.DrawText("Click a star to set point A, then a second star to measure.", x + 16, y + 48, 15, HintColour);
    }
}
```

### `src/StarChart/Rendering/Minimap.cs`

```csharp
using System.Numerics;
using Raylib_cs;
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>
/// A top-down local map drawn in the corner of the screen. Shows stars within a fixed radius of the
/// current focus, the camera's horizontal position and a wedge for where the camera is looking.
/// </summary>
public static class Minimap
{
    public const int Size = 224;
    public const float RangeLightYears = 25f;

    private const int Padding = 12;
    private static readonly Color Background = new(4, 6, 12, 220);
    private static readonly Color Border = new(70, 96, 140, 255);
    private static readonly Color Grid = new(35, 52, 78, 180);
    private static readonly Color TitleColour = new(140, 200, 255, 255);
    private static readonly Color HintColour = new(115, 132, 158, 255);
    private static readonly Color FocusColour = new(120, 210, 255, 255);
    private static readonly Color CameraColour = new(255, 210, 130, 255);
    private static readonly Color TargetColour = new(255, 150, 110, 255);

    public static Rectangle Bounds(int x, int y) => new(x, y, Size, Size);

    public static void Draw(
        StarCollection stars,
        StarField field,
        Camera3D camera,
        Vector3 focus,
        string focusName,
        int x,
        int y,
        bool includeUnnamed,
        StarFilter? filter,
        int? targetIndex)
    {
        var centre = new Vector2(x + Size / 2f, y + Size / 2f);
        var radius = Size / 2f - 3f;

        Raylib.DrawCircleV(centre, radius, Background);
        Raylib.DrawCircleLines((int)centre.X, (int)centre.Y, radius, Border);
        Raylib.DrawCircleLines((int)centre.X, (int)centre.Y, radius * 0.5f, Grid);

        var scale = StarMap.ScaleFor(radius, RangeLightYears);
        var drawn = 0;

        for (var i = 0; i < stars.Count; i++)
        {
            var star = stars.Stars[i];
            if (!includeUnnamed && !star.HasProperName)
            {
                continue;
            }

            if (filter is not null && !filter.Matches(star))
            {
                continue;
            }

            var world = new Vector3((float)star.X, (float)star.Y, (float)star.Z);
            if (StarMap.HorizontalDistanceLightYears(world, focus) > RangeLightYears)
            {
                continue;
            }

            var point = centre + StarMap.ProjectLightYears(world, focus, scale);
            var brightness = StarField.Brightness(star.ApparentMagnitude);
            var dot = 0.8f + 1.8f * brightness;
            var colour = field.ColourOf(i);
            colour.A = (byte)(110 + 125 * brightness);
            Raylib.DrawCircleV(point, dot, colour);
            drawn++;

            if (targetIndex == i)
            {
                Raylib.DrawCircleLines((int)point.X, (int)point.Y, 6f, TargetColour);
            }
        }

        // Focus marker.
        Raylib.DrawCircleLines((int)centre.X, (int)centre.Y, 5f, FocusColour);
        Raylib.DrawCircleV(centre, 1.6f, FocusColour);

        // Camera marker and viewing wedge. The camera can fly outside the mapped radius, so clamp
        // it to the rim rather than lose it.
        var cameraWorld = camera.Position;
        var raw = StarMap.ProjectLightYears(cameraWorld, focus, scale);
        var cameraPoint = centre + StarMap.ClampToCircle(raw, radius - 6f);
        var heading = StarMap.Heading(camera.Target - camera.Position);
        var side = new Vector2(-heading.Y, heading.X);
        Raylib.DrawTriangle(
            cameraPoint,
            cameraPoint + heading * 13f + side * 5f,
            cameraPoint + heading * 13f - side * 5f,
            CameraColour);
        Raylib.DrawCircleV(cameraPoint, 2f, CameraColour);

        Raylib.DrawText("LOCAL MAP", x + Padding, y + Padding, 12, TitleColour);
        Raylib.DrawText($"{RangeLightYears:0} ly", x + Padding, y + Size - 22, 11, HintColour);
        var count = $"{drawn} stars";
        Raylib.DrawText(count, x + Size - Raylib.MeasureText(count, 11) - Padding, y + Size - 22, 11, HintColour);

        var label = focusName.Length > 18 ? focusName[..18] : focusName;
        var labelWidth = Raylib.MeasureText(label, 12);
        Raylib.DrawText(label, (int)(centre.X - labelWidth / 2f), (int)(centre.Y + 10), 12, FocusColour);
    }
}
```

### `src/StarChart/Rendering/OrbitCamera.cs`

```csharp
using System.Numerics;
using Raylib_cs;

namespace StarChart.Rendering;

/// <summary>
/// A turntable camera that orbits a target point, with smooth zoom, pan and free movement.
/// All state is plain maths so the controller can be unit tested without a window.
/// </summary>
public sealed class OrbitCamera
{
    public const float MinPitch = -1.5533f; // -89°
    public const float MaxPitch = 1.5533f;  // +89°
    public const float DefaultDistance = 70f;

    private const float DefaultYaw = 0.785f;   // 45°
    private const float DefaultPitch = 0.35f;
    private const float ZoomSmoothing = 16f;
    private const float ZoomStep = 0.15f;

    /// <summary>Point the camera looks at, in parsecs.</summary>
    public Vector3 Target { get; private set; } = Vector3.Zero;

    /// <summary>Rotation around the vertical axis, in radians.</summary>
    public float Yaw { get; private set; } = DefaultYaw;

    /// <summary>Elevation above the horizontal plane, in radians, clamped to ±89°.</summary>
    public float Pitch { get; private set; } = DefaultPitch;

    /// <summary>Current distance from <see cref="Target"/>, in parsecs, smoothed towards <see cref="DesiredDistance"/>.</summary>
    public float Distance { get; private set; } = DefaultDistance;

    /// <summary>Distance the camera is zooming towards.</summary>
    public float DesiredDistance { get; private set; } = DefaultDistance;

    /// <summary>Closest allowed zoom distance.</summary>
    public float MinDistance { get; set; } = 0.5f;

    /// <summary>Furthest allowed zoom distance.</summary>
    public float MaxDistance { get; set; } = 400f;

    /// <summary>Vertical field of view in degrees.</summary>
    public float FovY { get; set; } = 60f;

    /// <summary>When true, zoom glides towards its target instead of snapping.</summary>
    public bool SmoothZoom { get; set; } = true;

    /// <summary>True while an animated flight is in progress.</summary>
    public bool IsFlying => _flying;

    private Vector3 _flightFromTarget;
    private Vector3 _flightToTarget;
    private float _flightFromDistance;
    private float _flightToDistance;
    private float _flightElapsed;
    private float _flightDuration;
    private bool _flying;

    /// <summary>Camera position derived from target, yaw, pitch and distance.</summary>
    public Vector3 Position
    {
        get
        {
            var horizontal = MathF.Cos(Pitch) * Distance;
            return Target + new Vector3(
                MathF.Sin(Yaw) * horizontal,
                MathF.Sin(Pitch) * Distance,
                MathF.Cos(Yaw) * horizontal);
        }
    }

    /// <summary>Unit vector from the camera towards the target.</summary>
    public Vector3 Forward => Vector3.Normalize(Target - Position);

    /// <summary>Unit vector pointing to the camera's right.</summary>
    public Vector3 Right
    {
        get
        {
            var right = Vector3.Cross(Forward, Vector3.UnitY);
            return right.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(right);
        }
    }

    /// <summary>Raylib camera for the current state.</summary>
    public Camera3D Camera => new()
    {
        Position = Position,
        Target = Target,
        Up = Vector3.UnitY,
        FovY = FovY,
        Projection = 0, // CAMERA_PERSPECTIVE
    };

    /// <summary>Rotates the camera. Deltas are in radians.</summary>
    public void Orbit(float deltaYaw, float deltaPitch)
    {
        Yaw += deltaYaw;
        Pitch = Math.Clamp(Pitch + deltaPitch, MinPitch, MaxPitch);
    }

    /// <summary>Zooms in or out. Positive <paramref name="amount"/> zooms in, negative zooms out.</summary>
    public void Zoom(float amount)
    {
        DesiredDistance = Math.Clamp(
            DesiredDistance * MathF.Exp(-amount * ZoomStep),
            MinDistance,
            MaxDistance);

        if (!SmoothZoom)
        {
            Distance = DesiredDistance;
        }
    }

    /// <summary>Advances zoom smoothing and any flight animation. Call once per frame.</summary>
    public void Update(float deltaTime)
    {
        var dt = MathF.Max(0f, deltaTime);
        StepZoom(dt);
        StepFlight(dt);
    }

    private void StepZoom(float deltaTime)
    {
        if (!SmoothZoom)
        {
            Distance = DesiredDistance;
            return;
        }

        var t = 1f - MathF.Exp(-ZoomSmoothing * deltaTime);
        Distance += (DesiredDistance - Distance) * t;
    }

    private void StepFlight(float deltaTime)
    {
        if (!_flying)
        {
            return;
        }

        _flightElapsed += deltaTime;
        var t = Math.Clamp(_flightElapsed / _flightDuration, 0f, 1f);
        var eased = SmoothStep(t);

        Target = Vector3.Lerp(_flightFromTarget, _flightToTarget, eased);
        Distance = DesiredDistance = _flightFromDistance + (_flightToDistance - _flightFromDistance) * eased;

        if (t >= 1f)
        {
            Target = _flightToTarget;
            Distance = DesiredDistance = _flightToDistance;
            _flying = false;
        }
    }

    /// <summary>Smoothstep easing: slow at both ends, fastest in the middle. Input is clamped to 0–1.</summary>
    public static float SmoothStep(float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>
    /// Starts an animated flight to a point, ending at the given orbit distance. The duration is in
    /// seconds; manual input cancels the flight with <see cref="CancelFlight"/>.
    /// </summary>
    public void FlyTo(Vector3 point, float distance, float duration = 1.2f)
    {
        _flightFromTarget = Target;
        _flightToTarget = point;
        _flightFromDistance = Distance;
        _flightToDistance = Math.Clamp(distance, MinDistance, MaxDistance);
        _flightElapsed = 0f;
        _flightDuration = MathF.Max(0.05f, duration);
        _flying = true;
    }

    /// <summary>Stops an animated flight where it is, leaving the camera at its current position.</summary>
    public void CancelFlight()
    {
        _flying = false;
        DesiredDistance = Distance;
    }

    /// <summary>
    /// Moves the target along the camera's own axes. <paramref name="forward"/> follows the view
    /// direction (including pitch, so it flies where you look), <paramref name="right"/> strafes and
    /// <paramref name="up"/> rises vertically. Distances are in parsecs.
    /// </summary>
    public void Move(float forward, float right, float up) =>
        Target += Forward * forward + Right * right + Vector3.UnitY * up;

    /// <summary>
    /// Moves the target within the camera's horizontal plane — used for dragging the sky.
    /// Distances are in parsecs.
    /// </summary>
    public void Pan(float forward, float right)
    {
        var flatForward = new Vector3(Forward.X, 0, Forward.Z);
        if (flatForward.LengthSquared() < 1e-6f)
        {
            flatForward = new Vector3(0, 0, -1);
        }

        flatForward = Vector3.Normalize(flatForward);
        var flatRight = new Vector3(Right.X, 0, Right.Z);
        if (flatRight.LengthSquared() < 1e-6f)
        {
            flatRight = Vector3.UnitX;
        }

        flatRight = Vector3.Normalize(flatRight);
        Target += flatForward * forward + flatRight * right;
    }

    /// <summary>Raises or lowers the target, for vertical navigation.</summary>
    public void Lift(float amount) => Target += Vector3.UnitY * amount;

    /// <summary>Jumps straight to a zoom distance, clamped, cancelling any smoothed zoom.</summary>
    public void SetDistance(float distance) =>
        Distance = DesiredDistance = Math.Clamp(distance, MinDistance, MaxDistance);

    /// <summary>Restores the default view.</summary>
    public void Reset()
    {
        _flying = false;
        Target = Vector3.Zero;
        Yaw = DefaultYaw;
        Pitch = DefaultPitch;
        Distance = DefaultDistance;
        DesiredDistance = DefaultDistance;
    }

    /// <summary>Moves the camera until the given point is centred, keeping the current orientation.</summary>
    public void LookAt(Vector3 point) => Target = point;
}
```

### `src/StarChart/Rendering/PhotoMode.cs`

```csharp
namespace StarChart.Rendering;

/// <summary>Naming and messages for clean screenshots taken in photo mode.</summary>
public static class PhotoMode
{
    /// <summary>
    /// A timestamped, filesystem-safe screenshot name. Colons are avoided because they are illegal
    /// in Windows file names and awkward in shells.
    /// </summary>
    public static string FileName(DateTime time) => $"photo-{time:yyyyMMdd}-{time:HHmmss}.png";

    /// <summary>Short confirmation shown on screen after a save.</summary>
    public static string SavedMessage(string fileName) => $"Saved {fileName}";
}
```

### `src/StarChart/Rendering/SearchPanel.cs`

```csharp
using System.Numerics;
using Raylib_cs;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>
/// A command-palette style search overlay. It dims the chart, shows the query box and ranks the
/// best matches with their spectral type, distance and constellation.
/// </summary>
public static class SearchPanel
{
    public const int Width = 660;
    public const int RowHeight = 44;
    public const int HeaderHeight = 96;
    private const int Padding = 14;

    private static readonly Color Backdrop = new(0, 0, 0, 130);
    private static readonly Color Background = new(9, 12, 21, 248);
    private static readonly Color Border = new(90, 140, 210, 255);
    private static readonly Color TitleColour = new(150, 205, 255, 255);
    private static readonly Color HintColour = new(120, 135, 160, 255);
    private static readonly Color InputBackground = new(4, 6, 12, 255);
    private static readonly Color NameColour = new(240, 244, 252, 255);
    private static readonly Color DetailColour = new(150, 168, 195, 255);
    private static readonly Color ActiveFill = new(34, 62, 105, 255);
    private static readonly Color HoverFill = new(22, 34, 54, 255);
    private static readonly Color EmptyColour = new(160, 140, 120, 255);

    /// <summary>Panel rectangle for a list of the given length (always at least one row tall).</summary>
    public static Rectangle Bounds(int x, int y, int rows) =>
        new(x, y, Width, HeaderHeight + Math.Max(1, rows) * RowHeight);

    /// <summary>Rectangle of one result row.</summary>
    public static Rectangle RowBounds(int x, int y, int row) =>
        new(x, y + HeaderHeight + row * RowHeight, Width, RowHeight);

    /// <summary>Returns the result row under the mouse, or <c>null</c> when the cursor is elsewhere.</summary>
    public static int? HitTest(Vector2 mouse, int x, int y, int rowCount)
    {
        for (var row = 0; row < rowCount; row++)
        {
            if (Raylib.CheckCollisionPointRec(mouse, RowBounds(x, y, row)))
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>Draws the dimmed screen, query box and results.</summary>
    public static void Draw(
        string query,
        IReadOnlyList<SearchHit> results,
        int highlighted,
        Vector2 mouse,
        int x,
        int y)
    {
        Raylib.DrawRectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight(), Backdrop);

        var bounds = Bounds(x, y, results.Count);
        Raylib.DrawRectangleRec(bounds, Background);
        Raylib.DrawRectangleLinesEx(bounds, 1f, Border);

        Raylib.DrawText("SEARCH STARS", x + Padding, y + 10, 19, TitleColour);
        Raylib.DrawText(
            "Name, Greek designation, HIP / HD / Gliese, or constellation   ·   Up/Down choose   ·   Enter fly   ·   Esc close",
            x + Padding,
            y + 33,
            12,
            HintColour);

        var input = new Rectangle(x + Padding, y + 54, Width - Padding * 2, 32);
        Raylib.DrawRectangleRec(input, InputBackground);
        Raylib.DrawRectangleLinesEx(input, 1f, new Color(50, 70, 100, 255));

        var shown = string.IsNullOrEmpty(query) ? "e.g. Sirius, alpha cma, HIP 32349" : query;
        var inputColour = string.IsNullOrEmpty(query) ? HintColour : NameColour;
        Raylib.DrawText(shown, (int)input.X + 10, (int)input.Y + 7, 20, inputColour);

        if (string.IsNullOrEmpty(query) || (int)(Raylib.GetTime() * 2) % 2 == 0)
        {
            var caretX = (int)input.X + 10 + Raylib.MeasureText(shown, 20) + 1;
            Raylib.DrawRectangle(caretX, (int)input.Y + 8, 2, 17, TitleColour);
        }

        if (results.Count == 0)
        {
            var message = string.IsNullOrEmpty(query)
                ? "Type to search the catalogue."
                : $"No stars match \"{query}\".";
            Raylib.DrawText(message, x + Padding, y + HeaderHeight + 13, 16, EmptyColour);
            return;
        }

        var rowHover = HitTest(mouse, x, y, results.Count);
        for (var row = 0; row < results.Count; row++)
        {
            var rect = RowBounds(x, y, row);
            if (row == highlighted)
            {
                Raylib.DrawRectangleRec(rect, ActiveFill);
                Raylib.DrawRectangle((int)rect.X, (int)rect.Y, 3, (int)rect.Height, TitleColour);
            }
            else if (row == rowHover)
            {
                Raylib.DrawRectangleRec(rect, HoverFill);
            }

            var hit = results[row];
            Raylib.DrawText(hit.Name, (int)rect.X + Padding + 8, (int)rect.Y + 5, 18, NameColour);
            Raylib.DrawText(hit.Detail, (int)rect.X + Padding + 8, (int)rect.Y + 25, 13, DetailColour);
            Raylib.DrawText("Enter", (int)(rect.X + rect.Width) - 50, (int)rect.Y + 13, 12, HintColour);
        }
    }
}
```

### `src/StarChart/Rendering/SpectralColours.cs`

```csharp
using Raylib_cs;

namespace StarChart.Rendering;

/// <summary>
/// Maps a star's spectral class and colour index to the colour it is drawn in.
/// Uses the main-sequence colour sequence O → B → A → F → G → K → M.
/// </summary>
public static class SpectralColours
{
    /// <summary>Colour used when the catalogue gives no usable spectral data.</summary>
    public static readonly Color Unknown = new(220, 225, 235, 255);

    private static readonly Color OClass = new(155, 176, 255, 255);
    private static readonly Color BClass = new(170, 191, 255, 255);
    private static readonly Color AClass = new(202, 215, 255, 255);
    private static readonly Color FClass = new(248, 247, 255, 255);
    private static readonly Color GClass = new(255, 244, 234, 255);
    private static readonly Color KClass = new(255, 210, 161, 255);
    private static readonly Color MClass = new(255, 170, 120, 255);
    private static readonly Color WhiteDwarf = new(235, 240, 255, 255);
    private static readonly Color CarbonStar = new(255, 140, 90, 255);
    private static readonly Color WolfRayet = new(160, 200, 255, 255);
    private static readonly Color BrownDwarf = new(190, 110, 90, 255);

    /// <summary>
    /// B−V colour-index anchors, from hot blue stars to cool red stars.
    /// </summary>
    private static readonly (double Index, Color Colour)[] ColourIndexAnchors =
    {
        (-0.40, OClass),
        (0.00, AClass),
        (0.30, FClass),
        (0.58, GClass),
        (0.81, KClass),
        (1.40, MClass),
        (2.00, new Color(255, 140, 100, 255)),
    };

    /// <summary>
    /// Returns the display colour for a spectral type such as <c>"G2V"</c> or <c>"M5Ve"</c>.
    /// Falls back to the B−V colour index, then to <see cref="Unknown"/>.
    /// </summary>
    public static Color FromSpectralType(string? spectralType, double? colourIndex = null)
    {
        if (!string.IsNullOrWhiteSpace(spectralType))
        {
            var spectralClass = FirstUppercaseLetter(spectralType);
            if (spectralClass is not null)
            {
                var colour = ColourForClass(spectralClass.Value);
                if (colour is not null)
                {
                    return colour.Value;
                }
            }
        }

        return colourIndex is double index ? FromColourIndex(index) : Unknown;
    }

    /// <summary>
    /// Interpolates a colour from a B−V colour index. Values outside the known range are clamped.
    /// </summary>
    public static Color FromColourIndex(double colourIndex)
    {
        if (double.IsNaN(colourIndex))
        {
            return Unknown;
        }

        if (colourIndex <= ColourIndexAnchors[0].Index)
        {
            return ColourIndexAnchors[0].Colour;
        }

        var last = ColourIndexAnchors[^1];
        if (colourIndex >= last.Index)
        {
            return last.Colour;
        }

        for (var i = 1; i < ColourIndexAnchors.Length; i++)
        {
            var (upperIndex, upperColour) = ColourIndexAnchors[i];
            if (colourIndex > upperIndex)
            {
                continue;
            }

            var (lowerIndex, lowerColour) = ColourIndexAnchors[i - 1];
            var t = (float)((colourIndex - lowerIndex) / (upperIndex - lowerIndex));
            return Lerp(lowerColour, upperColour, t);
        }

        return last.Colour;
    }

    private static Color? ColourForClass(char spectralClass) => spectralClass switch
    {
        'O' => OClass,
        'B' => BClass,
        'A' => AClass,
        'F' => FClass,
        'G' => GClass,
        'K' => KClass,
        'M' => MClass,
        'D' => WhiteDwarf,
        'C' => CarbonStar,
        'S' => CarbonStar,
        'W' => WolfRayet,
        'L' => BrownDwarf,
        'T' => BrownDwarf,
        _ => null,
    };

    /// <summary>
    /// Finds the first uppercase letter, skipping lower-case luminosity prefixes such as
    /// <c>sd</c>, <c>d</c> and <c>g</c> in types like <c>"sdM4"</c> or <c>"gK0"</c>.
    /// </summary>
    private static char? FirstUppercaseLetter(string spectralType)
    {
        foreach (var c in spectralType)
        {
            if (char.IsUpper(c))
            {
                return c;
            }
        }

        return null;
    }

    private static Color Lerp(Color from, Color to, float t)
    {
        return new Color(
            (byte)MathF.Round(from.R + (to.R - from.R) * t),
            (byte)MathF.Round(from.G + (to.G - from.G) * t),
            (byte)MathF.Round(from.B + (to.B - from.B) * t),
            (byte)255);
    }
}
```

### `src/StarChart/Rendering/StarField.cs`

```csharp
using System.Numerics;
using Raylib_cs;
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>
/// Draws a <see cref="StarCollection"/> as glowing round stars with a soft coloured aura and a
/// subtle per-star twinkle. Positions, colours and sizes are precomputed; the glow sprite is shared.
/// </summary>
public sealed class StarField : IDisposable
{
    private const double BrightestMagnitude = -1.5;
    private const double FaintestMagnitude = 8.0;
    private const int MaxLabels = 45;
    private const float GlowScale = 2.6f;
    private const int SpriteSize = 128;
    private const int ChunkSize = 1500;

    private readonly StarCollection _stars;
    private readonly Vector3[] _positions;
    private readonly Color[] _colours;
    private readonly float[] _sizes;
    private readonly float[] _alpha;
    private readonly double[] _magnitudes;
    private readonly float[] _twinklePhase;
    private readonly float[] _twinkleSpeed;
    private readonly float[] _twinkleAmplitude;
    private readonly bool[] _hasProperName;
    private readonly int[] _labelCandidates;

    private Texture2D _glow;
    private bool _glowReady;

    public StarField(StarCollection stars)
    {
        _stars = stars;
        var count = stars.Count;

        _positions = new Vector3[count];
        _colours = new Color[count];
        _sizes = new float[count];
        _alpha = new float[count];
        _magnitudes = new double[count];
        _twinklePhase = new float[count];
        _twinkleSpeed = new float[count];
        _twinkleAmplitude = new float[count];
        _hasProperName = new bool[count];

        for (var i = 0; i < count; i++)
        {
            var star = stars.Stars[i];
            var brightness = Brightness(star.ApparentMagnitude);

            _positions[i] = new Vector3((float)star.X, (float)star.Y, (float)star.Z);
            _colours[i] = SpectralColours.FromSpectralType(star.SpectralType, star.ColourIndex);
            _sizes[i] = SizeForMagnitude(star.ApparentMagnitude);
            _alpha[i] = 0.55f + 0.45f * brightness;
            _magnitudes[i] = star.ApparentMagnitude;
            _hasProperName[i] = star.HasProperName;

            // Deterministic pseudo-random values so the twinkle is stable between frames.
            var seed = star.Id * 0.6180339887f % 1f;
            _twinklePhase[i] = seed * MathF.Tau;
            _twinkleSpeed[i] = 0.7f + star.Id % 5 * 0.13f;
            _twinkleAmplitude[i] = 0.05f + 0.10f * (1f - brightness);
        }

        // Label proper-named stars first, then stars that only carry a Bayer or Flamsteed
        // designation, so the chart shows real astronomical names rather than catalogue numbers.
        _labelCandidates = Enumerable.Range(0, count)
            .Where(i => _hasProperName[i] || HasDesignation(stars.Stars[i]))
            .OrderBy(i => _hasProperName[i] ? 0 : 1)
            .ThenBy(i => stars.Stars[i].ApparentMagnitude)
            .ToArray();
    }

    /// <summary>Total number of stars in the field.</summary>
    public int StarCount => _positions.Length;

    /// <summary>Number of stars that carry a proper name.</summary>
    public int NamedCount => _hasProperName.Count(named => named);

    /// <summary>Number of stars that can be labelled: proper names plus Bayer/Flamsteed designations.</summary>
    public int LabelCandidateCount => _labelCandidates.Length;

    private static bool HasDesignation(Star star) =>
        !string.IsNullOrWhiteSpace(star.Bayer) || !string.IsNullOrWhiteSpace(star.Flamsteed);

    /// <summary>World position of a star, in parsecs.</summary>
    public Vector3 PositionOf(int index) => _positions[index];

    /// <summary>Draw size of a star, in parsecs, before the glow scale is applied.</summary>
    public float SizeOf(int index) => _sizes[index];

    /// <summary>Display colour of a star.</summary>
    public Color ColourOf(int index) => _colours[index];

    /// <summary>Number of stars that would be drawn with the name and display filters.</summary>
    public int VisibleCount(bool includeUnnamed, StarFilter? filter = null)
    {
        if (filter is null)
        {
            return includeUnnamed ? StarCount : _hasProperName.Count(named => named);
        }

        var count = 0;
        for (var i = 0; i < _positions.Length; i++)
        {
            if (Passes(i, includeUnnamed, filter))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>True when a star passes both the name toggle and the active display filter.</summary>
    private bool Passes(int index, bool includeUnnamed, StarFilter? filter)
    {
        if (!includeUnnamed && !_hasProperName[index])
        {
            return false;
        }

        return filter is null || filter.Matches(_stars.Stars[index]);
    }

    /// <summary>
    /// Normalised brightness for an apparent magnitude, where 1 is the brightest star in the
    /// catalogue and 0 is the faintest.
    /// </summary>
    public static float Brightness(double magnitude) =>
        (float)Math.Clamp((FaintestMagnitude - magnitude) / (FaintestMagnitude - BrightestMagnitude), 0, 1);

    /// <summary>
    /// Maps apparent magnitude to a draw size in parsecs. Brighter stars are larger; the mapping is
    /// deliberately exaggerated because a linear one is invisible at this scale.
    /// </summary>
    public static float SizeForMagnitude(double magnitude)
    {
        var brightness = Brightness(magnitude);
        return 0.12f + 0.55f * brightness * brightness;
    }

    /// <summary>
    /// The twinkle multiplier for a star at a given time. Stays within ±15% so the chart pulses
    /// gently instead of flashing.
    /// </summary>
    public float TwinkleFactor(int index, float time)
    {
        var wave = MathF.Sin(time * _twinkleSpeed[index] + _twinklePhase[index]);
        return Math.Clamp(1f + _twinkleAmplitude[index] * wave, 0.8f, 1.2f);
    }

    /// <summary>Draws the star field in 3D, then its labels in screen space.</summary>
    public void Draw(
        Camera3D camera,
        bool includeUnnamed,
        bool drawLabels,
        float time,
        StarFilter? filter = null)
    {
        EnsureGlowTexture();

        Raylib.BeginMode3D(camera);

        var forward = Vector3.Normalize(camera.Target - camera.Position);
        var right = Vector3.Cross(forward, camera.Up);
        right = right.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(right);
        var up = Vector3.Normalize(Vector3.Cross(right, forward));

        // Transparent glow pixels must not write depth, otherwise each sprite leaves a dark
        // rectangular hole that hides the stars behind it when zoomed in.
        Rlgl.SetBlendMode(BlendMode.Additive);
        Rlgl.DisableDepthMask();
        Rlgl.SetTexture(_glow.Id);

        // The Sun: a golden aura with a hot white core. Keep it a constant apparent size, like a
        // very bright star, instead of a fixed parsec radius that swallows the screen when close.
        var sunSize = Math.Clamp(Vector3.Distance(camera.Position, camera.Target) * 0.032f, 0.02f, 2.4f);
        DrawGlow(Vector3.Zero, right, up, sunSize, new Color(255, 200, 120, 210), 1f);
        DrawGlow(Vector3.Zero, right, up, sunSize * 0.34f, new Color(255, 245, 220, 255), 1f);

        DrawStars(camera, right, up, includeUnnamed, time, filter);

        Rlgl.SetTexture(0);
        Rlgl.EnableDepthMask();
        Rlgl.SetBlendMode(BlendMode.Alpha);

        Raylib.EndMode3D();

        if (drawLabels)
        {
            DrawLabels(camera, includeUnnamed, filter);
        }
    }

    private void DrawStars(
        Camera3D camera,
        Vector3 right,
        Vector3 up,
        bool includeUnnamed,
        float time,
        StarFilter? filter)
    {
        var texture = _glow;

        for (var start = 0; start < _positions.Length; start += ChunkSize)
        {
            var end = Math.Min(start + ChunkSize, _positions.Length);

            Rlgl.SetTexture(texture.Id);
            Rlgl.Begin((int)DrawMode.Quads);

            for (var i = start; i < end; i++)
            {
                if (!Passes(i, includeUnnamed, filter))
                {
                    continue;
                }

                var twinkle = TwinkleFactor(i, time);
                var colour = _colours[i];
                var alpha = (byte)Math.Clamp(_alpha[i] * (0.75f + 0.25f * twinkle) * 255f, 0, 255);
                colour.A = alpha;

                // Cap the on-screen size: without this, a close pass through a dense region stacks
                // dozens of large halos into one screen-filling white blob.
                var distance = Vector3.Distance(_positions[i], camera.Position);
                var half = MathF.Min(_sizes[i] * GlowScale * twinkle, MathF.Max(distance * 0.03f, 0.0004f));

                DrawGlow(_positions[i], right, up, half, colour, 1f);
            }

            Rlgl.End();
        }
    }

    /// <summary>Emits one camera-facing textured quad with the given colour.</summary>
    private static void DrawGlow(Vector3 centre, Vector3 right, Vector3 up, float size, Color colour, float alphaScale)
    {
        var r = right * size;
        var u = up * size;
        var a = (byte)Math.Clamp(colour.A * alphaScale, 0, 255);

        Rlgl.Color4ub(colour.R, colour.G, colour.B, a);

        Rlgl.TexCoord2f(0f, 1f);
        Rlgl.Vertex3f(centre.X - r.X - u.X, centre.Y - r.Y - u.Y, centre.Z - r.Z - u.Z);

        Rlgl.TexCoord2f(1f, 1f);
        Rlgl.Vertex3f(centre.X + r.X - u.X, centre.Y + r.Y - u.Y, centre.Z + r.Z - u.Z);

        Rlgl.TexCoord2f(1f, 0f);
        Rlgl.Vertex3f(centre.X + r.X + u.X, centre.Y + r.Y + u.Y, centre.Z + r.Z + u.Z);

        Rlgl.TexCoord2f(0f, 0f);
        Rlgl.Vertex3f(centre.X - r.X + u.X, centre.Y - r.Y + u.Y, centre.Z - r.Z + u.Z);
    }

    /// <summary>
    /// Chooses which labels to show: the brightest named stars that project inside the viewport,
    /// capped at <see cref="MaxLabels"/> and skipping boxes that would overlap.
    /// </summary>
    public IReadOnlyList<(int Index, Vector2 ScreenPosition)> SelectLabels(
        Camera3D camera,
        int screenWidth,
        int screenHeight,
        bool includeUnnamed = true,
        StarFilter? filter = null)
    {
        var result = new List<(int, Vector2)>();
        var occupied = new List<(float X, float Y, float Width, float Height)>();
        var view = Matrix4x4.CreateLookAt(camera.Position, camera.Target, camera.Up);
        var aspect = (float)screenWidth / MathF.Max(1, screenHeight);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(
            camera.FovY * MathF.PI / 180f, aspect, 0.05f, 5000f);
        var viewProjection = view * projection;

        foreach (var index in _labelCandidates)
        {
            if (result.Count >= MaxLabels)
            {
                break;
            }

            if (!Passes(index, includeUnnamed, filter))
            {
                continue;
            }

            var clip = Vector4.Transform(new Vector4(_positions[index], 1f), viewProjection);
            if (clip.W <= 0.0001f)
            {
                continue;
            }

            var ndc = new Vector3(clip.X / clip.W, clip.Y / clip.W, clip.Z / clip.W);

            var x = (ndc.X * 0.5f + 0.5f) * screenWidth;
            var y = (1f - (ndc.Y * 0.5f + 0.5f)) * screenHeight;

            if (x < 0 || x > screenWidth || y < 0 || y > screenHeight)
            {
                continue;
            }

            // Skip a label if its box would overlap one already placed, so the centre of the
            // chart stays readable instead of turning into a wall of text.
            var width = _stars.Stars[index].DisplayName.Length * 7f + 12f;
            var box = (X: x + 4f, Y: y - 8f, Width: width, Height: 16f);
            if (occupied.Any(other => Overlaps(other, box)))
            {
                continue;
            }

            occupied.Add(box);
            result.Add((index, new Vector2(x, y)));
        }

        return result;
    }

    /// <summary>
    /// Projects a star to screen coordinates. Returns <c>null</c> when the star is behind the camera
    /// or outside the viewport.
    /// </summary>
    public Vector2? Project(Camera3D camera, int index, int screenWidth, int screenHeight)
    {
        var viewProjection = BuildViewProjection(camera, screenWidth, screenHeight);
        return ProjectWith(_positions[index], viewProjection, screenWidth, screenHeight);
    }

    /// <summary>
    /// Finds the star closest to the mouse cursor, within <paramref name="radiusPixels"/>.
    /// Returns <c>null</c> when nothing is under the cursor.
    /// </summary>
    public int? Pick(
        Camera3D camera,
        Vector2 mouse,
        int screenWidth,
        int screenHeight,
        bool includeUnnamed,
        float radiusPixels = 16f,
        StarFilter? filter = null)
    {
        var viewProjection = BuildViewProjection(camera, screenWidth, screenHeight);

        int? best = null;
        var bestDistance = radiusPixels;
        var bestMagnitude = double.MaxValue;

        for (var i = 0; i < _positions.Length; i++)
        {
            if (!Passes(i, includeUnnamed, filter))
            {
                continue;
            }

            var projected = ProjectWith(_positions[i], viewProjection, screenWidth, screenHeight);
            if (projected is null)
            {
                continue;
            }

            var distance = Vector2.Distance(projected.Value, mouse);
            if (distance > radiusPixels)
            {
                continue;
            }

            // Prefer the closest to the cursor; on a tie prefer the brighter star.
            if (distance < bestDistance - 0.5f ||
                (MathF.Abs(distance - bestDistance) <= 0.5f && _magnitudes[i] < bestMagnitude))
            {
                bestDistance = distance;
                bestMagnitude = _magnitudes[i];
                best = i;
            }
        }

        return best;
    }

    private static Matrix4x4 BuildViewProjection(Camera3D camera, int screenWidth, int screenHeight)
    {
        var view = Matrix4x4.CreateLookAt(camera.Position, camera.Target, camera.Up);
        var aspect = (float)screenWidth / MathF.Max(1, screenHeight);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(
            camera.FovY * MathF.PI / 180f, aspect, 0.05f, 5000f);
        return view * projection;
    }

    private static Vector2? ProjectWith(
        Vector3 world, Matrix4x4 viewProjection, int screenWidth, int screenHeight)
    {
        var clip = Vector4.Transform(new Vector4(world, 1f), viewProjection);
        if (clip.W <= 0.0001f)
        {
            return null;
        }

        var ndcX = clip.X / clip.W;
        var ndcY = clip.Y / clip.W;
        var x = (ndcX * 0.5f + 0.5f) * screenWidth;
        var y = (1f - (ndcY * 0.5f + 0.5f)) * screenHeight;

        if (x < 0 || x > screenWidth || y < 0 || y > screenHeight)
        {
            return null;
        }

        return new Vector2(x, y);
    }

    /// <summary>Releases the GPU texture.</summary>
    public void Dispose()
    {
        if (_glowReady)
        {
            Raylib.UnloadTexture(_glow);
            _glowReady = false;
        }
    }

    private void EnsureGlowTexture()
    {
        if (_glowReady)
        {
            return;
        }

        var image = Raylib.GenImageColor(SpriteSize, SpriteSize, new Color(255, 255, 255, 0));
        var centre = (SpriteSize - 1) * 0.5f;

        for (var y = 0; y < SpriteSize; y++)
        {
            for (var x = 0; x < SpriteSize; x++)
            {
                var dx = (x - centre) / centre;
                var dy = (y - centre) / centre;
                var radius = MathF.Sqrt(dx * dx + dy * dy);
                if (radius > 1f)
                {
                    continue;
                }

                // Bright core, smooth quadratic halo, and a faint outer bloom.
                var core = radius < 0.16f ? 1f : 0f;
                var halo = MathF.Pow(1f - radius, 2.6f);
                var bloom = MathF.Pow(1f - radius, 6f) * 0.55f;
                var alpha = Math.Clamp(MathF.Max(core, MathF.Max(halo, bloom)), 0f, 1f);

                Raylib.ImageDrawPixel(ref image, x, y, new Color((byte)255, (byte)255, (byte)255, (byte)(alpha * 255)));
            }
        }

        _glow = Raylib.LoadTextureFromImage(image);
        Raylib.SetTextureFilter(_glow, TextureFilter.Bilinear);
        Raylib.UnloadImage(image);
        _glowReady = true;
    }

    private static bool Overlaps(
        (float X, float Y, float Width, float Height) a,
        (float X, float Y, float Width, float Height) b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width &&
        a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    private void DrawLabels(Camera3D camera, bool includeUnnamed, StarFilter? filter = null)
    {
        var width = Raylib.GetScreenWidth();
        var height = Raylib.GetScreenHeight();

        foreach (var (index, screen) in SelectLabels(camera, width, height, includeUnnamed, filter))
        {
            var star = _stars.Stars[index];
            var label = star.HasProperName
                ? star.DisplayName
                : $"{star.DisplayName} ({star.DistanceLightYears:0.#} ly)";
            var colour = Lighten(_colours[index]);
            Raylib.DrawText(label, (int)screen.X + 4, (int)screen.Y - 6, 14, colour);
        }
    }

    private static Color Lighten(Color colour) => new(
        (byte)Math.Min(255, colour.R + 70),
        (byte)Math.Min(255, colour.G + 70),
        (byte)Math.Min(255, colour.B + 70),
        (byte)255);
}
```

### `src/StarChart/Rendering/StarInfoPanel.cs`

```csharp
using System.Numerics;
using Raylib_cs;
using StarChart.Data;
using StarChart.Models;

namespace StarChart.Rendering;

/// <summary>
/// Draws the details panel shown when a star is hovered or selected.
/// </summary>
public static class StarInfoPanel
{
    private const int Width = 460;
    private const int Padding = 14;
    private const int TitleSize = 20;
    private const int BodySize = 14;
    private const int LineHeight = 19;

    private static readonly Color Background = new(8, 10, 18, 250);
    private static readonly Color Border = new(80, 105, 160, 255);
    private static readonly Color TitleColour = new(255, 255, 255, 255);
    private static readonly Color BodyColour = new(200, 208, 220, 255);
    private static readonly Color AccentColour = new(140, 200, 255, 255);
    private static readonly Color FactColour = new(255, 215, 150, 255);

    /// <summary>Draws the panel near <paramref name="anchor"/>, kept inside the window.</summary>
    public static void Draw(Star star, StarFact? facts, Vector2 anchor, int screenWidth, int screenHeight)
    {
        var lines = BuildLines(star, facts);
        var height = Padding * 2 + TitleSize + 8 + lines.Count * LineHeight;

        var x = anchor.X + 22;
        var y = anchor.Y + 22;
        if (x + Width > screenWidth - 8)
        {
            x = anchor.X - Width - 22;
        }

        if (y + height > screenHeight - 8)
        {
            y = screenHeight - height - 8;
        }

        x = Math.Clamp(x, 8, Math.Max(8, screenWidth - Width - 8));
        y = Math.Clamp(y, 8, Math.Max(8, screenHeight - height - 8));

        Raylib.DrawRectangle((int)x, (int)y, Width, height, Background);
        Raylib.DrawRectangleLines((int)x, (int)y, Width, height, Border);

        Raylib.DrawText(star.DisplayName, (int)x + Padding, (int)y + Padding, TitleSize, TitleColour);

        var lineY = (int)y + Padding + TitleSize + 8;
        foreach (var (text, colour) in lines)
        {
            Raylib.DrawText(text, (int)x + Padding, lineY, BodySize, colour);
            lineY += LineHeight;
        }
    }

    private static List<(string Text, Color Colour)> BuildLines(Star star, StarFact? facts)
    {
        var lines = new List<(string, Color)>();
        var maxWidth = Width - Padding * 2;

        void Add(string? text, Color colour)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            foreach (var wrapped in Wrap(text, maxWidth, BodySize))
            {
                lines.Add((wrapped, colour));
            }
        }

        var constellation = Constellations.FullName(star.Constellation) ?? star.Constellation;
        var subtitle = string.Join("  ·  ", new[] { constellation, star.SpectralType }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
        Add(subtitle, AccentColour);

        Add(StarDescription.Describe(star), FactColour);

        Add($"Distance  {star.DistanceLightYears:0.##} ly  ({star.DistanceParsecs:0.###} pc)", BodyColour);
        Add($"Magnitude {star.ApparentMagnitude:0.##}   ·   B−V {(star.ColourIndex is double ci ? ci.ToString("0.00") : "unknown")}", BodyColour);
        Add($"RA {star.RightAscensionDeg:0.###}°   ·   Dec {star.DeclinationDeg:0.###}°", BodyColour);

        var catalogue = new List<string>();
        if (!string.IsNullOrWhiteSpace(star.HipparcosId)) catalogue.Add($"HIP {star.HipparcosId}");
        if (!string.IsNullOrWhiteSpace(star.GlieseId)) catalogue.Add(star.GlieseId!);
        if (!string.IsNullOrWhiteSpace(star.HenryDraperId)) catalogue.Add($"HD {star.HenryDraperId}");
        Add(catalogue.Count > 0 ? string.Join("  ·  ", catalogue) : null, BodyColour);

        var designation = new List<string>();
        if (!string.IsNullOrWhiteSpace(star.Bayer)) designation.Add($"Bayer {star.Bayer}");
        if (!string.IsNullOrWhiteSpace(star.Flamsteed)) designation.Add($"Flamsteed {star.Flamsteed}");
        Add(designation.Count > 0 ? string.Join("  ·  ", designation) : null, BodyColour);

        if (facts is not null)
        {
            Add($"Age  {facts.Age}", FactColour);
            Add($"Discovered  {facts.Discovered}", FactColour);
            Add(facts.Note, FactColour);
        }

        return lines;
    }

    private static IEnumerable<string> Wrap(string text, int maxWidth, int fontSize)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var current = string.Empty;

        foreach (var word in words)
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (Raylib.MeasureText(candidate, fontSize) <= maxWidth)
            {
                current = candidate;
            }
            else
            {
                if (current.Length > 0)
                {
                    yield return current;
                }

                current = word;
            }
        }

        if (current.Length > 0)
        {
            yield return current;
        }
    }
}
```

### `src/StarChart/Rendering/TourOverlay.cs`

```csharp
using Raylib_cs;
using StarChart.Navigation;

namespace StarChart.Rendering;

/// <summary>Cinematic letterbox and captions for the guided tour.</summary>
public static class TourOverlay
{
    private const int TopBar = 58;
    private const int BottomBar = 122;

    private static readonly Color Bar = new(2, 3, 7, 238);
    private static readonly Color Accent = new(120, 185, 255, 255);
    private static readonly Color NameColour = new(244, 247, 252, 255);
    private static readonly Color CaptionColour = new(190, 202, 220, 255);
    private static readonly Color HintColour = new(120, 135, 160, 255);

    public static void Draw(StarTour tour, bool flying, float elapsed)
    {
        var width = Raylib.GetScreenWidth();
        var height = Raylib.GetScreenHeight();

        Raylib.DrawRectangle(0, 0, width, TopBar, Bar);
        Raylib.DrawRectangle(0, height - BottomBar, width, BottomBar, Bar);
        Raylib.DrawRectangle(0, TopBar - 2, width, 2, new Color(30, 55, 88, 255));
        Raylib.DrawRectangle(0, height - BottomBar, width, 2, new Color(30, 55, 88, 255));

        Raylib.DrawText("GUIDED TOUR", 24, 19, 18, Accent);
        Raylib.DrawText("of the local neighbourhood", 168, 22, 14, HintColour);
        var progress = $"STOP {tour.Index + 1} OF {tour.Count}";
        var progressWidth = Raylib.MeasureText(progress, 14);
        Raylib.DrawText(progress, width - progressWidth - 24, 22, 14, HintColour);

        var stop = tour.Current;
        Raylib.DrawText(stop.StarName, 24, height - BottomBar + 18, 24, NameColour);
        Raylib.DrawText(stop.Caption, 24, height - BottomBar + 50, 16, CaptionColour);

        var hint = tour.IsLast
            ? "Space finish   |   Backspace previous   |   T or Esc end tour"
            : "Space next   |   Backspace previous   |   T or Esc end tour";
        var hintWidth = Raylib.MeasureText(hint, 13);
        Raylib.DrawText(hint, width - hintWidth - 24, height - 34, 13, HintColour);

        if (flying)
        {
            Raylib.DrawText("travelling...", width - 124, height - BottomBar + 22, 13, Accent);
        }

        var fraction = tour.Count == 0 ? 0f : (tour.Index + 1f) / tour.Count;
        Raylib.DrawRectangle(0, height - 4, width, 4, new Color(15, 24, 38, 255));
        Raylib.DrawRectangle(0, height - 4, (int)(width * fraction), 4, Accent);

        // A soft vignette at the very start of a stop helps the caption settle.
        if (elapsed < 0.35f)
        {
            var alpha = (byte)(70 * (1f - elapsed / 0.35f));
            Raylib.DrawRectangle(0, 0, width, height, new Color((byte)0, (byte)0, (byte)0, alpha));
        }
    }
}
```

### `src/StarChart/StarChart.csproj`

```xml
﻿<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Raylib-cs" Version="8.1.0" />
  </ItemGroup>

  <ItemGroup>
    <Content Include="../../data/stars.csv" Link="data/stars.csv" CopyToOutputDirectory="PreserveNewest" />
    <Content Include="../../data/star-facts.json" Link="data/star-facts.json" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>

</Project>
```

### `tests/StarChart.Tests/ConstellationsTests.cs`

```csharp
using StarChart.Data;

namespace StarChart.Tests;

/// <summary>Tests for the IAU constellation abbreviation table used by the details panel.</summary>
public class ConstellationsTests
{
    /// <summary>Common three-letter abbreviations resolve to their full IAU names.</summary>
    [Theory]
    [InlineData("CMa", "Canis Major")]
    [InlineData("Cen", "Centaurus")]
    [InlineData("UMa", "Ursa Major")]
    [InlineData("Boo", "Boötes")]
    [InlineData("psa", "Piscis Austrinus")]
    public void FullName_ResolvesAbbreviations(string abbreviation, string expected)
    {
        Assert.Equal(expected, Constellations.FullName(abbreviation));
    }

    /// <summary>Unknown, blank and null abbreviations produce no name.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Xyz")]
    public void FullName_ReturnsNull_ForUnknownInput(string? abbreviation)
    {
        Assert.Null(Constellations.FullName(abbreviation));
    }

    /// <summary>All 88 IAU constellations are present.</summary>
    [Fact]
    public void FullName_CoversEveryIauConstellation()
    {
        Assert.Equal(88, Constellations.Count);
    }
}
```

### `tests/StarChart.Tests/DustFieldTests.cs`

```csharp
using System.Numerics;
using StarChart.Rendering;

namespace StarChart.Tests;

/// <summary>Tests for the dust cloud's wrapping and distribution.</summary>
public class DustFieldTests
{
    /// <summary>The field always has the same number of motes.</summary>
    [Fact]
    public void Constructor_CreatesParticles()
    {
        Assert.Equal(DustField.ParticleCount, new DustField().Count);
    }

    /// <summary>Two fields with the same seed are identical, which keeps screenshots reproducible.</summary>
    [Fact]
    public void Constructor_IsDeterministic()
    {
        var a = new DustField(7);
        var b = new DustField(7);

        Assert.Equal(a.PositionOf(0), b.PositionOf(0));
        Assert.Equal(a.PositionOf(99), b.PositionOf(99));
    }

    /// <summary>Different seeds produce different layouts.</summary>
    [Fact]
    public void Constructor_DifferentSeedsDiffer()
    {
        var a = new DustField(1);
        var b = new DustField(2);

        Assert.NotEqual(a.PositionOf(0), b.PositionOf(0));
    }

    /// <summary>All dust stays inside the cube around the camera after an update.</summary>
    [Theory]
    [InlineData(0f, 0f, 0f, 5f)]
    [InlineData(120f, -4f, 33f, 2f)]
    [InlineData(-500f, 10f, 500f, 0.5f)]
    public void Update_KeepsParticlesInsideCube(float x, float y, float z, float radius)
    {
        var dust = new DustField();
        var camera = new Vector3(x, y, z);

        dust.Update(camera, radius);

        for (var i = 0; i < dust.Count; i++)
        {
            var delta = dust.PositionOf(i) - camera;
            Assert.InRange(delta.X, -radius, radius);
            Assert.InRange(delta.Y, -radius, radius);
            Assert.InRange(delta.Z, -radius, radius);
        }
    }

    /// <summary>A big camera jump wraps motes instead of stretching them across space.</summary>
    [Fact]
    public void Update_WrapsAfterLargeJump()
    {
        var dust = new DustField();
        var before = dust.PositionOf(0);

        dust.Update(new Vector3(1000, 0, 0), 1f);

        var delta = dust.PositionOf(0) - new Vector3(1000, 0, 0);
        Assert.InRange(delta.Length(), 0f, 1.75f);
        Assert.NotEqual(before, dust.PositionOf(0));
    }

    /// <summary>Wrapping preserves a value already inside the range.</summary>
    [Theory]
    [InlineData(0f, 2f, 0f)]
    [InlineData(1.5f, 2f, 1.5f)]
    [InlineData(-1.5f, 2f, -1.5f)]
    [InlineData(2f, 2f, -2f)]
    [InlineData(-2f, 2f, -2f)] // half-open interval: -half is inside
    [InlineData(5f, 2f, 1f)]
    [InlineData(-5f, 2f, -1f)]
    public void Wrap_KeepsCoordinateInsideRange(float value, float half, float expected)
    {
        Assert.Equal(expected, DustField.Wrap(value, half), 4);
    }

    /// <summary>A zero radius collapses safely rather than dividing by zero.</summary>
    [Fact]
    public void Update_HandlesZeroRadius()
    {
        var dust = new DustField();

        dust.Update(new Vector3(3, 0, 0), 0f);

        Assert.Equal(0.05f, dust.Radius, 4);
    }
}
```

### `tests/StarChart.Tests/NavigationTests.cs`

```csharp
using System.Numerics;
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for the local star list and the bearing / path maths.</summary>
public class NavigationTests
{
    private const string Header =
        "id,proper,hip,gl,hd,spect,dist_pc,mag,ci,ra_deg,dec_deg,x_pc,y_pc,z_pc,constellation,bayer,flamsteed,var";

    private static StarCollection Collection(params string[] rows) =>
        StarCollection.FromCsv(new StringReader(string.Join("\n", new[] { Header }.Concat(rows))));

    private static StarCollection Sample() => Collection(
        "0,Sol,,,,G2V,0.0,-26.7,0.656,0,0,0,0,0,,,,",
        "1,Close,,,,K2V,1.0,6.0,1.0,0,0,1,0,0,,,,",
        "2,Mid,,,,G2V,3.0,5.0,0.6,0,0,3,0,0,,,,",
        "3,High,,,,A1V,5.0,2.0,0.0,0,0,0,5,0,,,,",
        "4,Far,,,,M5V,10.0,9.0,1.8,0,0,0,0,10,,,,");

    /// <summary>Neighbours are ordered by distance from the focus.</summary>
    [Fact]
    public void Nearest_OrdersByDistance()
    {
        var list = StarNeighbourhood.Nearest(Sample(), Vector3.Zero, 7);

        Assert.Equal(
            new[] { "Close", "Mid", "High", "Far" },
            list.Select(n => n.Name).ToArray());
    }

    /// <summary>The focus star itself never appears in its own neighbourhood.</summary>
    [Fact]
    public void Nearest_ExcludesFocusStar()
    {
        var list = StarNeighbourhood.Nearest(Sample(), new Vector3(1, 0, 0), 7);

        Assert.DoesNotContain(list, n => n.Name == "Close");
        Assert.Equal("Sol", list[0].Name);
    }

    /// <summary>The list respects the requested count.</summary>
    [Fact]
    public void Nearest_RespectsCount()
    {
        Assert.Equal(2, StarNeighbourhood.Nearest(Sample(), Vector3.Zero, 2).Count);
        Assert.Empty(StarNeighbourhood.Nearest(Sample(), Vector3.Zero, 0));
    }

    /// <summary>Distances are reported in light years.</summary>
    [Fact]
    public void Nearest_ReportsLightYears()
    {
        var closest = StarNeighbourhood.Nearest(Sample(), Vector3.Zero, 1)[0];

        Assert.Equal(1.0 * Star.LightYearsPerParsec, closest.DistanceLightYears, 3);
    }

    /// <summary>Bearing is measured from +X towards +Z and wrapped to 0–360.</summary>
    [Theory]
    [InlineData(1f, 0f, 0f, 0.0)]
    [InlineData(0f, 0f, 1f, 90.0)]
    [InlineData(-1f, 0f, 0f, 180.0)]
    [InlineData(0f, 0f, -1f, 270.0)]
    [InlineData(1f, 0f, 1f, 45.0)]
    public void Bearing_IsMeasuredFromPositiveX(float x, float y, float z, double expected)
    {
        Assert.Equal(expected, FlightMath.BearingDegrees(new Vector3(x, y, z)), 3);
    }

    /// <summary>Path is the elevation above the horizontal plane, in −90 to +90 degrees.</summary>
    [Theory]
    [InlineData(1f, 1f, 0f, 45.0)]
    [InlineData(0f, 1f, 0f, 90.0)]
    [InlineData(1f, -1f, 0f, -45.0)]
    [InlineData(1f, 0f, 0f, 0.0)]
    public void Path_IsElevation(float x, float y, float z, double expected)
    {
        Assert.Equal(expected, FlightMath.PathDegrees(new Vector3(x, y, z)), 3);
    }

    /// <summary>A zero-length direction has no meaningful angles but must not produce NaN.</summary>
    [Fact]
    public void Angles_AreSafeAtZeroLength()
    {
        Assert.Equal(0.0, FlightMath.PathDegrees(Vector3.Zero));
        Assert.False(double.IsNaN(FlightMath.BearingDegrees(Vector3.Zero)));
    }

    /// <summary>Distances between two points convert parsecs to light years.</summary>
    [Fact]
    public void DistanceLightYears_ConvertsParsecs()
    {
        Assert.Equal(Star.LightYearsPerParsec, FlightMath.DistanceLightYears(Vector3.Zero, new Vector3(1, 0, 0)), 3);
        Assert.Equal(30.0 * Star.LightYearsPerParsec, FlightMath.DistanceLightYears(Vector3.Zero, new Vector3(0, 0, 30)), 3);
    }
}
```

### `tests/StarChart.Tests/OrbitCameraTests.cs`

```csharp
using System.Numerics;
using StarChart.Rendering;

namespace StarChart.Tests;

/// <summary>Tests for <see cref="OrbitCamera"/> maths.</summary>
public class OrbitCameraTests
{
    /// <summary>The camera sits exactly <c>Distance</c> from its target.</summary>
    [Fact]
    public void Position_IsDistanceFromTarget()
    {
        var camera = new OrbitCamera();

        Assert.Equal(camera.Distance, Vector3.Distance(camera.Position, camera.Target), 3);
    }

    /// <summary>Orbiting moves the camera but keeps the radius.</summary>
    [Fact]
    public void Orbit_KeepsDistanceAndMovesPosition()
    {
        var camera = new OrbitCamera();
        var before = camera.Position;

        camera.Orbit(0.5f, 0.1f);

        Assert.NotEqual(before, camera.Position);
        Assert.Equal(camera.Distance, Vector3.Distance(camera.Position, camera.Target), 3);
    }

    /// <summary>Pitch is clamped so the camera never flips over the poles.</summary>
    [Fact]
    public void Orbit_ClampsPitch()
    {
        var camera = new OrbitCamera();

        camera.Orbit(0, 100f);
        Assert.Equal(OrbitCamera.MaxPitch, camera.Pitch, 4);

        camera.Orbit(0, -200f);
        Assert.Equal(OrbitCamera.MinPitch, camera.Pitch, 4);
    }

    /// <summary>Positive zoom moves the camera closer.</summary>
    [Fact]
    public void Zoom_InReducesDistance()
    {
        var camera = new OrbitCamera();
        var before = camera.DesiredDistance;

        camera.Zoom(1f);

        Assert.True(camera.DesiredDistance < before);
    }

    /// <summary>Zoom never goes closer than the minimum distance.</summary>
    [Fact]
    public void Zoom_ClampsToMinimum()
    {
        var camera = new OrbitCamera();

        for (var i = 0; i < 200; i++)
        {
            camera.Zoom(1f);
        }

        Assert.Equal(camera.MinDistance, camera.DesiredDistance, 4);
    }

    /// <summary>Zoom never goes further than the maximum distance.</summary>
    [Fact]
    public void Zoom_ClampsToMaximum()
    {
        var camera = new OrbitCamera();

        for (var i = 0; i < 200; i++)
        {
            camera.Zoom(-1f);
        }

        Assert.Equal(camera.MaxDistance, camera.DesiredDistance, 4);
    }

    /// <summary>Panning shifts the target and the camera follows.</summary>
    [Fact]
    public void Pan_MovesTarget()
    {
        var camera = new OrbitCamera();
        var before = camera.Target;

        camera.Pan(5f, 0);

        Assert.NotEqual(before, camera.Target);
        Assert.Equal(camera.Distance, Vector3.Distance(camera.Position, camera.Target), 3);
    }

    /// <summary>Reset restores the default view.</summary>
    [Fact]
    public void Reset_RestoresDefaults()
    {
        var camera = new OrbitCamera();
        camera.Orbit(2f, 1f);
        camera.Zoom(3f);
        camera.Pan(10f, -4f);

        camera.Reset();

        Assert.Equal(Vector3.Zero, camera.Target);
        Assert.Equal(OrbitCamera.DefaultDistance, camera.Distance, 3);
        Assert.Equal(OrbitCamera.DefaultDistance, Vector3.Distance(camera.Position, camera.Target), 3);
    }

    /// <summary>The forward vector always points from the camera at the target.</summary>
    [Fact]
    public void Forward_PointsAtTarget()
    {
        var camera = new OrbitCamera();
        var expected = Vector3.Normalize(camera.Target - camera.Position);

        Assert.Equal(expected.X, camera.Forward.X, 4);
        Assert.Equal(expected.Y, camera.Forward.Y, 4);
        Assert.Equal(expected.Z, camera.Forward.Z, 4);
    }

    /// <summary>Looking at a point recentres the camera without changing zoom.</summary>
    [Fact]
    public void LookAt_ChangesTargetOnly()
    {
        var camera = new OrbitCamera();
        var distance = camera.Distance;

        camera.LookAt(new Vector3(1, 2, 3));

        Assert.Equal(new Vector3(1, 2, 3), camera.Target);
        Assert.Equal(distance, camera.Distance, 3);
    }

    /// <summary>Zoom glides towards its target instead of snapping.</summary>
    [Fact]
    public void Update_SmoothsDistanceTowardsTarget()
    {
        var camera = new OrbitCamera();
        var start = camera.Distance;

        camera.Zoom(2f);
        Assert.True(camera.Distance > camera.DesiredDistance);
        Assert.Equal(start, camera.Distance, 4);

        for (var i = 0; i < 120; i++)
        {
            camera.Update(0.05f);
        }

        Assert.Equal(camera.DesiredDistance, camera.Distance, 2);
    }

    /// <summary>Disabling smooth zoom makes zoom instant, which is used in tests and demos.</summary>
    [Fact]
    public void Zoom_IsInstant_WhenSmoothingDisabled()
    {
        var camera = new OrbitCamera { SmoothZoom = false };

        camera.Zoom(1f);

        Assert.Equal(camera.DesiredDistance, camera.Distance, 4);
    }

    /// <summary>Moving forward flies along the view direction, including pitch.</summary>
    [Fact]
    public void Move_ForwardFollowsViewDirection()
    {
        var camera = new OrbitCamera();
        var before = camera.Target;

        camera.Move(2f, 0, 0);

        var delta = camera.Target - before;
        Assert.Equal(2f, delta.Length(), 3);
        Assert.Equal(camera.Forward.X, delta.X / 2f, 3);
        Assert.Equal(camera.Forward.Y, delta.Y / 2f, 3);
        Assert.Equal(camera.Forward.Z, delta.Z / 2f, 3);
    }

    /// <summary>Strafing moves sideways without changing height.</summary>
    [Fact]
    public void Move_RightStrafesHorizontally()
    {
        var camera = new OrbitCamera();
        var before = camera.Target;

        camera.Move(0, 3f, 0);

        Assert.Equal(before.Y, camera.Target.Y, 4);
        Assert.Equal(3f, Vector3.Distance(before, camera.Target), 3);
    }

    /// <summary>Vertical movement only changes the target height.</summary>
    [Fact]
    public void Move_UpChangesHeightOnly()
    {
        var camera = new OrbitCamera();

        camera.Move(0, 0, 5f);

        Assert.Equal(5f, camera.Target.Y, 4);
        Assert.Equal(0f, camera.Target.X, 4);
        Assert.Equal(0f, camera.Target.Z, 4);
    }

    /// <summary>Starting a flight marks the camera as flying.</summary>
    [Fact]
    public void FlyTo_StartsFlight()
    {
        var camera = new OrbitCamera();

        camera.FlyTo(new Vector3(10, 0, 0), 2f, 1f);

        Assert.True(camera.IsFlying);
    }

    /// <summary>Half-way through a flight the camera is half-way between the two targets.</summary>
    [Fact]
    public void Update_HalfWay_MovesCameraHalfWay()
    {
        var camera = new OrbitCamera();
        camera.FlyTo(new Vector3(10, 0, 0), 2f, 2f);

        for (var i = 0; i < 20; i++)
        {
            camera.Update(0.05f);
        }

        Assert.Equal(5f, camera.Target.X, 2);
        Assert.InRange(camera.Distance, 2f, OrbitCamera.DefaultDistance);
        Assert.True(camera.IsFlying);
    }

    /// <summary>Finishing a flight lands exactly on the destination and stops flying.</summary>
    [Fact]
    public void Update_CompletesFlightExactly()
    {
        var camera = new OrbitCamera();
        var destination = new Vector3(-3, 4, 5);
        camera.FlyTo(destination, 1.5f, 1f);

        for (var i = 0; i < 40; i++)
        {
            camera.Update(0.05f);
        }

        Assert.False(camera.IsFlying);
        Assert.Equal(destination, camera.Target);
        Assert.Equal(1.5f, camera.Distance, 4);
        Assert.Equal(1.5f, camera.DesiredDistance, 4);
    }

    /// <summary>Cancelling a flight stops further interpolation.</summary>
    [Fact]
    public void CancelFlight_StopsMovement()
    {
        var camera = new OrbitCamera();
        camera.FlyTo(new Vector3(100, 0, 0), 2f, 5f);
        camera.Update(0.5f);

        camera.CancelFlight();
        var afterCancel = camera.Target;
        camera.Update(1f);

        Assert.False(camera.IsFlying);
        Assert.Equal(afterCancel, camera.Target);
    }

    /// <summary>Easing is slow at both ends and reaches exact endpoints.</summary>
    [Fact]
    public void SmoothStep_EasesInAndOut()
    {
        Assert.Equal(0f, OrbitCamera.SmoothStep(0f));
        Assert.Equal(1f, OrbitCamera.SmoothStep(1f));
        Assert.Equal(0.5f, OrbitCamera.SmoothStep(0.5f), 4);
        Assert.True(OrbitCamera.SmoothStep(0.1f) < 0.1f);
        Assert.True(OrbitCamera.SmoothStep(0.9f) > 0.9f);
    }

    /// <summary>Easing clamps out-of-range input instead of producing wild values.</summary>
    [Theory]
    [InlineData(-2f)]
    [InlineData(4f)]
    public void SmoothStep_ClampsInput(float t)
    {
        Assert.InRange(OrbitCamera.SmoothStep(t), 0f, 1f);
    }

    /// <summary>A negative frame time must not rewind the flight.</summary>
    [Fact]
    public void Update_NegativeDeltaTime_DoesNotRewind()
    {
        var camera = new OrbitCamera();
        camera.FlyTo(new Vector3(10, 0, 0), 2f, 1f);
        camera.Update(0.5f);
        var position = camera.Target;

        camera.Update(-5f);

        Assert.Equal(position, camera.Target);
    }
}
```

### `tests/StarChart.Tests/PhotoModeTests.cs`

```csharp
using StarChart.Rendering;

namespace StarChart.Tests;

/// <summary>Tests for photo-mode file naming and messages.</summary>
public class PhotoModeTests
{
    /// <summary>Names are timestamped down to the second and end in .png.</summary>
    [Fact]
    public void FileName_IsTimestampedAndSafe()
    {
        var name = PhotoMode.FileName(new DateTime(2026, 12, 11, 20, 5, 9));

        Assert.Equal("photo-20261211-200509.png", name);
        Assert.DoesNotContain(':', name);
        Assert.EndsWith(".png", name);
    }

    /// <summary>Different seconds produce different names.</summary>
    [Fact]
    public void FileName_ChangesWithTime()
    {
        var first = PhotoMode.FileName(new DateTime(2026, 12, 11, 20, 5, 9));
        var second = PhotoMode.FileName(new DateTime(2026, 12, 11, 20, 5, 10));

        Assert.NotEqual(first, second);
    }

    /// <summary>The on-screen confirmation includes the file name.</summary>
    [Fact]
    public void SavedMessage_IncludesFileName()
    {
        Assert.Equal("Saved photo-20261211-200509.png", PhotoMode.SavedMessage("photo-20261211-200509.png"));
    }
}
```

### `tests/StarChart.Tests/SpectralColoursTests.cs`

```csharp
using Raylib_cs;
using StarChart.Rendering;

namespace StarChart.Tests;

/// <summary>Tests for <see cref="SpectralColours"/>.</summary>
public class SpectralColoursTests
{
    /// <summary>O-type stars are blue: blue channel dominates red.</summary>
    [Fact]
    public void FromSpectralType_OClass_IsBlue()
    {
        var colour = SpectralColours.FromSpectralType("O5V");

        Assert.True(colour.B > colour.R);
    }

    /// <summary>M-type stars are red: red channel dominates blue.</summary>
    [Fact]
    public void FromSpectralType_MClass_IsRed()
    {
        var colour = SpectralColours.FromSpectralType("M5Ve");

        Assert.True(colour.R > colour.B);
    }

    /// <summary>The sequence O→M gets progressively redder (red minus blue increases).</summary>
    [Fact]
    public void FromSpectralType_SequenceGetsRedder()
    {
        var classes = new[] { "O5", "B5", "A5", "F5", "G5", "K5", "M5" };
        var redMinusBlue = classes
            .Select(c => SpectralColours.FromSpectralType(c))
            .Select(c => c.R - c.B)
            .ToArray();

        for (var i = 1; i < redMinusBlue.Length; i++)
        {
            Assert.True(redMinusBlue[i] >= redMinusBlue[i - 1],
                $"{classes[i]} is not redder than {classes[i - 1]}");
        }
    }

    /// <summary>Lower-case luminosity prefixes such as "sd" are skipped when finding the class.</summary>
    [Fact]
    public void FromSpectralType_SkipsLuminosityPrefix()
    {
        var subdwarf = SpectralColours.FromSpectralType("sdM4");
        var plain = SpectralColours.FromSpectralType("M4");

        Assert.Equal(plain, subdwarf);
    }

    /// <summary>D-type spectra are white dwarfs, which should stay blue-white.</summary>
    [Fact]
    public void FromSpectralType_WhiteDwarf_IsBlueWhite()
    {
        var colour = SpectralColours.FromSpectralType("DA2");

        Assert.True(colour.B >= colour.R);
    }

    /// <summary>An empty spectral type falls back to the colour index.</summary>
    [Fact]
    public void FromSpectralType_UsesColourIndex_WhenSpectralTypeMissing()
    {
        var fromIndex = SpectralColours.FromSpectralType(null, 0.65);

        Assert.Equal(SpectralColours.FromColourIndex(0.65), fromIndex);
    }

    /// <summary>No spectral or colour data yields the neutral unknown colour.</summary>
    [Fact]
    public void FromSpectralType_ReturnsUnknown_WhenNoData()
    {
        Assert.Equal(SpectralColours.Unknown, SpectralColours.FromSpectralType("", null));
        Assert.Equal(SpectralColours.Unknown, SpectralColours.FromSpectralType(null, double.NaN));
    }

    /// <summary>Colour index interpolation clamps at both ends.</summary>
    [Fact]
    public void FromColourIndex_ClampsOutOfRangeValues()
    {
        Assert.Equal(SpectralColours.FromColourIndex(-0.4), SpectralColours.FromColourIndex(-5));
        Assert.Equal(SpectralColours.FromColourIndex(2.0), SpectralColours.FromColourIndex(5));
    }

    /// <summary>Cool colour indices are redder than hot ones.</summary>
    [Fact]
    public void FromColourIndex_HotIsBluerThanCool()
    {
        var hot = SpectralColours.FromColourIndex(-0.2);
        var cool = SpectralColours.FromColourIndex(1.6);

        Assert.True(hot.B > cool.B);
        Assert.True(cool.R > hot.R);
    }
}
```

### `tests/StarChart.Tests/StarChart.Tests.csproj`

```xml
﻿<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="coverlet.collector" Version="6.0.4" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.5" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\src\StarChart\StarChart.csproj" />
  </ItemGroup>

</Project>
```

### `tests/StarChart.Tests/StarCollectionTests.cs`

```csharp
using StarChart.Models;

namespace StarChart.Tests;

/// <summary>Tests for <see cref="StarCollection"/> loading, parsing and lookup behaviour.</summary>
public class StarCollectionTests
{
    private const string Header =
        "id,proper,hip,gl,spect,dist_pc,mag,ci,ra_deg,dec_deg,x_pc,y_pc,z_pc,constellation,bayer,flamsteed";

    private static StarCollection Parse(params string[] rows) =>
        StarCollection.FromCsv(new StringReader(string.Join("\n", new[] { Header }.Concat(rows))));

    /// <summary>Every data row in the CSV becomes one star.</summary>
    [Fact]
    public void FromCsv_ParsesAllRows()
    {
        var collection = Parse(
            "1,Sol,,,G2V,0.0,-26.7,0.656,0,0,0,0,0,,,",
            "2,Proxima Centauri,70890,Gl 551,M5Ve,1.2959,11.01,1.807,14.49,-62.68,-0.47,-0.36,-1.15,Cen,,");

        Assert.Equal(2, collection.Count);
        Assert.Equal("Sol", collection.Stars[0].DisplayName);
        Assert.Equal(1.2959, collection.Stars[1].DistanceParsecs, 4);
    }

    /// <summary>Blank optional fields are stored as null, not empty strings.</summary>
    [Fact]
    public void FromCsv_TreatsBlankOptionalFieldsAsNull()
    {
        var star = Parse("3,,,Gl 65A,,2.0,9.0,,0,0,1,1,1,Cet,,").Stars[0];

        Assert.Null(star.ProperName);
        Assert.Null(star.HipparcosId);
        Assert.Null(star.ColourIndex);
        Assert.Equal("Gl 65A", star.GlieseId);
        Assert.Equal("Gl 65A", star.DisplayName);
    }

    /// <summary>Quoted fields containing commas are parsed as a single value.</summary>
    [Fact]
    public void FromCsv_HandlesQuotedFieldsContainingCommas()
    {
        var star = Parse("4,\"Star, With Comma\",,,K0V,3.0,8.0,,0,0,3,3,3,,,").Stars[0];

        Assert.Equal("Star, With Comma", star.ProperName);
    }

    /// <summary>Escaped quotes inside a quoted field are unescaped.</summary>
    [Fact]
    public void FromCsv_HandlesEscapedQuotes()
    {
        var star = Parse("5,\"Barnard\"\"s Star\",,,M4V,1.8,9.5,,0,0,1,1,1,,,").Stars[0];

        Assert.Equal("Barnard\"s Star", star.ProperName);
    }

    /// <summary>Named and unnamed stars can be filtered separately.</summary>
    [Fact]
    public void Filters_SplitNamedAndUnnamedStars()
    {
        var collection = Parse(
            "1,Sirius,,,A1V,2.64,-1.46,0,0,0,1,1,1,CMa,,",
            "2,,,Gl 65A,M5V,2.0,9.0,,0,0,1,1,1,Cet,,");

        Assert.Single(collection.WithProperName());
        Assert.Single(collection.WithoutProperName());
    }

    /// <summary>Lookup by name is case-insensitive and trims whitespace.</summary>
    [Fact]
    public void FindByName_IsCaseInsensitive()
    {
        var collection = Parse("1,Sirius,,,A1V,2.64,-1.46,0,0,0,1,1,1,CMa,,");

        Assert.NotNull(collection.FindByName("  sirius "));
        Assert.Null(collection.FindByName("Not A Star"));
    }

    /// <summary>Nearest-neighbour search finds the star closest to a 3D position.</summary>
    [Fact]
    public void NearestTo_FindsClosestStar()
    {
        var collection = Parse(
            "1,Alpha,,,G2V,1.0,0,,0,0,0,0,0,,,",
            "2,Beta,,,G2V,10.0,0,,0,0,10,0,0,,,",
            "3,Gamma,,,G2V,20.0,0,,0,0,20,0,0,,,");

        var nearest = collection.NearestTo(9, 0, 0);

        Assert.Equal("Beta", nearest!.DisplayName);
    }

    /// <summary>Distance filtering uses light years, not parsecs.</summary>
    [Fact]
    public void WithinLightYears_ConvertsCorrectly()
    {
        var collection = Parse(
            "1,Near,,,G2V,3.0,0,,0,0,3,0,0,,,",
            "2,Far,,,G2V,30.0,0,,0,0,30,0,0,,,");

        var result = collection.WithinLightYears(10).ToList();

        Assert.Single(result);
        Assert.Equal("Near", result[0].DisplayName);
    }

    /// <summary>A malformed numeric field produces a helpful error with the line number.</summary>
    [Fact]
    public void FromCsv_Throws_OnInvalidNumber()
    {
        var exception = Assert.Throws<InvalidDataException>(() =>
            Parse("1,Sirius,,,A1V,not-a-number,0,,0,0,1,1,1,,,"));

        Assert.Contains("dist_pc", exception.Message);
        Assert.Contains("line 2", exception.Message);
    }

    /// <summary>A header missing a required column is rejected.</summary>
    [Fact]
    public void FromCsv_Throws_WhenHeaderMissingRequiredColumn()
    {
        var csv = "id,proper\n1,Sirius";

        Assert.Throws<InvalidDataException>(() => StarCollection.FromCsv(new StringReader(csv)));
    }

    /// <summary>Loading a file that does not exist fails clearly.</summary>
    [Fact]
    public void Load_Throws_WhenFileMissing()
    {
        Assert.Throws<FileNotFoundException>(() => StarCollection.Load("/definitely/not/here.csv"));
    }
}
```

### `tests/StarChart.Tests/StarDataFileTests.cs`

```csharp
using StarChart.Models;

namespace StarChart.Tests;

/// <summary>
/// Loads the real star catalogue that ships with the project and checks it satisfies the brief
/// (at least 2,000 real local stars with usable 3D positions).
/// </summary>
public class StarDataFileTests
{
    private static string FindDataFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "data", "stars.csv");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not locate data/stars.csv above the test output directory.");
    }

    /// <summary>The shipped catalogue contains at least the 2,000 stars required by the brief.</summary>
    [Fact]
    public void Catalogue_ContainsAtLeast2000Stars()
    {
        var collection = StarCollection.Load(FindDataFile());

        Assert.True(collection.Count >= 2000, $"Only {collection.Count} stars loaded.");
    }

    /// <summary>Sol is present at the origin, which is the anchor of the 3D coordinate system.</summary>
    [Fact]
    public void Catalogue_ContainsSolAtOrigin()
    {
        var sol = StarCollection.Load(FindDataFile()).FindByName("Sol");

        Assert.NotNull(sol);
        Assert.Equal(0, sol!.DistanceParsecs, 3);
    }

    /// <summary>Every star has a non-negative distance and a generated display name.</summary>
    [Fact]
    public void Catalogue_AllStarsHaveValidDistanceAndName()
    {
        var collection = StarCollection.Load(FindDataFile());

        Assert.All(collection.Stars, star =>
        {
            Assert.True(star.DistanceParsecs >= 0, $"Star {star.Id} has a negative distance.");
            Assert.False(string.IsNullOrWhiteSpace(star.DisplayName), $"Star {star.Id} has no display name.");
        });
    }

    /// <summary>The catalogue contains a meaningful number of named stars and many unnamed ones to generate names for.</summary>
    [Fact]
    public void Catalogue_HasBothNamedAndUnnamedStars()
    {
        var collection = StarCollection.Load(FindDataFile());

        Assert.True(collection.WithProperName().Count() >= 100);
        Assert.True(collection.WithoutProperName().Count() >= 2000);
    }
}
```

### `tests/StarChart.Tests/StarDescriptionTests.cs`

```csharp
using StarChart.Models;

namespace StarChart.Tests;

/// <summary>Tests for the generated star descriptions shown in the details panel.</summary>
public class StarDescriptionTests
{
    /// <summary>Spectral class letters map to colour words, following the OBAFGKM sequence.</summary>
    [Theory]
    [InlineData("O5V", "blue")]
    [InlineData("B8III", "blue")]
    [InlineData("A1V", "white")]
    [InlineData("F2III-IV", "yellow-white")]
    [InlineData("G2V", "yellow")]
    [InlineData("K2IIIb", "orange")]
    [InlineData("M5Ve", "red")]
    [InlineData("DA2", "white dwarf")]
    [InlineData("C5", "carbon star")]
    [InlineData("T3", "brown dwarf")]
    public void Colour_ReadsSpectralClass(string spectralType, string expected)
    {
        Assert.Equal(expected, StarDescription.Colour(spectralType));
    }

    /// <summary>A luminosity prefix such as "sd" must not hide the real class letter.</summary>
    [Fact]
    public void Colour_IgnoresLuminosityPrefix()
    {
        Assert.Equal("red", StarDescription.Colour("sdM4"));
    }

    /// <summary>Roman numerals become luminosity descriptions, longest match first.</summary>
    [Theory]
    [InlineData("K2IIIb", "giant")]
    [InlineData("A3IV", "subgiant")]
    [InlineData("G2V", "main-sequence")]
    [InlineData("B0Ia", "supergiant")]
    [InlineData("M2Iab", "supergiant")]
    [InlineData("K5II", "bright giant")]
    [InlineData("G8VI", "subdwarf")]
    public void LuminosityClass_ReadsRomanNumeral(string spectralType, string expected)
    {
        Assert.Equal(expected, StarDescription.LuminosityClass(spectralType));
    }

    /// <summary>Combined class and luminosity read naturally, with the right article.</summary>
    [Theory]
    [InlineData("K2III", "orange giant")]
    [InlineData("A1V", "white main-sequence star")]
    [InlineData("O5V", "blue main-sequence star")]
    [InlineData("A1m", "white star")]
    [InlineData("DA2", "white dwarf")]
    [InlineData("C5", "carbon star")]
    [InlineData("T3", "brown dwarf")]
    public void Kind_CombinesColourAndClass(string spectralType, string expected)
    {
        Assert.Equal(expected, StarDescription.Kind(spectralType));
    }

    /// <summary>Unusable spectral types simply produce no kind instead of an error.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("X9")]
    public void Kind_ReturnsNull_ForUnknownTypes(string? spectralType)
    {
        Assert.Null(StarDescription.Kind(spectralType));
    }

    /// <summary>A normal star gets a full sentence with its constellation and distance.</summary>
    [Fact]
    public void Describe_UsesConstellationAndDistance()
    {
        var star = new Star
        {
            Id = 1,
            SpectralType = "K2III",
            Constellation = "Sco",
            DistanceParsecs = 19.54,
        };

        Assert.Equal(
            "An orange giant in Scorpius, 63.7 ly from the Sun.",
            StarDescription.Describe(star));
    }

    /// <summary>Sol itself is described as the Sun rather than "a star at 0 ly".</summary>
    [Fact]
    public void Describe_TreatsSolAsTheSun()
    {
        var star = new Star { Id = 0, ProperName = "Sol", SpectralType = "G2V" };

        Assert.Equal("The Sun — our own star, at the origin of the chart.", StarDescription.Describe(star));
    }

    /// <summary>When the spectral type is unknown the sentence still reads correctly.</summary>
    [Fact]
    public void Describe_HandlesMissingSpectralType()
    {
        var star = new Star
        {
            Id = 2,
            Constellation = "Cet",
            DistanceParsecs = 3.0,
        };

        Assert.Equal("A star in Cetus, 9.8 ly from the Sun.", StarDescription.Describe(star));
    }
}
```

### `tests/StarChart.Tests/StarFactsTests.cs`

```csharp
using StarChart.Data;

namespace StarChart.Tests;

/// <summary>Tests for loading curated star facts from JSON.</summary>
public class StarFactsTests
{
    private static string WriteTemp(string json)
    {
        var path = Path.Combine(Path.GetTempPath(), $"starchart-facts-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        return path;
    }

    /// <summary>A missing fact file degrades to an empty set instead of throwing.</summary>
    [Fact]
    public void Load_ReturnsEmpty_WhenFileMissing()
    {
        var facts = StarFacts.Load(Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.json"));

        Assert.Equal(0, facts.Count);
        Assert.False(facts.TryGet("Sirius", out _));
    }

    /// <summary>Facts are parsed and looked up by name, ignoring case.</summary>
    [Fact]
    public void Load_ReadsFacts_AndLooksThemUp()
    {
        var path = WriteTemp("""
            { "stars": [
                { "name": "Sirius", "age": "~225 million years", "discovered": "Alvan Clark, 1862", "note": "Brightest star." }
            ] }
            """);

        try
        {
            var facts = StarFacts.Load(path);

            Assert.Equal(1, facts.Count);
            Assert.True(facts.TryGet("sirius", out var fact));
            Assert.Equal("~225 million years", fact.Age);
            Assert.Equal("Alvan Clark, 1862", fact.Discovered);
            Assert.Equal("Brightest star.", fact.Note);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A malformed file also degrades to empty rather than crashing the app.</summary>
    [Fact]
    public void Load_ReturnsEmpty_WhenJsonInvalid()
    {
        var path = WriteTemp("{ not json ");

        try
        {
            Assert.Equal(0, StarFacts.Load(path).Count);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Missing optional fields stay null instead of producing empty strings.</summary>
    [Fact]
    public void Load_AllowsPartialFacts()
    {
        var path = WriteTemp("""
            { "stars": [ { "name": "Vega", "note": "First star photographed." } ] }
            """);

        try
        {
            Assert.True(StarFacts.Load(path).TryGet("Vega", out var fact));
            Assert.Null(fact.Age);
            Assert.Null(fact.Discovered);
            Assert.Equal("First star photographed.", fact.Note);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Unknown names and blank input are reported as not found.</summary>
    [Fact]
    public void TryGet_ReturnsFalse_ForUnknownName()
    {
        var path = WriteTemp("""{ "stars": [ { "name": "Sirius" } ] }""");

        try
        {
            var facts = StarFacts.Load(path);

            Assert.False(facts.TryGet("Betelgeuse", out _));
            Assert.False(facts.TryGet("", out _));
            Assert.False(facts.TryGet(null, out _));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
```

### `tests/StarChart.Tests/StarFieldTests.cs`

```csharp
using System.Numerics;
using Raylib_cs;
using StarChart.Models;
using StarChart.Navigation;
using StarChart.Rendering;

namespace StarChart.Tests;

/// <summary>Tests for <see cref="StarField"/> construction, sizing and label selection.</summary>
public class StarFieldTests
{
    private const string Header =
        "id,proper,hip,gl,spect,dist_pc,mag,ci,ra_deg,dec_deg,x_pc,y_pc,z_pc,constellation,bayer,flamsteed";

    private static StarCollection Collection(params string[] rows) =>
        StarCollection.FromCsv(new StringReader(string.Join("\n", new[] { Header }.Concat(rows))));

    private static StarField Field() => new(Collection(
        "0,Sol,,,G2V,0.0,-26.7,0.656,0,0,0,0,0,,,",
        "1,Sirius,,,A1V,2.64,-1.46,0.0,0,0,2.64,0,0,CMa,,",
        "2,,,Gl 65A,M5V,2.0,9.0,1.8,0,0,0,2,0,Cet,,"));

    /// <summary>Every star gets a position, colour and size.</summary>
    [Fact]
    public void Constructor_BuildsAllStars()
    {
        var field = Field();

        Assert.Equal(3, field.StarCount);
        Assert.Equal(2, field.NamedCount);
        Assert.Equal(new Vector3(2.64f, 0, 0), field.PositionOf(1));
    }

    /// <summary>Filtering by proper name changes the number of visible stars.</summary>
    [Fact]
    public void VisibleCount_RespectsFilter()
    {
        var field = Field();

        Assert.Equal(3, field.VisibleCount(includeUnnamed: true));
        Assert.Equal(2, field.VisibleCount(includeUnnamed: false));
    }

    /// <summary>Brighter stars are drawn larger.</summary>
    [Fact]
    public void SizeForMagnitude_BrighterIsLarger()
    {
        Assert.True(StarField.SizeForMagnitude(-1.5) > StarField.SizeForMagnitude(6));
        Assert.True(StarField.SizeForMagnitude(6) > StarField.SizeForMagnitude(11));
    }

    /// <summary>Sizes stay positive for absurd magnitudes.</summary>
    [Theory]
    [InlineData(-30)]
    [InlineData(100)]
    public void SizeForMagnitude_IsAlwaysPositive(double magnitude)
    {
        Assert.True(StarField.SizeForMagnitude(magnitude) > 0);
    }

    /// <summary>Colours follow spectral class: the G star is warm, the A star is not.</summary>
    [Fact]
    public void ColourOf_FollowsSpectralClass()
    {
        var field = Field();

        Assert.True(field.ColourOf(0).R >= field.ColourOf(0).B); // G2V
        Assert.True(field.ColourOf(1).B >= field.ColourOf(1).R); // A1V
    }

    /// <summary>A camera looking at a named star projects a label for it.</summary>
    [Fact]
    public void SelectLabels_FindsStarInView()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 12),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var labels = field.SelectLabels(camera, 1440, 900);

        Assert.Contains(labels, l => l.Index == 0);
    }

    /// <summary>A camera looking away from the stars projects no labels.</summary>
    [Fact]
    public void SelectLabels_ReturnsNothingWhenLookingAway()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 12),
            Target = new Vector3(0, 0, 100),
            Up = Vector3.UnitY,
            FovY = 60,
        };

        Assert.Empty(field.SelectLabels(camera, 1440, 900));
    }

    /// <summary>Labels that would overlap an already-placed label are skipped.</summary>
    [Fact]
    public void SelectLabels_AvoidsOverlappingLabels()
    {
        var field = new StarField(Collection(
            "1,Alpha,,,G2V,1,0,,0,0,0,0,0,,,",
            "2,Beta,,,G2V,1,0,,0,0,0,0,0,,,"));
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 10),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var labels = field.SelectLabels(camera, 1440, 900);

        Assert.Single(labels);
    }

    /// <summary>Labels are only produced for named stars.</summary>
    [Fact]
    public void SelectLabels_OnlyLabelsNamedStars()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 30),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var labels = field.SelectLabels(camera, 1440, 900);

        Assert.DoesNotContain(labels, l => l.Index == 2);
    }

    /// <summary>Twinkle stays subtle and actually varies over time.</summary>
    [Fact]
    public void TwinkleFactor_StaysSubtleAndVaries()
    {
        var field = Field();
        var values = Enumerable.Range(0, 60)
            .Select(step => field.TwinkleFactor(0, step * 0.1f))
            .ToArray();

        Assert.All(values, value => Assert.InRange(value, 0.8f, 1.2f));
        Assert.True(values.Distinct().Count() > 5);
    }

    /// <summary>Fainter stars twinkle more than bright ones, which stay steadier.</summary>
    [Fact]
    public void TwinkleFactor_FaintStarsVaryMoreThanBrightOnes()
    {
        var field = Field();
        float Spread(int index) =>
            Enumerable.Range(0, 120).Select(s => field.TwinkleFactor(index, s * 0.05f)).Max()
            - Enumerable.Range(0, 120).Select(s => field.TwinkleFactor(index, s * 0.05f)).Min();

        Assert.True(Spread(2) > Spread(0));
    }

    /// <summary>Stars with only a Bayer designation are labelled with a real catalogue name.</summary>
    [Fact]
    public void SelectLabels_LabelsBayerDesignatedStars()
    {
        var field = new StarField(Collection(
            "1,,,Gl 1,G2V,1,-1,,0,0,1,0,0,CMa,Alp,"));

        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 8),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var labels = field.SelectLabels(camera, 1440, 900);

        Assert.Single(labels);
        Assert.Equal(1, field.LabelCandidateCount);
        Assert.Equal(0, field.NamedCount);
    }

    /// <summary>Hiding unnamed stars also hides labels for Bayer-only stars.</summary>
    [Fact]
    public void SelectLabels_RespectsUnnamedFilter()
    {
        var field = new StarField(Collection(
            "1,Sirius,,,A1V,1,-1,,0,0,2,0,0,CMa,,",
            "2,,,Gl 1,G2V,1,-1,,0,0,-2,0,0,CMa,Alp,"));

        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 8),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var withUnnamed = field.SelectLabels(camera, 1440, 900);
        var namedOnly = field.SelectLabels(camera, 1440, 900, includeUnnamed: false);

        Assert.Contains(withUnnamed, l => l.Index == 1);
        Assert.DoesNotContain(namedOnly, l => l.Index == 1);
        Assert.Contains(namedOnly, l => l.Index == 0);
    }

    /// <summary>Picking finds the star under the cursor and ignores the rest.</summary>
    [Fact]
    public void Pick_FindsStarUnderCursor()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 12),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        // Sol sits at the origin, i.e. the centre of the screen.
        var picked = field.Pick(camera, new Vector2(720, 450), 1440, 900, includeUnnamed: true);

        Assert.Equal(0, picked);
    }

    /// <summary>The display filter reduces the visible count.</summary>
    [Fact]
    public void VisibleCount_AppliesDisplayFilter()
    {
        var field = Field();

        Assert.Equal(1, field.VisibleCount(includeUnnamed: true, new StarFilter { SpectralClass = 'M' }));
        Assert.Equal(0, field.VisibleCount(includeUnnamed: true, new StarFilter { SpectralClass = 'O' }));
        Assert.Equal(2, field.VisibleCount(includeUnnamed: true, new StarFilter { MaxMagnitude = 5 }));
    }

    /// <summary>Stars that fail the filter cannot be picked, even under the cursor.</summary>
    [Fact]
    public void Pick_RespectsDisplayFilter()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 12),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var picked = field.Pick(
            camera,
            new Vector2(720, 450),
            1440,
            900,
            includeUnnamed: true,
            filter: new StarFilter { SpectralClass = 'M' });

        Assert.Null(picked);
    }

    /// <summary>Labels respect the display filter as well as the unnamed toggle.</summary>
    [Fact]
    public void SelectLabels_RespectsDisplayFilter()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 30),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        var labels = field.SelectLabels(
            camera, 1440, 900, includeUnnamed: true, filter: new StarFilter { SpectralClass = 'M' });

        Assert.DoesNotContain(labels, l => l.Index == 0);
    }

    /// <summary>Picking returns nothing when the cursor is far from every star.</summary>
    [Fact]
    public void Pick_ReturnsNull_ForEmptySpace()
    {
        var field = Field();
        var camera = new Camera3D
        {
            Position = new Vector3(0, 0, 12),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 60,
        };

        Assert.Null(field.Pick(camera, new Vector2(10, 10), 1440, 900, includeUnnamed: true, radiusPixels: 4));
    }
}
```

### `tests/StarChart.Tests/StarFilterTests.cs`

```csharp
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for spectral / distance / brightness / named-only filtering.</summary>
public class StarFilterTests
{
    private const string Header =
        "id,proper,hip,gl,hd,spect,dist_pc,mag,ci,ra_deg,dec_deg,x_pc,y_pc,z_pc,constellation,bayer,flamsteed,var";

    private static StarCollection Collection(params string[] rows) =>
        StarCollection.FromCsv(new StringReader(string.Join("\n", new[] { Header }.Concat(rows))));

    private static Star Make(
        string spectral = "G2V",
        double distanceLightYears = 10,
        double magnitude = 5,
        bool named = false) => new()
    {
        Id = 1,
        ProperName = named ? "Named" : null,
        HipparcosId = named ? null : "12345",
        SpectralType = spectral,
        DistanceParsecs = distanceLightYears / Star.LightYearsPerParsec,
        ApparentMagnitude = magnitude,
    };

    /// <summary>The spectral class is the first uppercase letter, skipping lower-case prefixes.</summary>
    [Theory]
    [InlineData("G2V", 'G')]
    [InlineData("sdM4", 'M')]
    [InlineData("DA2", 'D')]
    [InlineData("C5", 'C')]
    [InlineData("K2IIIp", 'K')]
    [InlineData("A0m...", 'A')]
    [InlineData("B8V SB", 'B')]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ClassOf_ReturnsFirstUppercaseLetter(string? spectral, char? expected)
    {
        Assert.Equal(expected, StarFilter.ClassOf(spectral));
    }

    /// <summary>The default filter is empty and matches everything.</summary>
    [Fact]
    public void Default_MatchesEveryStar()
    {
        var filter = new StarFilter();

        Assert.True(filter.IsEmpty);
        Assert.True(filter.Matches(Make()));
        Assert.True(filter.Matches(Make(spectral: "M5", distanceLightYears: 160, magnitude: 18)));
    }

    /// <summary>Distance is a maximum in light years.</summary>
    [Fact]
    public void Matches_LimitsDistance()
    {
        var filter = new StarFilter { MaxDistanceLightYears = 20 };

        Assert.True(filter.Matches(Make(distanceLightYears: 20)));
        Assert.False(filter.Matches(Make(distanceLightYears: 20.1)));
    }

    /// <summary>Magnitude is a faintness limit: larger magnitude means fainter.</summary>
    [Fact]
    public void Matches_LimitsMagnitude()
    {
        var filter = new StarFilter { MaxMagnitude = 6 };

        Assert.True(filter.Matches(Make(magnitude: 6)));
        Assert.True(filter.Matches(Make(magnitude: 2)));
        Assert.False(filter.Matches(Make(magnitude: 6.5)));
    }

    /// <summary>A spectral class keeps only that class.</summary>
    [Fact]
    public void Matches_LimitsSpectralClass()
    {
        var filter = new StarFilter { SpectralClass = 'M' };

        Assert.True(filter.Matches(Make(spectral: "M5V")));
        Assert.True(filter.Matches(Make(spectral: "sdM4")));
        Assert.False(filter.Matches(Make(spectral: "G2V")));
    }

    /// <summary>Named-only drops catalogue-designated stars.</summary>
    [Fact]
    public void Matches_NamedOnly()
    {
        var filter = new StarFilter { NamedOnly = true };

        Assert.True(filter.Matches(Make(named: true)));
        Assert.False(filter.Matches(Make(named: false)));
    }

    /// <summary>All criteria combine with AND.</summary>
    [Fact]
    public void Matches_CombinesCriteria()
    {
        var filter = new StarFilter
        {
            SpectralClass = 'G',
            MaxDistanceLightYears = 30,
            MaxMagnitude = 6,
            NamedOnly = true,
        };

        Assert.True(filter.Matches(Make(spectral: "G2V", distanceLightYears: 25, magnitude: 5, named: true)));
        Assert.False(filter.Matches(Make(spectral: "G2V", distanceLightYears: 35, magnitude: 5, named: true)));
        Assert.False(filter.Matches(Make(spectral: "G2V", distanceLightYears: 25, magnitude: 7, named: true)));
        Assert.False(filter.Matches(Make(spectral: "K2V", distanceLightYears: 25, magnitude: 5, named: true)));
        Assert.False(filter.Matches(Make(spectral: "G2V", distanceLightYears: 25, magnitude: 5, named: false)));
    }

    /// <summary>Any active criterion makes the filter non-empty.</summary>
    [Fact]
    public void IsEmpty_FalseWhenAnyCriterionIsActive()
    {
        Assert.False((new StarFilter { SpectralClass = 'G' }).IsEmpty);
        Assert.False((new StarFilter { MaxDistanceLightYears = 100 }).IsEmpty);
        Assert.False((new StarFilter { MaxMagnitude = 6 }).IsEmpty);
        Assert.False((new StarFilter { NamedOnly = true }).IsEmpty);
    }

    /// <summary>Count reports the number of matching stars and short-circuits the empty filter.</summary>
    [Fact]
    public void Count_ReturnsMatchingStars()
    {
        var stars = Collection(
            "0,Sol,,,,G2V,0.0,-26.7,0.656,0,0,0,0,0,,,,",
            "1,Named,,,,M5V,3.0,12.0,1.8,0,0,9,0,0,,,,",
            "2,,,,,K2V,40.0,6.0,1.1,0,0,0,0,19,,,,");

        Assert.Equal(3, new StarFilter().Count(stars));
        Assert.Equal(1, new StarFilter { SpectralClass = 'G' }.Count(stars));
        Assert.Equal(2, new StarFilter { NamedOnly = true }.Count(stars));
        Assert.Equal(2, new StarFilter { MaxMagnitude = 10 }.Count(stars));
        Assert.Equal(2, new StarFilter { MaxDistanceLightYears = 100 }.Count(stars));
    }
}
```

### `tests/StarChart.Tests/StarMapTests.cs`

```csharp
using System.Numerics;
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for the minimap projection and camera-heading helpers.</summary>
public class StarMapTests
{
    /// <summary>The focus projects to the centre of the map.</summary>
    [Fact]
    public void ProjectLightYears_FocusIsOrigin()
    {
        Assert.Equal(Vector2.Zero, StarMap.ProjectLightYears(new Vector3(4, 9, -2), new Vector3(4, 9, -2), 3f));
    }

    /// <summary>+X maps to the right and +Z maps down, in light years.</summary>
    [Fact]
    public void ProjectLightYears_UsesEquatorialPlane()
    {
        var focus = new Vector3(1, 2, 3);
        var right = StarMap.ProjectLightYears(focus + new Vector3(1, 0, 0), focus, 4f);
        var down = StarMap.ProjectLightYears(focus + new Vector3(0, 0, 1), focus, 4f);

        Assert.Equal((float)Star.LightYearsPerParsec * 4f, right.X, 4);
        Assert.Equal(0f, right.Y, 4);
        Assert.Equal(0f, down.X, 4);
        Assert.Equal((float)Star.LightYearsPerParsec * 4f, down.Y, 4);
    }

    /// <summary>Scale is pixels per light year.</summary>
    [Theory]
    [InlineData(100f, 25f, 4f)]
    [InlineData(50f, 10f, 5f)]
    [InlineData(100f, 0f, 0f)]
    public void ScaleFor_DividesRadiusByRange(float radius, float range, float expected)
    {
        Assert.Equal(expected, StarMap.ScaleFor(radius, range), 4);
    }

    /// <summary>Horizontal distance ignores the vertical coordinate.</summary>
    [Fact]
    public void HorizontalDistanceLightYears_IgnoresY()
    {
        var focus = new Vector3(0, 0, 0);
        var a = StarMap.HorizontalDistanceLightYears(new Vector3(1, 100, 0), focus);
        var b = StarMap.HorizontalDistanceLightYears(new Vector3(1, -100, 0), focus);

        Assert.Equal(Star.LightYearsPerParsec, a, 4);
        Assert.Equal(a, b, 4);
    }

    /// <summary>Headings are normalised and ignore the vertical component.</summary>
    [Fact]
    public void Heading_NormalisesAndIgnoresY()
    {
        var heading = StarMap.Heading(new Vector3(3, 99, 4));

        Assert.Equal(0.6f, heading.X, 4);
        Assert.Equal(0.8f, heading.Y, 4);
    }

    /// <summary>A zero heading falls back to a valid direction instead of NaN.</summary>
    [Fact]
    public void Heading_ZeroFallsBack()
    {
        var heading = StarMap.Heading(Vector3.Zero);

        Assert.Equal(new Vector2(0, -1), heading);
        Assert.False(float.IsNaN(heading.X) || float.IsNaN(heading.Y));
    }

    /// <summary>Points outside the circle are moved onto its rim, keeping direction.</summary>
    [Fact]
    public void ClampToCircle_KeepsDirectionAndRadius()
    {
        var inside = new Vector2(3, 4);
        var outside = new Vector2(30, 40);

        Assert.Equal(inside, StarMap.ClampToCircle(inside, 10f));
        var clamped = StarMap.ClampToCircle(outside, 10f);
        Assert.Equal(10f, clamped.Length(), 4);
        Assert.Equal(0.6f, clamped.X / 10f, 4);
        Assert.Equal(0.8f, clamped.Y / 10f, 4);
    }

    /// <summary>The map origin clamps safely.</summary>
    [Fact]
    public void ClampToCircle_OriginIsSafe()
    {
        Assert.Equal(Vector2.Zero, StarMap.ClampToCircle(Vector2.Zero, 10f));
    }
}
```

### `tests/StarChart.Tests/StarMeasurementTests.cs`

```csharp
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for star-to-star distance and angular separation.</summary>
public class StarMeasurementTests
{
    private static Star Make(int id, string name, double x, double y, double z) => new()
    {
        Id = id,
        ProperName = name,
        X = x,
        Y = y,
        Z = z,
        SpectralType = "G2V",
        ApparentMagnitude = 1,
        DistanceParsecs = Math.Sqrt(x * x + y * y + z * z),
    };

    private static readonly Star Origin = Make(0, "Sol", 0, 0, 0);
    private static readonly Star OneParsec = Make(1, "Close", 1, 0, 0);
    private static readonly Star TwoParsecs = Make(2, "Far", 2, 0, 0);
    private static readonly Star Up = Make(3, "Up", 0, 1, 0);

    /// <summary>Distance is the straight-line 3D separation in light years.</summary>
    [Fact]
    public void DistanceLightYears_IsStraightLine()
    {
        Assert.Equal(Star.LightYearsPerParsec, StarMeasurement.DistanceLightYears(Origin, OneParsec), 4);
        Assert.Equal(2 * Star.LightYearsPerParsec, StarMeasurement.DistanceLightYears(Origin, TwoParsecs), 4);
    }

    /// <summary>The same star is zero distance away.</summary>
    [Fact]
    public void DistanceLightYears_SameStarIsZero()
    {
        Assert.Equal(0, StarMeasurement.DistanceLightYears(OneParsec, OneParsec), 6);
    }

    /// <summary>Perpendicular directions are ninety degrees apart from the Sun.</summary>
    [Fact]
    public void AngularSeparation_PerpendicularIsNinety()
    {
        Assert.Equal(90, StarMeasurement.AngularSeparationDegrees(OneParsec, Up), 4);
    }

    /// <summary>Stars on the same ray have zero angular separation.</summary>
    [Fact]
    public void AngularSeparation_SameDirectionIsZero()
    {
        Assert.Equal(0, StarMeasurement.AngularSeparationDegrees(OneParsec, TwoParsecs), 4);
    }

    /// <summary>Opposite directions are 180 degrees apart.</summary>
    [Fact]
    public void AngularSeparation_OppositeIsOneEighty()
    {
        var opposite = Make(4, "Opposite", -1, 0, 0);

        Assert.Equal(180, StarMeasurement.AngularSeparationDegrees(OneParsec, opposite), 4);
    }

    /// <summary>A star at the origin has no direction, so the angle is safely zero.</summary>
    [Fact]
    public void AngularSeparation_OriginIsSafe()
    {
        Assert.Equal(0, StarMeasurement.AngularSeparationDegrees(Origin, OneParsec));
        Assert.Equal(0, StarMeasurement.AngularSeparationDegrees(Origin, Origin));
    }

    /// <summary>A pair is built with display names and both measurements.</summary>
    [Fact]
    public void Between_BuildsPair()
    {
        var stars = new[] { Origin, OneParsec, Up };

        var pair = StarMeasurement.Between(stars, 1, 2);

        Assert.NotNull(pair);
        Assert.Equal(1, pair.Value.FirstIndex);
        Assert.Equal("Close", pair.Value.FirstName);
        Assert.Equal(2, pair.Value.SecondIndex);
        Assert.Equal("Up", pair.Value.SecondName);
        Assert.Equal(Math.Sqrt(2) * Star.LightYearsPerParsec, pair.Value.DistanceLightYears, 4);
        Assert.Equal(90, pair.Value.AngularSeparationDegrees, 4);
    }

    /// <summary>Same, negative or out-of-range indexes produce no pair.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    [InlineData(0, 99)]
    [InlineData(99, 0)]
    public void Between_RejectsInvalidPairs(int first, int second)
    {
        var stars = new[] { Origin, OneParsec };

        Assert.Null(StarMeasurement.Between(stars, first, second));
    }
}
```

### `tests/StarChart.Tests/StarSearchTests.cs`

```csharp
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for catalogue search: name forms, identifiers, ranking and limits.</summary>
public class StarSearchTests
{
    private static Star Make(
        int id,
        string? proper = null,
        string? bayer = null,
        string? constellation = null,
        string? hip = null,
        string? gliese = null,
        string? draper = null,
        string? flamsteed = null,
        string? variable = null,
        string spectral = "G2V",
        double magnitude = 5.0,
        double distance = 10.0) => new()
    {
        Id = id,
        ProperName = proper,
        Bayer = bayer,
        Constellation = constellation,
        HipparcosId = hip,
        GlieseId = gliese,
        HenryDraperId = draper,
        Flamsteed = flamsteed,
        VariableDesignation = variable,
        SpectralType = spectral,
        ApparentMagnitude = magnitude,
        DistanceParsecs = distance,
    };

    private static readonly Star[] Catalogue =
    {
        Make(0, "Sol", spectral: "G2V", magnitude: -26.7, distance: 0),
        Make(1, "Sirius", "Alp", "CMa", "32349", "Gl 244A", "48915", "9", spectral: "A0m", magnitude: -1.44, distance: 2.64),
        Make(2, "Sirius B", "Alp", "CMa", spectral: "DA2", magnitude: 8.4, distance: 2.64),
        Make(3, "Rigil Kentaurus", "Alp", "Cen", "71683", "Gl 559A", "128620", spectral: "G2V", magnitude: -0.01, distance: 1.34),
        Make(4, "Vega", "Alp", "Lyr", "91262", "Gl 721", "172167", "3", spectral: "A0V", magnitude: 0.03, distance: 7.68),
        Make(5, "Alphä", spectral: "K0V", magnitude: 6.0),
        Make(6, null, flamsteed: "52", constellation: "Ori", spectral: "A5V", magnitude: 4.0),
        Make(7, null, variable: "RR", constellation: "Lyr", spectral: "M5", magnitude: 9.0),
        Make(8, "Barnard's Star", hip: "87937", gliese: "Gl 699", spectral: "sdM4", magnitude: 9.5, distance: 1.82),
        Make(9, null, hip: "99999", constellation: "Cen", spectral: "K1V", magnitude: 7.0),
    };

    private static IReadOnlyList<SearchHit> Search(string query, int limit = 8) =>
        StarSearch.Search(Catalogue, query, limit);

    /// <summary>A proper name finds the star, case-insensitively and with surrounding spaces.</summary>
    [Theory]
    [InlineData("sirius")]
    [InlineData("SIRIUS")]
    [InlineData("  Sirius  ")]
    public void Search_MatchesProperName(string query)
    {
        var hit = Search(query)[0];

        Assert.Equal("Sirius", hit.Name);
        Assert.Equal(1, hit.Index);
    }

    /// <summary>Exact names rank ahead of names that merely start with the query.</summary>
    [Fact]
    public void Search_ExactNameRanksFirst()
    {
        var names = Search("sirius").Select(hit => hit.Name).ToArray();

        Assert.Equal("Sirius", names[0]);
        Assert.Contains("Sirius B", names);
    }

    /// <summary>Prefix and interior matches both work.</summary>
    [Theory]
    [InlineData("sir")]
    [InlineData("iriu")]
    public void Search_MatchesNameFragments(string query)
    {
        Assert.Equal("Sirius", Search(query)[0].Name);
    }

    /// <summary>The Greek-letter Bayer form can be typed as a word.</summary>
    [Theory]
    [InlineData("alpha cma")]
    [InlineData("α cma")]
    [InlineData("alpha cm")]
    public void Search_MatchesBayerDesignation(string query)
    {
        Assert.Equal("Sirius", Search(query)[0].Name);
    }

    /// <summary>Hipparcos numbers work with or without the catalogue prefix.</summary>
    [Theory]
    [InlineData("HIP 32349")]
    [InlineData("hip 32349")]
    [InlineData("32349")]
    public void Search_MatchesHipparcosId(string query)
    {
        Assert.Equal("Sirius", Search(query)[0].Name);
    }

    /// <summary>Gliese and Henry Draper identifiers are searchable.</summary>
    [Theory]
    [InlineData("Gl 244A", "Sirius")]
    [InlineData("HD 48915", "Sirius")]
    [InlineData("Gl 699", "Barnard's Star")]
    public void Search_MatchesCatalogueIds(string query, string expected)
    {
        Assert.Equal(expected, Search(query)[0].Name);
    }

    /// <summary>Flamsteed and variable designations combine with the constellation.</summary>
    [Theory]
    [InlineData("52 Ori", "52 Ori")]
    [InlineData("RR Lyr", "RR Lyr")]
    public void Search_MatchesDesignations(string query, string expected)
    {
        Assert.Equal(expected, Search(query)[0].Name);
    }

    /// <summary>A constellation returns its stars; short queries do not flood results.</summary>
    [Fact]
    public void Search_MatchesConstellationOnlyWhenLongEnough()
    {
        var hits = Search("CMa");

        Assert.NotEmpty(hits);
        Assert.All(hits, hit => Assert.Contains("CMa", hit.Detail));

        // Two-letter queries only match names, not the constellation field: HIP 99999 is in Cen
        // but its name contains neither "ce" nor "cen".
        Assert.Contains(Search("Cen"), hit => hit.Name == "HIP 99999");
        Assert.DoesNotContain(Search("Ce"), hit => hit.Name == "HIP 99999");
    }

    /// <summary>Accented names compare by their base letters.</summary>
    [Fact]
    public void Search_StripsAccents()
    {
        Assert.Equal("Alphä", Search("alpha")[0].Name);
    }

    /// <summary>Results respect the requested limit.</summary>
    [Fact]
    public void Search_RespectsLimit()
    {
        Assert.Equal(2, Search("a", 2).Count);
        Assert.Empty(Search("sirius", 0));
    }

    /// <summary>Blank and unmatched queries return nothing.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("no such star")]
    public void Search_ReturnsEmptyWhenNothingMatches(string? query)
    {
        Assert.Empty(StarSearch.Search(Catalogue, query));
    }

    /// <summary>Equal names are ordered by brightness, then name.</summary>
    [Fact]
    public void Search_TiesBreakOnMagnitude()
    {
        var stars = new[]
        {
            Make(1, "Twin", magnitude: 6.0),
            Make(2, "Twin", magnitude: 2.0),
        };

        Assert.Equal(1, StarSearch.Search(stars, "twin")[0].Index);
    }

    /// <summary>Result rows carry useful context for the search panel.</summary>
    [Fact]
    public void Search_DetailShowsTypeDistanceAndConstellation()
    {
        var detail = Search("sirius")[0].Detail;

        Assert.Contains("A0m", detail);
        Assert.Contains("ly", detail);
        Assert.Contains("CMa", detail);
    }
}
```

### `tests/StarChart.Tests/StarTests.cs`

```csharp
using StarChart.Models;

namespace StarChart.Tests;

/// <summary>Tests for <see cref="Star"/>, including generated catalogue names and unit conversions.</summary>
public class StarTests
{
    /// <summary>A star with a proper name displays that name rather than a catalogue designation.</summary>
    [Fact]
    public void DisplayName_UsesProperName_WhenPresent()
    {
        var star = new Star { Id = 1, ProperName = "Sirius", DistanceParsecs = 2.64 };

        Assert.Equal("Sirius", star.DisplayName);
        Assert.True(star.HasProperName);
    }

    /// <summary>Whitespace-only proper names count as absent.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void HasProperName_IsFalse_ForBlankNames(string name)
    {
        var star = new Star { Id = 2, ProperName = name, HipparcosId = "123" };

        Assert.False(star.HasProperName);
        Assert.Equal("HIP 123", star.DisplayName);
    }

    /// <summary>Bayer designation plus constellation is converted to a Greek-letter designation.</summary>
    [Fact]
    public void DisplayName_GeneratesBayerDesignation()
    {
        var star = new Star { Id = 3, Bayer = "Alp-2", Constellation = "Cen" };

        Assert.Equal("α² Cen", star.DisplayName);
    }

    /// <summary>Bayer designations without a component number generate a bare Greek letter.</summary>
    [Fact]
    public void DisplayName_GeneratesBayerDesignation_WithoutComponentNumber()
    {
        var star = new Star { Id = 4, Bayer = "Eps", Constellation = "Ind" };

        Assert.Equal("ε Ind", star.DisplayName);
    }

    /// <summary>Flamsteed number plus constellation is used when there is no Bayer data.</summary>
    [Fact]
    public void DisplayName_GeneratesFlamsteedDesignation()
    {
        var star = new Star { Id = 5, Flamsteed = "52", Constellation = "Cet" };

        Assert.Equal("52 Cet", star.DisplayName);
    }

    /// <summary>Hipparcos number is used when neither Bayer nor Flamsteed data is available.</summary>
    [Fact]
    public void DisplayName_FallsBackToHipparcos()
    {
        var star = new Star { Id = 6, HipparcosId = "70890", GlieseId = "Gl 551" };

        Assert.Equal("HIP 70890", star.DisplayName);
    }

    /// <summary>Gliese designation is used when only Gliese data is available.</summary>
    [Fact]
    public void DisplayName_FallsBackToGliese()
    {
        var star = new Star { Id = 7, GlieseId = "Gl 65A" };

        Assert.Equal("Gl 65A", star.DisplayName);
    }

    /// <summary>The HYG id is the last resort when no catalogue designation exists at all.</summary>
    [Fact]
    public void DisplayName_FallsBackToHygId()
    {
        var star = new Star { Id = 118079 };

        Assert.Equal("HYG 118079", star.DisplayName);
    }

    /// <summary>Bayer data without a constellation falls through to the next available designation.</summary>
    [Fact]
    public void DisplayName_IgnoresBayer_WhenConstellationMissing()
    {
        var star = new Star { Id = 8, Bayer = "Alp", HipparcosId = "42" };

        Assert.Equal("HIP 42", star.DisplayName);
    }

    /// <summary>Distances in parsecs convert to light years using the HYG convention.</summary>
    [Fact]
    public void DistanceLightYears_ConvertsParsecs()
    {
        var star = new Star { Id = 9, DistanceParsecs = 10 };

        Assert.Equal(32.6156, star.DistanceLightYears, 4);
    }

    /// <summary>Variable-star designations produce names such as "RR Lyr".</summary>
    [Fact]
    public void DisplayName_GeneratesVariableStarDesignation()
    {
        var star = new Star { Id = 10, VariableDesignation = "RR", Constellation = "Lyr", HipparcosId = "95497" };

        Assert.Equal("RR Lyr", star.DisplayName);
    }

    /// <summary>The Henry Draper number is used when no closer designation exists.</summary>
    [Fact]
    public void DisplayName_FallsBackToHenryDraper()
    {
        var star = new Star { Id = 11, HenryDraperId = "224930" };

        Assert.Equal("HD 224930", star.DisplayName);
    }
}
```

### `tests/StarChart.Tests/StarTourTests.cs`

```csharp
using StarChart.Models;
using StarChart.Navigation;

namespace StarChart.Tests;

/// <summary>Tests for the curated guided-tour stop list and navigation.</summary>
public class StarTourTests
{
    private static Star Make(int id, string? proper) => new()
    {
        Id = id,
        ProperName = proper,
        SpectralType = "G2V",
        ApparentMagnitude = 1,
        DistanceParsecs = 1,
    };

    private static readonly string[] TourNames =
    {
        "Sol", "Rigil Kentaurus", "Barnard's Star", "Sirius", "Procyon", "Altair", "Vega",
        "Fomalhaut", "Arcturus", "Capella", "Aldebaran", "Regulus", "Achernar",
    };

    private static StarTour FullTour() =>
        new(TourNames.Select((name, index) => Make(index, name)).ToArray());

    /// <summary>Every curated stop resolves when the catalogue contains all thirteen stars.</summary>
    [Fact]
    public void Constructor_ResolvesAllStops()
    {
        var tour = FullTour();

        Assert.Equal(13, tour.Count);
        Assert.False(tour.IsEmpty);
        Assert.Equal("Sol", tour.Current.StarName);
    }

    /// <summary>Stops follow the curated order, not the order stars appear in the catalogue.</summary>
    [Fact]
    public void Constructor_UsesCuratedOrder()
    {
        var stars = TourNames.Reverse().Select((name, index) => Make(index, name)).ToArray();
        var tour = new StarTour(stars);

        Assert.Equal("Sol", tour.Current.StarName);
        Assert.True(tour.Next());
        Assert.Equal("Rigil Kentaurus", tour.Current.StarName);
    }

    /// <summary>Names missing from a smaller catalogue are skipped.</summary>
    [Fact]
    public void Constructor_SkipsMissingStars()
    {
        var tour = new StarTour(new[] { Make(1, "Sirius"), Make(2, "Vega") });

        Assert.Equal(2, tour.Count);
        Assert.Equal("Sirius", tour.Current.StarName);
        Assert.True(tour.Next());
        Assert.Equal("Vega", tour.Current.StarName);
        Assert.False(tour.Next());
    }

    /// <summary>A catalogue with none of the tour stars produces an empty tour.</summary>
    [Fact]
    public void Constructor_CanBeEmpty()
    {
        var tour = new StarTour(new[] { Make(1, "Unknown") });

        Assert.True(tour.IsEmpty);
        Assert.Equal(0, tour.Count);
    }

    /// <summary>Next advances and stops at the last stop.</summary>
    [Fact]
    public void Next_AdvancesAndClamps()
    {
        var tour = new StarTour(new[] { Make(1, "Sol"), Make(2, "Sirius") });

        Assert.True(tour.Next());
        Assert.True(tour.IsLast);
        Assert.False(tour.Next());
        Assert.True(tour.IsLast);
    }

    /// <summary>Previous moves back and stops at the first stop.</summary>
    [Fact]
    public void Previous_MovesBackAndClamps()
    {
        var tour = FullTour();

        Assert.False(tour.Previous());
        Assert.True(tour.IsFirst);

        tour.Next();
        tour.Next();
        Assert.True(tour.Previous());
        Assert.Equal(1, tour.Index);
    }

    /// <summary>Reset returns to the first stop.</summary>
    [Fact]
    public void Reset_ReturnsToStart()
    {
        var tour = FullTour();
        tour.Next();
        tour.Next();

        tour.Reset();

        Assert.Equal(0, tour.Index);
        Assert.Equal("Sol", tour.Current.StarName);
    }

    /// <summary>Each stop points at the right catalogue record and has a usable camera distance.</summary>
    [Fact]
    public void Stops_HaveIndexesAndDistances()
    {
        var tour = FullTour();

        foreach (var stop in tour.Stops)
        {
            Assert.InRange(stop.StarIndex, 0, TourNames.Length - 1);
            Assert.True(stop.ViewDistance > 0);
            Assert.False(string.IsNullOrWhiteSpace(stop.Caption));
        }
    }

    /// <summary>The tour never visits the same star twice.</summary>
    [Fact]
    public void Stops_AreUnique()
    {
        var tour = FullTour();

        Assert.Equal(tour.Count, tour.Stops.Select(stop => stop.StarIndex).Distinct().Count());
        Assert.Equal(tour.Count, tour.Stops.Select(stop => stop.StarName).Distinct().Count());
    }

    /// <summary>Captions are substantial enough for the overlay.</summary>
    [Fact]
    public void Captions_AreDescriptive()
    {
        Assert.All(FullTour().Stops, stop => Assert.True(stop.Caption.Length > 40));
    }
}
```

