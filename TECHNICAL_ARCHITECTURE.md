# Technical Architecture

Unity 6000.3.24f1 · URP 17.3 · Input System 1.20 (new input only) · uGUI 2.0 · no third-party runtime dependencies.

## Assemblies
| Assembly | Contents |
|---|---|
| `MarsColony` (`Assets/MarsColony/Scripts`) | Runtime: data, simulation, scene systems, visuals, UI |
| `MarsColony.Editor` (`Assets/MarsColony/Editor`) | `MarsColonySceneBuilder`: reproducible scene, asset and material generation |
| `MarsColony.Tests` (`Assets/MarsColony/Tests`) | EditMode scenario tests (NUnit) |

## Layers

```
Data (ScriptableObjects)                Simulation (pure C#, deterministic)
  GameDatabase ─┬─ MissionConfig           ColonySimulation (orchestrator, fixed tick order)
                ├─ ResourceDefinition[5]     ├─ ResourceManager      (stores, capacity, history)
                ├─ BuildingDefinition[7]     ├─ EnvironmentSystem    (daylight, dust optical depth, Earth delay)
                ├─ StartingBuilding[]        ├─ ProductionSystem     (EVA jobs, construction, inputs/outputs, crops)
                └─ TextAsset (DONKI JSON)    ├─ PowerGridSystem      (generation, priority allocation, reserve, battery)
  VisualTheme (materials)                    ├─ CrewSurvivalSystem   (consumption, life support, health)
                                             ├─ RadiationSystem      (GCR/SEP dose, shelter transmission)
                                             ├─ EventDirector        (seeded dust/SEP/failure events + choices)
                                             ├─ MissionObjectiveSystem (goals, success/failure)
                                             ├─ MissionAdvisor       (rule-based messages)
                                             └─ MissionDebriefSystem (stats, decisions, report)

Scene (MonoBehaviours, view/controller only)
  GameManager (composition root) ── MissionStateController (MainMenu/Briefing/Playing/EventModal/Debrief)
   ├─ SimulationClock      real time → ticks (pause/×1/×2/×4)
   ├─ CameraController     pan/zoom/rotate, menu auto-orbit
   ├─ MarsTerrain          procedural mesh, craters, rocks, buildability
   ├─ ColonyView           BuildingState → BuildingInstance (procedural model + animation)
   ├─ BuildingPlacementSystem  ghost preview, validity, selection
   ├─ EnvironmentPresenter sun path, fog, storm particles, radiation tint
   ├─ AudioFeedback        procedurally synthesized cues + wind ambience
   └─ UIManager            code-built uGUI panels (HUD, Advisor, BuildMenu, Inspector, EventModal, Debrief, menus, tooltips)
```

## Tick order (one Mars hour)
`Resources.BeginHour → Environment → Production.UpdateEva (construction/EVA) → Power → Production.Operate → Crew → Radiation → Resources.EndHour → TotalHours++ → Debrief.RecordHour → Objectives → Events → Advisor`.
The order is explicit in `ColonySimulation.Tick()`. The simulation never reads `Time`. Randomness comes from one seeded `System.Random`, so a given seed always plays out the same way (tested).

## Communication
- The simulation raises C# events (`BuildingAdded/Removed/Completed`, `HourTicked`, `Notification`, `MissionEnded`, `EventDirector.EventRaised`). Scene systems subscribe through explicit `Bind(sim, …)` calls made by `GameManager`.
- UI panels read simulation state on a throttled refresh (0.15–0.4 s), not every frame, and never change state directly. Player actions go through `ColonySimulation` methods (`Place`, `SetPriority`, `SetMode`, `Repair`, `UpgradeShielding`, `Demolish`) or `GameManager` (`ResolveEvent`, flow).
- Placement rules live in one place: `ColonySimulation.CanPlace` (limits, materials, bounds, overlap, terrain). The scene adds a terrain predicate via `TerrainBuildable`.

## Singletons / static access
- `AudioFeedback.Play` is static, which is justified because any UI element can trigger a cue. `TooltipSystem` is a single shared overlay. There are no other singletons; every scene reference is a serialized field assigned by the builder and checked in `GameManager.ValidateReferences()`.

## Determinism and testing
- `ColonySimulation.RunHours(n, policy)` runs whole missions headlessly, resolving events with a policy function.
- 13 EditMode tests cover the required scenarios (see TEST_REPORT.md).
- `GameManager.DebugAdvance(hours)` (F8 in Editor/dev builds) fast-forwards through the real tick path for QA.

## Content pipeline
- `Mars Colony > Build Main Scene` creates or refreshes: data assets (kept if they already exist, so tuning survives), generated materials (refreshed from code), the soft particle texture, the skybox, the post-process profile, and the scene with all references wired. It also adds the scene to Build Settings and sets the URP shadow distance and player settings.
- `Mars Colony > Reset Balancing Data To Defaults` regenerates `Config/*.asset` from `DefaultContent`.
- `Mars Colony > Validate Data` runs `GameDatabase.Validate()`.

## Rendering & performance notes
- All meshes are flat-shaded and built procedurally. Terrain: 80×80 quads plus about 260 rocks merged into a few meshes. Building meshes are cached and shared.
- URP Lit and Unlit materials only; one directional shadow-casting light; point lights only on habitats and the greenhouse, with no shadows.
- Post-processing: Bloom, ACES tonemapping, color adjustments, vignette.
- No per-frame allocations in the simulation; it runs only on ticks (at most 8 per frame).
