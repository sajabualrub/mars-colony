// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
namespace MarsColony
{
    /// <summary>
    /// Student-friendly science text. "NASA FACT" items are traceable to sources in
    /// SCIENCE_SOURCES.md. "GAME RULE" items are simplified gameplay assumptions.
    /// </summary>
    public static class ScienceContent
    {
        public const string LessonLifeSupport =
            "Life support comes first: every astronaut breathes about 0.82 kg of oxygen per day. Oxygen, water, food and power are linked - losing one quickly threatens the others.";
        public const string LessonDust =
            "Dust storms block sunlight. Solar-powered missions need batteries, power priorities, or other power sources (NASA's Curiosity and Perseverance rovers use nuclear power partly for this reason).";
        public const string LessonRadiation =
            "Space radiation adds up over time. Shielding (regolith, water) and staying inside during solar storms reduce the dose. NASA watches space weather to warn crews.";
        public const string LessonMaintenance =
            "Things break far from home. Spare parts, repair skills and backup systems (redundancy) are part of every real mission plan.";
        public const string LessonGreenhouse =
            "Plants need power for light and heat, water, and time to grow. A greenhouse is an investment: it costs resources now and pays back food later.";
        public const string LessonCommDelay =
            "Radio signals between Earth and Mars take several minutes to many minutes each way, so Mars crews must make urgent decisions themselves.";

        public const string HowToPlay =
            "GOAL\nKeep 4 astronauts alive for 30 sols (Martian days).\n\n" +
            "CONTROLS\n- You are Commander Lena: walk with WASD / arrow keys\n- Zoom: mouse wheel   - Turn camera: Q / E\n" +
            "- Build: choose a structure in the bottom bar; it appears in front of you. Walk to flat ground (green = OK) and press F. R rotates, Esc cancels.\n" +
            "- Stand next to a construction site to build it yourself. Press F near a building to open it, or at the lander door to go in/out.\n" +
            "- In a building's panel you can see what it makes and uses, switch it off, change its power priority or upgrade it.\n" +
            "- Time: Space = pause, 1 / 2 / 3 = speed.   Help: H.   Undo last building: Ctrl+Z.\n\n" +
            "HOW IT WORKS\n- Solar arrays only work in daylight. Batteries store energy for the night.\n" +
            "- When there is not enough power, buildings with the lowest priority switch off first.\n" +
            "- Being outside is EVA: you get more radiation. Go inside the lander during solar storms.\n" +
            "- Emergencies will happen. Read the choices carefully: every choice has a cost.\n" +
            "- The Mission Advisor explains what is happening and asks questions. It will not play for you!";

        public const string Credits =
            "MARS COLONY: MISSION SURVIVAL\nA NASA Space Apps Challenge 2026 project for the challenge \"Build a Junior Astronaut Mission Trainer\".\n\n" +
            "Built with Unity 6 (URP). 3D models and effects are generated procedurally in code; the ground and backgrounds use real NASA images.\n\n" +
            "DATA\nSolar particle events: NASA Space Weather Database Of Notifications, Knowledge, Information (DONKI), archived 2024 events, via api.nasa.gov.\n" +
            "Reference values from NASA life-support, Curiosity RAD, MOXIE and ISS water-recovery publications (see SCIENCE_SOURCES.md).\n" +
            "Real photos: NASA/JPL-Caltech (Perseverance rover and HiRISE camera).\n\n" +
            "This game is an educational simulation. Many numbers are simplified. It is not endorsed by NASA.\n\n" +
            "Development assisted by Claude (Anthropic) via Claude Code and MCP for Unity.";

        public const string FactsVsAssumptions =
            "NASA FACTS USED\n" +
            "- A sol (Mars day) lasts about 24 h 40 min.\n" +
            "- Mars gets roughly 43% of the sunlight Earth gets.\n" +
            "- Curiosity's RAD instrument measured about 0.67 mSv per day of radiation on the Martian surface.\n" +
            "- MOXIE on Perseverance made oxygen from Martian CO2.\n" +
            "- The ISS recovers about 98% of its water.\n" +
            "- Real solar particle events from NASA DONKI drive the radiation storm.\n\n" +
            "GAME SIMPLIFICATIONS\n" +
            "- A sol is split into 24 'Mars hours'. 30 sols last about 12 minutes.\n" +
            "- Building power, outputs, costs and crop times are rounded for gameplay.\n" +
            "- Solar storm doses on Mars are amplified so the choice matters.\n" +
            "- Crew health is a single simplified number.";
    }
}
