# Test Report

Date: 2026-11-14 · Unity 6000.3.24f1 · Windows 11 · All results below were observed in this session; nothing is estimated.

## 1. Compilation
- `MarsColony`, `MarsColony.Editor`, `MarsColony.Tests`: **0 errors, 0 warnings** in the Unity console after the final refresh.

## 2. Automated EditMode tests (`Assets/MarsColony/Tests/SimulationScenarioTests.cs`)
Run through the Unity Test Runner (MCP `run_tests`). **20 / 20 passed** on the final code (13 simulation scenarios below + 7 localization tests: letter joining, lam-alef ligature, numbers inside Arabic, rich-tag pairing, placeholder parity for all 438 translations, Arabic formatting/fallback, a full mission simulated in Arabic).

| Test | What it proves |
|---|---|
| `Database_IsValid` | All resources and buildings are defined, footprints and costs are valid, DONKI data is present |
| `Initialize_CreatesStartingColony` | Lander + 2 solar arrays, 170 materials, sol 1 |
| `Placement_RejectsOverlapAndUnaffordable` | Overlap and cost validation, with a readable reason |
| `Scenario_OxygenShortage_FailsMission` | With no O₂ generator the mission fails from oxygen in under 12 sols |
| `Scenario_SuccessfulMission_WithGoodStrategy` | A sensible build plus careful choices succeeds with ≥2 stars |
| `Scenario_PowerShortageDuringDustStorm_ShedsLowPriorityFirst` | Shortages happen in the storm, and no lower-priority system stays powered while a higher-priority one is shed |
| `Scenario_DustStorm_ReducesSolarGeneration` | High tau cuts solar below 50%; zero at night |
| `Scenario_RadiationEvent_ShelteringReducesDose` | Dose: water wall < shelter < keep working outside |
| `Scenario_GreenhouseTradeOff_CostsWaterAndPowerThenMakesFood` | The greenhouse costs water at once, makes no food before maturity, then pays back |
| `Scenario_EquipmentFailure_ChoicesChangeState` | The failure event faults a building; "run at 50%" sets efficiency 0.5; repair restores it |
| `Scenario_SameSeed_IsDeterministic_ForReplay` | Same seed gives an identical outcome, resources and dose |
| `Scenario_DifferentSeeds_VaryEvents` | Event timing varies between runs (replayability) |
| `Resources_NeverUnderflowOrExceedCapacity` | No resource goes below 0 or above capacity, checked every hour of a full mission |

## 3. Balance sweep (headless, real simulation, 20 seeds per strategy)
| Strategy | Wins | Avg sols | Avg dose | Failure causes |
|---|---|---|---|---|
| Thoughtful | **20/20** | 30.0 | 22.7 mSv | — |
| Passive (no batteries, risky choices) | 0/20 | 15.6 | 18.2 mSv | oxygen ×20 |
| Neglect (no building) | 0/20 | 9.5 | 5.4 mSv | oxygen ×17, habitat power ×3 (before the cause-priority fix) |

## 4. Play-mode verification in the Editor (driven through MCP, screenshots in `Docs/Screenshots/`)
| Check | Result |
|---|---|
| Scene loads; GameManager references valid | ✅ no errors or warnings (after fixing a builder bug that dropped the database reference) |
| Main menu over an orbiting live colony | ✅ `01_main_menu.png` |
| Briefing screen | ✅ `02_briefing.png` |
| Start mission → HUD, advisor, objectives, build menu | ✅ |
| Placement ghost green/red with reason ("Space is occupied") | ✅ `03`, `04` (mouse injected through the Input System) |
| All 7 building models, construction look, status lamps, lights | ✅ |
| Dust storm event modal → choice → storm visuals, power shedding, advisor | ✅ `05`, `06` |
| Radiation event using a real DONKI record → shelter | ✅ `07` |
| Equipment failure → repair | ✅ `08` |
| Mission end → debrief with decisions, lessons, suggestions | ✅ `09` (passive run, failed on food at sol 27) |
| Restart / replay | ✅ `Restart()` path used during QA; determinism covered by tests |
| Greenhouse trade-off observed live | ✅ crops died during the storm while shed; food reserve fell to 5.5 sols |

Not verified by a human with a real mouse: pan/zoom/rotate feel, tooltip hover timing, button clicks (these call the same methods that were tested). **The team should play one full mission by hand before submitting.**

## 4b. Update: tutorial, Arabic, real NASA images (verified in Play mode)
| Check | Result |
|---|---|
| Main menu with real Perseverance photo background (English and Arabic) | ✅ |
| Arabic briefing: joined letters, right-to-left lines, numbers in correct order | ✅ (after fixing a re-wrap timing bug) |
| Tutorial step 1 → 3 with Next; highlight on the Oxygen Generator card | ✅ |
| Placing the oxygen generator auto-advances the tutorial to "Start the clock" | ✅ |
| Gameplay ground textured from HiRISE image PIA23427 | ✅ |
| Switching back to English | ✅ |

## 4c. Update: astronauts, commander help, undo (verified in Play mode)
| Check | Result |
|---|---|
| Astronaut walks from the lander to a new construction site and works on it (sparks at Mars gravity), HUD shows "EVA: 1 outside" | ✅ |
| Free astronauts wander in daylight; helmet lamps visible at night | ✅ |
| HELP opens the guide: "Stage 5 of 8: Make enough electricity", matching the advisor; game paused while open | ✅ |
| SHOW ME highlights the right build card | ✅ |
| UNDO: placed solar array (170 → 158 materials) then undo (back to 170, building removed) | ✅ |
| Help panel and objectives in Arabic (no raw rich-text tags after the reorder fix) | ✅ |
| Automated tests | **25 / 25 passed** (adds guide stages, urgent advice, undo refund rules, EVA targets, tag-spanning RTL regression) |

## 4d. Update: crises, survival chance, endings, phases, dashboard (2026-11-15)
| Check | Result |
|---|---|
| Oxygen leak appeared in the early game; "EVA complete: Patch the oxygen leak" was shown after the patch choice | ✅ (Play mode) |
| Emergency modal shows a 25-second countdown; on timeout the default (worst) choice is applied and logged in the debrief | ✅ (code path compiled and wired; not screen-recorded) |
| Phase label in the clock: "PHASE 2: MANAGE" on sol 7 after the core buildings were built | ✅ (Play mode) |
| Advisor panel shows "CREW SURVIVAL CHANCE: 88%" with "Everything is under control." | ✅ (Play mode) |
| Dashboard (Tab / DATA): mission day 7/30, survival 88%, efficiency 69/100, dose 3.5 mSv, chart with 146 hours of oxygen, water, food, energy and survival chance | ✅ (Play mode screenshot) |
| A colony with no construction (player never built) failed by sol 8 with phase 3 reached and survival chance about 2% | ✅ (Play mode) |
| HUD button labels wrapped ("HEL P") after adding DATA → row widened and wrapping disabled; verified | ✅ |
| All new texts translated to Arabic (613 entries, no missing keys or placeholder mismatches) | ✅ |
| Automated tests | **26 / 26 passed** (adds a full mission simulated in Arabic covering the new ending titles) |

## 5. Windows build
- `Builds/Windows/MarsColony.exe` built with MCP `manage_build` (windows64): **Build Finished, Result: Success** (114 MB; the first build took about 6 min for shader compilation).
- Smoke test: launched windowed at 1280×720, ran 20 s, process alive, `Player.log` contained **no exceptions or errors**. Gameplay inside the standalone player was not exercised by automation.
- The managed DLL in the build contains the final code (checked for the corrected 0.82 kg text).
- Do not distribute the `*_BurstDebugInformation_DoNotShip` folder.

## 6. Bugs found and fixed during QA
1. Night-time battery drain could leave habitat life support dark → added a battery reserve for habitats and habitat-first ordering within a priority.
2. Scene builder lost the database reference because `NewScene` unloaded assets → the scene is now created before assets load, and a post-build reference check was added.
3. Post-process profile with every parameter overridden made the image a flat teal → only the intended parameters are overridden now.
4. Greenhouse glass was opaque → URP material keyword setup (`BaseShaderGUI.SetMaterialKeywords`) is applied to the generated materials.
5. Dust particles rendered as squares → a generated soft particle texture is used.
6. Mission started at midnight (black preview) → the mission now starts at 07:00.
7. Storm-onset advisor showed "tau 0.5 / 100%" → the environment is refreshed when the storm changes, and the ramp starts at 25%.
8. Balance was too harsh for the target age → rebalanced (solar 5 kW at cost 12, 170 materials, 140 food, 4-sol crop growth), then re-verified with the sweep.
9. Oxygen consumption corrected from 0.84 to the sourced 0.82 kg/person/day.
10. Failure cause now reports the most severe shortage (oxygen > water > food > habitat power).

## 7. Known limitations
- WebGL was not attempted (the desktop build was prioritized). The code has no threads or file IO and should be WebGL-compatible, but this is untested.
- UI uses Unity's legacy built-in font, which is less crisp than TextMeshPro at small sizes.
- There is no save/load (missions are about 12 minutes).
- The Earth–Mars distance is a fixed illustrative value, not live ephemeris data.
- SEP doses on Mars are amplified gameplay estimates (see SCIENCE_SOURCES.md).
- Camera feel and the full-mission UX need a human playtest, ideally with kids in the target age range.
