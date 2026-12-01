using Deadzone.Data;
using Deadzone.Progress;
using NUnit.Framework;

namespace Deadzone.Tests
{
    public sealed class DailyQuestScalingTests
    {
        [TestCase(1,  1)]
        [TestCase(5,  1)]
        [TestCase(6,  2)]
        [TestCase(15, 2)]
        [TestCase(16, 3)]
        [TestCase(25, 3)]
        [TestCase(26, 4)]
        [TestCase(35, 4)]
        public void TierForHq_ReturnsCorrectTier(int hq, int expected)
        {
            Assert.AreEqual(expected, DailyQuestScaling.TierForHq(hq));
        }

        [Test]
        public void Scale_KillQuest_HigherTierHasHigherTarget()
        {
            var def = QuestCatalog.Get("daily_kill");
            Assert.IsNotNull(def, "daily_kill must be in catalog");
            long t1 = DailyQuestScaling.Scale(def, 1).ScaledTarget;
            long t4 = DailyQuestScaling.Scale(def, 30).ScaledTarget;
            Assert.Greater(t4, t1, "tier 4 target must exceed tier 1");
        }

        [Test]
        public void Scale_AllDailyQuests_ProducePositiveTargetAndReward()
        {
            foreach (var def in QuestCatalog.All)
            {
                if (def.category != QuestCategory.Daily) continue;
                for (int hq = 1; hq <= 35; hq++)
                {
                    var sq = DailyQuestScaling.Scale(def, hq);
                    Assert.Greater(sq.ScaledTarget, 0,       $"{def.id} hq={hq} target must be > 0");
                    Assert.Greater(sq.ScaledMainReward, 0,   $"{def.id} hq={hq} reward must be > 0");
                }
            }
        }

        [Test]
        public void BuildRewards_KeepsBattleChips()
        {
            var def = QuestCatalog.Get("daily_battles");
            var sq = DailyQuestScaling.Scale(def, 10);
            var rewards = sq.BuildRewards();
            Assert.IsTrue(rewards.Exists(r => r.type == ResourceType.BattleChip),
                "BattleChip reward must be preserved");
        }

        [Test]
        public void Catalog_HasAllTenDailyQuests()
        {
            string[] ids = { "daily_battles", "daily_kill", "daily_train", "daily_upgrade",
                             "daily_gather",  "daily_convoy", "daily_research", "daily_march",
                             "daily_hero",    "daily_radar" };
            foreach (string id in ids)
                Assert.IsNotNull(QuestCatalog.Get(id), $"daily quest '{id}' missing from catalog");
        }
    }
}
