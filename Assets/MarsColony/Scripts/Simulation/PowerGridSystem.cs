// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Allocates solar generation plus stored battery energy to consumers in priority order.
    /// Consumers that do not fit in the budget are shed (unpowered) for that hour.
    /// </summary>
    public class PowerGridSystem
    {
        readonly ColonySimulation sim;
        readonly List<BuildingState> consumers = new List<BuildingState>();

        public float GenerationKwh { get; private set; }
        public float DemandKwh { get; private set; }
        public float SuppliedKwh { get; private set; }
        public float UnmetKwh { get; private set; }
        public float CurtailedKwh { get; private set; }
        public readonly List<BuildingState> ShedThisHour = new List<BuildingState>();
        public bool ShortageThisHour => ShedThisHour.Count > 0;
        public const float ReserveHours = 12f;
        public float LifeSupportReserveKwh { get; private set; }

        public PowerGridSystem(ColonySimulation sim) { this.sim = sim; }

        public float PeakGenerationKw
        {
            get
            {
                float s = 0;
                foreach (var b in sim.Buildings)
                    if (b.IsConstructed && b.Enabled && !b.Faulted) s += b.Def.peakGenerationKw * b.Efficiency * b.PanelCleanliness;
                return s;
            }
        }

        public float TotalDemandKw
        {
            get
            {
                float s = 0;
                foreach (var b in sim.Buildings)
                    if (b.IsConstructed && b.Enabled && !b.Faulted) s += b.PowerDemandKw;
                return s;
            }
        }

        public void RefreshStorageCapacity()
        {
            float bonus = 0f;
            foreach (var b in sim.Buildings)
                if (b.IsConstructed && !b.Faulted) bonus += b.Def.storageCapacityKwh * b.Efficiency;
            sim.Resources.SetBonusCapacity(ResourceType.Energy, bonus);
        }

        public void Tick()
        {
            var res = sim.Resources;
            var env = sim.Environment;
            float dustLoss = sim.Config.panelDustLossPerSol / sim.Config.hoursPerSol * (env.DustStormActive ? 4f : 1f);

            GenerationKwh = 0f;
            foreach (var b in sim.Buildings)
            {
                b.LastGenerationKwh = 0f;
                if (b.Def.peakGenerationKw <= 0f || !b.IsConstructed) continue;
                b.PanelCleanliness = Mathf.Max(0.4f, b.PanelCleanliness - dustLoss);
                if (!b.Enabled || b.Faulted) continue;
                float output = b.Def.peakGenerationKw * env.SolarFactor * b.PanelCleanliness * b.Efficiency;
                b.LastGenerationKwh = output;
                GenerationKwh += output;
            }

            consumers.Clear();
            foreach (var b in sim.Buildings)
            {
                b.Powered = false;
                b.LastDemandKwh = 0f;
                b.InputsMissing = false;
                if (!b.IsConstructed || !b.Enabled || b.Faulted) continue;
                if (b.PowerDemandKw <= 0f) { b.Powered = true; continue; }
                consumers.Add(b);
            }
            // Habitats first within the same priority: they keep the crew alive.
            consumers.Sort((a, c) =>
            {
                if (a.Priority != c.Priority) return a.Priority.CompareTo(c.Priority);
                if (a.IsShelter != c.IsShelter) return a.IsShelter ? -1 : 1;
                return a.Id.CompareTo(c.Id);
            });

            float stored = res.Get(ResourceType.Energy);
            float budget = GenerationKwh + stored;
            DemandKwh = 0f; SuppliedKwh = 0f; UnmetKwh = 0f; CurtailedKwh = 0f;
            ShedThisHour.Clear();

            // Battery management keeps an emergency reserve for habitat life support:
            // other systems may not drain the battery below ReserveHours of habitat demand.
            float shelterDemand = 0f;
            foreach (var b in consumers) if (b.IsShelter) shelterDemand += b.PowerDemandKw;
            LifeSupportReserveKwh = Mathf.Min(res.Capacity(ResourceType.Energy), shelterDemand * ReserveHours);

            foreach (var b in consumers)
            {
                if (!sim.Production.HasInputsFor(b))
                {
                    b.InputsMissing = true;
                    continue;
                }
                float demand = b.PowerDemandKw;
                DemandKwh += demand;
                b.LastDemandKwh = demand;
                float usable = b.IsShelter ? budget : budget - LifeSupportReserveKwh;
                if (usable + 1e-4f >= demand)
                {
                    b.Powered = true;
                    budget -= demand;
                    SuppliedKwh += demand;                }
                else
                {
                    UnmetKwh += demand;
                    ShedThisHour.Add(b);
                }
            }

            float net = GenerationKwh - SuppliedKwh;
            if (net >= 0f)
            {
                float stores = res.Add(ResourceType.Energy, net * sim.Config.batteryChargeEfficiency);
                CurtailedKwh = net * sim.Config.batteryChargeEfficiency - stores;
            }
            else
            {
                res.ConsumeUpTo(ResourceType.Energy, -net);
            }
        }
    }
}
