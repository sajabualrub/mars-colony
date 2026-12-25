// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarsColony
{
    /// <summary>
    /// Composition root. Owns the ColonySimulation for the current run, wires scene systems to it
    /// through explicit Bind calls and drives the top-level mission flow. All scene references
    /// are serialized (assigned by the scene builder) and validated on start.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] GameDatabase database;
        [SerializeField] VisualTheme theme;

        [Header("Scene systems")]
        [SerializeField] SimulationClock clock;
        [SerializeField] CameraController cameraController;
        [SerializeField] MarsTerrain terrain;
        [SerializeField] ColonyView colonyView;
        [SerializeField] BuildingPlacementSystem placement;
        [SerializeField] EnvironmentPresenter environment;
        [SerializeField] UIManager ui;
        [SerializeField] Light sun;

        public ColonySimulation Simulation { get; private set; }
        public MissionStateController Flow { get; private set; }
        public GameDatabase Database => database;
        public SimulationClock Clock => clock;
        public BuildingPlacementSystem Placement => placement;
        public CameraController CameraRig => cameraController;
        public event Action<ColonySimulation> SimulationCreated;

        bool missionActive;
        CrewView crew;
        PlayerController player;

        public UIManager UI => ui;
        public PlayerController Player => player;

        public Vector3 ColonyCenterOf(BuildingState b) => terrain.FootprintCenter(b.Cell, b.Size);

        void Awake()
        {
            Flow = new MissionStateController();
            if (!ValidateReferences()) { enabled = false; return; }
            if (database == null)
            {
                Debug.LogWarning("[GameManager] No GameDatabase assigned; using built-in default content.");
                database = DefaultContent.CreateDatabase(Resources.Load<TextAsset>("Data/donki_sep_2024"));
            }
            foreach (var p in database.Validate()) Debug.LogWarning("[GameDatabase] " + p);
            if (theme == null) theme = ScriptableObject.CreateInstance<VisualTheme>();
            theme.EnsureMaterials();
            if (GetComponent<AudioFeedback>() == null) gameObject.AddComponent<AudioFeedback>();

            terrain.Generate(theme);
            clock.Configure(database.mission);
            clock.Tick += OnTick;
            environment.SetSun(sun);
            placement.Placed += _ => AudioFeedback.Play(AudioCue.Place);
            placement.PlacementRejected += () => AudioFeedback.Play(AudioCue.Invalid);
            Flow.Changed += OnFlowChanged;
            ui.Initialize(this);
            crew = new GameObject("Crew").AddComponent<CrewView>();
            crew.Init(terrain, theme, clock);
            ui.BindCrew(crew);
            player = new GameObject("PlayerAstronaut").AddComponent<PlayerController>();
            player.Init(this, terrain, theme, cameraController, placement, clock, crew);
            ui.BindPlayer(player);
        }

        void Start()
        {
            CreatePreviewColony();
            Flow.TrySet(MissionState.MainMenu);
            OnFlowChanged(MissionState.MainMenu, MissionState.MainMenu);
        }

        bool ValidateReferences()
        {
            bool ok = true;
            void Check(UnityEngine.Object o, string name) { if (o == null) { Debug.LogError($"[GameManager] Missing scene reference: {name}. Run 'Mars Colony > Build Main Scene'."); ok = false; } }
            Check(clock, nameof(clock));
            Check(cameraController, nameof(cameraController));
            Check(terrain, nameof(terrain));
            Check(colonyView, nameof(colonyView));
            Check(placement, nameof(placement));
            Check(environment, nameof(environment));
            Check(ui, nameof(ui));
            Check(sun, nameof(sun));
            return ok;
        }

        int NewSeed() => database.mission.fixedSeed != 0 ? database.mission.fixedSeed : Environment.TickCount & 0x7fffffff;

        void CreateSimulation(int seed)
        {
            if (Simulation != null)
            {
                Simulation.Notification -= OnNotification;
                Simulation.BuildingCompleted -= OnBuildingCompleted;
            }
            Simulation = new ColonySimulation(database, seed);
            Simulation.Notification += OnNotification;
            Simulation.BuildingCompleted += OnBuildingCompleted;
            Simulation.Initialize();
            colonyView.Bind(Simulation, theme, terrain);
            placement.Bind(Simulation, theme);
            environment.Bind(Simulation, clock, theme, cameraController.transform);
            if (crew != null) crew.Bind(Simulation);
            if (player != null) player.Bind(Simulation);
            SimulationCreated?.Invoke(Simulation);
        }

        void CreatePreviewColony()
        {
            CreateSimulation(1);
            clock.Running = false;
            cameraController.Focus(new Vector3(4f, 0, 2f), 62f);
        }

        // ------------------------------------------------------------------ flow

        public void ShowBriefing() => Flow.TrySet(MissionState.Briefing);

        public void StartMission()
        {
            CreateSimulation(NewSeed());
            missionActive = true;
            clock.SetSpeed(1);
            Flow.TrySet(MissionState.Playing);
            cameraController.Focus(new Vector3(6f, 0, 2f), 48f);
            ui.OnMissionStarted(Simulation);
            Debug.Log($"[GameManager] Mission started with seed {Simulation.Seed}. Dust storm sol {Simulation.Events.DustStartHour / 24 + 1}, radiation storm sol {Simulation.Events.RadiationWarningHour / 24 + 1} ({Simulation.Events.SolarEvent.sepId}), failure sol {Simulation.Events.FailureHour / 24 + 1}.");
        }

        public void Restart()
        {
            Flow.TrySet(MissionState.MainMenu);
            StartMissionFromMenu();
        }

        void StartMissionFromMenu()
        {
            Flow.TrySet(MissionState.Briefing);
            StartMission();
        }

        public void ReturnToMenu()
        {
            missionActive = false;
            ui.StopTutorial();
            placement.CancelPlacement();
            CreatePreviewColony();
            Flow.TrySet(MissionState.MainMenu);
        }

        public void ResolveEvent(int choice) => ResolveEvent(choice, false);

        void ResolveEvent(int choice, bool timedOut)
        {
            if (Simulation?.Events.Pending == null) return;
            if (!Simulation.Events.Resolve(choice, timedOut)) { AudioFeedback.Play(AudioCue.Invalid); return; }
            Flow.TrySet(MissionState.Playing);
        }

        /// <summary>Seconds left to decide on the current emergency (0 if none).</summary>
        public float DecisionTimeLeft { get; private set; }
        public float DecisionTimeTotal { get; private set; }
        MissionEvent timedEvent;

        void UpdateDecisionTimer()
        {
            var e = Simulation?.Events.Pending;
            if (Flow.State != MissionState.EventModal || e == null || e.DecisionSeconds <= 0f) { timedEvent = null; DecisionTimeLeft = 0f; return; }
            if (timedEvent != e) { timedEvent = e; DecisionTimeTotal = DecisionTimeLeft = e.DecisionSeconds; }
            float before = DecisionTimeLeft;
            DecisionTimeLeft = Mathf.Max(0f, DecisionTimeLeft - Time.unscaledDeltaTime);
            if (Mathf.Ceil(DecisionTimeLeft) < Mathf.Ceil(before) && DecisionTimeLeft <= 5f) AudioFeedback.Play(AudioCue.Click);
            if (DecisionTimeLeft > 0f) return;
            // Time is up: the default (usually "do nothing") choice happens.
            int idx = e.TimeoutChoice >= 0 ? e.TimeoutChoice : e.Choices.Count - 1;
            if (!e.Choices[idx].Available(Simulation))
                for (int i = e.Choices.Count - 1; i >= 0; i--) if (e.Choices[i].Available(Simulation)) { idx = i; break; }
            ui.Notify(L.F("Time ran out! The crew had to: {0}", e.Choices[idx].Label), AdvisorSeverity.Critical);
            AudioFeedback.Play(AudioCue.Alert);
            ResolveEvent(idx, true);
        }

        public void QuitGame()
        {
            Debug.Log("[GameManager] Quit requested by the QUIT button.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnFlowChanged(MissionState from, MissionState to)
        {
            bool playing = to == MissionState.Playing;
            clock.Running = playing && missionActive;
            cameraController.InputEnabled = playing;
            cameraController.AutoOrbit = to == MissionState.MainMenu || to == MissionState.Briefing;
            placement.InputEnabled = playing;
            if (player != null) player.InputEnabled = playing;
            if (!playing) placement.CancelPlacement();
            ui.OnFlowChanged(to);
        }

        void OnTick()
        {
            if (Simulation == null || !missionActive) return;
            Simulation.Tick();
            if (Simulation.IsOver)
            {
                missionActive = false;
                clock.Running = false;
                AudioFeedback.Play(Simulation.Outcome == MissionOutcome.Success ? AudioCue.Success : AudioCue.Failure);
                Debug.Log($"[GameManager] Mission ended: {Simulation.Outcome} - {Simulation.OutcomeReason}");
                Flow.TrySet(MissionState.Debrief);
            }
            else if (Simulation.Events.Pending != null)
            {
                clock.Running = false;
                AudioFeedback.Play(Simulation.Events.Pending.Severity == AdvisorSeverity.Critical ? AudioCue.Critical : AudioCue.Alert);
                Flow.TrySet(MissionState.EventModal);
            }
        }

        void OnNotification(string msg, AdvisorSeverity severity)
        {
            ui.Notify(msg, severity);
            if (severity == AdvisorSeverity.Critical && Simulation?.Events.Pending == null) AudioFeedback.Play(AudioCue.Alert);
        }

        void OnBuildingCompleted(BuildingState b)
        {
            if (missionActive) AudioFeedback.Play(AudioCue.Complete);
        }

        void Update()
        {
            if (Simulation != null) AudioFeedback.SetAmbienceStorm(Mathf.Clamp01((Simulation.Environment.OpticalDepth - 0.6f) / 4f));
            UpdateDecisionTimer();
            var kb = Keyboard.current;
            if (kb == null || Flow.State != MissionState.Playing) return;
            if (kb.spaceKey.wasPressedThisFrame) clock.TogglePause();
            if (kb.zKey.wasPressedThisFrame && (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed)) ui.Undo();
            if (kb.hKey.wasPressedThisFrame) ui.OpenHelp();
            if (kb.tabKey.wasPressedThisFrame) ui.ToggleDashboard();
            if (kb.digit1Key.wasPressedThisFrame) clock.SetSpeed(1);
            if (kb.digit2Key.wasPressedThisFrame) clock.SetSpeed(2);
            if (kb.digit3Key.wasPressedThisFrame) clock.SetSpeed(3);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (kb.f8Key.wasPressedThisFrame) DebugAdvance(database.mission.hoursPerSol);
#endif
            if (kb.escapeKey.wasPressedThisFrame && !placement.IsPlacing && placement.LastCancelFrame != Time.frameCount)
            {
                if (placement.Selected != null) placement.Select(null);
                else ui.TogglePauseMenu();
            }
        }

        /// <summary>
        /// QA helper: advances the mission through the normal tick path until the given number of
        /// hours has passed, an emergency appears or the mission ends. Returns hours advanced.
        /// Also bound to F8 (one sol) in the Editor and development builds.
        /// </summary>
        public int DebugAdvance(int hours)
        {
            if (Simulation == null || !missionActive) return 0;
            int n = 0;
            while (n < hours && missionActive && Flow.State == MissionState.Playing)
            {
                OnTick();
                n++;
            }
            return n;
        }

        public bool PauseForMenu(bool paused)
        {
            if (Flow.State != MissionState.Playing) return false;
            clock.Running = !paused && missionActive;
            cameraController.InputEnabled = !paused;
            placement.InputEnabled = !paused;
            if (player != null) player.InputEnabled = !paused;
            return true;
        }
    }
}
