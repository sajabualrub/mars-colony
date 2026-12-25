// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Scene view of one simulated building. Reads its BuildingState and animates the model
    /// (construction, solar tracking, status lamp, glow, crops, shielding). Holds no game logic.
    /// </summary>
    public class BuildingInstance : MonoBehaviour
    {
        public BuildingState State { get; private set; }
        BuildingRig rig;
        VisualTheme theme;
        ColonySimulation sim;
        MaterialPropertyBlock mpb;
        bool showingConstruction;
        float spawnTime;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public void Bind(BuildingState state, BuildingRig rig, VisualTheme theme, ColonySimulation sim)
        {
            State = state;
            this.rig = rig;
            this.theme = theme;
            this.sim = sim;
            mpb = new MaterialPropertyBlock();
            spawnTime = Time.time;

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.5f, 0);
            col.size = new Vector3(rig.Size.x * 0.95f, 3f, rig.Size.z * 0.95f);
            ApplyConstructionLook(!state.IsConstructed, force: true);
        }

        void ApplyConstructionLook(bool construction, bool force = false)
        {
            if (!force && construction == showingConstruction) return;
            showingConstruction = construction;
            for (int i = 0; i < rig.Renderers.Count; i++)
            {
                var r = rig.Renderers[i];
                if (r == null) continue;
                if (construction)
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = theme.construction;
                    r.sharedMaterials = mats;
                }
                else r.sharedMaterials = rig.OriginalMaterials[i];
            }
            if (!construction) spawnTime = Time.time;
        }

        void Update()
        {
            if (State == null) return;
            float dt = Time.deltaTime;
            bool built = State.IsConstructed;
            ApplyConstructionLook(!built);

            if (!built)
            {
                float p = Mathf.Lerp(0.12f, 1f, State.ConstructionProgress);
                rig.Body.localScale = new Vector3(1f, p, 1f);
            }
            else
            {
                // Small "pop" when construction completes.
                float t = Mathf.Clamp01((Time.time - spawnTime) / 0.35f);
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.06f;
                rig.Body.localScale = new Vector3(s, s, s);
            }

            bool running = built && (State.Status == BuildingStatus.Operational || State.Status == BuildingStatus.Growing || State.Status == BuildingStatus.Degraded);
            UpdateLamp(built);
            float speed = sim != null ? Time.timeScale : 1f;

            if (rig.SolarPivot != null && sim != null)
            {
                // Single-axis tracker: tilt east (morning) to west (evening), park flat at night.
                float hour = sim.HourOfSol + (sim.Environment.IsDaytime ? 0.5f : 0f);
                float target = 0f;
                if (sim.Environment.IsDaytime && State.Enabled && !State.Faulted)
                    target = Mathf.Lerp(-55f, 55f, Mathf.InverseLerp(sim.Config.sunriseHour, sim.Config.sunsetHour, hour));
                var e = rig.SolarPivot.localEulerAngles;
                float current = Mathf.DeltaAngle(0, e.z);
                rig.SolarPivot.localEulerAngles = new Vector3(0, 0, Mathf.MoveTowards(current, -target, 20f * dt));
            }
            if (rig.Spinner != null && running) rig.Spinner.Rotate(0, 400f * dt * speed, 0, Space.Self);
            if (rig.Drill != null && running)
            {
                rig.Drill.Rotate(0, 300f * dt, 0, Space.Self);
                var lp = rig.Drill.localPosition;
                lp.y = 0.1f + Mathf.Sin(Time.time * 1.3f) * 0.25f;
                rig.Drill.localPosition = lp;
            }
            if (rig.Vent != null)
            {
                if (running && !rig.Vent.isPlaying) rig.Vent.Play();
                else if (!running && rig.Vent.isPlaying) rig.Vent.Stop();
            }

            bool night = sim != null && !sim.Environment.IsDaytime;
            bool lit = built && (State.Powered || State.PowerDemandKw <= 0f) && !State.Faulted && State.Enabled;
            foreach (var g in rig.Glow) if (g != null) g.enabled = lit;
            if (rig.PointLight != null)
            {
                float target = lit ? (night ? 2.2f : 0.6f) : 0f;
                rig.PointLight.intensity = Mathf.MoveTowards(rig.PointLight.intensity, target, dt * 4f);
            }

            if (rig.Plants.Count > 0)
            {
                float g = State.Def.growthDelayHours > 0 ? Mathf.Clamp01(State.GrowthHours / State.Def.growthDelayHours) : 1f;
                float s = built ? Mathf.Lerp(0.15f, 1f, g) : 0.05f;
                foreach (var p in rig.Plants)
                    p.localScale = Vector3.Lerp(p.localScale, new Vector3(0.75f * s, 0.6f * s + 0.02f, 0.75f * s), dt * 2f);
            }

            if (rig.Regolith != null)
            {
                float target = State.ShieldingLevel <= 0 ? 0.01f : 1.2f + State.ShieldingLevel * 0.55f;
                var sc = rig.Regolith.localScale;
                sc.y = Mathf.MoveTowards(sc.y, target, dt * 1.5f);
                float w = 5.9f + State.ShieldingLevel * 0.35f;
                sc.x = sc.z = Mathf.MoveTowards(sc.x, w, dt);
                rig.Regolith.localScale = sc;
            }

            if (rig.ChargeBars.Count > 0 && sim != null)
            {
                float frac = sim.Resources.Fraction(ResourceType.Energy);
                int lit2 = Mathf.RoundToInt(frac * rig.ChargeBars.Count);
                for (int i = 0; i < rig.ChargeBars.Count; i++)
                    if (rig.ChargeBars[i] != null) rig.ChargeBars[i].enabled = built && i < lit2;
            }
        }

        void UpdateLamp(bool built)
        {
            if (rig.StatusLamp == null) return;
            Color c;
            switch (State.Status)
            {
                case BuildingStatus.Operational: c = new Color(0.2f, 1f, 0.35f); break;
                case BuildingStatus.Growing: c = new Color(0.55f, 1f, 0.3f); break;
                case BuildingStatus.Degraded:
                case BuildingStatus.MissingInput:
                case BuildingStatus.WaitingForCrew: c = new Color(1f, 0.8f, 0.1f); break;
                case BuildingStatus.NoPower:
                case BuildingStatus.Faulted: c = (Mathf.Repeat(Time.time, 0.8f) < 0.4f) ? new Color(1f, 0.1f, 0.05f) : new Color(0.25f, 0.02f, 0.01f); break;
                case BuildingStatus.UnderConstruction: c = (Mathf.Repeat(Time.time, 1f) < 0.5f) ? new Color(1f, 0.55f, 0.1f) : new Color(0.3f, 0.15f, 0.02f); break;
                default: c = new Color(0.35f, 0.35f, 0.38f); break;
            }
            rig.StatusLamp.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, c);
            mpb.SetColor(EmissionId, c * 2.5f);
            rig.StatusLamp.SetPropertyBlock(mpb);
        }
    }
}
