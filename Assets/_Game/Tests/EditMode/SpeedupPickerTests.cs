using Deadzone.Inventory;
using Deadzone.UI;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>UI-007: general speed-ups must say which queue they shorten; category items keep the plain target.</summary>
    public sealed class SpeedupPickerTests
    {
        private static ItemDefinition Item(ItemEffect effect)
        {
            var item = UnityEngine.ScriptableObject.CreateInstance<ItemDefinition>();
            item.effect = effect;
            return item;
        }

        [TearDown]
        public void TearDown() { }

        [Test]
        public void CategorySpeedups_UseThePlainTarget()
        {
            ItemDefinition construction = Item(ItemEffect.ConstructionSpeedup);
            try
            {
                Assert.AreEqual("hq", SpeedupPickerDialog.TargetFor(construction, ItemTargetKind.Construction, "hq"));
                Assert.AreEqual("research", SpeedupPickerDialog.TargetFor(construction, ItemTargetKind.Research, ""));
            }
            finally { UnityEngine.Object.DestroyImmediate(construction); }
        }

        [Test]
        public void GeneralSpeedups_EncodeTheirQueue()
        {
            ItemDefinition general = Item(ItemEffect.GeneralSpeedup);
            try
            {
                Assert.AreEqual("construction:hq", SpeedupPickerDialog.TargetFor(general, ItemTargetKind.Construction, "hq"));
                Assert.AreEqual("research", SpeedupPickerDialog.TargetFor(general, ItemTargetKind.Research, ""));
                Assert.AreEqual("training:job7", SpeedupPickerDialog.TargetFor(general, ItemTargetKind.Training, "job7"));
                Assert.AreEqual(string.Empty, SpeedupPickerDialog.TargetFor(general, ItemTargetKind.Training, ""));
                Assert.AreEqual("march:m9", SpeedupPickerDialog.TargetFor(general, ItemTargetKind.March, "m9"));
                Assert.AreEqual("", SpeedupPickerDialog.TargetFor(general, ItemTargetKind.AnyQueue, ""));
            }
            finally { UnityEngine.Object.DestroyImmediate(general); }
        }

        [Test]
        public void PickerTexts_ExistInBothLanguages()
        {
            foreach (string key in new[] { "speedup.picker.title", "speedup.picker.empty", "speedup.picker.used", "progress.more", "tracker.title", "tracker.claim", "tracker.progress" })
                Assert.IsTrue(Core.Loc.Has(key), key);
        }
    }
}
