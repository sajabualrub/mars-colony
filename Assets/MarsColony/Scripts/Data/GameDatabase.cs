// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    [CreateAssetMenu(menuName = "Mars Colony/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public MissionConfig mission;
        public List<ResourceDefinition> resources = new List<ResourceDefinition>();
        public List<BuildingDefinition> buildings = new List<BuildingDefinition>();
        [Tooltip("Curated NASA DONKI solar energetic particle events (JSON).")]
        public TextAsset solarEventData;
        [Tooltip("Buildings present at mission start: type + grid cell.")]
        public List<StartingBuilding> startingBuildings = new List<StartingBuilding>();

        public ResourceDefinition GetResource(ResourceType type)
        {
            foreach (var r in resources) if (r != null && r.type == type) return r;
            return null;
        }

        public BuildingDefinition GetBuilding(BuildingType type)
        {
            foreach (var b in buildings) if (b != null && b.type == type) return b;
            return null;
        }

        /// <summary>Returns a list of human-readable configuration problems (empty if valid).</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            if (mission == null) problems.Add("MissionConfig is missing.");
            for (int i = 0; i < ResourceTypes.Count; i++)
                if (GetResource((ResourceType)i) == null) problems.Add($"Resource definition missing: {(ResourceType)i}");
            foreach (BuildingType t in System.Enum.GetValues(typeof(BuildingType)))
                if (GetBuilding(t) == null) problems.Add($"Building definition missing: {t}");
            foreach (var b in buildings)
            {
                if (b == null) { problems.Add("Null building entry in database."); continue; }
                if (b.footprint.x < 1 || b.footprint.y < 1) problems.Add($"{b.displayName}: invalid footprint.");
                if (b.materialCost < 0) problems.Add($"{b.displayName}: negative cost.");
            }
            if (solarEventData == null) problems.Add("Solar event data (DONKI) is missing; a fallback event will be used.");
            return problems;
        }
    }

    [System.Serializable]
    public struct StartingBuilding
    {
        public BuildingType type;
        public Vector2Int cell;
    }
}
