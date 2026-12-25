// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    public struct PlacementResult
    {
        public bool Valid;
        public string Reason;
        public static PlacementResult Ok => new PlacementResult { Valid = true, Reason = "" };
        public static PlacementResult Fail(string reason) => new PlacementResult { Valid = false, Reason = reason };
    }

    /// <summary>
    /// Deterministic colony simulation. One Tick() = one Mars hour (1/24 sol).
    /// Systems run in a fixed, explicit order so results are reproducible for a given seed.
    /// Has no dependency on scene objects, so whole missions can run in EditMode tests.
    /// </summary>
    public class ColonySimulation
    {
        public readonly GameDatabase Database;
        public readonly MissionConfig Config;
        public readonly int Seed;
        public readonly System.Random Rng;

        public readonly ResourceManager Resources;
        public readonly EnvironmentSystem Environment;
        public readonly PowerGridSystem Power;
        public readonly ProductionSystem Production;
        public readonly CrewSurvivalSystem Crew;
        public readonly RadiationSystem Radiation;
        public readonly EventDirector Events;
        public readonly MissionObjectiveSystem Objectives;
        public readonly MissionAdvisor Advisor;
        public readonly MissionDebriefSystem Debrief;
        public readonly MissionGuide Guide;
        public readonly MissionScore Score;

        public readonly List<BuildingState> Buildings = new List<BuildingState>();
        int nextBuildingId = 1;

        public int TotalHours { get; private set; }
        /// <summary>Elapsed hours are counted from the mission start at Config.startHourOfSol on sol 1.</summary>
        public int Sol => Mathf.Min(Config.missionSols, (TotalHours + Config.startHourOfSol) / Config.hoursPerSol + 1);
        public int HourOfSol => (TotalHours + Config.startHourOfSol) % Config.hoursPerSol;
        public bool ShelterActive;

        /// <summary>Player-driven mode: construction and outdoor jobs happen only where the player's astronaut works.</summary>
        public bool ManualConstruction;
        /// <summary>Player-driven mode: the player's astronaut is outside the habitat (counts as EVA for radiation).</summary>
        public bool PlayerOutside;
        /// <summary>Player-driven mode: the building the player's astronaut is standing next to (or null).</summary>
        public BuildingState PlayerWorkTarget;
        public MissionOutcome Outcome { get; private set; } = MissionOutcome.InProgress;
        public string OutcomeReason { get; private set; } = "";
        public bool IsOver => Outcome != MissionOutcome.InProgress;

        public event Action<BuildingState> BuildingAdded;
        public event Action<BuildingState> BuildingRemoved;
        public event Action<BuildingState> BuildingCompleted;
        public event Action BuildingsChanged;
        public event Action HourTicked;
        public event Action<int> SolStarted;
        public event Action<MissionOutcome> MissionEnded;
        public event Action<string, AdvisorSeverity> Notification;

        public Func<Vector2Int, bool> TerrainBuildable; // supplied by the scene terrain
        public Vector2Int GridMin = new Vector2Int(-30, -30);
        public Vector2Int GridMax = new Vector2Int(30, 30);

        public ColonySimulation(GameDatabase db, int seed)
        {
            Database = db;
            Config = db.mission;
            Seed = seed;
            Rng = new System.Random(seed);

            Resources = new ResourceManager(db);
            Environment = new EnvironmentSystem(Config);
            Production = new ProductionSystem(this);
            Power = new PowerGridSystem(this);
            Crew = new CrewSurvivalSystem(this);
            Radiation = new RadiationSystem(this);
            Debrief = new MissionDebriefSystem(this);
            Events = new EventDirector(this, SolarEventCatalog.Load(db.solarEventData));
            Objectives = new MissionObjectiveSystem(this);
            Advisor = new MissionAdvisor(this);
            Guide = new MissionGuide(this);
            Score = new MissionScore(this);
        }

        public void Initialize()
        {
            foreach (var sb in Database.startingBuildings)
            {
                var def = Database.GetBuilding(sb.type);
                if (def != null) Place(def, sb.cell, 0, instant: true, free: true);
            }
            Environment.Tick(HourOfSol);
            OnBuildingsChanged();
            Advisor.Evaluate();
        }

        // ------------------------------------------------------------------ building management

        public int CountOf(BuildingType t)
        {
            int n = 0;
            foreach (var b in Buildings) if (b.Def.type == t) n++;
            return n;
        }

        public BuildingState BuildingAt(Vector2Int cell)
        {
            foreach (var b in Buildings) if (b.Occupies(cell)) return b;
            return null;
        }

        public PlacementResult CanPlace(BuildingDefinition def, Vector2Int cell, int rotation)
        {
            if (def == null) return PlacementResult.Fail(L.T("No building selected"));
            if (IsOver) return PlacementResult.Fail(L.T("Mission is over"));
            if (!def.playerBuildable) return PlacementResult.Fail(L.T("Cannot be built"));
            if (CountOf(def.type) >= def.maxCount) return PlacementResult.Fail(L.F("Limit reached ({0})", def.maxCount));
            if (!Resources.Has(ResourceType.Materials, def.materialCost))
                return PlacementResult.Fail(L.F("Needs {0} materials (have {1:0})", def.materialCost, Resources.Get(ResourceType.Materials)));
            var size = rotation % 2 == 0 ? def.footprint : new Vector2Int(def.footprint.y, def.footprint.x);
            for (int x = 0; x < size.x; x++)
                for (int y = 0; y < size.y; y++)
                {
                    var c = new Vector2Int(cell.x + x, cell.y + y);
                    if (c.x < GridMin.x || c.y < GridMin.y || c.x >= GridMax.x || c.y >= GridMax.y) return PlacementResult.Fail(L.T("Outside the colony zone"));
                    if (BuildingAt(c) != null) return PlacementResult.Fail(L.T("Space is occupied"));
                    if (TerrainBuildable != null && !TerrainBuildable(c)) return PlacementResult.Fail(L.T("Ground too steep or rocky"));
                }
            return PlacementResult.Ok;
        }

        public BuildingState Place(BuildingDefinition def, Vector2Int cell, int rotation, bool instant = false, bool free = false)
        {
            if (!free)
            {
                var check = CanPlace(def, cell, rotation);
                if (!check.Valid) return null;
                Resources.TryConsume(ResourceType.Materials, def.materialCost);
            }
            var b = new BuildingState
            {
                Id = nextBuildingId++,
                Def = def,
                Cell = cell,
                Rotation = rotation % 2,
                Priority = def.defaultPriority,
                ConstructionRemainingHours = instant ? 0 : def.buildHours,
                Status = instant ? BuildingStatus.Operational : BuildingStatus.UnderConstruction
            };
            Buildings.Add(b);
            BuildingAdded?.Invoke(b);
            if (instant) OnConstructionCompleted(b, silent: true);
            Resources.NotifyChanged();
            return b;
        }

        /// <summary>Materials returned when removing a structure: all of them if it is not finished yet, half if it is.</summary>
        public int RefundFor(BuildingState b) => b == null ? 0 : (b.IsConstructed ? b.Def.materialCost / 2 : b.Def.materialCost);

        /// <summary>Removes a structure and refunds materials (see RefundFor).</summary>
        public bool Demolish(BuildingState b)
        {
            if (b == null || b.Def.type == BuildingType.Lander || !Buildings.Contains(b)) return false;
            int refund = RefundFor(b);
            Resources.Add(ResourceType.Materials, refund);
            Production.Tasks.RemoveAll(t => t.Target == b);
            Buildings.Remove(b);
            BuildingRemoved?.Invoke(b);
            OnBuildingsChanged();
            return true;
        }

        public void OnConstructionCompleted(BuildingState b, bool silent = false)
        {
            b.Status = BuildingStatus.Operational;
            if (!silent)
            {
                Debrief.RecordBuilt(b);
                Notify(L.F("{0} construction complete.", b.Def.LocalName), AdvisorSeverity.Info);
            }
            BuildingCompleted?.Invoke(b);
            OnBuildingsChanged();
        }

        public void OnBuildingsChanged()
        {
            Power.RefreshStorageCapacity();
            foreach (ResourceType t in Enum.GetValues(typeof(ResourceType)))
            {
                if (t == ResourceType.Energy) continue;
                float bonus = 0f;
                foreach (var b in Buildings)
                    if (b.IsConstructed)
                        foreach (var f in b.Def.capacityBonus) if (f.type == t) bonus += f.perHour;
                Resources.SetBonusCapacity(t, bonus);
            }
            Radiation.RefreshShielding();
            BuildingsChanged?.Invoke();
        }

        // ------------------------------------------------------------------ player actions

        public bool CanUpgradeShielding(BuildingState b, out string reason)
        {
            reason = "";
            if (b == null || !b.IsShelter) { reason = L.T("Not a habitat"); return false; }
            if (!b.IsConstructed) { reason = L.T("Still under construction"); return false; }
            if (b.ShieldingInProgress) { reason = L.T("Upgrade under way"); return false; }
            if (b.ShieldingLevel >= b.Def.maxShieldingLevel) { reason = L.T("Maximum shielding"); return false; }
            if (!Resources.Has(ResourceType.Materials, b.Def.shieldingUpgradeCost)) { reason = L.F("Needs {0} materials", b.Def.shieldingUpgradeCost); return false; }
            return true;
        }

        public bool UpgradeShielding(BuildingState b)
        {
            if (!CanUpgradeShielding(b, out _)) return false;
            Resources.TryConsume(ResourceType.Materials, b.Def.shieldingUpgradeCost);
            b.ShieldingInProgress = true;
            Production.AddTask(new EvaTask
            {
                Name = L.F("Pile regolith shielding on {0}", b.Def.LocalName),
                HoursRemaining = b.Def.shieldingUpgradeHours,
                Target = b,
                OnComplete = s =>
                {
                    b.ShieldingInProgress = false;
                    b.ShieldingLevel++;
                    s.Debrief.RecordShielding();
                    s.OnBuildingsChanged();
                }
            });
            Resources.NotifyChanged();
            return true;
        }

        public bool CanRepair(BuildingState b, out string reason)
        {
            reason = "";
            if (b == null) return false;
            if (!(b.Faulted || b.Efficiency < 0.99f)) { reason = L.T("Nothing to repair"); return false; }
            if (b.RepairInProgress) { reason = L.T("Repair under way"); return false; }
            if (!Resources.Has(ResourceType.Materials, Config.repairMaterialCost)) { reason = L.F("Needs {0} materials", Config.repairMaterialCost); return false; }
            return true;
        }

        public bool Repair(BuildingState b)
        {
            if (!CanRepair(b, out _)) return false;
            Resources.TryConsume(ResourceType.Materials, Config.repairMaterialCost);
            StartRepair(b, false);
            return true;
        }

        public void StartRepair(BuildingState b, bool instant)
        {
            if (instant) { FinishRepair(b); return; }
            b.RepairInProgress = true;
            Production.AddTask(new EvaTask { Name = L.F("Repair {0}", b.Def.LocalName), HoursRemaining = Config.repairEvaHours, Target = b, OnComplete = s => FinishRepair(b) });
        }

        void FinishRepair(BuildingState b)
        {
            b.Faulted = false;
            b.FaultHoursRemaining = -1;
            b.Efficiency = 1f;
            b.RepairInProgress = false;
            OnBuildingsChanged();
        }

        public void CleanPanels(BuildingState b)
        {
            if (b == null || b.Def.peakGenerationKw <= 0f) return;
            Production.AddTask(new EvaTask { Name = L.F("Clean {0}", b.Def.LocalName), HoursRemaining = 1, Target = b, OnComplete = s => b.PanelCleanliness = 1f });
        }

        public void CleanAllPanels()
        {
            foreach (var b in Buildings) if (b.Def.peakGenerationKw > 0f) b.PanelCleanliness = 1f;
        }

        public void SetEnabled(BuildingState b, bool enabled) { b.Enabled = enabled; Resources.NotifyChanged(); BuildingsChanged?.Invoke(); }
        public void SetPriority(BuildingState b, PowerPriority p) { b.Priority = p; BuildingsChanged?.Invoke(); }
        public void SetMode(BuildingState b, int mode) { b.ModeIndex = Mathf.Clamp(mode, 0, Mathf.Max(0, b.Def.modes.Count - 1)); BuildingsChanged?.Invoke(); }

        // ------------------------------------------------------------------ simulation

        public void Tick()
        {
            if (IsOver || Events.Pending != null) return;

            Resources.BeginHour();
            Environment.Tick(HourOfSol);
            Production.UpdateEva();
            Power.Tick();
            Production.Operate();
            Crew.Tick();
            Radiation.Tick(Production.EvaCrewThisHour);
            Resources.EndHour();

            TotalHours++;
            Debrief.RecordHour();
            Score.Update();
            Objectives.Evaluate();
            if (!IsOver)
            {
                Events.Tick();
                Advisor.Evaluate();
            }
            HourTicked?.Invoke();
            if (!IsOver && HourOfSol == 0) SolStarted?.Invoke(Sol);
        }

        public void EndMission(MissionOutcome outcome, string reason)
        {
            if (IsOver) return;
            Outcome = outcome;
            OutcomeReason = reason;
            MissionEnded?.Invoke(outcome);
        }

        public void Notify(string message, AdvisorSeverity severity) => Notification?.Invoke(message, severity);

        /// <summary>Runs hours headlessly, auto-resolving events with the given policy (for tests/diagnostics).</summary>
        public void RunHours(int hours, Func<MissionEvent, int> choicePolicy = null)
        {
            for (int i = 0; i < hours && !IsOver; i++)
            {
                if (Events.Pending != null)
                {
                    int choice = choicePolicy != null ? choicePolicy(Events.Pending) : Events.Pending.Choices.Count - 1;
                    if (!Events.Resolve(choice)) Events.Resolve(Events.Pending.Choices.Count - 1);
                }
                Tick();
            }
        }
    }
}
