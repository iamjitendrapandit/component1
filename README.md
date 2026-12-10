# Component 1 — AI Programming: 3D Star Chart & Space Simulation

Advanced Software Engineering (ASE) — Leeds Beckett University

| | |
|---|---|
| **Author** | Jitendra Pandit |
| **Group** | *(fill in)* |
| **Tutor** | Dr Duncan Mullier |
| **Module / CRN** | Advanced Software Engineering — *(fill in CRN)* |
| **YouTube demo** | *(add link here before hand-in)* |

---

## 1. What this project is

*(Fill in once the software is built — a complete description of what it does.)*

A 3D star chart and space simulation that loads 8,750 real stars within 163 light years from the
HYG catalogue, renders each one as a glowing sprite in its spectral-class colour, and lets you
fly through the sky with the mouse and keyboard. Hovering or clicking a star opens a details
panel with its real astronomical designations (proper name, Bayer, Flamsteed, HIP, HD, Gliese),
position, brightness, distance, constellation, and — for well-known stars — curated facts such as
age and who discovered it.

---

## 2. Choice of AI system and why

*(Required by the brief — replace this paragraph with your own reasoning.)*

I used **[AI tool + version]** because ...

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

*(Fill in once the classes exist. Keep it up to date — it is marked.)*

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
    lift with Q/E. Pure maths, so it is unit tested without a window.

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
| Click a star | Pin the details panel |
| Click again, or ESC | Unpin |
| R | Reset view |
| U | Show / hide stars without a proper name |
| N | Show / hide labels |
| G | Show / hide grid |
| ESC | Quit |

---

## 6. Features

- [x] Feature 1 — Star chart data model (`Star`, `StarCollection`, catalogue names)
- [x] Feature 2 — 3D visualisation (glowing stars, spectral colours, labels, filter, zoom/pan)
- [x] Star details — hover/click panel with real designations, generated description, curated facts
- [ ] Feature 3 — 3D movement (fly-in animation, dust, star list, distance/bearing/path)
- [ ] Feature 4 — Additional facilities

---

![Feature 2 preview](docs/preview-feature2.png)

![Star details panel](docs/preview-details.png)

![Close zoom](docs/preview-closezoom.png)

## 7. AI usage declaration

This project was developed with AI assistance as a junior developer. Every prompt and response is
recorded in:

- [`AI_programming_log.md`](AI_programming_log.md) — all programming prompts and generated code
- [`AI_domainExpert_log.md`](AI_domainExpert_log.md) — all astronomy/domain prompts

Each feature's commits are timestamped against the corresponding log entries.
