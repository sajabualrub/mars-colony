// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Central store for colony resources. Tracks per-hour production/consumption and
    /// keeps an hourly history used by the HUD, advisor projections and the debrief.
    /// </summary>
    public class ResourceManager
    {
        const int N = ResourceTypes.Count;
        const int RollingHours = 24;

        readonly float[] amounts = new float[N];
        readonly float[] baseCapacity = new float[N];
        readonly float[] bonusCapacity = new float[N];
        readonly float[] producedThisHour = new float[N];
        readonly float[] consumedThisHour = new float[N];
        readonly Queue<float[]> recentProduced = new Queue<float[]>();
        readonly Queue<float[]> recentConsumed = new Queue<float[]>();
        readonly float[] minAmounts = new float[N];

        public readonly List<float[]> HourlyHistory = new List<float[]>();
        public event Action Changed;

        public ResourceManager(GameDatabase db)
        {
            for (int i = 0; i < N; i++)
            {
                var def = db != null ? db.GetResource((ResourceType)i) : null;
                baseCapacity[i] = def != null ? def.baseCapacity : 100f;
                amounts[i] = def != null ? Mathf.Min(def.initialAmount, def.baseCapacity) : 50f;
                minAmounts[i] = amounts[i];
            }
        }

        public float Get(ResourceType t) => amounts[(int)t];
        public float Capacity(ResourceType t) => baseCapacity[(int)t] + bonusCapacity[(int)t];
        public float Fraction(ResourceType t) { float c = Capacity(t); return c <= 0 ? 0 : amounts[(int)t] / c; }
        public float MinRecorded(ResourceType t) => minAmounts[(int)t];

        public void SetBonusCapacity(ResourceType t, float bonus)
        {
            bonusCapacity[(int)t] = Mathf.Max(0f, bonus);
            amounts[(int)t] = Mathf.Min(amounts[(int)t], Capacity(t));
        }

        /// <summary>Adds up to capacity. Returns the amount actually stored.</summary>
        public float Add(ResourceType t, float amount)
        {
            if (amount <= 0f) return 0f;
            int i = (int)t;
            float space = Mathf.Max(0f, Capacity(t) - amounts[i]);
            float added = Mathf.Min(space, amount);
            amounts[i] += added;
            producedThisHour[i] += added;
            return added;
        }

        public bool Has(ResourceType t, float amount) => amounts[(int)t] + 1e-5f >= amount;

        /// <summary>Consumes the full amount or nothing.</summary>
        public bool TryConsume(ResourceType t, float amount)
        {
            if (amount <= 0f) return true;
            if (!Has(t, amount)) return false;
            int i = (int)t;
            amounts[i] = Mathf.Max(0f, amounts[i] - amount);
            consumedThisHour[i] += amount;
            return true;
        }

        /// <summary>Consumes as much as available. Returns the amount consumed.</summary>
        public float ConsumeUpTo(ResourceType t, float amount)
        {
            if (amount <= 0f) return 0f;
            int i = (int)t;
            float taken = Mathf.Min(amounts[i], amount);
            amounts[i] -= taken;
            consumedThisHour[i] += taken;
            return taken;
        }

        public void BeginHour()
        {
            Array.Clear(producedThisHour, 0, N);
            Array.Clear(consumedThisHour, 0, N);
        }

        public void EndHour()
        {
            recentProduced.Enqueue((float[])producedThisHour.Clone());
            recentConsumed.Enqueue((float[])consumedThisHour.Clone());
            while (recentProduced.Count > RollingHours) recentProduced.Dequeue();
            while (recentConsumed.Count > RollingHours) recentConsumed.Dequeue();
            for (int i = 0; i < N; i++) minAmounts[i] = Mathf.Min(minAmounts[i], amounts[i]);
            HourlyHistory.Add((float[])amounts.Clone());
            Changed?.Invoke();
        }

        public void NotifyChanged() => Changed?.Invoke();

        public float ProducedLastSol(ResourceType t) { float s = 0; foreach (var h in recentProduced) s += h[(int)t]; return s; }
        public float ConsumedLastSol(ResourceType t) { float s = 0; foreach (var h in recentConsumed) s += h[(int)t]; return s; }
        public int RecordedHours => recentProduced.Count;

        /// <summary>Average net change per hour over the last (up to) 24 hours.</summary>
        public float NetPerHour(ResourceType t)
        {
            int n = recentProduced.Count;
            if (n == 0) return 0f;
            return (ProducedLastSol(t) - ConsumedLastSol(t)) / n;
        }

        public float NetPerSol(ResourceType t, int hoursPerSol = 24) => NetPerHour(t) * hoursPerSol;

        /// <summary>Hours until empty at the current average rate, or +infinity if not decreasing.</summary>
        public float HoursUntilEmpty(ResourceType t)
        {
            float net = NetPerHour(t);
            if (net >= -1e-4f) return float.PositiveInfinity;
            return amounts[(int)t] / -net;
        }
    }
}
