using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 06 events: daily Arms Race, Red Alert wave defense and data-driven radar tables.</summary>
    public sealed class EventsPhaseTests
    {
        private const long Day = 86400;

        private TestWorld world;
        private ProgressTracker tracker;
        private long dayStart;

        private static string ArmsJson(string extraSlice = "") => @"{ ""sliceHours"": 4, ""slices"": [
            { ""themeKey"": ""build"", ""counter"": ""building_upgrades"", ""pointsPerUnit"": 100, ""unitDivisor"": 1 },
            { ""themeKey"": ""gather"", ""counter"": ""resources_gathered"", ""pointsPerUnit"": 1, ""unitDivisor"": 50 }" + extraSlice + @" ],
          ""milestones"": [ { ""points"": 300, ""rewards"": [ { ""resource"": ""Gold"", ""amount"": 100 } ] },
                            { ""points"": 100, ""rewards"": [ { ""resource"": ""Steel"", ""amount"": 50 } ] } ] }";

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            dayStart = (TestWorld.StartTime / Day + 1) * Day;
            world.Clock.Now = dayStart;
            ProgressTracker.Ensure(world.Data);
            tracker = new ProgressTracker(world.Data, world.Wallet, () => { });
        }

        [TearDown]
        public void TearDown()
        {
            tracker.Dispose();
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world.Cleanup();
        }

        private ArmsRaceService Arms(string json) => new ArmsRaceService(world.Data, tracker, ArmsRaceDef.Parse(json), () => world.Clock.Now, () => { });

        // ---------------------------------------------------------------- arms race

        [Test]
        public void ArmsRaceData_IsParsedAndCleaned()
        {
            ArmsRaceDef def = ArmsRaceDef.Parse(ArmsJson(@", { ""themeKey"": ""bad"", ""counter"": """", ""pointsPerUnit"": 5 }, { ""themeKey"": ""zero"", ""counter"": ""x"", ""pointsPerUnit"": 0 }"));
            Assert.AreEqual(2, def.slices.Count);
            CollectionAssert.AreEqual(new long[] { 100, 300 }, def.milestones.Select(m => m.points), "milestones are sorted");
            Assert.AreEqual(4, ArmsRaceDef.Parse("{ \"sliceHours\": 99 }").sliceHours);
            Assert.IsEmpty(ArmsRaceDef.Parse("").slices);
            Assert.IsFalse(Arms("").Enabled);
        }

        [Test]
        public void ShippedArmsRace_HasSixThemedSlicesAndMilestones()
        {
            ArmsRaceDef def = ArmsRaceDef.Load();
            Assert.AreEqual(6, def.slices.Count);
            Assert.AreEqual(24, def.sliceHours * def.slices.Count, "the slices cover exactly one day");
            Assert.GreaterOrEqual(def.milestones.Count, 4);
            Assert.IsTrue(def.slices.All(s => Deadzone.Core.Loc.Has("armsrace.theme." + s.themeKey)));
            Assert.IsTrue(def.milestones.All(m => EventService.RewardsOf(m).Count > 0));
        }

        [Test]
        public void ArmsRace_SliceFollowsTheClockAndOnlySlicePointsCount()
        {
            ArmsRaceService arms = Arms(ArmsJson());
            arms.Observe();
            Assert.AreEqual(0, arms.CurrentSlice);
            Assert.AreEqual("build", arms.CurrentTheme.themeKey);

            GameStats.Add(StatKeys.BuildingUpgrades, 2);
            GameStats.Add(StatKeys.ResourcesGathered, 5000); // belongs to the next slice's theme: not counted now
            Assert.AreEqual(200, arms.TotalPoints);

            world.Clock.Advance(4 * 3600);
            arms.Observe();
            Assert.AreEqual(1, arms.CurrentSlice);
            Assert.AreEqual("gather", arms.CurrentTheme.themeKey);
            GameStats.Add(StatKeys.ResourcesGathered, 500);   // 500 / 50 = 10 points
            GameStats.Add(StatKeys.BuildingUpgrades, 9);      // slice 0 is over: frozen
            Assert.AreEqual(200 + 10, arms.TotalPoints);
            Assert.AreEqual(200, arms.SlicePoints(0));
            Assert.AreEqual(10, arms.SlicePoints(1));
        }

        [Test]
        public void ArmsRace_ThemeCyclesWhenThereAreFewerSlicesThanTimeSlots()
        {
            ArmsRaceService arms = Arms(ArmsJson());
            world.Clock.Advance(8 * 3600);
            Assert.AreEqual(0, arms.CurrentSlice, "slot 2 of the day uses slice 0 again with two slices");
            Assert.Greater(arms.SecondsToSliceEnd, 0);
        }

        [Test]
        public void ArmsRace_MilestonesPayOncePerDayAndResetTheNextDay()
        {
            ArmsRaceService arms = Arms(ArmsJson());
            arms.Observe();
            Assert.AreEqual(ArmsClaimResult.NotReached, arms.Claim(0));
            Assert.AreEqual(ArmsClaimResult.UnknownMilestone, arms.Claim(9));
            GameStats.Add(StatKeys.BuildingUpgrades, 1); // 100 points -> sorted milestone 0 (100 points)
            Assert.AreEqual(1, arms.ClaimableCount());

            long steel = world.Get(ResourceType.Steel);
            Assert.AreEqual(ArmsClaimResult.Success, arms.Claim(0));
            Assert.AreEqual(ArmsClaimResult.AlreadyClaimed, arms.Claim(0));
            Assert.AreEqual(steel + 50, world.Get(ResourceType.Steel));

            world.Clock.Advance(Day);
            arms.Observe();
            Assert.AreEqual(0, arms.TotalPoints, "a new day starts from zero");
            Assert.IsFalse(arms.IsClaimed(0));
        }

        [Test]
        public void ArmsRace_FullWalletKeepsTheMilestoneClaimable_AndResearchRaisesPoints()
        {
            ArmsRaceService arms = Arms(ArmsJson());
            arms.Observe();
            GameStats.Add(StatKeys.BuildingUpgrades, 1);
            world.Set(ResourceType.Steel, world.Wallet.GetCapacity(ResourceType.Steel));
            Assert.AreEqual(ArmsClaimResult.NoRoom, arms.Claim(0));
            world.Set(ResourceType.Steel, 0);
            Assert.AreEqual(ArmsClaimResult.Success, arms.Claim(0));

            arms.PointMultiplier = () => 1.5;
            Assert.AreEqual(150, arms.SlicePoints(0));
        }

        [Test]
        public void ArmsRace_ProgressSurvivesASaveRoundTrip()
        {
            ArmsRaceService arms = Arms(ArmsJson());
            arms.Observe();
            GameStats.Add(StatKeys.BuildingUpgrades, 2);
            arms.Claim(0);
            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.AreEqual(1, copy.progress.armsRace.claimed.Count);
            Assert.AreEqual(Deadzone.Progress.ProgressTracker.DayIndex(dayStart), copy.progress.armsRace.dayIndex);
            Assert.AreEqual(1, copy.progress.armsRace.slices.Count);
        }

        // ---------------------------------------------------------------- red alert

        private sealed class RedAlertRig
        {
            public EventService events;
            public RedAlertService alert;
            public BattleService battles;
            public TroopService troops;
            public SquadService squad;
            public HeroDatabase heroDb;
        }

        private RedAlertRig Rig(bool active)
        {
            long anchor = active ? dayStart - 10 : dayStart + 3 * Day;
            string json = "{ \"events\": [ { \"id\": \"red_alert\", \"kind\": \"redalert\", \"counter\": \"red_alert_waves\", \"pointsPerUnit\": 100, \"anchorUtc\": " + anchor
                + ", \"durationHours\": 6, \"claimHours\": 6, \"repeatDays\": 2, \"milestones\": [ { \"points\": 200, \"rewards\": [ { \"resource\": \"Gold\", \"amount\": 7 } ] } ] } ] }";
            var rig = new RedAlertRig { heroDb = ScriptableObject.CreateInstance<HeroDatabase>() };
            var heroes = new HeroManager(world.Data, rig.heroDb, world.Wallet, () => { });
            rig.troops = new TroopService(world.Data, world.Wallet, world.Clock, t => 1, 80, 1, () => { });
            rig.squad = new SquadService(world.Data, heroes, rig.troops, () => { });
            var hospital = new HospitalService(world.Data, rig.troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
            rig.battles = new BattleService(world.Data, rig.squad, rig.troops, hospital, heroes, world.Wallet, world.Clock, t => t == BuildingType.Headquarters ? 1 : 0, () => { }); // no towers or walls
            rig.events = new EventService(world.Data, tracker, EventCatalog.Parse(json), () => world.Clock.Now, () => { });
            rig.alert = new RedAlertService(world.Data, rig.battles, rig.events, () => world.Clock.Now, () => { });
            return rig;
        }

        private static void Arm(RedAlertRig rig, long count)
        {
            rig.troops.AddTroops("heavy_infantry_t1", count - rig.troops.GetCount("heavy_infantry_t1"));
            rig.squad.Squad.slots.Clear();
            rig.squad.Squad.slots.Add(new SquadSlotData { troopId = "heavy_infantry_t1", count = count, row = CombatRow.Front }); // the capacity rule is not under test here
        }

        [Test]
        public void RedAlert_CannotBeStartedWhenNoAlertIsActive()
        {
            RedAlertRig rig = Rig(false);
            Arm(rig, 100);
            Assert.IsNull(rig.alert.ActiveAlert());
            Assert.AreEqual(RedAlertResult.NoActiveAlert, rig.alert.Defend(out BattleReportData report));
            Assert.IsNull(report);
            Object.DestroyImmediate(rig.heroDb);
        }

        [Test]
        public void RedAlert_EveryDefendedWaveIsAnEventUnitAndTheNextWaveIsHarder()
        {
            RedAlertRig rig = Rig(true);
            try
            {
                Arm(rig, 400);
                Assert.IsNotNull(rig.alert.ActiveAlert());
                Assert.AreEqual(1, rig.alert.CurrentWave);
                rig.events.Observe();

                Assert.AreEqual(RedAlertResult.Started, rig.alert.Defend(out BattleReportData first));
                Assert.IsTrue(first.victory);
                Assert.AreEqual(2, rig.alert.CurrentWave);
                Assert.AreEqual(100, rig.events.GetInstances()[0].points);
                Assert.AreEqual(1, tracker.Get(StatKeys.RedAlertWaves));

                Arm(rig, 400);
                Assert.AreEqual(RedAlertResult.Started, rig.alert.Defend(out BattleReportData second));
                Assert.IsTrue(second.victory);
                Assert.AreEqual(200, rig.events.GetInstances()[0].points);
                Assert.Greater(second.lines.Where(l => l.side == CombatSide.Zombie).Sum(l => l.initial), first.lines.Where(l => l.side == CombatSide.Zombie).Sum(l => l.initial));

                long gold = world.Get(ResourceType.Gold);
                Assert.AreEqual(EventClaimResult.Success, rig.events.Claim(rig.events.GetInstances()[0].instanceId, 0));
                Assert.AreEqual(gold + 7, world.Get(ResourceType.Gold));
            }
            finally { Object.DestroyImmediate(rig.heroDb); }
        }

        [Test]
        public void RedAlert_ALostWaveCostsTroopsButNotProgress()
        {
            RedAlertRig rig = Rig(true);
            try
            {
                rig.events.Observe();
                Arm(rig, 2);
                Assert.AreEqual(RedAlertResult.Started, rig.alert.Defend(out BattleReportData report));
                Assert.IsFalse(report.victory);
                Assert.AreEqual(1, rig.alert.CurrentWave, "the same wave again");
                Assert.AreEqual(0, tracker.Get(StatKeys.RedAlertWaves));
                Assert.AreEqual(0, rig.troops.GetCount("heavy_infantry_t1"));
            }
            finally { Object.DestroyImmediate(rig.heroDb); }
        }

        [Test]
        public void RedAlert_NeedsDefendersAndStartsOverWithTheNextAlert()
        {
            RedAlertRig rig = Rig(true);
            try
            {
                rig.events.Observe();
                Assert.AreEqual(RedAlertResult.Blocked, rig.alert.Defend(out _), "no squad, no towers, no walls");
                Arm(rig, 400);
                rig.alert.Defend(out _);
                Assert.AreEqual(2, rig.alert.CurrentWave);

                world.Clock.Advance(2 * Day); // the next alert (repeats every two days)
                rig.events.Observe();
                Assert.IsNotNull(rig.alert.ActiveAlert());
                Assert.AreEqual(1, rig.alert.CurrentWave, "a new alert starts at wave 1");
            }
            finally { Object.DestroyImmediate(rig.heroDb); }
        }

        // ---------------------------------------------------------------- radar tables

        private RadarService Radar(RadarTables tables)
        {
            var heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            var heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
            var troops = new TroopService(world.Data, world.Wallet, world.Clock, t => 1, 80, 1, () => { });
            var squad = new SquadService(world.Data, heroes, troops, () => { });
            var hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
            var battles = new BattleService(world.Data, squad, troops, hospital, heroes, world.Wallet, world.Clock, t => 1, () => { });
            Object.DestroyImmediate(heroDb);
            return new RadarService(world.Data, battles, world.Wallet, world.Clock, () => 3, null, () => { }, tables);
        }

        [Test]
        public void RadarTables_ComeFromDataAndFallBackToBuiltInValues()
        {
            RadarTables custom = RadarTables.Parse(@"{ ""zombieLevelPerDifficulty"": 3, ""missions"": [
                { ""kind"": ""ZombieHunt"", ""enemies"": [ { ""zombie"": ""Walker"", ""baseCount"": 10, ""perDifficulty"": 5 } ],
                  ""rewards"": [ { ""resource"": ""Fuel"", ""perDifficulty"": 77 } ] },
                { ""kind"": ""NotAKind"", ""enemies"": [], ""rewards"": [] } ] }");
            Assert.AreEqual(1, custom.missions.Count, "unknown kinds are dropped");

            RadarService radar = Radar(custom);
            List<ResourceAmount> rewards = radar.Rewards(RadarMissionKind.ZombieHunt, 4);
            Assert.AreEqual(1, rewards.Count);
            Assert.AreEqual(ResourceType.Fuel, rewards[0].type);
            Assert.AreEqual(308, rewards[0].amount);
            List<CombatGroup> enemies = radar.Enemies(RadarMissionKind.ZombieHunt, 4);
            Assert.AreEqual(1, enemies.Count);
            Assert.AreEqual(30, enemies[0].initialCount);

            Assert.IsNotEmpty(radar.Enemies(RadarMissionKind.MutantHunt, 2), "a kind missing from the data uses the built-in table");
            Assert.IsNotEmpty(radar.Rewards(RadarMissionKind.MutantHunt, 2));
        }

        [Test]
        public void ShippedRadarTables_CoverEveryMissionKindAndMatchTheBuiltInBalance()
        {
            RadarTables shipped = RadarTables.Load();
            foreach (RadarMissionKind kind in System.Enum.GetValues(typeof(RadarMissionKind)))
            {
                RadarMissionDef def = shipped.Get(kind);
                Assert.IsNotNull(def, kind.ToString());
                Assert.IsNotEmpty(def.enemies);
                Assert.IsTrue(def.rewards.All(r => r.perDifficulty > 0 && System.Enum.TryParse(r.resource, out ResourceType _)));
                Assert.IsTrue(def.enemies.All(e => System.Enum.TryParse(e.zombie, out ZombieKind _)));
            }
            RadarService fromData = Radar(shipped);
            RadarService builtIn = Radar(new RadarTables());
            foreach (RadarMissionKind kind in System.Enum.GetValues(typeof(RadarMissionKind)))
            {
                CollectionAssert.AreEqual(builtIn.Rewards(kind, 3).Select(r => (r.type, r.amount)), fromData.Rewards(kind, 3).Select(r => (r.type, r.amount)), kind.ToString());
                CollectionAssert.AreEqual(builtIn.Enemies(kind, 3).Select(g => g.initialCount), fromData.Enemies(kind, 3).Select(g => g.initialCount), kind.ToString());
            }
        }

        [Test]
        public void Sanitize_RepairsBrokenEventsPhaseData()
        {
            ProgressSaveData p = world.Data.progress;
            p.armsRace.claimed.AddRange(new[] { 1, 1, 2 });
            p.armsRace.slices.Add(new ArmsSliceState { slice = -3 });
            p.redAlert.wave = 0;
            p.redAlert.instanceId = null;
            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);
            Assert.AreEqual(2, p.armsRace.claimed.Count);
            Assert.AreEqual(0, p.armsRace.slices.Count);
            Assert.AreEqual(1, p.redAlert.wave);
            Assert.AreEqual("", p.redAlert.instanceId);
        }
    }
}
