using Deadzone.SaveSystem;
using Deadzone.World;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>WM.09: old saves get safe open-world data; the migration is idempotent.</summary>
    public sealed class WorldSaveMigrationTests
    {
        [SetUp]
        public void SetUp() => WorldSettings.Reset();

        [TearDown]
        public void TearDown() => WorldSettings.Reset();

        [Test]
        public void MissingWorld_IsCreatedWithSafeDefaults()
        {
            var data = new PlayerData();
            Assert.IsTrue(WorldSaveMigration.Ensure(data));
            Assert.IsNotNull(data.world);
            Assert.IsNotNull(data.world.missions);
            Assert.IsNotNull(data.world.bookmarks);
            Assert.IsNotNull(data.world.objectives);
            Assert.IsNotNull(data.world.scouts);
            Assert.AreEqual(WorldSettings.WorldCenter.x, data.world.baseX);
            Assert.AreEqual(WorldSettings.WorldCenter.y, data.world.baseY);
        }

        [Test]
        public void BrokenEntries_AreRemoved_AndTimestampsClamped()
        {
            var data = new PlayerData
            {
                world = new WorldProgressData
                {
                    missions = null,
                    bookmarks = null,
                    objectives = null,
                    scouts = null,
                    shieldUntilUtc = -50,
                    lastRelocateUtc = -80,
                    baseX = -1,
                    baseY = 5000
                }
            };
            Assert.IsTrue(WorldSaveMigration.Ensure(data));
            Assert.AreEqual(0, data.world.shieldUntilUtc);
            Assert.AreEqual(0, data.world.lastRelocateUtc);
            Assert.AreEqual(WorldSettings.WorldCenter.x, data.world.baseX);
            Assert.AreEqual(WorldSettings.WorldCenter.y, data.world.baseY);
        }

        [Test]
        public void Migration_IsIdempotent()
        {
            var data = new PlayerData();
            Assert.IsTrue(WorldSaveMigration.Ensure(data));
            Assert.IsFalse(WorldSaveMigration.Ensure(data), "a clean save needs no second pass");
        }
    }
}
