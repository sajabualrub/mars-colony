// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Average crew radiation dose. Galactic cosmic rays (GCR) are a constant background that
    /// shielding only slightly reduces; solar particle events (SEP) are bursts that shielding
    /// blocks much more effectively. Astronauts on EVA receive the full outside dose.
    /// </summary>
    public class RadiationSystem
    {
        readonly ColonySimulation sim;

        public float CumulativeDoseMsv { get; private set; }
        public float LastHourDoseMsv { get; private set; }
        public float PeakHourDoseMsv { get; private set; }
        public float DoseDuringSepMsv { get; private set; }
        public bool SepActive => SepDoseRatePerHour > 0f;
        public float SepDoseRatePerHour;      // set by EventDirector
        public float SepShieldMultiplier = 1f; // e.g. water wall
        public float ShelterGcrTransmission { get; private set; } = 1f;
        public float ShelterSepTransmission { get; private set; } = 1f;

        public RadiationSystem(ColonySimulation sim) { this.sim = sim; }

        public void RefreshShielding()
        {
            float g = 1f, s = 1f;
            foreach (var b in sim.Buildings)
            {
                if (!b.IsShelter || !b.IsConstructed) continue;
                g = Mathf.Min(g, b.GcrTransmission);
                s = Mathf.Min(s, b.SepTransmission);
            }
            ShelterGcrTransmission = g;
            ShelterSepTransmission = s;
        }

        public float OutsideDosePerHour => sim.Config.surfaceGcrMsvPerSol / sim.Config.hoursPerSol + SepDoseRatePerHour;
        public float InsideDosePerHour =>
            sim.Config.surfaceGcrMsvPerSol / sim.Config.hoursPerSol * ShelterGcrTransmission +
            SepDoseRatePerHour * ShelterSepTransmission * SepShieldMultiplier;

        public void Tick(int evaCrew)
        {
            RefreshShielding();
            int crew = Mathf.Max(1, sim.Config.crewCount);
            evaCrew = Mathf.Clamp(evaCrew, 0, crew);
            float avg = (InsideDosePerHour * (crew - evaCrew) + OutsideDosePerHour * evaCrew) / crew;
            LastHourDoseMsv = avg;
            PeakHourDoseMsv = Mathf.Max(PeakHourDoseMsv, avg);
            CumulativeDoseMsv += avg;
            if (SepActive) DoseDuringSepMsv += avg;
        }

        public float FractionOfLimit => CumulativeDoseMsv / Mathf.Max(1f, sim.Config.missionDoseLimitMsv);
    }
}
