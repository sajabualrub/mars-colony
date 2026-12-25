// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;

namespace MarsColony
{
    /// <summary>Crew consumption of oxygen, water and food, life-support state and aggregate crew health.</summary>
    public class CrewSurvivalSystem
    {
        readonly ColonySimulation sim;

        public float Health { get; private set; } = 100f;
        public bool OxygenShort { get; private set; }
        public bool WaterShort { get; private set; }
        public bool FoodShort { get; private set; }
        public bool LifeSupportOnline { get; private set; } = true;
        public int CrewCount => sim.Config.crewCount;
        public float MinHealth { get; private set; } = 100f;
        public string LastDamageCause { get; private set; } = "";

        public CrewSurvivalSystem(ColonySimulation sim) { this.sim = sim; }

        public void Tick()
        {
            var cfg = sim.Config;
            var res = sim.Resources;

            LifeSupportOnline = false;
            foreach (var b in sim.Buildings)
                if (b.IsShelter && b.IsConstructed && b.Powered && !b.Faulted) { LifeSupportOnline = true; break; }

            float o2Need = cfg.OxygenPerHourCrew;
            float waterNeed = cfg.WaterPerHourCrew;
            float foodNeed = cfg.FoodPerHourCrew;

            OxygenShort = res.ConsumeUpTo(ResourceType.Oxygen, o2Need) + 1e-4f < o2Need;
            WaterShort = res.ConsumeUpTo(ResourceType.Water, waterNeed) + 1e-4f < waterNeed;
            FoodShort = res.ConsumeUpTo(ResourceType.Food, foodNeed) + 1e-4f < foodNeed;

            float loss = 0f;
            // Checked from least to most severe so the most dangerous cause is reported.
            if (!LifeSupportOnline) { loss += cfg.healthLossNoLifeSupportPerHour; LastDamageCause = L.T("the habitat lost power (no heating or air circulation)"); }
            if (FoodShort) { loss += cfg.healthLossNoFoodPerHour; LastDamageCause = L.T("food ran out"); }
            if (WaterShort) { loss += cfg.healthLossNoWaterPerHour; LastDamageCause = L.T("water ran out"); }
            if (OxygenShort) { loss += cfg.healthLossNoOxygenPerHour; LastDamageCause = L.T("oxygen ran out"); }

            if (loss > 0f) Health = Mathf.Max(0f, Health - loss);
            else Health = Mathf.Min(100f, Health + cfg.healthRecoveryPerHour);
            MinHealth = Mathf.Min(MinHealth, Health);
        }

        public void ApplyHealthChange(float delta)
        {
            Health = Mathf.Clamp(Health + delta, 0f, 100f);
            MinHealth = Mathf.Min(MinHealth, Health);
        }
    }
}
