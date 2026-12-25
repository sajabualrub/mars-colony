// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>Spawns and removes BuildingInstance views in response to simulation events.</summary>
    public class ColonyView : MonoBehaviour
    {
        [SerializeField] MarsTerrain terrain;
        VisualTheme theme;
        ColonySimulation sim;
        readonly Dictionary<BuildingState, BuildingInstance> views = new Dictionary<BuildingState, BuildingInstance>();
        GameObject selectionRing;
        BuildingInstance selected;

        public void Bind(ColonySimulation simulation, VisualTheme visualTheme, MarsTerrain marsTerrain)
        {
            Clear();
            sim = simulation;
            theme = visualTheme;
            terrain = marsTerrain;
            sim.BuildingAdded += Spawn;
            sim.BuildingRemoved += Despawn;
            foreach (var b in sim.Buildings) Spawn(b);
        }

        public void Clear()
        {
            if (sim != null) { sim.BuildingAdded -= Spawn; sim.BuildingRemoved -= Despawn; }
            foreach (var v in views.Values) if (v != null) Destroy(v.gameObject);
            views.Clear();
            Select(null);
        }

        void Spawn(BuildingState b)
        {
            if (views.ContainsKey(b)) return;
            var rig = BuildingVisualFactory.Create(b.Def, transform, theme, b.Size);
            var center = terrain.FootprintCenter(b.Cell, b.Size);
            rig.Root.position = center;
            rig.Root.rotation = Quaternion.Euler(0, b.Rotation * 90f, 0);
            if (b.Rotation % 2 == 1)
            {
                // Model is authored for the unrotated footprint; rotating 90 degrees swaps its axes.
                rig.Size = new Vector3(rig.Size.z, 0, rig.Size.x);
            }
            var inst = rig.Root.gameObject.AddComponent<BuildingInstance>();
            inst.Bind(b, rig, theme, sim);
            views[b] = inst;
        }

        void Despawn(BuildingState b)
        {
            if (!views.TryGetValue(b, out var v)) return;
            if (selected == v) Select(null);
            views.Remove(b);
            if (v != null) Destroy(v.gameObject);
        }

        public BuildingInstance ViewOf(BuildingState b) => b != null && views.TryGetValue(b, out var v) ? v : null;

        public void Select(BuildingState b)
        {
            selected = ViewOf(b);
            if (selected == null)
            {
                if (selectionRing != null) selectionRing.SetActive(false);
                return;
            }
            if (selectionRing == null) selectionRing = BuildingVisualFactory.CreateSelectionRing(transform, theme);
            selectionRing.SetActive(true);
            var size = Mathf.Max(b.Size.x, b.Size.y) * MarsTerrain.CellSize * 1.15f;
            selectionRing.transform.position = selected.transform.position + Vector3.up * 0.08f;
            selectionRing.transform.localScale = new Vector3(size, 1f, size);
        }

        void Update()
        {
            if (selectionRing != null && selectionRing.activeSelf)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.03f;
                var baseScale = selectionRing.transform.localScale;
                selectionRing.transform.localScale = new Vector3(baseScale.x, s, baseScale.z);
                selectionRing.transform.Rotate(0, Time.unscaledDeltaTime * 20f, 0);
            }
        }
    }
}
