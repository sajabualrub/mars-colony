// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    [Serializable]
    public struct ResourceFlow
    {
        public ResourceType type;
        [Tooltip("Amount per Mars hour (1/24 sol).")]
        public float perHour;

        public ResourceFlow(ResourceType type, float perHour)
        {
            this.type = type;
            this.perHour = perHour;
        }
    }

    [Serializable]
    public class OperatingMode
    {
        public string name = "Standard";
        [TextArea(1, 4)] public string description;
        public float powerDemandKw;
        public List<ResourceFlow> inputs = new List<ResourceFlow>();
        public List<ResourceFlow> outputs = new List<ResourceFlow>();
    }

    [CreateAssetMenu(menuName = "Mars Colony/Building Definition", fileName = "Building")]
    public class BuildingDefinition : ScriptableObject
    {
        [Header("Identity")]
        public BuildingType type;
        public string displayName = "Building";
        [TextArea(2, 5)] public string description;
        [TextArea(2, 8)] public string scienceNote;
        public bool playerBuildable = true;
        public int maxCount = 6;
        public Color accentColor = Color.white;

        [Header("Construction")]
        public int materialCost = 20;
        [Tooltip("Crew EVA hours needed to assemble the structure (one astronaut outside).")]
        public int buildHours = 8;
        public Vector2Int footprint = new Vector2Int(2, 2);

        [Header("Power")]
        public PowerPriority defaultPriority = PowerPriority.Normal;
        [Tooltip("Peak electrical generation in kW (solar arrays).")]
        public float peakGenerationKw;
        [Tooltip("Battery capacity added to colony energy storage, kWh.")]
        public float storageCapacityKwh;

        [Header("Operation")]
        public List<OperatingMode> modes = new List<OperatingMode>();
        [Tooltip("Hours of continuous operation before delayedOutputs begin (e.g. crop growth).")]
        public int growthDelayHours;
        public List<ResourceFlow> delayedOutputs = new List<ResourceFlow>();
        [Tooltip("Hours without operation after which growth progress is lost.")]
        public int growthLossAfterHours = 24;

        [Header("Storage & Shelter")]
        public List<ResourceFlow> capacityBonus = new List<ResourceFlow>();
        public int crewCapacity;
        [Tooltip("Fraction of cosmic-ray (GCR) dose that still reaches crew inside. Lower is better.")]
        [Range(0f, 1f)] public float gcrTransmission = 1f;
        [Tooltip("Fraction of solar-particle (SEP) dose that still reaches crew inside. Lower is better.")]
        [Range(0f, 1f)] public float sepTransmission = 1f;
        public int maxShieldingLevel;
        public int shieldingUpgradeCost = 20;
        public int shieldingUpgradeHours = 6;

        /// <summary>Display name in the current language.</summary>
        public string LocalName => L.T(displayName);

        public OperatingMode GetMode(int index)
        {
            if (modes == null || modes.Count == 0) return null;
            return modes[Mathf.Clamp(index, 0, modes.Count - 1)];
        }

        public float MaxPowerDemandKw
        {
            get
            {
                float max = 0f;
                if (modes != null) foreach (var m in modes) max = Mathf.Max(max, m.powerDemandKw);
                return max;
            }
        }
    }
}
