# MARS COLONY: MISSION SURVIVAL — TODO & Milestones

Status legend: [ ] pending · [~] in progress · [x] done and verified · [!] blocked / needs a human

## Phase 0 — Audit & Plan  ✅
- [x] Unity 6000.3.24f1, URP 17.3, new Input System, uGUI 2.0. Template content left untouched.
- [x] MCP for Unity 3.4.11 at http://127.0.0.1:8080/mcp (not registered as a Claude tool; driven over JSON-RPC).
- [x] Official 2026 challenge and submission guide read. Target age is officially **7–12**; deadline **Sun Nov 15, 11:59 pm local**.
- [x] 2024 DONKI SEP events retrieved (119 raw → 27 curated).

## Phase 1 — Playable Foundation  ✅
Acceptance: the scene loads, the camera works, the clock advances sols, the HUD shows live resources. **Met** (play-mode screenshots).
- [x] Data ScriptableObjects + DefaultContent · [x] procedural terrain · [x] CameraController · [x] SimulationClock · [x] ResourceManager + history · [x] Lander + HUD

## Phase 2 — Core Gameplay  ✅
Acceptance: buildings placeable with valid/invalid preview, costs, production/consumption, power shedding by priority, crew can die. **Met** (tests + play mode).
- [x] Habitat, Solar, Battery, O₂ Generator (2 modes), Greenhouse, + Ice Drill · [x] placement · [x] power grid + reserve · [x] crew survival · [x] Inspector

## Phase 3 — Emergencies & Education  ✅
Acceptance: three events with choices that change the simulation; advisor reacts; debrief summarizes. **Met.**
- [x] Dust storm · [x] DONKI radiation storm · [x] equipment failure · [x] objectives · [x] advisor · [x] debrief + replay

## Phase 4 — Visual Polish  ✅ (scope-limited)
- [x] Low-poly models, construction look, status lamps, solar tracking, fan/drill animation, vents, day/night sun, storm haze/particles, radiation tint, bloom/ACES, synthesized audio
- [ ] Optional: TextMeshPro font, building-complete particles, camera shake on events

## Phase 5 — QA & Build  ✅
- [x] 0 compile errors · [x] 13/13 EditMode tests · [x] 60-run balance sweep · [x] play-mode walkthrough of all screens and events
- [x] Windows build + 20 s smoke test (no errors)
- [ ] WebGL build (not attempted)
- [!] **Human playtest of one full mission with mouse and keyboard** (see TEST_REPORT §4)

## Update (after first playtest feedback)  ✅
- [x] In-game interactive tutorial (10 steps, waits for real actions, highlights UI)
- [x] Arabic / English with language toggle (Arabic letter shaping + RTL), English default
- [x] Real NASA photos: menu/briefing/debrief backgrounds (Perseverance), HiRISE ground texture
- [x] Smoother, more realistic terrain and materials (smooth normals, surface detail textures)
- [!] Native Arabic speaker should proofread `ArabicStrings.cs`

## Phase 6 — Competition Package  ✅ (needs team details)
- [x] README, GAME_DESIGN, TECHNICAL_ARCHITECTURE, SCIENCE_SOURCES, DATA_USAGE, ASSET_CREDITS, AI_USAGE_DISCLOSURE, TEST_REPORT, SUBMISSION_TEXT, DEMO_SCRIPT_30_SECONDS, PRESENTATION_OUTLINE
- [!] Fill in team name, member names and public links in SUBMISSION_TEXT.md and the slides
- [!] Record the ≤30 s demo video (or make ≤7 slides) and host it publicly
- [!] Publish the source (e.g. GitHub) and a zip of `Builds/Windows` (without the `*_DoNotShip` folder) at public links
- [!] Submit on spaceappschallenge.org before the deadline
