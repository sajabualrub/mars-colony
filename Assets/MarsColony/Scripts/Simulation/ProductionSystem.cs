// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>A job that needs one astronaut outside (EVA) for a number of hours.</summary>
    public class EvaTask
    {
        public string Name;
        public float HoursRemaining;
        public BuildingState Target;
        public Action<ColonySimulation> OnComplete;
    }

    /// <summary>
    /// Handles construction and EVA jobs (crew time outside the habitat) and the
    /// resource inputs/outputs of operating buildings.
    /// </summary>
    public class ProductionSystem
    {
        readonly ColonySimulation sim;
        public readonly List<EvaTask> Tasks = new List<EvaTask>();
        public int EvaCrewThisHour { get; private set; }
        /// <summary>Where each astronaut outside worked this hour (for the 3D crew view). Null = general work site.</summary>
        public readonly List<BuildingState> EvaTargetsThisHour = new List<BuildingState>();

        BuildingState AnySolarArray()
        {
            foreach (var b in sim.Buildings) if (b.Def.peakGenerationKw > 0f && b.IsConstructed) return b;
            return null;
        }

        public ProductionSystem(ColonySimulation sim) { this.sim = sim; }

        public void AddTask(EvaTask task) => Tasks.Add(task);

        /// <summary>Assigns up to maxSimultaneousEva astronauts to EVA jobs, tasks first then construction.</summary>
        public void UpdateEva()
        {
            EvaCrewThisHour = 0;
            EvaTargetsThisHour.Clear();
            if (sim.ManualConstruction) { UpdatePlayerEva(); return; }
            int slots = sim.ShelterActive ? 0 : sim.Config.maxSimultaneousEva;

            for (int i = 0; i < Tasks.Count && slots > 0; i++)
            {
                var t = Tasks[i];
                t.HoursRemaining -= 1f;
                slots--;
                EvaCrewThisHour++;
                EvaTargetsThisHour.Add(t.Target ?? AnySolarArray());
            }
            for (int i = Tasks.Count - 1; i >= 0; i--)
            {
                if (Tasks[i].HoursRemaining <= 0f)
                {
                    var t = Tasks[i];
                    Tasks.RemoveAt(i);
                    t.OnComplete?.Invoke(sim);
                    sim.Notify(L.F("EVA complete: {0}", t.Name), AdvisorSeverity.Info);
                }
            }

            foreach (var b in sim.Buildings)
            {
                b.WorkedThisHour = false;
                if (b.IsConstructed) continue;
                if (slots <= 0) { b.Status = BuildingStatus.WaitingForCrew; continue; }
                b.ConstructionRemainingHours -= 1f;
                b.WorkedThisHour = true;
                b.Status = BuildingStatus.UnderConstruction;
                slots--;
                EvaCrewThisHour++;
                EvaTargetsThisHour.Add(b);
                if (b.IsConstructed)
                {
                    b.ConstructionRemainingHours = 0f;
                    sim.OnConstructionCompleted(b);
                }
            }
        }

        /// <summary>
        /// Player-driven mode: only the astronaut the player controls does outdoor work. Being
        /// outside counts as EVA (radiation dose). Work progresses only on the building the
        /// player is standing next to.
        /// </summary>
        void UpdatePlayerEva()
        {
            bool outside = sim.PlayerOutside && !sim.ShelterActive;
            if (outside) EvaCrewThisHour = 1;
            var target = outside ? sim.PlayerWorkTarget : null;
            if (target != null && !sim.Buildings.Contains(target)) target = null;

            bool worked = false;
            if (target != null)
            {
                // Outdoor jobs on this building (repair, shielding, cleaning) first.
                for (int i = 0; i < Tasks.Count; i++)
                {
                    var t = Tasks[i];
                    bool here = t.Target == target || (t.Target == null && target.Def.peakGenerationKw > 0f);
                    if (!here) continue;
                    t.HoursRemaining -= 1f;
                    worked = true;
                    break;
                }
                for (int i = Tasks.Count - 1; i >= 0; i--)
                {
                    if (Tasks[i].HoursRemaining > 0f) continue;
                    var t = Tasks[i];
                    Tasks.RemoveAt(i);
                    t.OnComplete?.Invoke(sim);
                    sim.Notify(L.F("EVA complete: {0}", t.Name), AdvisorSeverity.Info);
                }
            }

            foreach (var b in sim.Buildings)
            {
                b.WorkedThisHour = false;
                if (b.IsConstructed) continue;
                if (worked || b != target) { b.Status = BuildingStatus.WaitingForCrew; continue; }
                b.ConstructionRemainingHours -= 1f;
                b.WorkedThisHour = true;
                b.Status = BuildingStatus.UnderConstruction;
                worked = true;
                if (b.IsConstructed)
                {
                    b.ConstructionRemainingHours = 0f;
                    sim.OnConstructionCompleted(b);
                }
            }
            if (worked) EvaTargetsThisHour.Add(target);
        }

        /// <summary>True if the player could do outdoor work at this building right now.</summary>
        public bool HasWorkAt(BuildingState b)
        {
            if (b == null) return false;
            if (!b.IsConstructed) return true;
            foreach (var t in Tasks)
                if (t.Target == b || (t.Target == null && b.Def.peakGenerationKw > 0f)) return true;
            return false;
        }

        public bool HasInputsFor(BuildingState b)
        {
            var mode = b.Mode;
            if (mode == null) return true;
            foreach (var f in mode.inputs)
                if (!sim.Resources.Has(f.type, f.perHour * b.Efficiency)) return false;
            return true;
        }

        public void Operate()
        {
            var res = sim.Resources;
            foreach (var b in sim.Buildings)
            {
                Array.Clear(b.LastFlows, 0, b.LastFlows.Length);
                if (!b.IsConstructed) continue;

                if (b.Faulted)
                {
                    if (b.FaultHoursRemaining > 0 && --b.FaultHoursRemaining == 0)
                    {
                        b.Faulted = false;
                        b.FaultHoursRemaining = -1;
                        sim.Notify(L.F("{0} is back online.", b.Def.LocalName), AdvisorSeverity.Info);
                    }
                    b.Status = BuildingStatus.Faulted;
                    TrackIdle(b);
                    continue;
                }
                if (!b.Enabled) { b.Status = BuildingStatus.Disabled; TrackIdle(b); continue; }

                var mode = b.Mode;
                if (mode == null)
                {
                    b.Status = b.Efficiency < 0.99f ? BuildingStatus.Degraded : BuildingStatus.Operational;
                    continue;
                }
                if (b.InputsMissing) { b.Status = BuildingStatus.MissingInput; TrackIdle(b); continue; }
                if (!b.Powered) { b.Status = BuildingStatus.NoPower; TrackIdle(b); continue; }

                bool inputsOk = true;
                foreach (var f in mode.inputs)
                    if (!res.Has(f.type, f.perHour * b.Efficiency)) { inputsOk = false; break; }
                if (!inputsOk) { b.Status = BuildingStatus.MissingInput; TrackIdle(b); continue; }

                foreach (var f in mode.inputs)
                {
                    float amt = f.perHour * b.Efficiency;
                    res.TryConsume(f.type, amt);
                    b.LastFlows[(int)f.type] -= amt;
                }
                foreach (var f in mode.outputs)
                    b.LastFlows[(int)f.type] += res.Add(f.type, f.perHour * b.Efficiency);

                b.IdleHours = 0;
                if (b.Def.growthDelayHours > 0)
                {
                    bool wasMature = b.IsMature;
                    b.GrowthHours += 1f;
                    if (b.IsMature)
                    {
                        if (!wasMature)
                        {
                            b.Harvests++;
                            sim.Notify(L.F("First harvest from {0}! Fresh food is now being produced.", b.Def.LocalName), AdvisorSeverity.Info);
                            sim.Debrief.RecordHarvest();
                        }
                        foreach (var f in b.Def.delayedOutputs)
                            b.LastFlows[(int)f.type] += res.Add(f.type, f.perHour * b.Efficiency);
                        b.Status = b.Efficiency < 0.99f ? BuildingStatus.Degraded : BuildingStatus.Operational;
                    }
                    else b.Status = BuildingStatus.Growing;
                }
                else
                {
                    b.Status = b.Efficiency < 0.99f ? BuildingStatus.Degraded : BuildingStatus.Operational;
                }
            }
        }

        void TrackIdle(BuildingState b)
        {
            if (b.Def.growthDelayHours <= 0) return;
            b.IdleHours++;
            if (b.GrowthHours > 0f && b.IdleHours >= b.Def.growthLossAfterHours)
            {
                b.GrowthHours = 0f;
                b.IdleHours = 0;
                sim.Debrief.RecordCropLoss();
                sim.Notify(L.F("Crops in the {0} died after {1} hours without power, water or care. Growth restarts from zero.", b.Def.LocalName, b.Def.growthLossAfterHours), AdvisorSeverity.Critical);
            }
        }
    }
}
