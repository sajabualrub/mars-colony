// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>Runtime simulation state of one structure (no Unity scene dependency).</summary>
    public class BuildingState
    {
        public int Id;
        public BuildingDefinition Def;
        public Vector2Int Cell;
        public int Rotation; // 0 or 1 (90 degrees)

        public float ConstructionRemainingHours;
        public bool IsConstructed => ConstructionRemainingHours <= 0f;
        public float ConstructionProgress => Def.buildHours <= 0 ? 1f : 1f - Mathf.Clamp01(ConstructionRemainingHours / Def.buildHours);
        public bool WorkedThisHour;

        public bool Enabled = true;
        public PowerPriority Priority;
        public int ModeIndex;
        public bool Powered;
        public bool InputsMissing;

        public bool Faulted;
        public int FaultHoursRemaining = -1; // -1 = until repaired
        public float Efficiency = 1f;
        public bool RepairInProgress;

        public float PanelCleanliness = 1f;
        public float GrowthHours;
        public int IdleHours;
        public int Harvests;
        public int ShieldingLevel;
        public bool ShieldingInProgress;

        public BuildingStatus Status = BuildingStatus.UnderConstruction;
        public float LastGenerationKwh;
        public float LastDemandKwh;
        public readonly float[] LastFlows = new float[ResourceTypes.Count];

        public OperatingMode Mode => Def.GetMode(ModeIndex);
        public float PowerDemandKw => Mode != null ? Mode.powerDemandKw : 0f;
        public bool IsMature => Def.growthDelayHours <= 0 || GrowthHours >= Def.growthDelayHours;
        public bool IsShelter => Def.type == BuildingType.Lander || Def.type == BuildingType.Habitat;

        public Vector2Int Size => Rotation % 2 == 0 ? Def.footprint : new Vector2Int(Def.footprint.y, Def.footprint.x);

        public IEnumerable<Vector2Int> Cells()
        {
            var s = Size;
            for (int x = 0; x < s.x; x++)
                for (int y = 0; y < s.y; y++)
                    yield return new Vector2Int(Cell.x + x, Cell.y + y);
        }

        public bool Occupies(Vector2Int c)
        {
            var s = Size;
            return c.x >= Cell.x && c.x < Cell.x + s.x && c.y >= Cell.y && c.y < Cell.y + s.y;
        }

        public float GcrTransmission => Def.gcrTransmission * Mathf.Pow(0.88f, ShieldingLevel);
        public float SepTransmission => Def.sepTransmission * Mathf.Pow(0.5f, ShieldingLevel);

        public string StatusText
        {
            get
            {
                switch (Status)
                {
                    case BuildingStatus.UnderConstruction: return L.F("Under construction ({0:0}%)", ConstructionProgress * 100f);
                    case BuildingStatus.WaitingForCrew: return L.T("Waiting for an astronaut to build it");
                    case BuildingStatus.Operational: return L.T("Operational");
                    case BuildingStatus.Growing: return L.F("Crops growing ({0:0}%)", GrowthHours / Mathf.Max(1, Def.growthDelayHours) * 100f);
                    case BuildingStatus.Disabled: return L.T("Switched off");
                    case BuildingStatus.NoPower: return L.T("No power (shed by priority)");
                    case BuildingStatus.MissingInput: return L.T("Missing input resource");
                    case BuildingStatus.Faulted: return RepairInProgress ? L.T("Faulted - repair under way") : L.T("FAULT - needs repair");
                    case BuildingStatus.Degraded: return L.F("Degraded ({0:0}% output)", Efficiency * 100f);
                    default: return Status.ToString();
                }
            }
        }
    }
}
