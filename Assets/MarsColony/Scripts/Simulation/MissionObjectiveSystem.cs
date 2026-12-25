// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;

namespace MarsColony
{
    public class MissionObjective
    {
        public string Id;
        public string Title;
        public string Description;
        public bool Primary;
        public bool Completed;
        public bool Failed;
        public string Progress = "";
    }

    /// <summary>Tracks mission goals and decides success/failure.</summary>
    public class MissionObjectiveSystem
    {
        readonly ColonySimulation sim;
        public readonly List<MissionObjective> Objectives = new List<MissionObjective>();
        readonly MissionObjective survive, oxygen, harvest, dose, health;

        public MissionObjectiveSystem(ColonySimulation sim)
        {
            this.sim = sim;
            var c = sim.Config;
            survive = Add("survive", L.F("Survive {0} sols", c.missionSols), L.F("Keep all {0} astronauts alive until the end of sol {1}.", c.crewCount, c.missionSols), true);
            oxygen = Add("oxygen", L.T("Make your own oxygen"), L.T("Produce at least as much oxygen as the crew breathes over a full sol."), false);
            harvest = Add("harvest", L.T("Grow food on Mars"), L.T("Bring a greenhouse to its first harvest."), false);
            dose = Add("dose", L.F("Keep radiation under {0:0} mSv", c.doseGoalMsv), L.F("Finish with an average crew dose below {0:0} mSv.", c.doseGoalMsv), false);
            health = Add("health", L.T("Healthy crew"), L.T("Never let crew health drop below 50%."), false);
        }

        MissionObjective Add(string id, string title, string desc, bool primary)
        {
            var o = new MissionObjective { Id = id, Title = title, Description = desc, Primary = primary };
            Objectives.Add(o);
            return o;
        }

        public int CompletedSecondary
        {
            get { int n = 0; foreach (var o in Objectives) if (!o.Primary && o.Completed) n++; return n; }
        }

        public int SecondaryCount
        {
            get { int n = 0; foreach (var o in Objectives) if (!o.Primary) n++; return n; }
        }

        public void Evaluate()
        {
            var c = sim.Config;
            var res = sim.Resources;
            int solsDone = sim.TotalHours / c.hoursPerSol;
            survive.Progress = L.F("Sol {0} / {1}", System.Math.Min(sim.Sol, c.missionSols), c.missionSols);

            if (!oxygen.Completed && res.RecordedHours >= c.hoursPerSol)
            {
                float produced = res.ProducedLastSol(ResourceType.Oxygen);
                oxygen.Progress = L.F("{0:0.0} / {1:0.0} kg per sol", produced, c.oxygenKgPerPersonSol * c.crewCount);
                if (produced >= c.oxygenKgPerPersonSol * c.crewCount) oxygen.Completed = true;
            }
            if (!harvest.Completed)
            {
                foreach (var b in sim.Buildings)
                    if (b.Def.growthDelayHours > 0 && b.Harvests > 0) { harvest.Completed = true; break; }
                harvest.Progress = harvest.Completed ? L.T("Harvested") : L.T("No harvest yet");
            }

            float d = sim.Radiation.CumulativeDoseMsv;
            dose.Progress = $"{d:0.0} / {c.doseGoalMsv:0} mSv";
            dose.Failed = d >= c.doseGoalMsv;
            health.Progress = L.F("Lowest: {0:0}%", sim.Crew.MinHealth);
            health.Failed = sim.Crew.MinHealth < 50f;

            if (sim.Outcome != MissionOutcome.InProgress) return;

            if (sim.Crew.Health <= 0f)
            {
                sim.EndMission(sim.Crew.OxygenShort ? MissionOutcome.FailureOxygen : MissionOutcome.FailureHealth,
                    L.F("The crew could not survive because {0}.", sim.Crew.LastDamageCause));
                return;
            }
            if (d >= c.missionDoseLimitMsv)
            {
                sim.EndMission(MissionOutcome.FailureRadiation,
                    L.F("Average crew radiation dose reached {0:0} mSv, the mission safety budget. Mission control ordered an emergency return.", d));
                return;
            }
            if (solsDone >= c.missionSols)
            {
                survive.Completed = true;
                dose.Completed = !dose.Failed;
                health.Completed = !health.Failed;
                sim.EndMission(MissionOutcome.Success, L.F("All {0} astronauts survived {1} sols on Mars.", c.crewCount, c.missionSols));
            }
        }
    }
}
