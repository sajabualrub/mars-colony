// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using System.Text;

namespace MarsColony
{
    /// <summary>
    /// Converts logical-order Arabic into joined presentation forms and reorders a single line
    /// for a left-to-right text renderer (Unity's legacy Text). Latin words and numbers keep
    /// their internal order; Unity rich-text tags are preserved and re-paired.
    /// </summary>
    public static class ArabicShaper
    {
        // [isolated, final, initial, medial]; 0 = form does not exist (right-joining letters).
        static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
        {
            { 'ء', new[] { 'ﺀ', '\0', '\0', '\0' } },
            { 'آ', new[] { 'ﺁ', 'ﺂ', '\0', '\0' } },
            { 'أ', new[] { 'ﺃ', 'ﺄ', '\0', '\0' } },
            { 'ؤ', new[] { 'ﺅ', 'ﺆ', '\0', '\0' } },
            { 'إ', new[] { 'ﺇ', 'ﺈ', '\0', '\0' } },
            { 'ئ', new[] { 'ﺉ', 'ﺊ', 'ﺋ', 'ﺌ' } },
            { 'ا', new[] { 'ﺍ', 'ﺎ', '\0', '\0' } },
            { 'ب', new[] { 'ﺏ', 'ﺐ', 'ﺑ', 'ﺒ' } },
            { 'ة', new[] { 'ﺓ', 'ﺔ', '\0', '\0' } },
            { 'ت', new[] { 'ﺕ', 'ﺖ', 'ﺗ', 'ﺘ' } },
            { 'ث', new[] { 'ﺙ', 'ﺚ', 'ﺛ', 'ﺜ' } },
            { 'ج', new[] { 'ﺝ', 'ﺞ', 'ﺟ', 'ﺠ' } },
            { 'ح', new[] { 'ﺡ', 'ﺢ', 'ﺣ', 'ﺤ' } },
            { 'خ', new[] { 'ﺥ', 'ﺦ', 'ﺧ', 'ﺨ' } },
            { 'د', new[] { 'ﺩ', 'ﺪ', '\0', '\0' } },
            { 'ذ', new[] { 'ﺫ', 'ﺬ', '\0', '\0' } },
            { 'ر', new[] { 'ﺭ', 'ﺮ', '\0', '\0' } },
            { 'ز', new[] { 'ﺯ', 'ﺰ', '\0', '\0' } },
            { 'س', new[] { 'ﺱ', 'ﺲ', 'ﺳ', 'ﺴ' } },
            { 'ش', new[] { 'ﺵ', 'ﺶ', 'ﺷ', 'ﺸ' } },
            { 'ص', new[] { 'ﺹ', 'ﺺ', 'ﺻ', 'ﺼ' } },
            { 'ض', new[] { 'ﺽ', 'ﺾ', 'ﺿ', 'ﻀ' } },
            { 'ط', new[] { 'ﻁ', 'ﻂ', 'ﻃ', 'ﻄ' } },
            { 'ظ', new[] { 'ﻅ', 'ﻆ', 'ﻇ', 'ﻈ' } },
            { 'ع', new[] { 'ﻉ', 'ﻊ', 'ﻋ', 'ﻌ' } },
            { 'غ', new[] { 'ﻍ', 'ﻎ', 'ﻏ', 'ﻐ' } },
            { 'ف', new[] { 'ﻑ', 'ﻒ', 'ﻓ', 'ﻔ' } },
            { 'ق', new[] { 'ﻕ', 'ﻖ', 'ﻗ', 'ﻘ' } },
            { 'ك', new[] { 'ﻙ', 'ﻚ', 'ﻛ', 'ﻜ' } },
            { 'ل', new[] { 'ﻝ', 'ﻞ', 'ﻟ', 'ﻠ' } },
            { 'م', new[] { 'ﻡ', 'ﻢ', 'ﻣ', 'ﻤ' } },
            { 'ن', new[] { 'ﻥ', 'ﻦ', 'ﻧ', 'ﻨ' } },
            { 'ه', new[] { 'ﻩ', 'ﻪ', 'ﻫ', 'ﻬ' } },
            { 'و', new[] { 'ﻭ', 'ﻮ', '\0', '\0' } },
            { 'ى', new[] { 'ﻯ', 'ﻰ', '\0', '\0' } },
            { 'ي', new[] { 'ﻱ', 'ﻲ', 'ﻳ', 'ﻴ' } },
        };

        public static bool IsArabicChar(char c) =>
            (c >= '؀' && c <= 'ۿ') || (c >= 'ﭐ' && c <= '﷿') || (c >= 'ﹰ' && c <= '﻿');

        public static bool HasArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (IsArabicChar(c)) return true;
            return false;
        }

        static bool IsDiacritic(char c) => (c >= 'ً' && c <= 'ٟ') || c == 'ٰ';
        static bool JoinsBoth(char c) => c == 'ـ' || (Forms.TryGetValue(c, out var f) && f[2] != '\0');
        static bool Joins(char c) => c == 'ـ' || Forms.ContainsKey(c) && c != 'ء';

        /// <summary>Contextual shaping in logical order (no reordering).</summary>
        public static string Shape(string s)
        {
            if (!HasArabic(s)) return s;
            var src = new List<char>(s.Length);
            foreach (char c in s) if (!IsDiacritic(c)) src.Add(c);
            var sb = new StringBuilder(src.Count);
            for (int i = 0; i < src.Count; i++)
            {
                char c = src[i];
                if (!Forms.TryGetValue(c, out var forms)) { sb.Append(c); continue; }
                bool prev = i > 0 && JoinsBoth(src[i - 1]);
                char next = i + 1 < src.Count ? src[i + 1] : '\0';

                // Lam-alef ligatures.
                if (c == 'ل' && (next == 'ا' || next == 'آ' || next == 'أ' || next == 'إ'))
                {
                    char iso = next == 'آ' ? 'ﻵ' : next == 'أ' ? 'ﻷ' : next == 'إ' ? 'ﻹ' : 'ﻻ';
                    sb.Append(prev ? (char)(iso + 1) : iso);
                    i++;
                    continue;
                }

                bool nextJoin = next != '\0' && Joins(next);
                bool dual = forms[2] != '\0';
                char outc;
                if (dual)
                {
                    if (prev && nextJoin) outc = forms[3];
                    else if (prev) outc = forms[1];
                    else if (nextJoin) outc = forms[2];
                    else outc = forms[0];
                }
                else outc = prev && forms[1] != '\0' ? forms[1] : forms[0];
                sb.Append(outc);
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ bidi (one line)

        struct Tok { public bool IsTag; public string Text; public int Cls; } // Cls: 0 neutral, 1 LTR, 2 RTL

        static int Classify(char c)
        {
            if (IsArabicChar(c)) return 2;
            if (char.IsLetterOrDigit(c)) return 1;
            return 0;
        }

        static char Mirror(char c) => c switch
        {
            '(' => ')', ')' => '(', '[' => ']', ']' => '[', '{' => '}', '}' => '{', '<' => '>', '>' => '<', '«' => '»', '»' => '«',
            _ => c
        };

        static List<Tok> Tokenize(string line)
        {
            var toks = new List<Tok>();
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '<')
                {
                    int end = line.IndexOf('>', i);
                    if (end > i)
                    {
                        string tag = line.Substring(i, end - i + 1);
                        if (IsRichTag(tag)) { toks.Add(new Tok { IsTag = true, Text = tag }); i = end; continue; }
                    }
                }
                toks.Add(new Tok { Text = c.ToString(), Cls = Classify(c) });
            }
            return toks;
        }

        public static bool IsRichTag(string t)
        {
            string body = t.Trim('<', '>', '/').ToLowerInvariant();
            return body == "b" || body == "i" || body.StartsWith("color") || body.StartsWith("size") || body == "color";
        }

        static string TagName(string t) { string b = t.Trim('<', '>', '/'); int eq = b.IndexOf('='); return (eq >= 0 ? b.Substring(0, eq) : b).ToLowerInvariant(); }
        static bool IsClosing(string t) => t.StartsWith("</");

        /// <summary>Reorders one shaped line (logical order) into visual left-to-right order.</summary>
        public static string ReorderLine(string line)
        {
            if (!HasArabic(line)) return line;
            var toks = Tokenize(line);

            // Resolve neutrals: LTR only if surrounded by LTR on both sides, else RTL (base direction).
            for (int i = 0; i < toks.Count; i++)
            {
                if (toks[i].IsTag || toks[i].Cls != 0) continue;
                int l = -1, r = -1;
                for (int j = i - 1; j >= 0; j--) if (!toks[j].IsTag && toks[j].Cls != 0) { l = toks[j].Cls; break; }
                for (int j = i + 1; j < toks.Count; j++) if (!toks[j].IsTag && toks[j].Cls != 0) { r = toks[j].Cls; break; }
                var t = toks[i];
                t.Cls = (l == 1 && r == 1) ? 1 : 2;
                toks[i] = t;
            }

            // Pair tags in logical order.
            var pair = new Dictionary<int, int>();
            var stack = new List<int>();
            for (int i = 0; i < toks.Count; i++)
            {
                if (!toks[i].IsTag) continue;
                if (!IsClosing(toks[i].Text)) stack.Add(i);
                else
                {
                    for (int s = stack.Count - 1; s >= 0; s--)
                        if (TagName(toks[stack[s]].Text) == TagName(toks[i].Text))
                        {
                            pair[i] = stack[s]; pair[stack[s]] = i; stack.RemoveAt(s); break;
                        }
                }
            }

            // Group into units: LTR runs stay together; everything else is a single unit.
            var units = new List<List<int>>();
            for (int i = 0; i < toks.Count; i++)
            {
                if (!toks[i].IsTag && toks[i].Cls == 1)
                {
                    var run = new List<int> { i };
                    int j = i + 1;
                    while (j < toks.Count)
                    {
                        if (!toks[j].IsTag && toks[j].Cls == 1) { run.Add(j); j++; continue; }
                        // Allow tags inside the run only if more LTR follows.
                        if (toks[j].IsTag)
                        {
                            int k = j; while (k < toks.Count && toks[k].IsTag) k++;
                            if (k < toks.Count && toks[k].Cls == 1) { for (int m = j; m < k; m++) run.Add(m); j = k; continue; }
                        }
                        break;
                    }
                    units.Add(run);
                    i = j - 1;
                }
                else units.Add(new List<int> { i });
            }
            units.Reverse();

            // A tag inside an LTR run whose partner lies outside the run would break after reordering.
            // Close/reopen it at the run boundary instead, and drop the partner tag outside the run.
            var consumed = new HashSet<int>();
            var runPrefix = new Dictionary<List<int>, string>();
            var runSuffix = new Dictionary<List<int>, string>();
            foreach (var u in units)
            {
                if (u.Count <= 1) continue;
                var members = new HashSet<int>(u);
                var pre = new StringBuilder();
                var suf = new StringBuilder();
                foreach (int idx in u)
                {
                    if (!toks[idx].IsTag || !pair.TryGetValue(idx, out int other) || members.Contains(other)) continue;
                    consumed.Add(other);
                    if (IsClosing(toks[idx].Text)) pre.Append(toks[other].Text);       // opened before the run
                    else suf.Insert(0, "</" + TagName(toks[idx].Text) + ">");          // closed after the run
                }
                runPrefix[u] = pre.ToString();
                runSuffix[u] = suf.ToString();
            }

            var sb = new StringBuilder(line.Length + 16);
            foreach (var u in units)
            {
                if (u.Count > 1 || (!toks[u[0]].IsTag && toks[u[0]].Cls == 1))
                {
                    if (runPrefix.TryGetValue(u, out var p)) sb.Append(p);
                    foreach (int idx in u) sb.Append(toks[idx].Text);
                    if (runSuffix.TryGetValue(u, out var q)) sb.Append(q);
                    continue;
                }
                var t = toks[u[0]];
                if (t.IsTag)
                {
                    if (consumed.Contains(u[0])) continue;
                    if (!pair.TryGetValue(u[0], out int other)) continue; // drop unpaired tags
                    // Reversed: an opening tag now ends the span and vice versa.
                    sb.Append(IsClosing(t.Text) ? toks[other].Text : "</" + TagName(t.Text) + ">");
                }
                else sb.Append(Mirror(t.Text[0]));
            }
            return sb.ToString();
        }
    }
}
