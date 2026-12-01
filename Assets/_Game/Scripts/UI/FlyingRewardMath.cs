using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>Pure math for the flying reward icons (UI-004): quadratic Bezier path and EaseOutCubic timing.</summary>
    public static class FlyingRewardMath
    {
        public const float DefaultDuration = 0.8f;
        public const float ArcHeight = 160f;

        /// <summary>Control point of the arc: above the midpoint of the two ends.</summary>
        public static Vector2 ControlPoint(Vector2 from, Vector2 to, float arcHeight = ArcHeight)
            => new Vector2((from.x + to.x) * 0.5f, (from.y + to.y) * 0.5f + arcHeight);

        /// <summary>Point on the quadratic Bezier at 0..1.</summary>
        public static Vector2 Bezier(Vector2 from, Vector2 control, Vector2 to, float t)
        {
            t = Mathf.Clamp01(t);
            float inverse = 1f - t;
            return inverse * inverse * from + 2f * inverse * t * control + t * t * to;
        }

        /// <summary>EaseOutCubic: fast start, gentle end; 0→0 and 1→1.</summary>
        public static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        /// <summary>Duration actually used: zero when the player asked for reduced motion.</summary>
        public static float Duration(float normal = DefaultDuration)
            => Core.AccessibilitySettings.ReduceMotion ? 0f : Mathf.Max(0.01f, normal);
    }
}
