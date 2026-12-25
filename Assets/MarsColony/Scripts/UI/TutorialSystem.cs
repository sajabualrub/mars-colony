// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsColony
{
    /// <summary>
    /// Interactive first-mission tutorial. Each step explains one idea, highlights the relevant
    /// part of the screen and waits until the player actually does it (or presses Next).
    /// </summary>
    public class TutorialSystem : UIPanel
    {
        public static bool Enabled = true;

        class Step
        {
            public string Title;
            public string Body;
            public Func<RectTransform> Highlight;
            public Func<bool> Done;     // null = wait for the Next button
            public Action OnEnter;
        }

        readonly List<Step> steps = new List<Step>();
        readonly Text counter, title, body;
        readonly Button next, skip;
        readonly RectTransform frame;
        int index = -1;
        bool active;
        ColonySimulation sim;
        float stepStart;
        RectTransform flashTarget;
        float flashUntil;

        /// <summary>Highlight a UI element for a few seconds (used by the commander's "Show me").</summary>
        public void Flash(RectTransform target, float seconds = 5f)
        {
            flashTarget = target;
            flashUntil = Time.unscaledTime + seconds;
            frame.SetAsLastSibling();
        }

        public bool Active => active;

        public TutorialSystem(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Panel(ui.Root, "Tutorial", new Color(0.04f, 0.07f, 0.1f, 0.96f));
            UIFactory.Anchor(Rect, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -132), new Vector2(720, 10));
            UIFactory.Vertical(Rect, 8, 20, true);
            var outline = Rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.35f, 0.85f, 1f, 0.9f);
            outline.effectDistance = new Vector2(2, -2);

            counter = UIFactory.Label(Rect, "", 14, UIColors.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            title = UIFactory.Label(Rect, "", 24, UIColors.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            body = UIFactory.Label(Rect, "", 18, UIColors.Text, TextAnchor.UpperLeft);

            var row = UIFactory.Rect(Rect, "Buttons");
            UIFactory.Horizontal(row, 12);
            UIFactory.Layout(row, 46, 46);
            skip = UIFactory.Button(row, "SKIP TUTORIAL", Stop, 16);
            next = UIFactory.Button(row, "NEXT", Advance, 20, UIColors.Accent);

            // Pulsing highlight frame (never blocks clicks).
            var f = UIFactory.Image(ui.Root, "TutorialHighlight", new Color(0.35f, 0.9f, 1f, 1f));
            f.sprite = FrameSprite;
            f.type = Image.Type.Sliced;
            f.raycastTarget = false;
            frame = f.rectTransform;
            frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.gameObject.SetActive(false);

            BuildSteps();
            SetVisible(false);
        }

        static Sprite frameSprite;
        static Sprite FrameSprite
        {
            get
            {
                if (frameSprite != null) return frameSprite;
                const int s = 32, b = 4;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < s; x++)
                    for (int y = 0; y < s; y++)
                    {
                        bool edge = x < b || y < b || x >= s - b || y >= s - b;
                        tex.SetPixel(x, y, edge ? Color.white : new Color(1, 1, 1, 0));
                    }
                tex.Apply();
                frameSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b + 2, b + 2, b + 2, b + 2));
                return frameSprite;
            }
        }

        int Count(BuildingType t) => sim == null ? 0 : sim.CountOf(t);

        bool Built(BuildingType t)
        {
            if (sim == null) return false;
            foreach (var b in sim.Buildings) if (b.Def.type == t && b.IsConstructed) return true;
            return false;
        }

        void BuildSteps()
        {
            steps.Add(new Step
            {
                Title = "Welcome, Commander!",
                Body = "You lead 4 astronauts on Mars. Your goal: keep them alive for 30 sols (a sol is a Martian day).\n\nThis short guide shows you the basics. Time is paused while you read.",
                OnEnter = () => ui.Game.Clock.SetSpeed(0)
            });
            steps.Add(new Step
            {
                Title = "You are the commander",
                Body = "You control Commander Lena (the astronaut with red stripes). Walk with WASD or the arrow keys. Q / E turn the camera and the mouse wheel zooms.\n\nTry walking around now.",
                Done = () => ui.Game.Player != null && ui.Game.Player.DistanceWalked > 6f
            });
            steps.Add(new Step
            {
                Title = "Your supplies",
                Body = "These boxes show your oxygen, water, food, battery energy, building materials, radiation and crew health.\n\nThe small line shows how fast each one changes per sol, and how many sols are left. Move the mouse over any box to learn more.",
                Highlight = () => ui.Hud.ResourceBar
            });
            steps.Add(new Step
            {
                Title = "Step 1: Make oxygen",
                Body = "Your crew has no way to make new oxygen - the tanks run out in about 9 sols!\n\nClick the OXYGEN GENERATOR card below. Its outline appears in front of you: walk to a flat spot (green = OK, red = blocked) and press F to build it there.",
                Highlight = () => ui.BuildMenu.CardFor(BuildingType.OxygenGenerator),
                Done = () => Count(BuildingType.OxygenGenerator) > 0
            });
            steps.Add(new Step
            {
                Title = "Step 2: Build it yourself",
                Body = "Walk next to the orange construction site and stand still. You build it while time is running: press the > button (or key 1).\n\nWorking outside is called EVA - it adds a little radiation dose. >> and >>> make time faster, II pauses.",
                Highlight = () => ui.Hud.SpeedControls,
                Done = () => Built(BuildingType.OxygenGenerator)
            });
            steps.Add(new Step
            {
                Title = "Step 3: Power for the night",
                Body = "Solar panels only work in daylight. At night, everything runs on batteries.\n\nBuild a BATTERY STORAGE so your oxygen generator keeps running at night.",
                Highlight = () => ui.BuildMenu.CardFor(BuildingType.Battery),
                Done = () => Count(BuildingType.Battery) > 0
            });
            steps.Add(new Step
            {
                Title = "Step 4: Grow food",
                Body = "Your food lasts about 19 sols, but the mission is 30 sols long.\n\nBuild a GREENHOUSE now. Crops need 4 sols to grow before the first harvest. A greenhouse uses power and water - you will probably need another SOLAR ARRAY too.",
                Highlight = () => ui.BuildMenu.CardFor(BuildingType.Greenhouse),
                Done = () => Count(BuildingType.Greenhouse) > 0
            });
            steps.Add(new Step
            {
                Title = "Step 5: Look inside a building",
                Body = "Walk next to any building (for example your oxygen generator) and press F to open its information panel.",
                Done = () => ui.Game.Placement.Selected != null
            });
            steps.Add(new Step
            {
                Title = "Power priority",
                Body = "Here you can see what the building makes and uses. You can switch it off or upgrade it.\n\nWhen there is not enough electricity, buildings with LOW priority switch off first. Keep life support CRITICAL!",
                Highlight = () => ui.Inspector.Visible ? ui.Inspector.Rect : null
            });
            steps.Add(new Step
            {
                Title = "Your Mission Advisor",
                Body = "The advisor watches the colony and asks questions to help you decide. When a message turns yellow or red, read it!",
                Highlight = () => ui.Advisor.Rect
            });
            steps.Add(new Step
            {
                Title = "Get ready for emergencies",
                Body = "Dust storms, solar radiation storms and broken equipment will happen. Each choice has a cost - think like a NASA engineer.\n\nTo hide from radiation, walk to the lander door and press F. Press H or the ? above you for help. Good luck, Commander!"
            });
        }

        public void Begin(ColonySimulation simulation)
        {
            sim = simulation;
            if (!Enabled) { Stop(); return; }
            active = true;
            index = -1;
            SetVisible(true);
            Advance();
        }

        public void Stop()
        {
            active = false;
            SetVisible(false);
            frame.gameObject.SetActive(false);
        }

        void Advance()
        {
            index++;
            if (index >= steps.Count) { Stop(); return; }
            var s = steps[index];
            stepStart = Time.unscaledTime;
            counter.Set(L.F("TUTORIAL  {0} / {1}", index + 1, steps.Count));
            title.Set(L.T(s.Title));
            body.Set(L.T(s.Body));
            next.gameObject.SetActive(s.Done == null);
            UIFactory.ButtonText(next).Set(L.T(index == steps.Count - 1 ? "START PLAYING" : "NEXT"));
            s.OnEnter?.Invoke();
            Rect.SetAsLastSibling();
            frame.SetAsLastSibling();
        }

        /// <summary>Called every frame by UIManager.</summary>
        public void Update(bool gameplayVisible)
        {
            if (!active)
            {
                bool flashing = flashTarget != null && Time.unscaledTime < flashUntil && gameplayVisible;
                if (flashing) PlaceFrame(flashTarget); else frame.gameObject.SetActive(false);
                return;
            }
            bool show = gameplayVisible;
            if (Rect.gameObject.activeSelf != show) Rect.gameObject.SetActive(show);
            if (!show) { frame.gameObject.SetActive(false); return; }

            var s = steps[index];
            if (s.Done != null && Time.unscaledTime - stepStart > 0.3f && s.Done())
            {
                AudioFeedback.Play(AudioCue.Complete);
                Advance();
                if (!active) return;
                s = steps[index];
            }

            var target = s.Highlight?.Invoke();
            if (flashTarget != null && Time.unscaledTime < flashUntil) target = flashTarget;
            PlaceFrame(target);
        }

        void PlaceFrame(RectTransform target)
        {
            if (target == null || !target.gameObject.activeInHierarchy) { frame.gameObject.SetActive(false); return; }
            frame.gameObject.SetActive(true);
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var root = ui.Root;
            Vector3 a = root.InverseTransformPoint(corners[0]), b = root.InverseTransformPoint(corners[2]);
            frame.anchoredPosition = (a + b) * 0.5f;
            float pulse = 10f + Mathf.Sin(Time.unscaledTime * 5f) * 4f;
            frame.sizeDelta = new Vector2(Mathf.Abs(b.x - a.x) + pulse * 2, Mathf.Abs(b.y - a.y) + pulse * 2);
            var img = frame.GetComponent<Image>();
            img.color = new Color(0.35f, 0.9f, 1f, 0.65f + Mathf.Sin(Time.unscaledTime * 5f) * 0.35f);
        }
    }
}
