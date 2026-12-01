using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Audio
{
    /// <summary>
    /// Name-to-clip lookup. Clips live in Resources/Audio/&lt;name&gt;. A missing clip returns null
    /// instead of throwing, so audio never blocks gameplay (placeholder pipeline, SFX-001).
    /// </summary>
    public sealed class SoundCatalog
    {
        /// <summary>Names the game asks for today; adding a clip under Resources/Audio enables it without code changes.</summary>
        public static readonly IReadOnlyList<string> DefaultNames = new[]
        {
            "ui.click", "ui.panel", "building.upgrade", "battle.hit"
        };

        private readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        /// <summary>Returns the clip or null when it is not in the build. Never throws.</summary>
        public AudioClip Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (cache.TryGetValue(name, out AudioClip cached)) return cached;
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + name);
            cache[name] = clip; // a missing clip is cached too, so lookups do not repeat every frame
            return clip;
        }

        public bool Has(string name) => Get(name) != null;
    }
}
