// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>References to the animated/stateful parts of a building model.</summary>
    public class BuildingRig
    {
        public Transform Root;
        public Transform Body;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        public readonly List<Material[]> OriginalMaterials = new List<Material[]>();
        public Renderer StatusLamp;
        public Transform SolarPivot;
        public Transform Spinner;
        public Transform Drill;
        public readonly List<Renderer> Glow = new List<Renderer>();
        public readonly List<Transform> Plants = new List<Transform>();
        public Transform Regolith;
        public readonly List<Renderer> ChargeBars = new List<Renderer>();
        public Light PointLight;
        public ParticleSystem Vent;
        public Vector3 Size;
    }

    /// <summary>Builds the stylized low-poly model for each building type from procedural meshes.</summary>
    public static class BuildingVisualFactory
    {
        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Action<MeshBuilder> build)
        {
            if (meshCache.TryGetValue(key, out var m) && m != null) return m;
            var mb = new MeshBuilder();
            build(mb);
            m = mb.ToMesh(key, smoothingAngle: 62f, autoUv: true, uvScale: 0.5f);
            meshCache[key] = m;
            return m;
        }

        static Renderer Part(BuildingRig rig, Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Quaternion? rot = null, Vector3? scale = null, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale ?? Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            rig.Renderers.Add(r);
            rig.OriginalMaterials.Add(r.sharedMaterials);
            return r;
        }

        static Mesh BoxMesh => Cached("box", mb => mb.Box(Vector3.zero, Vector3.one));
        static Mesh Cyl(int seg) => Cached("cyl" + seg, mb => mb.Cylinder(Vector3.zero, 0.5f, 0.5f, 1f, seg, true, true));
        static Mesh Cone(int seg, float top) => Cached($"cone{seg}_{top}", mb => mb.Cylinder(Vector3.zero, 0.5f, 0.5f * top, 1f, seg, true, true));
        static Mesh DomeMesh(int seg, int rings) => Cached($"dome{seg}_{rings}", mb => mb.Dome(Vector3.zero, 0.5f, 1f, seg, rings));
        static Mesh Tunnel(int seg) => Cached("tunnel" + seg, mb => mb.CylinderZ(Vector3.zero, 0.5f, 1f, seg, true, 180f));
        static Mesh RingMesh => Cached("ring", mb => mb.Ring(Vector3.zero, 0.42f, 0.5f, 32));

        public static BuildingRig Create(BuildingDefinition def, Transform parent, VisualTheme t, Vector2Int footprint)
        {
            var rig = new BuildingRig();
            var root = new GameObject(def.displayName).transform;
            root.SetParent(parent, false);
            rig.Root = root;
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            rig.Body = body;
            rig.Size = new Vector3(footprint.x * MarsTerrain.CellSize, 0, footprint.y * MarsTerrain.CellSize);

            switch (def.type)
            {
                case BuildingType.Lander: BuildLander(rig, body, t); break;
                case BuildingType.Habitat: BuildHabitat(rig, body, t); break;
                case BuildingType.SolarArray: BuildSolar(rig, body, t); break;
                case BuildingType.Battery: BuildBattery(rig, body, t); break;
                case BuildingType.OxygenGenerator: BuildOxygen(rig, body, t); break;
                case BuildingType.Greenhouse: BuildGreenhouse(rig, body, t); break;
                case BuildingType.IceDrill: BuildDrill(rig, body, t); break;
            }
            return rig;
        }

        static void Pad(BuildingRig rig, Transform b, VisualTheme t, float sx, float sz)
        {
            Part(rig, b, "Pad", BoxMesh, t.metalDark, new Vector3(0, 0.05f, 0), null, new Vector3(sx - 0.3f, 0.18f, sz - 0.3f), false);
        }

        static void Lamp(BuildingRig rig, Transform b, VisualTheme t, Vector3 pos)
        {
            Part(rig, b, "LampPost", Cyl(6), t.metalDark, pos - Vector3.up * 0.5f, null, new Vector3(0.08f, 0.5f, 0.08f));
            rig.StatusLamp = Part(rig, b, "StatusLamp", Cyl(8), t.statusLamp, pos, null, new Vector3(0.28f, 0.22f, 0.28f), false);
        }

        static void BuildLander(BuildingRig rig, Transform b, VisualTheme t)
        {
            // Legs
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Part(rig, b, "Leg", BoxMesh, t.metalLight, dir * 2.1f + Vector3.up * 0.9f, Quaternion.LookRotation(dir) * Quaternion.Euler(28f, 0, 0), new Vector3(0.18f, 0.18f, 2.2f));
                Part(rig, b, "Foot", Cyl(8), t.metalDark, dir * 2.7f, null, new Vector3(0.7f, 0.12f, 0.7f));
            }
            Part(rig, b, "Base", Cone(8, 0.86f), t.hullWhite, new Vector3(0, 0.9f, 0), Quaternion.Euler(0, 22.5f, 0), new Vector3(4.6f, 1.3f, 4.6f));
            Part(rig, b, "Band", Cyl(8), t.accentOrange, new Vector3(0, 2.15f, 0), Quaternion.Euler(0, 22.5f, 0), new Vector3(4.05f, 0.35f, 4.05f));
            Part(rig, b, "Upper", Cone(8, 0.62f), t.hullWhite, new Vector3(0, 2.45f, 0), Quaternion.Euler(0, 22.5f, 0), new Vector3(3.9f, 1.8f, 3.9f));
            rig.Glow.Add(Part(rig, b, "Windows", Cyl(8), t.glassGlow, new Vector3(0, 3.0f, 0), Quaternion.Euler(0, 22.5f, 0), new Vector3(3.35f, 0.28f, 3.35f), false));
            Part(rig, b, "Cap", DomeMesh(8, 2), t.hullWhite, new Vector3(0, 4.22f, 0), Quaternion.Euler(0, 22.5f, 0), new Vector3(2.4f, 0.7f, 2.4f));
            // Antenna dish
            Part(rig, b, "Mast", Cyl(6), t.metalLight, new Vector3(0.6f, 4.5f, 0.4f), null, new Vector3(0.1f, 1.4f, 0.1f));
            Part(rig, b, "Dish", DomeMesh(10, 2), t.hullWhite, new Vector3(0.6f, 6.0f, 0.4f), Quaternion.Euler(150f, 30f, 0), new Vector3(1.4f, 0.35f, 1.4f));
            // Ladder and hatch
            Part(rig, b, "Hatch", BoxMesh, t.accentOrange, new Vector3(0, 1.4f, -2.05f), null, new Vector3(0.9f, 1.1f, 0.15f));
            Part(rig, b, "Ladder", BoxMesh, t.metalDark, new Vector3(0, 0.45f, -2.35f), Quaternion.Euler(-15f, 0, 0), new Vector3(0.6f, 1.1f, 0.08f));
            Lamp(rig, b, t, new Vector3(-1.2f, 5.0f, -0.6f));
            AddLight(rig, b, new Vector3(0, 3.2f, -2.8f), new Color(1f, 0.75f, 0.45f), 9f);
        }

        static void BuildHabitat(BuildingRig rig, Transform b, VisualTheme t)
        {
            Pad(rig, b, t, 6f, 6f);
            var berm = Part(rig, b, "RegolithBerm", DomeMesh(10, 3), t.regolith, new Vector3(0, 0.1f, 0), null, new Vector3(5.9f, 0.01f, 5.9f));
            rig.Regolith = berm.transform;
            Part(rig, b, "Ring", Cyl(12), t.metalDark, new Vector3(0, 0.15f, 0), null, new Vector3(5.2f, 0.5f, 5.2f));
            Part(rig, b, "Dome", DomeMesh(12, 4), t.hullWhite, new Vector3(0, 0.6f, 0), null, new Vector3(5.0f, 2.5f, 5.0f));
            rig.Glow.Add(Part(rig, b, "WindowStrip", Cyl(12), t.glassGlow, new Vector3(0, 1.2f, 0), null, new Vector3(4.82f, 0.22f, 4.82f), false));
            Part(rig, b, "Airlock", BoxMesh, t.hullWhite, new Vector3(0, 0.9f, -2.6f), null, new Vector3(1.4f, 1.5f, 1.6f));
            Part(rig, b, "Door", BoxMesh, t.accentOrange, new Vector3(0, 0.9f, -3.42f), null, new Vector3(0.85f, 1.15f, 0.08f));
            Part(rig, b, "Hatch", Cyl(8), t.metalLight, new Vector3(0, 3.0f, 0), null, new Vector3(0.9f, 0.25f, 0.9f));
            Lamp(rig, b, t, new Vector3(1.8f, 3.0f, -1.6f));
            AddLight(rig, b, new Vector3(0, 2.2f, -3.8f), new Color(1f, 0.75f, 0.45f), 8f);
        }

        static void BuildSolar(BuildingRig rig, Transform b, VisualTheme t)
        {
            Pad(rig, b, t, 4f, 6f);
            Part(rig, b, "PostA", Cyl(6), t.metalLight, new Vector3(0, 0, -1.6f), null, new Vector3(0.22f, 1.2f, 0.22f));
            Part(rig, b, "PostB", Cyl(6), t.metalLight, new Vector3(0, 0, 1.6f), null, new Vector3(0.22f, 1.2f, 0.22f));
            var pivot = new GameObject("Tracker").transform;
            pivot.SetParent(b, false);
            pivot.localPosition = new Vector3(0, 1.3f, 0);
            rig.SolarPivot = pivot;
            Part(rig, pivot, "Torque tube", Cyl(6), t.metalDark, new Vector3(0, 0, -2.8f), Quaternion.Euler(90, 0, 0), new Vector3(0.14f, 5.6f, 0.14f));
            Part(rig, pivot, "Frame", BoxMesh, t.metalLight, new Vector3(0, -0.03f, 0), null, new Vector3(3.7f, 0.08f, 5.6f));
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 2; j++)
                    Part(rig, pivot, "Cell", BoxMesh, t.solarCell, new Vector3(-0.9f + j * 1.8f, 0.03f, -2.1f + i * 1.4f), null, new Vector3(1.7f, 0.06f, 1.3f));
            Lamp(rig, b, t, new Vector3(1.7f, 0.9f, -2.6f));
        }

        static void BuildBattery(BuildingRig rig, Transform b, VisualTheme t)
        {
            Pad(rig, b, t, 4f, 4f);
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 2; j++)
                {
                    var p = new Vector3(-1.1f + i * 1.1f, 0.15f, -0.65f + j * 1.3f);
                    Part(rig, b, "Cell", BoxMesh, t.metalDark, p + Vector3.up * 0.7f, null, new Vector3(0.9f, 1.4f, 1.0f));
                    Part(rig, b, "Cap", BoxMesh, t.batteryYellow, p + Vector3.up * 1.45f, null, new Vector3(0.92f, 0.12f, 1.02f));
                    rig.ChargeBars.Add(Part(rig, b, "Charge", BoxMesh, t.emissiveCyan, p + new Vector3(0, 0.75f, j == 0 ? -0.51f : 0.51f), null, new Vector3(0.5f, 0.9f, 0.04f), false));
                }
            Part(rig, b, "Conduit", BoxMesh, t.metalLight, new Vector3(0, 0.3f, 0), null, new Vector3(3.4f, 0.15f, 0.25f));
            Lamp(rig, b, t, new Vector3(1.6f, 2.0f, -1.5f));
        }

        static void BuildOxygen(BuildingRig rig, Transform b, VisualTheme t)
        {
            Pad(rig, b, t, 4f, 4f);
            Part(rig, b, "Machine", BoxMesh, t.hullWhite, new Vector3(-0.5f, 0.85f, 0), null, new Vector3(2.0f, 1.5f, 2.6f));
            Part(rig, b, "Stripe", BoxMesh, t.emissiveCyan, new Vector3(-0.5f, 1.3f, -1.31f), null, new Vector3(1.6f, 0.12f, 0.03f), false);
            rig.Glow.Add(rig.Renderers[rig.Renderers.Count - 1]);
            Part(rig, b, "FanHousing", Cyl(10), t.metalDark, new Vector3(-0.5f, 1.6f, 0), null, new Vector3(1.3f, 0.25f, 1.3f));
            var fan = new GameObject("Fan").transform;
            fan.SetParent(b, false);
            fan.localPosition = new Vector3(-0.5f, 1.88f, 0);
            rig.Spinner = fan;
            Part(rig, fan, "BladeA", BoxMesh, t.metalLight, Vector3.zero, null, new Vector3(1.1f, 0.04f, 0.18f));
            Part(rig, fan, "BladeB", BoxMesh, t.metalLight, Vector3.zero, Quaternion.Euler(0, 90, 0), new Vector3(1.1f, 0.04f, 0.18f));
            for (int i = 0; i < 2; i++)
            {
                var p = new Vector3(1.2f, 0.15f, -0.7f + i * 1.4f);
                Part(rig, b, "Tank", Cyl(10), t.tankBlue, p, null, new Vector3(0.95f, 2.0f, 0.95f));
                Part(rig, b, "TankTop", DomeMesh(10, 2), t.tankBlue, p + Vector3.up * 2.0f, null, new Vector3(0.95f, 0.35f, 0.95f));
                Part(rig, b, "Pipe", Cyl(6), t.metalLight, new Vector3(0.45f, 1.6f, p.z), Quaternion.Euler(0, 0, 90), new Vector3(0.12f, 0.6f, 0.12f));
            }
            Lamp(rig, b, t, new Vector3(-1.6f, 2.3f, -1.5f));
            rig.Vent = CreateVent(b, t, new Vector3(-0.5f, 2.0f, 0), new Color(0.85f, 0.95f, 1f, 0.5f));
        }

        static void BuildGreenhouse(BuildingRig rig, Transform b, VisualTheme t)
        {
            Pad(rig, b, t, 6f, 8f);
            Part(rig, b, "Base", BoxMesh, t.metalDark, new Vector3(0, 0.3f, 0), null, new Vector3(5.2f, 0.4f, 7.4f));
            for (int i = 0; i < 3; i++)
            {
                var bed = new Vector3(-1.5f + i * 1.5f, 0.6f, 0);
                Part(rig, b, "Bed", BoxMesh, t.regolith, bed, null, new Vector3(0.9f, 0.25f, 6.4f));
                for (int k = 0; k < 5; k++)
                {
                    var plantPos = bed + new Vector3(0, 0.12f, -2.6f + k * 1.3f);
                    var plant = Part(rig, b, "Plant", DomeMesh(6, 2), t.plant, plantPos, Quaternion.Euler(0, k * 37f, 0), new Vector3(0.75f, 0.6f, 0.75f));
                    rig.Plants.Add(plant.transform);
                }
            }
            for (int k = 0; k < 4; k++)
                Part(rig, b, "Rib", Cached("rib", mb => mb.CylinderZ(Vector3.zero, 0.5f, 1f, 10, false, 180f)), t.metalLight, new Vector3(0, 0.5f, -3.4f + k * 2.27f), null, new Vector3(5.3f, 5.6f, 0.12f));
            var glass = Part(rig, b, "Glass", Tunnel(12), t.greenhouseGlass, new Vector3(0, 0.5f, 0), null, new Vector3(5.1f, 5.4f, 7.2f), false);
            rig.Glow.Add(glass);
            Part(rig, b, "EndWall", BoxMesh, t.hullWhite, new Vector3(0, 1.2f, -3.75f), null, new Vector3(2.0f, 1.8f, 0.3f));
            Part(rig, b, "Door", BoxMesh, t.accentOrange, new Vector3(0, 1.0f, -3.92f), null, new Vector3(0.8f, 1.2f, 0.06f));
            Lamp(rig, b, t, new Vector3(2.4f, 2.0f, -3.4f));
            AddLight(rig, b, new Vector3(0, 2.0f, 0), new Color(0.9f, 0.4f, 1f), 7f);
        }

        static void BuildDrill(BuildingRig rig, Transform b, VisualTheme t)
        {
            Pad(rig, b, t, 4f, 4f);
            for (int i = 0; i < 3; i++)
            {
                var dir = Quaternion.Euler(0, i * 120f, 0) * Vector3.forward;
                Part(rig, b, "TowerLeg", BoxMesh, t.accentOrange, dir * 0.75f + Vector3.up * 1.6f, Quaternion.LookRotation(-dir) * Quaternion.Euler(-78f, 0, 0), new Vector3(0.16f, 0.16f, 3.4f));
            }
            Part(rig, b, "Head", BoxMesh, t.metalDark, new Vector3(0, 3.3f, 0), null, new Vector3(0.7f, 0.5f, 0.7f));
            var drill = new GameObject("Drill").transform;
            drill.SetParent(b, false);
            drill.localPosition = new Vector3(0, 0.1f, 0);
            rig.Drill = drill;
            Part(rig, drill, "Bit", Cyl(6), t.metalLight, Vector3.zero, null, new Vector3(0.22f, 3.1f, 0.22f));
            Part(rig, drill, "Flute", BoxMesh, t.metalDark, new Vector3(0, 1.2f, 0), Quaternion.Euler(0, 45, 0), new Vector3(0.36f, 0.12f, 0.08f));
            Part(rig, b, "Tank", Cyl(10), t.tankBlue, new Vector3(1.2f, 0.15f, 1.0f), null, new Vector3(0.9f, 1.3f, 0.9f));
            Part(rig, b, "Heater", BoxMesh, t.hullWhite, new Vector3(-1.1f, 0.6f, 1.0f), null, new Vector3(1.0f, 0.9f, 1.0f));
            Lamp(rig, b, t, new Vector3(-1.4f, 1.6f, -1.4f));
            rig.Vent = CreateVent(b, t, new Vector3(0, 0.2f, 0), new Color(0.75f, 0.42f, 0.26f, 0.6f));
        }

        static void AddLight(BuildingRig rig, Transform b, Vector3 pos, Color color, float range)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(b, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = 0f;
            l.shadows = LightShadows.None;
            rig.PointLight = l;
        }

        public static ParticleSystem CreateVent(Transform parent, VisualTheme t, Vector3 pos, Color color)
        {
            var go = new GameObject("Vent");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = 2.2f;
            main.startSpeed = 0.6f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startColor = color;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var em = ps.emission;
            em.rateOverTime = 5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.2f;
            shape.rotation = new Vector3(-90f, 0, 0);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0.7f, 0), new GradientAlphaKey(0f, 1) });
            col.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = t.particle;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>A flat cyan ring used to highlight the selected building.</summary>
        public static GameObject CreateSelectionRing(Transform parent, VisualTheme t)
        {
            var go = new GameObject("SelectionRing");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = RingMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = t.selectionRing;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
