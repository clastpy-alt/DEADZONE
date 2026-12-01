using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Audio
{
    /// <summary>
    /// Small audio front end (SFX-001): four logical channels (Music/SFX/UI/Ambience), each with its
    /// own volume and mute state stored in PlayerPrefs, plus a fixed AudioSource pool per channel.
    /// No mixer asset is required; a real AudioMixer can replace the volume math later without touching callers.
    /// </summary>
    public sealed class SoundService : MonoBehaviour
    {
        public const string VolumeKeyPrefix = "dz.audio.";
        public const string MuteKeyPrefix = "dz.audio.mute.";

        private static readonly int[] PoolSizes = { 1, 8, 2, 1 }; // indexed by SoundChannel
        private static SoundService instance;

        private readonly float[] volumes = { 0.7f, 0.9f, 0.9f, 0.6f };
        private readonly bool[] muted = new bool[4];
        private readonly List<AudioSource>[] pool = new List<AudioSource>[4];
        private readonly SoundCatalog catalog = new SoundCatalog();
        private bool initialized;

        public static SoundService Instance => instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        /// <summary>Creates the service once (persists across scenes). Callers may also just use PlayNamed.</summary>
        public static SoundService EnsureExists()
        {
            if (instance != null) return instance;
            var go = new GameObject("[SoundService]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SoundService>();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            Initialize();
        }

        /// <summary>Builds the pools and reads the saved settings. Awake does this in play mode; EditMode tests call it directly.</summary>
        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            for (int channel = 0; channel < pool.Length; channel++)
            {
                volumes[channel] = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKeyPrefix + (SoundChannel)channel, volumes[channel]));
                muted[channel] = PlayerPrefs.GetInt(MuteKeyPrefix + (SoundChannel)channel, 0) == 1;
                pool[channel] = new List<AudioSource>(PoolSizes[channel]);
                for (int i = 0; i < PoolSizes[channel]; i++) pool[channel].Add(CreateSource((SoundChannel)channel));
            }
        }

        private AudioSource CreateSource(SoundChannel channel)
        {
            var go = new GameObject("Source_" + channel);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // 2D UI/game audio for now; 3D mixing is a later phase
            return source;
        }

        // ------------------------------------------------------------------ volume / mute

        public float GetVolume(SoundChannel channel) => volumes[(int)channel];

        public void SetVolume(SoundChannel channel, float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            volumes[(int)channel] = clamped;
            PlayerPrefs.SetFloat(VolumeKeyPrefix + channel, clamped);
        }

        public bool IsMuted(SoundChannel channel) => muted[(int)channel];

        public void SetMuted(SoundChannel channel, bool value)
        {
            muted[(int)channel] = value;
            PlayerPrefs.SetInt(MuteKeyPrefix + channel, value ? 1 : 0);
        }

        /// <summary>Volume actually applied to a source: 0 while muted.</summary>
        public float EffectiveVolume(SoundChannel channel) => muted[(int)channel] ? 0f : volumes[(int)channel];

        // ------------------------------------------------------------------ playback

        /// <summary>Plays a clip on the channel's pool. Returns the source used (null when the clip is missing).</summary>
        public AudioSource Play(SoundChannel channel, AudioClip clip, float volume = 1f, bool loop = false)
        {
            Initialize();
            if (clip == null || EffectiveVolume(channel) <= 0f) return null;
            AudioSource source = NextSource(channel);
            source.clip = clip;
            source.loop = loop;
            source.volume = Mathf.Clamp01(volume) * EffectiveVolume(channel);
            // EditMode tests have no audio device; setting up the source is enough there.
            if (Application.isPlaying) source.Play();
            return source;
        }

        /// <summary>Plays a named clip from the catalog; a missing name falls back to a generated [PLACEHOLDER] tone.</summary>
        public AudioSource PlayNamed(string name, float volume = 1f, SoundChannel channel = SoundChannel.Sfx)
        {
            AudioClip clip = catalog.Get(name);
            if (clip == null) clip = PlaceholderFor(name);
            return Play(channel, clip, volume);
        }

        private readonly Dictionary<string, AudioClip> placeholders = new Dictionary<string, AudioClip>();

        /// <summary>One cached in-memory tone per name, so every cue is audible before real audio ships.</summary>
        private AudioClip PlaceholderFor(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (placeholders.TryGetValue(name, out AudioClip cached)) return cached;
            float frequency = 380f + Mathf.Abs(name.GetHashCode() % 500);
            AudioClip clip = PlaceholderTone.CreatePlaceholderTone(name, frequency);
            placeholders[name] = clip;
            return clip;
        }

        /// <summary>Shortcut used by UI code: silent when the game is not running yet.</summary>
        public static void PlayUi(string name)
        {
            if (!Application.isPlaying) return;
            EnsureExists().PlayNamed(name, 1f, SoundChannel.Ui);
        }

        /// <summary>Free source first; when every source is busy the oldest (lowest time) one is reused.</summary>
        private AudioSource NextSource(SoundChannel channel)
        {
            List<AudioSource> sources = pool[(int)channel];
            AudioSource oldest = sources[0];
            foreach (AudioSource source in sources)
            {
                if (!source.isPlaying) return source;
                if (source.time < oldest.time) oldest = source;
            }
            return oldest;
        }

        public int PoolSize(SoundChannel channel)
        {
            Initialize();
            return pool[(int)channel]?.Count ?? 0;
        }

        public SoundCatalog Catalog => catalog;
    }
}
