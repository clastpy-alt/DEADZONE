using Deadzone.Buildings;
using Deadzone.Data;
using NUnit.Framework;

namespace Deadzone.Tests
{
    public sealed class HeadquartersProgressionConfigTests
    {
        [Test]
        public void DraftContainsThirtyOrderedMonotonicLevelsAndExactEndpoints()
        {
            var rows = HeadquartersProgressionConfig.BuildDraft();
            Assert.AreEqual(30, rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                Assert.AreEqual(i + 1, rows[i].level);
                Assert.AreEqual((i + 1) * 5, rows[i].officerLevelCap);
                Assert.AreEqual(i + 1, rows[i].facilityLevelCap);
                if (i == 0) continue;
                Assert.Greater(rows[i].officerAttack, rows[i - 1].officerAttack);
                Assert.Greater(rows[i].officerDefense, rows[i - 1].officerDefense);
                Assert.Greater(rows[i].officerSp, rows[i - 1].officerSp);
                Assert.Greater(rows[i].headquartersPower, rows[i - 1].headquartersPower);
                Assert.Greater(rows[i].durationSeconds, rows[i - 1].durationSeconds);
            }
            Assert.AreEqual(450, rows[0].officerAttack);
            Assert.AreEqual(2000, rows[0].officerSp);
            Assert.AreEqual(90, rows[0].officerDefense);
            Assert.AreEqual(1000, rows[0].headquartersPower);
            Assert.AreEqual(14250, rows[29].officerAttack);
            Assert.AreEqual(120000, rows[29].officerSp);
            Assert.AreEqual(2920, rows[29].officerDefense);
            Assert.AreEqual(842300, rows[29].headquartersPower);
            Assert.AreEqual(150, rows[29].officerLevelCap);
        }

        [Test]
        public void CostsUseRequiredThresholdsAndFirstUpgradeValues()
        {
            var rows = HeadquartersProgressionConfig.BuildDraft();
            Assert.IsEmpty(rows[0].cost);
            Assert.AreEqual(300, rows[1].durationSeconds);
            Assert.AreEqual(1200, rows[1].cost.Find(c => c.type == ResourceType.Food).amount);
            Assert.AreEqual(1000, rows[1].cost.Find(c => c.type == ResourceType.Wood).amount);
            Assert.AreEqual(650, rows[1].cost.Find(c => c.type == ResourceType.Steel).amount);
            foreach (var row in rows)
            {
                Assert.AreEqual(row.level >= 5, row.cost.Exists(c => c.type == ResourceType.Fuel));
                Assert.AreEqual(row.level >= 10, row.cost.Exists(c => c.type == ResourceType.Gold));
                foreach (var cost in row.cost)
                {
                    Assert.Greater(cost.amount, 0);
                    Assert.Zero(cost.amount % 50);
                }
            }
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(300, 1)]
        [TestCase(301, 2)]
        [TestCase(600, 2)]
        public void InstantPriceRoundsUpWithoutOverflow(long seconds, long expected) =>
            Assert.AreEqual(expected, HeadquartersProgressionConfig.InstantDiamonds(seconds));
    }
}
