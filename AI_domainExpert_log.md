# AI Domain Expert Log — Component 1

All prompts and responses about the **domain** (astronomy, stars, catalogues, spectral classes,
coordinates, distances, bearings) — separate from the programming log.

The questions below were put to the AI as a domain expert. I checked the answers against the
catalogue itself, NASA/ESA/IAU reference values and the HYG documentation before using them.

---

## Entry 001 — Choosing a star catalogue

**Date:** 2026-12-10

**Questions to research / ask the AI:**
- Which real star catalogue should I use for ~2,000+ local stars? (Hipparcos, Gaia, Gliese, HYG)
- Which one is practical to ship as a single CSV for an assessed coursework project?

**Answer (summary):**
- **Hipparcos** is the classic all-sky astrometry catalogue, but the raw release is awkward to
  join to names and modern distances.
- **Gaia** is the most accurate modern source, but the full release is enormous and many nearby
  bright stars are saturated or missing from the bright-star subset.
- **Gliese** is excellent for nearby stars, but it is a *nearby-star* catalogue rather than a
  complete sky survey and uses its own numbering.
- **HYG v4.1** merges Hipparcos, Yale Bright Star and Gliese data into one table, already carries
  proper names, Bayer/Flamsteed designations, spectral types, magnitudes, colours and Cartesian
  coordinates, and is published under CC BY-SA 4.0. It is the best fit for this project.

**Decision:** use the HYG v4.1 `hygdata_v41.csv`, filtered to `dist <= 50 pc`. This yields 8,750
stars within 163.08 light years — far beyond the brief's minimum and small enough to load in a
second. Attribution is included in the README.

**Caveats kept in mind:** HYG mixes sources of different epochs and precisions; a few spectral
types are composite or flagged (`M1: comp` for Capella, for example). The app treats the spectral
field defensively rather than assuming a clean `G2V` string.

---

## Entry 002 — Coordinates: RA/Dec, parallax, parsecs and Cartesian space

**Date:** 2026-12-10

**Questions:**
- What do right ascension, declination, parallax and distance in parsecs mean?
- How do I turn RA/Dec + distance into x/y/z for a 3D renderer?
- Which axis should point "up"?

**Answer (summary):**
- **Right ascension (RA)** is the celestial longitude, measured in hours (0–24 h); **declination
  (Dec)** is the celestial latitude in degrees (−90° to +90°).
- **Parallax** is the apparent shift of a star against background stars as Earth orbits the Sun.
  Distance in parsecs is `1 / parallax_in_arcseconds`; 1 pc = 3.26156 light years.
- Equatorial Cartesian coordinates are:
  `x = d·cos(Dec)·cos(RA)`, `y = d·cos(Dec)·sin(RA)`, `z = d·sin(Dec)` — with `d` in parsecs.
- A right-handed frame with **+Y up** and the Sun at the origin suits the camera; the X–Z plane is
  then the celestial equator, which is exactly what the top-down minimap shows.

**Decision:** the app stores the catalogue's precomputed `x_pc, y_pc, z_pc` (verified against the
formula above) and converts to light years only for display. The Sun sits at `(0, 0, 0)`. The
minimap projects X→right and Z→down and ignores Y, so it reads like a plan view of the
neighbourhood.

**Sanity check:** Sol's distance is 0 ly; Sirius is 8.60 ly; Barnard's Star 5.95 ly; Vega 25.04 ly
— all consistent with published values within catalogue rounding.

---

## Entry 003 — Spectral classes, temperature and colour

**Date:** 2026-12-10

**Questions:**
- What are the O B A F G K M spectral classes and their approximate temperatures?
- What colour should each class be drawn in?
- What do luminosity classes (I–V) and suffixes such as `e`, `p`, `var`, `sd`, `D` mean?
- How should white dwarfs and carbon stars be coloured?

**Answer (summary):**

| Class | Approx. temperature | Colour used |
|---|---|---|
| O | 30,000 K+ | blue-violet |
| B | 10,000–30,000 K | blue-white |
| A | 7,500–10,000 K | white |
| F | 6,000–7,500 K | yellow-white |
| G | 5,200–6,000 K | yellow (Sun-like) |
| K | 3,700–5,200 K | orange |
| M | 2,400–3,700 K | red-orange |

- Luminosity class **I** = supergiant, **II** = bright giant, **III** = giant, **IV** =
  subgiant, **V** = main sequence.
- Suffixes: `e` = emission lines, `p` = peculiar, `var` = variable, `sd` = subdwarf, `D`/`wd` =
  white dwarf, `C`/`S` = carbon/S-type.
- Real star colour also depends on interstellar reddening and the B−V colour index, so the class
  letter is a first approximation; the B−V index is a useful fallback when the spectral string is
  odd.

**Decision:** `SpectralColours` maps the leading class letter to a tuned colour, handles white
dwarfs, carbon stars and brown dwarfs specially, and falls back to B−V when the class is unknown.
This is why Capella (`M1: comp`) still renders sensibly rather than being treated as a clean M
star.

---

## Entry 004 — Magnitude, brightness and what the eye can see

**Date:** 2026-12-10

**Questions:**
- What is apparent magnitude, and why is it backwards (brighter = smaller number)?
- What does the naked eye see, and where should the brightness filter stop?
- What is absolute magnitude and the distance modulus?

**Answer (summary):**
- Apparent magnitude `m` is a logarithmic measure: a difference of 5 magnitudes is a factor of
  100 in flux. Smaller/negative numbers are brighter (Sirius is −1.44; the Sun is −26.7).
- Under a dark sky the naked-eye limit is about **+6 to +6.5**; binoculars reach ~+9, and large
  telescopes far deeper.
- Absolute magnitude `M` is the brightness at 10 pc; `m − M = 5·log10(d) − 5` for distance `d`
  in parsecs.

**Decision:** the filter offers magnitude presets 2, 4, 6, 8, 10, 12 and "all". Preset 6 is the
realistic naked-eye view; 12 is effectively "show everything in this catalogue". The HUD always
reports how many stars pass the filter, and stars are drawn with size and alpha scaled from
magnitude so bright stars dominate without hiding faint ones.

**Caveat:** the HYG `mag` column is not photometrically homogeneous across all sources, so the
filter is a display tool, not a photometric measurement.

---

## Entry 005 — Bearing and path between stars

**Date:** 2026-12-10

**Questions:**
- How should I describe the direction from one star to another in 3D?
- What is the difference between bearing and path (elevation)?
- Why not just reuse RA/Dec?

**Answer (summary):**
- **Bearing** is the horizontal angle in the X–Z plane, measured from +X towards +Z, in
  `[0°, 360°)`. **Path** is the elevation above that plane, in `[−90°, +90°]`.
- Together they give an intuitive "compass direction plus climb/dive" description of a flight,
  which is much easier to read than a raw 3D vector.
- RA/Dec describe a star's position *as seen from the Sun*, not the direction of travel from an
  arbitrary camera or focus star, so they are the wrong tool for the star-to-star list.

**Decision:** `FlightMath` implements bearing as `atan2(dz, dx)` normalised to 0–360° and path as
`atan2(dy, horizontalDistance)`. A small negative zero is normalised so the display never shows
`-0°`. The local star list shows distance, bearing and path for each of the seven nearest stars,
and the flight HUD repeats them for the current target.

---

## Entry 006 — Curating facts: ages, discoverers and notable stars

**Date:** 2026-12-11

**Questions:**
- Where should the age, discoverer and notes for well-known stars come from?
- What does "discovered" mean for a star that is visible to the naked eye?
- How accurate are stellar ages?

**Answer (summary):**
- Ages come from isochrone fitting, asteroseismology or gyrochronology depending on the star, so
  they are usually quoted with a percentage uncertainty, not a precise number.
- Most bright stars have been known since antiquity; "discovered" is only meaningful for faint
  companions, variability, high proper motion or catalogue entries. The log therefore distinguishes
  "known since antiquity" from named modern discoverers (Sirius B — Alvan Graham Clark, 1862;
  Proxima Centauri — Robert Innes, 1915; Barnard's Star — E. E. Barnard, 1916).
- Good sources are NASA/ESA star pages, the IAU, SIMBAD and the original survey papers.

**Decision:** `data/star-facts.json` holds curated entries for 47 local stars. Each entry has an
optional `age`, a `discovered` line that states its basis, and a short `note`. The app loads the
file defensively: a missing or malformed file degrades to "no curated facts" instead of crashing.
The details panel presents these as *curated facts*, not as measurements from the catalogue.

**Examples checked:** Sirius B 1862; Proxima 1915; Barnard's Star 1916 and the fastest proper
motion; Vega first photographed 1850 and first spectrum 1872; 61 Cygni's parallax by Bessel in
1838. These are the facts used in the tour captions.

---

## Entry 007 — What belongs in a 50 pc tour, and what does not

**Date:** 2026-12-11

**Questions:**
- Which famous stars are actually inside the 50 **parsec** cut (163 light years)?
- What should the guided tour do when a famous star is missing?

**Answer (summary):**
- The cut is 50 parsecs, not 50 light years. That is 163.08 light years, which is easy to
  misread — an early draft of this log did exactly that and wrongly excluded Aldebaran.
- Inside the cut: Sirius (8.6 ly), Procyon (11.5), Altair (16.7), Vega (25.0), Fomalhaut (25.1),
  Arcturus (36.7), Capella (42.8), Aldebaran (66.6 ly = 20.4 pc), Regulus (79.3 ly = 24.3 pc) and
  Achernar (139.4 ly = 42.7 pc). Rigil Kentaurus (Alpha Centauri A) is present at 4.32 ly,
  alongside separate catalogue entries for Toliman and Proxima Centauri.
- Outside the cut: Betelgeuse (~548 ly), Antares (~550 ly), Polaris (~433 ly), Rigel (~860 ly),
  Spica (~250 ly), Canopus (~310 ly) and Deneb (~2,600 ly). These are correctly absent, so the
  app must never assume a famous name exists.
- A tour must therefore resolve stops by name and silently skip any star the loaded catalogue does
  not contain; otherwise a smaller test catalogue or a different distance cut would crash.

**Decision:** thirteen curated stops, all inside 50 pc: Sol, Rigil Kentaurus, Barnard's Star,
Sirius, Procyon, Altair, Vega, Fomalhaut, Arcturus, Capella, Aldebaran, Regulus and Achernar.
The resolver looks each name up at construction time, so the tour shortens gracefully instead of
throwing when a star is missing, and the unit tests cover that case with a two-star catalogue.

---

## Entry 008 — Angular separation versus true separation

**Date:** 2026-12-11

**Questions:**
- What is the difference between the distance between two stars and their angular separation?
- How is angular separation measured "as seen from the Sun"?
- What is a sensible sanity check?

**Answer (summary):**
- **True separation** is the straight-line 3D distance between the two stars, in light years. It
  uses all three coordinates — X, Y and Z.
- **Angular separation from the Sun** is the angle between the two position vectors
  `arccos(â·b̂)`, in degrees. It is a *direction* difference, not a distance: two stars can be far
  apart in space but close together in the sky, or vice versa.
- The Sun itself is at the origin, so its position vector has no direction. Any angle involving
  Sol should be defined as 0° rather than producing `NaN`.

**Sanity checks:** Sirius (8.6 ly) and Vega (25.0 ly) are 33.2 ly apart in space but about 158°
apart as seen from the Sun — they lie in almost opposite directions. Two stars on the same ray
give 0°; perpendicular rays give 90°; opposite rays give 180°. These are the unit-test cases.

**Decision:** the C-key measurement tool reports both quantities, draws the 3D connecting line and
labels the endpoints A and B. It refuses the same star twice and any out-of-range index.

---

## Entry 009 — Domain accuracy checklist before hand-in

**Date:** 2026-12-11

**Checks performed:**
- [x] Catalogue filtered to exactly `dist <= 50 pc`; maximum distance 163.08 ly; no survivors
      beyond the cut.
- [x] Sun at the origin; distances in the list agree with `dist_pc × 3.26156`.
- [x] Spectral colours follow O B A F G K M and handle white dwarfs / carbon / brown dwarfs / odd
      composite strings.
- [x] Magnitude presets include the naked-eye limit (~6) and an "all" option.
- [x] Bearing is 0–360° from +X towards +Z; path is −90° to +90°; no `-0°`.
- [x] Tour stops resolved by proper name and skipped when absent; only local stars are used.
- [x] Measurement uses all three axes and guards the Sun's zero vector.
- [x] Curated facts marked as curated, with the basis for "discovered" stated.
- [x] HYG attribution (CC BY-SA 4.0) and the 1 pc = 3.26156 ly conversion documented in the
      README.

---
