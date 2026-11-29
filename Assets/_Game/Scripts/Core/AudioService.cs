using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Core
{
    /// <summary>
    /// Central audio manager: music on its own source, every other sound routed by id through the SoundCatalog into a per-category source, with master and
    /// per-category volume and mute (AudioSettingsModel) and the cooldown and overlap rules of SoundPlayback. Sounds without a clip are silent no-ops, so
    /// every call site is already in place before the first clip is licensed.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        private AudioSource music;
        private readonly Dictionary<AudioCategory, AudioSource> sources = new Dictionary<AudioCategory, AudioSource>();
        private SoundPlayback playback;

        public AudioSettingsModel Settings { get; private set; }
        public SoundCatalog Catalog { get; private set; }

        /// <summary>Sounds actually started since the game began, and the id of the last one: a cheap probe for tests and diagnostics.</summary>
        public int PlayedCount { get; private set; }
        public string LastPlayedId { get; private set; }

        public float MusicVolume => Settings.Effective(AudioCategory.Music);
        public float SfxVolume => Settings.Effective(AudioCategory.Ui);

        private void Awake()
        {
            Settings = new AudioSettingsModel();
            Settings.Load();
            Settings.Changed += ApplyVolumes;
            UseCatalog(SoundCatalog.Load());

            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            ApplyVolumes();
        }

        private void OnEnable() => BindEvents();
        private void OnDisable() => GameEvents.ConstructionCompleted -= OnConstructionCompleted;

        /// <summary>Subscribes to the game events that have sounds (once: any earlier subscription is dropped first). Called again after a game reset, which clears all subscribers.</summary>
        public void BindEvents()
        {
            GameEvents.ConstructionCompleted -= OnConstructionCompleted;
            GameEvents.ConstructionCompleted += OnConstructionCompleted;
        }
        private void OnDestroy() { if (Settings != null) Settings.Changed -= ApplyVolumes; }

        private void OnConstructionCompleted(string buildingId, int level) => Play(SoundIds.BuildingUpgradeDone);

        /// <summary>Replaces the catalogue (tests, or after clips are imported).</summary>
        public void UseCatalog(SoundCatalog catalog)
        {
            Catalog = catalog != null ? catalog : SoundCatalog.Load();
            playback = new SoundPlayback(Catalog, Settings, () => Time.unscaledTimeAsDouble);
        }

        private void ApplyVolumes()
        {
            if (music != null) music.volume = Settings.Effective(AudioCategory.Music);
        }

        /// <summary>Old two-slider API: music volume and one volume for every effect group.</summary>
        public void SetVolumes(float musicVolume, float sfxVolume)
        {
            foreach (AudioCategory category in System.Enum.GetValues(typeof(AudioCategory)))
                Settings.SetVolume(category, category == AudioCategory.Music ? musicVolume : sfxVolume);
            Settings.Save();
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null || music.clip == clip) return;
            music.clip = clip;
            music.volume = Settings.Effective(AudioCategory.Music);
            music.Play();
        }

        /// <summary>Plays a game sound by id. Returns true when a sound was actually started.</summary>
        public bool Play(string soundId)
        {
            if (playback == null) return false;
            SoundPlayback.Request? request = playback.Next(soundId);
            if (!request.HasValue) return false;

            SoundPlayback.Request r = request.Value;
            AudioSource source = SourceFor(r.entry.category);
            source.pitch = r.pitch;
            source.PlayOneShot(r.clip, r.volume);
            PlayedCount++;
            LastPlayedId = soundId;
            return true;
        }

        /// <summary>Plays a raw clip as an effect of the Ui group (kept for older call sites).</summary>
        public void PlaySfx(AudioClip clip)
        {
            if (clip == null) return;
            float volume = Settings.Effective(AudioCategory.Ui);
            if (volume <= 0f) return;
            SourceFor(AudioCategory.Ui).PlayOneShot(clip, volume);
        }

        private AudioSource SourceFor(AudioCategory category)
        {
            if (sources.TryGetValue(category, out AudioSource existing) && existing != null) return existing;
            var holder = new GameObject("Audio_" + category);
            holder.transform.SetParent(transform, false);
            AudioSource created = holder.AddComponent<AudioSource>();
            created.playOnAwake = false;
            created.spatialBlend = 0f;
            sources[category] = created;
            return created;
        }
    }
}
