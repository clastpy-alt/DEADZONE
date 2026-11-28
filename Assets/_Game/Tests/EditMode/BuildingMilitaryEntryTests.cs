using Deadzone.Buildings;
using Deadzone.UI;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>04.1-UI: training/hospital buildings open the matching military tab from the info page.</summary>
    public sealed class BuildingMilitaryEntryTests
    {
        private static BuildingDefinition Def(BuildingType type)
        {
            foreach (BuildingDefinition d in BuildingDatabase.Load().definitions)
                if (d.type == type) return d;
            return null;
        }

        [TestCase(BuildingType.Barracks, MilitaryPanel.Tab.Troops)]
        [TestCase(BuildingType.TankFactory, MilitaryPanel.Tab.Troops)]
        [TestCase(BuildingType.AirBase, MilitaryPanel.Tab.Troops)]
        [TestCase(BuildingType.MilitaryHospital, MilitaryPanel.Tab.Hospital)]
        public void BuiltMilitaryBuilding_OpensMatchingTab(BuildingType type, MilitaryPanel.Tab expected)
        {
            Assert.IsTrue(BuildingInfoPanel.MilitaryTabFor(Def(type), 1, out MilitaryPanel.Tab tab));
            Assert.AreEqual(expected, tab);
        }

        [Test]
        public void UnbuiltOrNonMilitaryBuilding_DoesNotOpenMilitaryTab()
        {
            Assert.IsFalse(BuildingInfoPanel.MilitaryTabFor(Def(BuildingType.Barracks), 0, out _));
            Assert.IsFalse(BuildingInfoPanel.MilitaryTabFor(Def(BuildingType.FoodFarm), 5, out _));
            Assert.IsFalse(BuildingInfoPanel.MilitaryTabFor(null, 1, out _));
        }
    }
}
