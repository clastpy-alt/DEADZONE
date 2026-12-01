using Deadzone.Alliance;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>EV.04 weekly alliance war: rotation, capped daily score, one settlement, weekly roll.</summary>
    public sealed class AllianceWarTests
    {
        private AllianceSaveData state;
        private long clock;

        private AllianceWarService Service() => new AllianceWarService(state, () => clock, () => { });

        [SetUp]
        public void SetUp()
        {
            state = new AllianceSaveData();
            clock = 1_700_000_000;
        }

        [Test]
        public void WeekStarts_WithADeterministicRival()
        {
            var war = Service();
            Assert.AreEqual("sim-" + (war.Week % 8), war.RivalId);
            Assert.AreEqual(AllianceWarService.RivalWeeklyScore(war.Week), war.ScoreThem);
            Assert.AreEqual(0, war.ScoreUs);
        }

        [Test]
        public void DailyObjective_RotatesOverSevenDays()
        {
            var war = Service();
            Assert.AreEqual((WarObjective)((clock / 86400) % 7), war.TodayObjective);
            for (int day = 0; day < 7; day++)
            {
                clock += 86400;
                Assert.AreEqual((WarObjective)((clock / 86400) % 7), war.TodayObjective);
            }
        }

        [Test]
        public void Score_IsCappedPerDay()
        {
            var war = Service();
            Assert.AreEqual(3_000, war.AddScore(3_000));
            Assert.AreEqual(AllianceWarService.MaxDailyScore - 3_000, war.AddScore(9_999));
            Assert.AreEqual(0, war.AddScore(10), "daily cap reached");
            Assert.AreEqual(AllianceWarService.MaxDailyScore, war.ScoreUs);
        }

        [Test]
        public void Settlement_PaysOnce_ThenRollsToANewWeek()
        {
            var war = Service();
            war.AddScore(AllianceWarService.MaxDailyScore);
            clock += AllianceWarService.WeekSeconds;

            WarSettlement settlement = war.SettleWeek();
            Assert.IsTrue(settlement.Settled);
            Assert.Greater(settlement.RewardCredits, 0);
            Assert.IsFalse(war.SettleWeek().Settled, "settled exactly once");

            long oldWeek = state.warWeek;
            war.RollWeek();
            Assert.AreNotEqual(oldWeek, state.warWeek);
            Assert.AreEqual(0, war.ScoreUs);
            Assert.IsFalse(war.Settled);
        }

        [Test]
        public void LostWeek_StillPaysTheBaseReward()
        {
            var war = Service();
            clock += AllianceWarService.WeekSeconds;
            WarSettlement settlement = war.SettleWeek();
            Assert.IsTrue(settlement.Settled);
            Assert.GreaterOrEqual(settlement.RewardCredits, AllianceWarService.LossCredits);
        }
    }
}
