using Deadzone.Core;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>02.5.6: the reduce-motion option is a per-device preference that freezes ambient animation time and tells listeners when it changes.</summary>
    public sealed class AccessibilitySettingsTests
    {
        private int stored;

        [SetUp]
        public void SetUp() => stored = PlayerPrefs.GetInt(AccessibilitySettings.ReduceMotionPref, 0);

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.SetInt(AccessibilitySettings.ReduceMotionPref, stored);
            PlayerPrefs.Save();
        }

        [Test]
        public void ReduceMotion_IsStoredPerDevice_AndRaisesChangedOnlyWhenItChanges()
        {
            AccessibilitySettings.ReduceMotion = false;
            int changes = 0;
            void Count() => changes++;
            AccessibilitySettings.Changed += Count;
            try
            {
                AccessibilitySettings.ReduceMotion = true;
                AccessibilitySettings.ReduceMotion = true;               // same value: no event
                Assert.AreEqual(1, changes);
                Assert.IsTrue(AccessibilitySettings.ReduceMotion);
                Assert.AreEqual(1, PlayerPrefs.GetInt(AccessibilitySettings.ReduceMotionPref));
                AccessibilitySettings.ReduceMotion = false;
                Assert.AreEqual(2, changes);
            }
            finally { AccessibilitySettings.Changed -= Count; }
        }

        [Test]
        public void AmbientTime_IsFrozenWhenMotionIsReduced()
        {
            AccessibilitySettings.ReduceMotion = true;
            Assert.AreEqual(0f, AccessibilitySettings.AmbientTime);
            AccessibilitySettings.ReduceMotion = false;
            Assert.AreEqual(Time.unscaledTime, AccessibilitySettings.AmbientTime, 0.5f);
        }

        [Test]
        public void TheOptionIsLocalizedInBothLanguages()
        {
            foreach (string key in new[] { "access.motion", "access.motion.normal", "access.motion.reduced", "access.motion.note" })
            {
                Assert.IsFalse(string.IsNullOrEmpty(Loc.T(key)) || Loc.T(key) == key, key);
            }
        }
    }
}
