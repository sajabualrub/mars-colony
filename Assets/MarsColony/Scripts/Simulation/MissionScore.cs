// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    public enum MissionEnding { None, ThrivingColony, MissionAccomplished, EmergencyEvacuation, ColonyLost }

    /// <summary>
    /// Live "crew survival chance", colony efficiency score, mission phases and the ending.
    /// All values are simple, explainable formulas over the simulation state (game rules).
    /// </summary>
    public class MissionScore
    {
        readonly ColonySimulation sim;
        public float SurvivalChance { get; private set; } = 100f;
        public float MinSurvivalChance { get; private set; } = 100f;
        public readonly List<float> History = new List<float>();
        public int Phase { get; private set; } = 1;
        public string WeakestPoint { get; private set; } = "";

        public MissionScore(ColonySimulation sim) { this.sim = sim; }

        static float SupplyFactor(ColonySimulation s, ResourceType t, float remainingSols)
        {
            float solsLeft = s.Resources.HoursUntilEmpty(t) / s.Config.hoursPerSol;
            if (float.IsInfinity(solsLeft)) return 1f;
            return Mathf.Clamp01(solsLeft / Mathf.Max(1f, Mathf.Min(remainingSols, 8f)));
        }

        /// <summary>Called once per simulated hour.</summary>
        public void Update()
        {
            var cfg = sim.Config;
            float remaining = Mathf.Max(1f, cfg.missionSols - sim.TotalHours / (float)cfg.hoursPerSol);
            float o2 = SupplyFactor(sim, ResourceType.Oxygen, remaining);
            if (sim.Events.LeakActive) o2 *= 0.8f;
            float water = SupplyFactor(sim, ResourceType.Water, remaining);
            float food = SupplyFactor(sim, ResourceType.Food, remaining);
            float supplies = Mathf.Min(o2, Mathf.Min(water, food));
            float health = sim.Crew.Health / 100f;
            float goal = cfg.doseGoalMsv * 0.6f;
            float dose = 1f - Mathf.Clamp01((sim.Radiation.CumulativeDoseMsv - goal) / Mathf.Max(1f, cfg.missionDoseLimitMsv - goal));
            float power = !sim.Crew.LifeSupportOnline ? 0.4f : sim.Power.ShortageThisHour ? 0.8f : 1f;

            float target = 100f * Mathf.Pow(Mathf.Max(0.01f, health), 0.7f) * Mathf.Pow(Mathf.Max(0.01f, supplies), 0.6f) * dose * power;
            target = Mathf.Clamp(target, 1f, 99f);
            SurvivalChance = Mathf.Lerp(SurvivalChance, target, 0.35f);
            MinSurvivalChance = Mathf.Min(MinSurvivalChance, SurvivalChance);
            History.Add(SurvivalChance);

            // What lowers the chance the most (shown to the player).
            float worst = Mathf.Min(Mathf.Min(health, supplies), Mathf.Min(dose, power));
            if (worst >= 0.95f) WeakestPoint = "";
            else if (worst == power) WeakestPoint = L.T("power shortages");
            else if (worst == dose) WeakestPoint = L.T("radiation dose");
            else if (worst == health) WeakestPoint = L.T("crew health");
            else if (supplies == o2) WeakestPoint = L.T("oxygen supply");
            else if (supplies == water) WeakestPoint = L.T("water supply");
            else WeakestPoint = L.T("food supply");

            UpdatePhase();
        }

        void UpdatePhase()
        {
            int next;
            bool coreBuilt = Built(BuildingType.OxygenGenerator) && Built(BuildingType.Battery) && Has(BuildingType.Greenhouse);
            if (sim.TotalHours >= sim.Events.DustStartHour) next = 3;
            else if (coreBuilt || sim.TotalHours >= 6 * sim.Config.hoursPerSol) next = 2;
            else next = 1;
            if (next <= Phase) return;
            Phase = next;
            sim.Notify(Phase == 2
                ? L.T("PHASE 2: MANAGE RESOURCES - keep oxygen, water, food and power in balance and watch the crew's health.")
                : L.T("PHASE 3: CRISIS - the big emergencies are coming. Your decisions now decide if the colony survives."), AdvisorSeverity.Warning);
        }

        bool Built(BuildingType t) { foreach (var b in sim.Buildings) if (b.Def.type == t && b.IsConstructed) return true; return false; }
        bool Has(BuildingType t) { foreach (var b in sim.Buildings) if (b.Def.type == t) return true; return false; }

        public static string PhaseName(int phase) => phase switch
        {
            1 => L.T("PHASE 1: BUILD"),
            2 => L.T("PHASE 2: MANAGE"),
            _ => L.T("PHASE 3: CRISIS")
        };

        /// <summary>Colony efficiency 0-100 with its three parts.</summary>
        public int Efficiency(out int energyScore, out int reliabilityScore, out int selfSufficiency)
        {
            float gen = sim.Power.PeakGenerationKw * 7.6f;
            float need = Mathf.Max(0.1f, sim.Power.TotalDemandKw * sim.Config.hoursPerSol);
            float ratio = gen / need;
            energyScore = Mathf.RoundToInt(ratio < 1f ? ratio * 100f : ratio <= 1.6f ? 100f : Mathf.Max(50f, 100f - (ratio - 1.6f) * 60f));
            var d = sim.Debrief;
            int problemHours = d.PowerShortageHours + d.ShortageHours(ResourceType.Oxygen) * 3 + d.ShortageHours(ResourceType.Water) * 2 + d.ShortageHours(ResourceType.Food) * 2;
            reliabilityScore = Mathf.Clamp(100 - problemHours, 0, 100);
            selfSufficiency = 0;
            foreach (var o in sim.Objectives.Objectives)
                if (o.Id == "oxygen" && o.Completed) selfSufficiency += 50;
                else if (o.Id == "harvest" && o.Completed) selfSufficiency += 50;
            return Mathf.RoundToInt(0.35f * energyScore + 0.4f * reliabilityScore + 0.25f * selfSufficiency);
        }

        public int Efficiency() => Efficiency(out _, out _, out _);

        public MissionEnding Ending
        {
            get
            {
                switch (sim.Outcome)
                {
                    case MissionOutcome.Success:
                        return Efficiency() >= 70 && sim.Radiation.CumulativeDoseMsv < sim.Config.doseGoalMsv ? MissionEnding.ThrivingColony : MissionEnding.MissionAccomplished;
                    case MissionOutcome.FailureRadiation: return MissionEnding.EmergencyEvacuation;
                    case MissionOutcome.FailureOxygen:
                    case MissionOutcome.FailureHealth: return MissionEnding.ColonyLost;
                    default: return MissionEnding.None;
                }
            }
        }

        public static string EndingTitle(MissionEnding e) => e switch
        {
            MissionEnding.ThrivingColony => L.T("ENDING: THRIVING COLONY"),
            MissionEnding.MissionAccomplished => L.T("ENDING: MISSION ACCOMPLISHED"),
            MissionEnding.EmergencyEvacuation => L.T("ENDING: EMERGENCY EVACUATION"),
            MissionEnding.ColonyLost => L.T("ENDING: COLONY LOST"),
            _ => ""
        };

        public static string EndingText(MissionEnding e) => e switch
        {
            MissionEnding.ThrivingColony => L.T("Your colony is efficient, safe and growing its own food and oxygen. The next crew can land here with confidence."),
            MissionEnding.MissionAccomplished => L.T("The crew survived, but the colony struggled. With better planning it could become a permanent base."),
            MissionEnding.EmergencyEvacuation => L.T("The radiation risk became too high. Mission Control ordered the crew to leave Mars early."),
            MissionEnding.ColonyLost => L.T("The colony could not keep the crew alive. Study the debrief to find what went wrong first."),
            _ => ""
        };
    }
}
