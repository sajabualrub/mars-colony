// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>Animated joints of one astronaut model.</summary>
    public class AstronautRig
    {
        public Transform Root, Body, Hips, LegL, LegR, ArmL, ArmR, Head;
        public readonly List<Renderer> Renderers = new List<Renderer>();
        public ParticleSystem Sparks;
    }

    /// <summary>
    /// Builds a stylised but realistically proportioned spacesuit figure from procedural meshes:
    /// suit, life-support backpack, chest display, helmet with gold sun visor and lamps,
    /// and coloured leg stripes to tell the crew apart (as real NASA suits do).
    /// </summary>
    public static class AstronautFactory
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        static Mesh M(string key, System.Action<MeshBuilder> build)
        {
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            var mb = new MeshBuilder();
            build(mb);
            m = mb.ToMesh("Astro_" + key, smoothingAngle: 70f, autoUv: true, uvScale: 0.3f);
            cache[key] = m;
            return m;
        }

        static Mesh Box => M("box", mb => mb.Box(Vector3.zero, Vector3.one));
        static Mesh Cyl => M("cyl", mb => mb.Cylinder(Vector3.zero, 0.5f, 0.5f, 1f, 12, true, true));
        static Mesh Taper => M("taper", mb => mb.Cylinder(Vector3.zero, 0.5f, 0.42f, 1f, 12, true, true));
        static Mesh Dome => M("dome", mb => mb.Dome(Vector3.zero, 0.5f, 1f, 14, 5));

        static Renderer Part(AstronautRig rig, Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            rig.Renderers.Add(r);
            return r;
        }

        static Transform Joint(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        public static AstronautRig Create(Transform parent, VisualTheme t, Material stripe, float scale = 1.3f)
        {
            var rig = new AstronautRig();
            var root = new GameObject("Astronaut").transform;
            root.SetParent(parent, false);
            rig.Root = root;
            var body = Joint(root, "Body", Vector3.zero);
            body.localScale = Vector3.one * scale;
            rig.Body = body;
            var suit = t.suitFabric != null ? t.suitFabric : t.hullWhite;

            // Legs (pivot at the hip so they can swing while walking).
            rig.Hips = Joint(body, "Hips", new Vector3(0, 0.92f, 0));
            rig.LegL = Joint(rig.Hips, "LegL", new Vector3(-0.11f, 0, 0));
            rig.LegR = Joint(rig.Hips, "LegR", new Vector3(0.11f, 0, 0));
            foreach (var leg in new[] { rig.LegL, rig.LegR })
            {
                Part(rig, leg, "Thigh", Taper, suit, new Vector3(0, -0.45f, 0), new Vector3(0.19f, 0.45f, 0.2f));
                Part(rig, leg, "Shin", Taper, suit, new Vector3(0, -0.84f, 0), new Vector3(0.17f, 0.4f, 0.18f));
                Part(rig, leg, "Stripe", Cyl, stripe, new Vector3(0, -0.3f, 0), new Vector3(0.2f, 0.06f, 0.21f));
                Part(rig, leg, "Boot", Box, t.metalDark, new Vector3(0, -0.88f, 0.04f), new Vector3(0.17f, 0.1f, 0.28f));
            }

            // Torso, hard upper torso and chest display.
            Part(rig, body, "Waist", Cyl, t.metalLight, new Vector3(0, 0.9f, 0), new Vector3(0.36f, 0.08f, 0.3f));
            Part(rig, body, "Torso", Taper, suit, new Vector3(0, 0.97f, 0), new Vector3(0.44f, 0.6f, 0.34f));
            Part(rig, body, "Chest", Box, t.metalDark, new Vector3(0, 1.32f, 0.17f), new Vector3(0.2f, 0.13f, 0.06f));
            Part(rig, body, "ChestLight", Box, t.emissiveCyan, new Vector3(-0.05f, 1.34f, 0.205f), new Vector3(0.04f, 0.03f, 0.01f));
            Part(rig, body, "ChestLight2", Box, t.emissiveWarm, new Vector3(0.05f, 1.34f, 0.205f), new Vector3(0.04f, 0.03f, 0.01f));
            Part(rig, body, "ArmStripe", Cyl, stripe, new Vector3(0, 1.54f, 0), new Vector3(0.46f, 0.03f, 0.36f));

            // Portable life-support system (backpack).
            Part(rig, body, "Backpack", Box, suit, new Vector3(0, 1.27f, -0.25f), new Vector3(0.42f, 0.56f, 0.2f));
            Part(rig, body, "BackpackPanel", Box, t.metalLight, new Vector3(0, 1.27f, -0.36f), new Vector3(0.34f, 0.44f, 0.02f));

            // Arms (pivot at the shoulder).
            rig.ArmL = Joint(body, "ArmL", new Vector3(-0.28f, 1.5f, 0));
            rig.ArmR = Joint(body, "ArmR", new Vector3(0.28f, 1.5f, 0));
            foreach (var arm in new[] { rig.ArmL, rig.ArmR })
            {
                Part(rig, arm, "Shoulder", Dome, suit, new Vector3(0, -0.04f, 0), new Vector3(0.18f, 0.1f, 0.18f));
                Part(rig, arm, "UpperArm", Taper, suit, new Vector3(0, -0.32f, 0), new Vector3(0.14f, 0.3f, 0.14f));
                Part(rig, arm, "Forearm", Taper, suit, new Vector3(0, -0.6f, 0), new Vector3(0.13f, 0.26f, 0.13f));
                Part(rig, arm, "Glove", Dome, t.metalDark, new Vector3(0, -0.6f, 0), new Vector3(0.12f, -0.12f, 0.12f));
            }

            // Helmet: shell, gold visor, lamps.
            rig.Head = Joint(body, "Head", new Vector3(0, 1.6f, 0));
            Part(rig, rig.Head, "NeckRing", Cyl, t.metalLight, new Vector3(0, -0.02f, 0), new Vector3(0.26f, 0.05f, 0.26f));
            Part(rig, rig.Head, "ShellTop", Dome, suit, new Vector3(0, 0.14f, 0), new Vector3(0.36f, 0.2f, 0.36f));
            Part(rig, rig.Head, "ShellBottom", Dome, suit, new Vector3(0, 0.14f, 0), new Vector3(0.36f, -0.14f, 0.36f));
            Part(rig, rig.Head, "Visor", Dome, t.visorGold != null ? t.visorGold : t.glassGlow, new Vector3(0, 0.14f, 0.05f), new Vector3(0.3f, 0.15f, 0.24f), Quaternion.Euler(90f, 0, 0));
            Part(rig, rig.Head, "LampL", Cyl, t.emissiveWarm, new Vector3(-0.15f, 0.25f, 0.06f), new Vector3(0.05f, 0.05f, 0.05f), Quaternion.Euler(90f, 0, 0));
            Part(rig, rig.Head, "LampR", Cyl, t.emissiveWarm, new Vector3(0.15f, 0.25f, 0.06f), new Vector3(0.05f, 0.05f, 0.05f), Quaternion.Euler(90f, 0, 0));

            // Welding/tool sparks used while building.
            var sparks = new GameObject("Sparks");
            sparks.transform.SetParent(rig.ArmR, false);
            sparks.transform.localPosition = new Vector3(0, -0.75f, 0.1f);
            var ps = sparks.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = 0.35f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startColor = new Color(1f, 0.8f, 0.4f, 1f);
            main.gravityModifier = 0.38f; // Mars gravity is about 38% of Earth's
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var em = sparks.GetComponent<ParticleSystem>().emission;
            em.rateOverTime = 35f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
            var pr = sparks.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = t.particle;
            rig.Sparks = ps;
            return rig;
        }
    }
}
