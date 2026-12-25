# Game Design — Mars Colony: Mission Survival

## Audience note
The official 2026 challenge targets **ages 7–12** (with older siblings, parents and classrooms as a secondary audience). The original project brief said 12–18. The design aims at the official range: plain language, at most three advisor messages at a time, a short session, and science terms explained in context (sol, radiation dose, optical depth, EVA). Older players get extra depth from the inspector numbers and the power priorities.

## Onboarding
A 10-step interactive tutorial starts with the first mission (toggle on the briefing screen). Each step highlights one UI element and waits for the real action: build an oxygen generator, start the clock, build a battery, build a greenhouse, open a building's inspector. Then it explains power priority, the advisor and emergencies. Time is paused until the player starts the clock.

## Crew, guide and undo
- **Crew view**: the simulation reports where each astronaut on EVA works every hour (`ProductionSystem.EvaTargetsThisHour`). `CrewView` walks an astronaut there (A* on the build grid around buildings and rocks), plays a building animation, then lets them wander. Everyone goes inside at night and during solar storms. The view is purely visual; the rules stay in the simulation.
- **Mission guide** (`MissionGuide`): 8 ordered milestones (oxygen → finish it → night power → food → enough solar → radiation shielding → save water → keep running). Broken buildings, radiation storms with crew outside, low oxygen and dust-storm shortages override with urgent advice. The game pauses while the guide is open.
- **Undo**: the last player-placed building can be removed. The refund is 100% if unfinished and 50% if finished (the same rule as Demolish), so undo cannot be exploited for free materials.

## Languages
English (default) and Arabic. All UI, events, advisor messages and the debrief are translated. Arabic text is shaped and laid out right to left.

## Core loop
Inspect resources → place structures → set power priorities and modes → let time run → respond to emergencies → read the consequences (advisor, HUD rates, notifications) → reach the outcome → debrief → replay with a new strategy.

## Session
- 30 sols. One sol = 24 "Mars hours" = 24 real seconds at ×1 (speeds ×2 and ×4). A full run takes about 6–12 minutes.
- Starts at 07:00 on sol 1. Daylight runs 06:00–18:00.
- Start state: Landing Module (crew habitat + life support, 20 kWh battery), 2 Solar Arrays, 30 kg O₂, 300 kg water, 140 kg food, 170 construction materials.

## Resources (units per sol unless noted)
| Resource | Start | Crew use | Notes |
|---|---|---|---|
| Oxygen (kg) | 30 | 4 × 0.82 = 3.28 | Without a generator it lasts about 9 sols |
| Water (kg) | 300 | 4 × 1.0 net | Also used by electrolysis, the greenhouse and the water wall |
| Food (kg) | 140 | 4 × 1.8 = 7.2 | Lasts about 19 sols; greenhouses fill the gap |
| Battery energy (kWh) | 20 | n/a | Capacity grows with Battery Storage |
| Materials (units) | 170 | n/a | Not renewable; needed for construction, shielding and repairs |
| Radiation dose (mSv) | 0 | about 0.67 outside (GCR) | Goal under 50 mSv; mission aborts at 100 mSv (game rule) |

## Structures
| Structure | Cost | Build (EVA h) | Power | Effect |
|---|---|---|---|---|
| Landing Module (start) | n/a | n/a | 1.5 kW Critical | Life support; GCR ×0.85, SEP ×0.5; 2 shielding upgrades |
| Shielded Habitat | 35 | 12 | 0.6 kW | GCR ×0.75, SEP ×0.3; +40 O₂ / +100 water storage; 3 upgrades |
| Solar Array | 12 | 4 | — | 5 kW peak, daylight only; dust in the sky and on the panels reduces output |
| Battery Storage | 18 | 4 | — | +40 kWh |
| Oxygen Generator | 30 | 8 | 1.6 kW (electrolysis) / 3.0 kW (CO₂) | +4.3 / +3.8 kg O₂ per sol; electrolysis uses 4.8 kg water per sol |
| Greenhouse | 30 | 10 | 1.8 kW | Uses 2.9 kg water per sol; food +4.8 kg per sol after 4 sols of growth; crops die after 24 h idle |
| Ice Drill (optional) | 25 | 8 | 2.0 kW | +8.4 kg water per sol |

Shielding upgrade: 20 materials plus 6 EVA hours. Halves SEP transmission and cuts GCR by 12%.

## Systems
- **Power grid:** each hour, solar generation plus stored energy is given out by priority (Critical → High → Normal → Low; habitats first within a tier). Systems that don't fit are shed. A battery-management rule keeps 12 hours of habitat demand in reserve: other systems cannot draw the battery below it.
- **Construction / EVA:** at most 2 astronauts can work outside at once. Construction and repairs need EVA, and EVA means full outdoor radiation. Sheltering pauses all EVA.
- **Crew health:** one simplified 0–100 value. It loses 9/h without O₂, 1.4/h without water, 0.7/h without food and 2.5/h when the habitat has no power. It recovers 0.25/h when everything is fine.
- **Radiation:** average crew dose = inside dose × crew inside + outside dose × crew on EVA. Inside dose uses the best shelter's GCR/SEP transmission.

## The required trade-offs (implemented, and tested in `Tests/SimulationScenarioTests.cs`)
- **A. Greenhouse vs water and power:** it uses 1.8 kW and 2.9 kg of water per sol right away, and only pays back food after 4 sols (test `Scenario_GreenhouseTradeOff…`).
- **B. Dust storm:** optical depth up to tau 3.5–5.5 cuts solar to about 22–41%. Power is shed by priority, and the event choices are: life support first, clean panels (dose and crew time), or keep settings (test `Scenario_PowerShortageDuringDustStorm…`).
- **C. Shielding vs materials:** each upgrade costs 20 of the limited materials and 6 EVA hours of outdoor dose now, to cut storm dose later (test `Scenario_RadiationEvent_ShelteringReducesDose`).
- **D. Expanding too fast:** every building adds a permanent power, water or EVA load and uses non-renewable materials. The advisor flags "using more energy than you make" and "too many construction sites". In a passive build without batteries the oxygen generator gets shed every night and the mission fails (balance sweep below).
- **Extra:** water electrolysis (less power, uses water) vs MOXIE-style CO₂ splitting (no water, almost twice the power).

## Emergencies (randomized timing per seed)
| Event | When | Choices (each has a cost) |
|---|---|---|
| Dust storm (1 sol forecast warning) | sol 6–9, lasts 4–6 sols | Life support first / Clean panels (2 crew × 4 h EVA) / Keep settings |
| Solar particle event (real DONKI record) | sol 13–17, 3 h warning, lasts 18–30 h | Shelter (EVA paused) / Shelter + water wall (−60 kg water, SEP ×0.5) / Keep working |
| Equipment failure | sol 20–24 (1 sol earlier for each sol the colony has 8+ buildings) | Repair (15 materials + 3 h EVA) / Take parts from another structure (offline 4 sols) / Run at 50% |
| Oxygen leak (if there is no shielded habitat yet) | sol 3–5 | Patch from outside (10 materials + 2 h EVA, leak continues until done) / Seal the section (−8 kg O₂, health −8) / Ignore (leaks ~10 kg over 20 h) |
| Communications failure (otherwise) | sol 3–5 | Repair antenna (10 materials + 3 h EVA) / Backup transmitter (12 kWh per sol for 3 sols) / No contact with Earth for 3 sols (advisor silent) |

Every emergency has a **25-second decision timer**. If it runs out, the crew takes the default (usually worst) choice, and the debrief explains that waiting is also a decision.

## Phases, survival chance, efficiency and endings
- **Phases:** 1 BUILD (start) → 2 MANAGE (oxygen generator + battery built and a greenhouse placed, or sol 6) → 3 CRISIS (when the dust storm starts).
- **Crew survival chance** (game estimate, smoothed every hour): 100 × health^0.7 × supplies^0.6 × dose factor × power factor, where supplies = the smallest of sols of O₂/water/food left compared with the sols remaining (up to 8). The HUD shows the biggest risk.
- **Efficiency (0–100):** 35% energy balance (daily solar vs demand), 40% reliability (fewer shortage hours), 25% self-sufficiency (own oxygen + first harvest).
- **Endings:** Thriving Colony (success, efficiency ≥ 70 and dose under the goal), Mission Accomplished (other successes), Emergency Evacuation (radiation limit), Colony Lost (crew health reached 0).
- **Dashboard (Tab):** key numbers and a line chart of resources and survival chance over the whole mission.

## Objectives and rating
Primary: survive 30 sols. Bonus: make your own oxygen (one full sol of O₂ production ≥ crew use), first harvest, dose < 50 mSv, crew health never < 50%. Rating = 1 + bonus goals completed (max 5).
Failure: crew health reaches 0 (cause reported), or average dose reaches 100 mSv.

## Balance verification (headless, 20 seeds each, after rebalance)
| Strategy | Wins | Avg sols | Avg dose |
|---|---|---|---|
| Thoughtful (O₂ gen, greenhouse, 3 extra solar, 2 batteries, 1 shielding upgrade, careful choices) | 20/20 | 30.0 | 22.7 mSv |
| Passive (O₂ gen, greenhouse, 1 solar, no batteries, always the risky choice) | 0/20 | 15.0 | 14.2 mSv |
| Neglect (build nothing) | 0/20 | 9.3 | 5.3 mSv |

## Educational design
- The advisor asks questions ("Which building can turn electricity into oxygen?") rather than giving orders.
- Tooltips on every resource, building, priority button and action.
- The emergency modal separates a **NASA SCIENCE** box (verified fact) from a **REAL NASA DATA** box (the DONKI record, labeled "archived, not live").
- The debrief ties each decision to a lesson, and the suggestions are based on the shortages that actually happened.
