using System;
using System.Collections;
using Deadzone.Core;
using TMPro;
using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>
    /// Number that rolls to a new value: 0.4 s EaseOutCubic, the text slides in from below (gain) or above (loss) and flashes green (gain)
    /// or red (loss) back to its own color. The animation is skipped when the player asked for reduced motion.
    /// A new value while it runs starts from the number on screen, so quick changes never jump.
    /// </summary>
    public sealed class AnimatedCounter : MonoBehaviour
    {
        public const float DurationSeconds = 0.4f;
        /// <summary>How far (UI units) the text travels while it settles.</summary>
        public const float SlideDistance = 14f;

        [SerializeField] private TMP_Text label;

        private Func<long, string> format = NumberFormatter.Compact;
        private Color baseColor = Color.white;
        private bool hasBase;
        // The text may sit in a layout group that moves it: the slide is relative to where the text was when the animation began.
        private Vector2 slideOrigin;
        private bool slid;
        private bool hasValue;
        private long from, to, shown;
        private int direction;
        private float elapsed;
        private Coroutine running;

        /// <summary>The number on screen right now (the target once the animation ended).</summary>
        public long Shown => shown;
        public long Target => to;
        public bool IsAnimating { get; private set; }

        /// <summary>Text to drive and how to write the number. Safe to call again with the same text.</summary>
        public void Bind(TMP_Text text, Func<long, string> formatter = null)
        {
            if (label != text) { RestoreLook(); hasBase = false; }
            label = text;
            format = formatter ?? NumberFormatter.Compact;
            if (label != null && !hasBase)
            {
                baseColor = label.color;
                hasBase = true;
            }
            if (label != null && hasValue) label.text = format(shown);
        }

        /// <summary>Show a value. The first value, a disabled object and reduced motion all snap instead of animating.</summary>
        public void SetValue(long value, bool animate = true)
        {
            if (!hasValue || !animate || AccessibilitySettings.ReduceMotion || (value == to && !IsAnimating))
            {
                Snap(value);
                return;
            }
            if (value == to) return;

            from = shown;
            to = value;
            direction = value > from ? 1 : -1;
            elapsed = 0f;
            IsAnimating = true;
            if (!isActiveAndEnabled) { Snap(value); return; }
            // No player loop outside Play Mode: tests drive the animation with Step.
            if (running == null && Application.isPlaying)
            {
                Coroutine routine = StartCoroutine(Run());
                if (IsAnimating) running = routine; // the first step runs inside StartCoroutine and may already have finished
            }
        }

        private IEnumerator Run()
        {
            while (Step(Time.unscaledDeltaTime)) yield return null;
            running = null;
        }

        /// <summary>Advances the animation. Returns true while it still runs. Public so tests can drive it without frames.</summary>
        public bool Step(float deltaSeconds)
        {
            if (!IsAnimating) return false;
            elapsed += Mathf.Max(0f, deltaSeconds);
            float t = Mathf.Clamp01(elapsed / DurationSeconds);
            shown = CounterAnimation.ValueAt(from, to, t);
            if (label != null)
            {
                label.text = format(shown);
                label.color = CounterAnimation.FlashColor(baseColor, direction, t);
                if (!slid) { slideOrigin = label.rectTransform.anchoredPosition; slid = true; }
                label.rectTransform.anchoredPosition = slideOrigin + new Vector2(0f, -direction * SlideDistance * (1f - CounterAnimation.EaseOutCubic(t)));
            }
            if (t < 1f) return true;

            IsAnimating = false;
            RestoreLook();
            return false;
        }

        private void Snap(long value)
        {
            if (running != null) { StopCoroutine(running); running = null; }
            IsAnimating = false;
            hasValue = true;
            from = to = shown = value;
            if (label != null) label.text = format(value);
            RestoreLook();
        }

        private void RestoreLook()
        {
            if (label == null || !hasBase) return;
            label.color = baseColor;
            if (slid) label.rectTransform.anchoredPosition = slideOrigin;
            slid = false;
        }

        private void OnDisable()
        {
            // A coroutine does not survive SetActive(false): finish at the target so the text never stays half way.
            running = null;
            if (IsAnimating) Snap(to);
        }
    }

    /// <summary>Math of <see cref="AnimatedCounter"/> without Unity state, for tests.</summary>
    public static class CounterAnimation
    {
        public static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        /// <summary>The number at progress t (0..1): exactly <paramref name="from"/> at 0 and <paramref name="to"/> at 1, never outside the two.</summary>
        public static long ValueAt(long from, long to, float t)
        {
            if (t <= 0f) return from;
            if (t >= 1f) return to;
            return from + (long)Math.Round((to - from) * (double)EaseOutCubic(t));
        }

        /// <summary>Flash color at progress t: green for a gain (direction 1), red for a loss (-1), fading to the base color; no change when direction is 0.</summary>
        public static Color FlashColor(Color baseColor, int direction, float t)
        {
            if (direction == 0) return baseColor;
            Color flash = direction > 0 ? UIColors.Success : UIColors.Danger;
            return Color.Lerp(flash, baseColor, Mathf.Clamp01(t));
        }
    }
}
