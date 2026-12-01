using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>Drone Base: its data (building type 23, level 30, HQ 5) and how its level sets the number of drone slots.</summary>
    public sealed class DroneBaseTests
    {
        private BuildingDefinition definition;

        [SetUp]
        public void SetUp() => definition = BuildingDatabase.Load().Get("drone_base");

        [Test]
        public void BuildingType_DroneBase_Is23_AndSavesKeepTheOldNumbers()
        {
            Assert.AreEqual(23, (int)BuildingType.DroneBase);
            Assert.AreEqual(22, (int)BuildingType.ConvoyGarage, "existing values never move");
        }

        [Test]
        public void Asset_IsFunctionalMilitary_FromHq5_ToLevel30_WithAPlaceholderPrefab()
        {
            Assert.IsNotNull(definition, "run Tools > DEADZONE > Activate Functional Buildings");
            Assert.AreEqual(BuildingType.DroneBase, definition.type);
            Assert.AreEqual(BuildingAvailability.Functional, definition.availability);
            Assert.AreEqual(BuildingCategory.Military, definition.category);
            Assert.AreEqual(5, definition.unlockHeadquartersLevel);
            Assert.AreEqual(30, definition.maxLevel);
            Assert.AreEqual(30, definition.levels.Count, "one row per level");
            Assert.IsNotNull(definition.prefab);
            Assert.IsTrue(GameConfig.DefaultStartingBuildings().Exists(b => b.buildingId == "drone_base") || ConfigHasIt());
        }

        private static bool ConfigHasIt() => GameConfig.Load().startingBuildings.Exists(b => b.buildingId == "drone_base");

        [Test]
        public void Names_ExistInBothLanguages()
        {
            Language previous = Loc.Current;
            try
            {
                foreach (Language language in new[] { Language.Turkish, Language.English })
                {
                    Loc.SetLanguage(language);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(Loc.T(definition.nameKey)), language + " name");
                    Assert.IsTrue(Loc.Has(definition.descriptionKey), language + " description");
                }
            }
            finally { Loc.SetLanguage(previous); }
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(4, 1)]
        [TestCase(5, 2)]
        [TestCase(9, 2)]
        [TestCase(10, 3)]
        [TestCase(19, 3)]
        [TestCase(20, 4)]
        [TestCase(29, 4)]
        [TestCase(30, 5)]
        public void DroneSlots_FollowTheLevelSteps(int level, int slots) => Assert.AreEqual(slots, DroneBaseRules.DroneSlots(level));

        [Test]
        public void DroneSlots_NeverFall_NeverExceedFive_AndNegativeLevelsAreSafe()
        {
            int previous = 0;
            for (int level = 0; level <= 40; level++)
            {
                int slots = DroneBaseRules.DroneSlots(level);
                Assert.GreaterOrEqual(slots, previous, "level " + level);
                Assert.LessOrEqual(slots, DroneBaseRules.MaxDrones);
                previous = slots;
            }
            Assert.AreEqual(0, DroneBaseRules.DroneSlots(-3));
        }

        [Test]
        public void NextSlotLevel_PointsAtTheNextStep_AndEndsAtTheMaximum()
        {
            Assert.AreEqual(1, DroneBaseRules.NextSlotLevel(0));
            Assert.AreEqual(5, DroneBaseRules.NextSlotLevel(1));
            Assert.AreEqual(10, DroneBaseRules.NextSlotLevel(5));
            Assert.AreEqual(20, DroneBaseRules.NextSlotLevel(10));
            Assert.AreEqual(30, DroneBaseRules.NextSlotLevel(20));
            Assert.AreEqual(0, DroneBaseRules.NextSlotLevel(30));
        }
    }
}
