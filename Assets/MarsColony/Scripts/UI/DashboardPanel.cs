// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsColony
{
    /// <summary>
    /// Mission dashboard (Tab): key numbers plus a line chart of oxygen, water, food, energy
    /// (percent of storage) and the crew survival chance over the whole mission so far.
    /// The chart is drawn into a small Texture2D, so no extra packages are needed.
    /// </summary>
    public class DashboardPanel : UIPanel
    {
        const int W = 640, H = 230;
        static readonly Color ColO2 = new Color(0.35f, 0.85f, 1f);
        static readonly Color ColWater = new Color(0.3f, 0.5f, 1f);
        static readonly Color ColFood = new Color(0.45f, 0.95f, 0.4f);
        static readonly Color ColEnergy = new Color(1f, 0.82f, 0.25f);
        static readonly Color ColSurvival = new Color(1f, 0.45f, 0.2f);

        readonly Text sol, survival, efficiency, phase, dose, crisis, axis;
        readonly Texture2D tex;
        readonly Color32[] pixels = new Color32[W * H];
        readonly List<float> series = new List<float>();
        float nextRefresh;
        int speedBefore = 1;

        public DashboardPanel(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Panel(ui.Root, "Dashboard", new Color(0.03f, 0.045f, 0.065f, 0.97f));
            UIFactory.Anchor(Rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(720, 10));
            UIFactory.Vertical(Rect, 8, 22, true);
            var outline = Rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.48f, 0.18f, 0.9f);
            outline.effectDistance = new Vector2(2, -2);

            UIFactory.Layout(UIFactory.Label(Rect, "MISSION DASHBOARD", 26, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold), 34);

            var tiles = UIFactory.Rect(Rect, "Tiles");
            UIFactory.Horizontal(tiles, 8);
            UIFactory.Layout(tiles, 64, 64);
            sol = Tile(tiles, "MISSION DAY");
            survival = Tile(tiles, "SURVIVAL CHANCE");
            efficiency = Tile(tiles, "EFFICIENCY");
            dose = Tile(tiles, "RADIATION DOSE");

            phase = UIFactory.Label(Rect, "", 17, UIColors.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(phase, 24);
            crisis = UIFactory.Label(Rect, "", 15, UIColors.TextDim, TextAnchor.UpperLeft);

            UIFactory.Layout(UIFactory.Label(Rect, "COLONY HISTORY (percent of storage, every Mars hour)", 14, UIColors.TextDim, TextAnchor.MiddleLeft, FontStyle.Bold), 20);
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var chartGo = new GameObject("Chart", typeof(RectTransform), typeof(RawImage));
            chartGo.transform.SetParent(Rect, false);
            chartGo.GetComponent<RawImage>().texture = tex;
            UIFactory.Layout(chartGo.GetComponent<RectTransform>(), H, H, W);
            axis = UIFactory.Label(Rect, "", 13, UIColors.TextDim, TextAnchor.MiddleLeft);
            UIFactory.Layout(axis, 18);

            var legend = UIFactory.Rect(Rect, "Legend");
            UIFactory.Horizontal(legend, 14);
            UIFactory.Layout(legend, 22, 22);
            Legend(legend, "Oxygen", ColO2);
            Legend(legend, "Water", ColWater);
            Legend(legend, "Food", ColFood);
            Legend(legend, "Energy", ColEnergy);
            Legend(legend, "Survival chance", ColSurvival);

            var row = UIFactory.Rect(Rect, "Buttons");
            UIFactory.Horizontal(row, 12);
            UIFactory.Layout(row, 46, 46);
            UIFactory.Button(row, "CLOSE (TAB)", Close, 18, UIColors.Accent);
            SetVisible(false);
        }

        static Text Tile(RectTransform parent, string title)
        {
            var t = UIFactory.Panel(parent, "Tile", UIColors.PanelLight);
            UIFactory.Vertical(t, 0, 6);
            UIFactory.Layout(t, 64, 64, -1, 1);
            UIFactory.Layout(UIFactory.Label(t, title, 12, UIColors.TextDim, TextAnchor.MiddleCenter, FontStyle.Bold), 16);
            var v = UIFactory.Label(t, "", 22, UIColors.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Layout(v, 30);
            return v;
        }

        static void Legend(RectTransform parent, string label, Color c)
        {
            var t = UIFactory.Label(parent, "", 14, c, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.Set("■ " + L.T(label));
        }

        public void Toggle()
        {
            if (Visible) { Close(); return; }
            var sim = ui.Game.Simulation;
            if (sim == null) return;
            speedBefore = ui.Game.Clock.SpeedIndex;
            ui.Game.Clock.SetSpeed(0);
            SetVisible(true);
            Rect.SetAsLastSibling();
            nextRefresh = 0f;
            Refresh();
            AudioFeedback.Play(AudioCue.Click);
        }

        public void Close()
        {
            if (!Visible) return;
            SetVisible(false);
            if (ui.Game.Flow.State == MissionState.Playing) ui.Game.Clock.SetSpeed(Mathf.Max(1, speedBefore));
        }

        public void Refresh()
        {
            var sim = ui.Game.Simulation;
            if (!Visible || sim == null || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.5f;
            var cfg = sim.Config;

            sol.Set(L.F("{0} / {1}", sim.Sol, cfg.missionSols));
            float chance = sim.Score.SurvivalChance;
            survival.Set(chance.ToString("0") + "%");
            survival.color = chance >= 70f ? UIColors.Good : chance >= 40f ? UIColors.Warn : UIColors.Bad;
            int eff = sim.Score.Efficiency();
            efficiency.Set(eff + " / 100");
            efficiency.color = eff >= 70 ? UIColors.Good : eff >= 40 ? UIColors.Warn : UIColors.Bad;
            float d = sim.Radiation.CumulativeDoseMsv;
            dose.Set(d.ToString("0.0") + " mSv");
            dose.color = d < cfg.doseGoalMsv ? UIColors.Good : d < cfg.missionDoseLimitMsv * 0.8f ? UIColors.Warn : UIColors.Bad;

            phase.Set(MissionScore.PhaseName(sim.Score.Phase) + "   " + (string.IsNullOrEmpty(sim.Score.WeakestPoint)
                ? L.T("Everything is under control.")
                : L.F("Biggest risk now: {0}", sim.Score.WeakestPoint)));
            var notes = new List<string>();
            if (sim.Events.LeakActive) notes.Add("<color=#FF5240>" + L.T("Oxygen leak!") + "</color>");
            if (sim.Events.CommsDown) notes.Add("<color=#FFC733>" + L.T("NO SIGNAL FROM EARTH") + "</color>");
            notes.Add(L.F("Lowest survival chance so far: {0}%", sim.Score.MinSurvivalChance.ToString("0")));
            crisis.Set(string.Join("    ", notes));

            DrawChart(sim);
            int hours = sim.Resources.HourlyHistory.Count;
            axis.Set(L.F("Sol 1  ->  Sol {0}   ({1} Mars hours recorded)", sim.Sol, hours));
        }

        void DrawChart(ColonySimulation sim)
        {
            var bg = new Color32(12, 16, 24, 255);
            var grid = new Color32(40, 48, 62, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;
            for (int g = 1; g < 4; g++) { int y = g * H / 4; for (int x = 0; x < W; x++) pixels[y * W + x] = grid; }

            var hist = sim.Resources.HourlyHistory;
            Plot(hist, ResourceType.Energy, sim, ColEnergy);
            Plot(hist, ResourceType.Food, sim, ColFood);
            Plot(hist, ResourceType.Water, sim, ColWater);
            Plot(hist, ResourceType.Oxygen, sim, ColO2);
            series.Clear();
            foreach (var v in sim.Score.History) series.Add(v / 100f);
            PlotSeries(series, ColSurvival, 2);

            tex.SetPixels32(pixels);
            tex.Apply(false);
        }

        void Plot(List<float[]> hist, ResourceType t, ColonySimulation sim, Color c)
        {
            series.Clear();
            float cap = Mathf.Max(1f, sim.Resources.Capacity(t));
            foreach (var h in hist) series.Add(Mathf.Clamp01(h[(int)t] / cap));
            PlotSeries(series, c, 1);
        }

        void PlotSeries(List<float> s, Color c, int thick)
        {
            if (s.Count < 2) return;
            Color32 col = c;
            int px = -1, py = -1;
            for (int x = 0; x < W; x++)
            {
                float f = x / (float)(W - 1) * (s.Count - 1);
                int i0 = Mathf.FloorToInt(f), i1 = Mathf.Min(s.Count - 1, i0 + 1);
                float v = Mathf.Lerp(s[i0], s[i1], f - i0);
                int y = Mathf.Clamp(Mathf.RoundToInt(v * (H - 5)) + 2, 0, H - 1);
                if (px >= 0)
                {
                    int lo = Mathf.Min(py, y), hi = Mathf.Max(py, y);
                    for (int yy = lo; yy <= hi; yy++) Dot(x, yy, col, thick);
                }
                else Dot(x, y, col, thick);
                px = x; py = y;
            }
        }

        void Dot(int x, int y, Color32 c, int r)
        {
            for (int dy = -r + 1; dy < r; dy++)
                for (int dx = -r + 1; dx < r; dx++)
                {
                    int xx = x + dx, yy = y + dy;
                    if (xx >= 0 && xx < W && yy >= 0 && yy < H) pixels[yy * W + xx] = c;
                }
        }
    }
}
