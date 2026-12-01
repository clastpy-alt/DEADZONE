using System.Collections.Generic;
using System.Linq;
using Deadzone.World;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>2026-12-01 research spec: five branches, dependency graph, power curve and season window.</summary>
    public sealed class ResearchSpecTests
    {
        private static int Count(string prefix) => ResearchCatalog.Definitions.Count(d => d.techId.StartsWith(prefix));

        [Test]
        public void Catalog_HasTheSpecifiedTechnologyCounts()
        {
            Assert.AreEqual(15, Count("eco_"));
            Assert.AreEqual(20, Count("mil_"));
            Assert.AreEqual(12, Count("con_"));
            Assert.AreEqual(15, Count("def_"));
            Assert.AreEqual(10, Count("season_"));
        }

        [Test]
        public void Catalog_Validates_NoDuplicatesMissingPrerequisitesOrCycles()
        {
            List<string> problems = ResearchCatalog.Validate();
            CollectionAssert.IsEmpty(problems, string.Join("; ", problems));
        }

        [Test]
        public void EveryBranch_HasTechnologies_AndEveryTechnologyBelongsToOne()
        {
            foreach (ResearchBranch branch in ResearchBranches.All())
                Assert.IsNotEmpty(ResearchBranches.Technologies(branch).ToList(), branch + " is empty");

            foreach (ResearchDefinition definition in ResearchCatalog.Definitions)
            {
                ResearchBranch branch = definition.branch;
                CollectionAssert.Contains(ResearchBranches.Technologies(branch).ToList(), definition);
            }
        }

        [Test]
        public void SeasonalTechnologies_OnlyExistInTheSeasonalBranch()
        {
            foreach (ResearchDefinition definition in ResearchCatalog.Definitions.Where(d => d.techId.StartsWith("season_")))
                Assert.AreEqual(ResearchBranch.Seasonal, definition.branch, definition.techId);
        }

        [Test]
        public void TechnologyPower_FollowsTheSpecCurve()
        {
            Assert.AreEqual(100, ResearchPower.PowerForLevel(1));
            Assert.AreEqual(150, ResearchPower.PowerForLevel(2));
            Assert.AreEqual(225, ResearchPower.PowerForLevel(3));
            Assert.AreEqual(337, ResearchPower.PowerForLevel(4));
            Assert.AreEqual(506, ResearchPower.PowerForLevel(5));
            Assert.AreEqual(0, ResearchPower.PowerForLevel(0));

            Assert.AreEqual(100 + 150 + 225, ResearchPower.TechnologyPower(3));
        }

        [Test]
        public void SeasonWindow_IsConfigurable_AndExpires()
        {
            SeasonalResearchConfig previous = SeasonalResearch.Current;
            try
            {
                SeasonalResearch.Current = new SeasonalResearchConfig { seasonId = "test", startUtc = 1000, endUtc = 2000 };
                Assert.IsFalse(SeasonalResearch.IsActive(999));
                Assert.IsTrue(SeasonalResearch.IsActive(1000));
                Assert.IsTrue(SeasonalResearch.IsActive(1999));
                Assert.IsFalse(SeasonalResearch.IsActive(2000));
                Assert.IsTrue(SeasonalResearch.HasEnded(2000));
                Assert.AreEqual(500, SeasonalResearch.SecondsLeft(1500));
            }
            finally { SeasonalResearch.Current = previous; }
        }

        [Test]
        public void EverySpecTechnology_IsNamedInBothLanguages()
        {
            foreach (ResearchDefinition definition in ResearchCatalog.Definitions)
                Assert.IsTrue(Core.Loc.Has(definition.nameKey), "missing name: " + definition.nameKey);
        }
    }
}
