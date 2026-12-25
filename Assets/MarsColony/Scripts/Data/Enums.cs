// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
namespace MarsColony
{
    /// <summary>Stored, countable colony resources. Radiation is tracked separately as crew dose.</summary>
    public enum ResourceType
    {
        Oxygen = 0,
        Water = 1,
        Food = 2,
        Energy = 3,
        Materials = 4
    }

    public enum BuildingType
    {
        Lander = 0,
        Habitat = 1,
        SolarArray = 2,
        Battery = 3,
        OxygenGenerator = 4,
        Greenhouse = 5,
        IceDrill = 6
    }

    /// <summary>Lower value = served first when power is scarce.</summary>
    public enum PowerPriority
    {
        Critical = 0,
        High = 1,
        Normal = 2,
        Low = 3
    }

    public enum BuildingStatus
    {
        UnderConstruction,
        WaitingForCrew,
        Operational,
        Growing,
        Disabled,
        NoPower,
        MissingInput,
        Faulted,
        Degraded
    }

    public enum MissionState
    {
        MainMenu,
        Briefing,
        Playing,
        EventModal,
        Debrief
    }

    public enum MissionOutcome
    {
        InProgress,
        Success,
        FailureOxygen,
        FailureHealth,
        FailureRadiation
    }

    public enum AdvisorSeverity
    {
        Info = 0,
        Tip = 1,
        Warning = 2,
        Critical = 3
    }

    public static class ResourceTypes
    {
        public const int Count = 5;
    }
}
