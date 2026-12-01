using Deadzone.Net;
using Deadzone.SaveSystem;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>NET.04: friends, blocks and private messages stay sanitized, capped and blocked-aware.</summary>
    public sealed class SocialGraphTests
    {
        private PlayerData data;
        private SocialGraphService social;

        [SetUp]
        public void SetUp()
        {
            data = new PlayerData { playerId = "p1" };
            social = new SocialGraphService(data, () => 1_700_000_000, () => { });
        }

        [Test]
        public void FriendsAndBlocks_InteractCorrectly()
        {
            Assert.IsTrue(social.AddFriend("ali"));
            Assert.IsFalse(social.AddFriend("ali"), "no duplicates");
            Assert.IsFalse(social.AddFriend(" "));
            Assert.IsTrue(social.Block("ali"));
            Assert.IsFalse(social.AddFriend("ali"), "blocked players cannot be friends");
            Assert.IsTrue(social.IsBlocked("ali"));
            Assert.IsTrue(social.Unblock("ali"));
            Assert.IsFalse(social.IsBlocked("ali"));
        }

        [Test]
        public void Messages_AreSanitized_AndBlockedPlayersAreRejected()
        {
            Assert.IsFalse(social.SendMessage("me", "veli", "<b>"));
            Assert.IsTrue(social.SendMessage("me", "veli", "<b>merhaba</b> dünya"));
            Assert.AreEqual("merhaba dünya", social.Messages[0].text);
            social.Block("veli");
            Assert.IsFalse(social.SendMessage("me", "veli", "engelli"));
        }

        [Test]
        public void MessageList_IsCapped()
        {
            for (int i = 0; i < SocialGraphService.MaxMessages + 20; i++)
                social.SendMessage("me", "veli", "m" + i);
            Assert.AreEqual(SocialGraphService.MaxMessages, social.Messages.Count);
        }

        [Test]
        public void UnreadCount_CountsMessagesToThePlayer()
        {
            social.SendMessage("ali", data.playerId, "bir");
            social.SendMessage("ali", data.playerId, "iki");
            social.SendMessage("ali", "baska", "üç");
            Assert.AreEqual(2, social.UnreadFrom("ali"));
        }
    }
}
