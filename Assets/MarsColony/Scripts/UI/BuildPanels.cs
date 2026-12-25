// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace MarsColony
{
    public static class BuildingText
    {
        public static string Flows(BuildingDefinition def, int modeIndex, int hoursPerSol)
        {
            var sb = new StringBuilder();
            var mode = def.GetMode(modeIndex);
            if (def.peakGenerationKw > 0) sb.AppendLine("<color=#FFD36B>" + L.F("+{0} kW at noon in clear sky (0 at night)", def.peakGenerationKw.ToString("0.#")) + "</color>");
            if (def.storageCapacityKwh > 0) sb.AppendLine("<color=#FFD36B>" + L.F("Stores {0} kWh", def.storageCapacityKwh.ToString("0")) + "</color>");
            if (mode != null)
            {
                if (mode.powerDemandKw > 0) sb.AppendLine("<color=#FF8A7A>" + L.F("Uses {0} kW ({1} kWh per sol)", mode.powerDemandKw.ToString("0.#"), (mode.powerDemandKw * hoursPerSol).ToString("0")) + "</color>");
                foreach (var f in mode.inputs) sb.AppendLine("<color=#FF8A7A>" + L.F("Uses {0} kg {1} per sol", (f.perHour * hoursPerSol).ToString("0.0"), L.T(f.type.ToString())) + "</color>");
                foreach (var f in mode.outputs) sb.AppendLine("<color=#7CF29A>" + L.F("Makes {0} kg {1} per sol", (f.perHour * hoursPerSol).ToString("0.0"), L.T(f.type.ToString())) + "</color>");
            }
            foreach (var f in def.delayedOutputs) sb.AppendLine("<color=#7CF29A>" + L.F("Makes {0} kg {1} per sol after {2} sols of growth", (f.perHour * hoursPerSol).ToString("0.0"), L.T(f.type.ToString()), def.growthDelayHours / hoursPerSol) + "</color>");
            foreach (var f in def.capacityBonus) sb.AppendLine("<color=#8FD8FF>" + L.F("+{0} kg {1} storage", f.perHour.ToString("0"), L.T(f.type.ToString())) + "</color>");
            if (def.sepTransmission < 1f) sb.AppendLine("<color=#8FD8FF>" + L.F("Blocks {0}% of solar-storm radiation", ((1 - def.sepTransmission) * 100).ToString("0")) + "</color>");
            return sb.ToString().TrimEnd();
        }
    }

    /// <summary>Bottom bar of building cards; clicking one starts placement.</summary>
    public class BuildMenuPanel : UIPanel
    {
        class Card { public BuildingDefinition Def; public Button Button; public Text Name, Cost; public Image Accent; public RectTransform Rect; }

        public RectTransform CardFor(BuildingType t)
        {
            foreach (var c in cards) if (c.Def.type == t) return c.Rect;
            return null;
        }
        ColonySimulation sim;
        readonly List<Card> cards = new List<Card>();
        readonly Text hint;
        readonly Button undo;
        float nextRefresh;

        public BuildMenuPanel(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Rect(ui.Root, "BuildMenu");
            UIFactory.Anchor(Rect, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(1300, 150));

            var bar = UIFactory.Panel(Rect, "Cards", UIColors.Panel);
            bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0);
            bar.pivot = new Vector2(0.5f, 0);
            bar.sizeDelta = new Vector2(0, 112);
            var h = UIFactory.Horizontal(bar, 8, 8);

            foreach (var def in ui.Game.Database.buildings)
            {
                if (!def.playerBuildable) continue;
                var d = def;
                var card = new Card { Def = def };
                var rt = UIFactory.Panel(bar, "Card " + def.displayName, UIColors.Button);
                card.Rect = rt;
                card.Button = rt.gameObject.AddComponent<Button>();
                var colors = card.Button.colors;
                colors.highlightedColor = new Color(1.4f, 1.4f, 1.4f); colors.colorMultiplier = 1.5f;
                colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.55f);
                card.Button.colors = colors;
                card.Button.onClick.AddListener(() => { AudioFeedback.Play(AudioCue.Click); ui.Game.Placement.BeginPlacement(d); });
                UIFactory.Vertical(rt, 2, 8);
                card.Accent = UIFactory.Image(rt, "Accent", def.accentColor, true);
                UIFactory.Layout(card.Accent, 5, 5);
                card.Name = UIFactory.Label(rt, def.displayName, 17, UIColors.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                card.Cost = UIFactory.Label(rt, "", 14, UIColors.TextDim);
                var shortInfo = UIFactory.Label(rt, ShortInfo(def), 13, UIColors.TextDim);
                UIFactory.Tooltip(rt.GetComponent<Image>(), () => CardTooltip(d));
                cards.Add(card);
            }

            undo = UIFactory.Button(bar, "UNDO", ui.Undo, 16, new Color(0.35f, 0.22f, 0.12f));
            UIFactory.Layout(undo, -1, -1, 110, 0);
            UIFactory.Tooltip(undo, () =>
            {
                var b = ui.Game.Placement.PeekUndo();
                return b == null ? L.T("Nothing to undo.") :
                    L.F("Remove the last building you placed ({0}). Returns {1} materials: all of them if it is not finished yet, half if it is. (Ctrl+Z)", b.Def.LocalName, sim.RefundFor(b));
            });

            hint = UIFactory.Label(Rect, "", 17, UIColors.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            hint.rectTransform.anchorMin = new Vector2(0, 1); hint.rectTransform.anchorMax = new Vector2(1, 1);
            hint.rectTransform.pivot = new Vector2(0.5f, 1);
            hint.rectTransform.sizeDelta = new Vector2(0, 34);
            hint.rectTransform.anchoredPosition = new Vector2(0, 0);
            var shadow = hint.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.9f);
            shadow.effectDistance = new Vector2(2, -2);
        }

        static string ShortInfo(BuildingDefinition d) => d.type switch
        {
            BuildingType.Habitat => "Shelter, radiation shield, storage",
            BuildingType.SolarArray => L.F("+{0} kW in daylight", d.peakGenerationKw.ToString("0")),
            BuildingType.Battery => L.F("Stores {0} kWh", d.storageCapacityKwh.ToString("0")),
            BuildingType.OxygenGenerator => "Power (+water) -> oxygen",
            BuildingType.Greenhouse => "Power + water -> food (slow)",
            BuildingType.IceDrill => "Power -> water",
            _ => ""
        };

        string CardTooltip(BuildingDefinition d)
        {
            int hps = sim != null ? sim.Config.hoursPerSol : 24;
            return $"<b>{L.T(d.displayName)}</b>\n{L.T(d.description)}\n\n{BuildingText.Flows(d, 0, hps)}\n\n" +
                   L.F("Cost: {0} materials   Build time: {1} h of outdoor work (EVA)", d.materialCost, d.buildHours) + "\n" +
                   L.F("Size: {0}x{1} cells   Limit: {2}", d.footprint.x, d.footprint.y, d.maxCount) + "\n\n" +
                   $"<color=#8FD8FF><i>{L.T(d.scienceNote)}</i></color>";
        }

        public void Bind(ColonySimulation s) { sim = s; nextRefresh = 0; }

        public void OnPlacementModeChanged(BuildingDefinition def) => nextRefresh = 0;

        public void Refresh()
        {
            if (sim == null || !Visible) return;
            var placement = ui.Game.Placement;
            if (placement.IsPlacing)
            {
                var r = placement.Current;
                hint.Set((placement.PlayerMode
                            ? L.F("Placing <color=#FF7A2F>{0}</color>:  walk to choose the spot  |  F build  |  R rotate  |  Esc cancel", L.T(placement.Placing.displayName))
                            : L.F("Placing <color=#FF7A2F>{0}</color>:  left-click to build  |  R rotate  |  right-click / Esc cancel  |  Shift = build several", L.T(placement.Placing.displayName))) +
                            (r.Valid || string.IsNullOrEmpty(r.Reason) ? "" : $"\n<color=#FF5A4A>{r.Reason}</color>"));
            }
            else hint.Set("");

            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.25f;
            float mats = sim.Resources.Get(ResourceType.Materials);
            undo.interactable = placement.CanUndo;
            foreach (var c in cards)
            {
                int count = sim.CountOf(c.Def.type);
                bool limit = count >= c.Def.maxCount;
                bool afford = mats >= c.Def.materialCost;
                c.Button.interactable = afford && !limit && !sim.IsOver;
                c.Cost.Set(limit ? "<color=#FF8A7A>" + L.F("Limit {0} reached", c.Def.maxCount) + "</color>" :
                              $"<color=#{(afford ? "E8B08A" : "FF5A4A")}>" + L.F("{0} materials", c.Def.materialCost) + "</color>   " + L.F("{0} h | have {1}", c.Def.buildHours, count));
                bool selected = placement.Placing == c.Def;
                c.Button.GetComponent<Image>().color = selected ? UIColors.AccentDim : UIColors.Button;
            }
        }
    }

    /// <summary>Right panel showing the selected building's status, flows and controls.</summary>
    public class InspectorPanel : UIPanel
    {
        ColonySimulation sim;
        BuildingState target;
        readonly Text title, status, body, science;
        readonly Button toggle, repair, clean, shield, demolish;
        readonly Button[] priority = new Button[4];
        readonly List<Button> modeButtons = new List<Button>();
        readonly RectTransform modeRow, priorityRow;
        float nextRefresh;

        public InspectorPanel(UIManager ui) : base(ui)
        {
            Rect = UIFactory.Panel(ui.Root, "Inspector", UIColors.Panel);
            UIFactory.Anchor(Rect, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -130), new Vector2(420, 10));
            UIFactory.Vertical(Rect, 8, 16, true);

            var header = UIFactory.Rect(Rect, "Header");
            var hh = UIFactory.Horizontal(header, 6);
            hh.childForceExpandWidth = false;
            UIFactory.Layout(header, 34, 34);
            title = UIFactory.Label(header, "", 24, UIColors.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(title, -1, -1, 340, 1);
            var close = UIFactory.Button(header, "X", () => ui.Game.Placement.Select(null), 16);
            UIFactory.Layout(close, 32, 32, 36, 0);

            status = UIFactory.Label(Rect, "", 17, UIColors.Good, TextAnchor.MiddleLeft, FontStyle.Bold);
            body = UIFactory.Label(Rect, "", 15, UIColors.Text, TextAnchor.UpperLeft);

            modeRow = UIFactory.Rect(Rect, "Modes");
            UIFactory.Horizontal(modeRow, 6);
            UIFactory.Layout(modeRow, 42, 42);

            var prioLabel = UIFactory.Label(Rect, "POWER PRIORITY (who gets power first in a shortage)", 13, UIColors.TextDim, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Layout(prioLabel, 18);
            priorityRow = UIFactory.Rect(Rect, "Priority");
            UIFactory.Horizontal(priorityRow, 4);
            UIFactory.Layout(priorityRow, 38, 38);
            string[] names = { "CRITICAL", "HIGH", "NORMAL", "LOW" };
            for (int i = 0; i < 4; i++)
            {
                var p = (PowerPriority)i;
                priority[i] = UIFactory.Button(priorityRow, names[i], () => { if (target != null) sim.SetPriority(target, p); nextRefresh = 0; }, 13);
            }
            UIFactory.Tooltip(priorityRow.gameObject.AddComponent<Image>(), () => L.T("When there is not enough electricity, LOW priority systems are switched off first, then NORMAL, then HIGH. CRITICAL systems are the last to lose power."));
            priorityRow.GetComponent<Image>().color = new Color(0, 0, 0, 0);

            var actions = UIFactory.Rect(Rect, "Actions");
            var grid = actions.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(190, 40);
            grid.spacing = new Vector2(8, 8);
            UIFactory.Layout(actions, 88, 88);
            toggle = UIFactory.Button(actions, "SWITCH OFF", () => { if (target != null) sim.SetEnabled(target, !target.Enabled); nextRefresh = 0; }, 15);
            repair = UIFactory.Button(actions, "REPAIR", () => { if (target != null && !sim.Repair(target)) AudioFeedback.Play(AudioCue.Invalid); nextRefresh = 0; }, 15);
            clean = UIFactory.Button(actions, "CLEAN PANELS", () => { if (target != null) sim.CleanPanels(target); nextRefresh = 0; }, 15);
            shield = UIFactory.Button(actions, "ADD SHIELDING", () => { if (target != null && !sim.UpgradeShielding(target)) AudioFeedback.Play(AudioCue.Invalid); nextRefresh = 0; }, 15);
            demolish = UIFactory.Button(actions, "DEMOLISH", () => { if (target != null) sim.Demolish(target); }, 15, new Color(0.35f, 0.12f, 0.1f));
            UIFactory.Tooltip(toggle, () => L.T("Switch the building off to save power (and water). It stops producing too."));
            UIFactory.Tooltip(repair, () => sim == null ? "" : L.F("Costs {0} materials and {1} hours of crew work outside.", sim.Config.repairMaterialCost, sim.Config.repairEvaHours));
            UIFactory.Tooltip(clean, () => L.T("Send one astronaut outside for 1 hour to brush dust off the panels. Restores full output, but adds radiation dose."));
            UIFactory.Tooltip(shield, () => target == null ? "" : L.F("Pile regolith (Mars soil) on the habitat: {0} materials and {1} h of outdoor work. Halves the solar-storm radiation that gets inside.", target.Def.shieldingUpgradeCost, target.Def.shieldingUpgradeHours));
            UIFactory.Tooltip(demolish, () => L.T("Remove this building and get half of its materials back."));

            science = UIFactory.Label(Rect, "", 14, UIColors.Cyan, TextAnchor.UpperLeft, FontStyle.Italic);
            SetVisible(false);
        }

        public void Bind(ColonySimulation s) { sim = s; Show(null); }

        public void Show(BuildingState b)
        {
            target = b;
            SetVisible(b != null);
            nextRefresh = 0;
            if (b == null) return;

            foreach (var mb in modeButtons) Object.Destroy(mb.gameObject);
            modeButtons.Clear();
            var modes = b.Def.modes;
            modeRow.gameObject.SetActive(modes.Count > 1);
            if (modes.Count > 1)
                for (int i = 0; i < modes.Count; i++)
                {
                    int idx = i;
                    var m = modes[i];
                    var btn = UIFactory.Button(modeRow, m.name.ToUpper(), () => { if (target != null) sim.SetMode(target, idx); nextRefresh = 0; }, 13);
                    UIFactory.Tooltip(btn, () => $"<b>{L.T(m.name)}</b>\n{L.T(m.description)}\n" + L.F("Power: {0} kW", m.powerDemandKw.ToString("0.#")));
                    modeButtons.Add(btn);
                }
            science.Set(L.T(b.Def.scienceNote));
        }

        public void Refresh()
        {
            if (target == null || sim == null || !Visible) return;
            if (!sim.Buildings.Contains(target)) { ui.Game.Placement.Select(null); return; }
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.2f;

            var b = target;
            var cfg = sim.Config;
            title.Set(L.IsArabic ? L.T(b.Def.displayName) : b.Def.displayName.ToUpper());
            status.Set(b.StatusText);
            status.color = b.Status switch
            {
                BuildingStatus.Operational => UIColors.Good,
                BuildingStatus.Growing => UIColors.Good,
                BuildingStatus.Faulted => UIColors.Bad,
                BuildingStatus.NoPower => UIColors.Bad,
                BuildingStatus.Disabled => UIColors.TextDim,
                _ => UIColors.Warn
            };

            var sb = new StringBuilder();
            sb.AppendLine(L.T(b.Def.description));
            sb.AppendLine();
            if (!b.IsConstructed)
            {
                sb.AppendLine(L.F("Construction: {0}%  ({1} h of EVA left)", (b.ConstructionProgress * 100).ToString("0"), b.ConstructionRemainingHours.ToString("0")));
                sb.AppendLine(sim.ShelterActive ? "<color=#FFC832>" + L.T("Paused: crew is sheltering from radiation.") + "</color>" : L.F("Up to {0} astronauts can work outside at once.", cfg.maxSimultaneousEva));
            }
            else
            {
                if (b.Def.peakGenerationKw > 0)
                {
                    sb.AppendLine(L.F("Generating now: <b>{0} kW</b> (peak {1} kW)", b.LastGenerationKwh.ToString("0.0"), b.Def.peakGenerationKw.ToString("0.#")));
                    sb.AppendLine(L.F("Panel cleanliness: {0}%   Sky dust: {1}% sunlight", (b.PanelCleanliness * 100).ToString("0"), (sim.Environment.DustTransmission * 100).ToString("0")));
                }
                if (b.PowerDemandKw > 0) sb.AppendLine(L.F("Power use: <b>{0} kW</b>", b.PowerDemandKw.ToString("0.#")) + "  -  " +
                    (b.Powered ? "<color=#7CF29A>" + L.T("powered") + "</color>" : "<color=#FF5A4A>" + L.T("NOT powered") + "</color>"));
                for (int i = 0; i < ResourceTypes.Count; i++)
                {
                    float f = b.LastFlows[i] * cfg.hoursPerSol;
                    if (Mathf.Abs(f) > 0.001f)
                        sb.AppendLine(L.T(((ResourceType)i).ToString()) + $": <color=#{(f > 0 ? "7CF29A" : "FF8A7A")}>" + L.F("{0} kg per sol", UIFactory.Signed(f)) + "</color> " + L.T("(at this hour's rate)"));
                }
                if (b.Def.growthDelayHours > 0)
                    sb.AppendLine(b.IsMature ? L.F("Crops mature - harvesting. Harvest cycles: {0}", b.Harvests) :
                                  L.F("Growth: {0}% ({1} sols to first harvest)", (b.GrowthHours / b.Def.growthDelayHours * 100).ToString("0"), ((b.Def.growthDelayHours - b.GrowthHours) / cfg.hoursPerSol).ToString("0.0")) +
                                  (b.IdleHours > 0 ? "\n<color=#FF5A4A>" + L.F("Not growing for {0} h - crops die after {1} h!", b.IdleHours, b.Def.growthLossAfterHours) + "</color>" : ""));
                if (b.IsShelter)
                {
                    sb.AppendLine(L.F("Shielding level: {0} / {1}", b.ShieldingLevel, b.Def.maxShieldingLevel) + (b.ShieldingInProgress ? " " + L.T("(upgrade under way)") : ""));
                    sb.AppendLine(L.F("Lets in {0}% of cosmic rays and {1}% of solar-storm particles.", (b.GcrTransmission * 100).ToString("0"), (b.SepTransmission * 100).ToString("0")));
                }
                if (b.Def.storageCapacityKwh > 0)
                    sb.AppendLine(L.F("Adds {0} kWh of storage. Colony battery: {1} / {2} kWh", (b.Def.storageCapacityKwh * b.Efficiency).ToString("0"),
                        sim.Resources.Get(ResourceType.Energy).ToString("0"), sim.Resources.Capacity(ResourceType.Energy).ToString("0")));
            }
            sb.AppendLine();
            sb.Append(BuildingText.Flows(b.Def, b.ModeIndex, cfg.hoursPerSol));
            body.Set(sb.ToString());

            bool lander = b.Def.type == BuildingType.Lander;
            bool consumer = b.Def.MaxPowerDemandKw > 0;
            priorityRow.gameObject.SetActive(consumer && b.IsConstructed);
            for (int i = 0; i < 4; i++) priority[i].GetComponent<Image>().color = (int)b.Priority == i ? UIColors.Accent : UIColors.Button;
            for (int i = 0; i < modeButtons.Count; i++) modeButtons[i].GetComponent<Image>().color = b.ModeIndex == i ? UIColors.Accent : UIColors.Button;

            toggle.gameObject.SetActive(!lander && b.IsConstructed && (consumer || b.Def.peakGenerationKw > 0));
            UIFactory.ButtonText(toggle).Set(L.T(b.Enabled ? "SWITCH OFF" : "SWITCH ON"));
            repair.gameObject.SetActive(b.Faulted || b.Efficiency < 0.99f);
            repair.interactable = sim.CanRepair(b, out _);
            UIFactory.ButtonText(repair).Set(b.RepairInProgress ? L.T("REPAIRING...") : L.F("REPAIR ({0})", cfg.repairMaterialCost));
            clean.gameObject.SetActive(b.Def.peakGenerationKw > 0 && b.IsConstructed);
            clean.interactable = b.PanelCleanliness < 0.99f && !sim.ShelterActive;
            shield.gameObject.SetActive(b.IsShelter && b.IsConstructed);
            shield.interactable = sim.CanUpgradeShielding(b, out _);
            UIFactory.ButtonText(shield).Set(b.ShieldingLevel >= b.Def.maxShieldingLevel ? L.T("MAX SHIELDING") : L.F("ADD SHIELDING ({0})", b.Def.shieldingUpgradeCost));
            demolish.gameObject.SetActive(!lander);
        }
    }
}
