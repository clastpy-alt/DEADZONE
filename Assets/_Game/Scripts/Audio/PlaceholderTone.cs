using UnityEngine;

namespace Deadzone.Audio
{
    /// <summary>
    /// Builds tiny in-memory clips so the game has audible feedback before real audio assets exist.
    /// Marked [PLACEHOLDER] by name; replaced by Resources/Audio files once they are licensed.
    /// </summary>
    public static class PlaceholderTone
    {
        public const int SampleRate = 22050;

        /// <summary>Short click: a decaying sine burst (≤0.12 s). The object is not saved and must be destroyed by the caller/owner.</summary>
        public static AudioClip CreatePlaceholderTone(string name, float frequency, float seconds = 0.1f, float volume = 0.35f)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * Mathf.Clamp(seconds, 0.02f, 0.2f)));
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float decay = 1f - (float)i / count;
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * decay * Mathf.Clamp01(volume);
            }
            AudioClip clip = AudioClip.Create("[PLACEHOLDER] " + name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
