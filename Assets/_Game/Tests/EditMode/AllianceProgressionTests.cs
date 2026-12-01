using System.Collections.Generic;
using Deadzone.Alliance;
using Deadzone.Data;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>AL.02: alliance levels, credits and treasury rules.</summary>
    public sealed class AllianceProgressionTests
    {
        private AllianceSaveData state;
        private AllianceProgressionService progression;

        [SetUp]
        public void SetUp()
        {
            state = new AllianceSaveData();
            progression = new AllianceProgressionService(state, () => { });
        }

        [Test]
        public void LevelThresholds_AreMonotonic_AndCapped()
        {
            Assert.AreEqual(1, AllianceProgressionService.LevelFor(0));
            Assert.AreEqual(2, AllianceProgressionService.LevelFor(5_000));
            Assert.AreEqual(3, AllianceProgressionService.LevelFor(15_000));
            Assert.AreEqual(AllianceProgressionService.MaxLevel, AllianceProgressionService.LevelFor(10_000_000));
        }

        [Test]
        public void Contributions_RaisePointsAndCredits()
        {
            progression.AddContribution(6_000);
            Assert.AreEqual(2, progression.Level);
            Assert.AreEqual(6_000, progression.Credits);
            Assert.AreEqual(1_000, progression.PointsIntoLevel);
            Assert.IsTrue(progression.SpendCredits(1_000));
            Assert.AreEqual(5_000, progression.Credits);
            Assert.IsFalse(progression.SpendCredits(9_999));
            Assert.IsFalse(progression.SpendCredits(0));
        }

        [Test]
        public void Treasury_DepositCappedByLevel_AndWithdrawNeedsRank4()
        {
            long wallet = 100_000;
            bool Spend(ResourceType type, long amount) { if (wallet < amount) return false; wallet -= amount; return true; }
            Assert.IsTrue(progression.Deposit(ResourceType.Steel, 1_500, Spend));
            Assert.IsFalse(progression.Deposit(ResourceType.Steel, 1_000, Spend), "level 1 cap is 2.000");
            Assert.IsTrue(progression.Deposit(ResourceType.Steel, 500, Spend));

            long received = 0;
            Assert.IsFalse(progression.Withdraw(ResourceType.Steel, 100, AllianceRank.R3, (t, a) => received += a));
            Assert.IsTrue(progression.Withdraw(ResourceType.Steel, 100, AllianceRank.R4, (t, a) => received += a));
            Assert.AreEqual(100, received);
            Assert.AreEqual(1_900, progression.TreasuryAmount(ResourceType.Steel));
            Assert.IsFalse(progression.Withdraw(ResourceType.Steel, 9_999, AllianceRank.R5, (t, a) => { }));
        }

        [Test]
        public void CorruptSaveData_IsSanitized()
        {
            state.credits = -5;
            state.upgradePoints = -1;
            state.treasury = null;
            var again = new AllianceProgressionService(state, () => { });
            Assert.AreEqual(0, again.Credits);
            Assert.AreEqual(0, again.UpgradePoints);
            Assert.AreEqual(0, again.TreasuryAmount(ResourceType.Steel));
        }
    }
}
