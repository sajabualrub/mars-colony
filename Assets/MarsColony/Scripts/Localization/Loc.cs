// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using UnityEngine;

namespace MarsColony
{
    public enum Language { English = 0, Arabic = 1 }

    /// <summary>
    /// Minimal localization. English source strings are the keys; ArabicStrings maps them to Arabic.
    /// Missing translations fall back to English, so the game never shows an empty string.
    /// </summary>
    public static class L
    {
        const string PrefKey = "MarsColony.Language";
        static bool loaded;
        static Language current;

        public static event Action Changed;

        public static Language Current
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    try { current = (Language)PlayerPrefs.GetInt(PrefKey, (int)Language.English); }
                    catch { current = Language.English; }
                }
                return current;
            }
        }

        public static bool IsArabic => Current == Language.Arabic;

        public static void Set(Language lang)
        {
            loaded = true;
            current = lang;
            try { PlayerPrefs.SetInt(PrefKey, (int)lang); PlayerPrefs.Save(); } catch { }
            Changed?.Invoke();
        }

        /// <summary>For tests and tools: switch language without touching PlayerPrefs.</summary>
        public static void SetForTests(Language lang) { loaded = true; current = lang; }

        /// <summary>Translate an English source string.</summary>
        public static string T(string en)
        {
            if (string.IsNullOrEmpty(en) || !IsArabic) return en;
            return ArabicStrings.Table.TryGetValue(en, out var ar) ? ar : en;
        }

        /// <summary>Translate an English format string, then format it.</summary>
        public static string F(string enFormat, params object[] args)
        {
            try { return string.Format(T(enFormat), args); }
            catch (FormatException) { return string.Format(enFormat, args); }
        }

        /// <summary>Localized unit label.</summary>
        public static string Unit(string unit) => T(unit);
    }
}
