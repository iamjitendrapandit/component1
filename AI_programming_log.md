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
