// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;
using UnityEngine.UI;

namespace MarsColony
{
    /// <summary>Floating "?" button that follows the commander astronaut around the colony.</summary>
    public class CommanderHelpButton : UIPanel
    {
        readonly Text nameText, promptText;
        readonly Image pulse;
        CrewView crew;
        /// <summary>Context prompt shown above the commander (e.g. "[F] Enter the lander").</summary>
        public System.Func<string> PromptProvider;

        public CommanderHelpButton(UIManager ui, System.Action onClick) : base(ui)
        {
            Rect = UIFactory.Rect(ui.Root, "CommanderHelp");
            Rect.anchorMin = Rect.anchorMax = Vector2.zero;
            Rect.pivot = new Vector2(0.5f, 0f);
            Rect.sizeDelta = new Vector2(280, 130);
            var v = UIFactory.Vertical(Rect, 2, 0);
            v.childAlignment = TextAnchor.LowerCenter;
            v.childControlWidth = false;
            v.childForceExpandWidth = false;

            promptText = UIFactory.Label(Rect, "", 19, new Color(1f, 0.88f, 0.45f), TextAnchor.LowerCenter, FontStyle.Bold);
            UIFactory.Layout(promptText, 50, 50, 280);
            promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var ps = promptText.gameObject.AddComponent<Outline>();
            ps.effectColor = new Color(0, 0, 0, 0.95f);
            ps.effectDistance = new Vector2(2, -2);

            nameText = UIFactory.Label(Rect, "", 14, UIColors.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Layout(nameText, 20, 20, 280);
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            nameText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);

            var btn = UIFactory.Button(Rect, "?", () => onClick(), 26, new Color(0.15f, 0.55f, 0.85f));
            UIFactory.Layout(btn, 46, 46, 46);
            pulse = btn.GetComponent<Image>();
            UIFactory.Tooltip(btn, () => L.T("Ask your commander: what should I do now?"));
            SetVisible(false);
        }

        public void Bind(CrewView c) => crew = c;

        public void Update(bool show, Camera cam)
        {
            var a = crew != null ? crew.Commander : null;
            show &= a != null && cam != null;
            Vector3 world = Vector3.zero;
            if (show)
            {
                // When the commander is inside, the button hovers over the landing module.
                world = a.Visible ? a.HeadPosition + Vector3.up * 1.4f : a.transform.parent.position + Vector3.up * 7f;
                if (!a.Visible && ui.Game.Simulation != null)
                    foreach (var b in ui.Game.Simulation.Buildings)
                        if (b.Def.type == BuildingType.Lander) { world = ui.Game.ColonyCenterOf(b) + Vector3.up * 7.5f; break; }
                var sp = cam.WorldToScreenPoint(world);
                show = sp.z > 0;
                if (show)
                {
                    var canvas = ui.Root.GetComponentInParent<Canvas>();
                    float scale = canvas != null ? canvas.scaleFactor : 1f;
                    var pos = new Vector2(sp.x, sp.y) / scale;
                    var size = ui.Root.rect.size;
                    // Hide when the commander is off-screen or behind the HUD/build bar (the HELP button is always available).
                    show = pos.x > 80 && pos.x < size.x - 80 && pos.y > 170 && pos.y < size.y - 220;
                    Rect.anchoredPosition = pos;
                    nameText.Set(L.T(a.DisplayName) + (a.Visible ? "" : " " + L.T("(inside)")));
                    promptText.Set(PromptProvider != null ? PromptProvider() : "");
                    float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                    pulse.color = Color.Lerp(new Color(0.15f, 0.55f, 0.85f), new Color(0.35f, 0.8f, 1f), k);
                }
            }
            SetVisible(show);
        }
    }

    /// <summary>The commander's advice: current stage, what to do, why, and a milestone checklist.</summary>
    public class HelpPanel : UIPanel
    {
        readonly Text stage, title, instruction, why, checklist, urgent;
        readonly Button showMe;
        GuideInfo info;
        int speedBefore = 1;

        public HelpPanel(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Panel(ui.Root, "HelpPanel", new Color(0.04f, 0.07f, 0.1f, 0.97f));
            UIFactory.Anchor(Rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(760, 10));
            UIFactory.Vertical(Rect, 8, 24, true);
            var outline = Rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.35f, 0.75f, 1f, 0.9f);
            outline.effectDistance = new Vector2(2, -2);

            UIFactory.Layout(UIFactory.Label(Rect, "COMMANDER LENA ORTIZ", 14, UIColors.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold), 18);
            stage = UIFactory.Label(Rect, "", 15, UIColors.TextDim, TextAnchor.MiddleLeft, FontStyle.Bold);
            urgent = UIFactory.Label(Rect, "", 15, UIColors.Bad, TextAnchor.MiddleLeft, FontStyle.Bold);
            title = UIFactory.Label(Rect, "", 28, UIColors.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            instruction = UIFactory.Label(Rect, "", 20, new Color(1f, 0.85f, 0.5f), TextAnchor.UpperLeft, FontStyle.Bold);
            why = UIFactory.Label(Rect, "", 16, UIColors.Text, TextAnchor.UpperLeft);
            UIFactory.Layout(UIFactory.Label(Rect, "MISSION STAGES", 14, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold), 20);
            checklist = UIFactory.Label(Rect, "", 15, UIColors.Text, TextAnchor.UpperLeft);

            var row = UIFactory.Rect(Rect, "Buttons");
            UIFactory.Horizontal(row, 12);
            UIFactory.Layout(row, 50, 50);
            showMe = UIFactory.Button(row, "SHOW ME", ShowMe, 18, new Color(0.15f, 0.42f, 0.3f));
            UIFactory.Button(row, "GOT IT", Close, 20, UIColors.Accent);
            SetVisible(false);
        }

        public void Open()
        {
            var sim = ui.Game.Simulation;
            if (sim == null) return;
            info = sim.Guide.GetGuide();
            speedBefore = ui.Game.Clock.SpeedIndex;
            ui.Game.Clock.SetSpeed(0);

            stage.Set(L.F("STAGE {0} OF {1}", info.Stage, info.StageCount));
            urgent.Set(info.Urgent ? L.T("URGENT - do this first:") : "");
            urgent.gameObject.SetActive(info.Urgent);
            title.Set(info.Title);
            instruction.Set(info.Instruction);
            why.Set(L.F("Why: {0}", info.Why));
            var lines = new System.Collections.Generic.List<string>();
            for (int i = 0; i < info.Checklist.Count; i++)
            {
                var (label, done) = info.Checklist[i];
                string mark = done ? "<color=#5CF27F>" + L.T("[DONE]") + "</color>" : (i + 1 == info.Stage ? "<color=#FFD36B>" + L.T("[NOW]") + "</color>" : "<color=#9AA0AA>[ .. ]</color>");
                lines.Add($"{mark}  {i + 1}. {label}");
            }
            checklist.Set(string.Join("\n", lines));
            showMe.gameObject.SetActive(info.Focus != GuideFocus.None);
            SetVisible(true);
            Rect.SetAsLastSibling();
            AudioFeedback.Play(AudioCue.Notify);
        }

        void Close()
        {
            SetVisible(false);
            if (ui.Game.Flow.State == MissionState.Playing) ui.Game.Clock.SetSpeed(Mathf.Max(1, speedBefore));
        }

        void ShowMe()
        {
            if (info == null) return;
            Close();
            switch (info.Focus)
            {
                case GuideFocus.BuildCard:
                    ui.FlashHighlight(ui.BuildMenu.CardFor(info.BuildType));
                    break;
                case GuideFocus.TimeControls:
                    ui.FlashHighlight(ui.Hud.SpeedControls);
                    break;
                case GuideFocus.Building:
                    if (info.FocusBuilding != null)
                    {
                        ui.Game.Placement.Select(info.FocusBuilding);
                        ui.Game.CameraRig.Focus(ui.Game.ColonyCenterOf(info.FocusBuilding), 36f);
                        ui.FlashHighlight(ui.Inspector.Rect);
                    }
                    break;
            }
        }
    }
}
