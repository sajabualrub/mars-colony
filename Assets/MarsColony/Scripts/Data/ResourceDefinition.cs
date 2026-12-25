// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;

namespace MarsColony
{
    [CreateAssetMenu(menuName = "Mars Colony/Resource Definition", fileName = "Resource")]
    public class ResourceDefinition : ScriptableObject
    {
        public ResourceType type;
        public string displayName = "Resource";
        [Tooltip("Unit label shown in the HUD, e.g. kg or kWh.")]
        public string unit = "kg";
        public float initialAmount = 100f;
        [Tooltip("Storage capacity before any building bonuses.")]
        public float baseCapacity = 200f;
        public Color color = Color.white;
        [Tooltip("Short glyph for the HUD.")]
        public string shortLabel = "RES";
        [TextArea(2, 6)] public string tooltip;
    }
}
