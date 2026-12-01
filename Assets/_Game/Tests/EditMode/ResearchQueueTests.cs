using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.World;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>2026-12-01 research queue: paid entries wait for the active slot, promote once and refund on cancel.</summary>
    public sealed class ResearchQueueTests
    {
        private TestWorld world;
        private ResearchService research;
        private int labLevel;
        private int extraSlots;

        [SetUp]
        public void SetUp()
        {
            world = TestWorld.Create();
            world.Set(ResourceType.Gold, 1_000_000);
            world.Set(ResourceType.Steel, 1_000_000);
            labLevel = 9; // levels 1–5 are open (RequiredLabLevel = 2n−1)
            extraSlots = 0;
            research = new ResearchService(world.Data, world.Wallet, world.Clock, () => labLevel, 80, 1, () => { })
            {
                ExtraSlots = () => extraSlots
            };
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        [Test]
        public void SecondTechnology_WaitsInTheQueue_ThenStartsByItself()
        {
            Assert.AreEqual(ResearchBlockReason.None, research.Start("methods"));
            Assert.IsTrue(research.HasJob);
            Assert.AreEqual(ResearchBlockReason.None, research.Start("weapons"), "the queue accepts one entry by default");
            Assert.AreEqual(1, research.Queue.Count);
            Assert.AreEqual("methods", research.Job.techId, "the first technology keeps the active slot");

            world.Clock.Advance(research.RemainingSeconds + 1);
            Assert.IsTrue(research.CompleteFinished());
            Assert.IsTrue(research.HasJob, "the queued technology starts when the slot frees");
            Assert.AreEqual("weapons", research.Job.techId);
            Assert.AreEqual(0, research.Queue.Count);
        }

        [Test]
        public void QueueRespectsItsCapacity_AndExtraSlots()
        {
            Assert.AreEqual(ResearchBlockReason.None, research.Start("methods"));
            Assert.AreEqual(ResearchBlockReason.None, research.Start("weapons"));
            Assert.AreEqual(ResearchBlockReason.Busy, research.Start("gathering"), "capacity 1 with the default slot");

            extraSlots = 1;
            Assert.AreEqual(ResearchBlockReason.None, research.Start("gathering"), "VIP slot adds queue room");
            Assert.AreEqual(2, research.Queue.Count);
            Assert.AreEqual(2, research.Slots);
        }

        [Test]
        public void DuplicateQueueEntry_IsRejected()
        {
            research.Start("methods");
            Assert.AreEqual(ResearchBlockReason.None, research.Start("weapons"));
            Assert.AreEqual(ResearchBlockReason.Busy, research.Start("weapons"), "the same technology cannot be queued twice");
            Assert.AreEqual(1, research.Queue.Count);
        }

        [Test]
        public void CancelQueued_RefundsItsPrice()
        {
            research.Start("methods");
            long goldBefore = world.Get(ResourceType.Gold);
            Assert.AreEqual(ResearchBlockReason.None, research.Start("weapons"));
            Assert.Less(world.Get(ResourceType.Gold), goldBefore, "the queued entry is paid when queued");

            long paid = world.Get(ResourceType.Gold);
            Assert.IsTrue(research.CancelQueued("weapons"));
            Assert.Greater(world.Get(ResourceType.Gold), paid, "80% comes back");
            Assert.AreEqual(0, research.Queue.Count);
            Assert.IsFalse(research.CancelQueued("weapons"), "only queued entries can be cancelled");
        }

        [Test]
        public void CancellingTheActiveResearch_PromotesTheQueue()
        {
            research.Start("methods");
            research.Start("weapons");
            Assert.IsTrue(research.Cancel());
            Assert.IsTrue(research.HasJob, "the queued technology takes over");
            Assert.AreEqual("weapons", research.Job.techId);
        }

        [Test]
        public void SaveReload_KeepsTheQueue()
        {
            research.Start("methods");
            research.Start("weapons");

            TestWorld reloaded = world.Reload(0);
            try
            {
                reloaded.Set(ResourceType.Gold, world.Get(ResourceType.Gold));
                var again = new ResearchService(reloaded.Data, reloaded.Wallet, reloaded.Clock, () => labLevel, 80, 1, () => { });
                Assert.AreEqual(1, again.Queue.Count);
                Assert.AreEqual("weapons", again.Queue[0].techId);
                Assert.IsTrue(again.HasJob);
            }
            finally { reloaded.Cleanup(); }
        }
    }
}
