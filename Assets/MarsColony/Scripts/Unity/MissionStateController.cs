// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using UnityEngine;

namespace MarsColony
{
    /// <summary>Small state machine for the top-level game flow.</summary>
    public class MissionStateController
    {
        public MissionState State { get; private set; } = MissionState.MainMenu;
        public event Action<MissionState, MissionState> Changed;

        static bool Allowed(MissionState from, MissionState to)
        {
            switch (to)
            {
                case MissionState.MainMenu: return true;
                case MissionState.Briefing: return from == MissionState.MainMenu || from == MissionState.Debrief;
                case MissionState.Playing: return from == MissionState.Briefing || from == MissionState.EventModal || from == MissionState.Debrief || from == MissionState.Playing;
                case MissionState.EventModal: return from == MissionState.Playing;
                case MissionState.Debrief: return from == MissionState.Playing || from == MissionState.EventModal;
                default: return false;
            }
        }

        public bool TrySet(MissionState next)
        {
            if (!Allowed(State, next))
            {
                Debug.LogWarning($"[MissionState] Ignored invalid transition {State} -> {next}");
                return false;
            }
            var prev = State;
            State = next;
            Changed?.Invoke(prev, next);
            return true;
        }
    }
}
