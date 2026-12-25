// Mars Colony: Mission Survival - NASA Space Apps Challenge 2026 (Junior Astronaut Mission Trainer).
// AI-assisted code: generated with Claude (Anthropic) via Claude Code. See AI_USAGE_DISCLOSURE.md.
using UnityEngine;

namespace MarsColony
{
    /// <summary>
    /// Extra crises that adapt to the player's colony: an early "minor crisis" (oxygen leak if the
    /// hull is unshielded, otherwise a communications failure) and equipment failures that arrive
    /// sooner when the colony grows large.
    /// </summary>
    public partial class EventDirector
    {
        public int MinorCrisisHour { get; private set; }
        public bool LeakActive { get; private set; }
        public int LeakHoursLeft { get; private set; }
        public const float LeakKgPerHour = 0.5f;
        public bool CommsDown { get; private set; }
        public int CommsHoursLeft { get; private set; }
        int backupTransmitterSols;
        int lastAdaptSol = -1;
        public bool LeakOccurred { get; private set; }
        public bool CommsFailureOccurred { get; private set; }

        void UpdateMinorCrises(int h)
        {
            if (LeakActive)
            {
                sim.Resources.ConsumeUpTo(ResourceType.Oxygen, LeakKgPerHour);
                if (LeakHoursLeft > 0 && --LeakHoursLeft == 0)
                {
                    LeakActive = false;
                    sim.Notify(L.T("The leaking section sealed itself with frost and debris. The leak has stopped, but a lot of oxygen was lost."), AdvisorSeverity.Info);
                }
            }
            if (CommsDown && CommsHoursLeft > 0 && --CommsHoursLeft == 0)
            {
                CommsDown = false;
                sim.Notify(L.T("Contact with Earth is back. Mission Control advice is available again."), AdvisorSeverity.Info);
            }
            if (backupTransmitterSols > 0 && sim.HourOfSol == 0)
            {
                sim.Resources.ConsumeUpTo(ResourceType.Energy, 12f);
                backupTransmitterSols--;
            }
        }

        /// <summary>A large colony has more parts that can wear out: the failure comes sooner.</summary>
        void AdaptFailureTiming(int h)
        {
            if (sim.HourOfSol != 0 || sim.Sol == lastAdaptSol || FailureOccurred) return;
            lastAdaptSol = sim.Sol;
            int built = 0;
            foreach (var b in sim.Buildings) if (b.IsConstructed) built++;
            if (built >= 8 && FailureHour - h > 36 && h > 10 * cfg.hoursPerSol)
                FailureHour -= cfg.hoursPerSol;
        }

        MissionEvent CreateMinorCrisis()
        {
            bool shielded = false;
            foreach (var b in sim.Buildings)
                if (b.IsShelter && b.IsConstructed && (b.ShieldingLevel > 0 || b.Def.type == BuildingType.Habitat)) shielded = true;
            return shielded ? CreateCommsFailure() : CreateOxygenLeak();
        }

        BuildingState LanderState()
        {
            foreach (var b in sim.Buildings) if (b.Def.type == BuildingType.Lander) return b;
            return null;
        }

        MissionEvent CreateOxygenLeak()
        {
            LeakOccurred = true;
            LeakActive = true;
            LeakHoursLeft = 0;
            var e = new MissionEvent
            {
                Id = "oxygen_leak",
                Title = L.T("Oxygen leak in the landing module!"),
                Body = L.F("Alarm! A worn seal in the unshielded hull has cracked. The module is losing about {0} kg of oxygen every hour - about {1} kg per sol, more than the whole crew breathes.\n\nDecide quickly: every hour of waiting costs oxygen.",
                    LeakKgPerHour.ToString("0.0"), (LeakKgPerHour * cfg.hoursPerSol).ToString("0")),
                ScienceFact = L.T("The International Space Station has had slow air leaks that crews spent many months tracking down. A spacecraft is a sealed bubble: every kilogram of air that escapes must be replaced."),
                Severity = AdvisorSeverity.Critical
            };
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Patch the leak from outside"),
                Description = L.T("Use 10 materials and 2 hours of outdoor work at the landing module. The leak continues until the patch is finished."),
                CostText = L.T("10 materials, 2 h outside (radiation dose), oxygen lost until done."),
                Consequence = L.T("The crack was patched from outside."),
                Lesson = L.T("Fixing the cause of a problem takes time and resources, but stops the loss for good."),
                IsAvailable = s => s.Resources.Has(ResourceType.Materials, 10),
                UnavailableReason = L.T("Needs 10 materials"),
                Apply = s =>
                {
                    s.Resources.TryConsume(ResourceType.Materials, 10);
                    s.Production.AddTask(new EvaTask { Name = L.T("Patch the oxygen leak"), HoursRemaining = 2, Target = LanderState(), OnComplete = x => { LeakActive = false; } });
                }
            });
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Seal off the damaged section"),
                Description = L.T("Close the hatches now. The leak stops at once, but the air in that section is lost and the crew is crowded into less space."),
                CostText = L.T("8 kg of oxygen lost now, crew health -8."),
                Consequence = L.T("The damaged section was sealed off immediately."),
                Lesson = L.T("Isolating a damaged area is fast and safe, but it gives up space and resources for good."),
                Apply = s =>
                {
                    LeakActive = false;
                    s.Resources.ConsumeUpTo(ResourceType.Oxygen, 8f);
                    s.Crew.ApplyHealthChange(-8f);
                }
            });
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Keep working and hope it seals"),
                Description = L.T("Do nothing for now. Leaks like this often clog with frost and dust, but it may take most of a sol."),
                CostText = L.T("About 10 kg of oxygen lost over the next 20 hours."),
                Consequence = L.T("The leak was left running until it sealed itself."),
                Lesson = L.T("Hoping a problem fixes itself can work, but you pay for it with your safety margin."),
                Apply = s => { LeakHoursLeft = 20; }
            });
            return e;
        }

        MissionEvent CreateCommsFailure()
        {
            CommsFailureOccurred = true;
            CommsDown = true;
            CommsHoursLeft = 0;
            var e = new MissionEvent
            {
                Id = "comms_failure",
                Title = L.T("Communications failure"),
                Body = L.T("The main antenna has stopped working. Without it, Mission Control on Earth cannot send advice, and the Mission Advisor goes silent.\n\nHow will you handle it?"),
                ScienceFact = L.T("Mars rovers send most of their data through relay orbiters. When the Sun is between Earth and Mars (solar conjunction), NASA stops sending commands for about two weeks and the rovers work on their own."),
                Severity = AdvisorSeverity.Warning
            };
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Repair the antenna"),
                Description = L.T("Use 10 materials and 3 hours of outdoor work at the landing module. Contact returns when the repair is done."),
                CostText = L.T("10 materials, 3 h outside (radiation dose)."),
                Consequence = L.T("The antenna was repaired outside."),
                Lesson = L.T("Communication is a lifeline: without it, every decision falls on the crew alone."),
                IsAvailable = s => s.Resources.Has(ResourceType.Materials, 10),
                UnavailableReason = L.T("Needs 10 materials"),
                Apply = s =>
                {
                    s.Resources.TryConsume(ResourceType.Materials, 10);
                    s.Production.AddTask(new EvaTask { Name = L.T("Repair the antenna"), HoursRemaining = 3, Target = LanderState(), OnComplete = x => { CommsDown = false; } });
                }
            });
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Switch on the backup transmitter"),
                Description = L.T("Contact returns right away, but the old backup transmitter drains 12 kWh of battery energy every sol for 3 sols."),
                CostText = L.T("12 kWh of battery energy per sol for 3 sols."),
                Consequence = L.T("The backup transmitter kept contact with Earth, at an energy cost."),
                Lesson = L.T("Backup systems keep you safe, but they also use resources."),
                Apply = s => { CommsDown = false; backupTransmitterSols = 3; s.Resources.ConsumeUpTo(ResourceType.Energy, 12f); }
            });
            e.Choices.Add(new EventChoice
            {
                Label = L.T("Work without Earth for 3 sols"),
                Description = L.T("Save materials and energy. The Mission Advisor stays silent for 3 sols - you must read the gauges yourself."),
                CostText = L.T("No advice from Mission Control for 3 sols."),
                Consequence = L.T("The crew worked without contact with Earth."),
                Lesson = L.T("Far from Earth, crews must be able to make decisions on their own."),
                Apply = s => { CommsHoursLeft = 3 * cfg.hoursPerSol; }
            });
            return e;
        }
    }
}
