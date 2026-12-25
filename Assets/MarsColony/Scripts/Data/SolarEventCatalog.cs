// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>One curated record from NASA's DONKI Solar Energetic Particle (SEP) database.</summary>
    [Serializable]
    public class SolarEventRecord
    {
        public string sepId;
        public string date;
        public string strongestDetection;
        public string instruments;
        public string linkedActivity;
        public int severity; // 0 Moderate, 1 Strong, 2 Severe (gameplay tier derived from detections)
        public string link;

        public string SeverityName => severity switch { 2 => "Severe", 1 => "Strong", _ => "Moderate" };
    }

    [Serializable]
    public class SolarEventCatalogData
    {
        public string source;
        public string retrieved;
        public string note;
        public List<SolarEventRecord> events = new List<SolarEventRecord>();
    }

    public static class SolarEventCatalog
    {
        public static SolarEventCatalogData Load(TextAsset asset)
        {
            if (asset != null)
            {
                try
                {
                    var data = JsonUtility.FromJson<SolarEventCatalogData>(asset.text);
                    if (data != null && data.events != null && data.events.Count > 0) return data;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[SolarEventCatalog] Could not parse DONKI data: {e.Message}");
                }
            }
            Debug.LogWarning("[SolarEventCatalog] Using built-in fallback event.");
            return new SolarEventCatalogData
            {
                source = "NASA DONKI (fallback copy)",
                retrieved = "2026-11-14",
                events = new List<SolarEventRecord>
                {
                    new SolarEventRecord
                    {
                        sepId = "2024-05-11T02:10:00-SEP-001",
                        date = "2024-05-11",
                        strongestDetection = "GOES-P: SEISS >100 MeV",
                        instruments = "GOES-P: SEISS >100 MeV",
                        linkedActivity = "2024-05-11T01:10:00-FLR-001",
                        severity = 2,
                        link = "https://kauai.ccmc.gsfc.nasa.gov/DONKI/view/SEP/"
                    }
                }
            };
        }
    }
}
