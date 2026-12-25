// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsColony
{
    /// <summary>Top bar: sol/time, resources with rates, radiation, crew health, speed controls and power summary.</summary>
    public class HudPanel : UIPanel
    {
        class Chip
        {
            public Text Value, Rate, Label;
            public Image Fill;
            public Image Bg;
        }

        ColonySimulation sim;
        readonly Text solText, timeText, delayText, powerText, statusText;
        readonly Dictionary<ResourceType, Chip> chips = new Dictionary<ResourceType, Chip>();
        readonly Chip radiation, health;
        readonly Button[] speedButtons = new Button[4];
        float nextRefresh;

        public RectTransform ResourceBar { get; }
        public RectTransform SpeedControls { get; }
        public RectTransform PowerStrip { get; }

        public HudPanel(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Rect(ui.Root, "HUD");
            UIFactory.Stretch(Rect);

            var bar = UIFactory.Panel(Rect, "TopBar", UIColors.Panel, false);
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1);
            bar.pivot = new Vector2(0.5f, 1);
            bar.sizeDelta = new Vector2(0, 86);
            bar.anchoredPosition = Vector2.zero;
            var h = UIFactory.Horizontal(bar, 8, 8);
            h.childForceExpandWidth = false;

            // Sol / time block
            var timeBlock = UIFactory.Rect(bar, "Time");
            UIFactory.Layout(timeBlock, -1, -1, 220);
            UIFactory.Vertical(timeBlock, 0, 2);
            solText = UIFactory.Label(timeBlock, "", 28, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            timeText = UIFactory.Label(timeBlock, "", 16, UIColors.Text);
            delayText = UIFactory.Label(timeBlock, "", 13, UIColors.TextDim);
            UIFactory.Tooltip(timeBlock.gameObject.AddComponent<Image>(), () =>
                L.T("<b>Sol</b> = one Martian day (about 24 h 40 min).\n\n<b>Earth signal delay</b>: radio signals travel at the speed of light but Mars is so far away that a message takes many minutes. The crew cannot wait for Mission Control in an emergency."));
            timeBlock.GetComponent<Image>().color = new Color(0, 0, 0, 0);

            var resStart = UIFactory.Rect(bar, "ResourcesGroup");
            UIFactory.Layout(resStart, -1, -1, 7 * 168 + 6 * 8, 0);
            var rh = UIFactory.Horizontal(resStart, 8, 0);
            rh.childForceExpandWidth = true;
            ResourceBar = resStart;

            var db = ui.Game.Database;
            foreach (ResourceType t in new[] { ResourceType.Oxygen, ResourceType.Water, ResourceType.Food, ResourceType.Energy, ResourceType.Materials })
            {
                var def = db.GetResource(t);
                var chip = MakeChip(resStart, def.shortLabel, def.color);
                chips[t] = chip;
                var type = t;
                UIFactory.Tooltip(chip.Bg, () => ResourceTooltip(type));
            }
            radiation = MakeChip(resStart, "RAD DOSE", UIColors.Bad);
            UIFactory.Tooltip(radiation.Bg, RadiationTooltip);
            health = MakeChip(resStart, "CREW HEALTH", UIColors.Good);
            UIFactory.Tooltip(health.Bg, () => L.T("<b>Crew health</b> (simplified)\nDrops quickly without oxygen, and more slowly without water, food, or a powered habitat. Slowly recovers when everything is OK.\n\nIf it reaches 0% the mission fails."));

            // Speed controls
            var speed = UIFactory.Rect(bar, "Speed");
            UIFactory.Layout(speed, -1, -1, 480);
            UIFactory.Horizontal(speed, 4, 14);
            SpeedControls = speed;
            string[] labels = { "II", ">", ">>", ">>>" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                speedButtons[i] = UIFactory.Button(speed, labels[i], () => ui.Game.Clock.SetSpeed(idx), 20);
                UIFactory.Tooltip(speedButtons[i], () => idx == 0 ? L.T("Pause (Space)") : L.F("Speed x{0} (key {1})", SimulationClock.Speeds[idx].ToString("0"), idx));
            }
            var help = UIFactory.Button(speed, "HELP", ui.OpenHelp, 16, new Color(0.15f, 0.55f, 0.85f));
            UIFactory.Tooltip(help, () => L.T("What should I do now? (H)"));
            var dash = UIFactory.Button(speed, "DATA", ui.ToggleDashboard, 16, new Color(0.55f, 0.28f, 0.1f));
            UIFactory.Tooltip(dash, () => L.T("Mission dashboard: charts of your resources and survival chance (Tab)"));
            var menu = UIFactory.Button(speed, "MENU", ui.TogglePauseMenu, 16);
            UIFactory.Tooltip(menu, () => L.T("Pause menu (Esc)"));
            foreach (var b in new[] { help, dash, menu }) UIFactory.ButtonText(b).horizontalOverflow = HorizontalWrapMode.Overflow;

            // Power strip under the bar
            var strip = UIFactory.Panel(Rect, "PowerStrip", new Color(0.03f, 0.035f, 0.05f, 0.8f), false);
            strip.anchorMin = new Vector2(0, 1); strip.anchorMax = new Vector2(1, 1);
            strip.pivot = new Vector2(0.5f, 1);
            strip.sizeDelta = new Vector2(0, 30);
            strip.anchoredPosition = new Vector2(0, -86);
            PowerStrip = strip;
            powerText = UIFactory.Label(strip, "", 15, UIColors.Text, TextAnchor.MiddleLeft);
            UIFactory.Stretch(powerText.rectTransform, 16, 0, 600, 0);
            statusText = UIFactory.Label(strip, "", 15, UIColors.Warn, TextAnchor.MiddleRight, FontStyle.Bold);
            UIFactory.Stretch(statusText.rectTransform, 600, 0, 16, 0);
            UIFactory.Tooltip(strip.GetComponent<Image>(), () => L.F(
                "<b>Power budget</b>\nSolar arrays make power only in daylight. Batteries store the extra for the night.\n\nWhen demand is bigger than supply, buildings with the <b>lowest priority</b> switch off first. The battery always keeps a reserve ({0} hours) for habitat life support.",
                PowerGridSystem.ReserveHours.ToString("0")));
        }

        Chip MakeChip(Transform parent, string label, Color color)
        {
            var c = new Chip();
            var rt = UIFactory.Panel(parent, "Chip " + label, UIColors.PanelLight);
            UIFactory.Layout(rt, -1, -1, 168, 1);
            UIFactory.Vertical(rt, 1, 7);
            c.Bg = rt.GetComponent<Image>();
            c.Label = UIFactory.Label(rt, label, 13, color, TextAnchor.MiddleLeft, FontStyle.Bold);
            c.Value = UIFactory.Label(rt, "-", 20, UIColors.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            c.Rate = UIFactory.Label(rt, "", 13, UIColors.TextDim);
            UIFactory.Bar(rt, color, out c.Fill, 5);
            return c;
        }

        public void Bind(ColonySimulation s) { sim = s; nextRefresh = 0; }

        public void Refresh()
        {
            if (sim == null || !Visible) return;
            for (int i = 0; i < 4; i++)
            {
                var img = speedButtons[i].GetComponent<Image>();
                img.color = ui.Game.Clock.SpeedIndex == i ? UIColors.Accent : UIColors.Button;
            }
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.15f;

            var cfg = sim.Config;
            var env = sim.Environment;
            solText.Set(L.F("SOL {0} / {1}", sim.Sol, cfg.missionSols));
            timeText.Set($"{sim.HourOfSol:00}:00   " + (env.IsDaytime ? "<color=#FFD36B>" + L.T("DAY") + "</color>" : "<color=#8FA8FF>" + L.T("NIGHT") + "</color>"));
            delayText.Set("<color=#FF9F50>" + MissionScore.PhaseName(sim.Score.Phase) + "</color>   " + L.F("Earth delay: {0} min", env.EarthSignalDelayMinutes(sim.Sol).ToString("0.0")));

            var res = sim.Resources;
            foreach (var kv in chips)
            {
                var t = kv.Key;
                var c = kv.Value;
                var def = ui.Game.Database.GetResource(t);
                float amount = res.Get(t), cap = res.Capacity(t);
                string unit = L.Unit(def.unit);
                c.Value.Set(t == ResourceType.Energy ? $"{amount:0} / {cap:0} {unit}" : $"{amount:0.#} {unit}");
                UIFactory.SetFill(c.Fill, cap > 0 ? amount / cap : 0);
                if (t == ResourceType.Materials) { c.Rate.Set(L.T("for building & repairs")); c.Rate.color = UIColors.TextDim; continue; }
                if (res.RecordedHours < 3) { c.Rate.Set(L.T("measuring...")); c.Rate.color = UIColors.TextDim; continue; }
                float perSol = res.NetPerSol(t, cfg.hoursPerSol);
                float solsLeft = res.HoursUntilEmpty(t) / cfg.hoursPerSol;
                string left = float.IsInfinity(solsLeft) ? "" : "  " + L.F("({0} sols left)", solsLeft.ToString("0.0"));
                c.Rate.Set(L.F("{0} /sol", UIFactory.Signed(perSol)) + left);
                c.Rate.color = perSol >= -0.01f ? UIColors.Good : (solsLeft < 3 ? UIColors.Bad : UIColors.Warn);
            }

            float dose = sim.Radiation.CumulativeDoseMsv;
            radiation.Value.Set($"{dose:0.0} " + L.T("mSv"));
            float perSolDose = sim.Radiation.LastHourDoseMsv * cfg.hoursPerSol;
            radiation.Rate.Set(sim.Radiation.SepActive
                ? "<color=#FF5A4A>" + L.F("STORM {0} mSv/sol", perSolDose.ToString("0.0")) + "</color>"
                : L.F("{0} mSv/sol", perSolDose.ToString("0.00")));
            UIFactory.SetFill(radiation.Fill, dose / cfg.missionDoseLimitMsv);

            float hp = sim.Crew.Health;
            health.Value.Set($"{hp:0}%");
            health.Rate.Set(HealthCause());
            health.Rate.color = hp > 70 ? UIColors.Good : hp > 40 ? UIColors.Warn : UIColors.Bad;
            health.Fill.color = health.Rate.color;
            UIFactory.SetFill(health.Fill, hp / 100f);

            var p = sim.Power;
            string power = L.F("SOLAR NOW  <b>{0} kW</b>   |   DEMAND  <b>{1} kW</b>   |   BATTERY  <b>{2} kWh</b> (life-support reserve {3} kWh)",
                p.GenerationKwh.ToString("0.0"), p.DemandKwh.ToString("0.0"), res.Get(ResourceType.Energy).ToString("0"), p.LifeSupportReserveKwh.ToString("0"));
            if (p.ShortageThisHour) power += "   |   <color=#FF5A4A>" + L.F("SHORTAGE: {0} system(s) off", p.ShedThisHour.Count) + "</color>";
            powerText.Set(power);

            var flags = new List<string>();
            if (env.DustStormActive) flags.Add(L.F("DUST STORM (tau {0}, sunlight {1}%)", env.OpticalDepth.ToString("0.0"), (env.DustTransmission * 100).ToString("0")));
            if (sim.Radiation.SepActive) flags.Add(L.T("SOLAR RADIATION STORM"));
            if (sim.ShelterActive) flags.Add(L.T("CREW SHELTERING"));
            if (sim.Production.EvaCrewThisHour > 0 && !sim.ShelterActive) flags.Add(L.F("EVA: {0} outside", sim.Production.EvaCrewThisHour));
            statusText.Set(string.Join("   |   ", flags));
        }

        string HealthCause()
        {
            var c = sim.Crew;
            if (c.OxygenShort) return L.T("NO OXYGEN!");
            if (!c.LifeSupportOnline) return L.T("HABITAT HAS NO POWER!");
            if (c.WaterShort) return L.T("No water");
            if (c.FoodShort) return L.T("No food");
            return L.T("4 astronauts");
        }

        string ResourceTooltip(ResourceType t)
        {
            if (sim == null) return "";
            var def = ui.Game.Database.GetResource(t);
            var res = sim.Resources;
            string unit = L.Unit(def.unit);
            string s = $"<b>{L.T(def.displayName)}</b>\n{L.T(def.tooltip)}\n\n";
            s += L.F("Stored: {0} / {1} {2}", res.Get(t).ToString("0.0"), res.Capacity(t).ToString("0"), unit) + "\n";
            if (t != ResourceType.Materials)
            {
                s += L.F("Made last sol: <color=#7CF29A>{0}</color>   Used: <color=#FF8A7A>{1}</color>", res.ProducedLastSol(t).ToString("0.0"), res.ConsumedLastSol(t).ToString("0.0"));
                var cfg = sim.Config;
                if (t == ResourceType.Oxygen) s += "\n" + L.F("Crew breathes {0} kg per sol.", (cfg.oxygenKgPerPersonSol * cfg.crewCount).ToString("0.00"));
                if (t == ResourceType.Food) s += "\n" + L.F("Crew eats {0} kg per sol.", (cfg.foodKgPerPersonSol * cfg.crewCount).ToString("0.0"));
                if (t == ResourceType.Water) s += "\n" + L.F("Crew loses {0} kg per sol after recycling.", (cfg.waterKgPerPersonSol * cfg.crewCount).ToString("0.0"));
            }
            return s;
        }

        string RadiationTooltip()
        {
            if (sim == null) return "";
            var r = sim.Radiation;
            var cfg = sim.Config;
            return L.F("<b>Average crew radiation dose</b> (millisieverts, mSv)\nNASA's Curiosity rover measured about {0} mSv per day on the Martian surface from cosmic rays.\n\nHabitat walls let through {1}% of cosmic rays and {2}% of solar particles.\nAstronauts outside (building or repairing) get the full dose.\n\nGoal: stay under {3} mSv. At {4} mSv the mission is aborted (game rule, not a NASA limit; NASA's career limit is 600 mSv).",
                cfg.surfaceGcrMsvPerSol.ToString("0.00"), (r.ShelterGcrTransmission * 100).ToString("0"), (r.ShelterSepTransmission * 100).ToString("0"),
                cfg.doseGoalMsv.ToString("0"), cfg.missionDoseLimitMsv.ToString("0"));
        }
    }

    /// <summary>Left panel with the rule-based Mission Advisor and the objectives checklist.</summary>
    public class AdvisorPanel : UIPanel
    {
        ColonySimulation sim;
        readonly List<(Image stripe, Text title, Text body, RectTransform root)> slots = new List<(Image, Text, Text, RectTransform)>();
        readonly Text objectivesText;
        readonly Text survival, survivalWhy;
        readonly Image survivalFill;
        float nextRefresh;

        public AdvisorPanel(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Panel(ui.Root, "Advisor", UIColors.Panel);
            UIFactory.Anchor(Rect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -130), new Vector2(400, 10));
            UIFactory.Vertical(Rect, 8, 14, true);
            survival = UIFactory.Label(Rect, "", 22, UIColors.Good, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(survival, 28);
            survivalWhy = UIFactory.Label(Rect, "", 13, UIColors.TextDim, TextAnchor.MiddleLeft);
            UIFactory.Bar(Rect, UIColors.Good, out survivalFill, 8);
            UIFactory.Tooltip(survival, () => L.T("<b>Crew survival chance</b> (game estimate)\nBased on crew health, how many sols of oxygen, water and food are left, power shortages and radiation dose. It changes with every decision you make."));
            var head = UIFactory.Label(Rect, "MISSION ADVISOR", 18, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(head, 24);
            UIFactory.Tooltip(head, () => L.T("The advisor watches your colony and explains what is happening. It asks questions to help you think - it never makes decisions for you."));

            for (int i = 0; i < 3; i++)
            {
                var slot = UIFactory.Panel(Rect, "Msg", UIColors.PanelLight);
                var hl = UIFactory.Horizontal(slot, 8, 0);
                hl.childForceExpandWidth = false;
                hl.padding = new RectOffset(0, 10, 8, 8);
                var stripe = UIFactory.Image(slot, "Stripe", UIColors.Warn);
                UIFactory.Layout(stripe, -1, -1, 5, 0);
                var textCol = UIFactory.Rect(slot, "TextCol");
                UIFactory.Layout(textCol, -1, -1, 340, 1);
                UIFactory.Vertical(textCol, 2, 0);
                var t = UIFactory.Label(textCol, "", 16, UIColors.Text, TextAnchor.UpperLeft, FontStyle.Bold);
                var b = UIFactory.Label(textCol, "", 14, UIColors.TextDim, TextAnchor.UpperLeft);
                slots.Add((stripe, t, b, slot));
            }
            var objHead = UIFactory.Label(Rect, "OBJECTIVES", 16, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(objHead, 22);
            objectivesText = UIFactory.Label(Rect, "", 14, UIColors.Text, TextAnchor.UpperLeft);
        }

        public void Bind(ColonySimulation s) { sim = s; nextRefresh = 0; }

        public void Refresh()
        {
            if (sim == null || !Visible || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.4f;
            float chance = sim.Score.SurvivalChance;
            var col = chance >= 70f ? UIColors.Good : chance >= 40f ? UIColors.Warn : UIColors.Bad;
            survival.Set(L.F("CREW SURVIVAL CHANCE: {0}%", chance.ToString("0")));
            survival.color = col;
            survivalFill.color = col;
            UIFactory.SetFill(survivalFill, chance / 100f);
            survivalWhy.Set(string.IsNullOrEmpty(sim.Score.WeakestPoint) ? L.T("Everything is under control.") : L.F("Biggest risk now: {0}", sim.Score.WeakestPoint));
            var msgs = sim.Advisor.Messages;
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                bool on = i < msgs.Count;
                s.root.gameObject.SetActive(on);
                if (!on) continue;
                var m = msgs[i];
                s.stripe.color = UIColors.ForSeverity(m.Severity);
                s.title.Set(m.Title);
                s.title.color = UIColors.ForSeverity(m.Severity);
                s.body.Set(m.Text + (string.IsNullOrEmpty(m.Question) ? "" : $"\n<color=#{UIColors.Hex(UIColors.Cyan)}><i>" + L.F("Think: {0}", m.Question) + "</i></color>"));
            }
            var lines = new List<string>();
            foreach (var o in sim.Objectives.Objectives)
            {
                string box = o.Completed ? "<color=#5CF27F>" + L.T("[DONE]") + "</color>" : o.Failed ? "<color=#FF5A4A>" + L.T("[MISSED]") + "</color>" : "<color=#9AA0AA>[ .. ]</color>";
                lines.Add($"{box} {(o.Primary ? "<b>" + o.Title + "</b>" : o.Title)}  <color=#9AA0AA>{o.Progress}</color>");
            }
            objectivesText.Set(string.Join("\n", lines));
        }
    }
}
