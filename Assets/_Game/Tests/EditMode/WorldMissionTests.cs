using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>WM.04: travel → gather → return missions, persistence and offline completion.</summary>
    public sealed class WorldMissionTests
    {
        private TestWorld world;
        private WorldMissionService missions;

        [SetUp]
        public void SetUp()
        {
            WorldSettings.Reset();
            world = TestWorld.Create();
            missions = new WorldMissionService(world.Data, world.Wallet, world.Clock, () => { });
        }

        [TearDown]
        public void TearDown()
        {
            world.Cleanup();
            WorldSettings.Reset();
        }

        private static WorldEntity Resource(int x, int y, long amount = 1000) => new WorldEntity
        {
            id = "w:" + x + ":" + y + ":r",
            kind = WorldEntityKind.ResourceNode,
            x = x,
            y = y,
            resource = ResourceType.Steel,
            amount = amount,
            level = 5,
            biome = WorldRegions.BiomeAt(x, y)
        };

        private static List<TroopStackData> Army() => new List<TroopStackData>
        {
            new TroopStackData { troopId = "recruit_t1", count = 10 }
        };

        [Test]
        public void Dispatch_TravelGatherReturn_DeliversTheLoad()
        {
            WorldEntity entity = Resource(WorldSettings.WorldCenter.x + 2, WorldSettings.WorldCenter.y + 2);
            long before = world.Get(ResourceType.Steel);
            Assert.AreEqual(WorldDispatchBlockReason.None, missions.Dispatch(entity, Army(), out WorldMissionData mission));
            Assert.IsNotNull(mission);
            Assert.AreEqual(1, missions.Missions.Count);

            long total = mission.returnUtc - mission.startUtc;
            Assert.Greater(total, 0);
            world.Clock.Advance(total + 1);
            Assert.GreaterOrEqual(missions.Process(), 1);
            Assert.AreEqual(0, missions.Missions.Count);
            Assert.AreEqual(before + mission.amount, world.Get(ResourceType.Steel));
            Assert.Greater(mission.amount, 0);
        }

        [Test]
        public void Dispatch_Rules_AreEnforced()
        {
            WorldEntity entity = Resource(WorldSettings.WorldCenter.x + 1, WorldSettings.WorldCenter.y);
            Assert.AreEqual(WorldDispatchBlockReason.NoArmy, missions.Dispatch(entity, new List<TroopStackData>(), out _));
            var horde = new WorldEntity { id = "w:1:1:h", kind = WorldEntityKind.ZombieHorde, x = 601, y = 600 };
            Assert.AreEqual(WorldDispatchBlockReason.None, missions.Dispatch(horde, Army(), out WorldMissionData combatMission), "hordes are now combat missions");
            Assert.IsTrue(combatMission.isCombat);
            Assert.AreEqual(WorldDispatchBlockReason.None, missions.Dispatch(entity, Army(), out _));
            Assert.AreEqual(WorldDispatchBlockReason.AlreadyTargeted, missions.Dispatch(entity, Army(), out _), "one army per target");
            Assert.AreEqual(2, missions.Missions.Count);
        }

        [Test]
        public void MaxMissions_BlocksTheThirdDispatch()
        {
            for (int i = 0; i < WorldMissionService.MaxMissions; i++)
                Assert.AreEqual(WorldDispatchBlockReason.None, missions.Dispatch(Resource(601 + i, 600), Army(), out _));
            Assert.AreEqual(WorldDispatchBlockReason.NoRoom, missions.Dispatch(Resource(610, 600), Army(), out _));
        }

        [Test]
        public void Mission_SurvivesReload_AndCompletesOffline()
        {
            WorldEntity entity = Resource(WorldSettings.WorldCenter.x + 2, WorldSettings.WorldCenter.y);
            missions.Dispatch(entity, Army(), out WorldMissionData mission);
            long duration = mission.returnUtc - mission.startUtc;

            TestWorld reloaded = world.Reload(duration + 5);
            try
            {
                reloaded.Data.resources.Find(r => r.type == ResourceType.Steel).amount = 0;
                var again = new WorldMissionService(reloaded.Data, reloaded.Wallet, reloaded.Clock, () => { });
                Assert.AreEqual(1, again.Missions.Count);
                Assert.GreaterOrEqual(again.Process(), 1);
                Assert.AreEqual(0, again.Missions.Count);
                Assert.AreEqual(mission.amount, reloaded.Get(ResourceType.Steel));
            }
            finally { reloaded.Cleanup(); }
        }

        [Test]
        public void CombatMission_StrongArmyWins_AndBringsLoot()
        {
            var horde = new WorldEntity { id = "w:600:600:h", kind = WorldEntityKind.ZombieHorde, x = 601, y = 600, level = 3 };
            var army = new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 5000 } };
            long before = world.Get(ResourceType.Steel);
            Assert.AreEqual(WorldDispatchBlockReason.None, missions.Dispatch(horde, army, out WorldMissionData mission));
            Assert.IsTrue(mission.isCombat);

            world.Clock.Advance(mission.returnUtc - mission.startUtc + 1);
            Assert.GreaterOrEqual(missions.Process(), 1);
            Assert.IsTrue(mission.victory, "a large army wins against a level-3 horde");
            Assert.Greater(mission.amount, 0);
            Assert.Greater(world.Get(ResourceType.Steel), before, "loot is delivered on return");
        }

        [Test]
        public void CombatMission_WeakArmyLoses_AndBringsNothing()
        {
            var horde = new WorldEntity { id = "w:600:600:h", kind = WorldEntityKind.ZombieHorde, x = 601, y = 600, level = 30 };
            var army = new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 1 } };
            long before = world.Get(ResourceType.Steel);
            Assert.AreEqual(WorldDispatchBlockReason.None, missions.Dispatch(horde, army, out WorldMissionData mission));
            world.Clock.Advance(mission.returnUtc - mission.startUtc + 1);
            missions.Process();
            Assert.IsFalse(mission.victory);
            Assert.AreEqual(0, mission.amount);
            Assert.AreEqual(before, world.Get(ResourceType.Steel));
        }

        [Test]
        public void BossMission_RequiresAFreeSlot()
        {
            var boss = new WorldEntity { id = "w:600:600:b", kind = WorldEntityKind.WorldBoss, x = 600, y = 600, level = 30 };
            missions.Dispatch(Resource(602, 600), Army(), out _);
            Assert.AreEqual(WorldDispatchBlockReason.NoRoom, missions.Dispatch(boss, Army(), out _));
        }

        [Test]
        public void Recall_RemovesTheMission()
        {
            missions.Dispatch(Resource(602, 600), Army(), out WorldMissionData mission);
            Assert.IsTrue(missions.Recall(mission.missionId));
            Assert.AreEqual(0, missions.Missions.Count);
            Assert.IsFalse(missions.Recall(mission.missionId));
        }

        [Test]
        public void OldSavesWithBrokenMissionData_AreSanitized()
        {
            world.Data.world.missions = new List<WorldMissionData>
            {
                null,
                new WorldMissionData { missionId = "", phase = 0 },
                new WorldMissionData { missionId = "bad-phase", phase = 9, targetX = 600, targetY = 600 },
                new WorldMissionData { missionId = "outside", phase = 0, targetX = -1, targetY = 0 },
                new WorldMissionData { missionId = "ok", phase = 0, targetX = 600, targetY = 600, arriveUtc = 1, workEndUtc = 2, returnUtc = 3 }
            };
            var service = new WorldMissionService(world.Data, world.Wallet, world.Clock, () => { });
            Assert.AreEqual(1, service.Missions.Count);
            Assert.AreEqual("ok", service.Missions[0].missionId);
        }
    }
}
