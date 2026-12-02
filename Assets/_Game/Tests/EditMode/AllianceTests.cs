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
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 08 (OFFLINE SIMULATION - no real server): ranks, aid, technology, donations, shop, rally, garrison, Titan Hunt, competition.</summary>
    public sealed class AllianceTests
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
        private readonly List<(int kind, string target, long seconds)> aid = new List<(int, string, long)>();
        private bool jobExists;
        private readonly Dictionary<string, int> items = new Dictionary<string, int>();

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            aid.Clear();
            items.Clear();
            jobExists = true;
            world = TestWorld.Create();
            foreach (ResourceType t in new[] { ResourceType.Food, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold, ResourceType.Energy, ResourceType.Wood })
                world.Set(t, 500_000);
            world.Clock.Now = (TestWorld.StartTime / Day + 1) * Day + 3 * Day; // a Monday 00:00 UTC far from any boundary problem
            world.Clock.Now = (ProgressTracker.WeekIndex(TestWorld.StartTime) + 1) * 7 * Day - 3 * Day;
            Wire();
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
            alliance = new AllianceService(new AllianceContext
            {
                data = world.Data, wallet = world.Wallet, tracker = tracker, now = () => world.Clock.Now, onChanged = () => { }, battles = battles,
                addItem = (id, n) => { items.TryGetValue(id, out int have); items[id] = have + n; return n; },
                troopCount = troops.GetCount, changeTroops = troops.AddTroops, injure = hospital.ReceiveCasualties, research = _ => 1.0,
                applyAid = (kind, target, seconds) => { aid.Add((kind, target, seconds)); return jobExists; },
                hasJob = (kind, target) => jobExists
            });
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

        private void Found() => Assert.AreEqual(AllianceResult.Success, alliance.Create("Test Corps", "tst"));
        private void SetRank(AllianceRank rank) => alliance.Player.rank = (int)rank;

        private List<TroopStackData> Army(string id, long count)
        {
            troops.AddTroops(id, count);
            return new List<TroopStackData> { new TroopStackData { troopId = id, count = count } };
        }

        // ---------------------------------------------------------------- simulation honesty

        [Test]
        public void TheAllianceSystemIsLabelledAsAnOfflineSimulation()
        {
            Assert.IsTrue(AllianceService.IsSimulated);
            Assert.AreEqual(3, AllianceService.Directory().Count);
            Assert.IsTrue(Deadzone.Core.Loc.Has("alliance.simulated"));
        }

        // ---------------------------------------------------------------- membership

        [Test]
        public void Create_ChargesGoldMakesThePlayerR5AndRejectsBadInput()
        {
            long gold = world.Get(ResourceType.Gold);
            Assert.AreEqual(AllianceResult.InvalidName, alliance.Create("", "ABC"));
            Assert.AreEqual(AllianceResult.InvalidName, alliance.Create("Name", "A"));
            Assert.AreEqual(AllianceResult.InvalidName, alliance.Create(new string('x', 40), "ABC"));
            Assert.AreEqual(gold, world.Get(ResourceType.Gold));

            world.Set(ResourceType.Gold, 100);
            Assert.AreEqual(AllianceResult.CannotAfford, alliance.Create("Name", "ABC"));
            world.Set(ResourceType.Gold, gold);

            Assert.AreEqual(AllianceResult.Success, alliance.Create("Name", "abc"));
            Assert.AreEqual(gold - AllianceService.CreateCostGold, world.Get(ResourceType.Gold));
            Assert.AreEqual(AllianceRank.R5, alliance.PlayerRank);
            Assert.AreEqual("ABC", alliance.State.tag);
            Assert.AreEqual(11, alliance.State.members.Count);
            Assert.AreEqual(AllianceResult.AlreadyInAlliance, alliance.Create("Other", "XYZ"));
        }

        [Test]
        public void Join_PutsThePlayerAtR1UnderASimulatedLeader()
        {
            Assert.AreEqual(AllianceResult.UnknownAlliance, alliance.Join("nope"));
            Assert.AreEqual(AllianceResult.Success, alliance.Join("sim-iron"));
            Assert.AreEqual(AllianceRank.R1, alliance.PlayerRank);
            Assert.AreEqual(1, alliance.State.members.Count(m => m.rank == 5));
            Assert.IsFalse(alliance.Player.rank == 5);
            Assert.AreEqual(AllianceResult.AlreadyInAlliance, alliance.Join("sim-ash"));
        }

        [Test]
        public void Permissions_FollowTheRankTable()
        {
            Assert.IsTrue(AllianceService.Can(AllianceRank.R3, AllianceAction.StartRally));
            Assert.IsFalse(AllianceService.Can(AllianceRank.R2, AllianceAction.StartRally));
            foreach (AllianceAction a in new[] { AllianceAction.Invite, AllianceAction.Kick, AllianceAction.Promote, AllianceAction.EditNotice, AllianceAction.Restock, AllianceAction.StartTitanHunt, AllianceAction.SetRecommendedTech })
            {
                Assert.IsTrue(AllianceService.Can(AllianceRank.R4, a), a.ToString());
                Assert.IsFalse(AllianceService.Can(AllianceRank.R3, a), a.ToString());
            }
            Assert.IsTrue(AllianceService.Can(AllianceRank.R5, AllianceAction.Disband));
            Assert.IsFalse(AllianceService.Can(AllianceRank.R4, AllianceAction.Disband));
            Assert.IsFalse(AllianceService.Can(AllianceRank.R4, AllianceAction.TransferLeader));
        }

        [Test]
        public void RankManagement_OfficersOnlyTouchLowerRanksAndNeverReachTheirOwnRank()
        {
            alliance.Join("sim-iron");
            string r2 = alliance.State.members.First(m => m.rank == 2).memberId;
            Assert.AreEqual(AllianceResult.NoPermission, alliance.Promote(r2), "an R1 cannot promote");
            Assert.AreEqual(AllianceResult.NoPermission, alliance.Kick(r2));

            SetRank(AllianceRank.R4);
            Assert.AreEqual(AllianceResult.Success, alliance.Promote(r2));
            Assert.AreEqual(3, alliance.Member(r2).rank);
            Assert.AreEqual(AllianceResult.NoPermission, alliance.Promote(r2), "R4 may not create another R4");
            Assert.AreEqual(AllianceResult.Success, alliance.Demote(r2));
            string r4 = alliance.State.members.First(m => m.rank == 4).memberId;
            Assert.AreEqual(AllianceResult.NoPermission, alliance.Kick(r4), "an equal rank cannot be kicked");
            Assert.AreEqual(AllianceResult.Success, alliance.Kick(r2));
            Assert.IsNull(alliance.Member(r2));
            Assert.AreEqual(AllianceResult.UnknownMember, alliance.Kick("player"));
        }

        [Test]
        public void Leadership_CanBeTransferredAndALeaderMustTransferBeforeLeaving()
        {
            Found();
            Assert.AreEqual(AllianceResult.LeaderMustTransfer, alliance.Leave());
            string target = alliance.State.members.First(m => m.rank == 4).memberId;
            Assert.AreEqual(AllianceResult.Success, alliance.TransferLeadership(target));
            Assert.AreEqual(AllianceRank.R4, alliance.PlayerRank);
            Assert.AreEqual(5, alliance.Member(target).rank);
            Assert.AreEqual(AllianceResult.NoPermission, alliance.TransferLeadership(target));
            Assert.AreEqual(AllianceResult.Success, alliance.Leave());
            Assert.IsFalse(alliance.Joined);
            Assert.AreEqual(AllianceResult.NotInAlliance, alliance.Leave());
        }

        [Test]
        public void Disband_NeedsR5AndSendsStationedTroopsHome()
        {
            Found();
            alliance.Garrison(Army("recruit_t1", 30));
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));
            SetRank(AllianceRank.R4);
            Assert.AreEqual(AllianceResult.NoPermission, alliance.Disband());
            SetRank(AllianceRank.R5);
            Assert.AreEqual(AllianceResult.Success, alliance.Disband());
            Assert.IsFalse(alliance.Joined);
            Assert.AreEqual(30, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void Notice_IsLimitedToOfficers()
        {
            alliance.Join("sim-iron");
            Assert.AreEqual(AllianceResult.NoPermission, alliance.SetNotice("hello"));
            SetRank(AllianceRank.R4);
            Assert.AreEqual(AllianceResult.Success, alliance.SetNotice(new string('n', 500)));
            Assert.AreEqual(120, alliance.State.notice.Length);
        }

        // ---------------------------------------------------------------- aid

        [Test]
        public void Aid_SimulatedMembersHelpOverTimeAndTheRequestEnds()
        {
            Found();
            Assert.AreEqual(AllianceResult.Success, alliance.RequestAid(0, "hq"));
            Assert.AreEqual(AllianceResult.AlreadyRunning, alliance.RequestAid(0, "hq"));
            alliance.Process();
            Assert.IsEmpty(aid, "nobody helped yet");

            world.Clock.Advance(AllianceService.AidIntervalSeconds * 2);
            alliance.Process();
            Assert.AreEqual(2 * 60, aid.Sum(a => a.seconds));

            world.Clock.Advance(Day); // offline break: all remaining helps arrive at once
            alliance.Process();
            Assert.AreEqual(alliance.AidHelpSlots * 60, aid.Sum(a => a.seconds));
            Assert.IsEmpty(alliance.State.aidRequests);
            alliance.Process();
            Assert.AreEqual(alliance.AidHelpSlots * 60, aid.Sum(a => a.seconds), "no second payout");
        }

        [Test]
        public void Aid_NeedsARealJobAndStopsWhenTheJobIsGone()
        {
            Found();
            jobExists = false;
            Assert.AreEqual(AllianceResult.NothingToDo, alliance.RequestAid(1, "weapons"));
            jobExists = true;
            Assert.AreEqual(AllianceResult.Success, alliance.RequestAid(1, "weapons"));
            jobExists = false;
            world.Clock.Advance(AllianceService.AidIntervalSeconds);
            alliance.Process();
            Assert.IsEmpty(alliance.State.aidRequests, "a finished job ends the request");
        }

        [Test]
        public void Aid_TechnologyRaisesHelpSlotsAndStrength()
        {
            Found();
            Assert.AreEqual(5, alliance.AidHelpSlots);
            alliance.State.techs.Add(new AllianceTechData { techId = "aid", level = 4 });
            Assert.AreEqual(7, alliance.AidHelpSlots);
        }

        [Test]
        public void HelpingOthers_PaysCreditsHasADailyCapAndCannotRepeat()
        {
            Found();
            List<string> requests = alliance.OtherRequests();
            Assert.AreEqual(3, requests.Count);
            long credits = world.Get(ResourceType.AllianceCredits);
            Assert.AreEqual(AllianceResult.Success, alliance.HelpOther(requests[0]));
            Assert.AreEqual(AllianceResult.NothingToDo, alliance.HelpOther(requests[0]));
            Assert.AreEqual(AllianceResult.NothingToDo, alliance.HelpOther("ghost"));
            Assert.AreEqual(credits + 5, world.Get(ResourceType.AllianceCredits));
            Assert.AreEqual(10, alliance.Player.contribution);

            for (int hour = 0; hour < 4; hour++)
            {
                world.Clock.Advance(3600);
                foreach (string id in alliance.OtherRequests()) alliance.HelpOther(id);
            }
            Assert.AreEqual(0, alliance.HelpsLeft);
            world.Clock.Advance(3600);
            string extra = alliance.OtherRequests()[0];
            Assert.AreEqual(AllianceResult.DailyLimit, alliance.HelpOther(extra));
        }

        // ---------------------------------------------------------------- technology and donations

        [Test]
        public void Donate_GivesCreditsContributionAndTechnologyExperience()
        {
            Found();
            long food = world.Get(ResourceType.Food);
            long creditsBefore = world.Get(ResourceType.AllianceCredits);
            Assert.AreEqual(AllianceResult.Success, alliance.Donate("gather", ResourceType.Food, 5000));
            Assert.AreEqual(food - 5000, world.Get(ResourceType.Food));
            Assert.AreEqual(creditsBefore + 50, world.Get(ResourceType.AllianceCredits));
            Assert.AreEqual(50, alliance.Player.contribution);
            Assert.AreEqual(500, alliance.State.techs.Find(t => t.techId == "gather").exp);
        }

        [Test]
        public void Donate_RejectsInvalidRequestsWithoutCharging()
        {
            Found();
            long food = world.Get(ResourceType.Food);
            Assert.AreEqual(AllianceResult.UnknownTech, alliance.Donate("ghost", ResourceType.Food, 1000));
            Assert.AreEqual(AllianceResult.InvalidAmount, alliance.Donate("gather", ResourceType.Food, 50));
            Assert.AreEqual(AllianceResult.InvalidAmount, alliance.Donate("gather", ResourceType.Energy, 1000));
            world.Set(ResourceType.Food, 500);
            Assert.AreEqual(AllianceResult.CannotAfford, alliance.Donate("gather", ResourceType.Food, 1000));
            Assert.AreEqual(500, world.Get(ResourceType.Food));
            world.Set(ResourceType.Food, food);
            world.Set(ResourceType.AllianceCredits, world.Wallet.GetCapacity(ResourceType.AllianceCredits));
            Assert.AreEqual(AllianceResult.NoRoom, alliance.Donate("gather", ResourceType.Food, 1000));
            Assert.AreEqual(food, world.Get(ResourceType.Food));
        }

        [Test]
        public void Donate_LevelsTheTechnologyAndStopsAtTheDailyLimit()
        {
            Found();
            for (int i = 0; i < AllianceService.DailyDonations; i++) Assert.AreEqual(AllianceResult.Success, alliance.Donate("attack", ResourceType.Gold, 6000), "donation " + i);
            Assert.AreEqual(AllianceResult.DailyLimit, alliance.Donate("attack", ResourceType.Gold, 6000));
            Assert.GreaterOrEqual(alliance.TechLevel("attack"), 1);
            Assert.Greater(alliance.Multiplier(ResearchEffect.TroopAttack), 1.0);
            world.Clock.Advance(Day);
            Assert.AreEqual(AllianceService.DailyDonations, alliance.DonationsLeft);
            Assert.AreEqual(AllianceResult.Success, alliance.Donate("attack", ResourceType.Gold, 6000));
        }

        [Test]
        public void TechnologyBonuses_OnlyApplyInsideAnAlliance()
        {
            Assert.AreEqual(1.0, alliance.Multiplier(ResearchEffect.GatherSpeed));
            Found();
            alliance.State.techs.Add(new AllianceTechData { techId = "gather", level = 5 });
            alliance.State.techs.Add(new AllianceTechData { techId = "defense", level = 4 });
            Assert.AreEqual(1.10, alliance.Multiplier(ResearchEffect.GatherSpeed), 1e-9);
            Assert.AreEqual(1.06, alliance.Multiplier(ResearchEffect.TroopDefense), 1e-9);
            Assert.AreEqual(1.0, alliance.Multiplier(ResearchEffect.MarchSpeed), 1e-9);
        }

        [Test]
        public void RecommendedTechnology_IsAnOfficerAction()
        {
            alliance.Join("sim-iron");
            Assert.AreEqual(AllianceResult.NoPermission, alliance.SetRecommendedTech("gather"));
            SetRank(AllianceRank.R4);
            Assert.AreEqual(AllianceResult.UnknownTech, alliance.SetRecommendedTech("ghost"));
            Assert.AreEqual(AllianceResult.Success, alliance.SetRecommendedTech("gather"));
            Assert.AreEqual("gather", alliance.State.recommendedTech);
        }

        // ---------------------------------------------------------------- shop

        [Test]
        public void Shop_SpendsCreditsHasDailyLimitsAndRestockAddsOne()
        {
            Found();
            world.Set(ResourceType.AllianceCredits, 2000);
            AllianceShopItem diamonds = AllianceService.ShopItems.First(i => i.id == "diamonds");
            long before = world.Get(ResourceType.Gold);
            Assert.AreEqual(AllianceResult.Success, alliance.Buy("diamonds"));
            Assert.AreEqual(before + 30, world.Get(ResourceType.Gold));
            Assert.AreEqual(2000 - diamonds.creditCost, world.Get(ResourceType.AllianceCredits));
            Assert.AreEqual(AllianceResult.DailyLimit, alliance.Buy("diamonds"));

            Assert.AreEqual(AllianceResult.Success, alliance.Restock());
            Assert.AreEqual(AllianceResult.AlreadyRunning, alliance.Restock());
            Assert.AreEqual(AllianceResult.Success, alliance.Buy("diamonds"), "restock gives one more today");
            world.Clock.Advance(Day);
            Assert.AreEqual(AllianceResult.Success, alliance.Buy("diamonds"));
        }

        [Test]
        public void Shop_RejectsUnknownBrokeFullAndForbiddenRequests()
        {
            Assert.AreEqual(AllianceResult.NotInAlliance, alliance.Buy("food"));
            alliance.Join("sim-iron");
            Assert.AreEqual(AllianceResult.UnknownItem, alliance.Buy("ghost"));
            world.Set(ResourceType.AllianceCredits, 10);
            Assert.AreEqual(AllianceResult.CannotAfford, alliance.Buy("food"));
            Assert.AreEqual(10, world.Get(ResourceType.AllianceCredits));
            world.Set(ResourceType.AllianceCredits, 500);
            world.Set(ResourceType.Food, world.Wallet.GetCapacity(ResourceType.Food));
            Assert.AreEqual(AllianceResult.NoRoom, alliance.Buy("food"));
            Assert.AreEqual(500, world.Get(ResourceType.AllianceCredits));
            Assert.AreEqual(AllianceResult.NoPermission, alliance.Restock());
            Assert.AreEqual(AllianceResult.Success, alliance.Buy("ticket"));
            Assert.AreEqual(1, items["recruitment_ticket"]);
        }

        // ---------------------------------------------------------------- garrison and reinforcements

        [Test]
        public void Garrison_HoldsTroopsWithinTheRankCapacityAndRecallsThem()
        {
            Found();
            Assert.AreEqual(AllianceService.GarrisonBase + 5 * AllianceService.GarrisonPerRank, alliance.GarrisonCapacity);
            Assert.AreEqual(AllianceResult.NotEnoughTroops, alliance.Garrison(new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 5 } }));
            Assert.AreEqual(AllianceResult.InvalidAmount, alliance.Garrison(Army("recruit_t1", alliance.GarrisonCapacity + 1)));
            Assert.AreEqual(AllianceResult.InvalidAmount, alliance.Garrison(new List<TroopStackData> { new TroopStackData { troopId = "ghost", count = 1 } }));

            troops.AddTroops("recruit_t1", -troops.GetCount("recruit_t1"));
            Assert.AreEqual(AllianceResult.Success, alliance.Garrison(Army("recruit_t1", 40)));
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));
            Assert.AreEqual(40, alliance.GarrisonCount);
            Assert.AreEqual(1, alliance.RecallGarrison());
            Assert.AreEqual(40, troops.GetCount("recruit_t1"));
            Assert.AreEqual(0, alliance.RecallGarrison());
        }

        [Test]
        public void Reinforcements_ReturnOnceWithCreditsAndContribution()
        {
            Found();
            string member = alliance.State.members.First(m => !m.isPlayer).memberId;
            Assert.AreEqual(AllianceResult.UnknownMember, alliance.Reinforce("ghost", Army("recruit_t1", 5)));
            Assert.AreEqual(AllianceResult.UnknownMember, alliance.Reinforce("player", Army("recruit_t1", 5)));
            troops.AddTroops("recruit_t1", -troops.GetCount("recruit_t1"));
            Assert.AreEqual(AllianceResult.Success, alliance.Reinforce(member, Army("heavy_infantry_t1", 20)));
            Assert.AreEqual(0, troops.GetCount("heavy_infantry_t1"));

            world.Clock.Advance(AllianceService.ReinforceSeconds - 1);
            alliance.Process();
            Assert.AreEqual(0, troops.GetCount("heavy_infantry_t1"));
            world.Clock.Advance(1);
            long credits = world.Get(ResourceType.AllianceCredits);
            alliance.Process();
            Assert.AreEqual(20, troops.GetCount("heavy_infantry_t1"));
            Assert.Greater(world.Get(ResourceType.AllianceCredits), credits);
            alliance.Process();
            Assert.AreEqual(20, troops.GetCount("heavy_infantry_t1"), "returns exactly once");
        }

        // ---------------------------------------------------------------- rally

        private static WorldNode WeakNode() => WorldMap.Nodes.Where(n => n.IsFightable && n.kind != WorldNodeKind.MutantBoss).OrderBy(n => n.level).First();

        [Test]
        public void Rally_NeedsRankTargetAndHappensOnce()
        {
            alliance.Join("sim-iron");
            Assert.AreEqual(AllianceResult.NoPermission, alliance.StartRally(WeakNode().id));
            SetRank(AllianceRank.R3);
            Assert.AreEqual(AllianceResult.InvalidTarget, alliance.StartRally("ghost"));
            Assert.AreEqual(AllianceResult.InvalidTarget, alliance.StartRally("base"));
            Assert.AreEqual(AllianceResult.InvalidTarget, alliance.StartRally(WorldMap.Nodes.First(n => n.IsGatherable).id));
            Assert.AreEqual(AllianceResult.Success, alliance.StartRally(WeakNode().id));
            Assert.AreEqual(AllianceResult.AlreadyRunning, alliance.StartRally(WeakNode().id));
            Assert.IsTrue(alliance.RallyActive);
        }

        [Test]
        public void Rally_JoinedTroopsFightAndComeBackWithLoot()
        {
            Found();
            alliance.StartRally(WeakNode().id);
            long gold = world.Get(ResourceType.Gold);
            List<ResourceAmount> lootPreview = WorldMap.Loot(WeakNode()).Select(l => new ResourceAmount { type = l.Key, amount = l.Value * 3 }).ToList();
            ResourceType lootType = lootPreview[0].type;
            long before = world.Get(lootType);

            troops.AddTroops("heavy_infantry_t1", -troops.GetCount("heavy_infantry_t1"));
            Assert.AreEqual(AllianceResult.NotEnoughTroops, alliance.JoinRally(new List<TroopStackData> { new TroopStackData { troopId = "heavy_infantry_t1", count = 5 } }));
            Assert.AreEqual(AllianceResult.Success, alliance.JoinRally(Army("heavy_infantry_t1", 200)));
            Assert.AreEqual(0, troops.GetCount("heavy_infantry_t1"));

            world.Clock.Advance(AllianceService.RallyJoinSeconds - 1);
            alliance.Process();
            Assert.IsTrue(alliance.RallyActive, "the join window is still open");
            Assert.AreEqual(AllianceResult.Success, alliance.JoinRally(Army("recruit_t1", 10)));
            world.Clock.Advance(1);
            alliance.Process();

            Assert.IsFalse(alliance.RallyActive);
            Assert.IsTrue(alliance.State.rally.victory, "the simulated members fight too");
            Assert.Greater(world.Get(lootType), before, "loot is paid");
            long after = world.Get(lootType);
            Assert.Greater(troops.GetCount("heavy_infantry_t1"), 0, "survivors come home");
            alliance.Process();
            Assert.AreEqual(after, world.Get(lootType), "fought once");
            Assert.AreEqual(AllianceResult.NotAvailable, alliance.JoinRally(Army("recruit_t1", 1)));
            Assert.AreEqual("rally", alliance.State.reports[0].kind);
        }

        [Test]
        public void Rally_WithoutJoiningGivesNoLoot()
        {
            Found();
            alliance.StartRally(WeakNode().id);
            long before = world.Get(WorldMap.Loot(WeakNode())[0].Key);
            world.Clock.Advance(AllianceService.RallyJoinSeconds);
            alliance.Process();
            Assert.IsFalse(alliance.RallyActive);
            Assert.AreEqual(before, world.Get(WorldMap.Loot(WeakNode())[0].Key));
        }

        [Test]
        public void Rally_LeavingTheAllianceReturnsTheJoinedTroops()
        {
            Found();
            alliance.StartRally(WeakNode().id);
            troops.AddTroops("recruit_t1", -troops.GetCount("recruit_t1"));
            alliance.JoinRally(Army("recruit_t1", 25));
            alliance.TransferLeadership(alliance.State.members.First(m => m.rank == 4).memberId);
            Assert.AreEqual(AllianceResult.Success, alliance.Leave());
            Assert.AreEqual(25, troops.GetCount("recruit_t1"));
        }

        // ---------------------------------------------------------------- Titan Hunt

        private void ArmSquad(long count)
        {
            troops.AddTroops("heavy_infantry_t1", count - troops.GetCount("heavy_infantry_t1"));
            squad.Squad.slots.Clear();
            squad.Squad.slots.Add(new SquadSlotData { troopId = "heavy_infantry_t1", count = count, row = CombatRow.Front });
        }

        [Test]
        public void TitanHunt_StartsOnlyForOfficersAndOnceAtATime()
        {
            alliance.Join("sim-iron");
            Assert.AreEqual(AllianceResult.NoPermission, alliance.StartTitanHunt());
            SetRank(AllianceRank.R4);
            Assert.AreEqual(AllianceResult.Success, alliance.StartTitanHunt());
            Assert.IsTrue(alliance.TitanActive);
            // AL.06: the weekly boss applies its hp scale (Venom 0.85 etc.); the base value stays the reference.
            long expectedHp = (long)(AllianceService.TitanHpPerLevel * AllianceBossCatalog.BossForWeek(world.Clock.Now).hpScale);
            Assert.AreEqual(expectedHp, alliance.State.titan.maxHp);
            Assert.IsNotEmpty(alliance.State.titan.bossId);
            Assert.AreEqual(AllianceResult.AlreadyRunning, alliance.StartTitanHunt());
        }

        [Test]
        public void TitanHunt_AttacksChipTheSharedPoolWithDailyAttemptsAndEnergy()
        {
            Found();
            Assert.AreEqual(AllianceResult.NotAvailable, alliance.AttackTitan(out _));
            alliance.StartTitanHunt();
            ArmSquad(100);
            long energy = world.Get(ResourceType.Energy);

            Assert.AreEqual(AllianceResult.Success, alliance.AttackTitan(out BattleReportData report));
            Assert.AreEqual(energy - AllianceService.TitanEnergyCost, world.Get(ResourceType.Energy));
            Assert.Greater(alliance.TitanDamage("player"), 0);
            Assert.AreEqual(alliance.State.titan.maxHp - alliance.TitanDamage("player"), alliance.State.titan.hp);
            Assert.Greater(alliance.Player.contribution, 0);

            for (int i = 1; i < AllianceService.TitanAttemptsPerDay; i++) { ArmSquad(100); Assert.AreEqual(AllianceResult.Success, alliance.AttackTitan(out _)); }
            ArmSquad(100);
            Assert.AreEqual(0, alliance.TitanAttemptsLeft);
            Assert.AreEqual(AllianceResult.DailyLimit, alliance.AttackTitan(out _));
            world.Clock.Advance(Day);
            Assert.AreEqual(AllianceService.TitanAttemptsPerDay, alliance.TitanAttemptsLeft);
        }

        [Test]
        public void TitanHunt_NeedsASquadAndEnergyAndChargesNothingOtherwise()
        {
            Found();
            alliance.StartTitanHunt();
            squad.Squad.slots.Clear();
            Assert.AreEqual(AllianceResult.NoEnergyOrSquad, alliance.AttackTitan(out _));
            ArmSquad(50);
            world.Set(ResourceType.Energy, 1);
            Assert.AreEqual(AllianceResult.NoEnergyOrSquad, alliance.AttackTitan(out _));
            Assert.AreEqual(1, world.Get(ResourceType.Energy));
            Assert.AreEqual(alliance.State.titan.maxHp, alliance.State.titan.hp);
        }

        [Test]
        public void TitanHunt_SimulatedMembersFinishItAndTheRewardIsClaimedOnce()
        {
            Found();
            alliance.StartTitanHunt();
            ArmSquad(100);
            alliance.AttackTitan(out _);
            world.Clock.Advance(20 * 3600);
            alliance.Process();
            Assert.IsTrue(alliance.State.titan.defeated, "ten simulated members defeat it within the day");
            Assert.AreEqual(0, alliance.State.titan.hp);
            Assert.IsTrue(alliance.CanClaimTitan);
            Assert.AreEqual(AllianceResult.NothingToDo, alliance.StartTitanHunt(), "claim first");

            long diamonds = world.Get(ResourceType.Gold);
            Assert.AreEqual(AllianceResult.Success, alliance.ClaimTitan());
            Assert.AreEqual(AllianceResult.NothingToDo, alliance.ClaimTitan());
            Assert.GreaterOrEqual(world.Get(ResourceType.Gold), diamonds + 50);
            Assert.AreEqual(AllianceResult.Success, alliance.StartTitanHunt(), "a new hunt after the claim");
            Assert.AreEqual(2, alliance.State.titan.huntNumber);
            Assert.Greater(alliance.State.titan.level, 1 - 1);
        }

        [Test]
        public void TitanHunt_FailsWhenTheTimeRunsOut()
        {
            Found();
            alliance.StartTitanHunt();
            alliance.State.members.ForEach(m => { if (!m.isPlayer) m.power = 0; });
            world.Clock.Advance(AllianceService.TitanHours * 3600L + 5);
            alliance.Process();
            Assert.IsFalse(alliance.TitanActive);
            Assert.IsFalse(alliance.State.titan.defeated);
            Assert.IsFalse(alliance.CanClaimTitan);
            Assert.AreEqual("titan", alliance.State.reports[0].kind);
            Assert.IsFalse(alliance.State.reports[0].victory);
        }

        // ---------------------------------------------------------------- competition

        [Test]
        public void Competition_HasSixAlliancesAndPaysThePreviousWeekOnce()
        {
            Found();
            List<AllianceService.Standing> standings = alliance.Standings();
            Assert.AreEqual(6, standings.Count);
            Assert.AreEqual(1, standings.Count(s => s.ours));
            Assert.IsTrue(standings.Zip(standings.Skip(1), (a, b) => a.score >= b.score).All(ok => ok));
            Assert.IsFalse(alliance.CanClaimCompetition);

            alliance.Player.weeklyContribution = 5000;
            world.Clock.Advance(8 * Day);
            alliance.Process();
            Assert.IsTrue(alliance.CanClaimCompetition);
            int rank = alliance.PreviousRank;
            Assert.That(rank, Is.InRange(1, 6));
            long diamonds = world.Get(ResourceType.Gold);
            Assert.AreEqual(AllianceResult.Success, alliance.ClaimCompetition());
            Assert.AreEqual(AllianceResult.NothingToDo, alliance.ClaimCompetition());
            Assert.AreEqual(diamonds + AllianceService.CompetitionRewards(rank)[0].amount, world.Get(ResourceType.Gold));
            Assert.AreEqual(0, alliance.Player.weeklyContribution, "a new week starts from zero");
        }

        [Test]
        public void Competition_BetterRanksPayMore()
        {
            long Diamonds(int rank) => AllianceService.CompetitionRewards(rank)[0].amount;
            Assert.Greater(Diamonds(1), Diamonds(2));
            Assert.Greater(Diamonds(2), Diamonds(3));
            Assert.Greater(Diamonds(3), Diamonds(4));
            Assert.AreEqual(Diamonds(4), Diamonds(6));
        }

        [Test]
        public void Competition_ContributionRaisesTheScore()
        {
            Found();
            long low = alliance.Standings().First(s => s.ours).score;
            alliance.Player.weeklyContribution += 100000;
            Assert.Greater(alliance.Standings().First(s => s.ours).score, low);
        }

        // ---------------------------------------------------------------- save

        [Test]
        public void Save_RoundTripKeepsTheWholeAllianceState()
        {
            Found();
            alliance.Donate("gather", ResourceType.Food, 5000);
            alliance.StartTitanHunt();
            alliance.Garrison(Army("recruit_t1", 10));
            alliance.RequestAid(0, "hq");
            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.IsTrue(copy.alliance.joined);
            Assert.AreEqual("TST", copy.alliance.tag);
            Assert.AreEqual(11, copy.alliance.members.Count);
            Assert.AreEqual(500, copy.alliance.techs[0].exp);
            Assert.IsTrue(copy.alliance.titan.active);
            Assert.AreEqual(10, copy.alliance.garrison[0].count);
            Assert.AreEqual(1, copy.alliance.aidRequests.Count);
        }

        [Test]
        public void Migration_V11ToV12_StartsWithoutAnAllianceAndKeepsEverything()
        {
            world.Data.alliance = null;
            long food = world.Get(ResourceType.Food);
            SaveMigration.Migrate(world.Data, 11, TestWorld.StartTime);
            Assert.IsNotNull(world.Data.alliance);
            Assert.IsFalse(world.Data.alliance.joined);
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(16, SaveService.CurrentVersion);
        }

        [Test]
        public void Sanitize_DropsABrokenMembershipAndBadEntries()
        {
            AllianceSaveData a = world.Data.alliance;
            a.joined = true; // joined, but the player is missing from the member list
            a.members.Add(new AllianceMemberData { memberId = "sim-0", rank = 9 });
            a.techs.Add(new AllianceTechData { techId = "ghost", level = 3 });
            a.techs.Add(new AllianceTechData { techId = "gather", level = 99 });
            a.garrison.Add(new TroopStackData { troopId = "ghost", count = 5 });
            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);
            Assert.IsFalse(a.joined);
            Assert.AreEqual(0, a.members.Count);
            Assert.AreEqual(1, a.techs.Count);
            Assert.AreEqual(AllianceService.MaxTechLevel, a.techs[0].level);
            Assert.AreEqual(0, a.garrison.Count);
        }

        [Test]
        public void Emblem_LeaderCanSet_OthersCannot_AndOutOfRangeIsRejected()
        {
            Found();
            Assert.AreEqual(0, alliance.EmblemShape);
            Assert.AreEqual(AllianceResult.Success, alliance.SetEmblem(4, 2));
            Assert.AreEqual(4, alliance.EmblemShape);
            Assert.AreEqual(2, alliance.EmblemColor);
            Assert.AreEqual(AllianceResult.InvalidAmount, alliance.SetEmblem(AllianceService.EmblemShapeCount, 0));
            Assert.AreEqual(AllianceResult.InvalidAmount, alliance.SetEmblem(0, AllianceService.EmblemColorCount));
            SetRank(AllianceRank.R1);
            Assert.AreEqual(AllianceResult.NoPermission, alliance.SetEmblem(1, 1));
            Assert.AreEqual(4, alliance.EmblemShape, "the rejected change leaves the emblem untouched");
        }
    }
}
