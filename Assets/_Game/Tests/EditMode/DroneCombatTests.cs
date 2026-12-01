using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Drones;
using Deadzone.Troops;
using NUnit.Framework;

namespace Deadzone.Tests
{
    public sealed class DroneCombatTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp()
        {
            DroneCatalog.ResetForTests();
            world = TestWorld.Create();
            world.AddInstance(world.Data, "drone_base", 10);
            DroneService.EnsureDroneData(world.Data);
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        [Test]
        public void BuildCombatGroups_AddsActiveDronesInBackRow()
        {
            world.Data.drones[0].level = 3;
            world.Data.drones[1].level = 0;
            List<CombatGroup> groups = DroneCombatRules.BuildCombatGroups(world.Data, 10);
            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual(CombatRow.Back, groups[0].row);
            Assert.AreEqual("drone.combat_drone.0", groups[0].id);
            Assert.Greater(groups[0].attack, 28);
        }

        [Test]
        public void Squad_BuildCombatGroups_IncludesDronesWhenHooked()
        {
            world.Data.drones[0].level = 2;
            world.Data.squad.heroIds.Clear();
            world.Data.squad.slots.Clear();
            var squad = new SquadService(world.Data, null, null, () => { })
            {
                BuildDroneGroups = () => DroneCombatRules.BuildCombatGroups(world.Data, 10)
            };
            List<CombatGroup> groups = squad.BuildCombatGroups();
            Assert.AreEqual(1, groups.Count);
            Assert.AreEqual("drone.combat_drone.0", groups[0].id);
        }
    }
}