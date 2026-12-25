// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    public class AdvisorMessage
    {
        public AdvisorSeverity Severity;
        public string Title;
        public string Text;
        public string Question;
    }

    /// <summary>
    /// Deterministic rule-based mission advisor. It reads the real simulation state, explains
    /// consequences and asks guiding questions. It never changes the simulation itself.
    /// </summary>
    public class MissionAdvisor
    {
        readonly ColonySimulation sim;
        public readonly List<AdvisorMessage> Messages = new List<AdvisorMessage>();

        public MissionAdvisor(ColonySimulation sim) { this.sim = sim; }

        int Count(BuildingType t, bool constructedOnly = false)
        {
            int n = 0;
            foreach (var b in sim.Buildings) if (b.Def.type == t && (!constructedOnly || b.IsConstructed)) n++;
            return n;
        }

        float SolsLeft(ResourceType t) => sim.Resources.HoursUntilEmpty(t) / sim.Config.hoursPerSol;

        void Add(AdvisorSeverity s, string title, string text, string question = null)
            => Messages.Add(new AdvisorMessage { Severity = s, Title = title, Text = text, Question = question });

        public void Evaluate()
        {
            Messages.Clear();
            if (sim.Events.CommsDown)
            {
                Add(AdvisorSeverity.Warning, L.T("NO SIGNAL FROM EARTH"),
                    L.T("Mission Control cannot send advice right now. Watch your gauges and decide on your own."),
                    L.T("Which resource would you check first?"));
                if (sim.Events.LeakActive) Add(AdvisorSeverity.Critical, L.T("Oxygen leak!"), L.T("Oxygen is escaping every hour."), null);
                return;
            }
            if (sim.Events.LeakActive)
                Add(AdvisorSeverity.Critical, L.T("Oxygen leak!"),
                    L.F("The module is losing {0} kg of oxygen every hour until the leak is fixed.", EventDirector.LeakKgPerHour.ToString("0.0")),
                    L.T("Is the patch job being worked on right now?"));
            var res = sim.Resources;
            var cfg = sim.Config;
            var env = sim.Environment;
            int remainingSols = Mathf.Max(0, cfg.missionSols - (sim.TotalHours / cfg.hoursPerSol));

            // --- Oxygen
            float o2Sols = SolsLeft(ResourceType.Oxygen);
            if (Count(BuildingType.OxygenGenerator) == 0)
            {
                float stockSols = res.Get(ResourceType.Oxygen) / Mathf.Max(0.001f, cfg.oxygenKgPerPersonSol * cfg.crewCount);
                Add(stockSols < 4 ? AdvisorSeverity.Critical : AdvisorSeverity.Warning, L.T("Oxygen is not being produced"),
                    L.F("The crew breathes {0:0.0} kg of oxygen per sol. Your tanks hold enough for about {1:0.0} sols.", cfg.oxygenKgPerPersonSol * cfg.crewCount, stockSols),
                    L.T("Which building can turn electricity (and water or Martian air) into oxygen?"));
            }
            else if (o2Sols < remainingSols && o2Sols < 6f)
            {
                Add(o2Sols < 2 ? AdvisorSeverity.Critical : AdvisorSeverity.Warning, L.T("Oxygen is falling"),
                    L.F("At the current rate oxygen runs out in about {0:0.0} sols. Is your oxygen generator getting power every hour, including at night?", o2Sols),
                    L.T("Check the oxygen generator in the inspector. What is its status?"));
            }

            // --- Power
            if (sim.Power.ShortageThisHour)
            {
                var names = new List<string>();
                foreach (var b in sim.Power.ShedThisHour) if (!names.Contains(b.Def.LocalName)) names.Add(b.Def.LocalName);
                Add(AdvisorSeverity.Critical, L.T("Power shortage"),
                    L.F("Not enough electricity: {0} lost power this hour.", string.Join(", ", names)),
                    L.T("Which of these systems keeps the crew alive, and which could wait?"));
            }
            else if (!env.IsDaytime && res.Fraction(ResourceType.Energy) < 0.25f && sim.Power.TotalDemandKw > 0.1f)
            {
                Add(AdvisorSeverity.Warning, L.T("Batteries running low tonight"),
                    L.F("Batteries are at {0:0}% and the sun is down. Night-time systems run only on stored energy.", res.Fraction(ResourceType.Energy) * 100f),
                    L.T("Would more batteries or lower power use help you get through the night?"));
            }
            float dailyGen = sim.Power.PeakGenerationKw * 7.6f * env.DustTransmission; // ~integral of daylight curve (12h * 2/pi)
            float dailyDemand = sim.Power.TotalDemandKw * cfg.hoursPerSol;
            if (dailyDemand > dailyGen * 1.02f && dailyDemand > 1f)
            {
                Add(AdvisorSeverity.Warning, L.T("Using more energy than you make"),
                    L.F("Your buildings need about {0:0} kWh per sol, but your solar arrays can only make about {1:0} kWh in today's light.", dailyDemand, dailyGen),
                    L.T("Should you build another solar array, or switch something off?"));
            }

            // --- Dust storm
            if (env.DustStormActive)
            {
                Add(AdvisorSeverity.Warning, L.T("Dust storm in progress"),
                    L.F("Dusty sky (tau {0:0.0}): solar arrays make only {1:0}% of normal power.", env.OpticalDepth, env.DustTransmission * 100f),
                    L.T("Is the greenhouse worth its power right now, or should life support come first?"));
            }

            // --- Radiation
            if (sim.Radiation.SepActive)
            {
                Add(AdvisorSeverity.Critical, L.T("Radiation storm"),
                    sim.ShelterActive ? L.T("The crew is sheltering inside. Outdoor work is paused until the storm passes.")
                                      : L.F("{0} astronaut(s) are working outside and receiving the full solar particle dose.", sim.Production.EvaCrewThisHour),
                    sim.ShelterActive ? null : L.T("Is finishing this building worth the extra radiation?"));
            }
            if (sim.Radiation.CumulativeDoseMsv > cfg.doseGoalMsv * 0.7f)
            {
                Add(AdvisorSeverity.Warning, L.T("Radiation dose is building up"),
                    L.F("Average crew dose: {0:0.0} mSv (mission budget {1:0} mSv).", sim.Radiation.CumulativeDoseMsv, cfg.missionDoseLimitMsv),
                    L.T("Habitat shielding upgrades reduce dose. Where could you spend materials to protect the crew?"));
            }

            // --- Water
            float waterSols = SolsLeft(ResourceType.Water);
            if (waterSols < remainingSols && waterSols < 8f)
            {
                Add(waterSols < 3 ? AdvisorSeverity.Critical : AdvisorSeverity.Warning, L.T("Water will run out"),
                    L.F("Water lasts about {0:0.0} more sols. The greenhouse and electrolysis both use water.", waterSols),
                    L.T("Could the oxygen generator use Martian CO2 instead of water? Or could an ice drill help?"));
            }

            // --- Food
            float foodStockSols = res.Get(ResourceType.Food) / Mathf.Max(0.001f, cfg.foodKgPerPersonSol * cfg.crewCount);
            if (Count(BuildingType.Greenhouse) == 0 && foodStockSols < remainingSols)
            {
                Add(foodStockSols < 6 ? AdvisorSeverity.Warning : AdvisorSeverity.Tip, L.T("Food supplies are limited"),
                    L.F("Stored food lasts about {0:0.0} sols, but {1} sols remain. Crops need about {2} sols to grow.", foodStockSols, remainingSols, sim.Database.GetBuilding(BuildingType.Greenhouse)?.growthDelayHours / cfg.hoursPerSol),
                    L.T("When should you start a greenhouse so the first harvest comes in time?"));
            }
            else if (res.Get(ResourceType.Food) <= 0.01f)
            {
                Add(AdvisorSeverity.Critical, L.T("No food left"), L.T("The crew is going hungry. Health is dropping."), L.T("Can you get a greenhouse running and powered?"));
            }

            // --- Faults & degraded
            foreach (var b in sim.Buildings)
            {
                if (b.Faulted && !b.RepairInProgress && b.FaultHoursRemaining < 0)
                    Add(AdvisorSeverity.Warning, L.F("{0} is broken", b.Def.LocalName), L.T("Select it and choose Repair in the inspector."), null);
                else if (b.Status == BuildingStatus.MissingInput)
                    Add(AdvisorSeverity.Warning, L.F("{0} is missing inputs", b.Def.LocalName), L.T("It needs a resource that has run out."), L.T("Which resource is it waiting for?"));
            }

            // --- Expansion pace
            int sites = 0;
            foreach (var b in sim.Buildings) if (!b.IsConstructed) sites++;
            if (sim.ManualConstruction && sites > 0 && sim.PlayerWorkTarget == null)
                Add(AdvisorSeverity.Tip, L.T("Construction is waiting for you"),
                    L.T("Walk your astronaut next to the orange construction site. It is only built while you work there."),
                    L.T("Which building do you need most urgently?"));
            else if (!sim.ManualConstruction && sites > cfg.maxSimultaneousEva)
                Add(AdvisorSeverity.Tip, L.T("Too many construction sites"),
                    L.F("Only {0} astronauts can work outside at once. {1} site(s) are waiting.", cfg.maxSimultaneousEva, sites - cfg.maxSimultaneousEva),
                    L.T("Which building do you need most urgently?"));
            if (res.Get(ResourceType.Materials) < 15f && remainingSols > 10)
                Add(AdvisorSeverity.Tip, L.T("Construction materials almost gone"),
                    L.T("Materials cannot be made on Mars in this mission. Spares are also needed for repairs."),
                    L.T("Is it wise to keep some materials in reserve?"));

            if (Messages.Count == 0)
                Add(AdvisorSeverity.Info, L.T("Colony stable"),
                    L.F("All systems are running. Earth signal delay is {0:0.0} minutes one way, so the crew must solve problems on their own.", env.EarthSignalDelayMinutes(sim.Sol)),
                    L.T("What could go wrong next, and how would you prepare?"));

            Messages.Sort((a, b) => b.Severity.CompareTo(a.Severity));
        }
    }
}
