# Component 1 — YouTube demo script

**Recorded demo:** [https://youtu.be/IoIo0YvckHE](https://youtu.be/IoIo0YvckHE)
**Submitted repo:** [ASE Classroom50 folder](https://github.com/2026ASE/2026aseassignment-aseportfolio-iamjitendrapandit/tree/main/01Assignment1_AIprogramming_3DstarChart/Component1-jitendra_pandit_77589473_Group-B%20Bsc_hons_Computing)

**Target length:** 7–8 minutes · **Resolution:** record at 1440×900 or scale to 1080p
**Group B · CRN 15783 · Tutor: Ankit Thapa**

---

## What the marker must see

The brief makes four things compulsory. Put a tick next to each one while recording:

- [ ] The code repository and the GitHub page (show the URL and the README).
- [ ] All four facilities working: the chart, 3D visualisation, 3D movement, and the Feature 4
      extensions.
- [ ] The **Google Demo Form** on screen, filled in and submitted, with the **email receipt** shown.
- [ ] An explanation of AI use, including a specific coding issue the AI got wrong and the fix.

---

## Before you hit record

1. **Close distractions.** Turn on macOS Focus/Do Not Disturb, quit Slack/Discord/Mail, hide messy
   desktop icons and close private browser tabs.
2. **Build in advance** so the recording does not wait on a compile:
   ```bash
   cd ~/Documents/component1
   export DOTNET_ROOT="/opt/homebrew/opt/dotnet/libexec"
   export PATH="/opt/homebrew/opt/dotnet/bin:$PATH"
   dotnet build
   ```
3. **Terminal setup.** Dark theme, font at least 16 pt, window about half the screen.
4. **Test audio.** Record 10 seconds, play it back, and check the level peaks around −12 dB, not 0 dB.
5. **Record the screen and microphone** with QuickTime (`File → New Screen Recording`) or OBS. Show
   the cursor so viewers can follow clicks.
6. **Dry run** search, filters, tour, photo mode and measurement once.
7. **Launch fresh for the opening shot:**
   ```bash
   dotnet run --project src/StarChart
   ```
   Do not use any `STAR_CHART_*` development variables in the main take; they are only for screenshots.

> If a key does nothing, click the app window first — Raylib only receives keys when its window is focused.

> **Google Form timing:** the form asks for the YouTube URL. Record the app demonstration first,
> upload it as unlisted, then record the short Google Form segment using the real URL and append it
> to the video. That way the form, the submission and the receipt are all genuine.

---

## The script

### 0:00–0:25 — Introduction

**On screen:** the app open on the opening view (or a title card, then the app).

**Say:**
> "Hi, I'm Jitendra Pandit, Group B, CRN 15783. This is my Component 1 submission: a 3D star chart and space simulation written in C# with .NET 11 and Raylib — no game engine. It loads 8,750 real stars from the HYG catalogue, all within 50 parsecs — about 163 light years — of the Sun."

---

### 0:25–0:55 — Opening fly-in

**On screen:** press `R` if needed, then let the opening fly-in play. Do not touch the mouse.

**Say:**
> "On launch, the camera flies in from 340 parsecs down to the Sun. Every star is positioned from real equatorial coordinates, and its colour comes from its spectral class — blue for hot O and B stars, white for A, yellow for G stars like the Sun, and orange and red for K and M stars."

---

### 0:55–2:00 — Exploring the chart (Features 1 and 2)

**On screen, in this order:**
1. Drag with the left mouse button to orbit; scroll the wheel to zoom in and out.
2. Hover over a bright star, e.g. **Sirius**, so the details panel appears.
3. Hold the cursor over the panel so the viewer can read it for two seconds.
4. Click **Sirius**. The camera flies to it and its details stay pinned.
5. Point at the **LOCAL STARS** list on the left: seven nearest stars with distance, bearing and path.
6. Click one list row, or press `2`, to fly to another local star.
7. Press `Esc` once to unpin, then `R` to reset the view.

**Say:**
> "The catalogue is loaded into a Star class and a StarCollection, and every star without a proper name gets a generated Bayer, Flamsteed, HIP or Gliese designation. I can orbit with the mouse and zoom with the wheel. Hovering a star opens its details: proper name, Bayer and Flamsteed designations, catalogue numbers, position, magnitude and distance, plus curated facts like age and who discovered it. Clicking flies the camera to the star and pins the panel. The list on the left always shows the seven nearest stars, with distance, compass bearing and path angle, and clicking a row flies there too."

---

### 2:00–2:40 — Live search

**On screen:**
1. Press `/`.
2. Type `Vega`.
3. Pause so the ranked result is readable.
4. Press `Enter`; the camera flies to Vega.
5. After landing, press `Esc` to unpin.

**Say:**
> "The first Feature 4 extension is live search. I can search by proper name, Greek or Bayer designation, Flamsteed or variable-star name, HIP, HD or Gliese number, or constellation. Results are ranked, and Enter flies straight to the star. This makes the catalogue usable without knowing where a star is on screen."

---

### 2:40–3:25 — Filters

**On screen:**
1. Press `F` to open the filter panel.
2. Click the **K** spectral chip. Point at the changed star count.
3. Press `[` twice to step the distance limit down (all → 163 → 100 ly), then `,` twice to step the
   brightness limit down (all → mag 12 → mag 10).
4. Click **Named stars only**. Point at the count again.
5. Click **All** under spectral class and click the named-only checkbox again to reset.
6. Press `F` to close the panel.

**Say:**
> "The filter panel narrows the chart by spectral class, distance and brightness, and can hide stars without a proper name. The count updates live, and the chart, labels and minimap all respect the same filter. That lets me, for example, show only naked-eye stars within 25 light years."

**Backup:** if a chip click misses, use `[` / `]` and `,` / `.` to make the same filter changes from the keyboard.

---

### 3:25–4:20 — Guided tour

**On screen:**
1. Press `T` to start the tour. Let the flight to Sol settle.
2. Read the caption silently for a second.
3. Press `Space` to go to Rigil Kentaurus, then `Space` again to Barnard's Star.
4. Press `Esc` to end the tour.

**Say:**
> "The guided tour is a curated journey through thirteen local stars. Each stop flies to the star, frames it, and shows a caption with a real astronomical fact — from the Sun and Alpha Centauri out to Sirius, Vega and Achernar. Space moves forward, Backspace moves back, and Escape ends the tour. Any manual camera input also hands control back to me."

---

### 4:20–4:55 — Minimap and photo mode

**On screen:**
1. Press `M` twice to hide and show the minimap, leaving it visible.
2. Point at the centre ring and the yellow camera wedge.
3. Press `P` for photo mode. The whole HUD disappears.
4. Press `F12`; the "Saved photo-…png" toast appears.
5. Press `P` to exit photo mode.

**Say:**
> "The minimap is a top-down view of the nearest 25 light years. The ring marks the current focus, and the yellow wedge shows where the camera is looking. Photo mode hides every panel for a clean capture, and F12 saves a timestamped PNG."

---

### 4:55–5:45 — Two-star measurement

**On screen:**
1. Press `R` to reset, then zoom in with the wheel until Sol sits around 20 pc away.
2. Press `C` to enter measurement mode.
3. Click **Sirius**, then click **Procyon**.
4. Pause on the result panel.
5. Press `Esc` to close measurement.

**Say:**
> "The measurement tool answers a real astronomy question: how far apart are two stars, and how close together do they look from Earth? Clicking Sirius and then Procyon shows they are 5.26 light years apart in space, but 25.7 degrees apart in the sky as seen from the Sun. The 3D line makes the geometry visible."

**Backup:** if the stars are hard to hit, launch once with
`STAR_CHART_MEASURE=Sirius,Procyon dotnet run --project src/StarChart` and use that shot.

---

### 5:45–6:25 — Engineering, tests and one fixed AI bug

**On screen:**
1. Switch to the editor and open `src/StarChart/Navigation/StarMap.cs` at `ProjectLightYears`.
2. Point at the `Star.LightYearsPerParsec` conversion.
3. Open `tests/StarChart.Tests/StarMapTests.cs` at
   `ProjectLightYears_UsesEquatorialPlane`.
4. Switch to the terminal and run:
   ```bash
   dotnet test --filter StarMapTests
   ```
5. Then run the full `dotnet test` and let **"Passed: 234"** show.
6. Show the folders `src/StarChart/Navigation`, `src/StarChart/Rendering`,
   `tests/StarChart.Tests`.
7. Open `AI_programming_log.md` (entry 019) and `AI_domainExpert_log.md` for a few seconds.

**Say:**
> "The project is split into pure, testable navigation and rendering classes, with 234 unit tests. Here is a bug the AI introduced: its first minimap mixed parsecs and light years, so every star was drawn 3.26 times too close to the centre. I fixed the projection by converting through the light-year constant, and added this test that asserts the exact factor. That is the kind of critique and correction recorded in the AI logs. The AI was OpenCode running DeepSeek V4.1 Flash Free, used as a junior developer: every prompt and response is logged, and every output was reviewed and tested."

---

### 6:25–7:10 — Google Demo Form and receipt (compulsory)

**On screen:**
1. Open the browser and show the GitHub repository page.
2. Open the **Google Demo Form** from MyBeckett.
3. Show the form filled in: name, **Group B**, **CRN 15783**, repository URL and the unlisted YouTube URL.
4. Click **Submit**.
5. Show the **email receipt** (or the form's confirmation screen and the receipt email).

**Say:**
> "The brief requires the demo to show the Google Demo Form and the submission receipt. Here is the repository, and here is the form with my name, Group B, CRN 15783, the repository link and the video link. I'm submitting it now — and here is the email receipt confirming the submission."

---

### 7:10–7:30 — Outro

**On screen:** back to the chart, slowly orbiting.

**Say:**
> "That's the 3D star chart: real catalogue data, smooth 3D navigation, search, filters, a guided tour, a local map, photo mode and a measurement tool. The code, README and both AI logs are on GitHub, and the links are in the README. Thank you for watching."

---

## Short version (if the brief limits you to 4 minutes)

Keep: intro (15 s) → chart basics (45 s) → search (20 s) → filters (20 s) → tour (45 s) →
minimap/photo (20 s) → measurement (30 s) → AI bug fix (20 s) → Google Form + receipt (20 s) →
outro (10 s). Drop the long details-panel reading.

## Checklist before uploading

- [ ] Name, Group B and CRN 15783 appear on screen or in the first 15 seconds.
- [ ] Every listed feature is shown working at least once.
- [ ] The AI bug is shown in the code and the test is shown guarding the fix.
- [ ] The Google Demo Form is shown, submitted, and the email receipt is visible.
- [ ] The GitHub repository page is shown.
- [ ] Narration matches what is on screen.
- [ ] No notifications, private tabs or unrelated windows visible.
- [ ] Video is unlisted or public; paste the link into the README and the Google Demo Form.
- [ ] Watch the final upload once at 1× to check audio sync and legibility.
