# Star data

`stars.csv` is a trimmed extract of the **HYG Database v4.1** (Hybrid Hipparcos + Yale Bright Star +
Gliese), containing every star within **50 parsecs (~163 light years)** of the Sun.

- **Source:** https://github.com/astronexus/HYG-Database — `hyg/CURRENT/hygdata_v41.csv`
- **Author:** David Nash (astronexus)
- **Licence:** CC BY-SA 4.0 — https://creativecommons.org/licenses/by-sa/4.0/
- **Rows:** 8,750 stars (the brief requires at least 2,000)
- **Generated:** 2026-12-10, filtered to `dist <= 50 pc`, columns trimmed and renamed.

## Columns

| Column | Meaning |
|---|---|
| `id` | HYG record id |
| `proper` | Proper name in common use (e.g. `Sirius`); empty when the star has none |
| `hip` | Hipparcos catalogue number (empty if not in Hipparcos) |
| `gl` | Gliese catalogue designation (empty if none) |
| `spect` | Spectral type, e.g. `G2V`, `M5Ve` |
| `dist_pc` | Distance from the Sun in **parsecs** |
| `mag` | Apparent magnitude (visual brightness) |
| `ci` | Colour index (B−V) |
| `ra_deg`, `dec_deg` | Right ascension / declination in degrees |
| `x_pc`, `y_pc`, `z_pc` | Cartesian position in parsecs (equatorial frame, Sun at origin) |
| `constellation` | IAU constellation abbreviation |
| `bayer`, `flamsteed` | Bayer letter / Flamsteed number (used to generate catalogue names) |

## Conversion note

1 parsec = **3.26156 light years**. The UI displays light years; the data stores parsecs.
