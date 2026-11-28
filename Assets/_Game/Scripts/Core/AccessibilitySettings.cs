using System;
using UnityEngine;

namespace Deadzone.Core
{
    /// <summary>
    /// Player accessibility options (02.5.6). Per-device PlayerPrefs, like the graphics preference, and deliberately not part of the save.
    /// Reduce motion freezes ambient animation (map crowds, sway, spinning radar, pulsing rings, drifting mist) and drops the sparks and
    /// expanding ring of the power-gain effect. Functional movement (camera, marching armies, progress) is not affected.
    /// </summary>
    public static class AccessibilitySettings
    {
        public const string ReduceMotionPref = "deadzone.access.reducemotion";

        public static event Action Changed;

        public static bool ReduceMotion
        {
            get => PlayerPrefs.GetInt(ReduceMotionPref, 0) == 1;
            set
            {
                if (ReduceMotion == value) return;
                PlayerPrefs.SetInt(ReduceMotionPref, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Clock for ambient animation: real time normally, frozen at zero when motion is reduced.</summary>
        public static float AmbientTime => ReduceMotion ? 0f : Time.unscaledTime;
    }
}
