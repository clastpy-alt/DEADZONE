using System.Collections.Generic;
using System.Linq;
using Deadzone.Alliance;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.Progress;
using Deadzone.Season;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 11 (OFFLINE SIMULATION - no real server): Black Cargo convoys, weekly front, quarantine hunts, shop, milestones, ranking, season change.</summary>
    public sealed class SeasonTests
    {
        private const long Day = 86400;

        private TestWorld world;
        private ProgressTracker tracker;
        private HeroDatabase heroDb;
        private TroopService troops;
        private SquadService squad;
        private HospitalService hospital;
        private BattleService battles;
        private SeasonalService season;
        private readonly List<string> cosmetics = new List<string>();

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            cosmetics.Clear();
            world = TestWorld.Create();
            foreach (ResourceType t in new[] { ResourceType.Food, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold, ResourceType.Energy, ResourceType.Wood })
                world.Set(t, 500_000);
            world.Clock.Now = SeasonalService.AnchorUtc + 1000;
            Wire();
            season.EnsureSeason();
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
            season = new SeasonalService(new AllianceContext
            {
                data = world.Data, wallet = world.Wallet, tracker = tracker, now = () => world.Clock.Now, onChanged = () => { }, battles = battles,
                addItem = (id, n) => n, troopCount = troops.GetCount, changeTroops = troops.AddTroops, injure = hospital.ReceiveCasualties, research = _ => 1.0
            }) { GrantCosmetic = cosmetics.Add };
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

        /// <summary>Convoy outcomes use a roll from the convoy id; this finds ids that win or lose for the given chance.</summary>
        private static string IdWithRoll(double chance, bool below)
        {
            for (int i = 0; i < 5000; i++)
            {
                string id = "id" + i;
                double roll = new System.Random(System.Math.Abs(id.GetHashCode())).NextDouble();
                if (below ? roll < chance - 0.001 : roll > chance + 0.001) return id;
            }
            Assert.Fail("no id found");
            return null;
        }

        // ---------------------------------------------------------------- basics

        [Test]
        public void TheSeasonIsLabelledAsAnOfflineSimulation()
        {
            Assert.IsTrue(SeasonalService.IsSimulated);
            Assert.AreEqual(3, SeasonalService.ConvoyFuel.Length);
            Assert.IsTrue(Deadzone.Core.Loc.Has("season.simulated"));
        }

        [Test]
        public void SeasonsLast28DaysAndWeeksFollowTheClock()
        {
            Assert.AreEqual(0, season.SeasonIndex);
            Assert.AreEqual(0, season.WeekInSeason);
            world.Clock.Now = SeasonalService.AnchorUtc + 8 * Day;
            Assert.AreEqual(1, season.WeekInSeason);
            world.Clock.Now = SeasonalService.AnchorUtc + 27 * Day;
            Assert.AreEqual(3, season.WeekInSeason);
            world.Clock.Now = SeasonalService.AnchorUtc + 28 * Day;
            Assert.AreEqual(1, season.SeasonIndex);
            Assert.AreEqual(0, season.WeekInSeason);
            Assert.Greater(season.SecondsLeft, 27 * Day);
        }

        // ---------------------------------------------------------------- Black Cargo

        [Test]
        public void Convoy_ValidationsChangeNothingWhenRejected()
        {
            long fuel = world.Get(ResourceType.Fuel);
            Assert.AreEqual(SeasonResult.UnknownRisk, season.StartConvoy((ConvoyRisk)9, Army("recruit_t1", 100)));
            Assert.AreEqual(SeasonResult.NothingToDo, season.StartConvoy(ConvoyRisk.Low, new List<TroopStackData>()));
            Assert.AreEqual(SeasonResult.NotEnoughTroops, season.StartConvoy(ConvoyRisk.Low, new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 99999 } }));
            Assert.AreEqual(SeasonResult.TooFewTroops, season.StartConvoy(ConvoyRisk.High, Army("recruit_t1", 50)));
            world.Set(ResourceType.Fuel, 10);
            Assert.AreEqual(SeasonResult.CannotAfford, season.StartConvoy(ConvoyRisk.Low, Army("recruit_t1", 50)));
            Assert.AreEqual(10, world.Get(ResourceType.Fuel));
            Assert.AreEqual(50, troops.GetCount("recruit_t1"), "troops stayed home");
            Assert.IsEmpty(season.State.convoys);
            world.Set(ResourceType.Fuel, fuel);
        }

        [Test]
        public void Convoy_TakesTroopsAndFuelAndArrivesExactlyOnce()
        {
            long fuel = world.Get(ResourceType.Fuel);
            Assert.AreEqual(SeasonResult.Success, season.StartConvoy(ConvoyRisk.Low, Army("recruit_t1", 40)));
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));
            Assert.AreEqual(fuel - SeasonalService.ConvoyFuel[0], world.Get(ResourceType.Fuel));
            Assert.AreEqual(1, season.State.convoys.Count);

            world.Clock.Advance(3599);
            season.Process();
            Assert.AreEqual(1, season.State.convoys.Count);
            world.Clock.Advance(1);
            season.Process();
            Assert.IsEmpty(season.State.convoys);
            Assert.Greater(troops.GetCount("recruit_t1"), 0);
            long after = troops.GetCount("recruit_t1");
            season.Process();
            Assert.AreEqual(after, troops.GetCount("recruit_t1"), "a convoy arrives only once");
        }

        [Test]
        public void Convoy_SuccessPaysCargoCrystalsAndPointsAndKeepsEveryTrooper()
        {
            season.StartConvoy(ConvoyRisk.Medium, Army("recruit_t1", 60));
            double chance = SeasonalService.SuccessChance(1, TroopCatalog.Get("recruit_t1").combatPower * 60);
            season.State.convoys[0].convoyId = IdWithRoll(chance, true);
            long gold = world.Get(ResourceType.Gold);
            world.Clock.Advance(2 * 3600);
            season.Process();
            Assert.AreEqual(60, troops.GetCount("recruit_t1"));
            Assert.AreEqual(gold + SeasonalService.ConvoyCargo[1], world.Get(ResourceType.Gold));
            Assert.AreEqual(SeasonalService.ConvoyCrystals[1], season.State.crystals);
            Assert.AreEqual(SeasonalService.ConvoyPoints[1], season.State.points);
        }

        [Test]
        public void Convoy_FailureLosesTroopsAndGivesOnlyAConsolation()
        {
            season.StartConvoy(ConvoyRisk.High, Army("recruit_t1", 200));
            double chance = SeasonalService.SuccessChance(2, TroopCatalog.Get("recruit_t1").combatPower * 200);
            season.State.convoys[0].convoyId = IdWithRoll(chance, false);
            long gold = world.Get(ResourceType.Gold);
            world.Clock.Advance(4 * 3600);
            season.Process();
            long expectedLoss = (long)System.Math.Ceiling(200 * SeasonalService.ConvoyLoss[2]);
            Assert.AreEqual(200 - expectedLoss, troops.GetCount("recruit_t1"));
            Assert.AreEqual(gold, world.Get(ResourceType.Gold));
            Assert.AreEqual(1, season.State.crystals);
            Assert.AreEqual(0, season.State.points);
            Assert.Greater(hospital.TotalInjured, 0, "most of the losses are saved as injured");
        }

        [Test]
        public void Convoy_ChanceGrowsWithPowerAndFallsWithRisk()
        {
            Assert.Greater(SeasonalService.SuccessChance(0, 100000), SeasonalService.SuccessChance(0, 0));
            Assert.LessOrEqual(SeasonalService.SuccessChance(0, long.MaxValue / 4), 0.95);
            Assert.Greater(SeasonalService.SuccessChance(0, 0), SeasonalService.SuccessChance(1, 0));
            Assert.Greater(SeasonalService.SuccessChance(1, 0), SeasonalService.SuccessChance(2, 0));
            for (int r = 1; r < 3; r++)
            {
                Assert.Greater(SeasonalService.ConvoyCargo[r], SeasonalService.ConvoyCargo[r - 1]);
                Assert.Greater(SeasonalService.ConvoyLoss[r], SeasonalService.ConvoyLoss[r - 1]);
                Assert.Greater(SeasonalService.ConvoyFuel[r], SeasonalService.ConvoyFuel[r - 1]);
            }
        }

        [Test]
        public void Convoy_HasADailyLimit()
        {
            for (int i = 0; i < SeasonalService.DailyConvoys; i++) Assert.AreEqual(SeasonResult.Success, season.StartConvoy(ConvoyRisk.Low, Army("recruit_t1", 30)), "convoy " + i);
            Assert.AreEqual(0, season.ConvoysLeft);
            Assert.AreEqual(SeasonResult.DailyLimit, season.StartConvoy(ConvoyRisk.Low, Army("recruit_t1", 30)));
            world.Clock.Advance(Day);
            Assert.AreEqual(SeasonalService.DailyConvoys, season.ConvoysLeft);
        }

        // ---------------------------------------------------------------- weekly front

        [Test]
        public void Front_OpensEachWeekWithGrowingHealth()
        {
            season.Process();
            Assert.IsTrue(season.FrontOpen);
            long week0 = season.State.front.maxHp;
            world.Clock.Now = SeasonalService.AnchorUtc + 8 * Day;
            season.Process();
            Assert.AreEqual(1, season.State.front.week);
            Assert.Greater(season.State.front.maxHp, week0);
        }

        [Test]
        public void Front_AttacksChipTheSharedPoolWithDailyAttemptsAndEnergy()
        {
            Assert.AreEqual(SeasonResult.NoEnergyOrSquad, season.AttackFront(out _));
            ArmSquad(100);
            long energy = world.Get(ResourceType.Energy);
            Assert.AreEqual(SeasonResult.Success, season.AttackFront(out BattleReportData report));
            Assert.AreEqual(energy - SeasonalService.FrontEnergy, world.Get(ResourceType.Energy));
            Assert.Greater(season.State.front.playerDamage, 0);
            Assert.AreEqual(season.State.front.maxHp - season.State.front.playerDamage, season.State.front.hp);
            Assert.Greater(season.State.points, 0);

            for (int i = 1; i < SeasonalService.FrontAttemptsPerDay; i++) { ArmSquad(100); Assert.AreEqual(SeasonResult.Success, season.AttackFront(out _)); }
            ArmSquad(100);
            Assert.AreEqual(SeasonResult.DailyLimit, season.AttackFront(out _));
            world.Clock.Advance(Day);
            Assert.AreEqual(SeasonalService.FrontAttemptsPerDay, season.FrontAttemptsLeft);
        }

        [Test]
        public void Front_SimulatedAlliesFinishItAndTheRewardIsPaidOnce()
        {
            ArmSquad(100);
            season.AttackFront(out _);
            season.State.front.hp = 1000;
            world.Clock.Advance(2 * 3600);
            season.Process();
            Assert.IsTrue(season.State.front.won);
            Assert.AreEqual(1, season.State.frontsWon);
            Assert.IsTrue(season.CanClaimFront);

            long diamonds = world.Get(ResourceType.Diamonds);
            Assert.AreEqual(SeasonResult.Success, season.ClaimFront());
            Assert.AreEqual(SeasonResult.NothingToDo, season.ClaimFront());
            Assert.AreEqual(diamonds + 25, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(SeasonResult.NotAvailable, season.AttackFront(out _), "a won front is closed");
        }

        [Test]
        public void Front_ANonParticipantGetsNoReward()
        {
            season.Process();
            season.State.front.hp = 0;
            season.State.front.won = true;
            Assert.IsFalse(season.CanClaimFront);
        }

        [Test]
        public void Front_AnUnfinishedFrontClosesAtTheEndOfTheWeek()
        {
            season.Process();
            Assert.IsTrue(season.FrontOpen);
            world.Clock.Now = SeasonalService.AnchorUtc + 7 * Day + 5;
            Assert.IsFalse(season.FrontOpen, "the old front ended with its week");
            season.Process();
            Assert.AreEqual(1, season.State.front.week);
        }

        // ---------------------------------------------------------------- quarantine hunts

        [Test]
        public void Hunt_CostsFuelEnergyAndAGiveCrystalsOnVictory()
        {
            Assert.AreEqual(SeasonResult.UnknownZone, season.HuntMutants("ghost", out _));
            Assert.AreEqual(SeasonResult.NoEnergyOrSquad, season.HuntMutants("q1", out _));
            ArmSquad(500);
            long fuel = world.Get(ResourceType.Fuel);
            world.Set(ResourceType.Fuel, 50);
            Assert.AreEqual(SeasonResult.CannotAfford, season.HuntMutants("q1", out _));
            Assert.AreEqual(50, world.Get(ResourceType.Fuel));
            world.Set(ResourceType.Fuel, fuel);

            long energy = world.Get(ResourceType.Energy);
            Assert.AreEqual(SeasonResult.Success, season.HuntMutants("q1", out BattleReportData report));
            Assert.IsTrue(report.victory);
            Assert.AreEqual(fuel - SeasonalService.HuntFuel, world.Get(ResourceType.Fuel));
            Assert.AreEqual(energy - SeasonalService.HuntEnergy, world.Get(ResourceType.Energy));
            Assert.AreEqual(15L * SeasonalService.Quarantine[0].level, season.State.crystals);
        }

        [Test]
        public void Hunt_HasADailyLimitAndHarderZonesPayMore()
        {
            for (int i = 0; i < SeasonalService.DailyHunts; i++) { ArmSquad(500); Assert.AreEqual(SeasonResult.Success, season.HuntMutants("q1", out _), "hunt " + i); }
            ArmSquad(500);
            Assert.AreEqual(SeasonResult.DailyLimit, season.HuntMutants("q1", out _));
            Assert.AreEqual(0, season.HuntsLeft);
            Assert.Greater(SeasonalService.Quarantine[2].level, SeasonalService.Quarantine[0].level);
        }

        // ---------------------------------------------------------------- shop and milestones

        [Test]
        public void Shop_SpendsCrystalsWithSeasonLimitsAndGivesTheFrame()
        {
            Assert.AreEqual(SeasonResult.UnknownItem, season.Buy("ghost"));
            season.State.crystals = 119;
            Assert.AreEqual(SeasonResult.CannotAfford, season.Buy("gold"));
            season.State.crystals = 1000;
            long gold = world.Get(ResourceType.Gold);
            Assert.AreEqual(SeasonResult.Success, season.Buy("gold"));
            Assert.AreEqual(gold + 8000, world.Get(ResourceType.Gold));
            Assert.AreEqual(880, season.State.crystals);

            Assert.AreEqual(SeasonResult.Success, season.Buy("frame"));
            CollectionAssert.Contains(cosmetics, "season_1_hunter");
            Assert.AreEqual(SeasonResult.DailyLimit, season.Buy("frame"), "one frame per season");
            season.State.crystals = 1000;
            world.Set(ResourceType.Gold, world.Wallet.GetCapacity(ResourceType.Gold));
            Assert.AreEqual(SeasonResult.NoRoom, season.Buy("gold"));
            Assert.AreEqual(1000, season.State.crystals, "nothing was spent");
        }

        [Test]
        public void Milestones_ArePaidOnceEachWhenReached()
        {
            Assert.AreEqual(SeasonResult.NothingToDo, season.ClaimMilestone(0));
            season.State.points = SeasonalService.MilestonePoints[1];
            Assert.IsTrue(season.MilestoneReached(1));
            Assert.IsFalse(season.MilestoneReached(2));
            long diamonds = world.Get(ResourceType.Diamonds);
            Assert.AreEqual(SeasonResult.Success, season.ClaimMilestone(0));
            Assert.AreEqual(SeasonResult.Success, season.ClaimMilestone(1));
            Assert.AreEqual(SeasonResult.AlreadyClaimed, season.ClaimMilestone(1));
            Assert.AreEqual(SeasonResult.NothingToDo, season.ClaimMilestone(2));
            Assert.AreEqual(SeasonResult.NothingToDo, season.ClaimMilestone(99));
            Assert.AreEqual(diamonds + 10 + 20, world.Get(ResourceType.Diamonds));
        }

        // ---------------------------------------------------------------- ranking

        [Test]
        public void ServerRanking_HasSixSimulatedServersAndPaysThePreviousSeasonOnce()
        {
            List<SeasonalService.ServerStanding> standings = season.Standings();
            Assert.AreEqual(6, standings.Count);
            Assert.AreEqual(1, standings.Count(s => s.ours));
            Assert.IsFalse(season.CanClaimServerReward);

            season.State.points = 4000;
            world.Clock.Now = SeasonalService.AnchorUtc + 29 * Day;
            season.Process();
            Assert.IsTrue(season.CanClaimServerReward);
            Assert.That(season.PreviousRank, Is.InRange(1, 6));
            long diamonds = world.Get(ResourceType.Diamonds);
            Assert.AreEqual(SeasonResult.Success, season.ClaimServerReward());
            Assert.AreEqual(SeasonResult.NothingToDo, season.ClaimServerReward());
            Assert.AreEqual(diamonds + SeasonalService.ServerRewards(season.PreviousRank)[0].amount, world.Get(ResourceType.Diamonds));
        }

        // ---------------------------------------------------------------- season change keeps permanent progress

        [Test]
        public void SeasonChange_ResetsOnlySeasonDataAndKeepsEverythingPermanent()
        {
            season.State.points = 900;
            season.State.crystals = 300;
            season.State.frontsWon = 2;
            season.State.shop.Add(new SeasonShopData { itemId = "gold", count = 3 });
            season.State.milestonesClaimed.Add(0);
            world.Data.world.research.Add(new ResearchLevelData { techId = "weapons", level = 4 });
            world.Data.heroes.Add(new HeroInstanceData { heroId = "marcus", level = 12, stars = 3 });
            troops.AddTroops("recruit_t1", 77);
            long level = world.Buildings.GetLevel(TestWorld.Hq);
            long gold = world.Get(ResourceType.Gold);
            world.Data.progress.profile.unlockedFrames.Add("season_1_hunter");

            world.Clock.Now = SeasonalService.AnchorUtc + SeasonalService.SeasonDays * Day + 10;
            season.Process();

            Assert.AreEqual(1, season.State.season);
            Assert.AreEqual(0, season.State.points);
            Assert.AreEqual(0, season.State.crystals);
            Assert.AreEqual(0, season.State.frontsWon);
            Assert.IsEmpty(season.State.shop);
            Assert.IsEmpty(season.State.milestonesClaimed);
            Assert.AreEqual(900, season.State.previousPoints);
            Assert.AreEqual(0, season.State.previousSeason);

            Assert.AreEqual(4, world.Data.world.research.Find(r => r.techId == "weapons").level);
            Assert.AreEqual(12, world.Data.heroes.Find(h => h.heroId == "marcus").level);
            Assert.AreEqual(77, troops.GetCount("recruit_t1"));
            Assert.AreEqual(level, world.Buildings.GetLevel(TestWorld.Hq));
            Assert.AreEqual(gold, world.Get(ResourceType.Gold));
            CollectionAssert.Contains(world.Data.progress.profile.unlockedFrames, "season_1_hunter");
        }

        [Test]
        public void SeasonChange_AConvoyOnTheRoadIsNotLostAndArrivesInTheNewSeason()
        {
            season.StartConvoy(ConvoyRisk.Low, Army("recruit_t1", 40));
            world.Clock.Now = SeasonalService.AnchorUtc + SeasonalService.SeasonDays * Day - 100; // the convoy is still travelling
            season.State.convoys[0].endUtc = world.Clock.Now + 200;
            season.Process();
            Assert.AreEqual(1, season.State.convoys.Count);
            world.Clock.Advance(300);
            season.Process();
            Assert.IsEmpty(season.State.convoys);
            Assert.Greater(troops.GetCount("recruit_t1"), 0, "the troops came home");
            Assert.AreEqual(1, season.State.season);
        }

        [Test]
        public void SeasonChange_NewSeasonShopAndLimitsStartFresh()
        {
            season.State.crystals = 1000;
            season.Buy("frame");
            Assert.AreEqual(SeasonResult.DailyLimit, season.Buy("frame"));
            world.Clock.Now = SeasonalService.AnchorUtc + SeasonalService.SeasonDays * Day + 5;
            season.Process();
            season.State.crystals = 1000;
            Assert.AreEqual(SeasonResult.Success, season.Buy("frame"));
            CollectionAssert.Contains(cosmetics, "season_2_hunter");
        }

        // ---------------------------------------------------------------- save

        [Test]
        public void Save_RoundTripKeepsTheSeasonState()
        {
            season.StartConvoy(ConvoyRisk.Low, Army("recruit_t1", 40));
            season.State.points = 321;
            season.State.crystals = 55;
            season.State.milestonesClaimed.Add(0);
            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.AreEqual(321, copy.season.points);
            Assert.AreEqual(55, copy.season.crystals);
            Assert.AreEqual(1, copy.season.convoys.Count);
            Assert.AreEqual(40, copy.season.convoys[0].troops[0].count);
            CollectionAssert.Contains(copy.season.milestonesClaimed, 0);
        }

        [Test]
        public void Migration_V13ToV14_StartsEmptyAndKeepsEverything()
        {
            world.Data.season = null;
            long food = world.Get(ResourceType.Food);
            SaveMigration.Migrate(world.Data, 13, TestWorld.StartTime);
            Assert.IsNotNull(world.Data.season);
            Assert.AreEqual(-1, world.Data.season.season);
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(15, SaveService.CurrentVersion);
        }

        [Test]
        public void Sanitize_RepairsBrokenSeasonData()
        {
            SeasonSaveData s = world.Data.season;
            s.points = -5;
            s.crystals = -9;
            s.convoys.Add(new ConvoyData { convoyId = "", risk = 1 });
            s.convoys.Add(new ConvoyData { convoyId = "ok", risk = 7, troops = new List<TroopStackData> { new TroopStackData { troopId = "ghost", count = 3 }, new TroopStackData { troopId = "recruit_t1", count = 4 } } });
            s.shop.Add(new SeasonShopData { itemId = "ghost", count = 1 });
            s.shop.Add(new SeasonShopData { itemId = "gold", count = 1 });
            s.shop.Add(new SeasonShopData { itemId = "gold", count = 2 });
            s.milestonesClaimed.AddRange(new[] { 0, 0, 77 });
            s.front.maxHp = 100;
            s.front.hp = 500;

            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);

            Assert.AreEqual(0, s.points);
            Assert.AreEqual(0, s.crystals);
            Assert.AreEqual(1, s.convoys.Count);
            Assert.AreEqual(2, s.convoys[0].risk);
            Assert.AreEqual(1, s.convoys[0].troops.Count);
            Assert.AreEqual(1, s.shop.Count);
            CollectionAssert.AreEqual(new[] { 0 }, s.milestonesClaimed);
            Assert.AreEqual(100, s.front.hp);
        }
    }
}
