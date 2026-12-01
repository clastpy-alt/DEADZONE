using Deadzone.Alliance;
using Deadzone.SaveSystem;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>AL.09: alliance save migration is safe and idempotent; the R1–R5 permission matrix is explicit.</summary>
    public sealed class AllianceSaveMigrationTests
    {
        [Test]
        public void MissingAlliance_IsCreated()
        {
            var data = new PlayerData { alliance = null };
            Assert.IsTrue(AllianceSaveMigration.Ensure(data));
            Assert.IsNotNull(data.alliance);
            Assert.IsNotNull(data.alliance.chat);
            Assert.IsNotNull(data.alliance.treasury);

            var fresh = new PlayerData(); // PlayerData already initializes a clean alliance
            Assert.IsFalse(AllianceSaveMigration.Ensure(fresh));
        }

        [Test]
        public void BrokenAlliance_IsSanitized_AndMigrationIsIdempotent()
        {
            var data = new PlayerData
            {
                alliance = new AllianceSaveData
                {
                    credits = -10,
                    upgradePoints = -20,
                    members = null,
                    chat = null,
                    logs = null,
                    treasury = null,
                    helpsToday = -1
                }
            };
            Assert.IsTrue(AllianceSaveMigration.Ensure(data));
            Assert.AreEqual(0, data.alliance.credits);
            Assert.AreEqual(0, data.alliance.upgradePoints);
            Assert.AreEqual(0, data.alliance.helpsToday);
            Assert.IsNotNull(data.alliance.members);
            Assert.IsFalse(AllianceSaveMigration.Ensure(data), "second pass changes nothing");
        }

        [Test]
        public void PermissionMatrix_R1ToR5()
        {
            Assert.IsTrue(AllianceService.Can(AllianceRank.R5, AllianceAction.Disband));
            Assert.IsFalse(AllianceService.Can(AllianceRank.R4, AllianceAction.Disband));
            Assert.IsTrue(AllianceService.Can(AllianceRank.R5, AllianceAction.TransferLeader));
            Assert.IsTrue(AllianceService.Can(AllianceRank.R3, AllianceAction.StartRally));
            Assert.IsFalse(AllianceService.Can(AllianceRank.R2, AllianceAction.StartRally));
            Assert.IsTrue(AllianceService.Can(AllianceRank.R4, AllianceAction.Kick));
            Assert.IsFalse(AllianceService.Can(AllianceRank.R1, AllianceAction.Kick));
            Assert.IsFalse(AllianceService.Can(AllianceRank.R1, AllianceAction.Invite));
            Assert.IsTrue(AllianceService.Can(AllianceRank.R4, AllianceAction.Invite));
        }
    }
}
