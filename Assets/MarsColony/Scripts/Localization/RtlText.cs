// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace MarsColony
{
    /// <summary>
    /// Displays Arabic correctly in a legacy uGUI Text: shapes letters, wraps lines to the rect
    /// width in logical order, then reorders each line right-to-left. Re-wraps when resized.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class RtlText : MonoBehaviour
    {
        Text text;
        string logical;
        float lastWidth = -1f;

        public void Set(string value)
        {
            if (text == null) text = GetComponent<Text>();
            if (value == logical && Mathf.Approximately(lastWidth, Width)) return;
            logical = value;
            Refresh();
        }

        float Width => text != null ? ((RectTransform)transform).rect.width : 0f;

        void OnRectTransformDimensionsChange()
        {
            if (text == null || logical == null) return;
            if (!Mathf.Approximately(lastWidth, Width)) Refresh();
        }

        // Layout can settle after activation without a dimensions callback; re-check cheaply.
        void LateUpdate()
        {
            if (text != null && logical != null && Mathf.Abs(lastWidth - Width) > 0.5f) Refresh();
        }

        void Refresh()
        {
            lastWidth = Width;
            text.alignment = Mirror(text.alignment);
            text.text = Layout(logical, text, lastWidth);
        }

        static TextAnchor Mirror(TextAnchor a) => a switch
        {
            TextAnchor.UpperLeft => TextAnchor.UpperRight,
            TextAnchor.MiddleLeft => TextAnchor.MiddleRight,
            TextAnchor.LowerLeft => TextAnchor.LowerRight,
            _ => a
        };

        /// <summary>Shapes, wraps and reorders a (possibly multi-paragraph) string.</summary>
        public static string Layout(string s, Text t, float width)
        {
            var shaped = ArabicShaper.Shape(s);
            var outLines = new List<string>();
            foreach (var para in shaped.Split('\n'))
            {
                foreach (var line in Wrap(para, t, width * 0.97f))
                    outLines.Add(ArabicShaper.ReorderLine(line));
            }
            return string.Join("\n", outLines);
        }

        static float Advance(Font f, char c, int size, FontStyle style)
        {
            if (f.GetCharacterInfo(c, out var info, size, style)) return info.advance;
            f.RequestCharactersInTexture(c.ToString(), size, style);
            return f.GetCharacterInfo(c, out info, size, style) ? info.advance : size * 0.5f;
        }

        /// <summary>Greedy word wrap in logical order, carrying open rich-text tags across lines.</summary>
        static List<string> Wrap(string para, Text t, float width)
        {
            var lines = new List<string>();
            if (width <= 1f || t.font == null || t.horizontalOverflow == HorizontalWrapMode.Overflow) { lines.Add(para); return lines; }
            var font = t.font;
            int size = t.fontSize;
            var style = t.fontStyle;
            font.RequestCharactersInTexture(StripTags(para), size, style);

            var open = new List<string>();
            var line = new StringBuilder();
            float lineW = 0f;
            string carry = "";
            int i = 0;
            float spaceW = Advance(font, ' ', size, style);
            while (i < para.Length)
            {
                // Read one word (with its tags), stopping at a space.
                var word = new StringBuilder();
                float w = 0f;
                var wordOpen = new List<string>(open);
                while (i < para.Length && para[i] != ' ')
                {
                    if (para[i] == '<')
                    {
                        int end = para.IndexOf('>', i);
                        if (end > i)
                        {
                            string tag = para.Substring(i, end - i + 1);
                            if (ArabicShaper.IsRichTag(tag))
                            {
                                word.Append(tag);
                                if (tag.StartsWith("</")) { if (wordOpen.Count > 0) wordOpen.RemoveAt(wordOpen.Count - 1); }
                                else wordOpen.Add(tag);
                                i = end + 1;
                                continue;
                            }
                        }
                    }
                    w += Advance(font, para[i], size, style);
                    word.Append(para[i]);
                    i++;
                }
                bool hadSpace = i < para.Length && para[i] == ' ';
                if (hadSpace) i++;

                if (line.Length > 0 && lineW + w > width)
                {
                    lines.Add(line + Closers(open));
                    line.Clear();
                    line.Append(Openers(open));
                    lineW = 0f;
                }
                line.Append(word);
                lineW += w;
                open = wordOpen;
                if (hadSpace) { line.Append(' '); lineW += spaceW; }
            }
            if (line.Length > 0 || lines.Count == 0) lines.Add(line.ToString().TrimEnd(' ') + carry);
            return lines;
        }

        static string Openers(List<string> open) => string.Concat(open);

        static string Closers(List<string> open)
        {
            var sb = new StringBuilder();
            for (int k = open.Count - 1; k >= 0; k--)
            {
                string b = open[k].Trim('<', '>');
                int eq = b.IndexOf('=');
                sb.Append("</").Append(eq >= 0 ? b.Substring(0, eq) : b).Append('>');
            }
            return sb.ToString();
        }

        static string StripTags(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '<')
                {
                    int end = s.IndexOf('>', i);
                    if (end > i && ArabicShaper.IsRichTag(s.Substring(i, end - i + 1))) { i = end; continue; }
                }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }
    }

    public static class TextExtensions
    {
        /// <summary>Sets UI text, applying Arabic shaping and right-to-left layout when needed.</summary>
        public static void Set(this Text t, string value)
        {
            if (t == null) return;
            if (L.IsArabic && ArabicShaper.HasArabic(value))
            {
                if (!t.TryGetComponent<RtlText>(out var rtl)) rtl = t.gameObject.AddComponent<RtlText>();
                rtl.Set(value);
            }
            else
            {
                if (t.TryGetComponent<RtlText>(out var rtl)) Object.Destroy(rtl);
                t.text = value;
            }
        }
    }
}
