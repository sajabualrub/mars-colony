// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Creates the default balancing data. Used by the editor scene builder (saved as assets)
    /// and by tests. Values are educational approximations unless noted.
    /// </summary>
    public static class DefaultContent
    {
        public static GameDatabase CreateDatabase(TextAsset solarEvents = null)
        {
            var db = ScriptableObject.CreateInstance<GameDatabase>();
            db.name = "GameDatabase";
            db.mission = CreateMission();
            db.resources = CreateResources();
            db.buildings = CreateBuildings();
            db.solarEventData = solarEvents;
            db.startingBuildings = new List<StartingBuilding>
            {
                new StartingBuilding { type = BuildingType.Lander, cell = new Vector2Int(-1, -1) },
                new StartingBuilding { type = BuildingType.SolarArray, cell = new Vector2Int(4, -3) },
                new StartingBuilding { type = BuildingType.SolarArray, cell = new Vector2Int(7, -3) },
            };
            return db;
        }

        public static MissionConfig CreateMission()
        {
            var m = ScriptableObject.CreateInstance<MissionConfig>();
            m.name = "MissionConfig";
            m.sepDoseRatePerHour = new Vector3(0.8f, 2.0f, 4.0f);
            return m;
        }

        static ResourceDefinition Res(ResourceType t, string name, string unit, string shortLabel, float initial, float cap, Color c, string tip)
        {
            var r = ScriptableObject.CreateInstance<ResourceDefinition>();
            r.name = "Resource_" + t;
            r.type = t; r.displayName = name; r.unit = unit; r.shortLabel = shortLabel;
            r.initialAmount = initial; r.baseCapacity = cap; r.color = c; r.tooltip = tip;
            return r;
        }

        public static List<ResourceDefinition> CreateResources()
        {
            return new List<ResourceDefinition>
            {
                Res(ResourceType.Oxygen, "Oxygen", "kg", "O2", 30f, 60f, new Color(0.45f, 0.8f, 1f),
                    "Oxygen (O2) for the crew to breathe. Each astronaut uses about 0.82 kg per sol (NASA life-support baseline). Mars air is 95% carbon dioxide, so oxygen must be made."),
                Res(ResourceType.Water, "Water", "kg", "H2O", 300f, 400f, new Color(0.3f, 0.55f, 1f),
                    "Water for drinking, hygiene, plants and making oxygen. Most of it is recycled (the ISS recovers about 98%), but a little is lost every sol."),
                Res(ResourceType.Food, "Food", "kg", "FOOD", 140f, 250f, new Color(0.55f, 0.85f, 0.35f),
                    "Food brought from Earth plus anything grown in greenhouses. Each astronaut eats about 1.8 kg per sol (including packaging, approx.)."),
                Res(ResourceType.Energy, "Battery energy", "kWh", "PWR", 20f, 20f, new Color(1f, 0.82f, 0.25f),
                    "Electrical energy stored in batteries. Solar arrays charge them in daylight; at night everything runs on stored energy."),
                Res(ResourceType.Materials, "Construction materials", "units", "MAT", 170f, 220f, new Color(0.85f, 0.6f, 0.45f),
                    "Building parts and spares brought from Earth. They cannot be made in this mission, so spend them wisely (repairs need them too)."),
            };
        }

        static BuildingDefinition B(BuildingType t, string name, int cost, int hours, Vector2Int fp, PowerPriority prio, Color accent, string desc, string science)
        {
            var b = ScriptableObject.CreateInstance<BuildingDefinition>();
            b.name = "Building_" + t;
            b.type = t; b.displayName = name; b.materialCost = cost; b.buildHours = hours; b.footprint = fp;
            b.defaultPriority = prio; b.accentColor = accent; b.description = desc; b.scienceNote = science;
            return b;
        }

        static OperatingMode Mode(string name, string desc, float kw, ResourceFlow[] inputs, ResourceFlow[] outputs)
        {
            return new OperatingMode
            {
                name = name, description = desc, powerDemandKw = kw,
                inputs = new List<ResourceFlow>(inputs ?? new ResourceFlow[0]),
                outputs = new List<ResourceFlow>(outputs ?? new ResourceFlow[0])
            };
        }

        public static List<BuildingDefinition> CreateBuildings()
        {
            var list = new List<BuildingDefinition>();

            var lander = B(BuildingType.Lander, "Landing Module", 0, 0, new Vector2Int(3, 3), PowerPriority.Critical, new Color(1f, 0.55f, 0.15f),
                "Your spacecraft and first home. Its life-support system (air circulation, heating, CO2 removal) needs power at all times.",
                "A crewed habitat must control temperature, pressure and air quality 24 hours a sol. If it loses power, the crew is in danger within hours.");
            lander.playerBuildable = false; lander.maxCount = 1; lander.crewCapacity = 4;
            lander.gcrTransmission = 0.85f; lander.sepTransmission = 0.5f; lander.maxShieldingLevel = 2;
            lander.shieldingUpgradeCost = 20; lander.shieldingUpgradeHours = 6;
            lander.modes.Add(Mode("Life support", "Keeps the crew alive.", 1.5f, null, null));
            list.Add(lander);

            var hab = B(BuildingType.Habitat, "Shielded Habitat", 35, 12, new Vector2Int(3, 3), PowerPriority.High, new Color(0.95f, 0.95f, 0.98f),
                "A bigger, better-protected home. Thick walls block more radiation and extra tanks store more oxygen and water. Can be covered with regolith (Mars soil) for even more shielding.",
                "Regolith (loose Martian soil) piled on a habitat is a practical radiation shield because it does not have to be launched from Earth.");
            hab.maxCount = 2; hab.crewCapacity = 4;
            hab.gcrTransmission = 0.75f; hab.sepTransmission = 0.3f; hab.maxShieldingLevel = 3;
            hab.shieldingUpgradeCost = 20; hab.shieldingUpgradeHours = 6;
            hab.capacityBonus.Add(new ResourceFlow(ResourceType.Oxygen, 40f));
            hab.capacityBonus.Add(new ResourceFlow(ResourceType.Water, 100f));
            hab.modes.Add(Mode("Life support", "Air, heat and lights for the second module.", 0.6f, null, null));
            list.Add(hab);

            var solar = B(BuildingType.SolarArray, "Solar Array", 12, 4, new Vector2Int(2, 3), PowerPriority.Normal, new Color(0.25f, 0.45f, 0.95f),
                "Makes electricity from sunlight: up to 5 kW at Mars noon, nothing at night. Output drops when dust covers the sky or the panels.",
                "Mars is about 1.5 times farther from the Sun than Earth, so sunlight there is only about 43% as strong. Dust in the air and on panels reduces it further.");
            solar.maxCount = 10; solar.peakGenerationKw = 5f;
            list.Add(solar);

            var battery = B(BuildingType.Battery, "Battery Storage", 18, 4, new Vector2Int(2, 2), PowerPriority.Normal, new Color(1f, 0.82f, 0.25f),
                "Stores 40 kWh of electricity. Charges from extra solar power in the day and keeps systems running at night.",
                "Storing energy is the key to solar power on Mars: nights last about 12 hours, and dust storms can last weeks.");
            battery.maxCount = 6; battery.storageCapacityKwh = 40f;
            list.Add(battery);

            var o2 = B(BuildingType.OxygenGenerator, "Oxygen Generator", 30, 8, new Vector2Int(2, 2), PowerPriority.Critical, new Color(0.45f, 0.8f, 1f),
                "Makes oxygen for the crew. Two modes: split WATER with electricity (efficient, uses water) or split Martian CO2 like NASA's MOXIE experiment (no water, more power).",
                "Electrolysis splits water (H2O) into hydrogen and oxygen; the ISS makes oxygen this way. NASA's MOXIE on the Perseverance rover proved that oxygen can be made from Mars' carbon dioxide air.");
            o2.maxCount = 3;
            o2.modes.Add(Mode("Electrolysis (water)", "Splits about 1.1 kg of water for every 1 kg of oxygen.", 1.6f,
                new[] { new ResourceFlow(ResourceType.Water, 0.20f) }, new[] { new ResourceFlow(ResourceType.Oxygen, 0.18f) }));
            o2.modes.Add(Mode("CO2 split (MOXIE-style)", "Pulls oxygen out of Martian air. No water needed, but almost twice the power.", 3.0f,
                null, new[] { new ResourceFlow(ResourceType.Oxygen, 0.16f) }));
            list.Add(o2);

            var gh = B(BuildingType.Greenhouse, "Greenhouse", 30, 10, new Vector2Int(3, 4), PowerPriority.Normal, new Color(0.45f, 0.9f, 0.4f),
                "Grows fresh food under grow-lights. Needs power and water every hour, and crops take 4 sols before the first harvest. Plants also make a little oxygen.",
                "Plants need light, water, warmth and time. NASA grows plants on the ISS (the Veggie experiment) to learn how to farm in space.");
            gh.maxCount = 3; gh.growthDelayHours = 96; gh.growthLossAfterHours = 24;
            gh.modes.Add(Mode("Growing", "Lights, heating and irrigation.", 1.8f,
                new[] { new ResourceFlow(ResourceType.Water, 0.12f) }, new[] { new ResourceFlow(ResourceType.Oxygen, 0.01f) }));
            gh.delayedOutputs.Add(new ResourceFlow(ResourceType.Food, 0.2f));
            list.Add(gh);

            var drill = B(BuildingType.IceDrill, "Ice Drill", 25, 8, new Vector2Int(2, 2), PowerPriority.Low, new Color(0.7f, 0.9f, 1f),
                "Digs up buried ice and melts it into water. Uses a lot of power.",
                "Orbiters such as Mars Reconnaissance Orbiter have found water ice under the surface in many places. Using local resources is called In-Situ Resource Utilization (ISRU).");
            drill.maxCount = 2;
            drill.modes.Add(Mode("Drilling", "Heats and extracts ice from the ground.", 2.0f,
                null, new[] { new ResourceFlow(ResourceType.Water, 0.35f) }));
            list.Add(drill);

            return list;
        }
    }
}
