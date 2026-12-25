// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    public enum GuideFocus { None, BuildCard, TimeControls, Building }

    public class GuideInfo
    {
        public int Stage;              // 1-based index of the current milestone
        public int StageCount;
        public string Title;
        public string Instruction;
        public string Why;
        public bool Urgent;
        public GuideFocus Focus;
        public BuildingType BuildType;
        public BuildingState FocusBuilding;
        public readonly List<(string label, bool done)> Checklist = new List<(string, bool)>();
    }

    /// <summary>
    /// Rule-based "what should I do now?" guide used by the commander's help button.
    /// Milestones are checked in order; urgent situations (storms, failures, shortages) take priority.
    /// It only reads the simulation and never changes it.
    /// </summary>
    public class MissionGuide
    {
        readonly ColonySimulation sim;
        public MissionGuide(ColonySimulation sim) { this.sim = sim; }

        class Milestone
        {
            public string Title, Instruction, Why;
            public System.Func<bool> Done;
            public GuideFocus Focus;
            public BuildingType Build;
            public System.Func<BuildingState> FocusBuilding;
        }

        BuildingState First(BuildingType t, bool constructed = false)
        {
            foreach (var b in sim.Buildings) if (b.Def.type == t && (!constructed || b.IsConstructed)) return b;
            return null;
        }

        bool EnoughPower()
        {
            float gen = sim.Power.PeakGenerationKw * 7.6f; // daily energy in clear sky
            float need = sim.Power.TotalDemandKw * sim.Config.hoursPerSol;
            return need <= 0.1f || gen >= need * 0.95f;
        }

        bool Protected()
        {
            foreach (var b in sim.Buildings)
                if (b.IsShelter && (b.ShieldingLevel > 0 || b.ShieldingInProgress || b.Def.type == BuildingType.Habitat)) return true;
            return false;
        }

        bool WaterSafe()
        {
            var cfg = sim.Config;
            int remaining = Mathf.Max(0, cfg.missionSols - sim.TotalHours / cfg.hoursPerSol);
            if (First(BuildingType.IceDrill) != null) return true;
            var o2 = First(BuildingType.OxygenGenerator);
            if (o2 != null && o2.ModeIndex == 1) return true;
            if (sim.Resources.RecordedHours < cfg.hoursPerSol) return sim.TotalHours > 0 && sim.Resources.Get(ResourceType.Water) > 200f;
            return sim.Resources.HoursUntilEmpty(ResourceType.Water) / cfg.hoursPerSol >= remaining;
        }

        List<Milestone> Milestones()
        {
            return new List<Milestone>
            {
                new Milestone { Title = L.T("Make oxygen"), Instruction = L.T("Build an OXYGEN GENERATOR near the lander."),
                    Why = L.T("The crew breathes oxygen every hour. The tanks only last about 9 sols."),
                    Done = () => First(BuildingType.OxygenGenerator) != null, Focus = GuideFocus.BuildCard, Build = BuildingType.OxygenGenerator },
                new Milestone { Title = L.T("Finish the oxygen generator"), Instruction = sim.ManualConstruction ? L.T("Walk your astronaut next to the orange construction site and let time run (press >).") : L.T("Let time run (press > or >>). An astronaut walks out and builds it."),
                    Why = L.T("Buildings only grow while astronauts work outside, and time must be running."),
                    Done = () => First(BuildingType.OxygenGenerator, true) != null, Focus = GuideFocus.TimeControls },
                new Milestone { Title = L.T("Power for the night"), Instruction = L.T("Build a BATTERY STORAGE."),
                    Why = L.T("Solar arrays stop at night. Without stored energy the oxygen generator switches off in the dark."),
                    Done = () => First(BuildingType.Battery) != null, Focus = GuideFocus.BuildCard, Build = BuildingType.Battery },
                new Milestone { Title = L.T("Grow food"), Instruction = L.T("Build a GREENHOUSE."),
                    Why = L.T("Food from Earth lasts about 19 sols, and crops need 4 sols before the first harvest."),
                    Done = () => First(BuildingType.Greenhouse) != null, Focus = GuideFocus.BuildCard, Build = BuildingType.Greenhouse },
                new Milestone { Title = L.T("Make enough electricity"), Instruction = L.T("Build another SOLAR ARRAY until you make as much energy as you use."),
                    Why = L.T("Every building uses power. If you use more than you make, systems shut down at night."),
                    Done = EnoughPower, Focus = GuideFocus.BuildCard, Build = BuildingType.SolarArray },
                new Milestone { Title = L.T("Protect the crew from radiation"), Instruction = L.T("Walk to the Landing Module, press F, then ADD SHIELDING. Stay next to it while the work is done."),
                    Why = L.T("A solar radiation storm will come. Thicker walls protect the crew inside."),
                    Done = Protected, Focus = GuideFocus.Building, FocusBuilding = () => First(BuildingType.Lander) },
                new Milestone { Title = L.T("Save water"), Instruction = L.T("Switch the oxygen generator to CO2 mode, or build an ICE DRILL."),
                    Why = L.T("Water is used by the crew, the greenhouse and electrolysis. It must last until the end."),
                    Done = WaterSafe, Focus = GuideFocus.Building, FocusBuilding = () => First(BuildingType.OxygenGenerator) },
                new Milestone { Title = L.T("Keep the colony running"), Instruction = L.T("Speed up time, watch the advisor and react to emergencies until sol 30."),
                    Why = L.T("Your colony can now survive. Every emergency still has a cost - choose carefully."),
                    Done = () => sim.IsOver, Focus = GuideFocus.TimeControls },
            };
        }

        public GuideInfo GetGuide()
        {
            var info = new GuideInfo();
            var list = Milestones();
            info.StageCount = list.Count;
            foreach (var ms in list) info.Checklist.Add((ms.Title, ms.Done()));
            // The current stage is the first milestone that is not done yet.
            int current = list.Count - 1;
            for (int i = 0; i < list.Count; i++) if (!info.Checklist[i].done) { current = i; break; }

            var m = list[current];
            info.Stage = current + 1;
            info.Title = m.Title;
            info.Instruction = m.Instruction;
            info.Why = m.Why;
            info.Focus = m.Focus;
            info.BuildType = m.Build;
            info.FocusBuilding = m.FocusBuilding?.Invoke();

            ApplyUrgent(info);
            return info;
        }

        void ApplyUrgent(GuideInfo info)
        {
            var cfg = sim.Config;
            foreach (var b in sim.Buildings)
            {
                if (b.Faulted && !b.RepairInProgress && b.FaultHoursRemaining < 0)
                {
                    Urgent(info, L.F("{0} is broken", b.Def.LocalName), L.T("Walk to it, press F, then REPAIR. Stay next to it while you fix it."), L.T("A broken building makes nothing until it is repaired."), GuideFocus.Building, b);
                    return;
                }
            }
            if (sim.Radiation.SepActive && !sim.ShelterActive && sim.Production.EvaCrewThisHour > 0)
            {
                Urgent(info, L.T("Radiation storm!"), L.T("You are outside and getting a big dose. Walk to the lander door and press F to go inside."),
                    L.T("Radiation adds up and can never be undone."), GuideFocus.TimeControls, null);
                return;
            }
            float o2Sols = sim.Resources.HoursUntilEmpty(ResourceType.Oxygen) / cfg.hoursPerSol;
            var o2Gen = First(BuildingType.OxygenGenerator, true);
            if (o2Gen != null && o2Sols < 3f && sim.Resources.RecordedHours >= 6)
            {
                Urgent(info, L.T("Oxygen is running out!"), L.T("Click the oxygen generator: is it powered? Set it to CRITICAL priority and add a battery or solar array."),
                    L.T("Without oxygen the crew cannot survive."), GuideFocus.Building, o2Gen);
                return;
            }
            if (sim.Environment.DustStormActive && sim.Power.ShortageThisHour)
            {
                Urgent(info, L.T("Dust storm: not enough power"), L.T("Switch off or lower the priority of the greenhouse and ice drill so life support keeps power."),
                    L.T("Dust blocks the sunlight. Only the most important systems can run."), GuideFocus.Building, First(BuildingType.Greenhouse, true));
            }
        }

        static void Urgent(GuideInfo info, string title, string instruction, string why, GuideFocus focus, BuildingState b)
        {
            info.Urgent = true;
            info.Title = title;
            info.Instruction = instruction;
            info.Why = why;
            info.Focus = focus;
            info.FocusBuilding = b;
        }
    }
}
