// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace MarsColony
{
    /// <summary>Modal emergency dialog: situation, science fact, real-data attribution and choices.</summary>
    public class EventModal : UIPanel
    {
        readonly Text title, body, fact, data, timerText;
        readonly Image timerFill;
        readonly RectTransform factBox, dataBox, choices;
        readonly List<GameObject> choiceObjects = new List<GameObject>();

        public EventModal(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Rect(ui.Root, "EventModal");
            UIFactory.Stretch(Rect);
            var overlay = UIFactory.Image(Rect, "Overlay", new Color(0.05f, 0f, 0f, 0.55f));
            overlay.raycastTarget = true;
            UIFactory.Stretch(overlay.rectTransform);

            var panel = UIFactory.Panel(Rect, "Panel", UIColors.PanelDeep);
            UIFactory.Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 10));
            UIFactory.Vertical(panel, 12, 30, true);
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.35f, 0.2f, 0.8f);
            outline.effectDistance = new Vector2(2, -2);

            var tag = UIFactory.Label(panel, "EMERGENCY  -  DECIDE BEFORE TIME RUNS OUT", 14, UIColors.Bad, TextAnchor.MiddleLeft, FontStyle.Bold);
            timerText = UIFactory.Label(panel, "", 22, UIColors.Warn, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(timerText, 28);
            UIFactory.Bar(panel, UIColors.Bad, out timerFill, 10);
            UIFactory.Layout(tag, 18);
            title = UIFactory.Label(panel, "", 34, UIColors.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            body = UIFactory.Label(panel, "", 18, UIColors.Text, TextAnchor.UpperLeft);

            factBox = UIFactory.Panel(panel, "Fact", UIColors.Fact);
            UIFactory.Vertical(factBox, 4, 12);
            UIFactory.Layout(UIFactory.Label(factBox, "NASA SCIENCE", 13, UIColors.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold), 16);
            fact = UIFactory.Label(factBox, "", 16, UIColors.Text, TextAnchor.UpperLeft);

            dataBox = UIFactory.Panel(panel, "Data", UIColors.Data);
            UIFactory.Vertical(dataBox, 4, 12);
            UIFactory.Layout(UIFactory.Label(dataBox, "REAL NASA DATA (archived, not live)", 13, UIColors.Warn, TextAnchor.MiddleLeft, FontStyle.Bold), 16);
            data = UIFactory.Label(dataBox, "", 15, UIColors.Text, TextAnchor.UpperLeft);

            UIFactory.Layout(UIFactory.Label(panel, "WHAT WILL YOU DO?  (every choice has a cost)", 16, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold), 22);
            choices = UIFactory.Rect(panel, "Choices");
            UIFactory.Vertical(choices, 8, 0);
            SetVisible(false);
        }

        public void Show(MissionEvent e, ColonySimulation sim)
        {
            foreach (var o in choiceObjects) Object.Destroy(o);
            choiceObjects.Clear();
            title.Set(e.Title);
            body.Set(e.Body);
            fact.Set(e.ScienceFact);
            factBox.gameObject.SetActive(!string.IsNullOrEmpty(e.ScienceFact));
            data.Set(e.DataAttribution);
            dataBox.gameObject.SetActive(!string.IsNullOrEmpty(e.DataAttribution));

            for (int i = 0; i < e.Choices.Count; i++)
            {
                var c = e.Choices[i];
                int idx = i;
                bool available = c.Available(sim);
                var rt = UIFactory.Panel(choices, "Choice", UIColors.Button);
                var btn = rt.gameObject.AddComponent<Button>();
                var colors = btn.colors;
                colors.highlightedColor = new Color(1.5f, 1.4f, 1.3f); colors.colorMultiplier = 1.6f;
                colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
                btn.colors = colors;
                btn.interactable = available;
                btn.onClick.AddListener(() => { AudioFeedback.Play(AudioCue.Click); ui.Game.ResolveEvent(idx); });
                UIFactory.Vertical(rt, 3, 14);
                UIFactory.Label(rt, $"{i + 1}.  {c.Label}", 20, UIColors.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIFactory.Label(rt, c.Description, 15, UIColors.TextDim, TextAnchor.UpperLeft);
                UIFactory.Label(rt, available ? "<color=#FF9F80>" + L.F("Cost: {0}", c.CostText) + "</color>" : "<color=#FF5A4A>" + L.F("Not possible: {0}", c.UnavailableReason) + "</color>", 15, UIColors.Text, TextAnchor.UpperLeft);
                choiceObjects.Add(rt.gameObject);
            }
            SetVisible(true);
            Rect.SetAsLastSibling();
        }

        public void Hide() => SetVisible(false);

        public void UpdateTimer(float left, float total)
        {
            if (!Visible) return;
            bool on = total > 0f;
            timerText.gameObject.SetActive(on);
            timerFill.transform.parent.gameObject.SetActive(on);
            if (!on) return;
            timerText.Set(L.F("TIME TO DECIDE: {0} s", Mathf.CeilToInt(left)));
            timerText.color = left <= 5f ? UIColors.Bad : UIColors.Warn;
            UIFactory.SetFill(timerFill, left / total);
        }
    }

    /// <summary>End-of-mission debrief with outcome, statistics, decisions, lessons and suggestions.</summary>
    public class DebriefScreen : UIPanel
    {
        readonly Text headline, summary, content;
        readonly ScrollRect scroll;

        public DebriefScreen(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Rect(ui.Root, "Debrief");
            UIFactory.Stretch(Rect);
            UIFactory.PhotoBackground(Rect, UIFactory.BriefingPhoto, UIFactory.BriefingPhotoCredit, 0.55f);
            var panel = UIFactory.Panel(Rect, "Panel", UIColors.PanelDeep);
            UIFactory.Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 940));
            UIFactory.Vertical(panel, 10, 30);
            UIFactory.Layout(UIFactory.Label(panel, "MISSION DEBRIEF", 16, UIColors.TextDim, TextAnchor.MiddleLeft, FontStyle.Bold), 20);
            headline = UIFactory.Label(panel, "", 44, UIColors.Good, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(headline, 54);
            summary = UIFactory.Label(panel, "", 20, UIColors.Text, TextAnchor.UpperLeft);
            var c = UIFactory.ScrollView(panel, "Scroll", out scroll);
            UIFactory.Layout(scroll, 560, 640);
            content = UIFactory.Label(c, "", 17, UIColors.Text, TextAnchor.UpperLeft);
            var buttons = UIFactory.Rect(panel, "Buttons");
            UIFactory.Horizontal(buttons, 16);
            UIFactory.Layout(buttons, 60, 60);
            UIFactory.Button(buttons, "PLAY AGAIN", ui.Game.Restart, 24, UIColors.Accent);
            UIFactory.Button(buttons, "SCIENCE FACTS", () => ui.ShowInfo("Real Science vs Game Simplifications", ScienceContent.FactsVsAssumptions), 20);
            UIFactory.Button(buttons, "MAIN MENU", ui.Game.ReturnToMenu, 20);
            SetVisible(false);
        }

        static string H(string s) => $"\n<color=#FF7A2F><b>{L.T(s)}</b></color>";

        public void Show(DebriefReport r)
        {
            bool win = r.Outcome == MissionOutcome.Success;
            headline.Set(r.Headline);
            headline.color = win ? UIColors.Good : UIColors.Bad;
            summary.Set(r.Summary + "\n" + (win ? L.F("Rating: <b>{0} / 5</b> (1 for surviving + 1 per bonus goal)", r.Stars) : L.T("Every failure teaches something. Read what happened, then try a new strategy.")));

            var sb = new StringBuilder();
            sb.Append(H("OBJECTIVES"));
            foreach (var o in r.Objectives)
                sb.Append("\n" + (o.Completed ? "<color=#5CF27F>" + L.T("[DONE]") + "</color>" : "<color=#FF5A4A>[ -- ]</color>") + $" {o.Title} <color=#9AA0AA>- {o.Progress}</color>");
            sb.Append(H("MISSION STATISTICS"));
            foreach (var s in r.Stats) sb.Append("\n- " + s);
            sb.Append(H("RESOURCE SHORTAGES"));
            foreach (var s in r.Shortages) sb.Append("\n- " + s);
            sb.Append(H("YOUR DECISIONS"));
            if (r.Decisions.Count == 0) sb.Append("\n- " + L.T("No emergencies were reached."));
            foreach (var d in r.Decisions)
                sb.Append("\n<b>" + L.F("Sol {0} - {1}", d.Sol, d.EventTitle) + "</b>\n  " + L.F("You chose: <color=#FFD36B>{0}</color>.", d.Choice) + $" {d.Consequence}\n  <color=#8FD8FF><i>{d.Lesson}</i></color>");
            sb.Append(H("SCIENCE LESSONS"));
            foreach (var s in r.Lessons) sb.Append("\n- " + s);
            sb.Append(H("IDEAS FOR NEXT TIME"));
            foreach (var s in r.Suggestions) sb.Append("\n- " + s);
            sb.Append("\n\n<color=#9AA0AA><i>" + L.T("Note: this is an educational simulation. Real NASA facts are mixed with simplified game numbers - see SCIENCE FACTS for which is which.") + "</i></color>");
            content.Set(sb.ToString());
            SetVisible(true);
            Rect.SetAsLastSibling();
            scroll.verticalNormalizedPosition = 1f;
        }

        public void Hide() => SetVisible(false);
    }

    /// <summary>Short-lived toast messages for simulation notifications.</summary>
    public class NotificationFeed : UIPanel
    {
        class Toast { public RectTransform Rt; public CanvasGroup Group; public float Born; }
        readonly List<Toast> toasts = new List<Toast>();
        const float Life = 7f;

        public NotificationFeed(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Rect(ui.Root, "Notifications");
            UIFactory.Anchor(Rect, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -126), new Vector2(720, 10));
            var v = UIFactory.Vertical(Rect, 6, 0, true);
            v.childAlignment = TextAnchor.UpperCenter;
        }

        public void Push(string msg, AdvisorSeverity severity)
        {
            var rt = UIFactory.Panel(Rect, "Toast", new Color(0.05f, 0.06f, 0.08f, 0.92f));
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            var h = UIFactory.Horizontal(rt, 8, 0);
            h.childForceExpandWidth = false;
            h.padding = new RectOffset(0, 12, 8, 8);
            var stripe = UIFactory.Image(rt, "Stripe", UIColors.ForSeverity(severity));
            UIFactory.Layout(stripe, -1, -1, 5, 0);
            var t = UIFactory.Label(rt, msg, 16, UIColors.Text);
            UIFactory.Layout(t, -1, -1, 680, 1);
            rt.GetComponent<Image>().raycastTarget = false;
            toasts.Add(new Toast { Rt = rt, Group = g, Born = Time.unscaledTime });
            while (toasts.Count > 4) { Object.Destroy(toasts[0].Rt.gameObject); toasts.RemoveAt(0); }
            if (severity == AdvisorSeverity.Info) AudioFeedback.Play(AudioCue.Notify);
        }

        public void Update()
        {
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                float age = Time.unscaledTime - toasts[i].Born;
                toasts[i].Group.alpha = Mathf.Clamp01((Life - age) / 1f) * Mathf.Clamp01(age / 0.2f);
                if (age > Life) { Object.Destroy(toasts[i].Rt.gameObject); toasts.RemoveAt(i); }
            }
        }

        public void Clear()
        {
            foreach (var t in toasts) if (t.Rt != null) Object.Destroy(t.Rt.gameObject);
            toasts.Clear();
        }
    }
}
