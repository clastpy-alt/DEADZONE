using Deadzone.Alliance;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>AL.06: five bosses rotate weekly and are localized.</summary>
    public sealed class AllianceBossTests
    {
        [Test]
        public void CatalogHasFiveBosses_WithDistinctIdsAndNames()
        {
            Assert.AreEqual(5, AllianceBossCatalog.All.Length);
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (AllianceBossDefinition boss in AllianceBossCatalog.All)
            {
                Assert.IsTrue(ids.Add(boss.id), boss.id);
                Assert.IsTrue(Core.Loc.Has(boss.nameKey), boss.nameKey);
                Assert.IsTrue(Core.Loc.Has(boss.elementKey), boss.elementKey);
                Assert.Greater(boss.hpScale, 0f);
            }
        }

        [Test]
        public void Rotation_IsWeekly_AndCoversEveryBoss()
        {
            long start = AllianceBossCatalog.WeekOf(1_700_000_000) * AllianceBossCatalog.WeekSeconds;
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int week = 0; week < 10; week++)
            {
                long time = start + week * AllianceBossCatalog.WeekSeconds;
                AllianceBossDefinition boss = AllianceBossCatalog.BossForWeek(time);
                Assert.AreEqual(boss, AllianceBossCatalog.BossForWeek(time + 3600), "stable inside the week");
                seen.Add(boss.id);
            }
            Assert.AreEqual(5, seen.Count, "all five bosses appear across ten weeks");
        }

        [Test]
        public void UnknownId_FallsBackToTitan()
        {
            Assert.AreEqual("titan", AllianceBossCatalog.Get("no-such-boss").id);
        }
    }
}
