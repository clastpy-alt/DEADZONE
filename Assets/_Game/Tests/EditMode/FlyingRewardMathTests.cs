using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    public sealed class FlyingRewardMathTests
    {
        [Test]
        public void Bezier_StartsAndEndsAtTheGivenPoints()
        {
            Vector2 from = new Vector2(10f, 20f);
            Vector2 to = new Vector2(300f, 400f);
            Vector2 control = FlyingRewardMath.ControlPoint(from, to);

            Assert.AreEqual(from, FlyingRewardMath.Bezier(from, control, to, 0f));
            Assert.AreEqual(to, FlyingRewardMath.Bezier(from, control, to, 1f));
        }

        [Test]
        public void Bezier_RisesAboveTheStraightLine_InTheMiddle()
        {
            Vector2 from = new Vector2(0f, 0f);
            Vector2 to = new Vector2(100f, 0f);
            Vector2 control = FlyingRewardMath.ControlPoint(from, to);

            Vector2 middle = FlyingRewardMath.Bezier(from, control, to, 0.5f);
            Assert.AreEqual(50f, middle.x, 0.001f);
            Assert.Greater(middle.y, 0f, "the arc goes above the two ends");
            Assert.AreEqual(FlyingRewardMath.ArcHeight * 0.5f, middle.y, 0.001f);
        }

        [Test]
        public void Bezier_TClampsToThePath()
        {
            Vector2 from = Vector2.zero;
            Vector2 to = Vector2.one;
            Vector2 control = FlyingRewardMath.ControlPoint(from, to);
            Assert.AreEqual(from, FlyingRewardMath.Bezier(from, control, to, -3f));
            Assert.AreEqual(to, FlyingRewardMath.Bezier(from, control, to, 5f));
        }

        [Test]
        public void EaseOutCubic_EndsAreExact_AndItIsMonotonic()
        {
            Assert.AreEqual(0f, FlyingRewardMath.EaseOutCubic(0f), 0.0001f);
            Assert.AreEqual(1f, FlyingRewardMath.EaseOutCubic(1f), 0.0001f);
            float previous = -1f;
            for (int i = 0; i <= 20; i++)
            {
                float value = FlyingRewardMath.EaseOutCubic(i / 20f);
                Assert.Greater(value, previous);
                previous = value;
            }
        }

        [Test]
        public void Duration_IsPositive_UnlessMotionIsReduced()
        {
            bool previous = Core.AccessibilitySettings.ReduceMotion;
            try
            {
                Core.AccessibilitySettings.ReduceMotion = false;
                Assert.AreEqual(FlyingRewardMath.DefaultDuration, FlyingRewardMath.Duration(), 0.0001f);
                Core.AccessibilitySettings.ReduceMotion = true;
                Assert.AreEqual(0f, FlyingRewardMath.Duration(), 0.0001f);
            }
            finally { Core.AccessibilitySettings.ReduceMotion = previous; }
        }
    }
}
