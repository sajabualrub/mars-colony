// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarsColony
{
    /// <summary>
    /// The player's own astronaut (Commander Lena). The player walks her around the colony with
    /// WASD/arrows and does the work in person: place buildings in front of her (F), build and
    /// repair by standing next to a site, inspect buildings (F) and go in/out of the lander (F).
    /// Being outside counts as EVA, so the player's choices directly change the radiation dose.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        const float WalkSpeed = 7f;
        const float Reach = 1.9f;

        GameManager game;
        MarsTerrain terrain;
        CameraController cam;
        BuildingPlacementSystem placement;
        SimulationClock clock;
        ColonySimulation sim;
        AstronautAgent agent;
        AstronautRig rig;
        bool inside;
        bool warnedShelter;

        public bool InputEnabled;
        public bool Inside => inside;
        public string Prompt { get; private set; } = "";
        public Transform Body => rig != null ? rig.Root : null;
        public AstronautAgent Agent => agent;
        public float DistanceWalked { get; private set; }

        public void Init(GameManager g, MarsTerrain t, VisualTheme theme, CameraController c, BuildingPlacementSystem p, SimulationClock clk, CrewView crew)
        {
            game = g; terrain = t; cam = c; placement = p; clock = clk;
            var stripe = VisualTheme.MakeLit("StripePlayer", CrewView.Stripes[0], 0.4f);
            rig = AstronautFactory.Create(transform, theme, stripe);
            agent = rig.Root.gameObject.AddComponent<AstronautAgent>();
            agent.Init(rig, terrain, CrewView.Names[0]);
            agent.State = AstronautAgent.Mode.Idle;
            crew.SetPlayer(agent);
            placement.PlayerAnchor = () => (rig.Root.position, rig.Root.forward);
        }

        public void Bind(ColonySimulation s)
        {
            sim = s;
            sim.ManualConstruction = true;
            inside = false;
            warnedShelter = false;
            DistanceWalked = 0f;
            rig.Root.gameObject.SetActive(true);
            rig.Root.position = DoorPos();
            rig.Root.rotation = Quaternion.LookRotation(Vector3.back);
            sim.PlayerOutside = true;
            sim.PlayerWorkTarget = null;
            cam.FollowTarget = rig.Root;
        }

        BuildingState Lander()
        {
            if (sim == null) return null;
            foreach (var b in sim.Buildings) if (b.Def.type == BuildingType.Lander) return b;
            return null;
        }

        Vector3 DoorPos()
        {
            var l = Lander();
            if (l == null) return Vector3.zero;
            var c = terrain.FootprintCenter(l.Cell, l.Size);
            var p = c + new Vector3(0, 0, -(l.Size.y * MarsTerrain.CellSize * 0.5f + 1.6f));
            p.y = terrain.HeightAt(p.x, p.z);
            return p;
        }

        bool Blocked(Vector3 p)
        {
            var cell = MarsTerrain.WorldToCell(p);
            if (cell.x < sim.GridMin.x || cell.y < sim.GridMin.y || cell.x >= sim.GridMax.x || cell.y >= sim.GridMax.y) return true;
            if (sim.BuildingAt(cell) != null) return true;
            return !terrain.IsCellBuildable(cell);
        }

        /// <summary>Distance on the ground from a point to a building's footprint (0 if inside).</summary>
        static float DistanceTo(BuildingState b, Vector3 p)
        {
            float minX = b.Cell.x * MarsTerrain.CellSize, minZ = b.Cell.y * MarsTerrain.CellSize;
            float maxX = (b.Cell.x + b.Size.x) * MarsTerrain.CellSize, maxZ = (b.Cell.y + b.Size.y) * MarsTerrain.CellSize;
            float dx = Mathf.Max(minX - p.x, 0f, p.x - maxX);
            float dz = Mathf.Max(minZ - p.z, 0f, p.z - maxZ);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        BuildingState Nearest(Vector3 p, out float dist)
        {
            BuildingState best = null;
            dist = float.MaxValue;
            foreach (var b in sim.Buildings)
            {
                float d = DistanceTo(b, p);
                if (d < dist) { dist = d; best = b; }
            }
            return best;
        }

        void EnterLander()
        {
            inside = true;
            placement.CancelPlacement();
            rig.Root.gameObject.SetActive(false);
            sim.PlayerOutside = false;
            sim.PlayerWorkTarget = null;
            cam.FollowTarget = null;
            var l = Lander();
            if (l != null) cam.Focus(terrain.FootprintCenter(l.Cell, l.Size));
            AudioFeedback.Play(AudioCue.Click);
        }

        void ExitLander()
        {
            inside = false;
            rig.Root.position = DoorPos();
            rig.Root.rotation = Quaternion.LookRotation(Vector3.back);
            rig.Root.gameObject.SetActive(true);
            sim.PlayerOutside = true;
            cam.FollowTarget = rig.Root;
            AudioFeedback.Play(AudioCue.Click);
        }

        void Update()
        {
            if (sim == null || rig == null) return;
            float dt = Time.unscaledDeltaTime;
            sim.PlayerOutside = !inside;

            // A shelter order (radiation storm choice) sends the commander inside.
            if (sim.ShelterActive && !inside)
            {
                EnterLander();
                if (!warnedShelter) { warnedShelter = true; game.UI.Notify(L.T("Shelter order: your astronaut went inside the lander until the storm is over."), AdvisorSeverity.Warning); }
            }
            if (!sim.ShelterActive) warnedShelter = false;

            if (inside)
            {
                sim.PlayerWorkTarget = null;
                Prompt = sim.ShelterActive ? L.T("Sheltering from radiation...") : L.T("[F] Go outside");
                var k = Keyboard.current;
                if (InputEnabled && k != null && k.fKey.wasPressedThisFrame && !sim.ShelterActive) ExitLander();
                return;
            }

            var kb = Keyboard.current;
            Vector2 input = Vector2.zero;
            bool interact = false;
            if (InputEnabled && kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
                interact = kb.fKey.wasPressedThisFrame;
            }

            // Movement relative to the camera, sliding along obstacles.
            var move = Quaternion.Euler(0, cam.Yaw, 0) * new Vector3(input.x, 0, input.y);
            bool moving = move.sqrMagnitude > 0.01f;
            var pos = rig.Root.position;
            if (moving)
            {
                var dir = move.normalized;
                var step = dir * WalkSpeed * dt;
                var next = pos + step;
                if (Blocked(next))
                {
                    var nx = pos + new Vector3(step.x, 0, 0);
                    var nz = pos + new Vector3(0, 0, step.z);
                    next = !Blocked(nx) ? nx : (!Blocked(nz) ? nz : pos);
                }
                DistanceWalked += Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(next.x, 0, next.z));
                next.y = terrain.HeightAt(next.x, next.z);
                rig.Root.position = next;
                pos = next;
                rig.Root.rotation = Quaternion.Slerp(rig.Root.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-14f * dt));
            }

            // Work happens on the site you stand next to (only while standing still).
            var near = Nearest(pos, out float dist);
            BuildingState work = !moving && near != null && dist <= Reach && sim.Production.HasWorkAt(near) ? near : null;
            sim.PlayerWorkTarget = work;
            bool timeRunning = clock.Running && clock.SpeedIndex > 0;
            bool working = work != null && timeRunning;

            if (working)
            {
                var c = terrain.FootprintCenter(work.Cell, work.Size);
                var look = c - pos; look.y = 0;
                if (look.sqrMagnitude > 0.01f) rig.Root.rotation = Quaternion.Slerp(rig.Root.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-8f * dt));
            }
            agent.DriveManual(moving ? AstronautAgent.Mode.Walking : working ? AstronautAgent.Mode.Working : AstronautAgent.Mode.Idle,
                dt * (moving ? 1.2f : 1f), working);

            bool nearDoor = Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(DoorPos().x, 0, DoorPos().z)) < 2.4f;

            if (placement.IsPlacing)
            {
                var r = placement.Current;
                Prompt = L.T("[F] Build here   [R] Rotate   [Esc] Cancel") + (r.Valid || string.IsNullOrEmpty(r.Reason) ? "" : "\n<color=#FF5A4A>" + r.Reason + "</color>");
                if (interact) placement.ConfirmPlacement();
            }
            else if (work != null)
            {
                if (!timeRunning) Prompt = L.T("Press > (or 1) to start time, then you build here");
                else if (!work.IsConstructed) Prompt = L.F("Building {0}... {1}%", work.Def.LocalName, (work.ConstructionProgress * 100f).ToString("0"));
                else Prompt = L.F("Working on {0}...", work.Def.LocalName);
                if (interact) placement.Select(work);
            }
            else if (nearDoor)
            {
                Prompt = L.T("[F] Enter the lander");
                if (interact) EnterLander();
            }
            else if (near != null && dist <= Reach + 0.6f)
            {
                Prompt = L.F("[F] Look at {0}", near.Def.LocalName);
                if (interact) placement.Select(near);
            }
            else Prompt = "";
        }
    }
}
