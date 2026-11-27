using System.Linq;
using Deadzone.World;
using NUnit.Framework;

namespace Deadzone.Tests
{
    public sealed class ResearchQuoteTests
    {
        private TestWorld world;
        private ResearchService research;

        [SetUp]
        public void SetUp()
        {
            world = TestWorld.Create();
            research = new ResearchService(world.Data, world.Wallet, world.Clock, () => 35, 80, 1, null);
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        [TestCase("methods")]
        [TestCase("builders")]
        [TestCase("depots")]
        public void QuoteMatchesTheActualChargeAndTimerForEveryResearchTier(string techId)
        {
            ResearchDefinition definition = ResearchCatalog.Get(techId);
            foreach (ResearchDefinition prerequisite in ResearchCatalog.Definitions)
                if (prerequisite.techId != techId)
                    world.Data.world.research.Add(new ResearchLevelData { techId = prerequisite.techId, level = 5 });

            var cost = research.NextCost(techId);
            long duration = research.NextDurationSeconds(techId);
            var balances = cost.ToDictionary(c => c.type, c => world.Wallet.Get(c.type));
            Assert.AreEqual(ResearchCatalog.Cost(1, definition.tier)[0].amount, cost[0].amount);
            Assert.AreEqual(ResearchBlockReason.None, research.Start(techId));
            foreach (var line in cost)
                Assert.AreEqual(balances[line.type] - line.amount, world.Wallet.Get(line.type));
            Assert.AreEqual(duration, research.Job.endUtc - research.Job.startUtc);
            if (techId != "methods")
                Assert.Less(duration, ResearchCatalog.Seconds(1, definition.tier), "researched methods reduce the quoted time too");
            else Assert.AreEqual(ResearchCatalog.Seconds(1, definition.tier), duration);
        }

        [Test]
        public void UnknownAndCompletedTechnologiesHaveNoQuote()
        {
            Assert.IsEmpty(research.NextCost("missing"));
            Assert.AreEqual(0, research.NextDurationSeconds("missing"));
            world.Data.world.research.Add(new ResearchLevelData { techId = "methods", level = 5 });
            Assert.IsEmpty(research.NextCost("methods"));
            Assert.AreEqual(0, research.NextDurationSeconds("methods"));
        }
    }
}
