// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MarsColony
{
    /// <summary>Attach to any UI element to show a tooltip after a short hover.</summary>
    public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Func<string> Content;
        public void OnPointerEnter(PointerEventData e) => TooltipSystem.Show(this);
        public void OnPointerExit(PointerEventData e) => TooltipSystem.Hide(this);
        void OnDisable() => TooltipSystem.Hide(this);
    }

    /// <summary>Single shared tooltip panel that follows the mouse.</summary>
    public class TooltipSystem : MonoBehaviour
    {
        static TooltipSystem instance;
        RectTransform panel;
        Text text;
        TooltipTrigger current;
        float hoverStart;
        Canvas canvas;

        public static void Create(Transform canvasRoot)
        {
            var go = new GameObject("Tooltip", typeof(RectTransform));
            go.transform.SetParent(canvasRoot, false);
            instance = go.AddComponent<TooltipSystem>();
            instance.Build();
        }

        void Build()
        {
            canvas = GetComponentInParent<Canvas>();
            var rt = (RectTransform)transform;
            UIFactory.Stretch(rt);
            panel = UIFactory.Panel(transform, "TooltipPanel", new Color(0.04f, 0.05f, 0.07f, 0.97f));
            panel.pivot = new Vector2(0, 1);
            panel.anchorMin = panel.anchorMax = Vector2.zero;
            var v = UIFactory.Vertical(panel, 4, 12, true);
            var fit = panel.gameObject.GetComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            panel.sizeDelta = new Vector2(380, 50);
            text = UIFactory.Label(panel, "", 16, UIColors.Text, TextAnchor.UpperLeft);
            panel.GetComponent<Image>().raycastTarget = false;
            panel.gameObject.SetActive(false);
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.48f, 0.18f, 0.6f);
            outline.effectDistance = new Vector2(1, -1);
        }

        public static void Show(TooltipTrigger t)
        {
            if (instance == null || t == null) return;
            instance.current = t;
            instance.hoverStart = Time.unscaledTime;
        }

        public static void Hide(TooltipTrigger t)
        {
            if (instance == null || instance.current != t) return;
            instance.current = null;
            instance.panel.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (current == null || !current.isActiveAndEnabled) { if (panel.gameObject.activeSelf) panel.gameObject.SetActive(false); current = null; return; }
            if (Time.unscaledTime - hoverStart < 0.25f) return;
            string s = current.Content != null ? current.Content() : "";
            if (string.IsNullOrEmpty(s)) { panel.gameObject.SetActive(false); return; }
            if (!panel.gameObject.activeSelf) { panel.gameObject.SetActive(true); panel.SetAsLastSibling(); }
            text.Set(s);
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 mp = mouse.position.ReadValue();
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            Vector2 local = mp / scale + new Vector2(18, -18);
            var root = (RectTransform)transform;
            float w = panel.rect.width, h = panel.rect.height;
            if (local.x + w > root.rect.width) local.x = mp.x / scale - w - 12;
            if (local.y - h < 0) local.y = h + 4;
            panel.anchoredPosition = local;
        }
    }
}
