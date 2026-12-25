// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using NUnit.Framework;
using UnityEngine;

namespace MarsColony.Tests
{
    /// <summary>
    /// Headless scenario tests of the deterministic colony simulation.
    /// They exercise the trade-offs described in GAME_DESIGN.md.
    /// </summary>
    public class SimulationScenarioTests
    {
        GameDatabase db;

        [SetUp]
        public void SetUp()
        {
            L.SetForTests(Language.English);
            var json = Resources.Load<TextAsset>("Data/donki_sep_2024");
            db = DefaultContent.CreateDatabase(json);
        }

        ColonySimulation NewSim(int seed = 12345)
        {
            var sim = new ColonySimulation(db, seed);
            sim.Initialize();
            return sim;
        }

        BuildingDefinition Def(BuildingType t) => db.GetBuilding(t);
        int Hours(int sols) => sols * db.mission.hoursPerSol;

        /// <summary>A sensible early-game build order used by several tests.</summary>
        void BuildGoodColony(ColonySimulation sim, bool instant = false)
        {
            Assert.NotNull(sim.Place(Def(BuildingType.OxygenGenerator), new Vector2Int(-5, -1), 0, instant), "O2 generator");
            Assert.NotNull(sim.Place(Def(BuildingType.Greenhouse), new Vector2Int(-1, 4), 0, instant), "greenhouse");
            Assert.NotNull(sim.Place(Def(BuildingType.Battery), new Vector2Int(-5, 2), 0, instant), "battery 1");
            Assert.NotNull(sim.Place(Def(BuildingType.SolarArray), new Vector2Int(10, -3), 0, instant), "solar 3");
            Assert.NotNull(sim.Place(Def(BuildingType.SolarArray), new Vector2Int(13, -3), 0, instant), "solar 4");
            Assert.NotNull(sim.Place(Def(BuildingType.Battery), new Vector2Int(-8, 2), 0, instant), "battery 2");
            Assert.NotNull(sim.Place(Def(BuildingType.SolarArray), new Vector2Int(10, 1), 0, instant), "solar 5");
            sim.OnBuildingsChanged();
        }

        static int CarefulPolicy(MissionEvent e)
        {
            switch (e.Id)
            {
                case "dust_storm": return 0;      // life support first
                case "radiation_storm": return 0; // shelter
                case "equipment_failure": return 0; // repair
                default: return 0;
            }
        }

        [Test]
        public void Database_IsValid()
        {
            var problems = db.Validate();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Initialize_CreatesStartingColony()
        {
            var sim = NewSim();
            Assert.AreEqual(1, sim.CountOf(BuildingType.Lander));
            Assert.AreEqual(2, sim.CountOf(BuildingType.SolarArray));
            Assert.AreEqual(170f, sim.Resources.Get(ResourceType.Materials), 0.01f);
            Assert.AreEqual(1, sim.Sol);
        }

        [Test]
        public void Placement_RejectsOverlapAndUnaffordable()
        {
            var sim = NewSim();
            var r = sim.CanPlace(Def(BuildingType.Battery), new Vector2Int(0, 0), 0);
            Assert.IsFalse(r.Valid, "Overlapping the lander must be rejected");
            sim.Resources.ConsumeUpTo(ResourceType.Materials, 1000f);
            r = sim.CanPlace(Def(BuildingType.Battery), new Vector2Int(-10, -10), 0);
            Assert.IsFalse(r.Valid, "Placement without materials must be rejected");
            StringAssert.Contains("materials", r.Reason);
        }

        [Test]
        public void Scenario_OxygenShortage_FailsMission()
        {
            var sim = NewSim();
            sim.Events.EventsEnabled = false;
            sim.RunHours(Hours(30));
            Assert.AreEqual(MissionOutcome.FailureOxygen, sim.Outcome, sim.OutcomeReason);
            Assert.Less(sim.TotalHours, Hours(12), "Without an oxygen generator the 30 kg reserve should last about 9 sols");
            Assert.Greater(sim.Debrief.ShortageHours(ResourceType.Oxygen), 0);
        }

        [Test]
        public void Scenario_SuccessfulMission_WithGoodStrategy()
        {
            var sim = NewSim();
            BuildGoodColony(sim);
            sim.RunHours(Hours(2), CarefulPolicy);
            sim.UpgradeShielding(sim.Buildings.Find(b => b.Def.type == BuildingType.Lander));
            sim.RunHours(Hours(31), CarefulPolicy);
            var report = sim.Debrief.BuildReport();
            Assert.AreEqual(MissionOutcome.Success, sim.Outcome,
                $"{sim.OutcomeReason}\n{sim.Debrief.BuildPlainText()}");
            Assert.Greater(report.Stars, 1);
        }

        [Test]
        public void Scenario_PowerShortageDuringDustStorm_ShedsLowPriorityFirst()
        {
            var sim = NewSim(777);
            // Heavy demand, minimal generation: guarantee shortages.
            sim.Place(Def(BuildingType.OxygenGenerator), new Vector2Int(-5, -1), 0, instant: true);
            sim.Place(Def(BuildingType.Greenhouse), new Vector2Int(-1, 4), 0, instant: true);
            sim.Place(Def(BuildingType.IceDrill), new Vector2Int(-8, -1), 0, instant: true);
            sim.OnBuildingsChanged();
            bool sawShortageInStorm = false;
            int start = sim.Events.DustStartHour;
            sim.RunHours(start + 1, e => 2);
            Assert.IsFalse(sim.IsOver, sim.OutcomeReason);
            for (int i = 0; i < sim.Events.DustDurationHours && !sim.IsOver; i++)
            {
                sim.RunHours(1, e => 2);
                if (sim.Environment.DustStormActive && sim.Power.ShortageThisHour)
                {
                    sawShortageInStorm = true;
                    foreach (var shed in sim.Power.ShedThisHour)
                        foreach (var b in sim.Buildings)
                            if (b.Powered && b.PowerDemandKw > 0f)
                                Assert.LessOrEqual((int)b.Priority, (int)shed.Priority,
                                    $"{b.Def.displayName} ({b.Priority}) was powered while {shed.Def.displayName} ({shed.Priority}) was shed");
                }
            }
            Assert.IsTrue(sawShortageInStorm, "Expected at least one power shortage hour during the dust storm");
        }

        [Test]
        public void Scenario_DustStorm_ReducesSolarGeneration()
        {
            var sim = NewSim(99);
            var env = sim.Environment;
            env.Tick(12);
            float clear = env.SolarFactor;
            env.StormOpticalDepth = 5f;
            env.Tick(12);
            Assert.Less(env.SolarFactor, clear * 0.5f);
            env.Tick(0);
            Assert.AreEqual(0f, env.SolarFactor, 1e-5f, "No solar power at midnight");
        }

        [Test]
        public void Scenario_RadiationEvent_ShelteringReducesDose()
        {
            float DoseWith(int choice)
            {
                var sim = NewSim(2024);
                BuildGoodColony(sim, instant: true);
                sim.Resources.Add(ResourceType.Materials, 100f);
                // Keep crew busy outside: queue construction right before the storm.
                sim.RunHours(sim.Events.RadiationWarningHour - 2, e => e.Id == "radiation_storm" ? choice : 2);
                Assert.NotNull(sim.Place(Def(BuildingType.SolarArray), new Vector2Int(13, 1), 0), "site 1");
                Assert.NotNull(sim.Place(Def(BuildingType.IceDrill), new Vector2Int(-5, -6), 0), "site 2");
                float before = sim.Radiation.CumulativeDoseMsv;
                sim.RunHours(sim.Events.RadiationDurationHours + 6, e => e.Id == "radiation_storm" ? choice : 2);
                Assert.IsTrue(sim.Events.RadiationStormOccurred, $"outcome {sim.Outcome}: {sim.OutcomeReason}");
                return sim.Radiation.CumulativeDoseMsv - before;
            }
            float shelter = DoseWith(0);
            float waterWall = DoseWith(1);
            float keepWorking = DoseWith(2);
            Assert.Less(shelter, keepWorking, "Sheltering must reduce dose vs working outside");
            Assert.Less(waterWall, shelter, "Water wall must reduce dose further");
        }

        [Test]
        public void Scenario_GreenhouseTradeOff_CostsWaterAndPowerThenMakesFood()
        {
            var with = NewSim(5);
            var without = NewSim(5);
            with.Events.EventsEnabled = false;
            without.Events.EventsEnabled = false;
            foreach (var s in new[] { with, without })
            {
                s.Place(Def(BuildingType.SolarArray), new Vector2Int(10, -3), 0, instant: true);
                s.Place(Def(BuildingType.SolarArray), new Vector2Int(13, -3), 0, instant: true);
                s.Place(Def(BuildingType.Battery), new Vector2Int(-5, 2), 0, instant: true);
                s.Place(Def(BuildingType.Battery), new Vector2Int(-8, 2), 0, instant: true);
                s.Place(Def(BuildingType.OxygenGenerator), new Vector2Int(-5, -1), 0, instant: true);
                s.OnBuildingsChanged();
            }
            var gh = with.Place(Def(BuildingType.Greenhouse), new Vector2Int(-1, 4), 0, instant: true);
            with.OnBuildingsChanged();

            with.RunHours(Hours(2));
            without.RunHours(Hours(2));
            Assert.Less(with.Resources.Get(ResourceType.Water), without.Resources.Get(ResourceType.Water), "Greenhouse uses water");
            Assert.Less(with.Resources.Get(ResourceType.Food), without.Resources.Get(ResourceType.Food) + 0.01f, "No harvest yet in 2 sols");
            Assert.AreEqual(0, gh.Harvests);

            with.RunHours(Hours(4));
            without.RunHours(Hours(4));
            Assert.Greater(gh.Harvests, 0, $"Greenhouse should have matured (growth {gh.GrowthHours}h, status {gh.Status})");
            Assert.Greater(with.Resources.Get(ResourceType.Food), without.Resources.Get(ResourceType.Food), "Greenhouse food pays back after maturing");
        }

        [Test]
        public void Scenario_EquipmentFailure_ChoicesChangeState()
        {
            var sim = NewSim(31);
            BuildGoodColony(sim, instant: true);
            sim.Resources.Add(ResourceType.Materials, 100f);
            // The failure time adapts to colony size, so advance until it appears (other events: last choice).
            for (int h = 0; h < Hours(30) && !sim.IsOver; h++)
            {
                if (sim.Events.Pending != null)
                {
                    if (sim.Events.Pending.Id == "equipment_failure") break;
                    sim.Events.Resolve(sim.Events.Pending.Choices.Count - 1);
                }
                sim.Tick();
            }
            Assert.NotNull(sim.Events.Pending, $"Failure event should be pending (outcome {sim.Outcome}: {sim.OutcomeReason})");
            Assert.AreEqual("equipment_failure", sim.Events.Pending.Id);
            var target = sim.Events.FailureTarget;
            Assert.IsTrue(target.Faulted);
            int degradedIndex = sim.Events.Pending.Choices.Count - 1;
            Assert.IsTrue(sim.Events.Resolve(degradedIndex));
            Assert.IsFalse(target.Faulted);
            Assert.AreEqual(0.5f, target.Efficiency, 1e-4f);
            Assert.IsTrue(sim.Repair(target));
            sim.RunHours(db.mission.repairEvaHours + 1);
            Assert.AreEqual(1f, target.Efficiency, 1e-4f, "Repair restores full efficiency");
        }

        [Test]
        public void Scenario_SameSeed_IsDeterministic_ForReplay()
        {
            var a = NewSim(4242);
            var b = NewSim(4242);
            BuildGoodColony(a);
            BuildGoodColony(b);
            a.RunHours(Hours(30), CarefulPolicy);
            b.RunHours(Hours(30), CarefulPolicy);
            Assert.AreEqual(a.Outcome, b.Outcome);
            Assert.AreEqual(a.TotalHours, b.TotalHours);
            Assert.AreEqual(a.Resources.Get(ResourceType.Water), b.Resources.Get(ResourceType.Water), 1e-3f);
            Assert.AreEqual(a.Radiation.CumulativeDoseMsv, b.Radiation.CumulativeDoseMsv, 1e-3f);
        }

        [Test]
        public void Scenario_DifferentSeeds_VaryEvents()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int s = 1; s <= 10; s++) seen.Add(new ColonySimulation(db, s).Events.DustStartHour);
            Assert.Greater(seen.Count, 1, "Event timing should vary between runs");
        }

        [Test]
        public void Resources_NeverUnderflowOrExceedCapacity()
        {
            var sim = NewSim(8);
            BuildGoodColony(sim);
            for (int h = 0; h < Hours(30) && !sim.IsOver; h++)
            {
                sim.RunHours(1, e => 2);
                for (int i = 0; i < ResourceTypes.Count; i++)
                {
                    var t = (ResourceType)i;
                    Assert.GreaterOrEqual(sim.Resources.Get(t), 0f, $"{t} underflow at hour {h}");
                    Assert.LessOrEqual(sim.Resources.Get(t), sim.Resources.Capacity(t) + 1e-3f, $"{t} over capacity at hour {h}");
                }
            }
        }
    }
}
