# Mars Colony: Mission Survival

**NASA Space Apps Challenge 2026 — "Build a Junior Astronaut Mission Trainer"**
Challenge page: https://www.spaceappschallenge.org/2026/challenges/junior-astronaut-mission-trainer/

A 3D isometric Mars outpost game for young learners. You command four astronauts for 30 Martian sols (about 12 minutes at normal speed). Keep them supplied with oxygen, water, food and power while you deal with dust storms, a real solar radiation event taken from NASA's DONKI database, and broken equipment. Every choice has an engineering cost, and the end-of-mission debrief explains what happened and why.

> Educational project. Not affiliated with or endorsed by NASA. No NASA logos are used.

## How to run

**Unity Editor (recommended for judging the source)**
1. Open the project in **Unity 6000.3.24f1** (URP). Unity Hub will offer to install it.
2. Open `Assets/MarsColony/Scenes/MarsColony.unity` and press **Play**.
3. If the scene is missing or broken, run the menu item **Mars Colony > Build Main Scene**. It regenerates the scene, materials and data assets.

**Windows build:** run `Builds/Windows/MarsColony.exe` (see `TEST_REPORT.md` for build status).

## Controls

| Action | Input |
|---|---|
| Walk (you are Commander Lena) | WASD / arrow keys (the camera follows you) |
| Interact | F: build the selected structure in front of you, open a building, enter/leave the lander |
| Zoom | Mouse wheel |
| Rotate 90° | Q / E |
| Build | Click a card in the bottom bar; the outline appears in front of you. Walk to green ground and press F. R rotates, Esc cancels. Stand next to the orange site to build it (time must run) |
| Time | Space = pause, 1 / 2 / 3 = speed ×1 / ×2 / ×4 |
| Pause menu | Esc |
| Help from the commander | "?" above Commander Lena, HELP button, or H |
| Mission dashboard (charts) | DATA button or Tab |
| Undo last building | UNDO button or Ctrl+Z |
| QA fast-forward (Editor/dev builds only) | F8 = advance one sol |

## What is in the game

- **Visible crew**: four astronauts in spacesuits walk out of the lander, build each new structure (tool animation and sparks), wander around the colony in daylight, and go back inside at night or during radiation storms. Paths avoid buildings and rocks.
- **Ask the commander**: a "?" button floats above Commander Lena (or press HELP / H). It opens the mission guide: current stage (1-8), what to do now and why, a checklist, and a SHOW ME button that highlights the right control. Storms, failures and oxygen emergencies show as urgent advice.
- **Undo**: the UNDO button (or Ctrl+Z) removes the last building you placed. You get all materials back if it is unfinished, half if it is finished.
- **Interactive tutorial** on the first mission (10 steps). It waits for you to really build the oxygen generator, battery and greenhouse, and highlights the right button. It can be switched off on the briefing screen.
- **English / العربية**: language button on the main menu. Arabic uses proper letter joining and right-to-left layout (`Scripts/Localization`). English is the default.
- **Real NASA imagery**: the main-menu and briefing backgrounds are Perseverance rover panoramas, and the ground is textured with a real HiRISE orbital image of Mars. Credits are shown on screen.

- **5 core structures + 1 optional:** Shielded Habitat, Solar Array, Battery Storage, Oxygen Generator (water electrolysis *or* MOXIE-style CO₂ mode), Greenhouse (delayed harvest), and an Ice Drill.
- **Deterministic simulation:** 1 tick = 1 Mars hour. Day/night solar output, battery storage with a life-support reserve, priority-based power shedding, crew consumption, crew health, and radiation dose split into galactic cosmic rays (GCR) and solar particles (SEP).
- **Four emergencies per run**, timed and sized differently each run: a regional dust storm, a solar particle event drawn from **27 real 2024 NASA DONKI SEP events**, an equipment failure, and an early crisis that depends on how you built (an **oxygen leak** in an unshielded colony, otherwise a **communications failure** that silences Mission Control for 3 sols). Each one offers three choices, each with a cost.
- **Time pressure:** every emergency has a 25-second decision timer. If it runs out, the crew takes the worst default action and the debrief says so.
- **Adaptive crises:** a fast-growing colony gets its equipment failure earlier, and the type of early crisis depends on your buildings.
- **Three visible phases:** PHASE 1 BUILD -> PHASE 2 MANAGE -> PHASE 3 CRISIS (shown in the top-left clock).
- **Crew survival chance (live %)**, a simple game estimate from crew health, sols of oxygen/water/food left, power shortages and radiation dose, with the "biggest risk now".
- **Colony efficiency score (0-100)** from energy balance, reliability and self-sufficiency.
- **Four endings:** Thriving Colony, Mission Accomplished, Emergency Evacuation, Colony Lost.
- **Mission dashboard (Tab):** mission day, survival chance, efficiency, dose, and a line chart of oxygen, water, food, energy and survival chance over the whole mission.
- **Mission Advisor:** rule-based (no AI service). It reads the live colony state, explains the consequences and asks guiding questions. It never makes decisions for the player.
- **Mission Debrief:** outcome, objectives, statistics, shortages, every decision with its consequence and lesson, science lessons and suggestions for next time.
- A built-in **"Science: facts vs game rules"** screen separates verified NASA facts from gameplay simplifications.

## Repository map

```
Assets/MarsColony/
  Scripts/Data        ScriptableObject definitions + default balancing content
  Scripts/Simulation  Pure C# deterministic simulation (no scene dependencies)
  Scripts/Unity       Scene systems: GameManager, camera, clock, terrain, placement, views
  Scripts/Visuals     Procedural low-poly meshes and building models
  Scripts/UI          Code-built uGUI: HUD, build menu, inspector, advisor, modals, debrief, tutorial
  Scripts/Localization  English/Arabic tables, Arabic shaper + RTL text component
  Resources/NASA/     Real NASA photos (credits in ASSET_CREDITS.md)
  Editor/             Scene/asset builder (menu: Mars Colony)
  Tests/              EditMode tests (26: simulation, localization, guide/undo/crew/player)
  Config/             Generated balancing assets (editable in the Inspector)
  Resources/Data/     Curated NASA DONKI SEP events (JSON)
```

## Documentation

- [GAME_DESIGN.md](GAME_DESIGN.md): loop, systems, trade-offs, balance
- [TECHNICAL_ARCHITECTURE.md](TECHNICAL_ARCHITECTURE.md): code structure and data flow
- [SCIENCE_SOURCES.md](SCIENCE_SOURCES.md): every scientific value, its source and its limits
- [DATA_USAGE.md](DATA_USAGE.md): how NASA DONKI data is used
- [TEST_REPORT.md](TEST_REPORT.md): automated tests, play-mode verification, known issues
- [ASSET_CREDITS.md](ASSET_CREDITS.md) · [AI_USAGE_DISCLOSURE.md](AI_USAGE_DISCLOSURE.md)
- [SUBMISSION_TEXT.md](SUBMISSION_TEXT.md) · [DEMO_SCRIPT_30_SECONDS.md](DEMO_SCRIPT_30_SECONDS.md) · [PRESENTATION_OUTLINE.md](PRESENTATION_OUTLINE.md)
- [TODO.md](TODO.md): milestones and remaining work
