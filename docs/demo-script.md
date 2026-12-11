# Component 1 — YouTube demo script

**Target length:** 6–7 minutes · **Resolution:** record at 1440×900 or scale to 1080p · **Group B · CRN 15783**

---

## Before you hit record

1. **Close distractions.** Turn on macOS Focus/Do Not Disturb, quit Slack/Discord/Mail, hide desktop icons if they are messy.
2. **Build in advance** so the recording does not wait on a compile:
   ```bash
   cd ~/Documents/component1
   export DOTNET_ROOT="/opt/homebrew/opt/dotnet/libexec"
   export PATH="/opt/homebrew/opt/dotnet/bin:$PATH"
   dotnet build
   ```
3. **Terminal setup.** Dark theme, font at least 16 pt, window about half the screen. Put it next to the app for the architecture segment.
4. **Test audio.** Record 10 seconds, play it back, and check the level meter peaks around −12 dB, not 0 dB.
5. **Record the screen and microphone** with QuickTime (`File → New Screen Recording`) or OBS. Show the cursor so viewers can follow clicks.
6. **Do a dry run** of the search, filters, tour, photo mode and measurement once, so timings are natural.
7. **Launch fresh for the opening shot:**
   ```bash
   dotnet run --project src/StarChart
   ```
   Do not use any `STAR_CHART_*` development variables in the main take; they are only for screenshots.

> If a key does nothing, click the app window first — Raylib only receives keys when its window is focused.

---

## The script

### 0:00–0:25 — Introduction

**On screen:** the app open on the opening view (or the title card, then the app).

**Say:**
> "Hi, I'm Jitendra Pandit, Group B, CRN 15783. This is my Component 1 submission: a 3D star chart and space simulation written in C# with .NET 11 and Raylib. It loads 8,750 real stars from the HYG catalogue, all within 50 parsecs — about 163 light years — of the Sun."

---

### 0:25–0:55 — Opening fly-in

**On screen:** press `R` if needed, then let the opening fly-in play. Do not touch the mouse.

**Say:**
> "On launch, the camera flies in from 340 parsecs down to the Sun. Every star is positioned from real equatorial coordinates, and its colour comes from its spectral class — blue for hot O and B stars, white for A, yellow for G stars like the Sun, and orange and red for K and M stars."

---

### 0:55–2:00 — Exploring the chart

**On screen, in this order:**
1. Drag with the left mouse button to orbit; scroll the wheel to zoom in and out.
2. Hover over a bright star, e.g. **Sirius**, so the details panel appears.
3. Move the cursor over the panel so the viewer can read it for two seconds.
4. Click **Sirius**. The camera flies to it and its details stay pinned.
5. Point at the **LOCAL STARS** list on the left: the seven nearest stars with distance, bearing and path.
6. Click one list row, or press `2`, to fly to another local star.
7. Press `Esc` once to unpin, then `R` to reset the view for the next section.

**Say:**
> "I can orbit with the mouse and zoom with the wheel. Hovering a star opens its details: its proper name, Bayer and Flamsteed designations, catalogue numbers, position, magnitude and distance, plus curated facts like age and who discovered it. Clicking flies the camera to the star and pins the panel. The list on the left always shows the seven nearest stars, with their distance, compass bearing and path angle, and clicking a row flies there too."

---

### 2:00–2:40 — Live search

**On screen:**
1. Press `/`.
2. Type `Vega`.
3. Pause for a second so the ranked result is visible.
4. Press `Enter`; the camera flies to Vega.
5. After landing, press `Esc` to unpin.

**Say:**
> "The first extra facility is live search. I can search by proper name, Greek or Bayer designation, Flamsteed or variable-star name, HIP, HD or Gliese number, or constellation. Results are ranked, and Enter flies straight to the star. This makes the catalogue usable without knowing where a star is on screen."

---

### 2:40–3:25 — Filters

**On screen:**
1. Press `F` to open the filter panel.
2. Click the **K** spectral chip. Point at the changed star count.
3. Press `[` twice to step the distance limit down (all → 163 → 100 ly), then `,` twice to step the brightness limit down (all → mag 12 → mag 10).
4. Click **Named stars only**. Point at the count again.
5. Click **All** under spectral class and click the named-only checkbox again to reset.
6. Press `F` to close the panel.

**Say:**
> "The filter panel narrows the chart by spectral class, distance and brightness, and can hide stars without a proper name. The count updates live, and the chart, labels and minimap all respect the same filter. That lets me, for example, show only naked-eye stars within 25 light years."

**Backup:** if a chip click misses, use `[` / `]` and `,` / `.` to demonstrate the same filter changes from the keyboard.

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
2. Point at the focus ring and the yellow camera wedge.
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

**Backup:** if the stars are hard to hit, launch once with `STAR_CHART_MEASURE=Sirius,Procyon dotnet run --project src/StarChart` and use that shot, then return to the normal take.

---

### 5:45–6:20 — Engineering, tests and AI logs

**On screen:** switch to the terminal.
1. Run `dotnet test` and let the "Passed: 234" line show.
2. Show the project folders: `src/StarChart/Navigation`, `src/StarChart/Rendering`, `tests/StarChart.Tests`.
3. Open `README.md` at the class-structure section, then `AI_programming_log.md` and `AI_domainExpert_log.md` for a few seconds each.

**Say:**
> "The project is split into pure, testable navigation and rendering classes, with 234 unit tests covering the camera maths, search ranking, filters, tour navigation, minimap projection and measurement. The repository also documents every AI prompt and response, with a separate domain-expert log for the astronomy decisions, and the README covers setup and the class structure."

---

### 6:20–6:40 — Outro

**On screen:** back to the chart, slowly orbiting.

**Say:**
> "That's the 3D star chart: real catalogue data, smooth 3D navigation, search, filters, a guided tour, a local map, photo mode and a measurement tool. The code and documentation are on GitHub, and the link is in the README. Thank you for watching."

---

## Short version (if the brief limits you to 4 minutes)

Keep: intro (15 s) → chart basics (45 s) → search (20 s) → filters (20 s) → tour (45 s) → minimap/photo (20 s) → measurement (30 s) → tests (15 s) → outro (10 s). Drop the long details-panel reading and the architecture folder tour.

## Checklist before uploading

- [ ] Name, Group B and CRN 15783 appear on screen or in the first 15 seconds.
- [ ] Every listed feature is shown working at least once.
- [ ] Narration matches what is on screen.
- [ ] No notifications, private tabs or unrelated windows visible.
- [ ] Video is unlisted or public; paste the link into the README and the Google Demo Form.
- [ ] Watch the final upload once at 1× to check audio sync and legibility.
