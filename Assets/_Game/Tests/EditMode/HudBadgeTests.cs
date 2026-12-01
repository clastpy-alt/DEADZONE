using Deadzone.UI;
using NUnit.Framework;

namespace Deadzone.Tests
{
    public sealed class HudBadgeTests
    {
        [SetUp]
        public void SetUp()
        {
            foreach (HudFeature feature in System.Enum.GetValues(typeof(HudFeature))) HudBadges.Clear(feature);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (HudFeature feature in System.Enum.GetValues(typeof(HudFeature))) HudBadges.Clear(feature);
        }

        [Test]
        public void Counts_AreStoredPerFeature_AndClearToZero()
        {
            HudBadges.Set(HudFeature.Missions, 3);
            HudBadges.Set(HudFeature.Heroes, 1);

            Assert.AreEqual(3, HudBadges.Get(HudFeature.Missions));
            Assert.AreEqual(1, HudBadges.Get(HudFeature.Heroes));
            Assert.AreEqual(0, HudBadges.Get(HudFeature.Inventory), "untouched features stay at zero");

            HudBadges.Clear(HudFeature.Missions);
            Assert.AreEqual(0, HudBadges.Get(HudFeature.Missions));
            Assert.AreEqual(1, HudBadges.Get(HudFeature.Heroes), "clearing one feature keeps the others");
        }

        [Test]
        public void NegativeCounts_ClampToZero_AndSameValueDoesNotRaise()
        {
            HudBadges.Set(HudFeature.Missions, -5);
            Assert.AreEqual(0, HudBadges.Get(HudFeature.Missions));

            int raised = 0;
            void OnChanged() => raised++;
            HudBadges.Changed += OnChanged;
            try
            {
                HudBadges.Set(HudFeature.Missions, 2);
                HudBadges.Set(HudFeature.Missions, 2);
                HudBadges.Set(HudFeature.Missions, 0);
                HudBadges.Set(HudFeature.Missions, 0);
            }
            finally { HudBadges.Changed -= OnChanged; }
            Assert.AreEqual(2, raised, "one event per real change, none for repeats");
        }

        [Test]
        public void Refresh_BeforeGameStart_DoesNothing()
        {
            HudBadges.Refresh();
            Assert.AreEqual(0, HudBadges.Get(HudFeature.Missions));
            Assert.AreEqual(0, HudBadges.Get(HudFeature.Heroes));
        }
    }
}
