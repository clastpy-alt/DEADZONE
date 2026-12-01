using System;
using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>Roadmap #1: general speed-ups shorten a running march, never below zero and never past its end.</summary>
    public sealed class MarchSpeedupTests
    {
        private TestWorld world;
        private TroopService troops;
        private MarchService marches;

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
            troops = new TroopService(world.Data, world.Wallet, world.Clock, LevelOf(world), 80, 1, () => { });
            var hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
            marches = new MarchService(world.Data, troops, hospital, world.Wallet, world.Clock, () => 2, null, () => { });
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
        }

        private MarchData Dispatch(WorldNode node)
        {
            troops.AddTroops("recruit_t1", 10);
            var army = new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 10 } };
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(node.id, army, out MarchData march));
            return march;
        }

        private static WorldNode FirstVisible(System.Func<WorldNode, bool> filter)
            => WorldMap.Nodes.Where(n => n.kind != WorldNodeKind.PlayerBase && WorldMap.IsVisible(n.x, n.y, WorldMap.StartRadius) && filter(n))
                .OrderBy(n => WorldMap.Distance(n.x, n.y)).First();

        [Test]
        public void SpeedupShortensTheRemainingTime()
        {
            MarchData march = Dispatch(FirstVisible(n => n.IsGatherable));
            long before = marches.RemainingSeconds(march);
            long shift = System.Math.Max(1, before / 3); // stay inside the outbound leg

            Assert.IsTrue(marches.ApplySpeedup(march.marchId, shift));
            Assert.AreEqual(before - shift, marches.RemainingSeconds(march));
            Assert.AreEqual(MarchPhase.Outbound, march.phase);
        }

        [Test]
        public void SpeedupBeyondTheRemainingTime_SettlesInsteadOfGoingNegative()
        {
            MarchData march = Dispatch(FirstVisible(n => n.IsGatherable));
            long before = marches.RemainingSeconds(march);

            Assert.IsTrue(marches.ApplySpeedup(march.marchId, before + 10_000));
            Assert.GreaterOrEqual(marches.RemainingSeconds(march), 0);
            Assert.AreNotEqual(MarchPhase.Outbound, march.phase, "arriving early moves the march on");
        }

        [Test]
        public void InvalidCallsDoNothing()
        {
            MarchData march = Dispatch(FirstVisible(n => n.IsGatherable));
            long before = marches.RemainingSeconds(march);

            Assert.IsFalse(marches.ApplySpeedup("no-such-march", 60));
            Assert.IsFalse(marches.ApplySpeedup(march.marchId, 0));
            Assert.IsFalse(marches.ApplySpeedup(march.marchId, -5));
            Assert.AreEqual(before, marches.RemainingSeconds(march));
        }

        [Test]
        public void LongestMarch_IsTheOneWithMostTimeLeft()
        {
            WorldNode first = FirstVisible(n => n.IsGatherable);
            WorldNode second = WorldMap.Nodes.Where(n => n.IsGatherable && n != first && WorldMap.IsVisible(n.x, n.y, WorldMap.StartRadius))
                .OrderByDescending(n => WorldMap.Distance(n.x, n.y)).First();
            MarchData a = Dispatch(first);
            MarchData b = Dispatch(second);

            MarchData longest = marches.LongestMarch();
            Assert.IsNotNull(longest);
            long expected = System.Math.Max(marches.RemainingSeconds(a), marches.RemainingSeconds(b));
            Assert.AreEqual(expected, marches.RemainingSeconds(longest));
        }
    }
}
