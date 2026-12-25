// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;

namespace MarsColony
{
    /// <summary>Shared materials for the procedural art. Created as assets by the scene builder.</summary>
    [CreateAssetMenu(menuName = "Mars Colony/Visual Theme", fileName = "VisualTheme")]
    public class VisualTheme : ScriptableObject
    {
        public Material terrain;
        public Material rock;
        public Material hullWhite;
        public Material accentOrange;
        public Material metalDark;
        public Material metalLight;
        public Material solarCell;
        public Material glassGlow;
        public Material greenhouseGlass;
        public Material plant;
        public Material emissiveWarm;
        public Material emissiveCyan;
        public Material statusLamp;
        public Material regolith;
        public Material tankBlue;
        public Material batteryYellow;
        public Material ghostValid;
        public Material ghostInvalid;
        public Material construction;
        public Material selectionRing;
        public Material particle;
        public Material gridOverlay;
        public Material suitFabric;
        public Material visorGold;

        public static Material MakeLit(string name, Color color, float smoothness = 0.3f, float metallic = 0f, Color? emission = null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return m;
        }

        public static Material MakeTransparent(string name, Color color, Color? emission = null, bool unlit = false)
        {
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Smoothness", 0.8f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            return m;
        }

        public static Material MakeParticle(string name)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var m = new Material(shader) { name = name };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetColor("_BaseColor", Color.white);
            return m;
        }

        /// <summary>Fills any missing material with a runtime-generated fallback (editor convenience).</summary>
        public void EnsureMaterials()
        {
            if (!terrain) terrain = MakeLit("Terrain", Color.white, 0.1f);
            if (!rock) rock = MakeLit("Rock", new Color(0.4f, 0.27f, 0.2f), 0.12f);
            if (!hullWhite) hullWhite = MakeLit("HullWhite", new Color(0.86f, 0.86f, 0.84f), 0.45f, 0.05f);
            if (!accentOrange) accentOrange = MakeLit("AccentOrange", new Color(0.86f, 0.42f, 0.14f), 0.35f);
            if (!metalDark) metalDark = MakeLit("MetalDark", new Color(0.18f, 0.19f, 0.22f), 0.6f, 0.7f);
            if (!metalLight) metalLight = MakeLit("MetalLight", new Color(0.62f, 0.64f, 0.68f), 0.6f, 0.8f);
            if (!solarCell) solarCell = MakeLit("SolarCell", new Color(0.12f, 0.16f, 0.32f), 0.85f, 0.5f);
            if (!glassGlow) glassGlow = MakeLit("WindowGlow", new Color(1f, 0.85f, 0.55f), 0.9f, 0f, new Color(2.2f, 1.6f, 0.8f));
            if (!greenhouseGlass) greenhouseGlass = MakeTransparent("GreenhouseGlass", new Color(0.72f, 0.86f, 1f, 0.22f), new Color(0.28f, 0.05f, 0.4f));
            if (!plant) plant = MakeLit("Plant", new Color(0.25f, 0.75f, 0.25f), 0.3f, 0f, new Color(0.02f, 0.12f, 0.02f));
            if (!emissiveWarm) emissiveWarm = MakeLit("LightWarm", new Color(1f, 0.7f, 0.4f), 0.5f, 0f, new Color(3f, 1.8f, 0.8f));
            if (!emissiveCyan) emissiveCyan = MakeLit("LightCyan", new Color(0.4f, 0.9f, 1f), 0.5f, 0f, new Color(0.6f, 2.4f, 3f));
            if (!statusLamp) statusLamp = MakeLit("StatusLamp", Color.green, 0.5f, 0f, Color.green);
            if (!regolith) regolith = MakeLit("Regolith", new Color(0.5f, 0.33f, 0.23f), 0.05f);
            if (!tankBlue) tankBlue = MakeLit("TankBlue", new Color(0.55f, 0.75f, 0.92f), 0.6f, 0.2f);
            if (!batteryYellow) batteryYellow = MakeLit("BatteryYellow", new Color(0.85f, 0.68f, 0.2f), 0.35f);
            if (!ghostValid) ghostValid = MakeTransparent("GhostValid", new Color(0.2f, 1f, 0.45f, 0.4f), new Color(0.1f, 0.8f, 0.3f), true);
            if (!ghostInvalid) ghostInvalid = MakeTransparent("GhostInvalid", new Color(1f, 0.15f, 0.1f, 0.45f), new Color(0.9f, 0.1f, 0.05f), true);
            if (!construction) construction = MakeTransparent("Construction", new Color(1f, 0.65f, 0.2f, 0.45f), new Color(0.6f, 0.3f, 0.05f), true);
            if (!selectionRing) selectionRing = MakeLit("SelectionRing", new Color(0.3f, 0.95f, 1f), 0.5f, 0f, new Color(0.5f, 2.5f, 3f));
            if (!particle) particle = MakeParticle("Particle");
            if (!gridOverlay) gridOverlay = MakeTransparent("GridOverlay", new Color(1f, 0.9f, 0.8f, 0.06f), null, true);
            if (!suitFabric) suitFabric = MakeLit("SuitFabric", new Color(0.9f, 0.9f, 0.87f), 0.25f);
            if (!visorGold) visorGold = MakeLit("VisorGold", new Color(0.85f, 0.62f, 0.2f), 0.95f, 1f, new Color(0.12f, 0.07f, 0.01f));
        }
    }
}
