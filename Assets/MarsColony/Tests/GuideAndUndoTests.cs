// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using NUnit.Framework;
using UnityEngine;

namespace MarsColony.Tests
{
    public class GuideAndUndoTests
    {
        GameDatabase db;

        [SetUp]
        public void SetUp()
        {
            L.SetForTests(Language.English);
            db = DefaultContent.CreateDatabase(Resources.Load<TextAsset>("Data/donki_sep_2024"));
        }

        ColonySimulation NewSim()
        {
            var s = new ColonySimulation(db, 11);
            s.Initialize();
            return s;
        }

        [Test]
        public void Guide_StartsAtMakeOxygen_AndAdvances()
        {
            var sim = NewSim();
            var g = sim.Guide.GetGuide();
            Assert.AreEqual(1, g.Stage);
            Assert.AreEqual(GuideFocus.BuildCard, g.Focus);
            Assert.AreEqual(BuildingType.OxygenGenerator, g.BuildType);

            sim.Place(db.GetBuilding(BuildingType.OxygenGenerator), new Vector2Int(-6, -2), 0);
            g = sim.Guide.GetGuide();
            Assert.AreEqual(2, g.Stage, "Next: let time run so it gets built");
            Assert.AreEqual(GuideFocus.TimeControls, g.Focus);

            sim.RunHours(10);
            g = sim.Guide.GetGuide();
            Assert.AreEqual(3, g.Stage, "Next: battery for the night");
            Assert.AreEqual(BuildingType.Battery, g.BuildType);
            Assert.AreEqual(g.StageCount, g.Checklist.Count);
            Assert.IsTrue(g.Checklist[0].done && g.Checklist[1].done);
        }

        [Test]
        public void Guide_BrokenBuildingIsUrgent()
        {
            var sim = NewSim();
            var o2 = sim.Place(db.GetBuilding(BuildingType.OxygenGenerator), new Vector2Int(-6, -2), 0, instant: true);
            o2.Faulted = true;
            var g = sim.Guide.GetGuide();
            Assert.IsTrue(g.Urgent);
            Assert.AreEqual(o2, g.FocusBuilding);
        }

        [Test]
        public void Undo_RefundsAllWhenUnfinished_HalfWhenFinished()
        {
            var sim = NewSim();
            float start = sim.Resources.Get(ResourceType.Materials);
            var solar = sim.Place(db.GetBuilding(BuildingType.SolarArray), new Vector2Int(10, -3), 0);
            Assert.AreEqual(solar.Def.materialCost, sim.RefundFor(solar));
            Assert.IsTrue(sim.Demolish(solar));
            Assert.AreEqual(start, sim.Resources.Get(ResourceType.Materials), 0.01f, "Unfinished building: full refund");

            var battery = sim.Place(db.GetBuilding(BuildingType.Battery), new Vector2Int(-6, 2), 0, instant: true);
            Assert.AreEqual(battery.Def.materialCost / 2, sim.RefundFor(battery));
        }

        [Test]
        public void PlayerMode_BuildsOnlyWherePlayerWorks_AndOutsideMeansDose()
        {
            var sim = NewSim();
            sim.ManualConstruction = true;
            sim.PlayerOutside = true;
            var o2 = sim.Place(db.GetBuilding(BuildingType.OxygenGenerator), new Vector2Int(-6, -2), 0);
            var bat = sim.Place(db.GetBuilding(BuildingType.Battery), new Vector2Int(-9, 2), 0);
            sim.PlayerWorkTarget = o2;
            sim.RunHours(3);
            Assert.AreEqual(o2.Def.buildHours - 3, o2.ConstructionRemainingHours, 0.01f, "Player works on the O2 generator");
            Assert.AreEqual(bat.Def.buildHours, bat.ConstructionRemainingHours, 0.01f, "Nobody works on the battery");
            Assert.AreEqual(1, sim.Production.EvaCrewThisHour, "Being outside counts as EVA");

            sim.PlayerWorkTarget = null;
            sim.PlayerOutside = false;
            float before = o2.ConstructionRemainingHours;
            sim.RunHours(3);
            Assert.AreEqual(before, o2.ConstructionRemainingHours, 0.01f, "No progress while the player is inside");
            Assert.AreEqual(0, sim.Production.EvaCrewThisHour);
        }

        [Test]
        public void Eva_RecordsWhereAstronautsWork()
        {
            var sim = NewSim();
            var o2 = sim.Place(db.GetBuilding(BuildingType.OxygenGenerator), new Vector2Int(-6, -2), 0);
            sim.Tick();
            CollectionAssert.Contains(sim.Production.EvaTargetsThisHour, o2);
        }
    }
}
