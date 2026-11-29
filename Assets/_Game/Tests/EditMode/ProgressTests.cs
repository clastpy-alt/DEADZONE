using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 06: counters, quests, daily rewards, data-driven events, calendar and the commander profile.</summary>
    public sealed class ProgressTests
    {
        private const long Day = 86400;

        private TestWorld world;
        private ProgressTracker tracker;
        private QuestService quests;
        private DailyRewardService daily;
        private EventService events;
        private ProfileService profile;

        private static string EventsJson(string extra = "") => @"{ ""events"": [
          { ""id"": ""hunt"", ""kind"": ""hunt"", ""nameTr"": ""Av"", ""nameEn"": ""Hunt"", ""counter"": ""zombies_killed"", ""pointsPerUnit"": 2,
            ""anchorUtc"": " + (TestWorld.StartTime + 3600) + @", ""durationHours"": 24, ""claimHours"": 12, ""repeatDays"": 7,
            ""milestones"": [ { ""points"": 20, ""rewards"": [ { ""resource"": ""Gold"", ""amount"": 100 } ] },
                              { ""points"": 100, ""rewards"": [ { ""resource"": ""Diamonds"", ""amount"": 5 } ] } ] },
          { ""id"": ""once"", ""kind"": ""power"", ""nameTr"": ""Tek"", ""nameEn"": ""Once"", ""counter"": ""battles_won"", ""pointsPerUnit"": 1,
            ""anchorUtc"": " + (TestWorld.StartTime + 100 * Day) + @", ""durationHours"": 10, ""claimHours"": 10, ""repeatDays"": 0,
            ""milestones"": [ { ""points"": 1, ""rewards"": [ { ""resource"": ""Steel"", ""amount"": 50 } ] } ] }" + extra + @" ] }";

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            Wire(EventsJson());
        }

        private void Wire(string eventsJson)
        {
            tracker?.Dispose();
            ProgressTracker.Ensure(world.Data);
            tracker = new ProgressTracker(world.Data, world.Wallet, () => { });
            quests = new QuestService(world.Data, tracker, () => world.Clock.Now, () => { });
            var itemDb = ScriptableObject.CreateInstance<Deadzone.Inventory.ItemDatabase>();
            itemDb.definitions.Add(new Deadzone.Inventory.ItemDefinition
            {
                itemId = Deadzone.Heroes.HeroProgressionService.AbilityBookId,
                maxStack = 9999
            });
            quests.Inventory = new Deadzone.Inventory.InventoryService(world.Data, itemDb, world.Wallet, null, world.Upgrades, () => { });

            daily = new DailyRewardService(world.Data, tracker, () => world.Clock.Now, () => { });
            events = new EventService(world.Data, tracker, EventCatalog.Parse(eventsJson), () => world.Clock.Now, () => { });
            profile = new ProfileService(world.Data, tracker, () => new PowerBreakdown { buildings = 100, heroes = 500, troops = 300, research = 50, headquarters = 25 }, () => 120, () => { });
        }

        [TearDown]
        public void TearDown()
        {
            tracker.Dispose();
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world.Cleanup();
        }

        private void NextDay() => world.Clock.Advance(Day);

        // ---------------------------------------------------------------- tracker

        [Test]
        public void Tracker_CountsReportsAndIgnoresInvalidAmounts()
        {
            GameStats.Add(StatKeys.TroopsTrained, 5);
            GameStats.Add(StatKeys.TroopsTrained, 0);
            GameStats.Add(StatKeys.TroopsTrained, -3);
            tracker.Add("", 4);
            Assert.AreEqual(5, tracker.Get(StatKeys.TroopsTrained));
            tracker.Max(StatKeys.PowerPeak, 100);
            tracker.Max(StatKeys.PowerPeak, 40);
            Assert.AreEqual(100, tracker.Get(StatKeys.PowerPeak));
        }

        [Test]
        public void Tracker_StopsListeningAfterDispose()
        {
            tracker.Dispose();
            GameStats.Add(StatKeys.BattlesWon, 3);
            Assert.AreEqual(0, tracker.Get(StatKeys.BattlesWon));
        }

        [Test]
        public void Tracker_RewardsNeedRoomAndAreNeverLost()
        {
            long capacity = world.Wallet.GetCapacity(ResourceType.Gold);
            world.Set(ResourceType.Gold, capacity - 5);
            var rewards = new List<ResourceAmount> { new ResourceAmount { type = ResourceType.Gold, amount = 10 } };
            Assert.IsFalse(tracker.CanReceive(rewards));
            Assert.IsFalse(tracker.CanReceive(new List<ResourceAmount> { new ResourceAmount { type = ResourceType.Gold, amount = 0 } }));
            world.Set(ResourceType.Gold, 0);
            Assert.IsTrue(tracker.CanReceive(rewards));
        }

        [Test]
        public void RealServicesReportToTheTracker()
        {
            var troops = new TroopService(world.Data, world.Wallet, world.Clock, type => type == BuildingType.Barracks || type == BuildingType.Headquarters ? 1 : 0, 80, 1, () => { });
            world.Set(ResourceType.Food, 10_000);
            world.Set(ResourceType.Steel, 10_000);
            Assert.AreEqual(TrainBlockReason.None, troops.Train("recruit_t1", 5));
            world.Clock.Advance(1000);
            troops.CompleteFinished();
            Assert.AreEqual(5, tracker.Get(StatKeys.TroopsTrained));
            GameEventsRaiseConstruction();
            Assert.AreEqual(1, tracker.Get(StatKeys.BuildingUpgrades));
        }

        private static void GameEventsRaiseConstruction() => Deadzone.Core.GameEvents.RaiseConstructionCompleted("hq", 2);

        // ---------------------------------------------------------------- quests

        [Test]
        public void Catalog_IsConsistent()
        {
            Assert.AreEqual(QuestCatalog.All.Count, QuestCatalog.All.Select(q => q.id).Distinct().Count());
            Assert.IsTrue(QuestCatalog.All.All(q => q.target > 0 && q.rewards.Count > 0 && q.rewards.All(r => r.amount > 0)));
            Assert.IsTrue(QuestCatalog.All.Where(q => q.requires != null).All(q => QuestCatalog.Get(q.requires) != null));
            foreach (QuestCategory c in System.Enum.GetValues(typeof(QuestCategory)))
                Assert.IsTrue(QuestCatalog.All.Any(q => q.category == c), c.ToString());
        }

        [Test]
        public void Quest_ProgressComesFromRealCountersAndClaimsOnce()
        {
            QuestDefinition q = QuestCatalog.Get("main_1");
            Assert.AreEqual(QuestClaimResult.NotComplete, quests.Claim("main_1"));
            tracker.Add(StatKeys.BuildingUpgrades, 2);
            Assert.AreEqual(2, quests.View(q).progress);
            Assert.AreEqual(QuestClaimResult.NotComplete, quests.Claim("main_1"));

            tracker.Add(StatKeys.BuildingUpgrades, 5);
            long gold = world.Get(ResourceType.Gold);
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("main_1"));
            Assert.AreEqual(gold + q.rewards[0].amount, world.Get(ResourceType.Gold));
            Assert.AreEqual(QuestClaimResult.AlreadyClaimed, quests.Claim("main_1"));
            Assert.AreEqual(gold + q.rewards[0].amount, world.Get(ResourceType.Gold));
            Assert.AreEqual(QuestClaimResult.UnknownQuest, quests.Claim("ghost"));
        }

        [Test]
        public void Quest_ChainsStayLockedUntilThePreviousOneIsClaimed()
        {
            tracker.Add(StatKeys.TroopsTrained, 500);
            Assert.IsTrue(quests.View(QuestCatalog.Get("main_2")).locked);
            Assert.AreEqual(QuestClaimResult.Locked, quests.Claim("main_2"));
            tracker.Add(StatKeys.BuildingUpgrades, 3);
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("main_1"));
            Assert.IsFalse(quests.View(QuestCatalog.Get("main_2")).locked);
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("main_2"));
        }

        [Test]
        public void Quest_ClaimIsRefusedWhenTheRewardDoesNotFit()
        {
            tracker.Add(StatKeys.BuildingUpgrades, 3);
            world.Set(ResourceType.Gold, world.Wallet.GetCapacity(ResourceType.Gold));
            Assert.AreEqual(QuestClaimResult.NoRoom, quests.Claim("main_1"));
            world.Set(ResourceType.Gold, 0);
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("main_1"));
        }

        [Test]
        public void DailyQuests_RestartEachUtcDayAndCountOnlyNewProgress()
        {
            tracker.Add(StatKeys.BattlesWon, 10); // before the quest is first seen: not counted for the daily quest
            quests.Refresh();
            QuestDefinition q = QuestCatalog.Get("daily_battles");
            Assert.AreEqual(0, quests.View(q).progress);
            tracker.Add(StatKeys.BattlesWon, 3);
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("daily_battles"));
            Assert.AreEqual(QuestClaimResult.AlreadyClaimed, quests.Claim("daily_battles"));

            NextDay();
            quests.Refresh();
            Assert.IsFalse(quests.View(q).claimed);
            Assert.AreEqual(0, quests.View(q).progress);
            tracker.Add(StatKeys.BattlesWon, 3);
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("daily_battles"));
        }

        [Test]
        public void WeeklyQuests_KeepProgressAcrossDaysAndResetOnMonday()
        {
            quests.Refresh();
            tracker.Add(StatKeys.ZombiesKilled, 100);
            long monday = (ProgressTracker.WeekIndex(world.Clock.Now) + 1) * 7 * Day - 3 * Day; // next Monday 00:00 UTC
            world.Clock.Now = monday - 1;
            quests.Refresh();
            Assert.AreEqual(100, quests.View(QuestCatalog.Get("weekly_kill")).progress, "same week");
            world.Clock.Now = monday;
            quests.Refresh();
            Assert.AreEqual(0, quests.View(QuestCatalog.Get("weekly_kill")).progress, "new week");
        }

        [Test]
        public void Achievement_GrantsATitleOnce()
        {
            tracker.Add(StatKeys.ZombiesKilled, 1000);
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("ach_zombies"));
            CollectionAssert.Contains(world.Data.progress.profile.unlockedTitles, "slayer");
            Assert.AreEqual(1, world.Data.progress.profile.unlockedTitles.Count);
            Assert.GreaterOrEqual(quests.ClaimableCount(), 0);
        }

        // ---------------------------------------------------------------- daily rewards

        [Test]
        public void DailyLogin_PaysOncePerDayAndBuildsAStreak()
        {
            daily.RegisterLogin(0);
            Assert.AreEqual(1, daily.NextLoginDay);
            long gold = world.Get(ResourceType.Gold);
            Assert.AreEqual(DailyClaimResult.Success, daily.ClaimLogin());
            Assert.AreEqual(DailyClaimResult.AlreadyClaimed, daily.ClaimLogin());
            Assert.AreEqual(gold + DailyRewardService.LoginRewards(1)[0].amount, world.Get(ResourceType.Gold));

            NextDay();
            Assert.AreEqual(2, daily.NextLoginDay);
            daily.ClaimLogin();
            NextDay();
            NextDay(); // a missed day breaks the streak
            Assert.AreEqual(1, daily.NextLoginDay);
        }

        [Test]
        public void DailyLogin_SeventhDayGivesDiamondsAndTheCycleRestarts()
        {
            for (int i = 0; i < 7; i++) { Assert.AreEqual(DailyClaimResult.Success, daily.ClaimLogin(), "day " + (i + 1)); if (i < 6) NextDay(); }
            Assert.IsTrue(DailyRewardService.LoginRewards(7).Any(r => r.type == ResourceType.Diamonds));
            NextDay();
            Assert.AreEqual(1, daily.NextLoginDay);
        }

        [Test]
        public void LoginDaysCountOncePerDay()
        {
            daily.RegisterLogin(0);
            daily.RegisterLogin(0);
            Assert.AreEqual(1, tracker.Get(StatKeys.LoginDays));
            NextDay();
            daily.RegisterLogin(world.Clock.Now - Day);
            Assert.AreEqual(2, tracker.Get(StatKeys.LoginDays));
        }

        [Test]
        public void DailyChest_OncePerDay()
        {
            Assert.AreEqual(DailyClaimResult.Success, daily.ClaimChest());
            Assert.AreEqual(DailyClaimResult.AlreadyClaimed, daily.ClaimChest());
            NextDay();
            Assert.AreEqual(DailyClaimResult.Success, daily.ClaimChest());
        }

        [Test]
        public void WeeklyReward_NeedsFiveLoginDaysAndPaysOncePerWeek()
        {
            long monday = (ProgressTracker.WeekIndex(world.Clock.Now) + 1) * 7 * Day - 3 * Day;
            world.Clock.Now = monday;
            for (int i = 0; i < 4; i++) { daily.RegisterLogin(world.Clock.Now - Day); NextDay(); }
            Assert.AreEqual(DailyClaimResult.NotAvailable, daily.ClaimWeekly());
            daily.RegisterLogin(world.Clock.Now - Day);
            Assert.AreEqual(5, daily.WeeklyLogins);
            Assert.AreEqual(DailyClaimResult.Success, daily.ClaimWeekly());
            Assert.AreEqual(DailyClaimResult.AlreadyClaimed, daily.ClaimWeekly());
        }

        [Test]
        public void NewPlayerReward_IsOneTimeAndOnlyInTheFirstWeek()
        {
            Assert.AreEqual(DailyClaimResult.NotAvailable, daily.ClaimNewPlayer(), "no login seen yet");
            daily.RegisterLogin(0);
            Assert.AreEqual(DailyClaimResult.Success, daily.ClaimNewPlayer());
            Assert.AreEqual(DailyClaimResult.AlreadyClaimed, daily.ClaimNewPlayer());

            world = TestWorld.Create();
            Wire(EventsJson());
            daily.RegisterLogin(0);
            for (int i = 0; i < DailyRewardService.NewPlayerDays; i++) NextDay();
            Assert.AreEqual(DailyClaimResult.NotAvailable, daily.ClaimNewPlayer(), "the first week is over");
        }

        [Test]
        public void ReturnReward_AppearsAfterALongAbsenceAndPaysOnce()
        {
            daily.RegisterLogin(world.Clock.Now - 3 * Day);
            Assert.IsFalse(daily.CanClaimReturn);
            NextDay();
            daily.RegisterLogin(world.Clock.Now - 8 * Day);
            Assert.IsTrue(daily.CanClaimReturn);
            Assert.AreEqual(DailyClaimResult.Success, daily.ClaimReturn());
            Assert.AreEqual(DailyClaimResult.NotAvailable, daily.ClaimReturn());
        }

        [Test]
        public void DailyRewards_RefuseWhenTheWalletIsFullAndKeepTheClaimAvailable()
        {
            world.Set(ResourceType.Gold, world.Wallet.GetCapacity(ResourceType.Gold));
            Assert.AreEqual(DailyClaimResult.NoRoom, daily.ClaimLogin());
            world.Set(ResourceType.Gold, 0);
            Assert.AreEqual(DailyClaimResult.Success, daily.ClaimLogin());
        }

        // ---------------------------------------------------------------- events

        [Test]
        public void EventCatalog_ParsesValidDataAndDropsBrokenEntries()
        {
            string bad = @", { ""id"": ""hunt"", ""counter"": ""x"", ""durationHours"": 5 },
                             { ""id"": ""nocounter"", ""durationHours"": 5 },
                             { ""id"": ""zero"", ""counter"": ""x"", ""durationHours"": 0 },
                             { ""id"": ""overlap"", ""counter"": ""x"", ""durationHours"": 72, ""repeatDays"": 1 }";
            List<EventDefinition> list = EventCatalog.Parse(EventsJson(bad));
            CollectionAssert.AreEqual(new[] { "hunt", "once" }, list.Select(d => d.id));
            Assert.IsEmpty(EventCatalog.Parse(""));
            Assert.IsEmpty(EventCatalog.Parse("{}"));
        }

        [Test]
        public void ShippedEventFile_HasTwelveEventsIncludingRedAlert()
        {
            List<EventDefinition> shipped = EventCatalog.Load();
            Assert.AreEqual(12, shipped.Count);
            Assert.IsTrue(shipped.Any(d => d.id == "red_alert" && d.counter == StatKeys.RedAlertWaves));
            Assert.IsTrue(shipped.All(d => d.milestones.Count >= 3 && !string.IsNullOrEmpty(d.nameTr) && !string.IsNullOrEmpty(d.nameEn)));
            Assert.IsTrue(shipped.All(d => d.counter != null));
        }

        [Test]
        public void Event_GoesUpcomingActiveRewardAvailableAndExpired()
        {
            EventInstance hunt() => events.GetInstances().First(e => e.definition.id == "hunt" && e.instanceId == "hunt#0");
            Assert.AreEqual(EventStatus.Upcoming, hunt().status);
            Assert.AreEqual(3600, events.SecondsUntil(hunt()));

            world.Clock.Advance(3600);
            Assert.AreEqual(EventStatus.Active, hunt().status);
            GameStats.Add(StatKeys.ZombiesKilled, 15); // 30 points
            Assert.AreEqual(30, hunt().points);
            Assert.AreEqual(1, hunt().reachedMilestones);

            world.Clock.Advance(24 * 3600);
            Assert.AreEqual(EventStatus.RewardAvailable, hunt().status);
            Assert.AreEqual(12 * 3600, events.SecondsUntil(hunt()));
            Assert.AreEqual(EventClaimResult.Success, events.Claim("hunt#0", 0));
            Assert.AreEqual(EventStatus.Completed, hunt().status);

            world.Clock.Advance(12 * 3600);
            Assert.AreEqual(EventStatus.Expired, events.GetCalendar(TestWorld.StartTime, TestWorld.StartTime + 30 * Day).First(e => e.instanceId == "hunt#0").status);
        }

        [Test]
        public void Event_PointsCountOnlyProgressAfterTheStartAndFreezeAtTheEnd()
        {
            GameStats.Add(StatKeys.ZombiesKilled, 50); // before the event
            world.Clock.Advance(3600);
            events.Observe();
            GameStats.Add(StatKeys.ZombiesKilled, 10);
            Assert.AreEqual(20, events.GetInstances().First(e => e.instanceId == "hunt#0").points);

            world.Clock.Advance(24 * 3600 - 1);
            events.Observe();
            long frozen = events.GetInstances().First(e => e.instanceId == "hunt#0").points;
            GameStats.Add(StatKeys.ZombiesKilled, 100);
            world.Clock.Advance(10);
            Assert.AreEqual(frozen, events.GetInstances().First(e => e.instanceId == "hunt#0").points, "kills after the end do not count");
        }

        [Test]
        public void Event_MilestoneClaimRulesAreEnforced()
        {
            world.Clock.Advance(3600);
            events.Observe();
            Assert.AreEqual(EventClaimResult.NotReached, events.Claim("hunt#0", 0));
            GameStats.Add(StatKeys.ZombiesKilled, 10); // 20 points
            Assert.AreEqual(EventClaimResult.NotReached, events.Claim("hunt#0", 1));
            Assert.AreEqual(EventClaimResult.UnknownMilestone, events.Claim("hunt#0", 5));
            Assert.AreEqual(EventClaimResult.UnknownEvent, events.Claim("ghost#0", 0));
            Assert.AreEqual(EventClaimResult.UnknownEvent, events.Claim("hunt#x", 0));
            Assert.AreEqual(EventClaimResult.NotClaimable, events.Claim("hunt#3", 0), "a future run");

            long gold = world.Get(ResourceType.Gold);
            Assert.AreEqual(EventClaimResult.Success, events.Claim("hunt#0", 0));
            Assert.AreEqual(EventClaimResult.AlreadyClaimed, events.Claim("hunt#0", 0));
            Assert.AreEqual(gold + 100, world.Get(ResourceType.Gold));
            Assert.AreEqual(0, events.ClaimableCount());
        }

        [Test]
        public void Event_RewardsCannotBeClaimedAfterTheClaimWindow()
        {
            world.Clock.Advance(3600);
            events.Observe();
            GameStats.Add(StatKeys.ZombiesKilled, 10);
            world.Clock.Advance(24 * 3600 + 12 * 3600 + 1);
            Assert.AreEqual(EventClaimResult.NotClaimable, events.Claim("hunt#0", 0));
        }

        [Test]
        public void Event_FullWalletKeepsTheMilestoneClaimable()
        {
            world.Clock.Advance(3600);
            events.Observe();
            GameStats.Add(StatKeys.ZombiesKilled, 10);
            world.Set(ResourceType.Gold, world.Wallet.GetCapacity(ResourceType.Gold));
            Assert.AreEqual(EventClaimResult.NoRoom, events.Claim("hunt#0", 0));
            world.Set(ResourceType.Gold, 0);
            Assert.AreEqual(EventClaimResult.Success, events.Claim("hunt#0", 0));
        }

        [Test]
        public void RepeatingEvent_StartsANewRunWithFreshPointsAndRewards()
        {
            world.Clock.Advance(3600);
            events.Observe();
            GameStats.Add(StatKeys.ZombiesKilled, 10);
            events.Claim("hunt#0", 0);

            world.Clock.Advance(7 * Day);
            events.Observe();
            EventInstance second = events.GetInstances().First(e => e.instanceId == "hunt#1");
            Assert.AreEqual(EventStatus.Active, second.status);
            Assert.AreEqual(0, second.points);
            GameStats.Add(StatKeys.ZombiesKilled, 10);
            Assert.AreEqual(EventClaimResult.Success, events.Claim("hunt#1", 0), "a new run has its own rewards");
        }

        [Test]
        public void Calendar_ListsRunsOfEveryStatusInAWindow()
        {
            long t = world.Clock.Now;
            List<EventInstance> month = events.GetCalendar(t, t + 30 * Day);
            Assert.AreEqual(5, month.Count(e => e.definition.id == "hunt"));
            Assert.AreEqual(0, month.Count(e => e.definition.id == "once"), "the single run is far in the future");
            List<EventInstance> far = events.GetCalendar(t + 90 * Day, t + 120 * Day);
            Assert.AreEqual(1, far.Count(e => e.definition.id == "once"));
            Assert.IsTrue(month.Zip(month.Skip(1), (a, b) => a.start <= b.start).All(ok => ok), "sorted by start");
            Assert.IsTrue(events.GetByStatus(EventStatus.Upcoming).Count > 0);
        }

        [Test]
        public void Events_AreDataDrivenAnotherDefinitionNeedsNoCode()
        {
            string extra = @", { ""id"": ""extra"", ""kind"": ""gather"", ""nameTr"": ""Ek"", ""nameEn"": ""Extra"", ""counter"": ""resources_gathered"", ""pointsPerUnit"": 1,
                ""anchorUtc"": " + (TestWorld.StartTime - 10) + @", ""durationHours"": 48, ""claimHours"": 1, ""repeatDays"": 0,
                ""milestones"": [ { ""points"": 5, ""rewards"": [ { ""resource"": ""Wood"", ""amount"": 7 } ] } ] }";
            Wire(EventsJson(extra));
            events.Observe();
            GameStats.Add(StatKeys.ResourcesGathered, 5);
            Assert.AreEqual(EventStatus.Active, events.GetInstances().First(e => e.instanceId == "extra#0").status);
            Assert.AreEqual(EventClaimResult.Success, events.Claim("extra#0", 0));
        }

        // ---------------------------------------------------------------- profile

        [Test]
        public void Profile_PowerCategoriesAddUpAndEquipmentIsSplitFromHeroes()
        {
            ProfilePower p = profile.GetPower();
            Assert.AreEqual(125, p.buildings);
            Assert.AreEqual(380, p.heroes);
            Assert.AreEqual(120, p.equipment);
            Assert.AreEqual(300, p.troops);
            Assert.AreEqual(50, p.research);
            Assert.AreEqual(975, p.Total);
        }

        [Test]
        public void Profile_FramesUnlockByPowerAndTitlesByAchievements()
        {
            Assert.IsFalse(profile.SetTitle("slayer"));
            Assert.IsTrue(profile.SetTitle(""));
            tracker.Add(StatKeys.ZombiesKilled, 1000);
            quests.Claim("ach_zombies");
            Assert.IsTrue(profile.SetTitle("slayer"));
            Assert.AreEqual("slayer", profile.Title);

            Assert.IsFalse(profile.SetFrame("gold"));
            Assert.IsTrue(profile.SetFrame("bronze"));
            tracker.Max(StatKeys.PowerPeak, ProfileService.GoldFramePower);
            profile.Refresh();
            CollectionAssert.IsSupersetOf(profile.UnlockedFrames, new[] { "bronze", "silver", "gold" });
            Assert.IsTrue(profile.SetFrame("gold"));
            Assert.AreEqual("gold", profile.Frame);
        }

        [Test]
        public void Profile_NameValidationAndStats()
        {
            Assert.IsFalse(profile.SetName("   "));
            Assert.IsFalse(profile.SetName(new string('x', ProfileService.MaxNameLength + 1)));
            Assert.IsTrue(profile.SetName("  Kaptan  "));
            Assert.AreEqual("Kaptan", profile.Name);
            GameStats.Add(StatKeys.BattlesWon, 4);
            GameStats.Add(StatKeys.ZombiesKilled, 40);
            ProfileStats s = profile.GetStats();
            Assert.AreEqual(4, s.battlesWon);
            Assert.AreEqual(40, s.zombiesKilled);
        }

        // ---------------------------------------------------------------- save

        [Test]
        public void Save_RoundTripKeepsEverything()
        {
            GameStats.Add(StatKeys.BattlesWon, 7);
            tracker.Add(StatKeys.BuildingUpgrades, 3);
            quests.Claim("main_1");
            daily.RegisterLogin(0);
            daily.ClaimLogin();
            world.Clock.Advance(3600);
            events.Observe();
            GameStats.Add(StatKeys.ZombiesKilled, 10);
            events.Claim("hunt#0", 0);
            profile.Refresh();

            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.AreEqual(7, copy.progress.counters.Find(c => c.key == StatKeys.BattlesWon).value);
            Assert.IsTrue(copy.progress.quests.Find(q => q.questId == "main_1").claimed);
            Assert.AreEqual(1, copy.progress.daily.streak);
            Assert.AreEqual(1, copy.progress.events.Find(e => e.instanceId == "hunt#0").claimedMilestones.Count);
            Assert.Contains("bronze", copy.progress.profile.unlockedFrames);
        }

        [Test]
        public void Migration_V9ToV10_AddsEmptyProgressAndKeepsEverything()
        {
            world.Data.progress = null;
            long food = world.Get(ResourceType.Food);
            SaveMigration.Migrate(world.Data, 9, TestWorld.StartTime);
            Assert.IsNotNull(world.Data.progress);
            Assert.AreEqual(0, world.Data.progress.counters.Count);
            Assert.AreEqual(-1, world.Data.progress.daily.lastLoginClaimDay);
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(15, SaveService.CurrentVersion);
        }

        [Test]
        public void Sanitize_RepairsBrokenProgressData()
        {
            ProgressSaveData p = world.Data.progress;
            p.counters.Add(new CounterData { key = "a", value = 5 });
            p.counters.Add(new CounterData { key = "a", value = 9 });
            p.counters.Add(new CounterData { key = "neg", value = -4 });
            p.counters.Add(new CounterData { key = "", value = 1 });
            p.quests.Add(new QuestStateData { questId = "ghost" });
            p.quests.Add(new QuestStateData { questId = "main_1" });
            p.quests.Add(new QuestStateData { questId = "main_1" });
            p.events.Add(new EventProgressData { instanceId = "" });
            p.events.Add(new EventProgressData { instanceId = "hunt#0", claimedMilestones = new List<int> { 0, 0, 1 } });
            p.daily.streak = -3;

            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);

            Assert.AreEqual(1, p.counters.Count);
            Assert.AreEqual(5, p.counters[0].value);
            Assert.AreEqual(1, p.quests.Count);
            Assert.AreEqual(1, p.events.Count);
            Assert.AreEqual(2, p.events[0].claimedMilestones.Count);
            Assert.AreEqual(0, p.daily.streak);
        }

        [Test]
        public void NextGoal_GuidesANewPlayerThroughTutorialThenMainStory()
        {
            Assert.AreEqual("tut_upgrade", quests.NextGoal().Value.definition.id);
            tracker.Add(StatKeys.BuildingUpgrades, 50);
            Assert.IsTrue(quests.NextGoal().Value.Claimable, "a finished goal waits to be claimed");
            quests.Claim("tut_upgrade");
            Assert.AreEqual("tut_train", quests.NextGoal().Value.definition.id);

            tracker.Add(StatKeys.TroopsTrained, 5000);
            tracker.Add(StatKeys.BattlesWon, 500);
            tracker.Add(StatKeys.ResourcesGathered, 500000);
            tracker.Add(StatKeys.ResearchCompleted, 50);
            tracker.Add(StatKeys.FuelRunsDelivered, 5);
            foreach (string id in new[] { "tut_train", "tut_battle", "main_1", "main_2", "main_3", "main_4", "main_5", "main_6" })
            {
                Assert.AreEqual(id, quests.NextGoal().Value.definition.id);
                Assert.AreEqual(QuestClaimResult.Success, quests.Claim(id), id);
            }
            Assert.IsFalse(quests.NextGoal().HasValue, "nothing left to guide");
        }
    }
}
