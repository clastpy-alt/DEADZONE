using System;
using System.Collections.Generic;
using Deadzone.Core;
using UnityEngine;

namespace Deadzone.UI
{
    /// <summary>
    /// Event-driven HUD badge counts (UI-002). Views subscribe to <see cref="Changed"/> and read
    /// <see cref="Get"/>. Counts are derived from the live services in <see cref="Refresh"/>; no new
    /// save fields, so old saves keep working unchanged.
    /// </summary>
    public static class HudBadges
    {
        private static readonly Dictionary<HudFeature, int> Counts = new Dictionary<HudFeature, int>();
        private static HudBadgeDriver driver;

        /// <summary>Raised after any count changes.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Counts.Clear();
            Changed = null;
            driver = null;
        }

        public static int Get(HudFeature feature) => Counts.TryGetValue(feature, out int value) ? value : 0;

        public static void Set(HudFeature feature, int count)
        {
            count = Math.Max(0, count);
            int previous = Get(feature);
            if (previous == count) return;
            if (count == 0) Counts.Remove(feature);
            else Counts[feature] = count;
            Changed?.Invoke();
        }

        public static void Clear(HudFeature feature) => Set(feature, 0);

        /// <summary>Re-reads the claimable counts from the live services (no-op before the game initialises).</summary>
        public static void Refresh()
        {
            if (!Game.IsInitialized) return;
            Set(HudFeature.Heroes, Game.HeroProgression != null && Game.HeroProgression.DailyAvailable ? 1 : 0);
            Set(HudFeature.Missions, Game.Quests != null ? Game.Quests.ClaimableCount() : 0);
        }

        /// <summary>Makes sure one lightweight driver exists that keeps the counts fresh.</summary>
        public static void EnsureDriver()
        {
            if (!Application.isPlaying || driver != null) return;
            var go = new GameObject("[HudBadges]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            driver = go.AddComponent<HudBadgeDriver>();
        }
    }
}
