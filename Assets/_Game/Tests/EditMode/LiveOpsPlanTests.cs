using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 06.3 live-event plan (launch month, maintenance, regional time) and PHASE 06.7 culture-independent formatting.</summary>
    public sealed class LiveOpsPlanTests
    {
        private const long Day = 86400;
        private const long Launch = 1796601600; // 2026-12-07 00:00 UTC (a Monday)
        private const long FirstMaintenance = 1796698800; // 2026-12-08 03:00 UTC

        private static LiveOpsDef Shipped => LiveOpsDef.Load();
        private static List<EventDefinition> Events => EventCatalog.Load();

        // ---------------------------------------------------------------- data

        [Test]
        public void ShippedLiveOps_IsValidAndLocalized()
        {
            string json = Resources.Load<TextAsset>(LiveOpsDef.ResourcesName).text;
            Assert.IsEmpty(LiveDataValidator.ValidateLiveOps(json));
            LiveOpsDef def = Shipped;
            Assert.AreEqual(Launch, def.launchUtc);
            Assert.AreEqual(30, def.launchDays);
            Assert.GreaterOrEqual(def.regions.Count, 3);
            Assert.IsTrue(def.maintenance.All(m => Loc.Has(m.noteKey)));
        }

        [Test]
        public void LiveOpsParse_DropsBrokenEntriesAndKeepsDefaults()
        {
            LiveOpsDef def = LiveOpsDef.Parse(@"{ ""launchDays"": 999, ""regions"": [ { ""id"": """", ""utcOffsetMinutes"": 60 }, { ""id"": ""x"", ""utcOffsetMinutes"": 5000 }, { ""id"": ""ok"", ""utcOffsetMinutes"": 60 } ],
              ""maintenance"": [ { ""id"": ""short"", ""startUtc"": 100, ""durationMinutes"": 120, ""repeatDays"": 0 }, { ""id"": ""second"", ""startUtc"": 100, ""durationMinutes"": 120, ""repeatDays"": 0 },
                                 { ""id"": ""bad"", ""startUtc"": 100, ""durationMinutes"": 2000 }, { ""id"": ""tight"", ""startUtc"": 100, ""durationMinutes"": 1440, ""repeatDays"": 1 } ] }");
            Assert.AreEqual(30, def.launchDays, "an out-of-range value falls back to 30");
            CollectionAssert.AreEqual(new[] { "ok" }, def.regions.Select(r => r.id));
            CollectionAssert.AreEqual(new[] { "short", "second" }, def.maintenance.Select(m => m.id), "too long and non-gapped repeating windows are dropped");
            Assert.IsEmpty(LiveOpsDef.Parse("").regions);
            Assert.IsNotEmpty(LiveDataValidator.ValidateLiveOps(""));
        }

        // ---------------------------------------------------------------- launch month

        [Test]
        public void LaunchMonth_HasThirtyDaysAndPassesEveryRule()
        {
            List<PlanDay> plan = LiveOpsPlan.BuildLaunchMonth(Events, Shipped);
            Assert.AreEqual(30, plan.Count);
            Assert.AreEqual(Launch, plan[0].startUtc);
            Assert.IsEmpty(LiveOpsPlan.Check(plan, Shipped));
            Assert.IsTrue(plan.All(d => d.active.Count >= LiveOpsPlan.MinActiveEventsPerDay));
        }

        [Test]
        public void LaunchMonth_RedAlertRunsEveryOtherDayAndWeeklyMaintenanceHitsFiveDays()
        {
            List<PlanDay> plan = LiveOpsPlan.BuildLaunchMonth(Events, Shipped);
            int alerts = plan.Count(d => d.starting.Any(r => r.definition.id == RedAlertService.EventId));
            Assert.AreEqual(15, alerts);
            Assert.AreEqual(5, plan.Count(d => d.maintenance.Count > 0), "Tuesday 03:00 UTC on days 2, 9, 16, 23 and 30");
            Assert.IsTrue(plan[1].maintenance.Count == 1 && plan[1].maintenance[0].start == FirstMaintenance);
        }

        [Test]
        public void Check_ReportsEmptyDaysAndStartsInsideMaintenance()
        {
            var def = new LiveOpsDef { launchUtc = Launch, launchDays = 3 };
            def.maintenance.Add(new MaintenanceDef { id = "m", startUtc = Launch + 3600, durationMinutes = 120 });
            var one = new EventDefinition { id = "solo", counter = "c", anchorUtc = Launch + 4000, durationHours = 2, claimHours = 1 }; // starts inside the window
            List<PlanDay> plan = LiveOpsPlan.BuildLaunchMonth(new[] { one }, def);
            List<string> problems = LiveOpsPlan.Check(plan, def);
            Assert.IsTrue(problems.Any(p => p.Contains("starts inside maintenance")));
            Assert.IsTrue(problems.Any(p => p.Contains("Day 3") && p.Contains("active event")), "day 3 has no event at all");
        }

        [Test]
        public void Runs_MatchTheEventServiceCalendar()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            TestWorld world = TestWorld.Create();
            try
            {
                ProgressTracker.Ensure(world.Data);
                var tracker = new ProgressTracker(world.Data, world.Wallet, () => { });
                world.Clock.Now = Launch;
                var service = new EventService(world.Data, tracker, Events, () => world.Clock.Now, () => { });
                long to = Launch + 30 * Day;
                var expected = service.GetCalendar(Launch, to).Select(e => e.instanceId).OrderBy(x => x).ToList();
                var actual = LiveOpsPlan.Runs(Events, Launch, to).Select(r => r.InstanceId).OrderBy(x => x).ToList();
                CollectionAssert.AreEqual(expected, actual);
                tracker.Dispose();
            }
            finally { GameStats.ClearAll(); PlayerPower.ClearSources(); world.Cleanup(); }
        }

        // ---------------------------------------------------------------- maintenance

        [Test]
        public void Maintenance_WindowIsHalfOpenAndNextOneIsFound()
        {
            LiveOpsDef def = Shipped;
            Assert.IsFalse(LiveOpsPlan.InMaintenance(def, FirstMaintenance - 1));
            Assert.IsTrue(LiveOpsPlan.InMaintenance(def, FirstMaintenance));
            Assert.IsTrue(LiveOpsPlan.InMaintenance(def, FirstMaintenance + 3599));
            Assert.IsFalse(LiveOpsPlan.InMaintenance(def, FirstMaintenance + 3600));
            Assert.IsTrue(LiveOpsPlan.InMaintenance(def, FirstMaintenance + 7 * Day + 60), "it repeats weekly");

            MaintenanceSpan? next = LiveOpsPlan.NextOrCurrent(def, FirstMaintenance + 3600);
            Assert.IsTrue(next.HasValue);
            Assert.AreEqual(FirstMaintenance + 7 * Day, next.Value.start);
            Assert.IsNull(LiveOpsPlan.NextOrCurrent(new LiveOpsDef(), Launch));
        }

        [Test]
        public void Compensation_ExtendsAnEventByTheTimeLost()
        {
            var run = new EventRun { definition = new EventDefinition { id = "e" }, start = Launch, end = Launch + 48 * 3600 };
            var weekly = new List<MaintenanceSpan> { new MaintenanceSpan { start = FirstMaintenance, end = FirstMaintenance + 3600 } };
            Assert.AreEqual(run.end + 3600, LiveOpsPlan.CompensatedEnd(run, weekly), "one planned hour is added");

            // An unplanned 4 hour outage that begins inside the extended tail still counts.
            var tail = new List<MaintenanceSpan>(weekly) { new MaintenanceSpan { start = run.end + 1800, end = run.end + 1800 + 4 * 3600 } };
            long end = LiveOpsPlan.CompensatedEnd(run, tail);
            Assert.AreEqual(run.end + 3600 + 4 * 3600, end);

            Assert.AreEqual(run.end, LiveOpsPlan.CompensatedEnd(run, new List<MaintenanceSpan>()), "no maintenance, no change");
            var outside = new List<MaintenanceSpan> { new MaintenanceSpan { start = run.end + 10 * 3600, end = run.end + 11 * 3600 } };
            Assert.AreEqual(run.end, LiveOpsPlan.CompensatedEnd(run, outside));
        }

        // ---------------------------------------------------------------- regional time

        [Test]
        public void RegionalStarts_ShowTheLocalHourOfEveryRegion()
        {
            EventDefinition alert = Events.Find(e => e.id == RedAlertService.EventId);
            EventRun run = LiveOpsPlan.Runs(new[] { alert }, Launch, Launch + Day).First(r => r.start >= Launch);
            Assert.AreEqual(Launch + 12 * 3600, run.start, "red alert starts at 12:00 UTC on the first launch day");
            string turkish = LiveOpsPlan.RegionalStarts(run, Shipped, Language.Turkish);
            StringAssert.Contains("Türkiye 15:00", turkish);
            StringAssert.Contains("Avrupa 13:00", turkish);
            StringAssert.Contains("ABD Doğu 07:00", turkish);
            StringAssert.Contains("Güneydoğu Asya 19:00", turkish);
            string english = LiveOpsPlan.RegionalStarts(run, Shipped, Language.English);
            StringAssert.Contains("Turkey 3:00 PM", english);
            StringAssert.Contains("US East 7:00 AM", english);
        }

        // ---------------------------------------------------------------- formatting (06.7)

        [Test]
        public void LocaleFormat_DatesAndTimesFollowTheLanguageNotTheDeviceCulture()
        {
            long t = FirstMaintenance; // 2026-12-08 03:00 UTC
            Assert.AreEqual("08.12.2026", LocaleFormat.Date(t, 180, Language.Turkish));
            Assert.AreEqual("Dec 8, 2026", LocaleFormat.Date(t, 180, Language.English));
            Assert.AreEqual("06:00", LocaleFormat.Time(t, 180, Language.Turkish));
            Assert.AreEqual("6:00 AM", LocaleFormat.Time(t, 180, Language.English));
            Assert.AreEqual("08.12 06:00", LocaleFormat.ShortDateTime(t, 180, Language.Turkish));
            Assert.AreEqual("Dec 8, 6:00 AM", LocaleFormat.ShortDateTime(t, 180, Language.English));
            Assert.AreEqual("07.12 22:00", LocaleFormat.ShortDateTime(t, -300, Language.Turkish), "a negative offset moves to the previous day");
            Assert.AreEqual("12:05 AM", LocaleFormat.Time(Launch + 300, 0, Language.English), "midnight is 12 AM");
            Assert.AreEqual("12:30 PM", LocaleFormat.Time(Launch + 12 * 3600 + 1800, 0, Language.English), "noon is 12 PM");
            Assert.AreEqual("07.12 03:00 → 08.12 03:00", LocaleFormat.Range(Launch, Launch + Day, 180, Language.Turkish));
        }

        [Test]
        public void LocaleFormat_OffsetLabelsNumbersAndMoney()
        {
            Assert.AreEqual("UTC", LocaleFormat.OffsetLabel(0));
            Assert.AreEqual("UTC+3", LocaleFormat.OffsetLabel(180));
            Assert.AreEqual("UTC-5", LocaleFormat.OffsetLabel(-300));
            Assert.AreEqual("UTC+5:30", LocaleFormat.OffsetLabel(330));
            Assert.AreEqual("UTC-9:30", LocaleFormat.OffsetLabel(-570));

            Assert.AreEqual("1.234.567", LocaleFormat.Number(1234567, Language.Turkish));
            Assert.AreEqual("1,234,567", LocaleFormat.Number(1234567, Language.English));
            Assert.AreEqual("0", LocaleFormat.Number(0, Language.English));
            Assert.AreEqual("999", LocaleFormat.Number(999, Language.Turkish));
            Assert.AreEqual("-1.000", LocaleFormat.Number(-1000, Language.Turkish));

            Assert.AreEqual("₺49,99", LocaleFormat.Money(49.99m, "TRY", Language.Turkish));
            Assert.AreEqual("$4.99", LocaleFormat.Money(4.99m, "USD", Language.English));
            Assert.AreEqual("1.234,50 EUR", LocaleFormat.Money(1234.5m, "EUR", Language.Turkish), "the UI font has no euro glyph, so the code is written out");
            Assert.AreEqual("3.00 CHF", LocaleFormat.Money(3m, "chf", Language.English));
        }
    }
}
