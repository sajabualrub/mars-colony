// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    public class EventChoice
    {
        public string Label;
        public string Description;
        public string CostText;
        public string Consequence;
        public string Lesson;
        public Func<ColonySimulation, bool> IsAvailable;
        public string UnavailableReason;
        public Action<ColonySimulation> Apply;

        public bool Available(ColonySimulation sim) => IsAvailable == null || IsAvailable(sim);
    }

    public class MissionEvent
    {
        public string Id;
        public string Title;
        public string Body;
        public string ScienceFact;
        public string DataAttribution;
        public AdvisorSeverity Severity = AdvisorSeverity.Warning;
        public int Sol;
        public readonly List<EventChoice> Choices = new List<EventChoice>();
        /// <summary>Real seconds the player has to decide (0 = unlimited).</summary>
        public float DecisionSeconds = 25f;
        /// <summary>Choice applied if time runs out (-1 = the last choice, usually "do nothing").</summary>
        public int TimeoutChoice = -1;
    }

    /// <summary>
    /// Schedules and runs the three mission emergencies. Timing and severity vary per seed
    /// for replayability. Each emergency pauses the game and offers choices with real costs.
    /// </summary>
    public partial class EventDirector
    {
        readonly ColonySimulation sim;
        readonly MissionConfig cfg;
        readonly SolarEventCatalogData catalog;

        public int DustStartHour { get; private set; }
        public int DustDurationHours { get; private set; }
        public float DustPeakTau { get; private set; }
        public int RadiationWarningHour { get; private set; }
        public int RadiationStartHour => RadiationWarningHour + cfg.radiationWarningHours;
        public int RadiationDurationHours { get; private set; }
        public SolarEventRecord SolarEvent { get; private set; }
        public int FailureHour { get; private set; }
        public BuildingState FailureTarget { get; private set; }

        public MissionEvent Pending { get; private set; }
        public event Action<MissionEvent> EventRaised;
        public bool EventsEnabled = true;

        bool shelterFromStorm;
        int failurePostpones;
        public bool DustStormOccurred { get; private set; }
        public bool RadiationStormOccurred { get; private set; }
        public bool FailureOccurred { get; private set; }

        public EventDirector(ColonySimulation sim, SolarEventCatalogData catalog)
        {
            this.sim = sim;
            cfg = sim.Config;
            this.catalog = catalog;
            var rng = sim.Rng;
            int hps = cfg.hoursPerSol;

            DustStartHour = (RangeInclusive(rng, cfg.dustStormStartSolRange) - 1) * hps + rng.Next(8, 14);
            DustDurationHours = RangeInclusive(rng, cfg.dustStormDurationSols) * hps;
            DustPeakTau = Mathf.Lerp(cfg.dustStormPeakTau.x, cfg.dustStormPeakTau.y, (float)rng.NextDouble());

            RadiationWarningHour = (RangeInclusive(rng, cfg.radiationStormSolRange) - 1) * hps + rng.Next(2, 20);
            RadiationDurationHours = RangeInclusive(rng, cfg.radiationStormDurationHours);
            SolarEvent = PickSolarEvent(rng);

            FailureHour = (RangeInclusive(rng, cfg.failureSolRange) - 1) * hps + rng.Next(3, 20);
            MinorCrisisHour = rng.Next(3, 6) * hps + rng.Next(2, 18);
        }

        static int RangeInclusive(System.Random rng, Vector2Int r) => rng.Next(Mathf.Min(r.x, r.y), Mathf.Max(r.x, r.y) + 1);

        SolarEventRecord PickSolarEvent(System.Random rng)
        {
            var list = catalog.events;
            // Prefer the stronger real events so the emergency is meaningful, but keep variety.
            var strong = list.FindAll(e => e.severity >= 1);
            var pool = strong.Count > 0 && rng.NextDouble() < 0.8 ? strong : list;
            return pool[rng.Next(pool.Count)];
        }

        public float SepPeakRate => SolarEvent.severity switch
        {
            2 => cfg.sepDoseRatePerHour.z,
            1 => cfg.sepDoseRatePerHour.y,
            _ => cfg.sepDoseRatePerHour.x
        };

        public void Tick()
        {
            int h = sim.TotalHours;
            UpdateDustStorm(h);
            UpdateRadiation(h);
            UpdateMinorCrises(h);
            if (!EventsEnabled || Pending != null) return;
            AdaptFailureTiming(h);
            if (h == MinorCrisisHour) { Raise(CreateMinorCrisis()); return; }

            if (h == DustStartHour - cfg.hoursPerSol)
                sim.Notify(L.T("Orbiter weather report: a regional dust storm is forming and should reach the colony in about one sol. Solar power will drop."), AdvisorSeverity.Warning);

            if (h == DustStartHour) Raise(CreateDustStormEvent());
            else if (h == RadiationWarningHour) Raise(CreateRadiationEvent());
            else if (h == FailureHour)
            {
                FailureTarget = PickFailureTarget();
                if (FailureTarget != null) Raise(CreateFailureEvent(FailureTarget));
                else if (failurePostpones++ < 3) FailureHour += cfg.hoursPerSol;
            }
        }

        void UpdateDustStorm(int h)
        {
            int t = h - DustStartHour;
            if (t >= 0 && t < DustDurationHours)
            {
                float p = (float)t / DustDurationHours;
                float shape = p < 0.2f ? 0.25f + 0.75f * p / 0.2f : (p < 0.55f ? 1f : 1f - (p - 0.55f) / 0.45f);
                sim.Environment.StormOpticalDepth = Mathf.Lerp(cfg.clearSkyOpticalDepth, DustPeakTau, Mathf.Clamp01(shape));
                sim.Environment.Tick(sim.HourOfSol); // keep advisor/HUD in sync with the new sky
            }
            else if (t == DustDurationHours)
            {
                sim.Environment.StormOpticalDepth = -1f;
                sim.Environment.Tick(sim.HourOfSol);
                sim.Notify(L.T("The dust storm has cleared. Solar arrays are back to normal sunlight, but dust on the panels still reduces output. Consider cleaning them."), AdvisorSeverity.Info);
            }
        }

        void UpdateRadiation(int h)
        {
            int t = h - RadiationStartHour;
            if (t >= 0 && t < RadiationDurationHours)
            {
                float profile = t < 2 ? (t + 1) / 3f : Mathf.Exp(-(t - 2) / (RadiationDurationHours * 0.45f));
                sim.Radiation.SepDoseRatePerHour = SepPeakRate * profile;
                if (t == 0)
                {
                    RadiationStormOccurred = true;
                    sim.Notify(L.T("Solar particles are hitting Mars now. Radiation outside the habitat is far above normal."), AdvisorSeverity.Critical);
                }
            }
            else if (t == RadiationDurationHours)
            {
                sim.Radiation.SepDoseRatePerHour = 0f;
                sim.Radiation.SepShieldMultiplier = 1f;
                if (shelterFromStorm)
                {
                    shelterFromStorm = false;
                    sim.ShelterActive = false;
                }
                sim.Notify(L.T("The solar particle event is over. It is safe to resume outdoor work (EVA)."), AdvisorSeverity.Info);
            }
        }

        BuildingState PickFailureTarget()
        {
            BuildingType[] preference = { BuildingType.OxygenGenerator, BuildingType.Battery, BuildingType.SolarArray, BuildingType.Greenhouse };
            foreach (var type in preference)
                foreach (var b in sim.Buildings)
                    if (b.Def.type == type && b.IsConstructed && !b.Faulted) return b;
            return null;
        }

        void Raise(MissionEvent e)
        {
            e.Sol = sim.Sol;
            Pending = e;
            sim.Notify(e.Title, e.Severity);
            EventRaised?.Invoke(e);
        }

        public bool Resolve(int choiceIndex) => Resolve(choiceIndex, false);

        /// <summary>Applies a choice. timedOut = the player ran out of decision time.</summary>
        public bool Resolve(int choiceIndex, bool timedOut)
        {
            if (Pending == null || choiceIndex < 0 || choiceIndex >= Pending.Choices.Count) return false;
            var c = Pending.Choices[choiceIndex];
            if (!c.Available(sim)) return false;
            c.Apply?.Invoke(sim);
            sim.Debrief.RecordDecision(Pending, c, sim.Sol, timedOut);
            Pending = null;
            sim.Resources.NotifyChanged();
            return true;
        }

        // ------------------------------------------------------------------ events

        MissionEvent CreateDustStormEvent()
        {
            DustStormOccurred = true;
            float clearPct = sim.Environment.TransmissionFor(DustPeakTau) * 100f;
            var e = new MissionEvent
            {
                Id = "dust_storm",
                Title = L.T("Dust storm arriving!"),
                Body = L.F("A regional dust storm is rolling over the colony. Dust in the sky (optical depth up to tau {0:0.0}) will block sunlight: at its worst your solar arrays will make only about {1:0}% of their normal power, for roughly {2} sols.\n\nYou cannot wait for advice from Earth - a message takes about {3:0} minutes there and back. What is your plan?", DustPeakTau, clearPct, DustDurationHours / cfg.hoursPerSol, sim.Environment.EarthSignalDelayMinutes(sim.Sol) * 2f),
                ScienceFact = L.T("Real Mars dust storms can cover huge regions. In 2018 a planet-wide storm blocked so much sunlight that NASA's solar-powered Opportunity rover lost power and never woke up again."),
                Severity = AdvisorSeverity.Warning
            };
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Put life support first"),
                Description = L.T("Oxygen generator and habitats get top power priority. Greenhouses and the ice drill drop to the lowest priority."),
                CostText = L.T("Crops may lose power and stop growing."),
                Consequence = L.T("Life support got the power first. Food production was at risk while the sky was dark."),
                Lesson = L.T("When energy is scarce, engineers protect the systems that keep the crew alive first. Everything else waits."),
                Apply = s =>
                {
                    foreach (var b in s.Buildings)
                    {
                        if (b.Def.type == BuildingType.OxygenGenerator || b.IsShelter) b.Priority = PowerPriority.Critical;
                        else if (b.Def.type == BuildingType.Greenhouse || b.Def.type == BuildingType.IceDrill) b.Priority = PowerPriority.Low;
                    }
                }
            });
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Send crew to clean the panels"),
                Description = L.T("Two astronauts spend 4 hours outside brushing dust off every solar array, restoring them to full cleanliness."),
                CostText = L.T("Extra radiation dose and 4 hours of crew time not spent building."),
                Consequence = L.T("Clean panels squeezed more power out of the dim sunlight, at the cost of crew time and radiation dose."),
                Lesson = L.T("Dust on solar panels and dust in the sky are two different problems. Cleaning helps the first, but nothing can fix the sky."),
                Apply = s =>
                {
                    s.Production.AddTask(new EvaTask { Name = L.T("Clean solar arrays (storm)"), HoursRemaining = 4, OnComplete = x => x.CleanAllPanels() });
                    s.Production.AddTask(new EvaTask { Name = L.T("Clean solar arrays (storm, team 2)"), HoursRemaining = 4 });
                }
            });
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Keep current settings"),
                Description = L.T("Change nothing and rely on your batteries and existing power priorities."),
                CostText = L.T("Risky if batteries are small: important systems may shut down at night."),
                Consequence = L.T("You rode out the storm with your existing setup."),
                Lesson = L.T("Batteries buy time, but only if they were sized for the worst case, not the average day."),
                Apply = s => { }
            });
            return e;
        }

        MissionEvent CreateRadiationEvent()
        {
            var se = SolarEvent;
            float shelterPct = (1f - sim.Radiation.ShelterSepTransmission) * 100f;
            var e = new MissionEvent
            {
                Id = "radiation_storm",
                Title = L.F("Solar radiation storm warning ({0})", L.T(se.SeverityName)),
                Body = L.F("A burst of energetic solar particles is heading for Mars. It will arrive in about {0} hours and last around {1} hours.\n\nYour current habitat walls block about {2:0}% of solar particle radiation. Astronauts working outside get the full dose.", cfg.radiationWarningHours, RadiationDurationHours, shelterPct),
                ScienceFact = L.T("Mars has no global magnetic field and a thin atmosphere, so it is less protected from space radiation than Earth. Water and hydrogen-rich materials are good shields."),
                DataAttribution = L.F("This storm is modelled on a REAL solar particle event from NASA's DONKI space weather database: {0}, detected by {1} on {2}. (Detected near Earth; the strength on Mars is a game estimate.)", se.sepId, se.strongestDetection, se.date),
                Severity = AdvisorSeverity.Critical
            };
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Shelter in the habitat"),
                Description = L.T("Everyone stays inside until the storm ends. All construction and outdoor work pauses."),
                CostText = L.T("Construction and repairs are delayed."),
                Consequence = L.T("The crew sheltered. Building work stopped while particles were arriving."),
                Lesson = L.T("Time spent outside during a solar storm is the biggest radiation risk. Sheltering trades progress for safety."),
                Apply = s => { s.ShelterActive = true; shelterFromStorm = true; }
            });
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Shelter behind a water wall"),
                Description = L.F("Move {0} kg of water into tanks around the sleeping area, then shelter. Halves the solar radiation that gets in.", cfg.waterWallCost),
                CostText = L.F("Uses {0} kg of water (the water is used up by the end).", cfg.waterWallCost),
                Consequence = L.T("Water tanks doubled as a radiation shield, but the colony's water reserves dropped."),
                Lesson = L.T("Water is one of the best radiation shields because it is full of hydrogen. Spacecraft designers plan water storage around crew quarters."),
                IsAvailable = s => s.Resources.Has(ResourceType.Water, cfg.waterWallCost),
                UnavailableReason = L.F("Needs {0} kg of water", cfg.waterWallCost),
                Apply = s =>
                {
                    s.Resources.TryConsume(ResourceType.Water, cfg.waterWallCost);
                    s.Radiation.SepShieldMultiplier = 0.5f;
                    s.ShelterActive = true;
                    shelterFromStorm = true;
                }
            });
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Keep working outside"),
                Description = L.T("Construction and repairs continue on schedule."),
                CostText = L.T("Astronauts outside receive the full storm dose."),
                Consequence = L.T("Work continued, but astronauts outside absorbed a large radiation dose."),
                Lesson = L.T("Every hour outside during a solar storm adds radiation dose that can never be undone. Risk adds up over a whole career."),
                Apply = s => { }
            });
            return e;
        }

        MissionEvent CreateFailureEvent(BuildingState target)
        {
            FailureOccurred = true;
            target.Faulted = true;
            target.FaultHoursRemaining = -1;
            string partName = target.Def.type switch
            {
                BuildingType.OxygenGenerator => L.T("electrolysis stack"),
                BuildingType.Battery => L.T("battery cell module"),
                BuildingType.SolarArray => L.T("power converter"),
                BuildingType.Greenhouse => L.T("irrigation pump"),
                _ => L.T("control board")
            };
            BuildingState donor = null;
            foreach (var b in sim.Buildings)
                if (b != target && b.IsConstructed && !b.Faulted && (b.Def.type == BuildingType.Greenhouse || b.Def.type == BuildingType.IceDrill)) { donor = b; break; }
            if (donor == null)
                foreach (var b in sim.Buildings)
                    if (b != target && b.IsConstructed && !b.Faulted && b.Def.type == BuildingType.SolarArray) { donor = b; break; }

            var e = new MissionEvent
            {
                Id = "equipment_failure",
                Title = L.F("Equipment failure: {0}", target.Def.LocalName),
                Body = L.F("The {0} in your {1} has failed and the unit has shut down.\n\nThere is no shop on Mars and resupply from Earth takes months. How will you fix it?", partName, target.Def.LocalName),
                ScienceFact = L.T("Astronauts on the International Space Station spend a large part of their time on maintenance and repair. Future Mars crews will need spare parts and the skills to improvise."),
                Severity = AdvisorSeverity.Critical
            };
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Repair with spare parts"),
                Description = L.F("Use {0} construction materials and {1} hours of crew EVA to fully repair it.", cfg.repairMaterialCost, cfg.repairEvaHours),
                CostText = L.F("{0} materials, {1} h crew time outside.", cfg.repairMaterialCost, cfg.repairEvaHours),
                Consequence = L.T("Spare parts were used for a full repair."),
                Lesson = L.T("Carrying spare parts costs launch mass, but a spare can turn a disaster into an inconvenience."),
                IsAvailable = s => s.Resources.Has(ResourceType.Materials, cfg.repairMaterialCost),
                UnavailableReason = L.F("Needs {0} materials", cfg.repairMaterialCost),
                Apply = s =>
                {
                    s.Resources.TryConsume(ResourceType.Materials, cfg.repairMaterialCost);
                    s.StartRepair(target, false);
                }
            });
            if (donor != null)
            {
                var d = donor;
                e.Choices.Add(new EventChoice
                {
                    Label = L.F("Take parts from the {0}", d.Def.LocalName),
                    Description = L.F("Strip a working part from your {0}. The {1} is fixed immediately, but the {2} is offline for 4 sols.", d.Def.LocalName, target.Def.LocalName, d.Def.LocalName),
                    CostText = L.F("{0} offline for 4 sols", d.Def.LocalName) + (d.Def.growthDelayHours > 0 ? L.T(" (crops will die).") : "."),
                    Consequence = L.F("Parts were cannibalised from the {0}.", d.Def.LocalName),
                    Lesson = L.T("Cannibalising one system to save a more important one is a real engineering tactic, but it always has a cost somewhere else."),
                    Apply = s =>
                    {
                        target.Faulted = false;
                        target.FaultHoursRemaining = -1;
                        d.Faulted = true;
                        d.FaultHoursRemaining = 4 * cfg.hoursPerSol;
                        s.OnBuildingsChanged();
                    }
                });
            }
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Run it at half capacity"),
                Description = L.T("Bypass the broken part. The unit restarts now but works at 50% for the rest of the mission (or until you repair it from the inspector)."),
                CostText = L.T("Permanent 50% output until repaired."),
                Consequence = L.T("The unit kept running in a degraded state."),
                Lesson = L.T("Degraded operation keeps a system alive, but it hides a growing risk. Engineers track these 'workarounds' carefully."),
                Apply = s =>
                {
                    target.Faulted = false;
                    target.FaultHoursRemaining = -1;
                    target.Efficiency = 0.5f;
                    s.OnBuildingsChanged();
                }
            });
            return e;
        }

        /// <summary>For tests: clear any pending event without applying a choice.</summary>
        public void DebugClearPending() => Pending = null;
    }
}
