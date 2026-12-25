// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Converts real time into fixed simulation ticks (1 tick = 1 Mars hour).
    /// The simulation itself never reads Time.deltaTime, which keeps it deterministic.
    /// </summary>
    public class SimulationClock : MonoBehaviour
    {
        public static readonly float[] Speeds = { 0f, 1f, 2f, 4f };

        [SerializeField] float secondsPerSolAt1x = 24f;
        [SerializeField] int hoursPerSol = 24;
        [Tooltip("Safety cap so a long frame never runs an unbounded number of ticks.")]
        [SerializeField] int maxTicksPerFrame = 8;

        public int SpeedIndex { get; private set; } = 1;
        public float Speed => Speeds[SpeedIndex];
        public bool Running { get; set; }
        /// <summary>0..1 progress towards the next tick (used for smooth sun motion).</summary>
        public float TickProgress => secondsPerHour <= 0 ? 0 : Mathf.Clamp01(accumulator / secondsPerHour);

        public event Action Tick;
        public event Action<int> SpeedChanged;

        float accumulator;
        float secondsPerHour;

        public void Configure(MissionConfig cfg)
        {
            secondsPerSolAt1x = cfg.secondsPerSolAt1x;
            hoursPerSol = cfg.hoursPerSol;
            secondsPerHour = secondsPerSolAt1x / hoursPerSol;
            accumulator = 0f;
        }

        void Awake() => secondsPerHour = secondsPerSolAt1x / Mathf.Max(1, hoursPerSol);

        public void SetSpeed(int index)
        {
            SpeedIndex = Mathf.Clamp(index, 0, Speeds.Length - 1);
            SpeedChanged?.Invoke(SpeedIndex);
        }

        public void TogglePause() => SetSpeed(SpeedIndex == 0 ? 1 : 0);

        void Update()
        {
            if (!Running || Speed <= 0f) return;
            accumulator += Time.unscaledDeltaTime * Speed;
            int ticks = 0;
            while (accumulator >= secondsPerHour && ticks < maxTicksPerFrame)
            {
                accumulator -= secondsPerHour;
                ticks++;
                Tick?.Invoke();
                if (!Running) { accumulator = 0f; break; }
            }
        }
    }
}
