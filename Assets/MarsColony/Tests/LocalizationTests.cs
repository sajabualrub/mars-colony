// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace MarsColony.Tests
{
    public class LocalizationTests
    {
        [TearDown]
        public void TearDown() => L.SetForTests(Language.English);

        [Test]
        public void Shape_JoinsLettersIntoPresentationForms()
        {
            string shaped = ArabicShaper.Shape("سلام"); // salam
            Assert.IsTrue(shaped.All(c => c >= 'ﹰ' && c <= '﻿'), "All letters should be presentation forms");
            Assert.AreEqual('ﺳ', shaped[0], "Seen at word start uses its initial form");
        }

        [Test]
        public void Shape_UsesLamAlefLigature()
        {
            Assert.AreEqual("ﻻ", ArabicShaper.Shape("لا"));
        }

        [Test]
        public void Reorder_KeepsNumbersReadableInsideArabic()
        {
            string visual = ArabicShaper.ReorderLine(ArabicShaper.Shape("سول 12.5"));
            StringAssert.StartsWith("12.5", visual, "Numbers stay left-to-right and move to the visual left");
        }

        [Test]
        public void Reorder_KeepsRichTagsPaired()
        {
            string visual = ArabicShaper.ReorderLine("<b>" + ArabicShaper.Shape("نهار") + "</b> 5");
            int open = visual.IndexOf("<b>"), close = visual.IndexOf("</b>");
            Assert.GreaterOrEqual(open, 0);
            Assert.Greater(close, open, "Opening tag must still come before the closing tag");
        }

        [Test]
        public void Reorder_TagSpanningTwoLtrRunsStaysValid()
        {
            // Arabic title ending in English units, followed by a coloured English progress value.
            string line = ArabicShaper.Shape("أبق 50 mSv  <color=#9AA0AA>1.6 / 50 mSv</color>");
            string visual = ArabicShaper.ReorderLine(line);
            int opens = Regex.Matches(visual, "<color").Count, closes = Regex.Matches(visual, "</color>").Count;
            Assert.AreEqual(opens, closes, visual);
            Assert.Less(visual.IndexOf("<color"), visual.IndexOf("</color>"), visual);
        }

        [Test]
        public void Table_TranslationsKeepPlaceholders()
        {
            var ph = new Regex(@"\{\d+(:[^}]*)?\}");
            foreach (var kv in ArabicStrings.Table)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(kv.Value), "Empty translation for: " + kv.Key);
                var a = ph.Matches(kv.Key).Cast<Match>().Select(m => m.Value).OrderBy(x => x).ToArray();
                var b = ph.Matches(kv.Value).Cast<Match>().Select(m => m.Value).OrderBy(x => x).ToArray();
                CollectionAssert.AreEqual(a, b, "Placeholder mismatch for: " + kv.Key);
            }
        }

        [Test]
        public void Arabic_FormatsAndFallsBack()
        {
            L.SetForTests(Language.Arabic);
            Assert.IsTrue(ArabicShaper.HasArabic(L.F("SOL {0} / {1}", 3, 30)));
            StringAssert.Contains("30", L.F("SOL {0} / {1}", 3, 30));
            Assert.AreEqual("untranslated key xyz", L.T("untranslated key xyz"), "Missing keys fall back to English");
            L.SetForTests(Language.English);
            Assert.AreEqual("SOL 3 / 30", L.F("SOL {0} / {1}", 3, 30));
        }

        [Test]
        public void Simulation_RunsInArabic()
        {
            L.SetForTests(Language.Arabic);
            var db = DefaultContent.CreateDatabase(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Data/donki_sep_2024"));
            var sim = new ColonySimulation(db, 77);
            sim.Initialize();
            sim.RunHours(24 * 30, e => 0);
            var report = sim.Debrief.BuildReport();
            Assert.IsTrue(ArabicShaper.HasArabic(report.Headline), report.Headline);
            Assert.IsTrue(sim.Advisor.Messages.Count == 0 || ArabicShaper.HasArabic(sim.Advisor.Messages[0].Title));
        }
    }
}
