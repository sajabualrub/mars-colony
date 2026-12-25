// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// All balancing values for one mission. Values marked "approx." are educational
    /// approximations; see SCIENCE_SOURCES.md for the sourced reference values.
    /// </summary>
    [CreateAssetMenu(menuName = "Mars Colony/Mission Config", fileName = "MissionConfig")]
    public class MissionConfig : ScriptableObject
    {
        [Header("Mission")]
        public int crewCount = 4;
        public int missionSols = 30;
        public int hoursPerSol = 24;
        [Tooltip("Real seconds for one sol at 1x speed.")]
        public float secondsPerSolAt1x = 24f;
        [Tooltip("Local hour of sol 1 when the mission begins (morning).")]
        public int startHourOfSol = 7;
        [Tooltip("0 = random seed each run.")]
        public int fixedSeed = 0;

        [Header("Crew consumption per person per sol")]
        [Tooltip("NASA life-support baseline ~0.82 kg O2 per crew-day (BVAD, Apollo-era value).")]
        public float oxygenKgPerPersonSol = 0.82f;
        [Tooltip("Net water loss after recycling (approx.).")]
        public float waterKgPerPersonSol = 1.0f;
        [Tooltip("Food mass per crew-day (approx., NASA baseline ~1.8 kg incl. packaging).")]
        public float foodKgPerPersonSol = 1.8f;

        [Header("Crew health (gameplay)")]
        public float healthLossNoOxygenPerHour = 9f;
        public float healthLossNoWaterPerHour = 1.4f;
        public float healthLossNoFoodPerHour = 0.7f;
        public float healthLossNoLifeSupportPerHour = 2.5f;
        public float healthRecoveryPerHour = 0.25f;
        public float healthLossPerMsvAboveLimit = 0f;

        [Header("Solar & environment")]
        public int sunriseHour = 6;
        public int sunsetHour = 18;
        [Tooltip("Typical clear-sky atmospheric dust optical depth (tau).")]
        public float clearSkyOpticalDepth = 0.5f;
        [Tooltip("Attenuation coefficient k in exp(-k*tau) (simplified).")]
        public float dustAttenuationK = 0.3f;
        [Tooltip("Fraction of panel output lost per sol to settling dust.")]
        public float panelDustLossPerSol = 0.004f;
        public float batteryChargeEfficiency = 0.9f;

        [Header("Radiation")]
        [Tooltip("Curiosity RAD measured ~0.67 mSv/day on the Martian surface (GCR, 2012-2013).")]
        public float surfaceGcrMsvPerSol = 0.67f;
        [Tooltip("Gameplay dose budget for this mission (NOT a NASA limit).")]
        public float missionDoseLimitMsv = 100f;
        public float doseGoalMsv = 50f;
        [Tooltip("Outside SEP dose rate (mSv/hour) per severity tier: Moderate, Strong, Severe. Amplified for gameplay.")]
        public Vector3 sepDoseRatePerHour = new Vector3(0.35f, 0.9f, 2.0f);
        public int maxSimultaneousEva = 2;

        [Header("Events")]
        public Vector2Int dustStormStartSolRange = new Vector2Int(6, 9);
        public Vector2Int dustStormDurationSols = new Vector2Int(4, 6);
        public Vector2 dustStormPeakTau = new Vector2(3.5f, 5.5f);
        public Vector2Int radiationStormSolRange = new Vector2Int(13, 17);
        public Vector2Int radiationStormDurationHours = new Vector2Int(18, 30);
        public int radiationWarningHours = 3;
        public Vector2Int failureSolRange = new Vector2Int(20, 24);
        public int waterWallCost = 60;
        public int repairMaterialCost = 15;
        public int repairEvaHours = 3;

        [Header("Communication")]
        [Tooltip("Earth-Mars distance at mission start, AU (approx.).")]
        public float earthMarsDistanceStartAu = 1.52f;
        [Tooltip("Change in distance per sol, AU (approx.).")]
        public float earthMarsDistanceChangePerSol = 0.004f;

        public float OxygenPerHourCrew => oxygenKgPerPersonSol * crewCount / hoursPerSol;
        public float WaterPerHourCrew => waterKgPerPersonSol * crewCount / hoursPerSol;
        public float FoodPerHourCrew => foodKgPerPersonSol * crewCount / hoursPerSol;
        public int TotalHours => missionSols * hoursPerSol;
    }
}
