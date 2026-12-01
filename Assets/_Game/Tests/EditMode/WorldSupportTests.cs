using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>WM.06: shield, scouting and relocation support services.</summary>
    public sealed class WorldSupportTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp()
        {
            WorldSettings.Reset();
            world = TestWorld.Create();
        }

        [TearDown]
        public void TearDown()
        {
            world.Cleanup();
            WorldSettings.Reset();
        }

        [Test]
        public void Shield_StartsInactive_GrantsAndExpires()
        {
            var shield = new WorldShieldService(world.Data, world.Clock, () => { });
            Assert.IsFalse(shield.IsActive);
            Assert.IsTrue(shield.Grant(8));
            Assert.IsTrue(shield.IsActive);
            Assert.AreEqual(8 * 3600, shield.RemainingSeconds);
            world.Clock.Advance(8 * 3600 + 1);
            Assert.IsFalse(shield.IsActive);
            Assert.AreEqual(0, shield.RemainingSeconds);
        }

        [Test]
        public void Shield_ExtendsButIsCappedAt72Hours()
        {
            var shield = new WorldShieldService(world.Data, world.Clock, () => { });
            Assert.IsTrue(shield.Grant(24));
            Assert.IsTrue(shield.Grant(24));
            Assert.AreEqual(48 * 3600, shield.RemainingSeconds);
            Assert.IsTrue(shield.Grant(24));
            Assert.AreEqual(WorldShieldService.MaxShieldHours * 3600, shield.RemainingSeconds);
            Assert.IsFalse(shield.Grant(24), "the cap is already reached");
            Assert.IsFalse(shield.Grant(0));
            Assert.IsFalse(shield.Grant(-5));
            Assert.IsTrue(shield.Revoke());
            Assert.IsFalse(shield.IsActive);
        }

        [Test]
        public void Scout_RevealsIntelAfterTravel_AndExpires()
        {
            var scouts = new WorldScoutService(world.Data, world.Clock, () => { });
            var entity = new WorldEntity { id = "w:700:700:h", kind = WorldEntityKind.ZombieHorde, x = 700, y = 700, level = 12 };
            Assert.IsTrue(scouts.Send(entity, out WorldScoutReportData report));
            Assert.IsFalse(scouts.IsReady(report), "not there yet");
            world.Clock.Advance(scouts.TravelSeconds(new Vector2Int(700, 700)) + 1);
            Assert.IsTrue(scouts.IsReady(report));
            Assert.AreEqual(12, report.level);

            world.Clock.Advance(WorldScoutService.ReportLifetimeSeconds + 2);
            Assert.AreEqual(1, scouts.Process());
            Assert.AreEqual(0, scouts.Reports.Count);
        }

        [Test]
        public void Scout_LimitAndSanitize()
        {
            var scouts = new WorldScoutService(world.Data, world.Clock, () => { });
            for (int i = 0; i < WorldScoutService.MaxScouts; i++)
                Assert.IsTrue(scouts.Send(new WorldEntity { id = "w:" + i + ":1:h", kind = WorldEntityKind.ZombieHorde, x = 700 + i, y = 700 }, out _));
            Assert.IsFalse(scouts.Send(new WorldEntity { id = "w:x:1:h", kind = WorldEntityKind.ZombieHorde, x = 800, y = 800 }, out _));
            Assert.IsFalse(scouts.Send(null, out _));

            world.Data.world.scouts.Add(new WorldScoutReportData { entityId = "", x = 5, y = 5 });
            var again = new WorldScoutService(world.Data, world.Clock, () => { });
            Assert.AreEqual(WorldScoutService.MaxScouts, again.Reports.Count);
        }

        [Test]
        public void Relocation_StartsAtHome_AndHasACooldown()
        {
            var relocation = new WorldRelocationService(world.Data, world.Clock, () => { });
            Assert.AreEqual(WorldSettings.WorldCenter, relocation.BaseTile);
            Assert.IsFalse(relocation.Relocate(new Vector2Int(-5, 0)), "outside the world");
            Assert.IsFalse(relocation.Relocate(WorldSettings.WorldCenter), "already there");

            var target = new Vector2Int(700, 640);
            Assert.IsTrue(relocation.Relocate(target));
            Assert.AreEqual(target, relocation.BaseTile);
            Assert.Greater(relocation.CooldownRemaining, 0);
            Assert.IsFalse(relocation.CanRelocate(new Vector2Int(720, 700)));

            world.Clock.Advance(WorldRelocationService.CooldownSeconds + 1);
            Assert.IsTrue(relocation.CanRelocate(new Vector2Int(720, 700)));
            Assert.IsTrue(relocation.Relocate(new Vector2Int(720, 700)));
        }

        [Test]
        public void Relocation_SurvivesReload()
        {
            var relocation = new WorldRelocationService(world.Data, world.Clock, () => { });
            Assert.IsTrue(relocation.Relocate(new Vector2Int(650, 650)));
            TestWorld reloaded = world.Reload(0);
            try
            {
                var again = new WorldRelocationService(reloaded.Data, reloaded.Clock, () => { });
                Assert.AreEqual(new Vector2Int(650, 650), again.BaseTile);
                Assert.Greater(again.CooldownRemaining, 0);
            }
            finally { reloaded.Cleanup(); }
        }
    }
}
