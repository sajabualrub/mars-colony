// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarsColony
{
    /// <summary>
    /// Mouse-driven building placement (ghost preview, green/red validity, rotation) and
    /// building selection. All rules are delegated to ColonySimulation.CanPlace.
    /// </summary>
    public class BuildingPlacementSystem : MonoBehaviour
    {
        [SerializeField] CameraController cameraController;
        [SerializeField] MarsTerrain terrain;
        [SerializeField] ColonyView colonyView;

        ColonySimulation sim;
        VisualTheme theme;
        BuildingDefinition placing;
        int rotation;
        GameObject ghost;
        readonly List<Renderer> ghostRenderers = new List<Renderer>();
        GameObject gridOverlay;
        bool lastValid;

        public bool InputEnabled = true;

        /// <summary>
        /// Player mode: when set, the ghost is placed in front of the player's astronaut (this returns
        /// the point and facing) instead of under the mouse, and F confirms via ConfirmPlacement().
        /// </summary>
        public System.Func<(Vector3 pos, Vector3 forward)> PlayerAnchor;
        public bool PlayerMode => PlayerAnchor != null;
        Vector2Int currentCell;
        public bool IsPlacing => placing != null;
        public int LastCancelFrame { get; private set; } = -1;
        public BuildingDefinition Placing => placing;
        public PlacementResult Current { get; private set; }
        public BuildingState Selected { get; private set; }

        public event Action<BuildingState> SelectionChanged;
        public event Action<BuildingDefinition> PlacementModeChanged;
        public event Action<BuildingState> Placed;
        public event Action PlacementRejected;

        readonly List<BuildingState> undoStack = new List<BuildingState>();

        /// <summary>True if there is a player-placed building that can still be removed.</summary>
        public bool CanUndo => PeekUndo() != null;

        public BuildingState PeekUndo()
        {
            if (sim == null) return null;
            for (int i = undoStack.Count - 1; i >= 0; i--) if (sim.Buildings.Contains(undoStack[i])) return undoStack[i];
            return null;
        }

        /// <summary>Removes the most recently placed building that still exists. Returns refunded materials (or -1).</summary>
        public int UndoLast(out BuildingState removed)
        {
            removed = null;
            if (sim == null) return -1;
            while (undoStack.Count > 0)
            {
                var b = undoStack[undoStack.Count - 1];
                undoStack.RemoveAt(undoStack.Count - 1);
                if (!sim.Buildings.Contains(b)) continue;
                int refund = sim.RefundFor(b);
                if (sim.Demolish(b)) { removed = b; return refund; }
            }
            return -1;
        }

        public void Bind(ColonySimulation simulation, VisualTheme visualTheme)
        {
            CancelPlacement();
            Select(null);
            sim = simulation;
            theme = visualTheme;
            undoStack.Clear();
            sim.TerrainBuildable = terrain.IsCellBuildable;
            sim.BuildingRemoved += b => { if (b == Selected) Select(null); };
        }

        public void BeginPlacement(BuildingDefinition def)
        {
            if (sim == null || def == null) return;
            CancelPlacement();
            Select(null);
            placing = def;
            rotation = 0;
            CreateGhost();
            ShowGrid(true);
            PlacementModeChanged?.Invoke(def);
        }

        public void CancelPlacement()
        {
            if (ghost != null) Destroy(ghost);
            ghost = null;
            ghostRenderers.Clear();
            bool was = placing != null;
            if (was) LastCancelFrame = Time.frameCount;
            placing = null;
            ShowGrid(false);
            if (was) PlacementModeChanged?.Invoke(null);
        }

        public void Select(BuildingState b)
        {
            Selected = b;
            if (colonyView != null) colonyView.Select(b);
            SelectionChanged?.Invoke(b);
        }

        void CreateGhost()
        {
            var rig = BuildingVisualFactory.Create(placing, transform, theme, placing.footprint);
            ghost = rig.Root.gameObject;
            ghost.name = "PlacementGhost";
            foreach (var l in ghost.GetComponentsInChildren<Light>()) l.enabled = false;
            foreach (var p in ghost.GetComponentsInChildren<ParticleSystem>()) p.gameObject.SetActive(false);
            foreach (var r in ghost.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ghostRenderers.Add(r);
            }
            // Footprint plate so the occupied cells are obvious.
            var plate = new GameObject("Footprint");
            plate.transform.SetParent(ghost.transform, false);
            var mb = new MeshBuilder();
            float sx = placing.footprint.x * MarsTerrain.CellSize, sz = placing.footprint.y * MarsTerrain.CellSize;
            mb.Quad(new Vector3(-sx / 2, 0.06f, -sz / 2), new Vector3(-sx / 2, 0.06f, sz / 2), new Vector3(sx / 2, 0.06f, sz / 2), new Vector3(sx / 2, 0.06f, -sz / 2));
            plate.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Footprint");
            ghostRenderers.Add(plate.AddComponent<MeshRenderer>());
            SetGhostMaterial(true);
        }

        void SetGhostMaterial(bool valid)
        {
            lastValid = valid;
            var mat = valid ? theme.ghostValid : theme.ghostInvalid;
            foreach (var r in ghostRenderers)
            {
                if (r == null) continue;
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
        }

        void ShowGrid(bool show)
        {
            if (show && gridOverlay == null && theme != null) gridOverlay = CreateGrid();
            if (gridOverlay != null) gridOverlay.SetActive(show);
        }

        GameObject CreateGrid()
        {
            var go = new GameObject("BuildGrid");
            go.transform.SetParent(transform, false);
            var mb = new MeshBuilder();
            float r = terrain.BuildZoneRadius - 2f;
            int n = Mathf.CeilToInt(r / MarsTerrain.CellSize);
            float w = 0.06f;
            for (int i = -n; i <= n; i++)
            {
                float p = i * MarsTerrain.CellSize;
                float len = Mathf.Sqrt(Mathf.Max(0f, r * r - p * p));
                if (len <= 0f) continue;
                mb.Quad(new Vector3(p - w, 0.12f, -len), new Vector3(p - w, 0.12f, len), new Vector3(p + w, 0.12f, len), new Vector3(p + w, 0.12f, -len));
                mb.Quad(new Vector3(-len, 0.12f, p + w), new Vector3(len, 0.12f, p + w), new Vector3(len, 0.12f, p - w), new Vector3(-len, 0.12f, p - w));
            }
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Grid");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = theme.gridOverlay;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        bool RaycastGround(out RaycastHit hit)
        {
            hit = default;
            var mouse = Mouse.current;
            if (mouse == null || cameraController == null || cameraController.Cam == null) return false;
            var ray = cameraController.Cam.ScreenPointToRay(mouse.position.ReadValue());
            return Physics.Raycast(ray, out hit, 1000f);
        }

        /// <summary>Player mode: build at the ghost's current position. Returns true if placed.</summary>
        public bool ConfirmPlacement()
        {
            if (!IsPlacing || sim == null) return false;
            if (!Current.Valid) { PlacementRejected?.Invoke(); return false; }
            var b = sim.Place(placing, currentCell, rotation);
            if (b == null) { PlacementRejected?.Invoke(); return false; }
            undoStack.Add(b);
            Placed?.Invoke(b);
            CancelPlacement();
            return true;
        }

        void Update()
        {
            if (sim == null || !InputEnabled) { if (ghost != null) ghost.SetActive(false); return; }
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse == null) return;

            if (IsPlacing)
            {
                if (kb != null && kb.rKey.wasPressedThisFrame) rotation = (rotation + 1) % 2;
                if (mouse.rightButton.wasPressedThisFrame || (kb != null && kb.escapeKey.wasPressedThisFrame))
                {
                    CancelPlacement();
                    return;
                }
                var size = rotation % 2 == 0 ? placing.footprint : new Vector2Int(placing.footprint.y, placing.footprint.x);
                Vector3 anchorPoint;
                if (PlayerMode)
                {
                    var (ppos, pfwd) = PlayerAnchor();
                    float reach = Mathf.Max(size.x, size.y) * MarsTerrain.CellSize * 0.5f + 1.8f;
                    anchorPoint = ppos + pfwd.normalized * reach;
                }
                else
                {
                    bool overUI = UIInput.PointerOverUI;
                    if (!RaycastGround(out var hit) || overUI)
                    {
                        ghost.SetActive(!overUI && ghost.activeSelf);
                        if (overUI) ghost.SetActive(false);
                        return;
                    }
                    anchorPoint = hit.point;
                }
                ghost.SetActive(true);
                var cell = new Vector2Int(
                    Mathf.RoundToInt(anchorPoint.x / MarsTerrain.CellSize - size.x * 0.5f),
                    Mathf.RoundToInt(anchorPoint.z / MarsTerrain.CellSize - size.y * 0.5f));
                currentCell = cell;
                Current = sim.CanPlace(placing, cell, rotation);
                var center = terrain.FootprintCenter(cell, size);
                ghost.transform.position = Vector3.Lerp(ghost.transform.position, center, 1f - Mathf.Exp(-25f * Time.unscaledDeltaTime));
                ghost.transform.rotation = Quaternion.Euler(0, rotation * 90f, 0);
                if (Current.Valid != lastValid) SetGhostMaterial(Current.Valid);

                if (!PlayerMode && mouse.leftButton.wasPressedThisFrame)
                {
                    if (Current.Valid)
                    {
                        var placedDef = placing;
                        var b = sim.Place(placedDef, cell, rotation);
                        if (b != null)
                        {
                            undoStack.Add(b);
                            Placed?.Invoke(b);
                            bool keep = kb != null && kb.leftShiftKey.isPressed
                                        && sim.Resources.Has(ResourceType.Materials, placedDef.materialCost)
                                        && sim.CountOf(placedDef.type) < placedDef.maxCount;
                            if (!keep) { CancelPlacement(); Select(b); }
                        }
                    }
                    else PlacementRejected?.Invoke();
                }
                return;
            }

            if (!PlayerMode && mouse.leftButton.wasPressedThisFrame && !UIInput.PointerOverUI)
            {
                var ray = cameraController.Cam.ScreenPointToRay(mouse.position.ReadValue());
                if (Physics.Raycast(ray, out var hit, 1000f))
                {
                    var inst = hit.collider.GetComponentInParent<BuildingInstance>();
                    Select(inst != null ? inst.State : null);
                }
                else Select(null);
            }
        }
    }
}
