# Component 1 — AI Programming: 3D Star Chart & Space Simulation

Advanced Software Engineering (ASE) — Leeds Beckett University

| | |
|---|---|
| **Author** | Jitendra Pandit |
| **Group** | Group B |
| **Tutor** | Ankit Thapa |
| **Module / CRN** | Advanced Software Engineering — 15783 |
| **Repository** | [github.com/iamjitendrapandit/component1](https://github.com/iamjitendrapandit/component1) |
| **YouTube demo** | [https://youtu.be/IoIo0YvckHE](https://youtu.be/IoIo0YvckHE) |

---

## 1. What this project is

A 3D star chart and space simulation built directly on **C# and Raylib-cs** — no game engine. It
loads 8,750 real stars within 163 light years (50 pc) of the Sun from the HYG catalogue, renders
each one as a glowing sprite in its spectral-class colour, and lets you fly through the sky with the
mouse and keyboard. The app opens with an animated
fly-in from deep space, streams dust past the camera while you move, and keeps a clickable list of
the seven nearest stars with distance, bearing and path readouts. Clicking a star (or a list row)
flies the camera to it and re-centres the list on its neighbourhood. Hovering or clicking a star
also opens a details panel with its real astronomical designations (proper name, Bayer, Flamsteed,
HIP, HD, Gliese), position, brightness, distance, constellation, and — for well-known stars —
curated facts such as age and who discovered it.

Around that core, Feature 4 adds five facilities:

- **Live search** (`/` or `Ctrl+F`) across names, Bayer/Flamsteed/variable designations, HIP/HD/
  Gliese numbers and constellations, with ranked results and Enter-to-fly.
- **Display filters** (`F`) by spectral class, distance, faintest magnitude and named-only stars,
  with a live visible count.
- **Guided tour** (`T`): a cinematic thirteen-stop journey through the local neighbourhood with
  captions, letterboxing and next/previous control.
- **Local minimap** (`M`): a top-down map of the nearest 25 light years, showing the focus, nearby
  stars and the camera's position and heading.
- **Photo mode** (`P`, F12 to save) for clean captures, plus a **two-star measurement** tool (`C`)
  that reports true separation in light years and angular separation as seen from the Sun.

---

## 2. Choice of AI system and why

I used **OpenCode** (an agentic coding harness) running the **DeepSeek V4.1 Flash Free** model.

- **It works directly on the repository.** OpenCode can read and edit files, run `dotnet build`
  and `dotnet test`, inspect screenshots and drive git. That let me work feature-by-feature —
  prompt, review the diff, run the tests, capture a preview, commit — instead of copying code out
  of a chat window by hand.
- **The free model was good enough for a project of this size**, and using it left a clear audit
  trail for the assessment: each prompt, response, critique and verification step is recorded in
  `AI_programming_log.md`.
- **I kept control of design and correctness.** Every AI output was reviewed, and several were
  rejected or rewritten. The logs record the specific failures found (for example, tours that
  wrapped instead of ending, minimaps that mixed parsecs with light years, and measurement maths
  that ignored the vertical axis). The AI was treated as a fast junior developer, not an oracle.
- **Domain questions went to a separate log.** Astronomy choices — catalogue, coordinate
  conversions, spectral colours, magnitudes, bearing/path definitions, facts — are recorded in
  `AI_domainExpert_log.md` so programming and domain research can be marked separately.

---

## 3. Environment setup instructions

*(Required by the brief — exact steps someone else would follow to reproduce your environment.)*

Built and tested on **macOS (Apple Silicon)**.

1. Install the **.NET 11 SDK**:
   ```bash
   brew install dotnet
   export DOTNET_ROOT="/opt/homebrew/opt/dotnet/libexec"
   export PATH="/opt/homebrew/opt/dotnet/bin:$PATH"
   ```
2. Clone this repository.
3. Restore and build:
   ```bash
   dotnet restore
   dotnet build
   ```
4. Run the app:
   ```bash
   dotnet run --project src/StarChart
   ```
5. Run the tests:
   ```bash
   dotnet test
   ```

Rendering uses **Raylib-cs 8.1.0** (NuGet), which ships its own native `libraylib`
for macOS ARM64 — no separate native install is required.

---

## 4. Class structure

```
StarChart.Models.Star
    One star from the HYG catalogue: id, proper name, HIP / Gliese / Henry Draper / Bayer /
    Flamsteed / variable-star designations, constellation, spectral type, distance (parsecs +
    light years), magnitude, colour index, RA/Dec, and Cartesian x/y/z in parsecs.
    DisplayName returns the proper name, or a generated catalogue designation
    (Bayer → Flamsteed → variable → HIP → Gliese → HD → HYG id).

StarChart.Models.StarCollection
    Owns the loaded stars. Load(path) / FromCsv(reader) parse the catalogue using a
    header-driven, quote-aware CSV parser. Provides Count, FindByName, NearestTo,
    WithProperName / WithoutProperName and WithinLightYears.

StarChart.Rendering.SpectralColours
    Maps a spectral type (O B A F G K M, plus white dwarfs / carbon / brown dwarfs)
    to the colour a star is drawn in, falling back to the B−V colour index.

StarChart.Rendering.OrbitCamera
    Turntable camera: orbit with the mouse, zoom with the wheel, pan with WASD,
    lift with Q/E, and animated `FlyTo` flights with smoothstep easing. Pure maths,
    so it is unit tested without a window.

StarChart.Rendering.DustField
    700 dust motes kept in a camera-centred cube that wraps as you fly. Drawn as additive
    motion streaks opposite the direction of travel; invisible when the camera is still.

StarChart.Navigation.StarNeighbourhood
    Finds the seven stars nearest to a focus point, excluding duplicate catalogue entries for
    the same system, with distance, bearing and path for each.

StarChart.Navigation.FlightMath
    Pure bearing (horizontal angle from +X towards +Z) and path (elevation above the X–Z plane)
    helpers, plus parsec-to-light-year distance conversion.

StarChart.Rendering.LocalStarPanel
    Clickable local-star list with row hit-testing, hover and active highlights.

StarChart.Navigation.StarSearch
    Free-text catalogue search across proper names, Greek/Bayer designations, Flamsteed and
    variable designations, HIP / HD / Gliese numbers and constellations. Ranks by field weight,
    match type and brightness; strips accents and accepts both "alpha cma" and "α CMa".

StarChart.Rendering.SearchPanel
    Command-palette search overlay: dimmed backdrop, query box, highlighted result rows with
    spectral type / distance / constellation, mouse and keyboard hit-testing.

StarChart.Navigation.StarFilter
    Immutable display filter: spectral class, maximum distance, faintest magnitude and a
    named-only toggle. Matches stars, counts a collection, and extracts the class letter from
    spectral types with lower-case prefixes.

StarChart.Rendering.FilterPanel
    Right-hand filter panel with spectral chips, distance / brightness steppers, a named-only
    toggle and a live visible count. Click hit-testing returns a typed action.

StarChart.Navigation.StarTour
    A curated thirteen-stop tour of local stars. Resolves proper names to catalogue indexes,
    skips stars missing from a smaller catalogue, and tracks the current stop with clamped
    Next / Previous / Reset navigation.

StarChart.Rendering.TourOverlay
    Cinematic letterbox, stop number, star name, caption, progress bar and keyboard hints.

StarChart.Navigation.StarMap
    Pure top-down projection helpers: light-year conversion, map scale, horizontal distance,
    camera heading and circular clamping, all unit tested.

StarChart.Rendering.Minimap
    Top-down local map within 25 ly of the focus: spectral-coloured star dots, focus ring, camera
    position and viewing wedge, target ring and live star count.

StarChart.Rendering.PhotoMode
    Creates filesystem-safe timestamped screenshot names and the save confirmation, unit tested
    without opening a window.

StarChart.Navigation.StarMeasurement
    Straight-line distance in light years and angular separation from the Sun for any two stars,
    with safe handling of the Sun's zero position and invalid pairs.

StarChart.Rendering.MeasurementPanel
    Bottom-centre panel that walks through point A, point B, then shows distance and angle.

StarChart.Models.StarDescription
    Builds a plain-English sentence for any star from its spectral and luminosity class,
    e.g. "An orange giant in Scorpius, 63.7 ly from the Sun."

StarChart.Data.Constellations
    Maps the 88 three-letter IAU constellation abbreviations (CMa, Boo, UMa…) to full names.

StarChart.Data.StarFacts
    Loads curated age / discoverer / notes for well-known stars from data/star-facts.json.
    A missing or malformed file degrades to an empty set instead of crashing.

StarChart.Rendering.StarField
    Precomputes each star's 3D position, colour, draw size, brightness, twinkle phase/speed and
    proper-name flag. Draws glowing round sprites (one batched quad pass) with additive blending,
    caps each glow's on-screen size, projects non-overlapping labels, and supports picking the
    star under the cursor for hover/click details.

StarChart.Rendering.StarInfoPanel
    Draws the details panel: name, constellation, spectral type, generated description,
    distance, magnitude, B−V, RA/Dec, catalogue designations and curated facts.
```

### Data

`data/stars.csv` holds 8,750 stars within 50 pc of the Sun, filtered from the
[HYG database v4.1](https://github.com/astronexus/HYG-Database) (CC BY-SA 4.0). Columns:
`id, proper, hip, gl, hd, spect, dist_pc, mag, ci, ra_deg, dec_deg, x_pc, y_pc, z_pc,
constellation, bayer, flamsteed, var`. Distances are parsecs (1 pc = 3.26156 ly) and positions
are equatorial Cartesian parsecs with the Sun at the origin.

`data/star-facts.json` holds curated facts for 47 well-known local stars.

## 5. Controls

| Input | Action |
|---|---|
| Mouse wheel, or Z / X | Smooth zoom in / out |
| Mouse drag (left) | Orbit |
| Mouse drag (right or middle) | Pan the sky |
| W / S | Fly forward / back along the view direction |
| A / D | Strafe left / right |
| Q / E | Move up / down |
| Arrow keys | Pan |
| Shift (hold) | Boost speed ×5 |
| Hover a star | Show its details panel |
| Click a star | Fly to it and pin its details |
| Click a list row, or keys 1–7 | Fly to that local star |
| Click again, or ESC | Unpin |
| / or Ctrl+F | Search stars by name or catalogue ID |
| F | Show / hide the filter panel |
| [ / ] | Filter distance down / up (10, 25, 50, 100, 163 ly, all) |
| , / . | Filter brightness down / up (mag 2, 4, 6, 8, 10, 12, all) |
| T | Start / end the guided tour |
| Space / Backspace | Next / previous tour stop |
| M | Show / hide the local minimap |
| P | Photo mode (hide every panel) |
| F12 | In photo mode, save `photo-YYYYMMDD-HHMMSS.png` |
| C | Toggle the two-star measurement tool |
| Launch | Opening fly-in from 340 pc to the Sun |
| R | Reset view |
| U | Show / hide stars without a proper name |
| N | Show / hide labels |
| G | Show / hide grid |
| ESC | Close search, end tour, unpin, then quit |

---

## 6. Features

- [x] Feature 1 — Star chart data model (`Star`, `StarCollection`, catalogue names)
- [x] Feature 2 — 3D visualisation (glowing stars, spectral colours, labels, filter, zoom/pan)
- [x] Star details — hover/click panel with real designations, generated description, curated facts
- [x] Feature 3 — 3D movement (fly-in animation, dust, clickable star list, distance/bearing/path)
- [x] Feature 4 — Additional facilities
  - [x] Live catalogue search and go-to (`StarSearch`, `SearchPanel`)
  - [x] Spectral / distance / brightness / named-only filters (`StarFilter`, `FilterPanel`)
  - [x] Cinematic guided tour with thirteen local stars (`StarTour`, `TourOverlay`)
  - [x] Top-down local minimap with camera heading (`StarMap`, `Minimap`)
  - [x] Clean photo mode with timestamped F12 captures (`PhotoMode`)
  - [x] Two-star distance and angular-separation measurement (`StarMeasurement`)

### Development workflow

Each facility has its own branch and was merged into `main` through a GitHub pull request, with the
merge commit subject required by the brief:

| Facility | Branch | Pull request | Merge subject |
|---|---|---|---|
| Feature 1 | `feature1-create-star-chart` | [#1](https://github.com/iamjitendrapandit/component1/pull/1) | `Feature 1 Star Chart` |
| Feature 2 | `feature2-visualising-star-chart` | [#2](https://github.com/iamjitendrapandit/component1/pull/2) | `Feature 2 3D Visualisation` |
| Feature 3 | `feature3-3d_movement` | [#3](https://github.com/iamjitendrapandit/component1/pull/3) | `Feature 3 3D movement` |
| Feature 4 | `feature4-additional-facilities` | [#4](https://github.com/iamjitendrapandit/component1/pull/4) | `Feature 4 Additional` |
| Final audit | `assessment-readiness` | [#5](https://github.com/iamjitendrapandit/component1/pull/5) | Component 1 brief audit |

Within Feature 2, the sub-facilities live on `feature2-navigation-polish`, `feature2-star-glow` and
`feature2-star-details`; each was merged with its own merge commit. Feature 4's eight commits are
the sub-facilities (`feat(search)`, `feat(filters)`, `feat(tour)`, `feat(minimap)`, `feat(photo)`,
`feat(measure)` and two polish commits), and each has a matching entry in the AI programming log.
`feature3-3d-movement` is kept as an alias of the required `feature3-3d_movement` spelling.

---

![Feature 4 overview: chart, local star list and minimap](docs/preview-feature4.png)

![Feature 2 preview](docs/preview-feature2.png)

![Star details panel](docs/preview-details.png)

![Close zoom](docs/preview-closezoom.png)

![Flying to Sirius](docs/preview-flyto.png)

![Arrived at Sirius](docs/preview-arrived.png)

![Live search](docs/preview-search.png)

![Filter panel](docs/preview-filters.png)

![Guided tour at Sirius](docs/preview-tour.png)

![Local minimap](docs/preview-minimap.png)

![Photo mode](docs/preview-photo.png)

![Measuring Sirius to Vega](docs/preview-measure.png)

## 7. Development aids

These environment variables are used for reproducible screenshots and demos:

| Variable | Effect |
|---|---|
| `STAR_CHART_SCREENSHOT=path.png` | Render a frame, save it, exit |
| `STAR_CHART_SCREENSHOT_FRAME=n` | Frame to capture (default 45) |
| `STAR_CHART_INTRO=1` | Force the opening fly-in even for screenshots |
| `STAR_CHART_FLY=<star>` | Start flying to a named star immediately |
| `STAR_CHART_PIN=<star>` | Pin a star's details at launch |
| `STAR_CHART_ZOOM=<pc>` | Start at a given zoom distance |
| `STAR_CHART_NO_INTRO` | Skip the opening fly-in |
| `STAR_CHART_TOUR=1` | Start the guided tour |
| `STAR_CHART_TOUR_STOP=n` | Jump to tour stop n (0-based) |
| `STAR_CHART_PHOTO=1` | Launch in photo mode |
| `STAR_CHART_MEASURE=A,B` | Open with a prepared two-star measurement |

## 8. AI usage declaration

This project was developed with AI assistance as a junior developer. The tool was **OpenCode**
running **DeepSeek V4.1 Flash Free**. AI was used to draft code, propose designs and answer
astronomy questions; every response was reviewed, tested and, where necessary, corrected. The
critique of the AI's mistakes is part of the work and is recorded entry by entry.

Every prompt and response is recorded in:

- [`AI_programming_log.md`](AI_programming_log.md) — all programming prompts, responses and the
  full final source in Appendix A
- [`AI_domainExpert_log.md`](AI_domainExpert_log.md) — all astronomy/domain prompts and checked answers

Each feature's commits are timestamped against the corresponding log entries. The use of AI, and
the specific bugs found in its output, are declared and explained in the YouTube demo.

## 9. Submission checklist

- [x] Source code committed to GitHub: <https://github.com/iamjitendrapandit/component1>
- [x] `README.md`, `AI_programming_log.md` and `AI_domainExpert_log.md` complete
- [x] All tests passing (`dotnet test`: 234/234)
- [x] YouTube demo recorded and linked in the table at the top
- [ ] Google Demo Form shown **and submitted** in the demo, with the email receipt visible
- [ ] Repository and YouTube links handed in on MyBeckett with the source-code directory
- [ ] Final commit made before the deadline; no commits afterwards

> The brief requires the demo to **show the Google Demo Form and the submission receipt**. The
> recording script in [`docs/demo-script.md`](docs/demo-script.md) includes both.
