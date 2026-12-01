using Deadzone.Data;
using Deadzone.Shop;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>EV.06 lucky wheel: one deterministic, all-or-nothing spin per day.</summary>
    public sealed class LuckyWheelTests
    {
        private TestWorld world;
        private LuckyWheelService wheel;

        [SetUp]
        public void SetUp()
        {
            world = TestWorld.Create();
            wheel = new LuckyWheelService(world.Data, world.Wallet, () => world.Clock.Now, () => { });
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        [Test]
        public void OneSpinPerDay_WithTheSameDeterministicSegment()
        {
            Assert.IsTrue(wheel.CanSpin);
            int expected = wheel.SegmentFor(wheel.DayIndex);
            Assert.AreEqual(WheelSpinResult.Success, wheel.Spin(out WheelReward reward));
            Assert.AreEqual(expected, wheel.LastSegment);
            Assert.Greater(reward.Amount, 0);
            Assert.IsFalse(wheel.CanSpin);
            Assert.AreEqual(WheelSpinResult.AlreadySpun, wheel.Spin(out _));

            world.Clock.Advance(86400);
            Assert.IsTrue(wheel.CanSpin);
            Assert.AreEqual(WheelSpinResult.Success, wheel.Spin(out _));
        }

        [Test]
        public void RewardIsPaid_AndFullStorageDoesNotConsumeTheSpin()
        {
            int segment = wheel.SegmentFor(wheel.DayIndex);
            WheelReward segmentReward = LuckyWheelService.AllSegments[segment];
            long before = world.Get(segmentReward.Resource);
            wheel.Spin(out WheelReward reward);
            Assert.AreEqual(before + segmentReward.Amount, world.Get(segmentReward.Resource));
            Assert.AreEqual(segmentReward.Resource, reward.Resource);

            world.Clock.Advance(86400);
            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
                world.Set(type, world.Wallet.GetCapacity(type));
            Assert.AreEqual(WheelSpinResult.NoRoom, wheel.Spin(out _));
            Assert.IsTrue(wheel.CanSpin, "a failed spin stays available");
        }
    }
}
