# Submission Text (copy into the Space Apps project page)

> Replace the bracketed items. All content must be in English. Deadline: **Sunday, November 15, 2026, 11:59 p.m.** (your Local Event's time zone).

## Project Name
Mars Colony: Mission Survival

## High-Level Project Summary
Mars Colony: Mission Survival is a 3D game where students command a four-person outpost on Mars for 30 sols. They build solar arrays, batteries, an oxygen generator, a greenhouse and shielded habitats, then choose which systems get power when there isn't enough. Timed emergencies (an oxygen leak or communications failure, a dust storm, a solar radiation storm based on a real event from NASA's DONKI database, and an equipment failure) force real engineering trade-offs: greenhouse food costs water and power, a storm forces life support ahead of crops, shielding costs scarce materials, and building too fast drains everything. A live crew survival chance, a colony efficiency score, three mission phases (build, manage, crisis), a data dashboard and four different endings show the result of every choice. A rule-based Mission Advisor asks guiding questions, and a debrief explains every decision and the science behind it.

## Link to Project Demo
[YouTube/Drive link to the ≤30 s video or the ≤7-slide deck. Must be public, with no login.]

## Link to Final Project
[GitHub repository or Drive folder with the source and the Windows build zip. Must be public.]

## Detailed Project Description
**What it does.** The player starts with a landing module, two solar arrays and limited supplies, and has to keep four astronauts alive for 30 Martian days (about 12 minutes of play). Oxygen, water, food, battery energy, construction materials and radiation dose are simulated every "Mars hour". Solar arrays only work in daylight and lose power in dust. Batteries carry the colony through the night. When power runs short, systems shut down by the priority the player chose. Construction needs astronauts outside (EVA), which raises their radiation dose.

**You are the commander.** The player walks Commander Lena around the colony (WASD), places each building in front of her, and builds or repairs it by standing next to it. Being outside counts as EVA radiation dose, so going inside the lander during a solar storm is a real decision.

**Crises under time pressure.** Every emergency gives the player 25 seconds to choose. The early crisis depends on how they built: an unshielded colony gets an oxygen leak, otherwise the antenna fails and Mission Control goes silent. A colony that grows too fast gets its equipment failure sooner. A live "crew survival chance" (a simple game estimate from health, supplies, power and radiation) and a dashboard with charts show how each decision changes the colony, and the mission ends in one of four endings: Thriving Colony, Mission Accomplished, Emergency Evacuation or Colony Lost.

**Designed for young players.** An interactive tutorial walks new players through their first buildings, and the rest of the crew wanders the colony. A "?" button above the commander explains which mission stage you are in and what to do next, and an Undo button removes mistakes. The game is fully playable in English and Arabic. The menu backgrounds are real Perseverance rover photos, and the ground is textured with a real HiRISE orbital image of Mars.

**How it works.** It is built in Unity 6 (C#, URP). A deterministic simulation core is separate from the visuals and is tested by 13 automated scenarios (successful mission, oxygen shortage, power shortage during a dust storm, radiation sheltering, the greenhouse trade-off, equipment failure, deterministic replay, no resource underflow). All balancing values are editable ScriptableObjects. Every 3D model, the terrain, the effects and the sounds are generated in code, so the project uses no third-party assets.

**NASA data.** Each mission's radiation storm uses one of 27 real 2024 solar energetic particle events from NASA's DONKI database (api.nasa.gov). The game shows the event ID, the detecting instrument and the date, and labels it as archived data detected near Earth. Reference values come from NASA sources: Curiosity RAD surface dose (0.67 mSv/day), MOXIE oxygen production, ISS 98% water recovery, Opportunity's 2018 dust storm (tau 10.8), NASA-STD-3001 radiation limits, plus the CSA's Earth–Mars signal delay.

**Benefits.** Students experience trade-offs instead of memorizing facts. Each event changes from run to run, so failing is a way to learn and try a new strategy. An in-game "facts vs game rules" screen makes the science easy to check.

**Tools.** Unity 6000.3, C#, URP, Input System, NUnit (Unity Test Framework), NASA DONKI API, Claude Code with MCP for Unity (AI assistance, see disclosure).

## Use of Super Intelligence (SI)
Yes. Claude (Anthropic), used through Claude Code with the MCP for Unity editor plugin, generated the C# code, the editor automation, the tests and the documentation, and helped look up and check NASA sources. The team wrote the game concept and requirements. Every source file has an AI-assistance metadata header, and the curated data file records that its curation script was AI-written. No AI image, video or audio generation was used; all visuals and sounds are procedural. The in-game Mission Advisor is rule-based, not AI. Details: AI_USAGE_DISCLOSURE.md.

## NASA Data
- NASA DONKI: Solar Energetic Particle (SEP) records for 2024 via https://api.nasa.gov/DONKI/SEP (27 curated events; https://kauai.ccmc.gsfc.nasa.gov/DONKI/)
- Curiosity RAD surface radiation results (Hassler et al. 2014, via SwRI/NASA)
- NASA MOXIE results (Perseverance, 2023)
- NASA ISS ECLSS 98% water recovery milestone (2023)
- NASA JPL Opportunity 2018 dust storm reports
- NASA-STD-3001 radiation protection technical brief (OCHMO)
- NASA Veggie (ISS) and SWIM subsurface ice mapping (JPL)

## Space Agency Partner Data and Other References
- Canadian Space Agency, Mars page (Earth–Mars communication delay)
- ESA, Facts about Mars (orbital distance, atmosphere composition)
- Unity 6 engine and packages; MCP for Unity (CoplayDev)
- No copyrighted third-party art, audio or code assets.
