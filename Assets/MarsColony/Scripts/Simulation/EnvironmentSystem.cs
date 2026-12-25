// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Day/night cycle and atmospheric dust. Solar factor combines sun elevation with a
    /// simplified Beer-Lambert style attenuation exp(-k * tau), normalised to clear sky.
    /// </summary>
    public class EnvironmentSystem
    {
        readonly MissionConfig cfg;

        public int HourOfSol { get; private set; }
        public float OpticalDepth { get; private set; }
        public float StormOpticalDepth = -1f; // set by EventDirector while a storm is active
        public bool DustStormActive => StormOpticalDepth > 0f;
        public float DaylightFactor { get; private set; }
        public float DustTransmission { get; private set; } = 1f;
        public float SolarFactor => DaylightFactor * DustTransmission;
        public bool IsDaytime => DaylightFactor > 0f;

        public EnvironmentSystem(MissionConfig cfg)
        {
            this.cfg = cfg;
            OpticalDepth = cfg.clearSkyOpticalDepth;
        }

        public static float Daylight(float hour, int sunrise, int sunset)
        {
            float mid = hour + 0.5f; // average over the hour
            if (mid <= sunrise || mid >= sunset) return 0f;
            return Mathf.Sin(Mathf.PI * (mid - sunrise) / (sunset - sunrise));
        }

        public float TransmissionFor(float tau)
        {
            return Mathf.Exp(-cfg.dustAttenuationK * tau) / Mathf.Exp(-cfg.dustAttenuationK * cfg.clearSkyOpticalDepth);
        }

        public void Tick(int hourOfSol)
        {
            HourOfSol = hourOfSol;
            OpticalDepth = DustStormActive ? Mathf.Max(cfg.clearSkyOpticalDepth, StormOpticalDepth) : cfg.clearSkyOpticalDepth;
            DaylightFactor = Daylight(hourOfSol, cfg.sunriseHour, cfg.sunsetHour);
            DustTransmission = Mathf.Min(1f, TransmissionFor(OpticalDepth));
        }

        /// <summary>Approximate one-way light-time delay to Earth in minutes.</summary>
        public float EarthSignalDelayMinutes(int sol)
        {
            float au = cfg.earthMarsDistanceStartAu + cfg.earthMarsDistanceChangePerSol * (sol - 1);
            return au * 149597870.7f / 299792.458f / 60f;
        }
    }
}
