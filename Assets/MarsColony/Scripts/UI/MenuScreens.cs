// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MarsColony
{
    public class MainMenuScreen : UIPanel
    {
        public MainMenuScreen(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Rect(ui.Root, "MainMenu");
            UIFactory.Stretch(Rect);
            UIFactory.PhotoBackground(Rect, UIFactory.MenuPhoto, UIFactory.MenuPhotoCredit, 0.15f, leftGradient: true);

            var col = UIFactory.Panel(Rect, "MenuColumn", new Color(0.03f, 0.035f, 0.05f, 0.82f));
            UIFactory.Anchor(col, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(110, 0), new Vector2(560, 820));
            UIFactory.Vertical(col, 14, 40);

            var tag = UIFactory.Label(col, "NASA SPACE APPS CHALLENGE 2026  |  JUNIOR ASTRONAUT MISSION TRAINER", 14, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(tag, 22);
            var title = UIFactory.Label(col, "MARS COLONY", 76, UIColors.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(title, 88);
            var sub = UIFactory.Label(col, "MISSION SURVIVAL", 32, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(sub, 40);
            var blurb = UIFactory.Label(col, "Command four astronauts for 30 Martian sols. Balance oxygen, water, food, power and radiation, and discover why every engineering choice has a cost.", 19, UIColors.TextDim);
            UIFactory.Layout(blurb, 90);

            UIFactory.Layout(UIFactory.Button(col, "PLAY", ui.Game.ShowBriefing, 26, UIColors.Accent), 64, 64);
            UIFactory.Layout(UIFactory.Button(col, "HOW TO PLAY", () => ui.ShowInfo("How to Play", ScienceContent.HowToPlay), 20), 50, 50);
            UIFactory.Layout(UIFactory.Button(col, "SCIENCE: FACTS vs GAME RULES", () => ui.ShowInfo("Real Science vs Game Simplifications", ScienceContent.FactsVsAssumptions), 20), 50, 50);
            UIFactory.Layout(UIFactory.Button(col, "CREDITS", () => ui.ShowInfo("Credits", ScienceContent.Credits), 20), 50, 50);
            UIFactory.Layout(UIFactory.Button(col, L.IsArabic ? "English" : "العربية  |  Arabic", () =>
            {
                L.Set(L.IsArabic ? Language.English : Language.Arabic);
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }, 20, new Color(0.18f, 0.3f, 0.42f)), 50, 50);
            // Quit needs a second press within 3 seconds, so it can never happen by accident.
            Button quit = null;
            float armedUntil = -1f;
            quit = UIFactory.Button(col, "QUIT", () =>
            {
                if (Time.unscaledTime < armedUntil) { ui.Game.QuitGame(); return; }
                armedUntil = Time.unscaledTime + 3f;
                UIFactory.ButtonText(quit).Set(L.T("PRESS AGAIN TO QUIT"));
            }, 20);
            UIFactory.Layout(quit, 50, 50);

            var foot = UIFactory.Label(Rect, "Educational project. Not affiliated with or endorsed by NASA. Uses NASA open data (DONKI).", 14, UIColors.TextDim, TextAnchor.LowerRight);
            UIFactory.Anchor(foot.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 40), new Vector2(900, 30));
        }
    }

    public class BriefingScreen : UIPanel
    {
        public BriefingScreen(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Rect(ui.Root, "Briefing");
            UIFactory.Stretch(Rect);
            UIFactory.PhotoBackground(Rect, UIFactory.BriefingPhoto, UIFactory.BriefingPhotoCredit, 0.45f);

            var panel = UIFactory.Panel(Rect, "BriefingPanel", UIColors.PanelDeep);
            UIFactory.Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320, 900));
            var v = UIFactory.Vertical(panel, 12, 34);

            var head = UIFactory.Label(panel, "MISSION BRIEFING", 40, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(head, 48);
            var intro = UIFactory.Label(panel, "Commander, your crew has landed safely in a flat plain on Mars. The landing module keeps four astronauts alive, but its supplies will not last 30 sols. Build a colony that can make its own oxygen, store energy for the night and grow food - and be ready for emergencies. Messages to Earth take many minutes, so the decisions are yours.", 19, UIColors.Text);
            UIFactory.Layout(intro, 84);

            var cols = UIFactory.Rect(panel, "Columns");
            UIFactory.Horizontal(cols, 24);
            UIFactory.Layout(cols, 560, 560);

            var left = UIFactory.Panel(cols, "Left", UIColors.PanelLight);
            UIFactory.Vertical(left, 8, 18);
            Section(left, "OBJECTIVES");
            Line(left, "<b>Main goal:</b> keep all 4 astronauts alive for 30 sols.");
            Line(left, "<b>Bonus goals:</b> make your own oxygen - grow food - keep radiation under 50 mSv - keep crew health above 50%.");
            Section(left, "YOUR CREW");
            Line(left, "Cmdr. Lena Ortiz - mission lead\nDr. Kofi Mensah - botanist (greenhouse)\nEng. Mei Tanaka - power & life support\nDr. Arjun Rao - flight surgeon (radiation & health)");
            Line(left, "<i>Fictional characters.</i>", UIColors.TextDim);
            Section(left, "A SOL IS A MARTIAN DAY");
            Line(left, "A real sol lasts about 24 h 40 min. In this game one sol passes in about 24 seconds at normal speed, split into 24 'Mars hours'. Daylight lasts from 06:00 to 18:00.");

            var right = UIFactory.Panel(cols, "Right", UIColors.PanelLight);
            UIFactory.Vertical(right, 8, 18);
            Section(right, "WHAT YOU MUST MANAGE");
            var db = ui.Game.Database;
            foreach (var r in db.resources)
                Line(right, $"<color=#{UIColors.Hex(r.color)}><b>{L.T(r.displayName)}</b></color> - {L.T(r.tooltip)}");
            Line(right, $"<color=#{UIColors.Hex(UIColors.Bad)}><b>{L.T("Radiation dose")}</b></color> - " + L.T("space radiation adds up over time. Habitat walls and regolith shielding protect the crew; working outside (EVA) does not."));

            var buttons = UIFactory.Rect(panel, "Buttons");
            UIFactory.Horizontal(buttons, 20);
            UIFactory.Layout(buttons, 64, 64);
            UIFactory.Button(buttons, "BACK", ui.Game.ReturnToMenu, 22);
            tutorialButton = UIFactory.Button(buttons, "", () => { TutorialSystem.Enabled = !TutorialSystem.Enabled; RefreshTutorialButton(); }, 20);
            RefreshTutorialButton();
            UIFactory.Button(buttons, "BEGIN MISSION", ui.Game.StartMission, 26, UIColors.Accent);
        }

        readonly Button tutorialButton;

        void RefreshTutorialButton()
        {
            UIFactory.ButtonText(tutorialButton).Set(L.T(TutorialSystem.Enabled ? "TUTORIAL: ON" : "TUTORIAL: OFF"));
            tutorialButton.GetComponent<Image>().color = TutorialSystem.Enabled ? new Color(0.15f, 0.42f, 0.3f) : UIColors.Button;
        }

        static void Section(Transform p, string text)
        {
            var t = UIFactory.Label(p, text, 20, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(t, 28);
        }

        static void Line(Transform p, string text, Color? c = null)
        {
            UIFactory.Label(p, text, 17, c ?? UIColors.Text, TextAnchor.UpperLeft);
        }
    }

    public class InfoScreen : UIPanel
    {
        readonly Text title, body;
        readonly ScrollRect scroll;

        public InfoScreen(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Rect(ui.Root, "InfoScreen");
            UIFactory.Stretch(Rect);
            var overlay = UIFactory.Image(Rect, "Overlay", UIColors.Overlay);
            overlay.raycastTarget = true;
            UIFactory.Stretch(overlay.rectTransform);
            var panel = UIFactory.Panel(Rect, "InfoPanel", UIColors.PanelDeep);
            UIFactory.Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 820));
            UIFactory.Vertical(panel, 12, 30);
            title = UIFactory.Label(panel, "", 34, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(title, 44);
            var content = UIFactory.ScrollView(panel, "Scroll", out scroll);
            UIFactory.Layout(scroll, 600, 640);
            body = UIFactory.Label(content, "", 19, UIColors.Text, TextAnchor.UpperLeft);
            UIFactory.Layout(UIFactory.Button(panel, "CLOSE", () => SetVisible(false), 22), 56, 56);
            SetVisible(false);
        }

        public void Show(string t, string b)
        {
            title.Set(L.T(t));
            body.Set(L.T(b));
            SetVisible(true);
            Rect.SetAsLastSibling();
            scroll.verticalNormalizedPosition = 1f;
        }
    }

    public class PauseMenu : UIPanel
    {
        public PauseMenu(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Rect(ui.Root, "PauseMenu");
            UIFactory.Stretch(Rect);
            var overlay = UIFactory.Image(Rect, "Overlay", UIColors.Overlay);
            overlay.raycastTarget = true;
            UIFactory.Stretch(overlay.rectTransform);
            var panel = UIFactory.Panel(Rect, "PausePanel", UIColors.PanelDeep);
            UIFactory.Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460, 520));
            UIFactory.Vertical(panel, 12, 30);
            UIFactory.Layout(UIFactory.Label(panel, "PAUSED", 36, UIColors.Accent, TextAnchor.MiddleCenter, FontStyle.Bold), 50);
            UIFactory.Layout(UIFactory.Button(panel, "RESUME", ui.TogglePauseMenu, 22, UIColors.Accent), 56, 56);
            UIFactory.Layout(UIFactory.Button(panel, "HOW TO PLAY", () => ui.ShowInfo("How to Play", ScienceContent.HowToPlay), 20), 50, 50);
            UIFactory.Layout(UIFactory.Button(panel, "SCIENCE FACTS", () => ui.ShowInfo("Real Science vs Game Simplifications", ScienceContent.FactsVsAssumptions), 20), 50, 50);
            UIFactory.Layout(UIFactory.Button(panel, "RESTART MISSION", () => { SetVisible(false); ui.Game.Restart(); }, 20), 50, 50);
            UIFactory.Layout(UIFactory.Button(panel, "MAIN MENU", () => { SetVisible(false); ui.Game.ReturnToMenu(); }, 20), 50, 50);
            SetVisible(false);
        }

        public override void SetVisible(bool v)
        {
            base.SetVisible(v);
            if (v) Rect.SetAsLastSibling();
        }
    }
}
