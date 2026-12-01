using Deadzone.Alliance;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>AL.07: sanitized chat, permissions/rate limits, announcements and diplomacy acceptance rules.</summary>
    public sealed class AllianceSocialTests
    {
        private AllianceSaveData state;
        private AllianceSocialService social;
        private long clock = 1_700_000_000;

        [SetUp]
        public void SetUp()
        {
            state = new AllianceSaveData();
            clock = 1_700_000_000;
            social = new AllianceSocialService(state, () => clock, () => { });
        }

        [Test]
        public void Sanitize_RemovesMarkupAndControlCharacters()
        {
            Assert.AreEqual("hello world", AllianceSocialService.Sanitize("<b>hello</b> world"));
            Assert.AreEqual("ab", AllianceSocialService.Sanitize("a\u0001b"));
            Assert.AreEqual("", AllianceSocialService.Sanitize("   "));
            string longText = new string('x', AllianceSocialService.MaxTextLength + 50);
            Assert.AreEqual(AllianceSocialService.MaxTextLength, AllianceSocialService.Sanitize(longText).Length);
        }

        [Test]
        public void Chat_EnforcesChannelPermissionAndRateLimit()
        {
            Assert.IsFalse(social.CanSend(AllianceRank.R3, ChatChannel.Officers));
            Assert.IsFalse(social.SendChat(AllianceRank.R3, "m1", "Ali", ChatChannel.Officers, "hi"));
            Assert.IsTrue(social.SendChat(AllianceRank.R3, "m1", "Ali", ChatChannel.Alliance, "<b>selam</b>"));
            Assert.AreEqual("selam", social.Chat[0].text);
            Assert.IsFalse(social.SendChat(AllianceRank.R3, "m1", "Ali", ChatChannel.Alliance, "spam"), "rate limited");
            clock += AllianceSocialService.ChatRateSeconds + 1;
            Assert.IsTrue(social.SendChat(AllianceRank.R4, "m2", "Veli", ChatChannel.Officers, "officer only"));
        }

        [Test]
        public void Chat_IsCappedAndPinnable()
        {
            for (int i = 0; i < AllianceSocialService.MaxMessages + 20; i++)
            {
                social.SendChat(AllianceRank.R2, "m" + i, "N" + i, ChatChannel.Alliance, "m" + i);
                clock += AllianceSocialService.ChatRateSeconds + 1;
            }
            Assert.AreEqual(AllianceSocialService.MaxMessages, social.Chat.Count);
            Assert.IsFalse(social.SetPinned(AllianceRank.R3, 0, true));
            Assert.IsTrue(social.SetPinned(AllianceRank.R4, 0, true));
            Assert.IsTrue(social.Chat[0].pinned);
        }

        [Test]
        public void Announcements_NeedOfficerRank()
        {
            Assert.IsFalse(social.Announce(AllianceRank.R3, "Ali", "Başlık", "Metin"));
            Assert.IsTrue(social.Announce(AllianceRank.R5, "Ali", "<b>Duyuru</b>", "Yarın rally!", 600, 600));
            Assert.AreEqual("Duyuru", social.Announcements[0].title);
            Assert.AreEqual(600, social.Announcements[0].x);
            Assert.IsNotEmpty(social.Logs);
        }

        [Test]
        public void Diplomacy_NeedsAcceptance_AndExpires()
        {
            Assert.IsFalse(social.ProposeDiplomacy(AllianceRank.R3, "sim-iron", DiplomacyState.Ally, out _));
            Assert.IsTrue(social.ProposeDiplomacy(AllianceRank.R4, "sim-iron", DiplomacyState.Ally, out DiplomacyProposalData proposal));
            Assert.AreEqual(DiplomacyState.Neutral, social.RelationWith("sim-iron"), "proposal alone changes nothing");
            Assert.IsFalse(social.ProposeDiplomacy(AllianceRank.R4, "sim-iron", DiplomacyState.War, out _), "one pending proposal per alliance");

            Assert.IsTrue(social.AcceptProposal(proposal.proposalId, DiplomacyState.Ally));
            Assert.AreEqual(DiplomacyState.Ally, social.RelationWith("sim-iron"));

            social.ProposeDiplomacy(AllianceRank.R4, "sim-ash", DiplomacyState.War, out DiplomacyProposalData second);
            clock += AllianceSocialService.ProposalLifetimeSeconds + 1;
            Assert.AreEqual(1, social.ExpireProposals());
            Assert.IsFalse(social.AcceptProposal(second.proposalId, DiplomacyState.War), "expired proposals cannot be accepted");
            Assert.AreEqual(DiplomacyState.Neutral, social.RelationWith("sim-ash"));
        }

        [Test]
        public void Logs_AreCapped()
        {
            for (int i = 0; i < AllianceSocialService.MaxLogs + 30; i++) social.Log("test", "entry " + i);
            Assert.AreEqual(AllianceSocialService.MaxLogs, social.Logs.Count);
        }
    }
}
