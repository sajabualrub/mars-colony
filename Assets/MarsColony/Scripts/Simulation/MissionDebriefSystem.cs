// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace MarsColony
{
    public class DecisionRecord
    {
        public int Sol;
        public string EventTitle;
        public string Choice;
        public string Consequence;
        public string Lesson;
    }

    public class DebriefReport
    {
        public MissionOutcome Outcome;
        public string Headline;
        public string Summary;
        public int Stars;
        public readonly List<string> Stats = new List<string>();
        public readonly List<string> Shortages = new List<string>();
        public readonly List<DecisionRecord> Decisions = new List<DecisionRecord>();
        public readonly List<string> Lessons = new List<string>();
        public readonly List<string> Suggestions = new List<string>();
        public readonly List<MissionObjective> Objectives = new List<MissionObjective>();
    }

    /// <summary>Records what happened during the mission and builds the end-of-mission debrief.</summary>
    public class MissionDebriefSystem
    {
        readonly ColonySimulation sim;
        readonly int[] shortageHours = new int[ResourceTypes.Count];
        public int PowerShortageHours { get; private set; }
        public int LifeSupportOfflineHours { get; private set; }
        public int CropLosses { get; private set; }
        public int Harvests { get; private set; }
        public int BuildingsBuilt { get; private set; }
        public int ShieldingUpgrades { get; private set; }
        public readonly List<DecisionRecord> Decisions = new List<DecisionRecord>();
        public readonly List<string> Timeline = new List<string>();

        public MissionDebriefSystem(ColonySimulation sim) { this.sim = sim; }

        public void RecordHour()
        {
            var crew = sim.Crew;
            if (crew.OxygenShort) shortageHours[(int)ResourceType.Oxygen]++;
            if (crew.WaterShort) shortageHours[(int)ResourceType.Water]++;
            if (crew.FoodShort) shortageHours[(int)ResourceType.Food]++;
            if (sim.Power.ShortageThisHour) PowerShortageHours++;
            if (!crew.LifeSupportOnline) LifeSupportOfflineHours++;
        }

        public int ShortageHours(ResourceType t) => shortageHours[(int)t];
        public void RecordCropLoss() => CropLosses++;
        public void RecordHarvest() => Harvests++;
        public void RecordBuilt(BuildingState b) { BuildingsBuilt++; Timeline.Add(L.F("Sol {0}: {1} completed", sim.Sol, b.Def.LocalName)); }
        public void RecordShielding() => ShieldingUpgrades++;

        public int TimeoutDecisions { get; private set; }

        public void RecordDecision(MissionEvent e, EventChoice c, int sol, bool timedOut = false)
        {
            if (timedOut) TimeoutDecisions++;
            Decisions.Add(new DecisionRecord { Sol = sol, EventTitle = e.Title, Choice = timedOut ? L.F("{0} (time ran out - no decision was made)", c.Label) : c.Label, Consequence = c.Consequence, Lesson = c.Lesson });
            Timeline.Add(L.F("Sol {0}: {1} -> {2}", sol, e.Title, c.Label));
        }

        public DebriefReport BuildReport()
        {
            var r = new DebriefReport { Outcome = sim.Outcome };
            var cfg = sim.Config;
            var res = sim.Resources;
            bool success = sim.Outcome == MissionOutcome.Success;

            r.Headline = sim.Outcome switch
            {
                MissionOutcome.Success => L.T("MISSION SUCCESS"),
                MissionOutcome.FailureOxygen => L.T("MISSION FAILED - OXYGEN"),
                MissionOutcome.FailureRadiation => L.T("MISSION ABORTED - RADIATION"),
                MissionOutcome.FailureHealth => L.T("MISSION FAILED - CREW HEALTH"),
                _ => L.T("MISSION IN PROGRESS")
            };
            var ending = sim.Score.Ending;
            if (ending != MissionEnding.None) r.Headline = MissionScore.EndingTitle(ending);
            r.Summary = sim.OutcomeReason + (ending != MissionEnding.None ? "\n" + MissionScore.EndingText(ending) : "");
            r.Stars = success ? 1 + sim.Objectives.CompletedSecondary : 0;
            r.Objectives.AddRange(sim.Objectives.Objectives);

            int sols = Mathf.Min(cfg.missionSols, sim.TotalHours / cfg.hoursPerSol);
            r.Stats.Add(L.F("Sols survived: {0} of {1}", sols, cfg.missionSols));
            int eff = sim.Score.Efficiency(out int effEnergy, out int effReliable, out int effSelf);
            r.Stats.Add(L.F("Colony efficiency: {0}/100 (energy balance {1}, reliability {2}, self-sufficiency {3})", eff, effEnergy, effReliable, effSelf));
            r.Stats.Add(L.F("Crew survival chance: final {0}%, lowest {1}%", sim.Score.SurvivalChance.ToString("0"), sim.Score.MinSurvivalChance.ToString("0")));
            r.Stats.Add(L.F("Mission phase reached: {0}", MissionScore.PhaseName(sim.Score.Phase)));
            r.Stats.Add(L.F("Final crew health: {0:0}% (lowest {1:0}%)", sim.Crew.Health, sim.Crew.MinHealth));
            r.Stats.Add(L.F("Average crew radiation dose: {0:0.0} mSv (of which {1:0.0} mSv during the solar storm)", sim.Radiation.CumulativeDoseMsv, sim.Radiation.DoseDuringSepMsv));
            r.Stats.Add(L.F("Structures built: {0}   Shielding upgrades: {1}   Harvests: {2}", BuildingsBuilt, ShieldingUpgrades, Harvests));
            r.Stats.Add(L.F("Hours with power shortages: {0}", PowerShortageHours));
            r.Stats.Add(L.F("Lowest oxygen reserve: {0:0.0} kg   Lowest water: {1:0} kg   Lowest food: {2:0} kg", res.MinRecorded(ResourceType.Oxygen), res.MinRecorded(ResourceType.Water), res.MinRecorded(ResourceType.Food)));

            if (ShortageHours(ResourceType.Oxygen) > 0) r.Shortages.Add(L.F("Oxygen ran out for {0} hour(s).", ShortageHours(ResourceType.Oxygen)));
            if (ShortageHours(ResourceType.Water) > 0) r.Shortages.Add(L.F("Water ran out for {0} hour(s).", ShortageHours(ResourceType.Water)));
            if (ShortageHours(ResourceType.Food) > 0) r.Shortages.Add(L.F("Food ran out for {0} hour(s).", ShortageHours(ResourceType.Food)));
            if (PowerShortageHours > 0) r.Shortages.Add(L.F("Systems were shut down by power shortages for {0} hour(s).", PowerShortageHours));
            if (LifeSupportOfflineHours > 0) r.Shortages.Add(L.F("The habitat itself lost power for {0} hour(s).", LifeSupportOfflineHours));
            if (CropLosses > 0) r.Shortages.Add(L.F("Crops died {0} time(s) after losing power or water.", CropLosses));
            if (r.Shortages.Count == 0) r.Shortages.Add(L.T("No resource ran out. Excellent planning!"));

            r.Decisions.AddRange(Decisions);

            // Lessons: one per experienced situation, tied to actual events.
            r.Lessons.Add(L.T(ScienceContent.LessonLifeSupport));
            if (sim.Events.DustStormOccurred) r.Lessons.Add(L.T(ScienceContent.LessonDust));
            if (sim.Events.RadiationStormOccurred) r.Lessons.Add(L.T(ScienceContent.LessonRadiation));
            if (sim.Events.FailureOccurred) r.Lessons.Add(L.T(ScienceContent.LessonMaintenance));
            if (sim.Events.LeakOccurred) r.Lessons.Add(L.T("A habitat is a sealed bubble of air. Leaks must be found and fixed fast, and shielding also protects the hull."));
            if (sim.Events.CommsFailureOccurred) r.Lessons.Add(L.T("Communication with Earth can fail or be delayed. Crews must be trained to decide on their own."));
            if (TimeoutDecisions > 0) r.Lessons.Add(L.F("You ran out of time on {0} emergency decision(s). In a real crisis, waiting is also a decision - and often the worst one.", TimeoutDecisions));
            if (Harvests > 0 || CropLosses > 0) r.Lessons.Add(L.T(ScienceContent.LessonGreenhouse));
            r.Lessons.Add(L.T(ScienceContent.LessonCommDelay));

            // Suggestions from the actual shortages.
            if (ShortageHours(ResourceType.Oxygen) > 0 || sim.Outcome == MissionOutcome.FailureOxygen)
                r.Suggestions.Add(L.T("Build an oxygen generator early and give it Critical power priority so it runs at night on battery power."));
            if (PowerShortageHours > 0)
                r.Suggestions.Add(L.T("Add batteries to store daytime solar energy for the night, and lower the priority of non-essential systems."));
            if (ShortageHours(ResourceType.Water) > 0)
                r.Suggestions.Add(L.T("Switch the oxygen generator to CO2 (MOXIE-style) mode to save water, or build an ice drill."));
            if (ShortageHours(ResourceType.Food) > 0 || Harvests == 0)
                r.Suggestions.Add(L.T("Start a greenhouse in the first few sols: crops need several sols before the first harvest."));
            if (sim.Radiation.CumulativeDoseMsv > cfg.doseGoalMsv)
                r.Suggestions.Add(L.T("Upgrade habitat shielding before the solar storm and shelter the crew when it arrives."));
            if (CropLosses > 0)
                r.Suggestions.Add(L.T("Crops die if they go a whole sol without power or water. Protect the greenhouse during long shortages."));
            if (r.Suggestions.Count == 0)
                r.Suggestions.Add(L.T("Try again with a different strategy: fewer buildings, more shielding, or an earlier greenhouse. Events change each run."));
            return r;
        }

        public string BuildPlainText()
        {
            var r = BuildReport();
            var sb = new StringBuilder();
            sb.AppendLine(r.Headline).AppendLine(r.Summary);
            foreach (var s in r.Stats) sb.AppendLine(s);
            foreach (var s in r.Shortages) sb.AppendLine(s);
            foreach (var d in r.Decisions) sb.AppendLine(L.F("Sol {0}: {1} -> {2}", d.Sol, d.EventTitle, d.Choice));
            return sb.ToString();
        }
    }
}
