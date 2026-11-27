using System.Collections.Generic;
using System.Linq;
using Deadzone.Alliance;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 08.5 (OFFLINE SIMULATION - no real server): zones, occupation, forward bases, garrisons, simulated raids, territory points.</summary>
    public sealed class TerritoryTests
    {
        private const long Day = 86400;

        private TestWorld world;
        private ProgressTracker tracker;
        private HeroDatabase heroDb;
        private TroopService troops;
        private SquadService squad;
        private HospitalService hospital;
        private BattleService battles;
        private AllianceService alliance;
        private TerritoryService territory;

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            foreach (ResourceType t in new[] { ResourceType.Food, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold, ResourceType.Energy, ResourceType.Wood })
                world.Set(t, 500_000);
            world.Clock.Now = (ProgressTracker.WeekIndex(TestWorld.StartTime) + 1) * 7 * Day - 3 * Day; // Monday 00:00 UTC
            Wire();
            Assert.AreEqual(AllianceResult.Success, alliance.Create("Test Corps", "TST"));
            territory.Process();
        }

        private void Wire()
        {
            ProgressTracker.Ensure(world.Data);
            tracker?.Dispose();
            tracker = new ProgressTracker(world.Data, world.Wallet, () => { });
            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            var heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
            troops = new TroopService(world.Data, world.Wallet, world.Clock, t => 1, 80, 1, () => { });
            squad = new SquadService(world.Data, heroes, troops, () => { });
            hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
            battles = new BattleService(world.Data, squad, troops, hospital, heroes, world.Wallet, world.Clock, t => t == BuildingType.Headquarters ? 1 : 0, () => { });
            var context = new AllianceContext
            {
                data = world.Data, wallet = world.Wallet, tracker = tracker, now = () => world.Clock.Now, onChanged = () => { }, battles = battles,
                addItem = (id, n) => n, troopCount = troops.GetCount, changeTroops = troops.AddTroops, injure = hospital.ReceiveCasualties, research = _ => 1.0,
                applyAid = (k, t, s) => true, hasJob = (k, t) => true
            };
            alliance = new AllianceService(context);
            territory = new TerritoryService(alliance, context);
        }

        [TearDown]
        public void TearDown()
        {
            tracker.Dispose();
            Object.DestroyImmediate(heroDb);
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world.Cleanup();
        }

        private List<TroopStackData> Army(string id, long count)
        {
            troops.AddTroops(id, count - troops.GetCount(id));
            return new List<TroopStackData> { new TroopStackData { troopId = id, count = count } };
        }

        private void ArmSquad(long count)
        {
            troops.AddTroops("heavy_infantry_t1", count - troops.GetCount("heavy_infantry_t1"));
            squad.Squad.slots.Clear();
            squad.Squad.slots.Add(new SquadSlotData { troopId = "heavy_infantry_t1", count = count, row = CombatRow.Front });
        }

        // ---------------------------------------------------------------- map

        [Test]
        public void TheTerritoryIsLabelledAsAnOfflineSimulation()
        {
            Assert.IsTrue(TerritoryService.IsSimulated);
        }

        [Test]
        public void Map_HasTwelveZonesWithGrowingLevelsAndSymmetricNeighbours()
        {
            Assert.AreEqual(12, territory.State.zones.Count);
            Assert.AreEqual(1, TerritoryService.Level("zone_0"));
            Assert.Greater(TerritoryService.Level("zone_11"), TerritoryService.Level("zone_0"));
            for (int i = 0; i < 12; i++)
            {
                string id = TerritoryService.ZoneId(i);
                foreach (string n in TerritoryService.Neighbours(id)) CollectionAssert.Contains(TerritoryService.Neighbours(n), id);
            }
            Assert.AreEqual(2, TerritoryService.Neighbours("zone_0").Count);
            Assert.AreEqual(4, TerritoryService.Neighbours("zone_5").Count);
            Assert.AreEqual(-1, TerritoryService.Index("ghost"));
        }

        [Test]
        public void Start_HomeIsOursRivalsHoldTheBottomRowAndTheRestIsZombieHeld()
        {
            Assert.AreEqual(TerritoryService.Ours, territory.Zone("zone_0").owner);
            Assert.AreEqual(1, territory.OwnedZones().Count());
            Assert.IsTrue(Enumerable.Range(8, 4).All(i => territory.Zone(TerritoryService.ZoneId(i)).owner.Length > 0 && territory.Zone(TerritoryService.ZoneId(i)).owner != TerritoryService.Ours));
            Assert.AreEqual("", territory.Zone("zone_1").owner);
        }

        // ---------------------------------------------------------------- occupation

        [Test]
        public void Occupy_NeedsRankAdjacencyAndAnArmy()
        {
            alliance.Player.rank = 2;
            Assert.AreEqual(TerritoryResult.NoPermission, territory.Occupy("zone_1", out _));
            alliance.Player.rank = 5;
            Assert.AreEqual(TerritoryResult.UnknownZone, territory.Occupy("ghost", out _));
            Assert.AreEqual(TerritoryResult.AlreadyOurs, territory.Occupy("zone_0", out _));
            Assert.AreEqual(TerritoryResult.NotAdjacent, territory.Occupy("zone_3", out _));
            squad.Squad.slots.Clear();
            Assert.AreEqual(TerritoryResult.NoEnergyOrSquad, territory.Occupy("zone_1", out _));
        }

        [Test]
        public void Occupy_VictoryTakesTheZoneWithAShieldAndDefeatChangesNothing()
        {
            ArmSquad(500);
            long energy = world.Get(ResourceType.Energy);
            Assert.AreEqual(TerritoryResult.Success, territory.Occupy("zone_1", out BattleReportData report));
            Assert.IsTrue(report.victory);
            Assert.AreEqual(TerritoryService.Ours, territory.Zone("zone_1").owner);
            Assert.AreEqual(energy - TerritoryService.OccupyEnergy, world.Get(ResourceType.Energy));
            Assert.IsTrue(territory.IsShielded(territory.Zone("zone_1")));
            Assert.AreEqual("territory", alliance.State.reports[0].kind);

            ArmSquad(2);
            Assert.AreEqual(TerritoryResult.Defeat, territory.Occupy("zone_5", out BattleReportData lost));
            Assert.IsFalse(lost.victory);
            Assert.AreNotEqual(TerritoryService.Ours, territory.Zone("zone_5").owner);
        }

        [Test]
        public void Occupy_ReachGrowsStepByStepAndAForwardBaseExtendsIt()
        {
            ArmSquad(500);
            Assert.IsFalse(territory.CanReach("zone_2"));
            territory.Occupy("zone_1", out _);
            Assert.IsTrue(territory.CanReach("zone_2"));
            Assert.IsFalse(territory.CanReach("zone_3"));

            territory.BuildFob("zone_1");
            Assert.IsFalse(territory.CanReach("zone_3"), "an unfinished base changes nothing");
            territory.Fob("zone_1").progress = territory.Fob("zone_1").required - 1;
            world.Clock.Advance(3600);
            territory.Process();
            Assert.IsTrue(territory.HasFob("zone_1"));
            Assert.IsTrue(territory.CanReach("zone_3"), "a finished base extends the reach by one step");
        }

        [Test]
        public void Occupy_ARivalZoneIsHarderThanAZombieZoneOfTheSameLevel()
        {
            long zombie = TerritoryService.Defenders(3, false).Sum(d => d.Value);
            long rival = TerritoryService.Defenders(3, true).Sum(d => d.Value);
            Assert.Greater(rival, zombie);
            Assert.IsTrue(TerritoryService.Defenders(4, false).Any(d => d.Key == ZombieKind.AlphaMutant));
        }

        [Test]
        public void ARecentlyTakenZoneIsShieldedForSixHours()
        {
            ArmSquad(500);
            territory.Occupy("zone_1", out _);
            territory.Zone("zone_1").owner = "Rival";
            Assert.AreEqual(TerritoryResult.Shielded, territory.Occupy("zone_1", out _));
            world.Clock.Advance(TerritoryService.ShieldSeconds);
            ArmSquad(500);
            Assert.AreEqual(TerritoryResult.Success, territory.Occupy("zone_1", out _));
        }

        // ---------------------------------------------------------------- forward bases

        [Test]
        public void ForwardBase_NeedsAnOwnedZoneAnOfficerAndPaidContributions()
        {
            alliance.Player.rank = 3;
            Assert.AreEqual(TerritoryResult.NoPermission, territory.BuildFob("zone_0"));
            alliance.Player.rank = 5;
            Assert.AreEqual(TerritoryResult.UnknownZone, territory.BuildFob("ghost"));
            Assert.AreEqual(TerritoryResult.NotOwned, territory.BuildFob("zone_5"));
            Assert.AreEqual(TerritoryResult.NoFob, territory.Contribute("zone_0", ResourceType.Steel, 1000));
            Assert.AreEqual(TerritoryResult.Success, territory.BuildFob("zone_0"));
            Assert.AreEqual(TerritoryResult.AlreadyBuilt, territory.BuildFob("zone_0"));

            long steel = world.Get(ResourceType.Steel);
            Assert.AreEqual(TerritoryResult.Success, territory.Contribute("zone_0", ResourceType.Steel, 1000));
            Assert.AreEqual(steel - 1000, world.Get(ResourceType.Steel));
            Assert.AreEqual(100, territory.Fob("zone_0").progress);
            Assert.AreEqual(TerritoryResult.InvalidAmount, territory.Contribute("zone_0", ResourceType.Food, 1000));
            Assert.AreEqual(TerritoryResult.InvalidAmount, territory.Contribute("zone_0", ResourceType.Steel, 50));
            world.Set(ResourceType.Steel, 10);
            Assert.AreEqual(TerritoryResult.InvalidAmount, territory.Contribute("zone_0", ResourceType.Steel, 50));
            Assert.AreEqual(TerritoryResult.CannotAfford, territory.Contribute("zone_0", ResourceType.Steel, 1000));
            Assert.AreEqual(10, world.Get(ResourceType.Steel));
        }

        [Test]
        public void ForwardBase_SimulatedMembersFinishItOverTimeAndItGivesBonuses()
        {
            territory.BuildFob("zone_0");
            long capacity = territory.GarrisonCapacity("zone_0");
            long pointsPerHour = territory.PointsPerHour();
            world.Clock.Advance(10 * 3600);
            territory.Process();
            Assert.Greater(territory.Fob("zone_0").progress, 0);

            territory.Fob("zone_0").progress = territory.Fob("zone_0").required - 1;
            world.Clock.Advance(3600);
            territory.Process();
            Assert.IsTrue(territory.HasFob("zone_0"));
            Assert.AreEqual(capacity + TerritoryService.FobGarrisonBonus, territory.GarrisonCapacity("zone_0"));
            Assert.Greater(territory.PointsPerHour(), pointsPerHour);
        }

        [Test]
        public void ForwardBase_ContributionsCompleteItExactlyOnce()
        {
            territory.BuildFob("zone_0");
            long required = territory.Fob("zone_0").required;
            world.Set(ResourceType.Gold, 10_000_000);
            Assert.AreEqual(TerritoryResult.Success, territory.Contribute("zone_0", ResourceType.Gold, 100000));
            for (int i = 0; i < 20 && !territory.HasFob("zone_0"); i++) territory.Contribute("zone_0", ResourceType.Gold, 100000);
            Assert.IsTrue(territory.HasFob("zone_0"));
            Assert.AreEqual(required, territory.Fob("zone_0").progress);
            Assert.AreEqual(TerritoryResult.NoFob, territory.Contribute("zone_0", ResourceType.Gold, 1000), "a finished base takes no more");
        }

        // ---------------------------------------------------------------- garrison

        [Test]
        public void Garrison_NeedsAnOwnedZoneTroopsAndCapacity()
        {
            Assert.AreEqual(TerritoryResult.NotOwned, territory.Station("zone_5", Army("recruit_t1", 5)));
            Assert.AreEqual(TerritoryResult.UnknownZone, territory.Station("ghost", Army("recruit_t1", 5)));
            Assert.AreEqual(TerritoryResult.NothingToDo, territory.Station("zone_0", new List<TroopStackData>()));
            Assert.AreEqual(TerritoryResult.NotEnoughTroops, territory.Station("zone_0", new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 9999 } }));
            Assert.AreEqual(TerritoryResult.OverCapacity, territory.Station("zone_0", Army("recruit_t1", territory.GarrisonCapacity("zone_0") + 1)));

            troops.AddTroops("recruit_t1", -troops.GetCount("recruit_t1"));
            Assert.AreEqual(TerritoryResult.Success, territory.Station("zone_0", Army("recruit_t1", 50)));
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));
            Assert.AreEqual(50, territory.GarrisonCount("zone_0"));
            Assert.AreEqual(1, territory.Recall("zone_0"));
            Assert.AreEqual(50, troops.GetCount("recruit_t1"));
        }

        // ---------------------------------------------------------------- raids

        private void Capture(string zone)
        {
            TerritoryZoneData z = territory.Zone(zone);
            z.owner = TerritoryService.Ours;
            z.shieldUntil = 0;
        }

        [Test]
        public void Raids_AWeakZoneIsLostAndItsGarrisonWithIt()
        {
            Capture("zone_11"); // level 6: the raid strength is high, the zone has no garrison
            troops.AddTroops("recruit_t1", -troops.GetCount("recruit_t1"));
            territory.Station("zone_11", Army("recruit_t1", 5));
            world.Clock.Advance(Day);
            territory.Process();
            Assert.AreNotEqual(TerritoryService.Ours, territory.Zone("zone_11").owner, "an undefended zone falls to a rival");
            Assert.AreEqual(0, territory.GarrisonCount("zone_11"));
            Assert.AreEqual(TerritoryService.Ours, territory.Zone("zone_0").owner, "the home zone can never be raided away");
            Assert.IsTrue(alliance.State.reports.Any(r => r.title == "territory.report.lost"));
        }

        [Test]
        public void Raids_AStrongGarrisonHoldsTheZone()
        {
            Capture("zone_1");
            troops.AddTroops("heavy_infantry_t10", 0);
            TerritoryZoneData zone = territory.Zone("zone_1");
            zone.garrison.Add(new TroopStackData { troopId = "heavy_infantry_t4", count = 5000 });
            world.Clock.Advance(Day);
            territory.Process();
            Assert.AreEqual(TerritoryService.Ours, zone.owner);
            Assert.Less(zone.garrison[0].count, 5000, "defending costs some troops");
            Assert.IsTrue(alliance.State.reports.Any(r => r.title == "territory.report.held"));
        }

        [Test]
        public void Raids_ShieldedZonesAreSafeAndEachSlotHappensOnce()
        {
            Capture("zone_11");
            territory.Zone("zone_11").shieldUntil = world.Clock.Now + 3 * Day;
            world.Clock.Advance(Day);
            territory.Process();
            Assert.AreEqual(TerritoryService.Ours, territory.Zone("zone_11").owner);

            Capture("zone_10");
            world.Clock.Advance(RaidSlotsToSeconds(2));
            territory.Process();
            int reports = alliance.State.reports.Count;
            territory.Process();
            Assert.AreEqual(reports, alliance.State.reports.Count, "the same slot is never raided twice");
        }

        private static long RaidSlotsToSeconds(int slots) => slots * (long)TerritoryService.RaidSlotSeconds;

        // ---------------------------------------------------------------- points and weekly rewards

        [Test]
        public void Points_GrowWithOwnedZonesAndHours()
        {
            long perHour = territory.PointsPerHour();
            Assert.AreEqual(10, perHour);
            world.Clock.Advance(5 * 3600);
            territory.Process();
            Assert.AreEqual(50, territory.State.weekPoints);
            Capture("zone_1");
            Assert.Greater(territory.PointsPerHour(), perHour);
            territory.Process();
            Assert.AreEqual(50, territory.State.weekPoints, "no time passed, no new points");
        }

        [Test]
        public void WeeklyReward_IsPaidOnceForThePreviousWeekByRank()
        {
            Assert.IsFalse(territory.CanClaimWeekly);
            Capture("zone_1");
            Capture("zone_2");
            world.Clock.Advance(8 * Day);
            territory.Process();
            Assert.IsTrue(territory.CanClaimWeekly);
            Assert.That(territory.PreviousRank, Is.InRange(1, 4));
            Assert.AreEqual(0, territory.State.weekPoints, "a new week starts from zero");

            long diamonds = world.Get(ResourceType.Diamonds);
            Assert.AreEqual(TerritoryResult.Success, territory.ClaimWeekly());
            Assert.AreEqual(TerritoryResult.NothingToDo, territory.ClaimWeekly());
            Assert.AreEqual(diamonds + TerritoryService.WeeklyRewards(territory.State.previousWeek >= 0 ? territory.PreviousRank : 4)[0].amount, world.Get(ResourceType.Diamonds));
        }

        [Test]
        public void Standings_ListOurAllianceAndThreeRivals()
        {
            List<TerritoryService.Standing> list = territory.Standings();
            Assert.AreEqual(4, list.Count);
            Assert.AreEqual(1, list.Count(s => s.ours));
            Assert.Greater(TerritoryService.WeeklyRewards(1)[0].amount, TerritoryService.WeeklyRewards(4)[0].amount);
        }

        // ---------------------------------------------------------------- leaving and saving

        [Test]
        public void LeavingTheAlliance_ReleasesTheTerritoryAndReturnsGarrisonTroops()
        {
            troops.AddTroops("recruit_t1", -troops.GetCount("recruit_t1"));
            territory.Station("zone_0", Army("recruit_t1", 30));
            alliance.TransferLeadership(alliance.State.members.First(m => m.rank == 4).memberId);
            alliance.Leave();
            territory.Process();
            Assert.AreEqual(30, troops.GetCount("recruit_t1"));
            Assert.IsFalse(territory.State.initialized);
            Assert.AreEqual(0, territory.State.zones.Count);
        }

        [Test]
        public void Save_RoundTripKeepsZonesBasesAndPoints()
        {
            Capture("zone_1");
            territory.BuildFob("zone_1");
            world.Clock.Advance(3 * 3600);
            territory.Process();
            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.IsTrue(copy.territory.initialized);
            Assert.AreEqual(12, copy.territory.zones.Count);
            Assert.AreEqual(TerritoryService.Ours, copy.territory.zones.Find(z => z.zoneId == "zone_1").owner);
            Assert.AreEqual(1, copy.territory.fobs.Count);
            Assert.Greater(copy.territory.weekPoints, 0);
        }

        [Test]
        public void Migration_V12ToV13_StartsEmptyAndKeepsEverything()
        {
            world.Data.territory = null;
            long food = world.Get(ResourceType.Food);
            SaveMigration.Migrate(world.Data, 12, TestWorld.StartTime);
            Assert.IsNotNull(world.Data.territory);
            Assert.IsFalse(world.Data.territory.initialized);
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(15, SaveService.CurrentVersion);
        }

        [Test]
        public void Sanitize_RepairsBrokenTerritoryData()
        {
            TerritorySaveData t = world.Data.territory;
            t.zones.Add(new TerritoryZoneData { zoneId = "ghost" });
            t.zones.Add(new TerritoryZoneData { zoneId = "zone_1", owner = null, garrison = new List<TroopStackData> { new TroopStackData { troopId = "ghost", count = 4 } } });
            t.fobs.Add(new FobData { zoneId = "zone_1", progress = 999999, required = 100 });
            t.fobs.Add(new FobData { zoneId = "zone_1" });
            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);
            Assert.IsFalse(t.zones.Any(z => z.zoneId == "ghost"));
            Assert.AreEqual(1, t.fobs.Count);
            Assert.AreEqual(100, t.fobs[0].progress);
        }
    }
}
