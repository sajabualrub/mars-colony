// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// One astronaut in the 3D colony. Purely visual: it walks along a path, works at a building
    /// or wanders, with simple procedural walking and tool animations.
    /// </summary>
    public class AstronautAgent : MonoBehaviour
    {
        public enum Mode { Inside, Walking, Working, Idle }

        public string DisplayName;
        public AstronautRig Rig;
        public Mode State = Mode.Inside;
        public BuildingState Job;            // building this astronaut is assigned to (null = free)
        public float IdleUntil;
        public bool GoingInside;

        readonly List<Vector3> path = new List<Vector3>();
        Vector3 workLookAt;
        float phase;
        MarsTerrain terrain;

        public bool Visible => Rig.Root.gameObject.activeSelf;
        public Vector3 HeadPosition => Rig.Root.position + Vector3.up * 2.6f;

        public void Init(AstronautRig rig, MarsTerrain t, string name)
        {
            Rig = rig;
            terrain = t;
            DisplayName = name;
        }

        public void SetVisible(bool v) { if (Rig.Root.gameObject.activeSelf != v) Rig.Root.gameObject.SetActive(v); }

        public void FollowPath(List<Vector3> p, bool inside = false)
        {
            path.Clear();
            path.AddRange(p);
            GoingInside = inside;
            State = path.Count > 0 ? Mode.Walking : (inside ? Mode.Inside : Mode.Idle);
            if (State == Mode.Inside) SetVisible(false);
        }

        public void SetWorkTarget(Vector3 lookAt) => workLookAt = lookAt;

        /// <summary>Advance animation and movement. speedFactor = 0 freezes (game paused).</summary>
        public void Tick(float dt, float speedFactor)
        {
            if (!Visible) return;
            const float walkSpeed = 2.4f;
            float step = dt * speedFactor;

            if (State == Mode.Walking && path.Count > 0)
            {
                var pos = Rig.Root.position;
                var target = path[0];
                var flat = new Vector3(target.x - pos.x, 0, target.z - pos.z);
                float dist = flat.magnitude;
                float move = walkSpeed * step;
                if (dist <= move || dist < 0.05f)
                {
                    pos = target;
                    path.RemoveAt(0);
                    if (path.Count == 0)
                    {
                        if (GoingInside) { State = Mode.Inside; SetVisible(false); }
                        else State = Job != null ? Mode.Working : Mode.Idle;
                    }
                }
                else
                {
                    pos += flat / dist * move;
                    var look = Quaternion.LookRotation(flat / dist, Vector3.up);
                    Rig.Root.rotation = Quaternion.Slerp(Rig.Root.rotation, look, 1f - Mathf.Exp(-10f * dt));
                }
                pos.y = terrain.HeightAt(pos.x, pos.z);
                Rig.Root.position = pos;
                phase += step * 7f;
                AnimateWalk(0.5f);
            }
            else if (State == Mode.Working)
            {
                var dir = workLookAt - Rig.Root.position; dir.y = 0;
                if (dir.sqrMagnitude > 0.01f) Rig.Root.rotation = Quaternion.Slerp(Rig.Root.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-6f * dt));
                phase += step * 9f;
                AnimateWork();
            }
            else
            {
                phase += dt * 1.5f;
                AnimateIdle();
            }

            bool sparks = State == Mode.Working && speedFactor > 0f;
            if (Rig.Sparks != null)
            {
                if (sparks && !Rig.Sparks.isPlaying) Rig.Sparks.Play();
                else if (!sparks && Rig.Sparks.isPlaying) Rig.Sparks.Stop();
            }
        }

        /// <summary>Animate under direct player control (no path following).</summary>
        public void DriveManual(Mode mode, float dt, bool working)
        {
            State = mode;
            phase += dt * (mode == Mode.Walking ? 9f : mode == Mode.Working ? 9f : 1.5f);
            if (mode == Mode.Walking) AnimateWalk(0.5f);
            else if (mode == Mode.Working) AnimateWork();
            else AnimateIdle();
            if (Rig.Sparks != null)
            {
                if (working && !Rig.Sparks.isPlaying) Rig.Sparks.Play();
                else if (!working && Rig.Sparks.isPlaying) Rig.Sparks.Stop();
            }
        }

        void AnimateWalk(float amount)
        {
            float s = Mathf.Sin(phase);
            Rig.LegL.localRotation = Quaternion.Euler(s * 32f * amount * 2f, 0, 0);
            Rig.LegR.localRotation = Quaternion.Euler(-s * 32f * amount * 2f, 0, 0);
            Rig.ArmL.localRotation = Quaternion.Euler(-s * 24f, 0, 4f);
            Rig.ArmR.localRotation = Quaternion.Euler(s * 24f, 0, -4f);
            // Low gravity: a slightly bouncy step.
            Rig.Body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Cos(phase)) * 0.08f, 0);
        }

        void AnimateWork()
        {
            float s = Mathf.Sin(phase);
            Rig.LegL.localRotation = Quaternion.Euler(-12f, 0, 0);
            Rig.LegR.localRotation = Quaternion.Euler(8f, 0, 0);
            Rig.ArmR.localRotation = Quaternion.Euler(-70f + s * 35f, 0, -6f);
            Rig.ArmL.localRotation = Quaternion.Euler(-40f, 0, 8f);
            Rig.Body.localPosition = new Vector3(0, -0.04f + s * 0.015f, 0);
            Rig.Head.localRotation = Quaternion.Euler(18f, 0, 0);
        }

        void AnimateIdle()
        {
            float s = Mathf.Sin(phase);
            Rig.LegL.localRotation = Quaternion.identity;
            Rig.LegR.localRotation = Quaternion.identity;
            Rig.ArmL.localRotation = Quaternion.Euler(s * 3f, 0, 6f);
            Rig.ArmR.localRotation = Quaternion.Euler(-s * 3f, 0, -6f);
            Rig.Body.localPosition = new Vector3(0, s * 0.01f, 0);
            Rig.Head.localRotation = Quaternion.Euler(0, Mathf.Sin(phase * 0.4f) * 25f, 0);
        }
    }

    /// <summary>
    /// Shows the four crew members in the colony. Astronauts assigned to EVA jobs by the simulation
    /// walk to that building and work on it; free astronauts wander near the colony in daylight
    /// and go back inside the lander at night or during radiation storms. Paths avoid buildings
    /// and rocky cells using A* on the build grid.
    /// </summary>
    public class CrewView : MonoBehaviour
    {
        public static readonly string[] Names = { "Cmdr. Lena Ortiz", "Dr. Kofi Mensah", "Eng. Mei Tanaka", "Dr. Arjun Rao" };
        public static readonly Color[] Stripes = { new Color(0.85f, 0.12f, 0.1f), new Color(0.2f, 0.75f, 0.3f), new Color(1f, 0.6f, 0.1f), new Color(0.2f, 0.5f, 1f) };

        MarsTerrain terrain;
        VisualTheme theme;
        SimulationClock clock;
        ColonySimulation sim;
        readonly List<AstronautAgent> crew = new List<AstronautAgent>();
        float nextAssign;
        System.Random rng = new System.Random(5);

        AstronautAgent player;
        public AstronautAgent Commander => player != null ? player : (crew.Count > 0 ? crew[0] : null);
        public void SetPlayer(AstronautAgent p) => player = p;
        public IReadOnlyList<AstronautAgent> Crew => crew;

        public void Init(MarsTerrain t, VisualTheme th, SimulationClock c)
        {
            terrain = t;
            theme = th;
            clock = c;
            if (crew.Count > 0) return;
            // Index 0 (the commander) is the player's own astronaut, created by PlayerController.
            for (int i = 1; i < Names.Length; i++)
            {
                var stripe = VisualTheme.MakeLit("Stripe" + i, Stripes[i], 0.4f);
                var rig = AstronautFactory.Create(transform, theme, stripe);
                var agent = rig.Root.gameObject.AddComponent<AstronautAgent>();
                agent.Init(rig, terrain, Names[i]);
                rig.Root.gameObject.SetActive(false);
                crew.Add(agent);
            }
        }

        public void Bind(ColonySimulation s)
        {
            sim = s;
            foreach (var a in crew)
            {
                a.Job = null;
                a.FollowPath(new List<Vector3>(), inside: true);
            }
            nextAssign = 0f;
        }

        // ------------------------------------------------------------------ positions

        BuildingState Lander()
        {
            if (sim == null) return null;
            foreach (var b in sim.Buildings) if (b.Def.type == BuildingType.Lander) return b;
            return null;
        }

        Vector3 CellCenter(Vector2Int c)
        {
            float x = (c.x + 0.5f) * MarsTerrain.CellSize, z = (c.y + 0.5f) * MarsTerrain.CellSize;
            return new Vector3(x, terrain.HeightAt(x, z), z);
        }

        Vector2Int DoorCell()
        {
            var l = Lander();
            if (l == null) return Vector2Int.zero;
            return new Vector2Int(l.Cell.x + l.Size.x / 2, l.Cell.y - 1); // hatch faces -Z
        }

        bool Walkable(Vector2Int c)
        {
            if (c.x < sim.GridMin.x || c.y < sim.GridMin.y || c.x >= sim.GridMax.x || c.y >= sim.GridMax.y) return false;
            if (sim.BuildingAt(c) != null) return false;
            return terrain.IsCellBuildable(c);
        }

        // ------------------------------------------------------------------ A*

        List<Vector3> FindPath(Vector3 from, Vector2Int goal)
        {
            var start = MarsTerrain.WorldToCell(from);
            var result = new List<Vector3>();
            if (!Walkable(goal)) goal = NearestWalkable(goal);
            var open = new List<Vector2Int> { start };
            var came = new Dictionary<Vector2Int, Vector2Int>();
            var g = new Dictionary<Vector2Int, float> { [start] = 0f };
            var closed = new HashSet<Vector2Int>();
            int guard = 0;
            Vector2Int[] dirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
                                  new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) };
            while (open.Count > 0 && guard++ < 3000)
            {
                int bi = 0; float bf = float.MaxValue;
                for (int i = 0; i < open.Count; i++)
                {
                    float f = g[open[i]] + Vector2Int.Distance(open[i], goal);
                    if (f < bf) { bf = f; bi = i; }
                }
                var cur = open[bi];
                open.RemoveAt(bi);
                if (cur == goal) break;
                closed.Add(cur);
                foreach (var d in dirs)
                {
                    var n = cur + d;
                    if (closed.Contains(n) || (!Walkable(n) && n != goal)) continue;
                    if (d.x != 0 && d.y != 0 && (!Walkable(cur + new Vector2Int(d.x, 0)) || !Walkable(cur + new Vector2Int(0, d.y)))) continue;
                    float ng = g[cur] + (d.x != 0 && d.y != 0 ? 1.414f : 1f);
                    if (g.TryGetValue(n, out var old) && old <= ng) continue;
                    g[n] = ng; came[n] = cur;
                    if (!open.Contains(n)) open.Add(n);
                }
            }
            if (!came.ContainsKey(goal) && goal != start) { result.Add(CellCenter(goal)); return result; }
            var c = goal;
            var cells = new List<Vector2Int>();
            while (c != start) { cells.Add(c); c = came[c]; }
            cells.Reverse();
            foreach (var cell in cells) result.Add(CellCenter(cell));
            return result;
        }

        Vector2Int NearestWalkable(Vector2Int c)
        {
            for (int r = 1; r < 8; r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                    {
                        var n = new Vector2Int(c.x + dx, c.y + dy);
                        if (Walkable(n)) return n;
                    }
            return c;
        }

        /// <summary>A free cell next to the building, closest to the astronaut.</summary>
        Vector2Int WorkCell(BuildingState b, Vector3 from)
        {
            var size = b.Size;
            Vector2Int best = b.Cell; float bd = float.MaxValue;
            for (int x = -1; x <= size.x; x++)
                for (int y = -1; y <= size.y; y++)
                {
                    bool edge = x == -1 || y == -1 || x == size.x || y == size.y;
                    if (!edge) continue;
                    var c = new Vector2Int(b.Cell.x + x, b.Cell.y + y);
                    if (!Walkable(c)) continue;
                    float d = Vector3.Distance(CellCenter(c), from);
                    if (d < bd) { bd = d; best = c; }
                }
            return best;
        }

        Vector3 BuildingCenter(BuildingState b) => terrain.FootprintCenter(b.Cell, b.Size);

        // ------------------------------------------------------------------ assignment

        void EmergeIfInside(AstronautAgent a)
        {
            if (a.Visible) return;
            var door = CellCenter(DoorCell());
            a.Rig.Root.position = door;
            a.Rig.Root.rotation = Quaternion.LookRotation(Vector3.back);
            a.SetVisible(true);
            a.State = AstronautAgent.Mode.Idle;
        }

        void Assign()
        {
            if (sim == null || Lander() == null) return;
            bool stayIn = sim.ShelterActive || sim.Radiation.SepActive || !sim.Environment.IsDaytime || sim.IsOver;
            var jobs = new List<BuildingState>();
            // In player mode the player's astronaut does all outdoor work; the others just move around.
            if (!sim.ManualConstruction)
                foreach (var b in sim.Production.EvaTargetsThisHour) if (b != null && sim.Buildings.Contains(b)) jobs.Add(b);

            // Keep existing assignments that are still valid.
            foreach (var a in crew)
            {
                if (a.Job != null && jobs.Contains(a.Job)) jobs.Remove(a.Job);
                else a.Job = null;
            }
            // Give remaining jobs to the nearest free astronauts (building work happens even at night).
            foreach (var job in jobs)
            {
                AstronautAgent best = null; float bd = float.MaxValue;
                var center = BuildingCenter(job);
                foreach (var a in crew)
                {
                    if (a.Job != null) continue;
                    float d = a.Visible ? Vector3.Distance(a.Rig.Root.position, center) : Vector3.Distance(CellCenter(DoorCell()), center) + 2f;
                    if (d < bd) { bd = d; best = a; }
                }
                if (best == null) break;
                best.Job = job;
                EmergeIfInside(best);
                best.SetWorkTarget(center);
                best.FollowPath(FindPath(best.Rig.Root.position, WorkCell(job, best.Rig.Root.position)));
            }

            // Free astronauts: go inside, or wander nearby in daylight.
            foreach (var a in crew)
            {
                if (a.Job != null) continue;
                if (stayIn)
                {
                    if (a.Visible && !(a.State == AstronautAgent.Mode.Walking && a.GoingInside))
                        a.FollowPath(FindPath(a.Rig.Root.position, DoorCell()), inside: true);
                    continue;
                }
                if (a.State == AstronautAgent.Mode.Walking) continue;
                if (Time.unscaledTime < a.IdleUntil) continue;
                EmergeIfInside(a);
                a.FollowPath(FindPath(a.Rig.Root.position, RandomWanderCell()));
                a.IdleUntil = Time.unscaledTime + 4f + (float)rng.NextDouble() * 6f;
            }
        }

        Vector2Int RandomWanderCell()
        {
            // Pick a spot near a random building so the crew stays around the colony.
            var b = sim.Buildings[rng.Next(sim.Buildings.Count)];
            var c = b.Cell + new Vector2Int(rng.Next(-4, b.Size.x + 4), rng.Next(-4, b.Size.y + 4));
            return Walkable(c) ? c : NearestWalkable(c);
        }

        void Update()
        {
            if (sim == null) return;
            float speed = clock != null && clock.Running ? Mathf.Min(SimulationClock.Speeds[clock.SpeedIndex], 4f) : 0f;
            if (Time.unscaledTime >= nextAssign && speed > 0f)
            {
                nextAssign = Time.unscaledTime + 0.3f;
                Assign();
            }
            // Jobs that disappeared (demolished/finished) release their astronaut.
            foreach (var a in crew)
            {
                if (a.Job != null && (sim.ManualConstruction || !sim.Buildings.Contains(a.Job) || (a.Job.IsConstructed && !sim.Production.EvaTargetsThisHour.Contains(a.Job))))
                {
                    a.Job = null;
                    if (a.State == AstronautAgent.Mode.Working) a.State = AstronautAgent.Mode.Idle;
                }
                a.Tick(Time.unscaledDeltaTime, speed);
            }
        }
    }
}
