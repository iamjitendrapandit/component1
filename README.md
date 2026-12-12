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

A 3D star chart and space simulation that loads real local star data, renders the stars in 3D
(coloured by spectral class), lets you zoom/pan/orbit, and animates movement between star systems.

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
    One star from the HYG catalogue: id, proper name, HIP / Gliese / Bayer / Flamsteed
    designations, constellation, spectral type, distance (parsecs + light years),
    magnitude, colour index, RA/Dec, and Cartesian x/y/z in parsecs.
    DisplayName returns the proper name, or a generated catalogue designation
    (Bayer → Flamsteed → HIP → Gliese → HYG id).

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

StarChart.Rendering.StarField
    Precomputes each star's 3D position, colour and draw size, draws the point cloud
    (optionally filtering unnamed stars) and projects non-overlapping labels.
```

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
| R | Reset view |
| U | Show / hide stars without a proper name |
| N | Show / hide labels |
| G | Show / hide grid |
| ESC | Quit |

---

## 5. Features

- [x] Feature 1 — Star chart data model (`Star`, `StarCollection`, catalogue names)
- [x] Feature 2 — 3D visualisation (points, names, spectral colours, filter, zoom/pan)
- [ ] Feature 3 — 3D movement (fly-in animation, dust, star list, distance/bearing/path)
- [ ] Feature 4 — Additional facilities

---

![Feature 2 preview](docs/preview-feature2.png)

## 6. AI usage declaration

This project was developed with AI assistance as a junior developer. Every prompt and response is
recorded in:

- [`AI_programming_log.md`](AI_programming_log.md) — all programming prompts and generated code
- [`AI_domainExpert_log.md`](AI_domainExpert_log.md) — all astronomy/domain prompts

Each feature's commits are timestamped against the corresponding log entries.
