using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.UI;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// 05.05 march control: several armies at once, recall rules, save/reload in every phase, respawn rules and the limit change.
    /// Every settlement must happen exactly once, whatever the order of Process calls and reloads.
    /// </summary>
    public sealed class MarchControlTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private TroopService troops;
        private HospitalService hospital;
        private MarchService marches;
        private int maxMarches = 2;
        private readonly List<Object> created = new List<Object>();

        private static System.Func<BuildingType, int> LevelOf(TestWorld w) => type =>
        {
            int best = 0;
            foreach (BuildingInstanceData instance in w.Buildings.Instances)
            {
                BuildingDefinition d = w.Buildings.GetDefinition(instance.buildingId);
                if (d != null && d.type == type) best = Mathf.Max(best, instance.level);
            }
            return best;
        };

        [SetUp]
        public void SetUp()
        {
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            foreach (ResourceType t in new[] { ResourceType.Food, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold, ResourceType.Energy, ResourceType.Wood })
                world.Set(t, 100_000);
            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(heroDb);
            maxMarches = 2;
            Wire();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private void Wire()
        {
            troops = new TroopService(world.Data, world.Wallet, world.Clock, LevelOf(world), 80, 1, () => { });
            hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
            marches = new MarchService(world.Data, troops, hospital, world.Wallet, world.Clock, () => maxMarches, null, () => { });
        }

        private void Reload()
        {
            world = world.Reload(0);
            Wire();
        }

        private static WorldNode NearestVisible(System.Func<WorldNode, bool> filter, int skip = 0) =>
            WorldMap.Nodes.Where(n => n.kind != WorldNodeKind.PlayerBase && WorldMap.IsVisible(n.x, n.y, WorldMap.StartRadius) && filter(n))
                .OrderBy(n => WorldMap.Distance(n.x, n.y)).Skip(skip).First();

        private List<TroopStackData> Army(string troopId, long count)
        {
            troops.AddTroops(troopId, count);
            return new List<TroopStackData> { new TroopStackData { troopId = troopId, count = count } };
        }

        // ---------------------------------------------------------------- several armies

        [Test]
        public void TwoMarches_SettleIndependently_AndOnlyOnce()
        {
            WorldNode a = NearestVisible(n => n.IsGatherable);
            WorldNode b = NearestVisible(n => n.IsGatherable, 1);
            long beforeA = world.Get(a.resource), beforeB = world.Get(b.resource);
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(a.id, Army("recruit_t1", 10), out MarchData first));
            world.Clock.Advance(1);
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(b.id, Army("recruit_t1", 20), out MarchData second));
            Assert.AreEqual(2, marches.Marches.Count);
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));

            // Walk the first army through its phases; the second one is settled by the same Process calls without being disturbed.
            world.Clock.Advance(first.arriveUtc - world.Clock.Now);
            marches.Process();
            Assert.AreEqual(MarchPhase.Working, first.phase);
            world.Clock.Advance(first.workEndUtc - world.Clock.Now);
            marches.Process();
            world.Clock.Advance(first.returnUtc - world.Clock.Now);
            marches.Process();
            Assert.IsFalse(marches.Marches.Contains(first), "the first army is home");
            Assert.GreaterOrEqual(troops.GetCount("recruit_t1"), 10);
            Assert.LessOrEqual(troops.GetCount("recruit_t1"), 30);

            world.Clock.Advance(1_000_000);
            marches.Process();
            marches.Process();
            marches.Process();
            Assert.AreEqual(0, marches.Marches.Count);
            Assert.AreEqual(30, troops.GetCount("recruit_t1"), "every soldier is home exactly once");
            Assert.Greater(world.Get(a.resource), beforeA - 1);
            long paidA = a.resource == b.resource ? 0 : world.Get(a.resource) - beforeA;
            long paidB = a.resource == b.resource ? 0 : world.Get(b.resource) - beforeB;
            if (a.resource != b.resource) { Assert.Greater(paidA, 0); Assert.Greater(paidB, 0); }
            Assert.AreEqual(WorldMap.StartRadius + 2, marches.ExploredRadius, "each successful return reveals one ring");
        }

        // ---------------------------------------------------------------- reload in every phase

        [Test]
        public void ReloadInEveryPhase_SettlesExactlyOnce()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            long before = world.Get(node.resource);
            marches.Dispatch(node.id, Army("recruit_t1", 10), out MarchData march);

            Reload();                                                  // outbound
            Assert.AreEqual(1, marches.Marches.Count);
            Assert.AreEqual(MarchPhase.Outbound, marches.Marches[0].phase);
            Assert.AreEqual(0, troops.GetCount("recruit_t1"), "troops stay away across a reload");

            world.Clock.Advance(march.arriveUtc - world.Clock.Now);
            marches.Process();
            Reload();                                                  // working
            Assert.AreEqual(MarchPhase.Working, marches.Marches[0].phase);
            long carried = marches.Marches[0].gatherAmount;
            Assert.Greater(carried, 0);
            Assert.AreEqual(node.capacity - carried, marches.GetRemaining(node), "the node keeps what was taken");

            world.Clock.Advance(marches.Marches[0].workEndUtc - world.Clock.Now);
            marches.Process();
            Reload();                                                  // returning
            Assert.AreEqual(MarchPhase.Returning, marches.Marches[0].phase);
            Assert.AreEqual(before, world.Get(node.resource), "nothing is paid before the army is home");

            world.Clock.Advance(1_000_000);
            marches.Process();
            Reload();                                                  // home
            marches.Process();
            marches.Process();
            Assert.AreEqual(0, marches.Marches.Count);
            Assert.AreEqual(before + carried, world.Get(node.resource), "paid exactly once");
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
        }

        // ---------------------------------------------------------------- recall

        [Test]
        public void Recall_OnlyWorksOnOutboundArmies_AndReturnsEvenAtOnce()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            marches.Dispatch(node.id, Army("recruit_t1", 10), out MarchData march);
            Assert.IsFalse(marches.Recall("ghost"));

            Assert.IsTrue(marches.Recall(march.marchId), "recall in the same second");
            Assert.AreEqual(MarchPhase.Returning, marches.Marches[0].phase);
            Assert.GreaterOrEqual(marches.Marches[0].returnUtc, world.Clock.Now + 1);
            world.Clock.Advance(1);
            marches.Process();
            Assert.AreEqual(0, marches.Marches.Count);
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
            Assert.AreEqual(node.capacity, marches.GetRemaining(node), "a recalled army never touches the node");

            marches.Dispatch(node.id, Army("recruit_t1", 10), out MarchData second);
            world.Clock.Advance(second.arriveUtc - world.Clock.Now);
            marches.Process();
            Assert.AreEqual(MarchPhase.Working, marches.Marches[0].phase);
            Assert.IsFalse(marches.Recall(second.marchId), "an army at work cannot be recalled");
        }

        [Test]
        public void RecalledArmy_ReturnsOnce_EvenAcrossReloads()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            long before = world.Get(node.resource);
            marches.Dispatch(node.id, Army("recruit_t1", 10), out MarchData march);
            world.Clock.Advance(3);
            Assert.IsTrue(marches.Recall(march.marchId));
            Reload();
            Assert.AreEqual(MarchPhase.Returning, marches.Marches[0].phase);
            world.Clock.Advance(100_000);
            marches.Process();
            Reload();
            marches.Process();
            Assert.AreEqual(0, marches.Marches.Count);
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
            Assert.AreEqual(before, world.Get(node.resource));
            Assert.AreEqual(WorldMap.StartRadius, marches.ExploredRadius, "a recalled army reveals nothing");
        }

        // ---------------------------------------------------------------- respawn rules

        [Test]
        public void DepletedNode_BlocksNewMarchesUntilItRespawns()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(node.id, Army("recruit_t1", 5000), out MarchData march));
            world.Clock.Advance(march.arriveUtc - world.Clock.Now);
            marches.Process();
            Assert.AreEqual(0, marches.GetRemaining(node), "an army that can carry it all empties the node");
            Assert.AreEqual(MarchBlockReason.AlreadyTargeted, marches.Dispatch(node.id, Army("recruit_t1", 5), out _), "still targeted while the first army is out");

            world.Clock.Advance(1_000_000);
            marches.Process();
            Assert.AreEqual(0, marches.Marches.Count);
            Assert.AreEqual(node.capacity, marches.GetRemaining(node), "long absence: the node has already respawned");
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(node.id, Army("recruit_t1", 5), out _));
        }

        [Test]
        public void ClearedFightNode_CannotBeTargetedUntilItRespawns()
        {
            WorldNode node = WorldMap.Nodes.Where(n => n.IsFightable && n.kind != WorldNodeKind.MutantBoss && WorldMap.IsVisible(n.x, n.y, WorldMap.StartRadius))
                .OrderBy(n => n.level).First();
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(node.id, Army("heavy_infantry_t1", 300), out MarchData march));
            world.Clock.Advance(march.arriveUtc - world.Clock.Now);
            marches.Process();
            Assert.IsTrue(marches.Marches[0].victory);
            world.Clock.Advance(marches.Marches[0].returnUtc - world.Clock.Now);
            marches.Process();
            Assert.AreEqual(0, marches.Marches.Count);
            long wonBefore = world.Data.combat.battlesWon;

            Assert.IsTrue(marches.IsCleared(node));
            Assert.AreEqual(MarchBlockReason.NotAvailable, marches.Dispatch(node.id, Army("heavy_infantry_t1", 10), out _), "cleared places are empty");
            Reload();
            Assert.IsTrue(marches.IsCleared(node), "the cleared state survives a reload");

            world.Clock.Advance(MarchService.RespawnSeconds);
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(node.id, Army("heavy_infantry_t1", 10), out _));
            Assert.AreEqual(wonBefore, world.Data.combat.battlesWon, "dispatching alone does not fight");
        }

        // ---------------------------------------------------------------- limit

        [Test]
        public void LoweringTheMarchLimit_KeepsRunningArmies_AndBlocksNewOnesUntilTheyAreHome()
        {
            WorldNode a = NearestVisible(n => n.IsGatherable);
            WorldNode b = NearestVisible(n => n.IsGatherable, 1);
            WorldNode c = NearestVisible(n => n.IsGatherable, 2);
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(a.id, Army("recruit_t1", 5), out MarchData first));
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(b.id, Army("recruit_t1", 5), out MarchData second));
            Assert.AreEqual(MarchBlockReason.TooManyMarches, marches.Dispatch(c.id, Army("recruit_t1", 5), out _));

            maxMarches = 1;                                             // e.g. a perk expires
            Assert.AreEqual(2, marches.Marches.Count, "running armies are not cancelled");
            Assert.AreEqual(MarchBlockReason.TooManyMarches, marches.Dispatch(c.id, Army("recruit_t1", 5), out _));

            world.Clock.Advance(1_000_000);
            marches.Process();
            Assert.AreEqual(0, marches.Marches.Count);
            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(c.id, Army("recruit_t1", 5), out _));
            Assert.AreEqual(MarchBlockReason.TooManyMarches, marches.Dispatch(a.id, Army("recruit_t1", 5), out _), "limit of one again");
        }

        // ---------------------------------------------------------------- march estimate (route preview numbers)

        [Test]
        public void Estimate_MatchesWhatActuallyHappens_ForGathering_AndChangesNothing()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            List<TroopStackData> army = Army("recruit_t1", 25);
            string before = Fingerprint();

            MarchService.Estimate plan = marches.EstimateMarch(node, army);
            Assert.AreEqual(before, Fingerprint(), "estimating takes nothing and changes nothing");
            Assert.IsTrue(plan.gathers);
            Assert.Greater(plan.carried, 0);
            Assert.AreEqual(2 * plan.travelSeconds + plan.workSeconds, plan.totalSeconds);

            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(node.id, army, out MarchData march));
            Assert.AreEqual(plan.travelSeconds, march.arriveUtc - march.startUtc, "travel time as promised");
            world.Clock.Advance(march.arriveUtc - world.Clock.Now);
            marches.Process();
            Assert.AreEqual(plan.carried, marches.Marches[0].gatherAmount, "load as promised");
            Assert.AreEqual(plan.totalSeconds, marches.Marches[0].returnUtc - march.startUtc, "the whole round trip takes exactly the announced time");
        }

        [Test]
        public void Estimate_ForAFight_IsTwoTravelsAndNoLoad()
        {
            WorldNode node = WorldMap.Nodes.Where(n => n.IsFightable && WorldMap.IsVisible(n.x, n.y, WorldMap.StartRadius)).OrderBy(n => n.level).First();
            List<TroopStackData> army = Army("heavy_infantry_t1", 50);
            MarchService.Estimate plan = marches.EstimateMarch(node, army);
            Assert.IsFalse(plan.gathers);
            Assert.AreEqual(0, plan.workSeconds);
            Assert.AreEqual(0, plan.carried);
            Assert.AreEqual(2 * plan.travelSeconds, plan.totalSeconds);
            Assert.AreEqual(marches.TravelSeconds(node, army), plan.travelSeconds);
        }

        [Test]
        public void Estimate_CapsTheLoadAtWhatTheNodeHasLeft()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            MarchService.Estimate small = marches.EstimateMarch(node, Army("recruit_t1", 5));
            MarchService.Estimate huge = marches.EstimateMarch(node, Army("recruit_t1", 100_000));
            Assert.Less(small.carried, huge.carried);
            Assert.AreEqual(node.capacity, huge.carried, "an army that can carry everything is announced with the node's full stock");
            Assert.Greater(huge.workSeconds, small.workSeconds);
        }

        private string Fingerprint() =>
            troops.GetCount("recruit_t1") + "|" + troops.GetCount("heavy_infantry_t1") + "|" + marches.Marches.Count + "|" + marches.ExploredRadius + "|"
            + string.Join(",", System.Enum.GetValues(typeof(ResourceType)).Cast<ResourceType>().Select(t => world.Get(t)));

        // ---------------------------------------------------------------- map view progress (3D march dots)

        [Test]
        public void MarchProgress_FollowsTheRoute_IncludingRecalledArmies()
        {
            var outbound = new MarchData { phase = MarchPhase.Outbound, startUtc = 1000, arriveUtc = 1100, workEndUtc = 1100, returnUtc = 1200 };
            Assert.AreEqual(0f, WorldMapView.MarchProgress(outbound, 1000), 0.001f);
            Assert.AreEqual(0.5f, WorldMapView.MarchProgress(outbound, 1050), 0.001f);
            Assert.AreEqual(1f, WorldMapView.MarchProgress(outbound, 1100), 0.001f);

            var working = new MarchData { phase = MarchPhase.Working, startUtc = 1000, arriveUtc = 1100, workEndUtc = 1400, returnUtc = 1500, gatherAmount = 50 };
            Assert.AreEqual(1f, WorldMapView.MarchProgress(working, 1300), 0.001f);

            var returning = new MarchData { phase = MarchPhase.Returning, startUtc = 1000, arriveUtc = 1100, workEndUtc = 1400, returnUtc = 1500, gatherAmount = 50 };
            Assert.AreEqual(1f, WorldMapView.MarchProgress(returning, 1400), 0.001f);
            Assert.AreEqual(0.5f, WorldMapView.MarchProgress(returning, 1450), 0.001f);
            Assert.AreEqual(0f, WorldMapView.MarchProgress(returning, 1500), 0.001f);

            var afterFight = new MarchData { phase = MarchPhase.Returning, startUtc = 1000, arriveUtc = 1100, workEndUtc = 1100, returnUtc = 1200, fought = true };
            Assert.AreEqual(0.5f, WorldMapView.MarchProgress(afterFight, 1150), 0.001f);

            // Recalled 20 s after the start: the army turns at 20 % of the route and is home 20 s later.
            var recalled = new MarchData { phase = MarchPhase.Returning, startUtc = 1000, arriveUtc = 1100, workEndUtc = 1100, returnUtc = 1040 };
            Assert.AreEqual(0.2f, WorldMapView.MarchProgress(recalled, 1020), 0.001f);
            Assert.AreEqual(0.1f, WorldMapView.MarchProgress(recalled, 1030), 0.001f);
            Assert.AreEqual(0f, WorldMapView.MarchProgress(recalled, 1040), 0.001f);
        }
    }
}
