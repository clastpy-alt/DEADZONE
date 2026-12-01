using Deadzone.Core;
using Deadzone.Data;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>7.txt §34: loading screen tips are data-driven, localized and at least 30 entries.</summary>
    public sealed class LoadingTipsTests
    {
        private Language previous;

        [SetUp]
        public void SetUp()
        {
            previous = Loc.Current;
            LoadingTips.Invalidate();
        }

        [TearDown]
        public void TearDown()
        {
            Loc.SetLanguage(previous);
            LoadingTips.Invalidate();
        }

        [Test]
        public void DataFile_HasAtLeastThirtyUniqueLocalizedTips()
        {
            Assert.IsTrue(LoadingTips.Validate(out string reason), reason);
            Assert.GreaterOrEqual(LoadingTips.Count, LoadingTips.MinimumTipCount);
        }

        [Test]
        public void EveryEntry_HasBothLanguagesAndTheyDiffer()
        {
            foreach (LoadingTipEntry tip in LoadingTips.Entries)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(tip.tr), "Turkish text is empty");
                Assert.IsFalse(string.IsNullOrWhiteSpace(tip.en), "English text is empty");
                Assert.AreNotEqual(tip.tr.Trim(), tip.en.Trim(), $"Tip is not translated: {tip.tr}");
            }
        }

        [Test]
        public void TextAt_FollowsTheCurrentLanguage()
        {
            LoadingTipEntry first = LoadingTips.Entries[0];

            Loc.SetLanguage(Language.Turkish);
            Assert.AreEqual(first.tr, LoadingTips.TextAt(0));

            Loc.SetLanguage(Language.English);
            Assert.AreEqual(first.en, LoadingTips.TextAt(0));
        }

        [Test]
        public void TextAt_WrapsEveryIndexInRange()
        {
            int count = LoadingTips.Count;
            for (int i = 0; i < count; i++)
            {
                Assert.IsNotEmpty(LoadingTips.TextAt(i));
                Assert.IsNotEmpty(LoadingTips.TextAt(i + count));
                Assert.IsNotEmpty(LoadingTips.TextAt(-i));
            }
        }

        [Test]
        public void RandomIndex_StaysInsideTheList()
        {
            for (int i = 0; i < 100; i++)
            {
                int index = LoadingTips.RandomIndex();
                Assert.GreaterOrEqual(index, 0);
                Assert.Less(index, LoadingTips.Count);
            }
        }

        [Test]
        public void EveryTip_IsReadableAtLoadingTextWidth()
        {
            // The loading tip label is three lines at 1080 px wide; long strings would clip.
            foreach (LoadingTipEntry tip in LoadingTips.Entries)
            {
                Assert.LessOrEqual(tip.tr.Length, 160, $"Turkish tip too long: {tip.tr}");
                Assert.LessOrEqual(tip.en.Length, 160, $"English tip too long: {tip.en}");
            }
        }
    }
}
