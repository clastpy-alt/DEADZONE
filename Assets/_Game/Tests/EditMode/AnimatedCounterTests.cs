using Deadzone.Core;
using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>AnimatedCounter: easing math, flash colors and the component driven frame by frame (Step) without a player loop.</summary>
    public sealed class AnimatedCounterTests
    {
        private GameObject host;
        private TextMeshProUGUI text;
        private AnimatedCounter counter;
        private bool reduceBefore;

        [SetUp]
        public void SetUp()
        {
            reduceBefore = AccessibilitySettings.ReduceMotion;
            AccessibilitySettings.ReduceMotion = false;
            host = new GameObject("Counter", typeof(RectTransform), typeof(TextMeshProUGUI));
            text = host.GetComponent<TextMeshProUGUI>();
            text.color = Color.white;
            counter = host.AddComponent<AnimatedCounter>();
            counter.Bind(text, v => v.ToString());
        }

        [TearDown]
        public void TearDown()
        {
            AccessibilitySettings.ReduceMotion = reduceBefore;
            Object.DestroyImmediate(host);
        }

        [Test]
        public void EaseOutCubic_StartsAtZero_EndsAtOne_AndNeverSlowsDownBackwards()
        {
            Assert.AreEqual(0f, CounterAnimation.EaseOutCubic(0f), 1e-6f);
            Assert.AreEqual(1f, CounterAnimation.EaseOutCubic(1f), 1e-6f);
            Assert.AreEqual(0.875f, CounterAnimation.EaseOutCubic(0.5f), 1e-6f, "fast first, slow last");
            Assert.AreEqual(0f, CounterAnimation.EaseOutCubic(-3f), 1e-6f, "clamped");
            Assert.AreEqual(1f, CounterAnimation.EaseOutCubic(9f), 1e-6f);
            float previous = 0f;
            for (int i = 1; i <= 20; i++)
            {
                float value = CounterAnimation.EaseOutCubic(i / 20f);
                Assert.GreaterOrEqual(value, previous);
                previous = value;
            }
        }

        [Test]
        public void ValueAt_HitsBothEnds_AndStaysBetweenThem_UpAndDown()
        {
            Assert.AreEqual(100, CounterAnimation.ValueAt(100, 500, 0f));
            Assert.AreEqual(500, CounterAnimation.ValueAt(100, 500, 1f));
            Assert.AreEqual(450, CounterAnimation.ValueAt(100, 500, 0.5f));
            for (int i = 0; i <= 40; i++)
            {
                float t = i / 40f;
                Assert.That(CounterAnimation.ValueAt(100, 500, t), Is.InRange(100, 500));
                Assert.That(CounterAnimation.ValueAt(500, 100, t), Is.InRange(100, 500));
            }
        }

        [Test]
        public void FlashColor_IsGreenForGain_RedForLoss_AndFadesToTheBaseColor()
        {
            Color baseColor = UIColors.TextPrimary;
            Assert.AreEqual(UIColors.Success, CounterAnimation.FlashColor(baseColor, 1, 0f));
            Assert.AreEqual(UIColors.Danger, CounterAnimation.FlashColor(baseColor, -1, 0f));
            Assert.AreEqual(baseColor, CounterAnimation.FlashColor(baseColor, 1, 1f));
            Assert.AreEqual(baseColor, CounterAnimation.FlashColor(baseColor, 0, 0.3f), "no change, no flash");
        }

        [Test]
        public void FirstValue_Snaps_ThenAGainRollsUpWithAGreenFlashAndEndsExactly()
        {
            counter.SetValue(100);
            Assert.IsFalse(counter.IsAnimating, "the first number never rolls");
            Assert.AreEqual("100", text.text);

            counter.SetValue(250);
            Assert.IsTrue(counter.IsAnimating);
            Assert.AreEqual(250, counter.Target);

            Assert.IsTrue(counter.Step(0.2f));
            Assert.That(counter.Shown, Is.InRange(101, 249));
            Assert.AreEqual((100 + (long)System.Math.Round(150 * (double)CounterAnimation.EaseOutCubic(0.5f))).ToString(), text.text);
            Assert.Greater(text.color.g, text.color.r, "still tinted green");

            Assert.IsFalse(counter.Step(0.5f));
            Assert.AreEqual(250, counter.Shown);
            Assert.AreEqual("250", text.text);
            Assert.AreEqual(Color.white, text.color, "the flash is gone");
            Assert.IsFalse(counter.IsAnimating);
        }

        [Test]
        public void ALoss_FlashesRed_AndANewValueMidAnimationStartsFromTheNumberOnScreen()
        {
            counter.SetValue(500);
            counter.SetValue(100);
            counter.Step(0.1f);
            Assert.Greater(text.color.r, text.color.g, "tinted red");
            long onScreen = counter.Shown;
            Assert.That(onScreen, Is.InRange(101, 499));

            counter.SetValue(900);
            Assert.AreEqual(onScreen, counter.Shown, "no jump when the target changes");
            counter.Step(1f);
            Assert.AreEqual(900, counter.Shown);
        }

        [Test]
        public void ReducedMotion_ShowsTheNewNumberAtOnce()
        {
            counter.SetValue(10);
            AccessibilitySettings.ReduceMotion = true;
            counter.SetValue(20);
            Assert.IsFalse(counter.IsAnimating);
            Assert.AreEqual("20", text.text);
            Assert.AreEqual(Color.white, text.color);
        }

        [Test]
        public void SameValue_DoesNothing()
        {
            counter.SetValue(7);
            counter.SetValue(7);
            Assert.IsFalse(counter.IsAnimating);
            Assert.AreEqual("7", text.text);
        }
    }
}
