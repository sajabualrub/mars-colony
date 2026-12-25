// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MarsColony
{
    public static class UIColors
    {
        public static readonly Color Panel = new Color(0.055f, 0.066f, 0.086f, 0.9f);
        public static readonly Color PanelLight = new Color(0.11f, 0.125f, 0.16f, 0.95f);
        public static readonly Color PanelDeep = new Color(0.03f, 0.035f, 0.05f, 0.96f);
        public static readonly Color Accent = new Color(1f, 0.48f, 0.18f);
        public static readonly Color AccentDim = new Color(0.55f, 0.26f, 0.1f);
        public static readonly Color Cyan = new Color(0.35f, 0.85f, 1f);
        public static readonly Color Text = new Color(0.93f, 0.93f, 0.95f);
        public static readonly Color TextDim = new Color(0.65f, 0.67f, 0.72f);
        public static readonly Color Good = new Color(0.35f, 0.95f, 0.5f);
        public static readonly Color Warn = new Color(1f, 0.78f, 0.2f);
        public static readonly Color Bad = new Color(1f, 0.32f, 0.25f);
        public static readonly Color Button = new Color(0.16f, 0.18f, 0.23f, 1f);
        public static readonly Color ButtonHover = new Color(0.24f, 0.27f, 0.34f, 1f);
        public static readonly Color Overlay = new Color(0f, 0f, 0f, 0.6f);
        public static readonly Color Fact = new Color(0.12f, 0.26f, 0.42f, 0.95f);
        public static readonly Color Data = new Color(0.42f, 0.2f, 0.07f, 0.95f);

        public static Color ForSeverity(AdvisorSeverity s) => s switch
        {
            AdvisorSeverity.Critical => Bad,
            AdvisorSeverity.Warning => Warn,
            AdvisorSeverity.Tip => Cyan,
            _ => Good
        };

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }

    /// <summary>Builds uGUI elements from code (no prefabs), giving the UI a consistent style.</summary>
    public static class UIFactory
    {
        static Font font;
        static bool fontIsArabic;
        static Sprite rounded;

        /// <summary>
        /// English uses Unity's built-in font. Arabic needs a font with Arabic presentation forms,
        /// so an OS font (Arial / Tahoma / Segoe UI, all present on Windows) is used instead.
        /// </summary>
        public static Font Font
        {
            get
            {
                if (font != null && fontIsArabic == L.IsArabic) return font;
                font = null;
                fontIsArabic = L.IsArabic;
                if (L.IsArabic)
                {
                    try { font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Tahoma", "Segoe UI" }, 18); }
                    catch { font = null; }
                }
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        /// <summary>Procedural rounded-rectangle sprite with 9-slice borders.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int s = 32, r = 8;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { name = "UIRounded", wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < s; x++)
                    for (int y = 0; y < s; y++)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(r - x - 0.5f, x + 0.5f - (s - r)));
                        float dy = Mathf.Max(0, Mathf.Max(r - y - 0.5f, y + 0.5f - (s - r)));
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(r - d + 0.5f);
                        tex.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                tex.Apply();
                rounded = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                return rounded;
            }
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Panel(Transform parent, string name, Color color, bool roundedCorners = true)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (roundedCorners) { img.sprite = Rounded; img.type = UnityEngine.UI.Image.Type.Sliced; }
            return rt;
        }

        public static Image Image(Transform parent, string name, Color color, bool roundedCorners = false)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (roundedCorners) { img.sprite = Rounded; img.type = UnityEngine.UI.Image.Type.Sliced; }
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string text, int size = 18, Color? color = null, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(parent, "Text");
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.color = color ?? UIColors.Text;
            t.alignment = anchor;
            t.fontStyle = style;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.text = "";
            t.Set(L.T(text));
            return t;
        }

        public static Button Button(Transform parent, string label, UnityAction onClick, int fontSize = 18, Color? color = null)
        {
            var rt = Panel(parent, "Button: " + label, color ?? UIColors.Button);
            var btn = rt.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.35f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.colorMultiplier = 1.4f;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);
            btn.onClick.AddListener(() => AudioFeedback.Play(AudioCue.Click));
            var t = Label(rt, label, fontSize, UIColors.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform, 8, 4, 8, 4);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = fontSize + 18;
            le.preferredHeight = fontSize + 22;
            return btn;
        }

        public static Text ButtonText(Button b) => b.GetComponentInChildren<Text>();

        public static void Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static VerticalLayoutGroup Vertical(RectTransform rt, float spacing = 6, int padding = 10, bool fitHeight = false)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            if (fitHeight)
            {
                var f = rt.gameObject.AddComponent<ContentSizeFitter>();
                f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            return v;
        }

        public static HorizontalLayoutGroup Horizontal(RectTransform rt, float spacing = 6, int padding = 0)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(padding, padding, padding, padding);
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            return h;
        }

        public static LayoutElement Layout(Component c, float minHeight = -1, float preferredHeight = -1, float preferredWidth = -1, float flexibleWidth = -1)
        {
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (minHeight >= 0) le.minHeight = minHeight;
            if (preferredHeight >= 0) le.preferredHeight = preferredHeight;
            if (preferredWidth >= 0) le.preferredWidth = preferredWidth;
            if (flexibleWidth >= 0) le.flexibleWidth = flexibleWidth;
            return le;
        }

        /// <summary>Scroll view with a vertical layout content. Returns the content transform.</summary>
        public static RectTransform ScrollView(Transform parent, string name, out ScrollRect scroll)
        {
            var root = Rect(parent, name);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.01f);
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30f;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Rect(root, "Viewport");
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            Vertical(content, 8, 4, true);
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        public static Image Bar(Transform parent, Color color, out Image fill, float height = 6)
        {
            var bg = Image(parent, "Bar", new Color(1, 1, 1, 0.1f), true);
            Layout(bg, height, height);
            fill = Image(bg.transform, "Fill", color, true);
            fill.type = UnityEngine.UI.Image.Type.Sliced;
            var frt = fill.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(1, 1);
            frt.offsetMin = frt.offsetMax = Vector2.zero;
            return bg;
        }

        public static void SetFill(Image fill, float t)
        {
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(t), 1);
        }

        public static TooltipTrigger Tooltip(Component target, Func<string> content)
        {
            var g = target.GetComponent<Graphic>();
            if (g != null) g.raycastTarget = true;
            if (!target.TryGetComponent<TooltipTrigger>(out var tt)) tt = target.gameObject.AddComponent<TooltipTrigger>();
            tt.Content = content;
            return tt;
        }

        static Texture2D fade;
        static Texture2D HorizontalFade
        {
            get
            {
                if (fade != null) return fade;
                fade = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Fade" };
                for (int x = 0; x < 256; x++) { float a = 1f - x / 255f; fade.SetPixel(x, 0, new Color(1, 1, 1, a * a * (3f - 2f * a))); }
                fade.Apply();
                return fade;
            }
        }

        public const string MenuPhoto = "NASA/MenuBackground_PIA24921";
        public const string MenuPhotoCredit = "Real photo: Jezero Crater delta, NASA Perseverance rover (Mastcam-Z). Credit: NASA/JPL-Caltech/ASU/MSSS, PIA24921";
        public const string BriefingPhoto = "NASA/BriefingBackground_PIA24264";
        public const string BriefingPhotoCredit = "Real photo: Jezero Crater, NASA Perseverance rover (Mastcam-Z). Credit: NASA/JPL-Caltech/MSSS/ASU, PIA24264";

        /// <summary>Full-screen real NASA photo (cover-fit) with a darkening overlay and a credit line.</summary>
        public static RectTransform PhotoBackground(Transform parent, string resource, string credit, float darken = 0.35f, bool leftGradient = false)
        {
            var root = Rect(parent, "PhotoBackground");
            Stretch(root);
            var mask = root.gameObject.AddComponent<RectMask2D>();
            var tex = Resources.Load<Texture2D>(resource);
            var raw = Rect(root, "Photo").gameObject.AddComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = true;
            var fitter = raw.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = tex != null ? (float)tex.width / tex.height : 16f / 9f;
            var shade = Image(root, "Shade", new Color(0.02f, 0.015f, 0.01f, darken));
            Stretch(shade.rectTransform);
            if (leftGradient)
            {
                var g = Rect(root, "LeftShade").gameObject.AddComponent<RawImage>();
                g.texture = HorizontalFade;
                g.color = new Color(0.01f, 0.01f, 0.015f, 0.75f);
                g.raycastTarget = false;
                g.rectTransform.anchorMin = Vector2.zero; g.rectTransform.anchorMax = new Vector2(0.6f, 1f);
                g.rectTransform.offsetMin = g.rectTransform.offsetMax = Vector2.zero;
            }
            var c = Label(root, credit, 13, new Color(1, 1, 1, 0.7f), TextAnchor.LowerLeft);
            c.rectTransform.anchorMin = c.rectTransform.anchorMax = Vector2.zero;
            c.rectTransform.pivot = Vector2.zero;
            c.rectTransform.anchoredPosition = new Vector2(16, 10);
            c.rectTransform.sizeDelta = new Vector2(1100, 22);
            return root;
        }

        public static string Signed(float v, string fmt = "0.0") => (v >= 0 ? "+" : "") + v.ToString(fmt);
    }

    /// <summary>Tracks whether the mouse is over interactive UI, so world clicks are ignored.</summary>
    public static class UIInput
    {
        public static bool PointerOverUI
        {
            get
            {
                var es = EventSystem.current;
                return es != null && es.IsPointerOverGameObject();
            }
        }
    }
}
