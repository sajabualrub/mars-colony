// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Presents the simulated environment: sun path and colour over the sol, dust storm haze and
    /// particles, and a red tint during solar particle events. Purely visual.
    /// </summary>
    public class EnvironmentPresenter : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] Transform followTarget;
        [SerializeField] Color daySun = new Color(1f, 0.9f, 0.78f);
        [SerializeField] Color lowSun = new Color(1f, 0.55f, 0.3f);
        [SerializeField] Color dayFog = new Color(0.78f, 0.55f, 0.4f);
        [SerializeField] Color nightFog = new Color(0.08f, 0.07f, 0.1f);
        [SerializeField] Color stormFog = new Color(0.62f, 0.38f, 0.22f);
        [SerializeField] Color dayAmbient = new Color(0.62f, 0.48f, 0.42f);
        [SerializeField] Color nightAmbient = new Color(0.24f, 0.22f, 0.3f);

        ColonySimulation sim;
        SimulationClock clock;
        ParticleSystem dust;
        float stormBlend, radiationBlend, displayHour = 10f;
        Material skybox;

        public void Bind(ColonySimulation simulation, SimulationClock simClock, VisualTheme theme, Transform target)
        {
            sim = simulation;
            clock = simClock;
            followTarget = target;
            if (dust == null) dust = CreateDust(theme);
            skybox = RenderSettings.skybox;
        }

        public void SetSun(Light l) => sun = l;

        ParticleSystem CreateDust(VisualTheme theme)
        {
            var go = new GameObject("DustStormParticles");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(3f, 9f);
            main.startColor = new Color(0.8f, 0.5f, 0.3f, 0.18f);
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(120f, 14f, 120f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(9f, 14f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            vel.z = new ParticleSystem.MinMaxCurve(3f, 6f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = theme.particle;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float hour = 10f;
            float tau = 0.5f, transmission = 1f;
            bool sep = false;
            if (sim != null)
            {
                hour = sim.HourOfSol + (clock != null && clock.Running ? clock.TickProgress : 0f);
                tau = sim.Environment.OpticalDepth;
                transmission = sim.Environment.DustTransmission;
                sep = sim.Radiation.SepActive;
            }
            // Smooth wrap-around of the displayed hour.
            float diff = Mathf.DeltaAngle(displayHour * 15f, hour * 15f) / 15f;
            displayHour = Mathf.Repeat(displayHour + diff * Mathf.Min(1f, dt * 6f), 24f);

            float stormTarget = Mathf.Clamp01((tau - 0.6f) / 3.5f);
            stormBlend = Mathf.MoveTowards(stormBlend, stormTarget, dt * 0.5f);
            radiationBlend = Mathf.MoveTowards(radiationBlend, sep ? 1f : 0f, dt * 0.8f);

            int sunrise = sim != null ? sim.Config.sunriseHour : 6;
            int sunset = sim != null ? sim.Config.sunsetHour : 18;
            float dayT = Mathf.InverseLerp(sunrise - 0.5f, sunset + 0.5f, displayHour);
            float elevation = Mathf.Sin(dayT * Mathf.PI); // 0 at horizon, 1 at noon
            bool isDay = displayHour > sunrise - 0.5f && displayHour < sunset + 0.5f;

            if (sun != null)
            {
                float sunAngle = isDay ? Mathf.Lerp(8f, 65f, elevation) : -12f;
                float azimuth = Mathf.Lerp(-80f, 80f, dayT) + 150f;
                sun.transform.rotation = Quaternion.Euler(sunAngle, azimuth, 0);
                float intensity = isDay ? Mathf.Lerp(0.3f, 1.25f, Mathf.Sqrt(elevation)) * Mathf.Lerp(1f, transmission * 1.2f + 0.15f, stormBlend) : 0f;
                sun.intensity = Mathf.MoveTowards(sun.intensity, intensity, dt * 2f);
                var c = Color.Lerp(lowSun, daySun, Mathf.Sqrt(elevation));
                c = Color.Lerp(c, new Color(0.95f, 0.6f, 0.4f), stormBlend * 0.6f);
                sun.color = c;
            }

            float daylight = isDay ? Mathf.Clamp01(elevation * 1.6f) : 0f;
            var ambient = Color.Lerp(nightAmbient, dayAmbient, daylight);
            ambient = Color.Lerp(ambient, ambient * 0.75f + new Color(0.12f, 0.05f, 0.02f), stormBlend);
            ambient = Color.Lerp(ambient, ambient + new Color(0.18f, 0f, 0.05f), radiationBlend * 0.6f);
            RenderSettings.ambientLight = ambient;

            var fog = Color.Lerp(nightFog, dayFog, daylight);
            fog = Color.Lerp(fog, Color.Lerp(nightFog, stormFog, Mathf.Max(0.3f, daylight)), stormBlend);
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = Mathf.Lerp(90f, 25f, stormBlend);
            RenderSettings.fogEndDistance = Mathf.Lerp(240f, 110f, stormBlend);
            if (skybox != null && skybox.HasProperty("_Exposure"))
                skybox.SetFloat("_Exposure", Mathf.Lerp(0.25f, 1.15f, daylight) * Mathf.Lerp(1f, 0.6f, stormBlend));

            if (dust != null)
            {
                if (followTarget != null) dust.transform.position = new Vector3(followTarget.position.x, 6f, followTarget.position.z) - new Vector3(30f, 0, 10f);
                var em = dust.emission;
                em.rateOverTime = stormBlend * 90f;
            }
        }
    }
}
