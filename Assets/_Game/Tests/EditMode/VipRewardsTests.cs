using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.Shop;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>4.txt: VIP one-time level rewards and the first-purchase bonus are paid once.</summary>
    public sealed class VipRewardsTests
    {
        private TestWorld world;
        private VipRewardsService rewards;

        [SetUp]
        public void SetUp()
        {
            world = TestWorld.Create();
            rewards = new VipRewardsService(world.Data, world.Wallet, () => world.Clock.Now, () => { });
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        [Test]
        public void LevelReward_IsClaimedOnce_AndOnlyUpToTheCurrentVip()
        {
            Assert.AreEqual(VipRewardResult.LevelTooHigh, rewards.ClaimLevel(3, 5, out _));
            Assert.AreEqual(VipRewardResult.Success, rewards.ClaimLevel(3, 3, out var paid));
            Assert.IsNotEmpty(paid);
            Assert.IsTrue(rewards.IsClaimed(3));
            Assert.AreEqual(VipRewardResult.AlreadyClaimed, rewards.ClaimLevel(3, 3, out _));
            Assert.AreEqual(VipRewardResult.Success, rewards.ClaimLevel(3, 1, out _), "lower levels stay claimable");
        }

        [Test]
        public void LevelReward_IsAllOrNothing_WhenStorageIsFull()
        {
            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
                world.Set(type, world.Wallet.GetCapacity(type));
            Assert.AreEqual(VipRewardResult.NoRoom, rewards.ClaimLevel(2, 2, out _));
            Assert.IsFalse(rewards.IsClaimed(2));
        }

        [Test]
        public void FirstPurchaseBonus_NeedsAPurchase_AndPaysOnce()
        {
            Assert.IsFalse(rewards.TryGrantFirstPurchaseBonus(out _), "no purchase yet");
            world.Data.shop.ledger.Add(new PurchaseRecord { transactionId = "t1", productId = "p1", state = PurchaseState.Completed });
            Assert.IsTrue(rewards.TryGrantFirstPurchaseBonus(out var paid));
            Assert.AreEqual(2, paid.Count);
            Assert.IsTrue(rewards.FirstPurchaseClaimed);
            Assert.IsFalse(rewards.TryGrantFirstPurchaseBonus(out _));
        }

        [Test]
        public void ClaimState_SurvivesReload()
        {
            rewards.ClaimLevel(4, 2, out _);
            TestWorld reloaded = world.Reload(0);
            try
            {
                var again = new VipRewardsService(reloaded.Data, reloaded.Wallet, () => reloaded.Clock.Now, () => { });
                Assert.IsTrue(again.IsClaimed(2));
            }
            finally { reloaded.Cleanup(); }
        }
    }
}
