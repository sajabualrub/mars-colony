// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MarsColony
{
    /// <summary>
    /// Builds the whole uGUI interface in code and switches screens according to the mission
    /// flow. Individual panels own their layout and refresh logic.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        GameManager game;
        Canvas canvas;
        RectTransform root;

        MainMenuScreen mainMenu;
        BriefingScreen briefing;
        InfoScreen info;
        PauseMenu pause;
        HudPanel hud;
        BuildMenuPanel buildMenu;
        InspectorPanel inspector;
        AdvisorPanel advisor;
        EventModal eventModal;
        DebriefScreen debrief;
        NotificationFeed notifications;
        TutorialSystem tutorial;
        CommanderHelpButton helpButton;
        HelpPanel helpPanel;
        DashboardPanel dashboard;
        MissionState state;

        public HudPanel Hud => hud;
        public BuildMenuPanel BuildMenu => buildMenu;
        public InspectorPanel Inspector => inspector;
        public AdvisorPanel Advisor => advisor;

        public GameManager Game => game;
        public RectTransform Root => root;

        public void Initialize(GameManager gm)
        {
            game = gm;
            BuildCanvas();

            hud = new HudPanel(this);
            advisor = new AdvisorPanel(this);
            buildMenu = new BuildMenuPanel(this);
            inspector = new InspectorPanel(this);
            notifications = new NotificationFeed(this);
            eventModal = new EventModal(this);
            debrief = new DebriefScreen(this);
            mainMenu = new MainMenuScreen(this);
            briefing = new BriefingScreen(this);
            pause = new PauseMenu(this);
            info = new InfoScreen(this);
            helpPanel = new HelpPanel(this);
            dashboard = new DashboardPanel(this);
            helpButton = new CommanderHelpButton(this, OpenHelp);
            tutorial = new TutorialSystem(this);
            TooltipSystem.Create(root);

            gm.SimulationCreated += OnSimulationCreated;
            gm.Placement.SelectionChanged += inspector.Show;
            gm.Placement.PlacementModeChanged += buildMenu.OnPlacementModeChanged;
        }

        void BuildCanvas()
        {
            var go = new GameObject("UI Canvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            root = (RectTransform)go.transform;

            var existing = FindAnyObjectByType<EventSystem>();
            if (existing == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                existing = es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }
            // WASD/arrows move the astronaut and Space pauses: the UI must never react to them
            // (otherwise walking could move button focus and Space could "click" Quit or Language).
            existing.sendNavigationEvents = false;
        }

        void LateUpdate()
        {
            // Never keep keyboard focus on a button after it was clicked.
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject.GetComponent<Button>() != null)
                es.SetSelectedGameObject(null);
        }

        void OnSimulationCreated(ColonySimulation sim)
        {
            hud.Bind(sim);
            advisor.Bind(sim);
            buildMenu.Bind(sim);
            inspector.Bind(sim);
            notifications.Clear();
        }

        public void OnMissionStarted(ColonySimulation sim) => tutorial.Begin(sim);
        public void BindCrew(CrewView crew) => helpButton.Bind(crew);
        public void BindPlayer(PlayerController p) => helpButton.PromptProvider = () => p.Prompt;
        public void FlashHighlight(RectTransform target) => tutorial.Flash(target);

        public void OpenHelp()
        {
            if (state != MissionState.Playing) return;
            helpPanel.Open();
        }

        public void ToggleDashboard()
        {
            if (state != MissionState.Playing) { dashboard.Close(); return; }
            dashboard.Toggle();
        }

        public void Undo()
        {
            if (state != MissionState.Playing) return;
            int refund = game.Placement.UndoLast(out var removed);
            if (removed == null) { AudioFeedback.Play(AudioCue.Invalid); return; }
            AudioFeedback.Play(AudioCue.Click);
            Notify(L.F("Undo: removed {0}, {1} materials returned.", removed.Def.LocalName, refund), AdvisorSeverity.Info);
        }
        public void StopTutorial() => tutorial.Stop();

        public void OnFlowChanged(MissionState state)
        {
            this.state = state;
            bool playing = state == MissionState.Playing || state == MissionState.EventModal;
            hud.SetVisible(playing);
            advisor.SetVisible(playing);
            buildMenu.SetVisible(state == MissionState.Playing);
            if (!playing) inspector.Show(null);
            notifications.SetVisible(playing);
            mainMenu.SetVisible(state == MissionState.MainMenu);
            briefing.SetVisible(state == MissionState.Briefing);
            pause.SetVisible(false);
            info.SetVisible(false);
            helpPanel.SetVisible(false);
            if (state != MissionState.Playing) dashboard.Close();

            if (state == MissionState.EventModal && game.Simulation?.Events.Pending != null) eventModal.Show(game.Simulation.Events.Pending, game.Simulation);
            else eventModal.Hide();

            if (state == MissionState.Debrief) debrief.Show(game.Simulation.Debrief.BuildReport());
            else debrief.Hide();
        }

        public void Notify(string message, AdvisorSeverity severity) => notifications.Push(message, severity);

        public void TogglePauseMenu()
        {
            bool show = !pause.Visible;
            if (game.PauseForMenu(show)) pause.SetVisible(show);
        }

        public void ShowInfo(string title, string body) => info.Show(title, body);

        void Update()
        {
            if (game == null || game.Simulation == null) return;
            hud.Refresh();
            advisor.Refresh();
            buildMenu.Refresh();
            inspector.Refresh();
            notifications.Update();
            dashboard.Refresh();
            eventModal.UpdateTimer(game.DecisionTimeLeft, game.DecisionTimeTotal);
            tutorial.Update(state == MissionState.Playing && !pause.Visible && !info.Visible);
            helpButton.Update(state == MissionState.Playing && !pause.Visible && !info.Visible && !helpPanel.Visible && !dashboard.Visible, game.CameraRig.Cam);
        }
    }

    /// <summary>Base class for code-built UI panels.</summary>
    public abstract class UIPanel
    {
        protected readonly UIManager ui;
        public RectTransform Rect { get; protected set; }
        public bool Visible => Rect != null && Rect.gameObject.activeSelf;

        protected UIPanel(UIManager ui) { this.ui = ui; }
        public virtual void SetVisible(bool v) { if (Rect != null) Rect.gameObject.SetActive(v); }
    }
}
